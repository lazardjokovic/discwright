using System.Buffers.Binary;
using System.Globalization;

namespace DiscWright.Core.Video;

/// <summary>
/// The one video in an MP4 or a MOV: where each of its pictures is in the
/// file, when each is shown, and what is needed to decode them.
/// </summary>
/// <remarks>
/// A file of this kind is boxes in boxes, each with its length and four
/// letters. Every length and every count comes from the file, so none is
/// believed before it is held against what is really there.
/// </remarks>
internal sealed class ThePicturesOfAnMp4
{
    private const string Broken = "That video is damaged or is not all there";

    // The table of a film of many hours is a few megabytes.
    private const long BiggestTable = 64L * 1024 * 1024;
    private const int MostPictures = 2_000_000;

    private ThePicturesOfAnMp4()
    {
    }

    public int Width { get; private set; }

    public int Height { get; private set; }

    /// <summary>How many of the file's own ticks are in a second.</summary>
    public uint Ticks { get; private set; }

    public ulong Lasts { get; private set; }

    /// <summary>Where in its own time the video begins, which a file with pictures out of order says.</summary>
    public long Begins { get; private set; }

    public double Seconds => Lasts / (double)Ticks;

    /// <summary>What a decoder is told before the first picture.</summary>
    public byte[] Decoder { get; private set; } = [];

    /// <summary>The shape of one pixel, or nothing for a square one.</summary>
    public byte[]? Pixel { get; private set; }

    /// <summary>What its colours mean, or nothing where the file does not say.</summary>
    public byte[]? Colours { get; private set; }

    public ushort CodedWide { get; private set; }

    public ushort CodedHigh { get; private set; }

    /// <summary>How many bytes each picture takes, in the order they are decoded.</summary>
    public uint[] Sizes { get; private set; } = [];

    /// <summary>Where each begins in the file.</summary>
    public long[] At { get; private set; } = [];

    /// <summary>How long each lasts, how far each is shown from when it is decoded, and which can be begun from: the tables as they are, checked.</summary>
    public byte[] Times { get; private set; } = [];

    public byte[]? Shifts { get; private set; }

    public byte[]? Whole { get; private set; }

    public static ThePicturesOfAnMp4 In(Stream file)
    {
        try
        {
            if (file.Length > AVideoForTheMenu.MostBytes)
            {
                throw new InvalidDataException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"That video is {file.Length / 1048576.0:0} MB, and the most one can be is {AVideoForTheMenu.MostBytes / 1048576} MB"));
            }

            return Of(TheTableOf(file), file.Length);
        }
        catch (Exception wrong) when (wrong is EndOfStreamException or ArgumentException or IndexOutOfRangeException or OverflowException)
        {
            throw new InvalidDataException(Broken, wrong);
        }
    }

    // The box called moov, from wherever in the file it is.
    private static byte[] TheTableOf(Stream file)
    {
        byte[] head = new byte[16];
        bool any = false;
        long at = 0;

        while (at + 8 <= file.Length)
        {
            file.Position = at;
            file.ReadExactly(head, 0, 8);

            long length = BinaryPrimitives.ReadUInt32BigEndian(head);
            string called = Letters(head.AsSpan(4));
            int before = 8;

            if (length == 1)
            {
                file.ReadExactly(head, 8, 8);
                length = checked((long)BinaryPrimitives.ReadUInt64BigEndian(head.AsSpan(8)));
                before = 16;
            }
            else if (length == 0)
            {
                length = file.Length - at;
            }

            any |= called is "ftyp" or "moov" or "mdat" or "wide" or "free" or "skip";

            if (!any)
            {
                break;
            }

            if (length < before || length > file.Length - at)
            {
                throw new InvalidDataException(Broken);
            }

            if (called == "moov")
            {
                if (length > BiggestTable)
                {
                    throw new InvalidDataException(Broken);
                }

                byte[] table = new byte[length - before];

                file.Position = at + before;
                file.ReadExactly(table);

                return table;
            }

            at += length;
        }

        throw new InvalidDataException(any ? Broken : "That is not an MP4 video, whatever its name says");
    }

    private static ThePicturesOfAnMp4 Of(ReadOnlySpan<byte> movie, long fileLength)
    {
        string? refused = null;

        foreach ((string called, Range where) in Boxes(movie))
        {
            if (called != "trak" || Inside(movie[where], "mdia") is not { } mediaAt)
            {
                continue;
            }

            ReadOnlySpan<byte> track = movie[where], media = track[mediaAt];

            if (Inside(media, "hdlr") is not { } kind || Letters(media[kind][8..]) != "vide")
            {
                continue;
            }

            ReadOnlySpan<byte> tables = TheTablesIn(media);
            ReadOnlySpan<byte> kinds = tables[Needed(tables, "stsd")];
            string codec = Letters(kinds[12..]);

            // A picture for the cover of the file is a video too, as files go.
            if (codec is "jpeg" or "png ")
            {
                continue;
            }

            if (codec is not ("avc1" or "avc3"))
            {
                refused ??= WhatItIsInstead(codec);
                continue;
            }

            if (Inside(movie, "mvex") is not null)
            {
                throw new InvalidDataException("That video is written in pieces, as one saved from a stream is, and the menu cannot play it so");
            }

            return Read(track, media, tables, kinds, fileLength);
        }

        throw new InvalidDataException(refused ?? "There is no video in that file");
    }

    private static string WhatItIsInstead(string codec) => codec switch
    {
        "hvc1" or "hev1" or "dvh1" or "dvhe" => "That video is H.265 (HEVC), and the menu can only play H.264",
        "av01" => "That video is AV1, and the menu can only play H.264",
        "vp08" or "vp09" => "That video is VP9, and the menu can only play H.264",
        "mp4v" => "That video is MPEG-4 of the older kind, and the menu can only play H.264",
        "encv" => "That video is locked against copying, and the menu cannot play it",
        "apch" or "apcn" or "apcs" or "apco" or "ap4h" or "ap4x" => "That video is ProRes, and the menu can only play H.264",
        _ => "That video is of a kind the menu cannot play. It can only play H.264",
    };

    private static ThePicturesOfAnMp4 Read(ReadOnlySpan<byte> track, ReadOnlySpan<byte> media, ReadOnlySpan<byte> tables, ReadOnlySpan<byte> kinds, long fileLength)
    {
        ThePicturesOfAnMp4 its = new();

        its.ReadHowLong(media[Needed(media, "mdhd")]);
        its.ReadTheKind(kinds);
        MustNotBeTurned(track[Needed(track, "tkhd")]);
        its.ReadWhereTheyAre(tables, fileLength);
        its.ReadTheTimes(tables);

        if (Inside(track, "edts") is { } edits && Inside(track[edits], "elst") is { } list)
        {
            its.ReadWhereItBegins(track[edits][list]);
        }

        return its;
    }

    private void ReadHowLong(ReadOnlySpan<byte> says)
    {
        bool wide = says[0] == 1;

        Ticks = BinaryPrimitives.ReadUInt32BigEndian(says[(wide ? 20 : 12)..]);
        Lasts = wide ? BinaryPrimitives.ReadUInt64BigEndian(says[24..]) : BinaryPrimitives.ReadUInt32BigEndian(says[16..]);

        if (Ticks == 0)
        {
            throw new InvalidDataException(Broken);
        }
    }

    // A phone does not turn the pictures, it only notes that they are to be
    // turned, and the menu's engine passes over the note: one filmed upright
    // lay on its side, measured on 31 December 2026.
    private static void MustNotBeTurned(ReadOnlySpan<byte> says)
    {
        ReadOnlySpan<byte> way = says.Slice(says[0] == 1 ? 52 : 40, 36);
        int across = BinaryPrimitives.ReadInt32BigEndian(way), slant = BinaryPrimitives.ReadInt32BigEndian(way[4..]);
        int slope = BinaryPrimitives.ReadInt32BigEndian(way[12..]), down = BinaryPrimitives.ReadInt32BigEndian(way[16..]);

        if (across <= 0 || down <= 0 || slant != 0 || slope != 0)
        {
            throw new InvalidDataException("That video only has a note that it is to be turned, as one from a phone may, and the menu would show it the wrong way up. Turn it in a video program and save it again");
        }
    }

    // What the pictures are, from the decoder's own settings and not from what
    // the file says beside them: those are what the engine will meet.
    private void ReadTheKind(ReadOnlySpan<byte> kinds)
    {
        int length = checked((int)BinaryPrimitives.ReadUInt32BigEndian(kinds[8..]));
        ReadOnlySpan<byte> kind = kinds.Slice(16, length - 8);
        ReadOnlySpan<byte> about = kind[78..];
        ReadOnlySpan<byte> decoder = about[Needed(about, "avcC")];
        TheShapeOfH264 shape = TheShapeOfH264.In(decoder);

        if (!shape.IsOrdinary)
        {
            throw new InvalidDataException("That video has more colour in it than the menu can play. Save it as ordinary H.264, which is 8 bit and 4:2:0");
        }

        Decoder = decoder.ToArray();
        CodedWide = checked((ushort)shape.Width);
        CodedHigh = checked((ushort)shape.Height);
        Pixel = Inside(about, "pasp") is { } pixel && about[pixel].Length == 8 ? about[pixel].ToArray() : null;
        Colours = Inside(about, "colr") is { } colours && Letters(about[colours]) is "nclx" or "nclc" ? about[Inside(about, "colr")!.Value].ToArray() : null;

        (Width, Height) = (shape.Width, shape.Height);

        // One filmed upright is as much work as one on its side.
        if (Math.Max(Width, Height) > AVideoForTheMenu.Widest || Math.Min(Width, Height) > AVideoForTheMenu.Highest)
        {
            throw new InvalidDataException(string.Create(
                CultureInfo.InvariantCulture,
                $"That video is {Width} by {Height}, and the most one can be is {AVideoForTheMenu.Widest} by {AVideoForTheMenu.Highest}"));
        }
    }

    private void ReadWhereTheyAre(ReadOnlySpan<byte> tables, long fileLength)
    {
        ReadOnlySpan<byte> sizes = tables[Needed(tables, "stsz")], runs = tables[Needed(tables, "stsc")];
        bool far = Inside(tables, "co64") is not null;
        ReadOnlySpan<byte> places = tables[Needed(tables, far ? "co64" : "stco")];
        uint each = BinaryPrimitives.ReadUInt32BigEndian(sizes[4..]);
        int many = Many(sizes[8..], MostPictures), chunks = Many(places[4..], MostPictures), kinds = Many(runs[4..], MostPictures);
        int run = 0, done = 0;

        if (many == 0)
        {
            throw new InvalidDataException("There are no pictures in that video");
        }

        Sizes = new uint[many];
        At = new long[many];

        for (int chunk = 0; chunk < chunks && done < many; chunk++)
        {
            while (run + 1 < kinds && BinaryPrimitives.ReadUInt32BigEndian(runs[(8 + ((run + 1) * 12))..]) <= chunk + 1)
            {
                run++;
            }

            long at = far
                ? checked((long)BinaryPrimitives.ReadUInt64BigEndian(places[(8 + (chunk * 8))..]))
                : BinaryPrimitives.ReadUInt32BigEndian(places[(8 + (chunk * 4))..]);
            uint here = BinaryPrimitives.ReadUInt32BigEndian(runs[(12 + (run * 12))..]);

            // Two videos of different kinds, one after the other in one track.
            if (BinaryPrimitives.ReadUInt32BigEndian(runs[(16 + (run * 12))..]) != 1)
            {
                throw new InvalidDataException("That video changes its kind half way through, and the menu could not play it");
            }

            for (uint one = 0; one < here && done < many; one++, done++)
            {
                uint size = each != 0 ? each : BinaryPrimitives.ReadUInt32BigEndian(sizes[(12 + (done * 4))..]);

                if (at > fileLength || size > fileLength - at)
                {
                    throw new InvalidDataException(Broken);
                }

                Sizes[done] = size;
                At[done] = at;
                at += size;
            }
        }

        // Nothing makes a file say the same bytes over and over but somebody
        // who wants a small one written as a very big one.
        if (done < many || Sizes.Sum(size => (long)size) > fileLength)
        {
            throw new InvalidDataException(Broken);
        }
    }

    private void ReadTheTimes(ReadOnlySpan<byte> tables)
    {
        Times = ATable(tables, "stts", 8) ?? throw new InvalidDataException(Broken);
        Shifts = ATable(tables, "ctts", 8);
        Whole = ATable(tables, "stss", 4);
    }

    private static byte[]? ATable(ReadOnlySpan<byte> tables, string called, int each)
    {
        if (Inside(tables, called) is not { } where)
        {
            return null;
        }

        ReadOnlySpan<byte> table = tables[where];

        return table[..(8 + (Many(table[4..], MostPictures) * each))].ToArray();
    }

    private void ReadWhereItBegins(ReadOnlySpan<byte> list)
    {
        bool wide = list[0] == 1;
        int each = wide ? 20 : 12, many = Many(list[4..], 1000);

        for (int at = 0; at < many; at++)
        {
            ReadOnlySpan<byte> one = list[(8 + (at * each))..];
            long begins = wide ? BinaryPrimitives.ReadInt64BigEndian(one[8..]) : BinaryPrimitives.ReadInt32BigEndian(one[4..]);

            // One of nothing at all comes first in some files, and is passed over.
            if (begins >= 0)
            {
                Begins = (ulong)begins < Lasts ? begins : 0;
                return;
            }
        }
    }

    private static ReadOnlySpan<byte> TheTablesIn(ReadOnlySpan<byte> media)
    {
        ReadOnlySpan<byte> about = media[Needed(media, "minf")];

        return about[Needed(about, "stbl")];
    }

    private static int Many(ReadOnlySpan<byte> says, int most)
    {
        uint many = BinaryPrimitives.ReadUInt32BigEndian(says);

        return many <= most ? (int)many : throw new InvalidDataException(Broken);
    }

    private static string Letters(ReadOnlySpan<byte> four) => System.Text.Encoding.Latin1.GetString(four[..4]);

    private static Range Needed(ReadOnlySpan<byte> box, string called) => Inside(box, called) ?? throw new InvalidDataException(Broken);

    private static Range? Inside(ReadOnlySpan<byte> box, string called)
    {
        foreach ((string name, Range where) in Boxes(box))
        {
            if (name == called)
            {
                return where;
            }
        }

        return null;
    }

    // The boxes straight inside this one, and what is in each, its head aside.
    private static List<(string Called, Range Where)> Boxes(ReadOnlySpan<byte> box)
    {
        List<(string, Range)> all = [];
        int at = 0;

        while (at + 8 <= box.Length)
        {
            uint length = BinaryPrimitives.ReadUInt32BigEndian(box[at..]);

            // Four empty bytes end some of them, and that is not a box.
            if (length == 0)
            {
                break;
            }

            if (length < 8 || length > box.Length - at)
            {
                throw new InvalidDataException(Broken);
            }

            all.Add((Letters(box[(at + 4)..]), (at + 8)..(at + (int)length)));
            at += (int)length;
        }

        return all;
    }
}
