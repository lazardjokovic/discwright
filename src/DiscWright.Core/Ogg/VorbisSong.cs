namespace DiscWright.Core.Ogg;

/// <summary>
/// One sound: how it was packed, read from its first three packets, and then
/// its blocks, each laid over the end of the one before.
/// </summary>
internal sealed class VorbisSong
{
    private sealed record AMapping((int Loud, int Turned)[] Pairs, int[] GroupOf, (int Floor, int Residue)[] Groups);

    private readonly int[] _sizes = new int[2];
    private readonly VorbisTransform[] _transforms = new VorbisTransform[2];
    private readonly Dictionary<int, float[]> _slopes = [];
    private readonly VorbisBits _bits = new();

    private VorbisBook[] _books = [];
    private VorbisFloor[] _floors = [];
    private VorbisResidue[] _residues = [];
    private AMapping[] _mappings = [];
    private (bool Long, int Mapping)[] _modes = [];

    private readonly float[][] _pitches;
    private readonly float[][] _shapes;
    private readonly float[][] _block;
    private readonly float[][] _before;
    private readonly bool[] _silent;
    private int _sizeBefore;

    internal int Channels { get; }

    internal int Rate { get; }

    /// <summary>What a block became: <see cref="Ready"/> samples of each channel.</summary>
    internal float[][] Sound { get; }

    internal int Ready { get; private set; }

    internal VorbisSong(byte[] head)
    {
        _bits.Begin(head, 7);
        uint version = _bits.Read(32);
        Channels = (int)_bits.Read(8);
        uint rate = _bits.Read(32);
        _bits.Read(32);
        _bits.Read(32);
        _bits.Read(32);
        int small = (int)_bits.Read(4);
        int large = (int)_bits.Read(4);

        if (_bits.Over || version != 0 || Channels is 0 or > 8 || rate is < 1000 or > 200_000 || small < 6 || large > 13 || small > large)
        {
            throw Wrong();
        }

        Rate = (int)rate;
        _sizes[0] = 1 << small;
        _sizes[1] = 1 << large;
        _transforms[0] = new VorbisTransform(_sizes[0]);
        _transforms[1] = small == large ? _transforms[0] : new VorbisTransform(_sizes[1]);
        _slopes[_sizes[0] / 2] = ASlope(_sizes[0] / 2);
        _slopes[_sizes[1] / 2] = ASlope(_sizes[1] / 2);

        float[][] Each(int length) => [.. Enumerable.Range(0, Channels).Select(_ => new float[length])];
        _pitches = Each(_sizes[1] / 2);
        _shapes = Each(_sizes[1] / 2);
        _block = Each(_sizes[1]);
        _before = Each(_sizes[1] / 2);
        Sound = Each(_sizes[1] / 2);
        _silent = new bool[Channels];
    }

    private static InvalidDataException Wrong() => new("What it says about how it was packed cannot be read.");

    // How a block comes in over the one before. The way out is the same, back
    // to front, and the two together are always as loud as one.
    private static float[] ASlope(int length)
    {
        float[] slope = new float[length];

        for (int each = 0; each < length; each++)
        {
            double part = Math.Sin((each + 0.5) / length * (Math.PI / 2));
            slope[each] = (float)Math.Sin(Math.PI / 2 * part * part);
        }

        return slope;
    }

    /// <summary>The third packet, with the books and everything read by them.</summary>
    internal void TakeTheBooks(byte[] packet)
    {
        if (!packet.AsSpan().StartsWith("\u0005vorbis"u8))
        {
            throw Wrong();
        }

        _bits.Begin(packet, 7);
        long values = 0;

        _books = new VorbisBook[_bits.Read(8) + 1];

        for (int each = 0; each < _books.Length; each++)
        {
            _books[each] = new VorbisBook(_bits, ref values);
        }

        for (uint times = _bits.Read(6) + 1; times > 0; times--)
        {
            if (_bits.Read(16) != 0)
            {
                throw Wrong();
            }
        }

        _floors = new VorbisFloor[_bits.Read(6) + 1];

        for (int each = 0; each < _floors.Length; each++)
        {
            _floors[each] = new VorbisFloor(_bits, _books);
        }

        _residues = new VorbisResidue[_bits.Read(6) + 1];

        for (int each = 0; each < _residues.Length; each++)
        {
            _residues[each] = new VorbisResidue(_bits, _books);
        }

        _mappings = new AMapping[_bits.Read(6) + 1];

        for (int each = 0; each < _mappings.Length; each++)
        {
            _mappings[each] = ReadAMapping();
        }

        _modes = new (bool, int)[_bits.Read(6) + 1];

        for (int each = 0; each < _modes.Length; each++)
        {
            bool isLong = _bits.Bit();

            if (_bits.Read(32) != 0)
            {
                throw Wrong();
            }

            _modes[each] = (isLong, Below(_bits.Read(8), _mappings.Length));
        }

        if (!_bits.Bit() || _bits.Over)
        {
            throw Wrong();
        }
    }

    private static int Below(uint which, int many) => which < many ? (int)which : throw Wrong();

    private AMapping ReadAMapping()
    {
        if (_bits.Read(16) != 0)
        {
            throw Wrong();
        }

        int groups = _bits.Bit() ? (int)_bits.Read(4) + 1 : 1;
        (int Loud, int Turned)[] pairs = _bits.Bit() ? new (int, int)[_bits.Read(8) + 1] : [];
        int wide = VorbisBits.BitsFor(Channels - 1);

        for (int each = 0; each < pairs.Length; each++)
        {
            pairs[each] = (Below(_bits.Read(wide), Channels), Below(_bits.Read(wide), Channels));

            if (pairs[each].Loud == pairs[each].Turned)
            {
                throw Wrong();
            }
        }

        if (_bits.Read(2) != 0)
        {
            throw Wrong();
        }

        int[] groupOf = new int[Channels];

        for (int each = 0; each < Channels && groups > 1; each++)
        {
            groupOf[each] = Below(_bits.Read(4), groups);
        }

        (int, int)[] read = new (int, int)[groups];

        for (int each = 0; each < groups; each++)
        {
            _bits.Read(8);
            read[each] = (Below(_bits.Read(8), _floors.Length), Below(_bits.Read(8), _residues.Length));
        }

        return new AMapping(pairs, groupOf, read);
    }

    /// <summary>One block. The first of a sound gives nothing: there is nothing to lay it over.</summary>
    internal void Take(byte[] packet)
    {
        Ready = 0;
        _bits.Begin(packet);

        // Not a block of sound, or one with nothing in it.
        if (_bits.Bit() || _bits.Over)
        {
            return;
        }

        int which = (int)_bits.Read(VorbisBits.BitsFor(_modes.Length - 1));

        if (which >= _modes.Length)
        {
            return;
        }

        (bool isLong, int by) = _modes[which];

        if (isLong)
        {
            // Whether its neighbours are long. The blocks say it themselves.
            _bits.Read(2);
        }

        if (_bits.Over)
        {
            return;
        }

        int size = _sizes[isLong ? 1 : 0];
        Unpack(_mappings[by], size / 2);

        for (int channel = 0; channel < Channels; channel++)
        {
            if (_silent[channel])
            {
                _block[channel].AsSpan(0, size).Clear();
            }
            else
            {
                _transforms[isLong ? 1 : 0].Run(_pitches[channel], _block[channel]);
            }

            LayOver(channel, size);
        }

        Ready = _sizeBefore == 0 ? 0 : (_sizeBefore + size) / 4;
        _sizeBefore = size;
    }

    private void Unpack(AMapping by, int half)
    {
        for (int channel = 0; channel < Channels; channel++)
        {
            _pitches[channel].AsSpan(0, half).Clear();
            _silent[channel] = !_floors[by.Groups[by.GroupOf[channel]].Floor].Read(_bits, _books, _shapes[channel].AsSpan(0, half));
        }

        bool[] nothingFine = [.. _silent];

        // One of a pair is half of the other, so both are read when either is.
        foreach ((int loud, int turned) in by.Pairs)
        {
            nothingFine[loud] = nothingFine[turned] = nothingFine[loud] && nothingFine[turned];
        }

        for (int group = 0; group < by.Groups.Length; group++)
        {
            int[] these = [.. Enumerable.Range(0, Channels).Where(channel => by.GroupOf[channel] == group)];

            if (these.Length > 0)
            {
                _residues[by.Groups[group].Residue].Read(
                    _bits, _books, [.. these.Select(channel => _pitches[channel])], [.. these.Select(channel => nothingFine[channel])], half);
            }
        }

        for (int each = by.Pairs.Length - 1; each >= 0; each--)
        {
            Unpair(_pitches[by.Pairs[each].Loud].AsSpan(0, half), _pitches[by.Pairs[each].Turned].AsSpan(0, half));
        }

        for (int channel = 0; channel < Channels; channel++)
        {
            Span<float> pitches = _pitches[channel].AsSpan(0, half);
            ReadOnlySpan<float> shape = _shapes[channel].AsSpan(0, half);

            for (int each = 0; each < half && !_silent[channel]; each++)
            {
                pitches[each] *= shape[each];
            }
        }
    }

    private static void Unpair(Span<float> loud, Span<float> turned)
    {
        for (int each = 0; each < loud.Length; each++)
        {
            float one = loud[each];
            float other = turned[each];
            float less = one > 0 ? one - other : one + other;
            (loud[each], turned[each]) = other > 0 ? (one, less) : (one > 0 ? one + other : one - other, one);
        }
    }

    // From the middle of the block before to the middle of this one.
    private void LayOver(int channel, int size)
    {
        float[] block = _block[channel];
        float[] before = _before[channel];

        if (_sizeBefore != 0)
        {
            Span<float> sound = Sound[channel].AsSpan(0, (_sizeBefore + size) / 4);
            int overlap = Math.Min(_sizeBefore, size) / 2;
            int begins = (_sizeBefore / 4) - (overlap / 2);
            int back = (size / 2) - sound.Length;
            float[] slope = _slopes[overlap];

            before.AsSpan(0, begins).CopyTo(sound);

            for (int each = 0; each < overlap; each++)
            {
                sound[begins + each] = (before[begins + each] * slope[overlap - 1 - each]) + (block[back + begins + each] * slope[each]);
            }

            block.AsSpan(back + begins + overlap, sound.Length - begins - overlap).CopyTo(sound[(begins + overlap)..]);
        }

        block.AsSpan(size / 2, size / 2).CopyTo(before);
    }
}
