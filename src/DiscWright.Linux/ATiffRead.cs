using System.Globalization;

using BitMiracle.LibTiff.Classic;

using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>
/// A TIFF, which the window offers among the pictures and Skia cannot read.
/// </summary>
/// <remarks>
/// A scanner writes one, and so does a picture program asked for the best.
/// Of a file with several pages it is the first, as on Windows.
/// </remarks>
internal static class ATiffRead
{
    /// <summary>Says nothing: what is wrong with a file is said by DiscWright, in its own window.</summary>
    private sealed class Quiet : TiffErrorHandler
    {
        public override void WarningHandler(Tiff tif, string method, string format, params object[] args)
        {
        }

        public override void WarningHandlerExt(Tiff tif, object clientData, string method, string format, params object[] args)
        {
        }

        public override void ErrorHandler(Tiff tif, string method, string format, params object[] args)
        {
        }

        public override void ErrorHandlerExt(Tiff tif, object clientData, string method, string format, params object[] args)
        {
        }
    }

    static ATiffRead() => Tiff.SetErrorHandler(new Quiet());

    /// <summary>Whether a file that begins like this is one: the order of its bytes, and 42.</summary>
    public static bool IsOne(ReadOnlySpan<byte> start) =>
        start.StartsWith((ReadOnlySpan<byte>)[0x49, 0x49, 42, 0]) || start.StartsWith((ReadOnlySpan<byte>)[0x4D, 0x4D, 0, 42]);

    /// <exception cref="InvalidDataException">It is none, or nothing of it can be read.</exception>
    public static (int Wide, int High) SizeOf(byte[] file) => Asked(() =>
    {
        using Tiff tiff = Opened(file);

        return SizeOf(tiff);
    });

    /// <summary>Its pixels as the file has them, a row after the other from the top.</summary>
    /// <exception cref="InvalidDataException">It is none, or one too big, or nothing of it can be read.</exception>
    public static (int[] All, int Wide, int High) PixelsOf(byte[] file, long atMost) => Asked(() => Read(file, atMost));

    /// <summary>A damaged file can make the reader fail in ways of its own. Whichever it is, the file is at fault.</summary>
    private static T Asked<T>(Func<T> question)
    {
        try
        {
            return question();
        }
        catch (Exception wrong) when (wrong is not (InvalidDataException or OutOfMemoryException))
        {
            throw new InvalidDataException("That file cannot be read as an image.", wrong);
        }
    }

    private static (int[] All, int Wide, int High) Read(byte[] file, long atMost)
    {
        using Tiff tiff = Opened(file);
        (int wide, int high) = SizeOf(tiff);

        if ((long)wide * high > atMost)
        {
            throw new InvalidDataException("That picture is too big.");
        }

        if (RowByRow(tiff, wide, high) is int[] read)
        {
            return (read, wide, high);
        }

        // Asked for the way round the file says it is, so that nothing is
        // turned over: Windows does not turn a picture by its note either.
        FieldValue[]? said = tiff.GetField(TiffTag.ORIENTATION);
        Orientation asItIs = said is null ? Orientation.TOPLEFT : (Orientation)said[0].ToInt();
        int[] pixels = new int[wide * high];

        if (!tiff.ReadRGBAImageOriented(wide, high, pixels, asItIs, stopOnError: false))
        {
            throw new InvalidDataException("That file cannot be read as an image.");
        }

        for (int at = 0; at < pixels.Length; at++)
        {
            pixels[at] = AsWindowsHasIt(pixels[at]);
        }

        return (pixels, wide, high);
    }

    /// <summary>
    /// The kinds the reader's own way of making a picture gets wrong, read
    /// here a row at a time: grey and colour that can be seen through, and the
    /// four inks of a printer. Nothing when it is another kind.
    /// </summary>
    /// <remarks>
    /// The reader throws the see-through of a grey picture away, and takes the
    /// colours to be darkened by it already where a file does not say. Windows
    /// does neither.
    /// </remarks>
    private static int[]? RowByRow(Tiff tiff, int wide, int high)
    {
        int Said(TiffTag tag) => tiff.GetFieldDefaulted(tag)?[0].ToInt() ?? 0;

        int each = Said(TiffTag.SAMPLESPERPIXEL);
        Photometric kind = (Photometric)Said(TiffTag.PHOTOMETRIC);
        bool inks = kind == Photometric.SEPARATED && each >= 4;
        bool grey = kind is Photometric.MINISBLACK or Photometric.MINISWHITE && each == 2;
        bool colour = kind == Photometric.RGB && each == 4;

        if (!(inks || grey || colour) || Said(TiffTag.BITSPERSAMPLE) != 8 || tiff.IsTiled()
            || (PlanarConfig)Said(TiffTag.PLANARCONFIG) != PlanarConfig.CONTIG)
        {
            return null;
        }

        bool darkened = tiff.GetField(TiffTag.EXTRASAMPLES) is { Length: > 1 } said && said[1].ToByteArray() is [(byte)ExtraSample.ASSOCALPHA, ..];
        int[] pixels = new int[wide * high];
        byte[] row = new byte[tiff.ScanlineSize()];

        // One whose rows stop in the middle is shown as far as it goes.
        for (int y = 0; y < high && tiff.ReadScanline(row, y); y++)
        {
            for (int x = 0; x < wide; x++)
            {
                int from = x * each;

                if (inks)
                {
                    pixels[(y * wide) + x] = ThePrintersColours.OnAScreen(row[from], row[from + 1], row[from + 2], row[from + 3]);
                    continue;
                }

                int light = kind == Photometric.MINISWHITE ? 255 - row[from] : row[from];
                (int red, int green, int blue, int seen) = grey
                    ? (light, light, light, row[from + 1])
                    : (row[from], row[from + 1], row[from + 2], row[from + 3]);

                pixels[(y * wide) + x] = darkened
                    ? AsWindowsHasIt((seen << 24) | (blue << 16) | (green << 8) | red)
                    : (seen << 24) | (red << 16) | (green << 8) | blue;
            }
        }

        return pixels;
    }

    /// <summary>
    /// The colours come the other way round, and darkened by how far they can
    /// be seen through, which is undone here.
    /// </summary>
    private static int AsWindowsHasIt(int pixel)
    {
        int seen = Tiff.GetA(pixel);

        if (seen == 0)
        {
            return 0;
        }

        int Whole(int colour) => Math.Min(255, ((colour * 255) + (seen / 2)) / seen);

        return (seen << 24) | (Whole(Tiff.GetR(pixel)) << 16) | (Whole(Tiff.GetG(pixel)) << 8) | Whole(Tiff.GetB(pixel));
    }

    private static Tiff Opened(byte[] file) =>
        Tiff.ClientOpen("a picture", "r", new MemoryStream(file), new TiffStream())
        ?? throw new InvalidDataException("That file cannot be read as an image.");

    private static (int Wide, int High) SizeOf(Tiff tiff)
    {
        int wide = tiff.GetField(TiffTag.IMAGEWIDTH)?[0].ToInt() ?? 0, high = tiff.GetField(TiffTag.IMAGELENGTH)?[0].ToInt() ?? 0;

        return wide > 0 && high > 0 && IsWhole(tiff) && tiff.RGBAImageOK(out _)
            ? (wide, high)
            : throw new InvalidDataException("That file cannot be read as an image.");
    }

    /// <summary>
    /// Whether every piece of it is in the file. One cut short is refused as
    /// it is chosen, as on Windows, and not in the middle of a build.
    /// </summary>
    private static bool IsWhole(Tiff tiff)
    {
        long[] from = Numbers(tiff, tiff.IsTiled() ? TiffTag.TILEOFFSETS : TiffTag.STRIPOFFSETS);
        long[] howLong = Numbers(tiff, tiff.IsTiled() ? TiffTag.TILEBYTECOUNTS : TiffTag.STRIPBYTECOUNTS);
        long length = tiff.GetStream().Size(tiff.Clientdata());

        return from.Length > 0 && from.Length == howLong.Length
            && from.Zip(howLong).All(each => each.First >= 0 && each.Second >= 0 && each.First + each.Second <= length);
    }

    /// <summary>A list of numbers in the file, whichever size of number it keeps them in.</summary>
    private static long[] Numbers(Tiff tiff, TiffTag tag) =>
        tiff.GetField(tag)?[0].Value is Array kept
            ? [.. kept.Cast<object>().Select(each => Convert.ToInt64(each, CultureInfo.InvariantCulture))]
            : [];
}
