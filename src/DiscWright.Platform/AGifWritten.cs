namespace DiscWright.Platform;

/// <summary>
/// An animated GIF written from pictures this program holds as pixels, and
/// from nothing else.
/// </summary>
/// <remarks>
/// <para>
/// Every picture of a menu's design is written again from its pixels before
/// the menu's old engine is let near it (see
/// <see cref="PicturesThePageAsksFor"/>). GDI+ writes a GIF's first picture
/// and no more, so an animated GIF somebody added to a menu stood still in
/// the page that arranges, in Try it and on the disc: xniwo, discwright#98,
/// 12 December 2026. Nothing in Windows writes the timing and the looping of
/// an animated GIF either, so this does, the whole file, byte by byte.
/// </para>
/// <para>
/// Each picture is written whole, the size of the GIF, with a table of its
/// own colours, and cleared away before the next where any of it is
/// see-through. Bigger than the file somebody made, which stores only what
/// changed, and nothing of theirs but the pixels is in it.
/// </para>
/// </remarks>
internal static class AGifWritten
{
    /// <summary>One picture of the animation: its pixels, a row after a row, as alpha, red, green and blue in one number each.</summary>
    /// <param name="Pixels">Width times height of them.</param>
    /// <param name="Hundredths">How long it shows, in hundredths of a second.</param>
    internal sealed record APicture(int[] Pixels, int Hundredths);

    /// <summary>The file.</summary>
    /// <param name="width">How wide every picture is.</param>
    /// <param name="height">How high.</param>
    /// <param name="pictures">The pictures, in turn.</param>
    /// <param name="loops">How many times it plays: nought for ever, one for once.</param>
    internal static byte[] Of(int width, int height, IReadOnlyList<APicture> pictures, int loops)
    {
        using MemoryStream file = new();

        file.Write("GIF89a"u8);
        Short(file, width);
        Short(file, height);

        // No table of colours for the whole file, no background, square pixels.
        file.Write([0x70, 0, 0]);

        // Once is what a GIF does that says nothing, so nothing is said.
        if (loops != 1)
        {
            file.Write([0x21, 0xFF, 11]);
            file.Write("NETSCAPE2.0"u8);
            file.Write([3, 1]);
            Short(file, Math.Clamp(loops, 0, 65535));
            file.WriteByte(0);
        }

        foreach (APicture picture in pictures)
        {
            (byte[] colours, byte[] indices, bool seeThrough) = Indexed(picture.Pixels);
            int bits = 1;

            while ((1 << bits) < colours.Length / 3)
            {
                bits++;
            }

            // Cleared away before the next when any of it is see-through, or
            // the last picture would show through this one's holes.
            file.Write([0x21, 0xF9, 4, (byte)((seeThrough ? 2 << 2 : 1 << 2) | (seeThrough ? 1 : 0))]);
            Short(file, Math.Clamp(picture.Hundredths, 0, 65535));
            file.Write([0, 0]);

            file.WriteByte(0x2C);
            Short(file, 0);
            Short(file, 0);
            Short(file, width);
            Short(file, height);
            file.WriteByte((byte)(0x80 | (bits - 1)));

            file.Write(colours);
            file.Write(new byte[((1 << bits) * 3) - colours.Length]);

            Squeezed(file, indices, Math.Max(2, bits));
        }

        file.WriteByte(0x3B);
        return file.ToArray();
    }

    /// <summary>
    /// A picture as a table of colours and which of them each pixel is. The
    /// first colour is the see-through one when any pixel is.
    /// </summary>
    /// <remarks>
    /// A GIF's picture has 256 colours at most, and one somebody made has no
    /// more in any one picture. Laid one on another they can come to more, so
    /// the colours are told apart less finely, a bit at a time, until they
    /// fit: exact whenever exact fits.
    /// </remarks>
    private static (byte[] Colours, byte[] Indices, bool SeeThrough) Indexed(int[] pixels)
    {
        bool seeThrough = pixels.Any(pixel => ((pixel >>> 24) & 0xFF) < 128);

        foreach (int kept in (int[])[0xFFFFFF, 0xFEFEFE, 0xFCFCFC, 0xF8F8F8, 0xF0F0F0, 0xE0E0E0, 0xC0C0C0, 0x808080])
        {
            Dictionary<int, byte> known = [];
            List<int> table = [];

            if (seeThrough)
            {
                table.Add(0);
            }

            byte[] indices = new byte[pixels.Length];
            bool fits = true;

            for (int at = 0; at < pixels.Length && fits; at++)
            {
                if (((pixels[at] >>> 24) & 0xFF) < 128)
                {
                    indices[at] = 0;
                    continue;
                }

                int colour = pixels[at] & kept;

                if (!known.TryGetValue(colour, out byte which))
                {
                    if (table.Count == 256)
                    {
                        fits = false;
                        break;
                    }

                    which = (byte)table.Count;
                    known[colour] = which;
                    table.Add(colour);
                }

                indices[at] = which;
            }

            if (fits)
            {
                // Two colours at least: a table of one is not a table.
                while (table.Count < 2)
                {
                    table.Add(0);
                }

                byte[] colours = new byte[table.Count * 3];

                for (int at = 0; at < table.Count; at++)
                {
                    colours[at * 3] = (byte)((table[at] >> 16) & 0xFF);
                    colours[(at * 3) + 1] = (byte)((table[at] >> 8) & 0xFF);
                    colours[(at * 3) + 2] = (byte)(table[at] & 0xFF);
                }

                return (colours, indices, seeThrough);
            }
        }

        // Eight colours and nothing can be more than that.
        throw new InvalidOperationException("A picture would not fit a table of colours.");
    }

    /// <summary>
    /// The pixels squeezed as a GIF squeezes them (LZW), in blocks of 255
    /// bytes at most, each with its length before it and nothing after the
    /// last.
    /// </summary>
    private static void Squeezed(Stream file, byte[] indices, int least)
    {
        file.WriteByte((byte)least);

        using MemoryStream bytes = new();
        int clear = 1 << least;
        int end = clear + 1;
        int next = end + 1;
        int size = least + 1;
        int held = 0;
        int heldBits = 0;
        Dictionary<int, int> known = [];

        void Say(int code)
        {
            held |= code << heldBits;
            heldBits += size;

            while (heldBits >= 8)
            {
                bytes.WriteByte((byte)(held & 0xFF));
                held >>>= 8;
                heldBits -= 8;
            }
        }

        Say(clear);

        if (indices.Length > 0)
        {
            int so = indices[0];

            for (int at = 1; at < indices.Length; at++)
            {
                int key = (so << 8) | indices[at];

                if (known.TryGetValue(key, out int longer))
                {
                    so = longer;
                    continue;
                }

                Say(so);

                if (next < 4096)
                {
                    known[key] = next;

                    // What reads this learns each run one step behind, so
                    // the codes grow a bit once the one just learned is the
                    // first that does not fit.
                    if (next == (1 << size) && size < 12)
                    {
                        size++;
                    }

                    next++;
                }
                else
                {
                    Say(clear);
                    known.Clear();
                    next = end + 1;
                    size = least + 1;
                }

                so = indices[at];
            }

            Say(so);
        }

        Say(end);

        if (heldBits > 0)
        {
            bytes.WriteByte((byte)(held & 0xFF));
        }

        byte[] all = bytes.ToArray();

        for (int at = 0; at < all.Length; at += 255)
        {
            int many = Math.Min(255, all.Length - at);

            file.WriteByte((byte)many);
            file.Write(all, at, many);
        }

        file.WriteByte(0);
    }

    private static void Short(Stream file, int number)
    {
        file.WriteByte((byte)(number & 0xFF));
        file.WriteByte((byte)((number >> 8) & 0xFF));
    }
}
