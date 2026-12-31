namespace DiscWright.Core.Ogg;

/// <summary>One of a sound's books: short codes, and what each stands for.</summary>
internal sealed class VorbisBook
{
    private const int Quick = 10;

    // Codes no longer than Quick, answered at once: what it is, and its length.
    private readonly int[] _quick = new int[1 << Quick];

    // The rest are walked, two ways on from every place.
    private readonly List<int> _ways = [0, 0];

    private readonly float[] _values = [];

    internal int Dimensions { get; }

    internal int Entries { get; }

    internal bool HasValues => _values.Length > 0;

    internal VorbisBook(VorbisBits bits, ref long valuesInAll)
    {
        if (bits.Read(24) != 0x564342)
        {
            throw Wrong();
        }

        Dimensions = (int)bits.Read(16);
        Entries = (int)bits.Read(24);

        if (VorbisBits.BitsFor(Dimensions) + VorbisBits.BitsFor(Entries) > 24)
        {
            throw Wrong();
        }

        GiveCodes(Lengths(bits));

        uint kind = bits.Read(4);

        if (kind > 2)
        {
            throw Wrong();
        }

        if (kind != 0)
        {
            _values = Values(bits, kind == 1, ref valuesInAll);
        }

        if (bits.Over)
        {
            throw Wrong();
        }
    }

    private static InvalidDataException Wrong() => new("What it says about how it was packed cannot be read.");

    private byte[] Lengths(VorbisBits bits)
    {
        byte[] lengths = new byte[Entries];

        if (bits.Bit())
        {
            int length = (int)bits.Read(5) + 1;

            for (int at = 0; at < Entries; length++)
            {
                int many = (int)bits.Read(VorbisBits.BitsFor(Entries - at));

                if (length > 32 || many > Entries - at)
                {
                    throw Wrong();
                }

                lengths.AsSpan(at, many).Fill((byte)length);
                at += many;
            }

            return lengths;
        }

        bool someAreLeftOut = bits.Bit();

        for (int each = 0; each < Entries && !bits.Over; each++)
        {
            lengths[each] = someAreLeftOut && !bits.Bit() ? (byte)0 : (byte)(bits.Read(5) + 1);
        }

        return lengths;
    }

    // The lowest free code of its length goes to each in turn.
    private void GiveCodes(byte[] lengths)
    {
        uint[] free = new uint[34];
        int used = lengths.Count(each => each > 0);

        for (int each = 0; each < lengths.Length; each++)
        {
            int length = lengths[each];

            if (length == 0)
            {
                continue;
            }

            uint code = free[length];
            uint given = code;

            if (length < 32 && code >> length != 0)
            {
                throw Wrong();
            }

            for (int at = length; at > 0; at--)
            {
                if ((free[at] & 1) != 0)
                {
                    free[at] = at == 1 ? free[1] + 1 : free[at - 1] << 1;
                    break;
                }

                free[at]++;
            }

            for (int at = length + 1; at < 33 && free[at] >> 1 == code; at++)
            {
                code = free[at];
                free[at] = free[at - 1] << 1;
            }

            Put(given, length, each, theOnlyOne: used == 1);
        }
    }

    private void Put(uint code, int length, int entry, bool theOnlyOne)
    {
        if (theOnlyOne)
        {
            // A book of one thing: whatever the bit says, it is that.
            Array.Fill(_quick, (entry << 6) | length);
            return;
        }

        if (length <= Quick)
        {
            // Read the lowest bit first, and the code is written highest first.
            int turned = 0;

            for (int bit = 0; bit < length; bit++)
            {
                turned |= (int)((code >> (length - 1 - bit)) & 1) << bit;
            }

            for (int each = turned; each < _quick.Length; each += 1 << length)
            {
                _quick[each] = (entry << 6) | length;
            }

            return;
        }

        int place = 0;

        for (int bit = length - 1; bit > 0; bit--)
        {
            int way = (place * 2) + (int)((code >> bit) & 1);

            if (_ways[way] == 0)
            {
                _ways[way] = _ways.Count / 2;
                _ways.Add(0);
                _ways.Add(0);
            }

            place = _ways[way];
        }

        _ways[(place * 2) + (int)(code & 1)] = ~entry;
    }

    /// <summary>What the next code stands for, or -1 when the packet is over.</summary>
    internal int Next(VorbisBits bits)
    {
        int quick = _quick[bits.Peek(Quick)];

        if (quick != 0)
        {
            bits.Pass(quick & 63);
            return bits.Over ? -1 : quick >> 6;
        }

        uint ahead = bits.Peek(32);
        int place = 0;

        for (int bit = 0; bit < 32; bit++)
        {
            place = _ways[(place * 2) + (int)((ahead >> bit) & 1)];

            if (place == 0)
            {
                break;
            }

            if (place < 0)
            {
                bits.Pass(bit + 1);
                return bits.Over ? -1 : ~place;
            }
        }

        // Not a code of this book. What is left of the packet cannot be read.
        bits.Pass(64);
        return -1;
    }

    /// <summary>The numbers an entry stands for, one for each dimension.</summary>
    internal ReadOnlySpan<float> ValuesOf(int entry) => _values.AsSpan(entry * Dimensions, Dimensions);

    private float[] Values(VorbisBits bits, bool shared, ref long valuesInAll)
    {
        float least = Number(bits.Read(32));
        float step = Number(bits.Read(32));
        int width = (int)bits.Read(4) + 1;
        bool eachOnTheLast = bits.Bit();
        long all = (long)Entries * Dimensions;
        valuesInAll += all;

        // Real sounds have a few hundred thousand. Books made to be big are
        // a few bytes in the file and would take the memory of the PC.
        if (valuesInAll > 16_000_000 || Dimensions == 0)
        {
            throw Wrong();
        }

        int many = shared ? HowManyShared() : (int)all;
        float[] steps = new float[many];

        for (int each = 0; each < many && !bits.Over; each++)
        {
            steps[each] = (bits.Read(width) * step) + least;
        }

        if (!shared && !eachOnTheLast)
        {
            return steps;
        }

        float[] values = new float[all];

        for (int entry = 0; entry < Entries; entry++)
        {
            float last = 0;
            long over = 1;

            for (int each = 0; each < Dimensions; each++)
            {
                float value = last + (shared ? steps[(int)(entry / over % many)] : steps[(entry * Dimensions) + each]);
                values[(entry * Dimensions) + each] = value;
                last = eachOnTheLast ? value : 0;
                over = Math.Min(over * many, int.MaxValue);
            }
        }

        return values;
    }

    // The most steps that, one for each dimension, are no more than the entries.
    private int HowManyShared()
    {
        int many = 0;

        while (Fits(many + 1))
        {
            many++;
        }

        return many;

        bool Fits(int steps)
        {
            long all = 1;

            for (int each = 0; each < Dimensions && all <= Entries && steps > 1; each++)
            {
                all *= steps;
            }

            return all <= Entries && steps <= Entries;
        }
    }

    // The format's own way of writing a number: 21 bits, and ten for how big.
    private static float Number(uint packed)
    {
        double value = packed & 0x1FFFFF;
        int power = (int)((packed >> 21) & 0x3FF) - 788;
        float number = (float)Math.ScaleB((packed & 0x80000000) != 0 ? -value : value, power);

        return float.IsFinite(number) ? number : throw Wrong();
    }
}
