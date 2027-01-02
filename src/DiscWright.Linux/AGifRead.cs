using System.Text;

using DiscWright.Machine;

namespace DiscWright.Linux;

/// <summary>
/// A GIF taken apart into its pictures as they are stored, how long each
/// shows and how often it plays.
/// </summary>
/// <remarks>
/// Read here rather than by Skia, which reads GIFs too, because of the ones
/// that are damaged. Windows goes on past a picture it cannot make sense of
/// and shows the rest, and a menu made on Linux has to move as far as the
/// same one made on Windows. Skia stops where the trouble starts.
/// </remarks>
internal sealed class AGifRead
{
    private sealed record Stored(int Left, int Top, int Wide, int High, bool Interlaced, int[] Colours, int Nothing, int Disposal, int Delay, int At);

    private readonly byte[] _file;
    private readonly List<Stored> _pictures = [];
    private int _at;

    private AGifRead(byte[] file) => _file = file;

    /// <summary>How big it is as a whole, which a picture of it need not be.</summary>
    public int Wide { get; private set; }

    public int High { get; private set; }

    public int Pictures => _pictures.Count;

    /// <summary>Nought for ever, and once when the file says nothing, as browsers show it.</summary>
    public int Loops { get; private set; } = 1;

    /// <summary>How long each shows. One of no size has no time either, as Windows reads it.</summary>
    public IReadOnlyList<int> Milliseconds =>
        [.. _pictures.Select(picture => picture.Wide == 0 || picture.High == 0 ? 0 : picture.Delay * 10)];

    public static bool IsOne(ReadOnlySpan<byte> file) => file.StartsWith("GIF87a"u8) || file.StartsWith("GIF89a"u8);

    /// <summary>The GIF, or nothing when it is not one or has no picture.</summary>
    public static AGifRead? Of(byte[] file)
    {
        if (!IsOne(file) || file.Length < 13)
        {
            return null;
        }

        AGifRead read = new(file);

        try
        {
            read.TakeApart();
        }
        catch (IndexOutOfRangeException)
        {
            // Cut short. What came before the end is all there.
        }

        if (read._pictures.Count == 0)
        {
            return null;
        }

        // One that says it has no size is as big as its first picture.
        read.Wide = read.Wide > 0 ? read.Wide : read._pictures[0].Wide;
        read.High = read.High > 0 ? read.High : read._pictures[0].High;

        return read;
    }

    /// <summary>Each picture whole, laid on what came before it.</summary>
    public void Lay(Action<int, int[], int, int> each) =>
        AGifsPictures.Lay(Pictures, Wide, High, at => ThePatch(at, _pictures[at].Left, _pictures[at].Top, Wide, High), each);

    /// <summary>
    /// How big it is where it does not move: as its first picture, which may
    /// stand out past what the file says of the whole.
    /// </summary>
    /// <remarks>
    /// That is how Windows reads one, measured on files made for it. And one
    /// whose size would fill two gigabytes it takes to be damaged there, and
    /// shows the first picture alone.
    /// </remarks>
    public (int Wide, int High) SizeWhenStill
    {
        get
        {
            Stored first = _pictures[0];

            return IsPastAllSense ? (first.Wide, first.High) : (ReachesRight, ReachesDown);
        }
    }

    private int ReachesRight => Math.Max(Wide, _pictures[0].Left + _pictures[0].Wide);

    private int ReachesDown => Math.Max(High, _pictures[0].Top + _pictures[0].High);

    private bool IsPastAllSense => (long)ReachesRight * ReachesDown * 4 >= 1L << 31;

    /// <summary>Its first picture, as the size above has it.</summary>
    public int[] PixelsWhenStill()
    {
        (int wide, int high) = SizeWhenStill;
        int[]? still = null;

        AGifsPictures.Lay(1, wide, high, at => IsPastAllSense
            ? ThePatch(at, 0, 0, wide, high)
            : ThePatch(at, _pictures[at].Left, _pictures[at].Top, wide, high), (_, all, _, _) => still = (int[])all.Clone());

        return still!;
    }

    private void TakeApart()
    {
        Wide = Short(6);
        High = Short(8);
        int packed = _file[10];
        _at = 13;
        int[] everybodys = (packed & 0x80) != 0 ? Colours(packed) : [];
        int nothing = -1, disposal = 0, delay = 0;

        while (true)
        {
            switch (_file[_at++])
            {
                case 0x21:
                    int kind = _file[_at++];

                    if (kind == 0xF9 && _file[_at] >= 4)
                    {
                        disposal = (_file[_at + 1] >> 2) & 7;
                        delay = Short(_at + 2);
                        nothing = (_file[_at + 1] & 1) != 0 ? _file[_at + 4] : -1;
                    }
                    else if (kind == 0xFF && _file[_at] == 11
                        && Encoding.ASCII.GetString(_file, _at + 1, Math.Min(11, _file.Length - _at - 1)) is "NETSCAPE2.0" or "ANIMEXTS1.0"
                        && _file[_at + 12] >= 3 && _file[_at + 13] == 1)
                    {
                        Loops = Short(_at + 14);
                    }

                    PastTheBlocks();
                    break;

                case 0x2C:
                    int where = _at, flags = _file[_at + 8];
                    _at += 9;
                    int[] own = (flags & 0x80) != 0 ? Colours(flags) : everybodys;
                    _pictures.Add(new Stored(
                        Short(where), Short(where + 2), Short(where + 4), Short(where + 6), (flags & 0x40) != 0, own, nothing, disposal, delay, _at));
                    (nothing, disposal, delay) = (-1, 0, 0);
                    _at++;
                    PastTheBlocks();
                    break;

                case 0:
                    // A stray end of a block, which some programs leave.
                    break;

                default:
                    return;
            }
        }
    }

    private int Short(int at) => _file[at] | (_file[at + 1] << 8);

    private int[] Colours(int packed)
    {
        int[] colours = new int[2 << (packed & 7)];

        for (int each = 0; each < colours.Length; each++, _at += 3)
        {
            colours[each] = unchecked((int)0xFF000000) | (_file[_at] << 16) | (_file[_at + 1] << 8) | _file[_at + 2];
        }

        return colours;
    }

    private void PastTheBlocks()
    {
        while (_file[_at++] is byte length and > 0)
        {
            _at += length;
        }
    }

    /// <summary>
    /// One picture as it is stored, as much of it as is on the GIF, or nothing
    /// when it is damaged or all of it is past an edge.
    /// </summary>
    private AGifsPictures.APatch? ThePatch(int at, int left, int top, int ofWide, int ofHigh)
    {
        Stored picture = _pictures[at];
        int wide = Math.Min(picture.Wide, ofWide - left);
        int high = Math.Min(picture.High, ofHigh - top);

        if (wide < 1 || high < 1 || AGifsPictures.IsBeyondDrawing((picture.Wide, picture.High)))
        {
            return null;
        }

        byte[] stored = new byte[picture.Wide * picture.High];
        int there = Unpacked(picture.At, stored);

        if (there == 0)
        {
            return null;
        }

        int[] pixels = new int[wide * high];

        for (int row = 0, from = 0; row < picture.High; row++, from += picture.Wide)
        {
            int goes = picture.Interlaced ? WhereARowGoes(row, picture.High) : row;

            for (int x = 0; goes < high && x < wide && from + x < there; x++)
            {
                int colour = stored[from + x];
                pixels[(goes * wide) + x] = colour == picture.Nothing ? 0
                    : colour < picture.Colours.Length ? picture.Colours[colour]
                    : unchecked((int)0xFF000000);
            }
        }

        return new AGifsPictures.APatch(pixels, left, top, wide, high, picture.Disposal);
    }

    /// <summary>Every eighth row first, then the ones between, then between those, and the odd ones last.</summary>
    private static int WhereARowGoes(int row, int high)
    {
        foreach ((int first, int step) in new[] { (0, 8), (4, 8), (2, 4), (1, 2) })
        {
            int rows = (high - first + step - 1) / step;

            if (row < rows)
            {
                return first + (row * step);
            }

            row -= rows;
        }

        return high;
    }

    /// <summary>A picture's colours by their numbers, and how many of them could be read.</summary>
    private int Unpacked(int at, byte[] into)
    {
        const int Most = 4096;
        int start = at < _file.Length ? _file[at++] : 0;

        if (start is < 1 or > 8)
        {
            return 0;
        }

        int clear = 1 << start, next = clear + 2, bits = start + 1, before = -1, filled = 0;
        int held = 0, holding = 0, left = 0;
        ushort[] follows = new ushort[Most];
        byte[] ends = new byte[Most], first = new byte[Most];
        int[] lengths = new int[Most];

        for (int each = 0; each < clear; each++)
        {
            ends[each] = first[each] = (byte)each;
            lengths[each] = 1;
        }

        while (filled < into.Length)
        {
            while (holding < bits)
            {
                if (left == 0)
                {
                    left = at < _file.Length ? _file[at++] : 0;

                    if (left == 0)
                    {
                        return filled;
                    }
                }

                if (at >= _file.Length)
                {
                    return filled;
                }

                held |= _file[at++] << holding;
                holding += 8;
                left--;
            }

            int code = held & ((1 << bits) - 1);
            held >>= bits;
            holding -= bits;

            if (code == clear)
            {
                (next, bits, before) = (clear + 2, start + 1, -1);
                continue;
            }

            if (code == clear + 1 || code > next || (code == next && before < 0))
            {
                return filled;
            }

            if (before >= 0 && next < Most)
            {
                follows[next] = (ushort)before;
                first[next] = first[before];
                ends[next] = code == next ? first[before] : first[code];
                lengths[next] = lengths[before] + 1;
                next++;

                if (next == 1 << bits && bits < 12)
                {
                    bits++;
                }
            }
            else if (code >= next)
            {
                return filled;
            }

            int length = lengths[code];

            for (int each = code, to = filled + length - 1; to >= filled; to--, each = follows[each])
            {
                if (to < into.Length)
                {
                    into[to] = ends[each];
                }
            }

            filled = Math.Min(into.Length, filled + length);
            before = code;
        }

        return filled;
    }
}
