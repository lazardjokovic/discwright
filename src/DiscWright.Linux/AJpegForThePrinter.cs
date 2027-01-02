using BitMiracle.LibJpeg.Classic;

namespace DiscWright.Linux;

/// <summary>A JPEG in the four inks of a printer, which a cover made for printing often is.</summary>
/// <remarks>
/// Skia shows one too, and glaring: it takes the inks at their word. What it
/// hands over is a picture already, with the inks gone, so these are read by
/// another reader. Every other JPEG stays Skia's.
/// </remarks>
internal static class AJpegForThePrinter
{
    /// <summary>Goes on past what can be gone past, and says nothing: DiscWright speaks in its own window.</summary>
    private sealed class Quiet : jpeg_error_mgr
    {
        public override void emit_message(int msg_level)
        {
        }

        public override void output_message()
        {
        }
    }

    /// <summary>
    /// Whether it is a JPEG with four numbers to a pixel, found in the part
    /// that says how big the picture is.
    /// </summary>
    public static bool IsOne(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8]))
        {
            return false;
        }

        int at = 2;

        while (at + 9 < file.Length && file[at] == 0xFF)
        {
            byte part = file[at + 1];

            // A part may begin with any number of these.
            if (part == 0xFF)
            {
                at++;
                continue;
            }

            // The size is in one of thirteen parts, one for each way of
            // packing. Three numbers among them are other things.
            if (part is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC))
            {
                return file[at + 9] == 4;
            }

            // The picture itself has begun.
            if (part == 0xDA)
            {
                return false;
            }

            at += 2 + ((file[at + 2] << 8) | file[at + 3]);
        }

        return false;
    }

    /// <exception cref="InvalidDataException">It cannot be read, or is too big.</exception>
    public static (int[] All, int Wide, int High) PixelsOf(byte[] file, long atMost)
    {
        try
        {
            return Read(file, atMost);
        }
        catch (Exception wrong) when (wrong is not (InvalidDataException or OutOfMemoryException))
        {
            // A damaged file makes this reader fail in ways of its own, a
            // place outside a list among them. Whichever it is, the file is
            // at fault and not DiscWright.
            throw new InvalidDataException("That file cannot be read as an image.", wrong);
        }
    }

    private static (int[] All, int Wide, int High) Read(byte[] file, long atMost)
    {
        jpeg_decompress_struct jpeg = new(new Quiet());
        jpeg.jpeg_stdio_src(new MemoryStream(file));
        jpeg.jpeg_read_header(true);

        int wide = jpeg.Image_width, high = jpeg.Image_height;

        if ((long)wide * high > atMost)
        {
            throw new InvalidDataException("That picture is too big.");
        }

        jpeg.jpeg_start_decompress();

        int[] pixels = new int[wide * high];
        byte[][] row = [new byte[wide * 4]];

        for (int y = 0; y < high && jpeg.jpeg_read_scanlines(row, 1) == 1; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                // In a JPEG the numbers say how much ink is left off. That
                // is how Photoshop wrote the first ones, and Windows takes
                // every one of them so.
                int from = x * 4;
                pixels[(y * wide) + x] = ThePrintersColours.OnAScreen(
                    (byte)(255 - row[0][from]), (byte)(255 - row[0][from + 1]), (byte)(255 - row[0][from + 2]), (byte)(255 - row[0][from + 3]));
            }
        }

        return (pixels, wide, high);
    }
}
