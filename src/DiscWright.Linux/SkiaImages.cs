using System.Runtime.InteropServices;

using DiscWright.Core;
using DiscWright.Machine;

using SkiaSharp;

using static DiscWright.Machine.HowBigAPictureMayBe;

namespace DiscWright.Linux;

/// <summary>
/// Reads pictures, and writes the ones a disc needs, with no Windows under it.
/// </summary>
/// <remarks>
/// <para>
/// The twin of <c>WindowsImages</c>. Skia, which draws the Linux window too,
/// takes a file apart and packs one; what happens to the pixels in between is
/// here, and what both systems do alike is in DiscWright.Machine.
/// </para>
/// <para>
/// A disc's pictures come out the same in kind, size and shape, and not to the
/// byte: two programs never smooth or pack a picture quite alike.
/// </para>
/// </remarks>
/// <param name="mostForAMovingBackground">As for <c>WindowsImages</c>.</param>
public sealed class SkiaImages(long mostForAMovingBackground = MovingBackground.MostBytes) : IImages
{
    /// <summary>The menu's own dark, which a picture fitted inside the menu leaves showing.</summary>
    private const int TheMenusOwnDark = unchecked((int)0xFF0C1316);

    /// <summary>The menu's own size, which a background's blur is measured in however big it is written.</summary>
    private const double TheMenuIsWide = 760, TheMenuIsHigh = 480;

    /// <summary>A picture as numbers: alpha, red, green and blue in one each, a row after a row.</summary>
    private sealed record Pixels(int[] All, int Wide, int High);

    private readonly MotionsAlreadyRead _motions = new();

    public ImageFacts Read(string path)
    {
        try
        {
            using FileStream file = Opened(path);
            (int wide, int high) = SizeOf(file);

            return new ImageFacts(true, wide, high, null);
        }
        catch (Exception gone) when (gone is FileNotFoundException or DirectoryNotFoundException)
        {
            return new ImageFacts(false, 0, 0, "That file is not there any more.");
        }
        catch (InvalidDataException)
        {
            return new ImageFacts(false, 0, 0,
                $"{TheSystemHere.Is.Name} cannot read that file as an image. It may be corrupt, still downloading, or a format "
                + "it does not know, such as HEIC. PNG, JPG and BMP always work.");
        }
        catch (Exception shut) when (shut is IOException or UnauthorizedAccessException)
        {
            return new ImageFacts(false, 0, 0,
                $"{TheSystemHere.Is.Name} could not open that file. Another program may be using it, or it may not be yours to read.");
        }
    }

    public void WriteIcon(string source, string destination)
    {
        Pixels original = ThePixelsOf(source);

        // Cropped from the middle when it is not square, the same off both sides.
        int side = Math.Min(original.Wide, original.High);
        int left = (original.Wide - side) / 2, top = (original.High - side) / 2;

        File.WriteAllBytes(destination, AnIconFile.From(
            [.. AnIconFile.Sizes.Select(size => (size, MemoryMarshal.AsBytes<int>(
                APictureResized.Of(original.All, original.Wide, original.High, left, top, side, side, size, size)).ToArray()))]));
    }

    /// <summary>
    /// A picture for a window to show, no taller than asked, turned over if
    /// asked: alpha, red, green and blue in one number each, a row after a row.
    /// </summary>
    /// <exception cref="InvalidDataException">It is no picture, or one too big to hold.</exception>
    public static (int[] All, int Wide, int High) Small(string path, int tall, BackgroundFlip flipped)
    {
        Pixels whole = ThePixelsOf(path);

        if (whole.High > tall)
        {
            int wide = Math.Max(1, (int)Math.Round((double)whole.Wide * tall / whole.High));
            whole = new Pixels(APictureResized.Of(whole.All, whole.Wide, whole.High, 0, 0, whole.Wide, whole.High, wide, tall), wide, tall);
        }

        Pixels turned = flipped == BackgroundFlip.None ? whole : TurnedOver(whole, flipped);

        return (turned.All, turned.Wide, turned.High);
    }

    public void WriteBackground(
        string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null) =>
        WriteBackground(source, destination, width, height, how, kept, BackgroundFlip.None);

    public void WriteBackground(
        string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped) =>
        WriteBackground(source, destination, width, height, how, kept, flipped, null);

    public void WriteBackground(
        string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped, PictureChange? change) =>
        File.WriteAllBytes(destination, Packed(AsTheBackground(ThePixelsOf(source), width, height, how, kept, flipped, change), SKEncodedImageFormat.Png, 100));

    /// <summary>Drawn at the menu's size on the menu's own dark, solid, whatever the picture leaves see-through.</summary>
    private static Pixels AsTheBackground(
        Pixels original, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped, PictureChange? change)
    {
        Pixels drawn = new(Drawn(original, width, height, how, kept, flipped), width, height);

        LaidOn(TheMenusOwnDark, drawn.All);
        change?.Change(drawn.All, width, height, TheMenuIsWide, TheMenuIsHigh);

        return drawn;
    }

    public PictureMotion? MotionOf(string path) => _motions.Of(path, file =>
    {
        if (AGifOf(file) is AGifRead gif)
        {
            return gif.Pictures < 2 || AGifsPictures.IsBeyondDrawing((gif.Wide, gif.High)) ? null : new PictureMotion(gif.Milliseconds, gif.Loops);
        }

        using SKCodec? webp = AMovingWebP(file);

        return webp is null ? null : new PictureMotion([.. webp.FrameInfo.Select(frame => frame.Duration)], LoopsOf(webp));
    });

    public void WriteMovingBackground(
        string source, IReadOnlyList<KeptPicture> pictures, Func<int, string> named, int width, int height, BackgroundFit how, KeptPart? kept = null) =>
        WriteMovingBackground(source, pictures, named, width, height, how, kept, BackgroundFlip.None);

    public void WriteMovingBackground(
        string source, IReadOnlyList<KeptPicture> pictures, Func<int, string> named, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped) =>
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
        HashSet<int> wanted = [.. pictures.Select(picture => picture.From)];
        List<Pixels> drawn = [];

        EachOf(source, wanted, (_, all, wide, high) =>
            drawn.Add(AsTheBackground(new Pixels(all, wide, high), width, height, how, kept, flipped, change)));

        PicturesOfAMovingBackground.Write(
            mostForAMovingBackground, named, quality => [.. drawn.Select(each => Packed(each, SKEncodedImageFormat.Jpeg, quality))]);
    }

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

            if (string.Equals(Path.GetExtension(destination), ".gif", StringComparison.OrdinalIgnoreCase)
                && WriteAnAnimationAgain(source, destination, change, shownWide, shownHigh))
            {
                return true;
            }

            Pixels read = ThePixelsOf(source);
            double by = APictureMadeToFit.ByItsSides(read.Wide, read.High, MostAPictureOfADesignMeasures, moves: false);

            if (by >= 1 && new FileInfo(source).Length <= MostAPictureOfADesignWeighs)
            {
                change?.Change(read.All, read.Wide, read.High, shownWide, shownHigh);
                Save(read, destination);

                return true;
            }

            APictureMadeToFit.UntilItFits(by, destination, MostAPictureOfADesignWeighs, size =>
            {
                int wide = APictureMadeToFit.Side(read.Wide, size), high = APictureMadeToFit.Side(read.High, size);
                Pixels smaller = new(APictureResized.Of(read.All, read.Wide, read.High, 0, 0, read.Wide, read.High, wide, high), wide, high);

                change?.Change(smaller.All, wide, high, shownWide, shownHigh);
                Save(smaller, destination);
            });

            return true;
        }
        catch (Exception refused) when (
            refused is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or OverflowException or OutOfMemoryException)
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

    private static bool WriteAnAnimationAgain(string source, string destination, PictureChange? change, double shownWide, double shownHigh)
    {
        IReadOnlyList<int> milliseconds;
        int loops, wide, high;

        if (AGifOf(source) is AGifRead gif)
        {
            (milliseconds, loops, wide, high) = (gif.Milliseconds, gif.Loops, gif.Wide, gif.High);
        }
        else
        {
            using SKCodec? webp = AMovingWebP(source);

            if (webp is null)
            {
                return false;
            }

            (milliseconds, loops, wide, high) = ([.. webp.FrameInfo.Select(frame => frame.Duration)], LoopsOf(webp), webp.Info.Width, webp.Info.Height);
        }

        return milliseconds.Count >= 2
            && !AGifsPictures.IsBeyondDrawing((wide, high))
            && AnAnimationMadeToFit.Write(
                destination, wide, high, MostAPictureOfADesignMeasures, MostAPictureOfADesignWeighs, milliseconds, loops,
                change is null ? null : (each, toWide, toHigh) => change.Change(each, toWide, toHigh, shownWide, shownHigh),
                (wanted, use) => EachOf(source, wanted, (at, all, _, _) => use(at, all)));
    }

    /// <summary>Hands over each wanted picture of an animation in turn, whole. The pixels are lent for the call only.</summary>
    private static void EachOf(string path, IReadOnlySet<int> wanted, Action<int, int[], int, int> use)
    {
        if (AGifOf(path) is AGifRead gif)
        {
            gif.Lay((at, all, wide, high) =>
            {
                if (wanted.Contains(at))
                {
                    use(at, all, wide, high);
                }
            });

            return;
        }

        using SKCodec? webp = AMovingWebP(path);

        if (webp is null)
        {
            // One that holds still has the one picture, and a file may have
            // been changed since it was asked whether it moves.
            Pixels still = ThePixelsOf(path);
            use(0, still.All, still.Wide, still.High);

            return;
        }

        foreach (int at in wanted.Order())
        {
            Pixels whole = Unpacked(webp, new SKCodecOptions(at));
            use(at, whole.All, whole.Wide, whole.High);
        }
    }

    // ------------------------------------------------------------ reading

    private static FileStream Opened(string path) => new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    private static AGifRead? AGifOf(string path)
    {
        using FileStream file = Opened(path);
        Span<byte> name = stackalloc byte[6];

        return file.ReadAtLeast(name, 6, throwOnEndOfStream: false) == 6 && AGifRead.IsOne(name) ? AGifRead.Of(File.ReadAllBytes(path)) : null;
    }

    /// <summary>A WebP of several pictures, or nothing. To be disposed of.</summary>
    private static SKCodec? AMovingWebP(string path)
    {
        // Opened here and read whole, never handed over by its path: a file
        // Skia opens is a file Skia shuts, when it gets round to it.
        SKCodec? codec = SKCodec.Create(new MemoryStream(File.ReadAllBytes(path)));

        if (codec is { EncodedFormat: SKEncodedImageFormat.Webp, FrameCount: > 1 })
        {
            return codec;
        }

        codec?.Dispose();

        return null;
    }

    /// <summary>Skia says how often it is played again, and less than nought for for ever. A file says how often it is played.</summary>
    private static int LoopsOf(SKCodec webp) => webp.RepetitionCount < 0 ? 0 : webp.RepetitionCount + 1;

    private static (int Wide, int High) SizeOf(Stream file)
    {
        using MemoryStream whole = new();
        file.CopyTo(whole);

        if (AGifRead.Of(whole.ToArray()) is AGifRead gif)
        {
            return gif.SizeWhenStill;
        }

        if (ATiffRead.IsOne(whole.GetBuffer().AsSpan(0, (int)whole.Length)))
        {
            return ATiffRead.SizeOf(whole.ToArray());
        }

        whole.Position = 0;
        using SKCodec codec = SKCodec.Create(whole) ?? throw new InvalidDataException("Not a picture.");

        return (codec.Info.Width, codec.Info.Height);
    }

    /// <summary>A picture's pixels exactly as the file has them, the first of them when it moves.</summary>
    /// <exception cref="InvalidDataException">It is no picture, or one too big to hold.</exception>
    private static Pixels ThePixelsOf(string path)
    {
        if (AGifOf(path) is AGifRead gif)
        {
            (int across, int down) = gif.SizeWhenStill;

            return (long)across * down > MostPixelsOfAChosenPicture
                ? throw new InvalidDataException("That picture is too big.")
                : new Pixels(gif.PixelsWhenStill(), across, down);
        }

        byte[] whole = File.ReadAllBytes(path);

        if (ATiffRead.IsOne(whole))
        {
            (int[] all, int wide, int high) = ATiffRead.PixelsOf(whole, MostPixelsOfAChosenPicture);

            return new Pixels(all, wide, high);
        }

        if (AJpegForThePrinter.IsOne(whole))
        {
            (int[] all, int wide, int high) = AJpegForThePrinter.PixelsOf(whole, MostPixelsOfAChosenPicture);

            return new Pixels(all, wide, high);
        }

        using MemoryStream file = new(whole);
        using SKCodec codec = SKCodec.Create(file) ?? throw new InvalidDataException("That file cannot be read as an image.");

        return Unpacked(codec, SKCodecOptions.Default);
    }

    private static Pixels Unpacked(SKCodec codec, SKCodecOptions which)
    {
        int wide = codec.Info.Width, high = codec.Info.Height;

        if ((long)wide * high > MostPixelsOfAChosenPicture)
        {
            throw new InvalidDataException("That picture is too big.");
        }

        // No colour space is asked for, so the numbers come as the file has
        // them, which is what Windows takes them to be.
        SKImageInfo asked = new(wide, high, SKColorType.Bgra8888, SKAlphaType.Unpremul, null);
        int[] pixels = new int[wide * high];
        GCHandle held = GCHandle.Alloc(pixels, GCHandleType.Pinned);

        try
        {
            // One that is cut short is shown as far as it goes.
            return codec.GetPixels(asked, held.AddrOfPinnedObject(), asked.RowBytes, which) is SKCodecResult.Success or SKCodecResult.IncompleteInput or SKCodecResult.ErrorInInput
                ? new Pixels(pixels, wide, high)
                : throw new InvalidDataException("That file cannot be read as an image.");
        }
        finally
        {
            held.Free();
        }
    }

    // ------------------------------------------------------------ writing

    private static void Save(Pixels picture, string destination)
    {
        byte[] file;

        switch (Path.GetExtension(destination).ToLowerInvariant())
        {
            case ".jpg":
            case ".jpeg":
                // A JPEG has no see-through, so it goes onto black first.
                LaidOn(unchecked((int)0xFF000000), picture.All);
                file = Packed(picture, SKEncodedImageFormat.Jpeg, 92);
                break;

            case ".gif":
                file = AGifWritten.Of(picture.Wide, picture.High, [new AGifWritten.APicture(picture.All, 0)], 1);
                break;

            case ".bmp":
                file = ABitmapFile(picture);
                break;

            default:
                file = Packed(picture, SKEncodedImageFormat.Png, 100);
                break;
        }

        File.WriteAllBytes(destination, file);
    }

    private static byte[] Packed(Pixels picture, SKEncodedImageFormat kind, int quality)
    {
        GCHandle held = GCHandle.Alloc(picture.All, GCHandleType.Pinned);

        try
        {
            SKImageInfo info = new(picture.Wide, picture.High, SKColorType.Bgra8888, SKAlphaType.Unpremul, null);
            using SKPixmap pixels = new(info, held.AddrOfPinnedObject(), info.RowBytes);
            using SKData packed = pixels.Encode(kind, quality) ?? throw new IOException("The picture could not be packed.");

            return packed.ToArray();
        }
        finally
        {
            held.Free();
        }
    }

    /// <summary>A BMP of 32 bits a pixel, the bottom row first, which Skia does not write.</summary>
    private static byte[] ABitmapFile(Pixels picture)
    {
        const int Headers = 54;
        int row = picture.Wide * 4;
        using MemoryStream file = new();
        using BinaryWriter write = new(file);

        write.Write("BM"u8);
        write.Write(Headers + (row * picture.High));
        write.Write(0);
        write.Write(Headers);
        write.Write(40);
        write.Write(picture.Wide);
        write.Write(picture.High);
        write.Write((short)1);
        write.Write((short)32);
        write.Write(new byte[24]);

        for (int at = picture.High - 1; at >= 0; at--)
        {
            write.Write(MemoryMarshal.AsBytes(picture.All.AsSpan(at * picture.Wide, picture.Wide)));
        }

        return file.ToArray();
    }

    // ------------------------------------------------------------ drawing

    private static void LaidOn(int ground, int[] pixels)
    {
        for (int at = 0; at < pixels.Length; at++)
        {
            int pixel = pixels[at], alpha = (pixel >>> 24) & 0xFF;

            if (alpha != 255)
            {
                int Mixed(int shift) => (((((pixel >> shift) & 0xFF) * alpha) + (((ground >> shift) & 0xFF) * (255 - alpha)) + 127) / 255) << shift;

                pixels[at] = unchecked((int)0xFF000000) | Mixed(16) | Mixed(8) | Mixed(0);
            }
        }
    }

    /// <summary>A picture at the menu's size, made to cover it as asked.</summary>
    private static int[] Drawn(Pixels original, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped)
    {
        // Turned over first, so the fit and the part kept are of the picture
        // as the window and the arranging page show it: see BackgroundFlip.
        Pixels from = flipped == BackgroundFlip.None ? original : TurnedOver(original, flipped);

        switch (how)
        {
            case BackgroundFit.Stretch:
                return APictureResized.Of(from.All, from.Wide, from.High, 0, 0, from.Wide, from.High, width, height);

            case BackgroundFit.Tile:
                int[] tiled = new int[width * height];

                for (int at = 0; at < tiled.Length; at++)
                {
                    tiled[at] = from.All[(at / width % from.High * from.Wide) + (at % width % from.Wide)];
                }

                return tiled;

            case BackgroundFit.Fill when kept is not null && !kept.Tidied().IsTheMiddle:
                Kept part = kept.In(from.Wide, from.High, width, height);
                int turned = kept.Tidied().Turned;

                if (turned == 0)
                {
                    return APictureResized.Of(from.All, from.Wide, from.High, part.X, part.Y, part.Width, part.Height, width, height);
                }

                // The room the menu takes up in the picture, at the size it is
                // shown, and then turned about the middle of the menu.
                (double roomWide, double roomHigh) = kept.TheRoomItTakes(width, height);
                int wide = (int)Math.Ceiling(roomWide), high = (int)Math.Ceiling(roomHigh);
                int[] room = APictureResized.Of(from.All, from.Wide, from.High, part.X, part.Y, part.Width, part.Height, wide, high);

                return Turned(new Pixels(room, wide, high), roomWide, roomHigh, turned, width, height);

            default:
                // All of it in the middle, or as much as covers the menu.
                (int left, int top, int drawnWide, int drawnHigh) =
                    WhereAPictureGoes.InTheMiddle(from.Wide, from.High, width, height, covering: how != BackgroundFit.Fit);
                int seenLeft = Math.Max(0, left), seenTop = Math.Max(0, top);
                int seenWide = Math.Min(width, left + drawnWide) - seenLeft, seenHigh = Math.Min(height, top + drawnHigh) - seenTop;
                double across = (double)from.Wide / drawnWide, down = (double)from.High / drawnHigh;
                int[] seen = APictureResized.Of(
                    from.All, from.Wide, from.High,
                    (seenLeft - left) * across, (seenTop - top) * down, seenWide * across, seenHigh * down, seenWide, seenHigh);
                int[] canvas = new int[width * height];

                for (int row = 0; row < seenHigh; row++)
                {
                    Array.Copy(seen, row * seenWide, canvas, ((seenTop + row) * width) + seenLeft, seenWide);
                }

                return canvas;
        }
    }

    private static Pixels TurnedOver(Pixels original, BackgroundFlip flipped)
    {
        int[] over = new int[original.All.Length];

        for (int y = 0; y < original.High; y++)
        {
            for (int x = 0; x < original.Wide; x++)
            {
                int fromX = flipped == BackgroundFlip.Down ? x : original.Wide - 1 - x;
                int fromY = flipped == BackgroundFlip.Across ? y : original.High - 1 - y;
                over[(y * original.Wide) + x] = original.All[(fromY * original.Wide) + fromX];
            }
        }

        return original with { All = over };
    }

    private static int[] Turned(Pixels room, double roomWide, double roomHigh, int degrees, int width, int height)
    {
        int[] made = new int[width * height];
        GCHandle from = GCHandle.Alloc(room.All, GCHandleType.Pinned), to = GCHandle.Alloc(made, GCHandleType.Pinned);

        try
        {
            SKImageInfo info = new(room.Wide, room.High, SKColorType.Bgra8888, SKAlphaType.Unpremul, null);
            using SKImage image = SKImage.FromPixelCopy(info, from.AddrOfPinnedObject(), info.RowBytes);
            SKImageInfo canvasInfo = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul, null);
            using SKSurface surface = SKSurface.Create(canvasInfo);
            SKCanvas canvas = surface.Canvas;

            canvas.Clear(SKColors.Transparent);
            canvas.Translate(width / 2f, height / 2f);
            canvas.RotateDegrees(degrees);
            canvas.Scale((float)(roomWide / room.Wide), (float)(roomHigh / room.High));
            canvas.DrawImage(image, -room.Wide / 2f, -room.High / 2f, new SKSamplingOptions(SKCubicResampler.CatmullRom));

            return surface.ReadPixels(canvasInfo.WithAlphaType(SKAlphaType.Unpremul), to.AddrOfPinnedObject(), canvasInfo.RowBytes, 0, 0)
                ? made
                : throw new IOException("The turned picture could not be read back.");
        }
        finally
        {
            from.Free();
            to.Free();
        }
    }
}
