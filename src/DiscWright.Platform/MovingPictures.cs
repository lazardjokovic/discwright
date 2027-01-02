using System.Drawing;
using System.Runtime.InteropServices;

using DiscWright.Core;
using DiscWright.Machine;

using GdiBitmap = System.Drawing.Bitmap;
using GdiFormat = System.Drawing.Imaging.PixelFormat;
using GdiLock = System.Drawing.Imaging.ImageLockMode;
using WicDecoder = System.Windows.Media.Imaging.BitmapDecoder;
using WicFormats = System.Windows.Media.PixelFormats;
using WicFrame = System.Windows.Media.Imaging.BitmapFrame;
using WicMetadata = System.Windows.Media.Imaging.BitmapMetadata;

namespace DiscWright.Platform;

/// <summary>
/// Reads the pictures of an animated GIF or WebP, and how long each shows.
/// </summary>
/// <remarks>
/// <para>
/// Both through WIC, the decoder Windows itself shows pictures with. Not
/// GDI+ for a GIF, although it reads them: measured on 5 December 2026, it
/// counted one picture in a two-picture GIF whose first had no timing block,
/// which WIC and every browser count as two, and it reports a loop count for
/// a GIF that has none.
/// </para>
/// <para>
/// A WebP's pictures come out of WIC whole, measured the same day with a WebP
/// whose second picture is stored as a square in the middle and read back
/// with the first picture's colour in its corner. A GIF's come out as they
/// are stored, often a small patch, so they are laid on one another here as
/// the GIF says, which is what <see cref="TheGifsPictures"/> is for.
/// </para>
/// <para>
/// Only these two move. A TIFF can carry several pages and is not an
/// animation, so a picture moves only when its file gives each picture a time
/// (a WebP) or is a GIF.
/// </para>
/// </remarks>
internal static class MovingPictures
{
    /// <summary>
    /// Whether an exception is what a damaged picture makes the decoder say,
    /// rather than a file that is held or not there.
    /// </summary>
    internal static bool IsDamage(Exception wrong) =>
        wrong is NotSupportedException or FormatException or ExternalException or ArgumentException
            or InvalidOperationException or OverflowException or OutOfMemoryException;

    /// <summary>How a picture moves, or null when it is still or not a GIF or WebP.</summary>
    internal static PictureMotion? MotionOf(string path)
    {
        using FileStream file = File.OpenRead(path);
        WicDecoder decoder;

        try
        {
            decoder = Decoded(file);
        }
        catch (Exception unreadable) when (unreadable is NotSupportedException or FileFormatException
            or COMException or ArgumentException or InvalidOperationException or OverflowException)
        {
            return null;
        }

        if (decoder.Frames.Count < 2)
        {
            return null;
        }

        if (IsAGif(decoder))
        {
            if (AGifsPictures.IsBeyondDrawing(TheSizeOfAGif(decoder)))
            {
                return null;
            }

            // Hundredths of a second, and none at all where a picture has no
            // timing block. MovingBackground turns nothing into a tenth.
            List<int> hundredths = [.. decoder.Frames.Select(frame => (Number(frame, "/grctlext/Delay") ?? 0) * 10)];

            return new PictureMotion(hundredths, LoopsOfAGif(decoder));
        }

        List<int> milliseconds = [];

        foreach (WicFrame frame in decoder.Frames)
        {
            // A time on every picture, or it is pages rather than an animation.
            if (Number(frame, "/ANMF/FrameDuration") is not int time)
            {
                return null;
            }

            milliseconds.Add(time);
        }

        return new PictureMotion(
            milliseconds,
            decoder.Metadata is WicMetadata whole && Number(whole, "/ANIM/LoopCount") is int loops ? loops : 0);
    }

    /// <summary>
    /// Hands over each kept picture in turn, whole, and disposes of it after.
    /// </summary>
    internal static void EachOf(string path, IReadOnlyList<KeptPicture> pictures, Action<Image> use)
    {
        using FileStream file = File.OpenRead(path);
        WicDecoder decoder = Decoded(file);
        HashSet<int> wanted = [.. pictures.Select(picture => picture.From)];

        if (IsAGif(decoder))
        {
            // Every picture is laid down in turn, kept or not, because each
            // is drawn on what the ones before it left.
            TheGifsPictures(decoder, (at, whole) =>
            {
                if (wanted.Contains(at))
                {
                    use(whole);
                }
            });

            return;
        }

        foreach (KeptPicture picture in pictures)
        {
            using GdiBitmap whole = PicturesGdiCannotRead.AsGdi(decoder.Frames[picture.From]);
            use(whole);
        }
    }

    /// <summary>
    /// An animated GIF written again from its pixels, every picture of it and
    /// how long each shows, or false when the file is not one, in which case
    /// nothing is written.
    /// </summary>
    /// <remarks>
    /// No more pictures than fit in the memory an animation may take at its
    /// size, spread through it as a moving background's are: see
    /// <see cref="MovingBackground.MostPicturesOf"/>. And no bigger,
    /// either way or in bytes, than any picture of a design may be: one that
    /// is, or would be, is made smaller until it is not, and goes on moving.
    /// Until 2.6.0 it went on as its first picture and stood still.
    /// </remarks>
    internal static bool WriteAGifAgain(string source, string destination, int mostEitherWay, long mostBytes, Action<int[], int, int>? change = null)
    {
        using FileStream file = File.OpenRead(source);
        WicDecoder decoder;

        try
        {
            decoder = Decoded(file);
        }
        catch (Exception unreadable) when (unreadable is NotSupportedException or FileFormatException
            or COMException or ArgumentException or InvalidOperationException or OverflowException)
        {
            return false;
        }

        if (decoder.Frames.Count < 2)
        {
            return false;
        }

        if (!IsAGif(decoder))
        {
            return WriteAWebPAsAGif(decoder, destination, mostEitherWay, mostBytes, change);
        }

        (int wholeWide, int wholeHigh) = TheSizeOfAGif(decoder);

        // Before anything is drawn, and not after: a size nobody can use is
        // refused by its numbers, without the memory to draw it in.
        if (AGifsPictures.IsBeyondDrawing((wholeWide, wholeHigh)))
        {
            return false;
        }

        int[] milliseconds = [.. decoder.Frames.Select(frame => (Number(frame, "/grctlext/Delay") ?? 0) * 10)];

        return AnAnimationMadeToFit.Write(destination, wholeWide, wholeHigh, mostEitherWay, mostBytes, milliseconds, LoopsOfAGif(decoder), change, (wanted, use) =>
            TheGifsCanvases(decoder, (at, canvas, _, _) =>
            {
                if (wanted.Contains(at))
                {
                    use(at, canvas);
                }
            }));
    }

    /// <summary>
    /// An animated WebP written as a GIF, which the menu's engine can show
    /// and a WebP it cannot, or false when it is not one that moves.
    /// </summary>
    /// <remarks>
    /// xniwo, discwright#98, 20 December 2026: WebP for Add a picture, hoping
    /// it would load the menu less. On a disc it cannot, since the menu shows
    /// it as a GIF like any other, but it saves converting it first. A WebP's
    /// pictures come out of WIC whole, so each is taken as it is, spread
    /// through it and timed as a GIF's are.
    /// </remarks>
    private static bool WriteAWebPAsAGif(WicDecoder decoder, string destination, int mostEitherWay, long mostBytes, Action<int[], int, int>? change)
    {
        List<int> milliseconds = [];

        foreach (WicFrame frame in decoder.Frames)
        {
            if (Number(frame, "/ANMF/FrameDuration") is not int time)
            {
                return false;
            }

            milliseconds.Add(time);
        }

        int width = decoder.Frames[0].PixelWidth;
        int height = decoder.Frames[0].PixelHeight;

        if (AGifsPictures.IsBeyondDrawing((width, height)) || decoder.Frames.Any(frame => frame.PixelWidth != width || frame.PixelHeight != height))
        {
            return false;
        }

        int loops = decoder.Metadata is WicMetadata whole && Number(whole, "/ANIM/LoopCount") is int said ? said : 0;
        int[] pixels = new int[width * height];

        return AnAnimationMadeToFit.Write(destination, width, height, mostEitherWay, mostBytes, milliseconds, loops, change, (wanted, use) =>
        {
            foreach (int at in wanted.Order())
            {
                System.Windows.Media.Imaging.FormatConvertedBitmap converted = new(decoder.Frames[at], WicFormats.Bgra32, null, 0);
                converted.CopyPixels(pixels, width * 4, 0);
                use(at, pixels);
            }
        });
    }

    private static WicDecoder Decoded(Stream file) =>
        WicDecoder.Create(
            file,
            System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
            System.Windows.Media.Imaging.BitmapCacheOption.None);

    private static bool IsAGif(WicDecoder decoder) => decoder is System.Windows.Media.Imaging.GifBitmapDecoder;

    /// <summary>
    /// How many times a GIF plays: what its NETSCAPE2.0 block says, nought
    /// being for ever, and once when it has none, as browsers show it.
    /// </summary>
    private static int LoopsOfAGif(WicDecoder decoder)
    {
        try
        {
            if (decoder.Metadata is WicMetadata whole
                && whole.GetQuery("/appext/Application") is byte[] application
                && System.Text.Encoding.ASCII.GetString(application) is "NETSCAPE2.0" or "ANIMEXTS1.0"
                && whole.GetQuery("/appext/Data") is byte[] { Length: >= 4 } data
                && data[1] == 1)
            {
                return data[2] | (data[3] << 8);
            }
        }
        catch (Exception notThere) when (notThere is NotSupportedException or ArgumentException
            or InvalidOperationException or COMException)
        {
        }

        return 1;
    }

    /// <summary>
    /// A GIF's pictures, each laid on what came before it as the GIF says,
    /// whole and the size of the GIF itself.
    /// </summary>
    private static void TheGifsPictures(WicDecoder decoder, Action<int, GdiBitmap> each) =>
        TheGifsCanvases(decoder, (at, canvas, width, height) =>
        {
            using GdiBitmap shown = AsABitmap(canvas, width, height);
            each(at, shown);
        });

    /// <summary>How big a GIF is as a whole, which a picture of it need not be.</summary>
    private static (int Wide, int High) TheSizeOfAGif(WicDecoder decoder)
    {
        int width = decoder.Metadata is WicMetadata whole && Number(whole, "/logscrdesc/Width") is int w and > 0
            ? w
            : decoder.Frames[0].PixelWidth;
        int height = decoder.Metadata is WicMetadata again && Number(again, "/logscrdesc/Height") is int h and > 0
            ? h
            : decoder.Frames[0].PixelHeight;

        return (width, height);
    }

    private static void TheGifsCanvases(WicDecoder decoder, Action<int, int[], int, int> each)
    {
        (int width, int height) = TheSizeOfAGif(decoder);

        AGifsPictures.Lay(decoder.Frames.Count, width, height, at => ThePatch(decoder, at, width, height), each);
    }

    /// <summary>
    /// One picture of a GIF as it is stored, as much of it as is on the GIF,
    /// or nothing when it is damaged or all of it is past an edge.
    /// </summary>
    private static AGifsPictures.APatch? ThePatch(WicDecoder decoder, int at, int width, int height)
    {
        try
        {
            WicFrame frame = decoder.Frames[at];
            int left = Number(frame, "/imgdesc/Left") ?? 0;
            int top = Number(frame, "/imgdesc/Top") ?? 0;
            System.Windows.Media.Imaging.FormatConvertedBitmap pixels = new(frame, WicFormats.Bgra32, null, 0);
            int wide = Math.Min(pixels.PixelWidth, width - left);
            int high = Math.Min(pixels.PixelHeight, height - top);

            if (wide < 1 || high < 1)
            {
                return null;
            }

            int[] patch = new int[wide * high];
            pixels.CopyPixels(new System.Windows.Int32Rect(0, 0, wide, high), patch, wide * 4, 0);

            return new AGifsPictures.APatch(patch, left, top, wide, high, Number(frame, "/grctlext/Disposal") ?? 0);
        }
        catch (Exception damaged) when (IsDamage(damaged))
        {
            return null;
        }
    }

    private static GdiBitmap AsABitmap(int[] pixels, int width, int height)
    {
        GdiBitmap bitmap = new(width, height, GdiFormat.Format32bppArgb);
        System.Drawing.Imaging.BitmapData into = bitmap.LockBits(
            new Rectangle(0, 0, width, height), GdiLock.WriteOnly, GdiFormat.Format32bppArgb);

        try
        {
            for (int row = 0; row < height; row++)
            {
                Marshal.Copy(pixels, row * width, into.Scan0 + (row * into.Stride), width);
            }
        }
        finally
        {
            bitmap.UnlockBits(into);
        }

        return bitmap;
    }

    private static int? Number(WicFrame frame, string query) =>
        frame.Metadata is WicMetadata said ? Number(said, query) : null;

    private static int? Number(WicMetadata metadata, string query)
    {
        try
        {
            return metadata.GetQuery(query) is { } value and not byte[]
                ? Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture)
                : null;
        }
        catch (Exception notThere) when (notThere is NotSupportedException or ArgumentException
            or InvalidOperationException or COMException or FormatException or InvalidCastException
            or OverflowException)
        {
            return null;
        }
    }
}
