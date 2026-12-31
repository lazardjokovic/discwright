namespace DiscWright.Core.Ogg;

/// <summary>
/// The rough shape of how loud each pitch is, drawn as straight lines between
/// a few points. What is fine in it comes from the residue.
/// </summary>
internal sealed class VorbisFloor
{
    private static readonly int[] Ranges = [256, 128, 86, 64];

    // 140 decibels in 256 even steps, from the format.
    private static readonly float[] Loud =
        [.. Enumerable.Range(1, 256).Select(step => (float)Math.Pow(10, (7 * step / 256.0) - 7))];

    private sealed record AClass(int Dimensions, int Bits, int Master, int[] Books);

    private readonly int[] _partitions;
    private readonly AClass[] _classes;
    private readonly int _multiplier;
    private readonly int[] _x;
    private readonly int[] _inOrder;
    private readonly int[] _low;
    private readonly int[] _high;
    private readonly int[] _y;
    private readonly bool[] _used;

    internal VorbisFloor(VorbisBits bits, VorbisBook[] books)
    {
        uint kind = bits.Read(16);

        if (kind == 0)
        {
            throw new InvalidDataException("It was packed the way of the year 2000, which nothing has written since.");
        }

        if (kind != 1)
        {
            throw Wrong();
        }

        _partitions = new int[bits.Read(5)];

        for (int each = 0; each < _partitions.Length; each++)
        {
            _partitions[each] = (int)bits.Read(4);
        }

        _classes = new AClass[_partitions.Length == 0 ? 0 : _partitions.Max() + 1];

        for (int each = 0; each < _classes.Length; each++)
        {
            int dimensions = (int)bits.Read(3) + 1;
            int wide = (int)bits.Read(2);
            int master = wide == 0 ? -1 : ABook(bits.Read(8), books);
            int[] own = new int[1 << wide];

            for (int which = 0; which < own.Length; which++)
            {
                uint said = bits.Read(8);
                own[which] = said == 0 ? -1 : ABook(said - 1, books);
            }

            _classes[each] = new AClass(dimensions, wide, master, own);
        }

        _multiplier = (int)bits.Read(2) + 1;
        int range = (int)bits.Read(4);
        List<int> x = [0, 1 << range];

        foreach (int which in _partitions)
        {
            for (int each = 0; each < _classes[which].Dimensions; each++)
            {
                x.Add((int)bits.Read(range));
            }
        }

        if (bits.Over || x.Distinct().Count() != x.Count)
        {
            throw Wrong();
        }

        _x = [.. x];
        _y = new int[_x.Length];
        _used = new bool[_x.Length];
        _inOrder = [.. Enumerable.Range(0, _x.Length).OrderBy(each => _x[each])];
        _low = new int[_x.Length];
        _high = new int[_x.Length];

        for (int each = 2; each < _x.Length; each++)
        {
            _low[each] = Enumerable.Range(0, each).Where(other => _x[other] < _x[each]).MaxBy(other => _x[other]);
            _high[each] = Enumerable.Range(0, each).Where(other => _x[other] > _x[each]).MinBy(other => _x[other]);
        }
    }

    private static InvalidDataException Wrong() => new("What it says about how it was packed cannot be read.");

    private static int ABook(uint which, VorbisBook[] books) => which < books.Length ? (int)which : throw Wrong();

    /// <summary>Reads one channel's shape and draws it, or says that the channel is silent.</summary>
    internal bool Read(VorbisBits bits, VorbisBook[] books, Span<float> shape)
    {
        if (!bits.Bit())
        {
            return false;
        }

        int range = Ranges[_multiplier - 1];
        _y[0] = (int)bits.Read(VorbisBits.BitsFor(range - 1));
        _y[1] = (int)bits.Read(VorbisBits.BitsFor(range - 1));
        int at = 2;

        foreach (int which in _partitions)
        {
            AClass one = _classes[which];
            int chosen = one.Bits == 0 ? 0 : books[one.Master].Next(bits);

            for (int each = 0; each < one.Dimensions; each++)
            {
                int book = one.Books[chosen & ((1 << one.Bits) - 1)];
                chosen >>= one.Bits;
                _y[at++] = book < 0 ? 0 : books[book].Next(bits);
            }
        }

        // A packet that ends in here has no sound in this channel.
        if (bits.Over)
        {
            return false;
        }

        Settle(range);
        Draw(shape);
        return true;
    }

    // Each point was written as how far it is from the line between its
    // neighbours, folded so that small distances are small numbers.
    private void Settle(int range)
    {
        _used[0] = _used[1] = true;

        for (int each = 2; each < _x.Length; each++)
        {
            int low = _low[each];
            int high = _high[each];
            int guess = Between(_x[low], _y[low], _x[high], _y[high], _x[each]);
            int said = _y[each];
            int above = range - guess;
            int room = 2 * Math.Min(above, guess);

            _used[each] = said != 0;
            _y[each] = guess;

            if (said == 0)
            {
                continue;
            }

            _used[low] = _used[high] = true;

            _y[each] = said >= room
                ? above > guess ? said : guess - said + above - 1
                : (said & 1) != 0 ? guess - ((said + 1) / 2) : guess + (said / 2);
        }
    }

    private static int Between(int x0, int y0, int x1, int y1, int x)
    {
        int up = y1 - y0;
        int off = Math.Abs(up) * (x - x0) / (x1 - x0);
        return up < 0 ? y0 - off : y0 + off;
    }

    private void Draw(Span<float> shape)
    {
        int fromX = 0;
        int fromY = _y[0] * _multiplier;

        foreach (int each in _inOrder.AsSpan(1))
        {
            if (!_used[each])
            {
                continue;
            }

            int toY = _y[each] * _multiplier;
            ALine(fromX, fromY, _x[each], toY, shape);
            fromX = _x[each];
            fromY = toY;
        }

        if (fromX < shape.Length)
        {
            shape[fromX..].Fill(Loudness(fromY));
        }
    }

    private static float Loudness(int step) => Loud[Math.Clamp(step, 0, 255)];

    // The whole numbers the format draws a line with. One a step off is heard
    // as a small buzz, so it is not to be drawn any other way.
    private static void ALine(int x0, int y0, int x1, int y1, Span<float> shape)
    {
        int up = y1 - y0;
        int along = x1 - x0;
        int whole = up / along;
        int left = Math.Abs(up) - Math.Abs(whole * along);
        int more = up < 0 ? whole - 1 : whole + 1;
        int off = 0;
        int y = y0;

        for (int x = x0; x < Math.Min(x1, shape.Length); x++)
        {
            shape[x] = Loudness(y);
            off += left;

            if (off >= along)
            {
                off -= along;
                y += more;
            }
            else
            {
                y += whole;
            }
        }
    }
}
