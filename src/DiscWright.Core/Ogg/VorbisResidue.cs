namespace DiscWright.Core.Ogg;

/// <summary>What is fine in how loud each pitch is, on top of the floor's rough shape.</summary>
internal sealed class VorbisResidue
{
    private readonly int _kind;
    private readonly int _begin;
    private readonly int _end;
    private readonly int _size;
    private readonly int _classes;
    private readonly int _classBook;
    private readonly int[] _books;

    internal VorbisResidue(VorbisBits bits, VorbisBook[] books)
    {
        _kind = (int)bits.Read(16);
        _begin = (int)bits.Read(24);
        _end = (int)bits.Read(24);
        _size = (int)bits.Read(24) + 1;
        _classes = (int)bits.Read(6) + 1;
        _classBook = (int)bits.Read(8);
        _books = new int[_classes * 8];

        if (_kind > 2 || _end < _begin || _classBook >= books.Length || books[_classBook].Dimensions == 0)
        {
            throw Wrong();
        }

        int[] passes = new int[_classes];

        for (int each = 0; each < _classes; each++)
        {
            passes[each] = (int)bits.Read(3);

            if (bits.Bit())
            {
                passes[each] |= (int)bits.Read(5) << 3;
            }
        }

        for (int each = 0; each < _books.Length; each++)
        {
            _books[each] = -1;

            if ((passes[each / 8] & (1 << (each % 8))) == 0)
            {
                continue;
            }

            int book = (int)bits.Read(8);

            if (book >= books.Length || !books[book].HasValues || _size % books[book].Dimensions != 0)
            {
                throw Wrong();
            }

            _books[each] = book;
        }

        if (bits.Over)
        {
            throw Wrong();
        }
    }

    private static InvalidDataException Wrong() => new("What it says about how it was packed cannot be read.");

    /// <summary>Reads the channels of one group, each half a block long, and adds to what they hold.</summary>
    internal void Read(VorbisBits bits, VorbisBook[] books, float[][] channels, bool[] silent, int half)
    {
        if (silent.All(each => each))
        {
            return;
        }

        if (_kind != 2)
        {
            Read(bits, books, channels, silent, half, _kind == 0);
            return;
        }

        // All the channels as one, a pitch of each in turn.
        float[] together = new float[half * channels.Length];
        Read(bits, books, [together], [false], together.Length, inSteps: false);

        for (int channel = 0; channel < channels.Length; channel++)
        {
            float[] own = channels[channel];

            for (int each = 0, from = channel; each < half; each++, from += channels.Length)
            {
                own[each] = together[from];
            }
        }
    }

    private void Read(VorbisBits bits, VorbisBook[] books, float[][] channels, bool[] silent, int length, bool inSteps)
    {
        int begin = Math.Min(_begin, length);
        int parts = (Math.Min(_end, length) - begin) / _size;
        VorbisBook classBook = books[_classBook];
        int atOnce = classBook.Dimensions;
        int[][] classes = [.. channels.Select(_ => new int[parts + atOnce])];

        for (int pass = 0; pass < 8; pass++)
        {
            for (int part = 0; part < parts;)
            {
                if (pass == 0)
                {
                    for (int channel = 0; channel < channels.Length; channel++)
                    {
                        if (silent[channel])
                        {
                            continue;
                        }

                        int said = classBook.Next(bits);

                        if (said < 0)
                        {
                            return;
                        }

                        for (int each = atOnce - 1; each >= 0; each--)
                        {
                            classes[channel][part + each] = said % _classes;
                            said /= _classes;
                        }
                    }
                }

                for (int each = 0; each < atOnce && part < parts; each++, part++)
                {
                    for (int channel = 0; channel < channels.Length; channel++)
                    {
                        int book = silent[channel] ? -1 : _books[(classes[channel][part] * 8) + pass];

                        if (book >= 0 && !APart(bits, books[book], channels[channel].AsSpan(begin + (part * _size), _size), inSteps))
                        {
                            return;
                        }
                    }
                }
            }
        }
    }

    private static bool APart(VorbisBits bits, VorbisBook book, Span<float> into, bool inSteps)
    {
        int dimensions = book.Dimensions;
        int many = into.Length / dimensions;

        for (int each = 0; each < many; each++)
        {
            int entry = book.Next(bits);

            if (entry < 0)
            {
                return false;
            }

            ReadOnlySpan<float> values = book.ValuesOf(entry);

            if (inSteps)
            {
                for (int which = 0; which < dimensions; which++)
                {
                    into[each + (which * many)] += values[which];
                }
            }
            else
            {
                Span<float> here = into.Slice(each * dimensions, dimensions);

                for (int which = 0; which < here.Length; which++)
                {
                    here[which] += values[which];
                }
            }
        }

        return true;
    }
}
