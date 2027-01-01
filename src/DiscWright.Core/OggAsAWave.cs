using System.Buffers.Binary;

using DiscWright.Core.Ogg;

namespace DiscWright.Core;

/// <summary>
/// An OGG written as a WAV, which the menu can play.
/// </summary>
/// <remarks>
/// <para>
/// The menu plays its tune with Windows Media Player's control, and Windows
/// has nothing that reads an OGG: the control puts up a box of its own and
/// plays nothing, measured on 19 November 2026. A great many games keep their
/// music as OGG, so it is asked for (xniwo, discwright#98). A WAV and not a
/// smaller kind, because every Windows a disc may meet plays one.
/// </para>
/// <para>
/// The sound itself is written, 16 bits, at the rate it had. One with more
/// than two channels is mixed down to two.
/// </para>
/// <para>
/// The file is somebody's, and one inside a look is a stranger's. Whatever is
/// wrong with it, the answer is <see cref="InvalidDataException"/>.
/// </para>
/// </remarks>
public static class OggAsAWave
{
    /// <summary>The ending of the files this is for.</summary>
    public const string Ending = ".ogg";

    private const int HeadOfAWave = 44;

    /// <summary>
    /// The most a sound may become. Three hours of ordinary music, and a WAV
    /// cannot be much more: it says how long it is in 32 bits.
    /// </summary>
    public const long Most = 2_000_000_000;

    // What each channel is worth to the left and to the right, in the order
    // the format puts them. A middle one goes to both.
    private static readonly (float Left, float Right)[][] Mixes =
    [
        [], [(1, 1)], [(1, 0), (0, 1)],
        [(1, 0), (Half, Half), (0, 1)],
        [(1, 0), (0, 1), (Half, 0), (0, Half)],
        [(1, 0), (Half, Half), (0, 1), (Half, 0), (0, Half)],
        [(1, 0), (Half, Half), (0, 1), (Half, 0), (0, Half), (0, 0)],
        [(1, 0), (Half, Half), (0, 1), (Half, 0), (0, Half), (Half / 2, Half / 2), (0, 0)],
        [(1, 0), (Half, Half), (0, 1), (Half, 0), (0, Half), (Half, 0), (0, Half), (0, 0)]
    ];

    private const float Half = 0.7071068f;

    /// <summary>Whether a file is one, by its name.</summary>
    public static bool IsOne(string path) => path.EndsWith(Ending, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// What a sound's file ends with once it is on the disc: its own ending,
    /// and .wav for an OGG.
    /// </summary>
    public static string EndingOnTheDisc(string path) =>
        IsOne(path) ? ".wav" : APath.GetExtension(path).ToLowerInvariant();

    /// <summary>
    /// How to ask how big an OGG is as a WAV of whoever knows how big files
    /// are. No path has this character, so it is no other file's name.
    /// </summary>
    public static string AskedAsAWave(string path) => IsOne(path) ? path + "|" : path;

    /// <summary>The file asked about, when it is asked that way, or nothing.</summary>
    public static string? AskedAbout(string path) => path.EndsWith('|') ? path[..^1] : null;

    /// <summary>
    /// How many bytes the WAV will be, from what the pages say and without
    /// unpacking the sound. Never less than it turns out to be.
    /// </summary>
    /// <exception cref="InvalidDataException">It is not one that can be read.</exception>
    public static long HowBig(Stream ogg) => Guarded(() =>
    {
        OggPages pages = new(ogg);
        long samples = 0;
        long first = -1;
        long last = 0;
        VorbisSong? song = null;
        int before = 0;

        while (pages.Next() is OggPages.Packet packet)
        {
            if (packet.ASongBegins)
            {
                VorbisSong next = new(packet.Bytes);

                if (song is not null && !GoesOn(song, next))
                {
                    break;
                }

                samples += Of(first, last, song);
                (song, first, last, before) = (next, -1, 0, 1);
                continue;
            }

            if (before is 1 or 2)
            {
                if (before == 2)
                {
                    song!.TakeTheBooks(packet.Bytes);
                }

                before = before == 2 ? 0 : 2;
                continue;
            }

            if (packet.Granule >= 0)
            {
                first = first < 0 ? packet.Granule : first;
                last = Math.Max(last, packet.Granule);
            }
        }

        if (song is null || before != 0)
        {
            throw new InvalidDataException("There is no sound in it.");
        }

        samples += Of(first, last, song);

        if (samples is < 0 or > Most)
        {
            throw TooLong();
        }

        long bytes = HeadOfAWave + (samples * 2 * Math.Min(song.Channels, 2));
        return bytes <= Most ? bytes : throw TooLong();

        // One cut out of something longer goes on counting from where it was
        // cut, and what is before its first page is not in it. A page is a
        // second or so.
        static long Of(long first, long last, VorbisSong? song) =>
            song is null || first < 0 ? 0 : last - Math.Max(0, first - (10L * song.Rate));
    });

    // One sound after another in a file is one sound to whoever plays it, as
    // long as nothing about it changes.
    private static bool GoesOn(VorbisSong song, VorbisSong next) => song.Rate == next.Rate && song.Channels == next.Channels;

    /// <summary>Writes the WAV.</summary>
    /// <param name="ogg">The sound.</param>
    /// <param name="wave">Where it goes, from here on. It has to be able to go back, to say how long it was.</param>
    /// <param name="stopped">When to give it up.</param>
    /// <exception cref="InvalidDataException">It is not one that can be read.</exception>
    public static void Write(Stream ogg, Stream wave, CancellationToken stopped = default) => Guarded(() =>
    {
        OggPages pages = new(ogg);
        long begins = wave.Position;
        wave.Write(new byte[HeadOfAWave]);

        VorbisSong? song = null;
        int before = 0;
        List<short[]> held = [];
        bool holding = false;
        long done = 0;
        long starts = 0;
        long bytes = 0;

        while (pages.Next() is OggPages.Packet packet)
        {
            stopped.ThrowIfCancellationRequested();

            if (packet.ASongBegins)
            {
                VorbisSong next = new(packet.Bytes);

                if (song is not null && !GoesOn(song, next))
                {
                    break;
                }

                Let(held.Sum(each => each.Length));
                (song, before, done, starts, holding) = (next, 1, 0, 0, true);
                continue;
            }

            if (before is 1 or 2)
            {
                if (before == 2)
                {
                    song!.TakeTheBooks(packet.Bytes);
                }

                before = before == 2 ? 0 : 2;
                continue;
            }

            song!.Take(packet.Bytes);
            done += song.Ready;
            held.Add(Mixed(song));

            if (packet.Granule < 0)
            {
                // A page has no more than 255 packets. One that never says
                // how far it is would be held to the end.
                if (held.Count > 4096)
                {
                    Let(held.Sum(each => each.Length));
                    holding = false;
                }

                continue;
            }

            int wide = Math.Min(song.Channels, 2);
            int kept = held.Sum(each => each.Length);

            if (holding)
            {
                // The first page says where the sound starts. Less than was
                // unpacked, and what is over goes: from the front, or from
                // the end when it is the last page as well.
                holding = false;
                starts = packet.Granule - done;

                if (starts < 0 && !packet.ASongEnds)
                {
                    DropFromTheFront((int)Math.Min(-starts * wide, kept));
                    kept = held.Sum(each => each.Length);
                }

                starts = packet.ASongEnds ? Math.Max(starts, 0) : starts;
            }

            // A block is never cut short, so the last page says where the
            // sound ends in it.
            long over = packet.ASongEnds ? done + starts - packet.Granule : 0;
            Let((int)Math.Clamp(kept - (Math.Max(over, 0) * wide), 0, kept));
        }

        if (song is null || before != 0)
        {
            throw new InvalidDataException("There is no sound in it.");
        }

        Let(held.Sum(each => each.Length));

        long ends = wave.Position;
        wave.Position = begins;
        wave.Write(AHead(song.Rate, Math.Min(song.Channels, 2), (uint)bytes));
        wave.Position = ends;
        return 0;

        // The first of what is held is written, and the rest forgotten.
        void Let(int samples)
        {
            foreach (short[] each in held)
            {
                ReadOnlySpan<short> these = each.AsSpan(0, Math.Min(samples, each.Length));
                samples -= these.Length;
                bytes += these.Length * 2L;

                if (bytes > Most)
                {
                    throw TooLong();
                }

                if (BitConverter.IsLittleEndian)
                {
                    wave.Write(System.Runtime.InteropServices.MemoryMarshal.AsBytes(these));
                }
            }

            held.Clear();
        }

        void DropFromTheFront(int samples)
        {
            while (samples > 0 && held.Count > 0)
            {
                int off = Math.Min(samples, held[0].Length);
                held[0] = held[0][off..];
                samples -= off;

                if (held[0].Length == 0)
                {
                    held.RemoveAt(0);
                }
            }
        }
    });

    private static InvalidDataException TooLong() => new("It is longer than three hours, which is more than a menu can play.");

    private static short[] Mixed(VorbisSong song)
    {
        int wide = Math.Min(song.Channels, 2);
        short[] mixed = new short[song.Ready * wide];

        if (song.Channels <= 2)
        {
            for (int channel = 0; channel < wide; channel++)
            {
                float[] own = song.Sound[channel];

                for (int each = 0; each < song.Ready; each++)
                {
                    mixed[(each * wide) + channel] = As16Bits(own[each]);
                }
            }

            return mixed;
        }

        (float Left, float Right)[] worth = Mixes[song.Channels];
        float all = worth.Sum(each => each.Left);

        for (int each = 0; each < song.Ready; each++)
        {
            float left = 0;
            float right = 0;

            for (int channel = 0; channel < worth.Length; channel++)
            {
                left += song.Sound[channel][each] * worth[channel].Left;
                right += song.Sound[channel][each] * worth[channel].Right;
            }

            mixed[each * 2] = As16Bits(left / all);
            mixed[(each * 2) + 1] = As16Bits(right / all);
        }

        return mixed;
    }

    private static short As16Bits(float sample) =>
        float.IsNaN(sample) ? (short)0 : (short)Math.Clamp(MathF.Round(sample * 32768f), short.MinValue, short.MaxValue);

    private static byte[] AHead(int rate, int channels, uint bytes)
    {
        byte[] head = new byte[HeadOfAWave];
        "RIFF"u8.CopyTo(head);
        BinaryPrimitives.WriteUInt32LittleEndian(head.AsSpan(4), bytes + HeadOfAWave - 8);
        "WAVEfmt "u8.CopyTo(head.AsSpan(8));
        BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(16), 16);
        BinaryPrimitives.WriteInt16LittleEndian(head.AsSpan(20), 1);
        BinaryPrimitives.WriteInt16LittleEndian(head.AsSpan(22), (short)channels);
        BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(24), rate);
        BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(28), rate * channels * 2);
        BinaryPrimitives.WriteInt16LittleEndian(head.AsSpan(32), (short)(channels * 2));
        BinaryPrimitives.WriteInt16LittleEndian(head.AsSpan(34), 16);
        "data"u8.CopyTo(head.AsSpan(36));
        BinaryPrimitives.WriteUInt32LittleEndian(head.AsSpan(40), bytes);
        return head;
    }

    // A file made to be wrong may ask for a place that is not there. That is
    // the file's fault and is said as every other fault of it.
    private static long Guarded(Func<long> read)
    {
        try
        {
            return read();
        }
        catch (Exception wrong) when (wrong is IndexOutOfRangeException or ArgumentException or OverflowException or DivideByZeroException)
        {
            throw new InvalidDataException("It is damaged.", wrong);
        }
    }
}
