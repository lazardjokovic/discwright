using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// The pictures of the Linux DiscWright laid beside the ones Windows makes of
/// the same files: as big, moving alike, the same pixels where nothing is
/// resized, and nothing anybody would see where something is.
/// </summary>
/// <remarks>
/// Point <c>DISCWRIGHT_PICTURES</c> at a folder to compare every picture in
/// it, and <c>DISCWRIGHT_PICTURES_SAID</c> at a file to have each difference
/// written down rather than stop at the first lot.
/// </remarks>
public sealed class WhatWindowsMakesOfPicturesToo : IDisposable
{
    private static readonly string[] Kinds = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".ico", ".tif", ".tiff"];

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwbeside_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly List<string> _different = [];

    public WhatWindowsMakesOfPicturesToo() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Each_picture_is_made_alike_by_both()
    {
        string[] files = Environment.GetEnvironmentVariable("DISCWRIGHT_PICTURES") is { Length: > 0 } folder
            ? [.. Directory.EnumerateFiles(folder, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true })
                .Where(file => Kinds.Contains(Path.GetExtension(file).ToLowerInvariant()))
                .DistinctBy(file => (new FileInfo(file).Length, Path.GetExtension(file).ToLowerInvariant()))]
            : TheOnesMadeForThis();

        // Windows 10 and 11 read a WebP. The Windows that GitHub runs this on
        // does not, and then there is nothing to lay ours beside.
        File.WriteAllBytes(Path.Combine(_folder, "asked first.webp"), Convert.FromBase64String(AMovingBackground.AStillWebP));

        if (!new WindowsImages().Read(Path.Combine(_folder, "asked first.webp")).Readable)
        {
            files = [.. files.Where(file => !file.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))];
        }

        Assert.True(files.Length >= 10, $"Only {files.Length} pictures to compare.");

        foreach (string file in files)
        {
            try
            {
                Compare(file);
            }
            catch (Exception wrong) when (wrong is not OutOfMemoryException)
            {
                Say(file, "threw", wrong.GetType().Name + " " + wrong.Message);
            }
        }

        if (Environment.GetEnvironmentVariable("DISCWRIGHT_PICTURES_SAID") is { Length: > 0 } said)
        {
            File.WriteAllLines(said, [$"{files.Length} pictures", .. _different]);
        }

        Assert.True(_different.Count == 0, $"{_different.Count} differences in {files.Length} pictures:\n" + string.Join("\n", _different.Take(20)));
    }

    private void Say(string file, string what, string how) => _different.Add($"{what}\t{how}\t{file}");

    private void Compare(string file)
    {
        string kind = Path.GetExtension(file).ToLowerInvariant();
        WindowsImages windows = new();
        SkiaImages linux = new();
        ImageFacts there = windows.Read(file), here = linux.Read(file);

        if (kind == ".ico")
        {
            // Not laid side by side. Windows takes the last picture in an
            // icon file, sixteen pixels of it at times, and the biggest is
            // taken here. What it draws of one is its own way too.
            if (here.Readable != there.Readable || here.Width < there.Width)
            {
                Say(file, "icon", $"Windows {there.Width}, here {here.Width}");
            }

            return;
        }

        if ((there.Readable, there.Width, there.Height) != (here.Readable, here.Width, here.Height))
        {
            Say(file, "size", $"Windows {there.Readable} {there.Width}x{there.Height}, here {here.Readable} {here.Width}x{here.Height}");
            return;
        }

        PictureMotion? moves = windows.MotionOf(file), movesHere = linux.MotionOf(file);

        if (Words(moves) != Words(movesHere))
        {
            Say(file, "motion", $"Windows {Words(moves)}, here {Words(movesHere)}");
            return;
        }

        string one = Path.Combine(_folder, "windows"), other = Path.Combine(_folder, "here");

        if (!there.Readable || (long)there.Width * there.Height > 20_000_000)
        {
            return;
        }

        // One that is not written is judged by nothing, and never by what the
        // picture before it left here.
        foreach (string left in new[] { one, other }.SelectMany(each => new[] { each + ".gif", each + ".png" }))
        {
            File.Delete(left);
        }

        if (moves is not null)
        {
            bool went = windows.WriteAgain(file, one + ".gif"), wentHere = linux.WriteAgain(file, other + ".gif");

            if (went != wentHere || (went && !File.ReadAllBytes(one + ".gif").AsSpan().SequenceEqual(File.ReadAllBytes(other + ".gif"))))
            {
                Say(file, "again.gif", $"{went} {wentHere}");
            }

            return;
        }

        // What the file holds is a few numbers off in a JPEG or a lossy WebP,
        // which every decoder rounds its own way, and the same in the rest.
        bool exact = kind is not (".jpg" or ".jpeg" or ".webp");

        // Inks are mixed from sixteen measured colours and not by the
        // printer's own book, which is nearly the same and not quite.
        bool printed = Path.GetFileName(file).StartsWith("printed", StringComparison.Ordinal);

        windows.WriteAgain(file, one + ".png");
        linux.WriteAgain(file, other + ".png");
        Beside(file, "again.png", one + ".png", other + ".png", printed ? 6 : kind is ".tif" ? 1 : exact && there.Width <= 4096 && there.Height <= 4096 ? 0.2 : 1.5);

        if (Path.GetFileName(file).StartsWith("holes", StringComparison.Ordinal) || Path.GetFileName(file).StartsWith("fax", StringComparison.Ordinal))
        {
            // Nothing but noise, made for how it is read. Made another size,
            // noise is only more noise.
            return;
        }

        foreach (BackgroundFit how in Enum.GetValues<BackgroundFit>())
        {
            windows.WriteBackground(file, one + ".png", 380, 240, how);
            linux.WriteBackground(file, other + ".png", 380, 240, how);
            Beside(file, how.ToString(), one + ".png", other + ".png", printed ? 6 : 2);
        }

        // Turned, GDI+ lands half a pixel beside the middle. Here it is the
        // middle, so the two are as far apart as half a pixel makes them,
        // which on a chessboard of small squares is up to 13.
        KeptPart turned = new(0.3, 0.6, 1.5, 20);
        windows.WriteBackground(file, one + ".png", 380, 240, BackgroundFit.Fill, turned);
        linux.WriteBackground(file, other + ".png", 380, 240, BackgroundFit.Fill, turned);
        Beside(file, "turned", one + ".png", other + ".png", 13);
    }

    private static string Words(PictureMotion? motion) =>
        motion is null ? "still" : $"{motion.Loops} times, {string.Join(' ', motion.Milliseconds)}";

    private void Beside(string file, string what, string one, string other, double most)
    {
        using Bitmap windows = new(one), here = new(other);

        if (windows.Size != here.Size)
        {
            Say(file, what, $"Windows {windows.Size}, here {here.Size}");
            return;
        }

        byte[] first = Bytes(windows), second = Bytes(here);
        double off = 0;

        for (int at = 0; at < first.Length; at += 4)
        {
            // As it looks on black and white both: a colour nobody sees,
            // because nothing of it is there, is no difference.
            int alpha = first[at + 3], alphaHere = second[at + 3];

            off += Math.Abs(alpha - alphaHere);

            for (int each = 0; each < 3; each++)
            {
                off += Math.Abs((first[at + each] * alpha) - (second[at + each] * alphaHere)) / 255.0;
            }
        }

        off /= first.Length;

        if (off > most)
        {
            Say(file, what, off.ToString("0.000", CultureInfo.InvariantCulture));
        }
    }

    private static byte[] Bytes(Bitmap picture)
    {
        System.Drawing.Imaging.BitmapData held = picture.LockBits(
            new Rectangle(0, 0, picture.Width, picture.Height),
            System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        byte[] bytes = new byte[held.Stride * held.Height];
        Marshal.Copy(held.Scan0, bytes, 0, bytes.Length);
        picture.UnlockBits(held);

        return bytes;
    }

    /// <summary>A TIFF of each way Windows packs one and of each kind of pixel, and the ones only a byte tells apart.</summary>
    private static void TheTiffs(Func<string, string> at)
    {
        int[] soft = new int[300 * 200];

        for (int each = 0; each < soft.Length; each++)
        {
            int x = each % 300, y = each / 300;
            soft[each] = ((255 - (y / 2)) << 24) | ((x * 255 / 300) << 16) | ((y * 255 / 200) << 8) | ((x + y) / 2);
        }

        BitmapSource picture = BitmapSource.Create(300, 200, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, soft, 1200);

        void Write(string name, System.Windows.Media.PixelFormat pixels, TiffCompressOption how, BitmapPalette? palette = null)
        {
            TiffBitmapEncoder tiff = new() { Compression = how };
            tiff.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(picture, pixels, palette, 0)));
            using FileStream file = File.Create(at(name + ".tif"));
            tiff.Save(file);
        }

        foreach (TiffCompressOption how in new[] { TiffCompressOption.None, TiffCompressOption.Lzw, TiffCompressOption.Rle, TiffCompressOption.Zip })
        {
            Write("colour " + how, System.Windows.Media.PixelFormats.Bgr24, how);
            Write("see-through " + how, System.Windows.Media.PixelFormats.Bgra32, how);
        }

        Write("darkened", System.Windows.Media.PixelFormats.Pbgra32, TiffCompressOption.Lzw);
        Write("grey", System.Windows.Media.PixelFormats.Gray8, TiffCompressOption.Lzw);
        Write("grey fine", System.Windows.Media.PixelFormats.Gray16, TiffCompressOption.Zip);
        Write("table", System.Windows.Media.PixelFormats.Indexed8, TiffCompressOption.Lzw, new BitmapPalette(picture, 60));
        Write("fax three", System.Windows.Media.PixelFormats.BlackWhite, TiffCompressOption.Ccitt3);
        Write("fax four", System.Windows.Media.PixelFormats.BlackWhite, TiffCompressOption.Ccitt4);
        Write("printed", System.Windows.Media.PixelFormats.Cmyk32, TiffCompressOption.Lzw);

        byte[] inks = new byte[300 * 200 * 4];
        new FormatConvertedBitmap(picture, System.Windows.Media.PixelFormats.Cmyk32, null, 0).CopyPixels(inks, 1200, 0);
        File.WriteAllBytes(at("printed.jpg"), AJpegInInks.Of(300, inks, mixed: false));
        File.WriteAllBytes(at("printed and mixed.jpg"), AJpegInInks.Of(300, inks, mixed: true));
        File.WriteAllBytes(at("printed in steps.jpg"), AJpegInInks.Of(300, inks, mixed: true, inSteps: true));

        byte[] whole = File.ReadAllBytes(at("colour None.tif"));
        File.WriteAllBytes(at("cut.tif"), whole[..(whole.Length / 2)]);
        File.WriteAllBytes(at("only begun.tif"), whole[..8]);

        // Colours that could be darkened already, so that only the word about
        // them says whether they are.
        byte[] colours = [200, 100, 50, 255, 100, 50, 25, 128, 50, 25, 12, 128, 0, 0, 0, 0];

        foreach (int? said in (int?[])[null, 1, 2])
        {
            File.WriteAllBytes(at($"colour saying {said}.tif"), ATiffMade.Of(ATiffMade.Colour, 4, said, colours));
            File.WriteAllBytes(at($"grey saying {said}.tif"), ATiffMade.Of(ATiffMade.Grey, 2, said, [200, 255, 100, 128, 50, 128, 0, 0]));
        }
    }

    /// <summary>One of each kind and shape, and some that are not right.</summary>
    private string[] TheOnesMadeForThis()
    {
        string At(string name) => Path.Combine(_folder, name);

        foreach ((int wide, int high) in new[] { (1, 1), (56, 56), (300, 2000), (1900, 900), (380, 240) })
        {
            using Bitmap picture = APicture(wide, high, seeThrough: true), solid = APicture(wide, high, seeThrough: false);
            using Bitmap plain = solid.Clone(new Rectangle(0, 0, wide, high), System.Drawing.Imaging.PixelFormat.Format24bppRgb);

            picture.Save(At($"see-through {wide}.png"), System.Drawing.Imaging.ImageFormat.Png);
            solid.Save(At($"solid {wide}.png"), System.Drawing.Imaging.ImageFormat.Png);
            plain.Save(At($"photograph {wide}.jpg"), System.Drawing.Imaging.ImageFormat.Jpeg);
            plain.Save(At($"bitmap {wide}.bmp"), System.Drawing.Imaging.ImageFormat.Bmp);
            solid.Save(At($"still {wide}.gif"), System.Drawing.Imaging.ImageFormat.Gif);
            new WindowsImages().WriteIcon(At($"see-through {wide}.png"), At($"icon {wide}.ico"));
        }

        File.WriteAllBytes(At("moves.webp"), Convert.FromBase64String(AMovingBackground.AWebPThatMoves));
        File.WriteAllBytes(At("still.webp"), Convert.FromBase64String(AMovingBackground.AStillWebP));
        File.WriteAllText(At("words.png"), "not a picture");
        File.WriteAllBytes(At("nothing.jpg"), []);

        // A GIF that moves, and the same one with each number of its second
        // picture's place and size wrong in turn.
        byte[] gif = Convert.FromBase64String(AMovingBackground.AGifThatMoves);
        File.WriteAllBytes(At("moves.gif"), gif);
        File.WriteAllBytes(At("clears.gif"), Convert.FromBase64String(AMovingBackground.AGifThatClears));
        File.WriteAllBytes(At("says nothing.gif"), Convert.FromBase64String(AMovingBackground.AGifThatSaysNothing));

        // Sizes that do not fit its pictures. Each is a few bytes longer than
        // the last, or the comparison would take them for one file.
        (string Name, int Wide, int High, int Left, int Top)[] odd =
        [
            ("of no size", 0, 0, 0, 0), ("too small", 10, 10, 0, 0), ("too narrow", 10, 100, 0, 0), ("beside", 64, 40, 10, 5),
            ("small and beside", 20, 20, 10, 5), ("very wide", 5000, 40, 0, 0), ("past all sense", 65535, 65535, 0, 0),
            ("just past it", 24000, 24000, 3, 3),
        ];

        for (int each = 0; each < odd.Length; each++)
        {
            byte[] one = [.. gif, .. new byte[each + 20]];
            BitConverter.GetBytes((ushort)odd[each].Wide).CopyTo(one, 6);
            BitConverter.GetBytes((ushort)odd[each].High).CopyTo(one, 8);
            BitConverter.GetBytes((ushort)odd[each].Left).CopyTo(one, 53);
            BitConverter.GetBytes((ushort)odd[each].Top).CopyTo(one, 55);
            File.WriteAllBytes(At($"size {odd[each].Name}.gif"), one);
        }

        // The second picture with no word on how long it shows.
        File.WriteAllBytes(At("no time.gif"), [.. gif[..149], .. gif[157..]]);

        TheTiffs(At);

        // Noise, which fills the table of runs many times over, with holes in
        // it, and the same with its rows in the other order a GIF may have.
        int[] noise = new int[320 * 240];
        Random dice = new(27);

        for (int at = 0; at < noise.Length; at++)
        {
            noise[at] = dice.Next(5) == 0 ? 0 : unchecked((int)0xFF000000) | (dice.Next(200) * 0x010203);
        }

        byte[] holes = DiscWright.Machine.AGifWritten.Of(320, 240, [new DiscWright.Machine.AGifWritten.APicture(noise, 7)], 1);
        File.WriteAllBytes(At("holes.gif"), holes);
        Assert.Equal(0x2C, holes[21]);
        holes[30] |= 0x40;
        File.WriteAllBytes(At("holes in the other order.gif"), holes);

        for (int wrong = 158; wrong < 166; wrong += 2)
        {
            foreach (byte by in new byte[] { 0, 250 })
            {
                byte[] damaged = (byte[])gif.Clone();
                damaged[wrong] = by;
                File.WriteAllBytes(At($"damaged {wrong} {by}.gif"), damaged);
            }
        }

        return Directory.GetFiles(_folder);
    }

    private static Bitmap APicture(int wide, int high, bool seeThrough)
    {
        Bitmap made = new(wide, high, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        int[] pixels = new int[wide * high];

        for (int at = 0; at < pixels.Length; at++)
        {
            int x = at % wide, y = at / wide;
            int alpha = seeThrough ? x * 255 / wide : 255;
            int stripe = (x / 9) + (y / 13) & 1;
            pixels[at] = (alpha << 24) | ((x * 255 / wide) << 16) | ((stripe * 200) << 8) | (y * 255 / high);
        }

        System.Drawing.Imaging.BitmapData held = made.LockBits(
            new Rectangle(0, 0, wide, high), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        Marshal.Copy(pixels, 0, held.Scan0, pixels.Length);
        made.UnlockBits(held);

        return made;
    }
}
