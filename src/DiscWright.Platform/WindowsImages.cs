using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

using DiscWright.Core;

namespace DiscWright.Platform;

/// <summary>
/// Reads pictures with Windows' own decoder, and writes the two a disc needs.
/// </summary>
/// <param name="mostForAMovingBackground">
/// What a moving background's pictures may take between them, which is
/// <see cref="MovingBackground.MostBytes"/> everywhere but in a test that has
/// to see the quality come down without a picture big enough to need it.
/// </param>
public sealed class WindowsImages(long mostForAMovingBackground = MovingBackground.MostBytes) : IImages
{
    /// <summary>
    /// The sizes a Windows icon carries. Explorer asks for 16 in a list and 256
    /// on the desktop, and given only one it scales the rest itself, badly.
    /// </summary>
    private static readonly int[] IconSizes = [16, 24, 32, 48, 64, 128, 256];

    /// <summary>
    /// The most a picture somebody chooses may weigh. It is made smaller for
    /// the menu when it has to be: see <see cref="APictureMadeToFit"/>. The
    /// same as a look's may, and the same on the website.
    /// </summary>
    public const long MostAChosenPictureWeighs = DiscWright.Core.ALookFile.MostABackgroundWeighs;

    /// <summary>The most pixels one may have, or reading it would take gigabytes: 200 million, twice the best camera's.</summary>
    public const long MostPixelsOfAChosenPicture = 200_000_000;

    /// <summary>The most a picture of a menu's design may weigh on the disc: far more than any needs.</summary>
    public const long MostAPictureOfADesignWeighs = DiscWright.Core.DiscOverhead.MostAPictureOnTheDiscWeighs;

    /// <summary>
    /// The most it may measure either way. A menu is 760 by 480, and a
    /// picture many times that is read off a disc for nothing.
    /// </summary>
    public const int MostAPictureOfADesignMeasures = 4096;

    public bool WriteAgain(string source, string destination) => WriteAgain(source, destination, null, 0, 0);

    bool IImages.WriteAgain(string source, string destination, PictureChange change, double shownWide, double shownHigh) =>
        WriteAgain(source, destination, change, shownWide, shownHigh);

    private static bool WriteAgain(string source, string destination, PictureChange? change, double shownWide, double shownHigh)
    {
        try
        {
            if (new FileInfo(source).Length > MostAChosenPictureWeighs)
            {
                return false;
            }

            // An animated GIF, every picture of it: GDI+ below writes the
            // first and no more, and one added to a menu stood still.
            if (string.Equals(Path.GetExtension(destination), ".gif", StringComparison.OrdinalIgnoreCase)
                && MovingPictures.WriteAGifAgain(source, destination, MostAPictureOfADesignMeasures, MostAPictureOfADesignWeighs,
                    change is null ? null : (each, wide, high) => change.Change(each, wide, high, shownWide, shownHigh)))
            {
                return true;
            }

            using Image original = Opened(source);

            if (original is not Bitmap read
                || read.Width < 1
                || read.Height < 1
                || (long)read.Width * read.Height > MostPixelsOfAChosenPicture)
            {
                return false;
            }

            double by = APictureMadeToFit.ByItsSides(read.Width, read.Height, MostAPictureOfADesignMeasures, moves: false);
            bool tooHeavy = new FileInfo(source).Length > MostAPictureOfADesignWeighs;

            if (by < 1 || tooHeavy)
            {
                WriteSmaller(read, by, destination, change, shownWide, shownHigh);
                return true;
            }

            // The pixels and how see-through each is, exactly, and nothing
            // else the file held. Not drawn onto a canvas: drawing rounds a
            // half-clear pixel, and a border's edge is made of those.
            using Bitmap pixels = read.Clone(new Rectangle(0, 0, read.Width, read.Height), PixelFormat.Format32bppArgb);

            if (change is not null)
            {
                Changed(pixels, change, shownWide, shownHigh);
            }

            Save(pixels, destination);

            return true;
        }
        catch (Exception refused) when (
            MovingPictures.IsDamage(refused) || refused is IOException or UnauthorizedAccessException)
        {
            // Whatever was begun is not left behind as half a picture.
            try
            {
                File.Delete(destination);
            }
            catch (Exception stillThere) when (stillThere is IOException or UnauthorizedAccessException)
            {
            }

            return false;
        }
    }

    /// <summary>
    /// A still picture too big for a menu, drawn as big as one may be: by its
    /// sides, and then by what it comes to on the disc, since a photograph
    /// kept as a PNG weighs what it likes.
    /// </summary>
    private static void WriteSmaller(Bitmap read, double by, string destination, PictureChange? change, double shownWide, double shownHigh)
    {
        while (true)
        {
            using (Bitmap smaller = APictureMadeToFit.Drawn(read, by))
            using (Bitmap pixels = smaller.Clone(new Rectangle(0, 0, smaller.Width, smaller.Height), PixelFormat.Format32bppArgb))
            {
                if (change is not null)
                {
                    Changed(pixels, change, shownWide, shownHigh);
                }

                Save(pixels, destination);
            }

            double again = APictureMadeToFit.ByItsWeight(new FileInfo(destination).Length, MostAPictureOfADesignWeighs);

            if (again >= 1)
            {
                return;
            }

            by *= again;
        }
    }

    /// <summary>The pixels as the kind of file its name says.</summary>
    private static void Save(Bitmap pixels, string destination)
    {
        switch (Path.GetExtension(destination).ToLowerInvariant())
        {
            case ".jpg":
            case ".jpeg":
                // A JPEG has no see-through, so it goes onto black first
                // rather than whatever the encoder makes of clear pixels.
                using (Bitmap flat = new(pixels.Width, pixels.Height, PixelFormat.Format24bppRgb))
                {
                    using (Graphics drawing = Graphics.FromImage(flat))
                    {
                        drawing.Clear(Color.Black);
                        drawing.DrawImage(pixels, new Rectangle(0, 0, flat.Width, flat.Height), 0, 0, pixels.Width, pixels.Height, GraphicsUnit.Pixel);
                    }

                    using EncoderParameters asked = new(1);
                    asked.Param[0] = new EncoderParameter(Encoder.Quality, 92L);
                    flat.Save(destination, ImageCodecInfo.GetImageEncoders().First(codec => codec.FormatID == ImageFormat.Jpeg.Guid), asked);
                }

                break;

            case ".gif":
                pixels.Save(destination, ImageFormat.Gif);
                break;

            case ".bmp":
                pixels.Save(destination, ImageFormat.Bmp);
                break;

            default:
                pixels.Save(destination, ImageFormat.Png);
                break;
        }
    }

    public ImageFacts Read(string path)
    {
        try
        {
            using Image image = Opened(path);

            return new ImageFacts(true, image.Width, image.Height, null);
        }
        catch (FileNotFoundException)
        {
            return new ImageFacts(false, 0, 0, "That file is not there any more.");
        }
        catch (Exception unreadable) when (GdiCouldNotRead(unreadable))
        {
            // GDI+ reports "Out of memory" for ANY file it cannot decode, which
            // sends people hunting a memory problem they do not have. Say what
            // is actually wrong instead. By here Windows' own codecs have
            // refused it too, so a WebP or HEIC that lands here is one this PC
            // has no codec for.
            return new ImageFacts(false, 0, 0,
                "Windows cannot read that file as an image. It may be corrupt, still downloading, or a format "
                + "this PC has no codec for, which can happen with WebP and HEIC. PNG, JPG and BMP always work.");
        }
        catch (ArgumentException)
        {
            return new ImageFacts(false, 0, 0, "Windows cannot read that file as an image.");
        }
        catch (Exception shut) when (shut is IOException or UnauthorizedAccessException)
        {
            // Held by another program, in the cloud and not on this PC, or not
            // this person's to read: a sentence, rather than the crash box.
            return new ImageFacts(false, 0, 0,
                "Windows could not open that file. Another program may be using it, or it may not be downloaded yet.");
        }
    }

    /// <summary>
    /// A picture, read by GDI+ as it always was, or by Windows' own codecs
    /// when GDI+ refuses it.
    /// </summary>
    /// <exception cref="ExternalException">Neither can read it: GDI+'s own word for that.</exception>
    private static Image Opened(string path)
    {
        try
        {
            return Image.FromFile(path);
        }
        catch (Exception refused) when (GdiCouldNotRead(refused))
        {
            Image? read = PicturesGdiCannotRead.Read(path);

            if (read is null)
            {
                throw;
            }

            return read;
        }
    }

    /// <summary>
    /// Whether an exception is GDI+ saying it cannot read a file.
    /// </summary>
    /// <remarks>
    /// Two ways of saying it, and the app met only the second. The System.Drawing
    /// package said "Out of memory", an OutOfMemoryException. The one in the
    /// Windows desktop framework, which the app has always run on because it is
    /// a WPF app, says "An object could not be created", an ExternalException.
    /// The tests ran the package, so only "Out of memory" was ever caught, and in
    /// the app a picture Windows could not read, a WebP above all, stopped with
    /// the program's own error box and a stack trace instead of a sentence.
    /// Found adding WebP, which put the framework under the tests too.
    /// </remarks>
    private static bool GdiCouldNotRead(Exception refused) =>
        refused is OutOfMemoryException or ExternalException;

    public void WriteIcon(string source, string destination)
    {
        using Image original = Opened(source);

        List<byte[]> frames = [];

        foreach (int size in IconSizes)
        {
            frames.Add(DibOf(SquareOf(original, size)));
        }

        using FileStream file = new(destination, FileMode.Create, FileAccess.Write, FileShare.None);
        using BinaryWriter write = new(file);

        // ICONDIR: reserved, type 1 meaning icon, how many frames.
        write.Write((short)0);
        write.Write((short)1);
        write.Write((short)frames.Count);

        // Every entry is written before any pixel data, so each one has to know
        // where its own data will land.
        int offset = 6 + (16 * frames.Count);

        for (int at = 0; at < frames.Count; at++)
        {
            int size = IconSizes[at];

            // 256 is written as 0. One byte holds the size, and 256 does not fit
            // in one byte, so the format spends its only spare value on it.
            write.Write((byte)(size == 256 ? 0 : size));
            write.Write((byte)(size == 256 ? 0 : size));
            write.Write((byte)0);
            write.Write((byte)0);
            write.Write((short)1);
            write.Write((short)32);
            write.Write(frames[at].Length);
            write.Write(offset);

            offset += frames[at].Length;
        }

        foreach (byte[] frame in frames)
        {
            write.Write(frame);
        }
    }

    /// <summary>
    /// The menu's own dark, which is what its page is painted before any
    /// picture goes on: what a picture fitted inside the menu leaves showing.
    /// </summary>
    private static readonly Color TheMenusOwnDark = Color.FromArgb(255, 0x0C, 0x13, 0x16);

    public void WriteBackground(
        string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null) =>
        WriteBackground(source, destination, width, height, how, kept, BackgroundFlip.None);

    public void WriteBackground(
        string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped) =>
        WriteBackground(source, destination, width, height, how, kept, flipped, null);

    public void WriteBackground(
        string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped, PictureChange? change)
    {
        using Image original = Opened(source);
        using Bitmap drawn = Drawn(original, width, height, how, kept, flipped);

        // Solid, whatever the picture leaves see-through. The sharper copy is
        // laid over this one on the disc, and where each let half of the dark
        // page through, only a quarter of it was seen. Laid on the dark after
        // it is drawn, because the smoothing that draws it well mixes colours
        // lighter than the page does.
        using Bitmap canvas = new(width, height, PixelFormat.Format32bppArgb);

        using (Graphics solid = Graphics.FromImage(canvas))
        {
            solid.Clear(TheMenusOwnDark);
            solid.DrawImage(drawn, new Rectangle(0, 0, width, height));
        }

        if (change is not null)
        {
            Changed(canvas, change, TheMenuIsWide, TheMenuIsHigh);
        }

        canvas.Save(destination, ImageFormat.Png);
    }

    /// <summary>
    /// What was learned about each picture's movement, so the disc's plan,
    /// which asks on every change in the window, reads each file once.
    /// </summary>
    private readonly Dictionary<(string Path, DateTime Written, long Bytes), PictureMotion?> _motions = [];

    public PictureMotion? MotionOf(string path)
    {
        FileInfo file = new(path);

        if (!file.Exists)
        {
            return null;
        }

        (string, DateTime, long) which = (file.FullName, file.LastWriteTimeUtc, file.Length);

        lock (_motions)
        {
            if (_motions.TryGetValue(which, out PictureMotion? known))
            {
                return known;
            }
        }

        PictureMotion? motion;

        try
        {
            motion = MovingPictures.MotionOf(path);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException
            or ExternalException or OutOfMemoryException or ArgumentException or NotSupportedException
            or FormatException or InvalidOperationException or OverflowException)
        {
            // A picture that cannot be read is not a moving one. Whether it can
            // be read at all is said where it is chosen, in words.
            motion = null;
        }

        lock (_motions)
        {
            _motions[which] = motion;
        }

        return motion;
    }

    public void WriteMovingBackground(
        string source,
        IReadOnlyList<KeptPicture> pictures,
        Func<int, string> named,
        int width,
        int height,
        BackgroundFit how,
        KeptPart? kept = null) =>
        WriteMovingBackground(source, pictures, named, width, height, how, kept, BackgroundFlip.None);

    public void WriteMovingBackground(
        string source,
        IReadOnlyList<KeptPicture> pictures,
        Func<int, string> named,
        int width,
        int height,
        BackgroundFit how,
        KeptPart? kept,
        BackgroundFlip flipped) =>
        WriteMovingBackground(source, pictures, named, width, height, how, kept, flipped, null);

    public void WriteMovingBackground(
        string source,
        IReadOnlyList<KeptPicture> pictures,
        Func<int, string> named,
        int width,
        int height,
        BackgroundFit how,
        KeptPart? kept,
        BackgroundFlip flipped,
        PictureChange? change)
    {
        // Each picture drawn as the still one is and then flattened onto the
        // menu's own dark, which is what a see-through part shows on the
        // menu, because a JPEG has nothing to see through.
        //
        // Written as a JPEG at the best quality that keeps the lot within
        // MovingBackground.MostBytes, which is what the disc's plan set aside.
        foreach (long quality in TheQualitiesTried)
        {
            List<byte[]> written = [];
            long bytes = 0;

            MovingPictures.EachOf(source, pictures, picture =>
            {
                using Bitmap drawn = Drawn(picture, width, height, how, kept, flipped);
                using Bitmap flat = new(width, height, PixelFormat.Format24bppRgb);

                using (Graphics drawing = Graphics.FromImage(flat))
                {
                    drawing.Clear(TheMenusOwnDark);
                    drawing.DrawImageUnscaled(drawn, 0, 0);
                }

                if (change is not null)
                {
                    Changed(flat, change, TheMenuIsWide, TheMenuIsHigh);
                }

                using MemoryStream jpeg = new();
                using EncoderParameters asked = new(1);
                asked.Param[0] = new EncoderParameter(Encoder.Quality, quality);
                flat.Save(jpeg, TheJpegEncoder, asked);

                written.Add(jpeg.ToArray());
                bytes += jpeg.Length;
            });

            if (bytes <= mostForAMovingBackground || quality == TheQualitiesTried[^1])
            {
                for (int at = 0; at < written.Count; at++)
                {
                    File.WriteAllBytes(named(at + 1), written[at]);
                }

                return;
            }
        }
    }

    /// <summary>The menu's own size, which a background's blur is measured in however big it is written.</summary>
    private const double TheMenuIsWide = 760, TheMenuIsHigh = 480;

    /// <summary>A picture's pixels made brighter, paler or softer, where they are.</summary>
    private static void Changed(Bitmap picture, PictureChange change, double shownWide, double shownHigh)
    {
        BitmapData held = picture.LockBits(new Rectangle(0, 0, picture.Width, picture.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);

        try
        {
            int[] pixels = new int[picture.Width * picture.Height];
            Marshal.Copy(held.Scan0, pixels, 0, pixels.Length);
            change.Change(pixels, picture.Width, picture.Height, shownWide, shownHigh);
            Marshal.Copy(pixels, 0, held.Scan0, pixels.Length);
        }
        finally
        {
            picture.UnlockBits(held);
        }
    }

    /// <summary>
    /// The JPEG qualities a moving background is tried at, best first. Ninety
    /// kept xniwo's 64 pictures to 6 MB; lower is only for an animation of
    /// pictures that are noise all over, which no camera or game makes.
    /// </summary>
    private static readonly long[] TheQualitiesTried = [90, 80, 70, 60, 50, 40];

    private static readonly ImageCodecInfo TheJpegEncoder =
        ImageCodecInfo.GetImageEncoders().First(codec => codec.FormatID == ImageFormat.Jpeg.Guid);

    /// <summary>
    /// A picture drawn at the menu's size, made to cover it as asked. The
    /// still background and every picture of a moving one are drawn here, so
    /// the two cannot be fitted differently.
    /// </summary>
    private static Bitmap Drawn(Image original, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped)
    {
        // Turned over first, so the fit and the part kept are of the picture
        // as the window and the arranging page show it: see BackgroundFlip.
        if (flipped != BackgroundFlip.None)
        {
            using Bitmap turned = new(original);
            turned.RotateFlip(flipped switch
            {
                BackgroundFlip.Across => RotateFlipType.RotateNoneFlipX,
                BackgroundFlip.Down => RotateFlipType.RotateNoneFlipY,
                _ => RotateFlipType.RotateNoneFlipXY,
            });

            return Drawn(turned, width, height, how, kept, BackgroundFlip.None);
        }

        Bitmap canvas = new(width, height, PixelFormat.Format32bppArgb);
        using Graphics drawing = Graphics.FromImage(canvas);

        Nicely(drawing);

        // A picture has nothing past its own edge, and smoothing asks what is
        // there anyway. Left to itself GDI+ answers "nothing at all", so the
        // rim of a picture grown to fit comes out part see-through, and the
        // menu's own dark page shows through it as a fringe: a small banner
        // stretched came out 248 opaque out of 255 ten pixels in. Told to
        // answer with the picture folded back on itself, the rim is the
        // picture's own colour.
        using ImageAttributes atTheEdges = new();
        atTheEdges.SetWrapMode(WrapMode.TileFlipXY);

        switch (how)
        {
            case BackgroundFit.Stretch:
                // Stretched to the shape of the menu, proportions and all.
                Draw(drawing, original, new Rectangle(0, 0, width, height), atTheEdges);
                break;

            case BackgroundFit.Fit:
                // All of it, as large as the menu allows, in the middle. The
                // rest is the menu's own dark that it is all laid on after.
                Draw(drawing, original, Scaled(original, width, height, covering: false), atTheEdges);
                break;

            case BackgroundFit.Tile:
                // Its own pixels and no others, so a pattern that meets
                // itself at its edges still does: each copy is drawn at the
                // picture's own size, a whole number of pixels from the
                // last, and at that size nothing is smoothed. A test reads
                // every pixel of the result against the picture's own.
                for (int down = 0; down < height; down += original.Height)
                {
                    for (int across = 0; across < width; across += original.Width)
                    {
                        Draw(drawing, original, new Rectangle(across, down, original.Width, original.Height), null);
                    }
                }

                break;

            case BackgroundFit.Fill when kept is not null && !kept.Tidied().IsTheMiddle:
                // Filled, and cropped where somebody said: the part of the
                // picture they framed, drawn over the whole of the menu. It
                // is the menu's shape already, so nothing is pulled.
                // Turned, it is the room the menu takes up in the picture,
                // drawn about the middle of the menu and turned there.
                Kept part = kept.In(original.Width, original.Height, width, height);
                int turned = kept.Tidied().Turned;

                if (turned != 0)
                {
                    (double wide, double high) = kept.TheRoomItTakes(width, height);
                    float left = (float)(-wide / 2), top = (float)(-high / 2);

                    drawing.TranslateTransform(width / 2f, height / 2f);
                    drawing.RotateTransform(turned);
                    drawing.DrawImage(
                        original,
                        [new PointF(left, top), new PointF(-left, top), new PointF(left, -top)],
                        new RectangleF((float)part.X, (float)part.Y, (float)part.Width, (float)part.Height),
                        GraphicsUnit.Pixel,
                        atTheEdges);
                    break;
                }

                drawing.DrawImage(
                    original,
                    new Rectangle(0, 0, width, height),
                    (float)part.X,
                    (float)part.Y,
                    (float)part.Width,
                    (float)part.Height,
                    GraphicsUnit.Pixel,
                    atTheEdges);
                break;

            default:
                // Filled and cropped evenly. Keeping the proportions is almost
                // always what somebody wants from a screenshot or cover art, and
                // the overflow is taken off both sides rather than one.
                Draw(drawing, original, Scaled(original, width, height, covering: true), atTheEdges);
                break;
        }

        return canvas;
    }

    /// <summary>
    /// Where a picture goes when it keeps its proportions: in the middle,
    /// grown or shrunk until it covers the frame, or until all of it is in.
    /// </summary>
    private static Rectangle Scaled(Image original, int width, int height, bool covering)
    {
        double across = (double)width / original.Width;
        double down = (double)height / original.Height;
        double scale = covering ? Math.Max(across, down) : Math.Min(across, down);

        // Rounded up when covering, so a picture a hair short of the frame
        // never leaves a line of nothing down one side.
        int drawnWidth = covering
            ? (int)Math.Ceiling(original.Width * scale)
            : Math.Max(1, (int)Math.Round(original.Width * scale));
        int drawnHeight = covering
            ? (int)Math.Ceiling(original.Height * scale)
            : Math.Max(1, (int)Math.Round(original.Height * scale));

        return new Rectangle((width - drawnWidth) / 2, (height - drawnHeight) / 2, drawnWidth, drawnHeight);
    }

    /// <summary>
    /// All of a picture into one rectangle, by its pixels. Never by its own
    /// idea of its size: a picture saved for print says 300 dots to the inch
    /// in its file, and GDI+ listens when it is not told.
    /// </summary>
    private static void Draw(Graphics drawing, Image original, Rectangle where, ImageAttributes? atTheEdges) =>
        drawing.DrawImage(
            original,
            where,
            0,
            0,
            original.Width,
            original.Height,
            GraphicsUnit.Pixel,
            atTheEdges);

    /// <summary>One square frame of an icon, cropped from the middle if it has to be.</summary>
    private static Bitmap SquareOf(Image original, int size)
    {
        Bitmap frame = new(size, size, PixelFormat.Format32bppArgb);

        using Graphics drawing = Graphics.FromImage(frame);

        Nicely(drawing);

        int side = Math.Min(original.Width, original.Height);

        drawing.DrawImage(
            original,
            new Rectangle(0, 0, size, size),
            new Rectangle((original.Width - side) / 2, (original.Height - side) / 2, side, side),
            GraphicsUnit.Pixel);

        return frame;
    }

    /// <summary>
    /// One frame as an icon file wants it: a bitmap header, the pixels upside
    /// down, and a mask.
    /// </summary>
    private static byte[] DibOf(Bitmap frame)
    {
        using (frame)
        {
            int width = frame.Width;
            int height = frame.Height;

            BitmapData pixels = frame.LockBits(
                new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);

            byte[] rows = new byte[pixels.Stride * height];
            Marshal.Copy(pixels.Scan0, rows, 0, rows.Length);
            frame.UnlockBits(pixels);

            using MemoryStream made = new();
            using BinaryWriter write = new(made);

            // BITMAPINFOHEADER. The height is DOUBLED, because the format
            // expects the colour rows and the mask rows stacked together and
            // describes both at once.
            write.Write(40);
            write.Write(width);
            write.Write(height * 2);
            write.Write((short)1);
            write.Write((short)32);
            write.Write(0);
            write.Write(0);
            write.Write(0);
            write.Write(0);
            write.Write(0);
            write.Write(0);

            // Bottom row first, which is how a bitmap has stored its rows since
            // 1990 and is the single most common way to get an icon upside down.
            for (int row = height - 1; row >= 0; row--)
            {
                write.Write(rows, row * pixels.Stride, width * 4);
            }

            // The mask, one bit a pixel, each row padded out to four bytes. All
            // zeroes, because the alpha in the pixels above already says what is
            // transparent, but it has to be here and it has to be the right
            // size or everything after it is read at the wrong offset.
            int maskRow = ((width + 31) / 32) * 4;
            write.Write(new byte[maskRow * height]);

            return made.ToArray();
        }
    }

    private static void Nicely(Graphics drawing)
    {
        drawing.InterpolationMode = InterpolationMode.HighQualityBicubic;
        drawing.PixelOffsetMode = PixelOffsetMode.HighQuality;
        drawing.SmoothingMode = SmoothingMode.HighQuality;
        drawing.CompositingQuality = CompositingQuality.HighQuality;
    }
}
