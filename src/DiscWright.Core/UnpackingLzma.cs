namespace DiscWright.Core;

/// <summary>
/// Unpacks a list packed the way Inno Setup packs the one inside an
/// installer, so <see cref="TheSizeAGogGameTakes"/> can read it.
/// </summary>
/// <remarks>
/// <para>
/// Here because nothing that comes with .NET unpacks LZMA, and a disc maker
/// that has to be given another program's library to read one small list
/// is a bigger thing to keep than these lines. The method is the public
/// one, as its author Igor Pavlov wrote it down, and nothing in it is this
/// program's own idea.
/// </para>
/// <para>
/// It is given bytes out of somebody's download, which may be cut short or
/// may not be what they look like. So it never reads or writes outside what
/// it was given, never unpacks more than it was told it may, and answers
/// nothing unless the packing ends with its own end mark. Read on 18
/// December 2026 from the fifteen installers on the development PC: every
/// list ends with one.
/// </para>
/// </remarks>
public static class UnpackingLzma
{
    /// <summary>How many bytes say how a stream was packed, before the stream itself.</summary>
    public const int HowItWasPackedTakes = 5;

    private const int States = 12;
    private const int Top = 1 << 24;
    private const ushort Even = 1024;

    /// <summary>
    /// What was packed, or nothing when the bytes are not a whole LZMA
    /// stream that ends with its end mark.
    /// </summary>
    /// <param name="packed">
    /// The five bytes that say how it was packed, then the stream.
    /// </param>
    /// <param name="atMost">The most this may unpack to. More is nothing.</param>
    public static byte[]? Unpacked(ReadOnlySpan<byte> packed, int atMost)
    {
        if (packed.Length < HowItWasPackedTakes + 5 || packed[0] >= 9 * 5 * 5)
        {
            return null;
        }

        int lc = packed[0] % 9;
        int lp = packed[0] / 9 % 5;
        int pb = packed[0] / 45;

        Reader reader = new(packed[HowItWasPackedTakes..]);

        if (!reader.Begins())
        {
            return null;
        }

        ushort[] literals = Evens(0x300 << (lc + lp));
        ushort[] isMatch = Evens(States << 4);
        ushort[] isRep = Evens(States);
        ushort[] isRepG0 = Evens(States);
        ushort[] isRepG1 = Evens(States);
        ushort[] isRepG2 = Evens(States);
        ushort[] isRep0Long = Evens(States << 4);
        ushort[] slots = Evens(4 << 6);
        ushort[] aligned = Evens(1 << 4);
        ushort[] distances = Evens(1 + 128 - 14);
        Lengths lengths = new();
        Lengths repeated = new();

        byte[] made = new byte[Math.Min(Math.Max(atMost, 0), 1 << 16)];
        int at = 0;
        int state = 0;
        uint rep0 = 0, rep1 = 0, rep2 = 0, rep3 = 0;

        while (!reader.RanOut)
        {
            int posState = at & ((1 << pb) - 1);
            int length;

            if (reader.Bit(ref isMatch[(state << 4) + posState]) == 0)
            {
                int before = at > 0 ? made[at - 1] : 0;
                int from = 0x300 * (((at & ((1 << lp) - 1)) << lc) + (before >> (8 - lc)));
                int symbol = 1;

                if (state >= 7)
                {
                    if (rep0 >= (uint)at)
                    {
                        return null;
                    }

                    int matched = made[at - (int)rep0 - 1];

                    do
                    {
                        int matchBit = (matched >> 7) & 1;
                        matched <<= 1;
                        int bit = reader.Bit(ref literals[from + ((1 + matchBit) << 8) + symbol]);
                        symbol = (symbol << 1) | bit;

                        if (matchBit != bit)
                        {
                            break;
                        }
                    }
                    while (symbol < 0x100);
                }

                while (symbol < 0x100)
                {
                    symbol = (symbol << 1) | reader.Bit(ref literals[from + symbol]);
                }

                if (!Put(ref made, ref at, (byte)symbol, atMost))
                {
                    return null;
                }

                state = state < 4 ? 0 : state < 10 ? state - 3 : state - 6;

                continue;
            }

            if (reader.Bit(ref isRep[state]) != 0)
            {
                if (at == 0)
                {
                    return null;
                }

                if (reader.Bit(ref isRepG0[state]) == 0)
                {
                    if (reader.Bit(ref isRep0Long[(state << 4) + posState]) == 0)
                    {
                        if (rep0 >= (uint)at || !Put(ref made, ref at, made[at - (int)rep0 - 1], atMost))
                        {
                            return null;
                        }

                        state = state < 7 ? 9 : 11;

                        continue;
                    }
                }
                else
                {
                    uint distance;

                    if (reader.Bit(ref isRepG1[state]) == 0)
                    {
                        distance = rep1;
                    }
                    else
                    {
                        if (reader.Bit(ref isRepG2[state]) == 0)
                        {
                            distance = rep2;
                        }
                        else
                        {
                            distance = rep3;
                            rep3 = rep2;
                        }

                        rep2 = rep1;
                    }

                    rep1 = rep0;
                    rep0 = distance;
                }

                length = repeated.Read(ref reader, posState);
                state = state < 7 ? 8 : 11;
            }
            else
            {
                rep3 = rep2;
                rep2 = rep1;
                rep1 = rep0;

                length = lengths.Read(ref reader, posState);
                state = state < 7 ? 7 : 10;

                int slot = reader.Tree(slots, Math.Min(length, 3) << 6, 6);

                if (slot < 4)
                {
                    rep0 = (uint)slot;
                }
                else
                {
                    int direct = (slot >> 1) - 1;

                    rep0 = (uint)(2 | (slot & 1)) << direct;

                    if (slot < 14)
                    {
                        rep0 += (uint)reader.TreeBackwards(distances, (int)rep0 - slot, direct);
                    }
                    else
                    {
                        rep0 += reader.Straight(direct - 4) << 4;
                        rep0 += (uint)reader.TreeBackwards(aligned, 0, 4);
                    }
                }

                // The end mark: a distance no stream can really have.
                if (rep0 == 0xFFFFFFFF)
                {
                    return reader.RanOut ? null : made[..at];
                }
            }

            if (rep0 >= (uint)at)
            {
                return null;
            }

            for (length += 2; length > 0; length--)
            {
                if (!Put(ref made, ref at, made[at - (int)rep0 - 1], atMost))
                {
                    return null;
                }
            }
        }

        // It stopped before its end mark: cut short, or not LZMA at all.
        return null;
    }

    private static ushort[] Evens(int howMany)
    {
        ushort[] chances = new ushort[howMany];

        Array.Fill(chances, Even);

        return chances;
    }

    private static bool Put(ref byte[] made, ref int at, byte value, int atMost)
    {
        if (at >= atMost)
        {
            return false;
        }

        if (at == made.Length)
        {
            Array.Resize(ref made, (int)Math.Min((long)made.Length * 2, atMost));
        }

        made[at++] = value;

        return true;
    }

    /// <summary>The lengths of what is repeated, as the packing keeps them.</summary>
    private sealed class Lengths
    {
        private readonly ushort[] _choice = Evens(2);
        private readonly ushort[] _low = Evens(16 << 3);
        private readonly ushort[] _mid = Evens(16 << 3);
        private readonly ushort[] _high = Evens(1 << 8);

        public int Read(ref Reader reader, int posState)
        {
            if (reader.Bit(ref _choice[0]) == 0)
            {
                return reader.Tree(_low, posState << 3, 3);
            }

            if (reader.Bit(ref _choice[1]) == 0)
            {
                return 8 + reader.Tree(_mid, posState << 3, 3);
            }

            return 16 + reader.Tree(_high, 0, 8);
        }
    }

    /// <summary>
    /// Reads the packed bytes a bit at a time. Past their end it reads
    /// nothing and says so, and never looks outside what it was given.
    /// </summary>
    private ref struct Reader(ReadOnlySpan<byte> packed)
    {
        private readonly ReadOnlySpan<byte> _packed = packed;
        private int _at;
        private uint _range;
        private uint _code;

        public bool RanOut { get; private set; }

        public bool Begins()
        {
            if (_packed.Length < 5 || _packed[0] != 0)
            {
                return false;
            }

            _at = 1;
            _range = 0xFFFFFFFF;

            for (int n = 0; n < 4; n++)
            {
                _code = (_code << 8) | Next();
            }

            return true;
        }

        public int Bit(ref ushort chance)
        {
            uint bound = (_range >> 11) * chance;
            int bit;

            if (_code < bound)
            {
                _range = bound;
                chance += (ushort)((2048 - chance) >> 5);
                bit = 0;
            }
            else
            {
                _range -= bound;
                _code -= bound;
                chance -= (ushort)(chance >> 5);
                bit = 1;
            }

            Level();

            return bit;
        }

        public uint Straight(int howMany)
        {
            uint read = 0;

            for (; howMany > 0; howMany--)
            {
                _range >>= 1;
                _code -= _range;

                uint under = 0 - (_code >> 31);

                _code += _range & under;
                Level();
                read = (read << 1) + under + 1;
            }

            return read;
        }

        public int Tree(ushort[] chances, int from, int bits)
        {
            int m = 1;

            for (int n = 0; n < bits; n++)
            {
                m = (m << 1) + Bit(ref chances[from + m]);
            }

            return m - (1 << bits);
        }

        public int TreeBackwards(ushort[] chances, int from, int bits)
        {
            int m = 1;
            int read = 0;

            for (int n = 0; n < bits; n++)
            {
                int bit = Bit(ref chances[from + m]);

                m = (m << 1) + bit;
                read |= bit << n;
            }

            return read;
        }

        private void Level()
        {
            if (_range < Top)
            {
                _range <<= 8;
                _code = (_code << 8) | Next();
            }
        }

        private uint Next()
        {
            if (_at >= _packed.Length)
            {
                RanOut = true;

                return 0;
            }

            return _packed[_at++];
        }
    }
}
