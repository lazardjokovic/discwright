using System.Drawing;
using System.Drawing.Imaging;
using DiscWright.Core;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// An animated GIF added to a menu as a picture goes on moving.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 12 December 2026: one added in the page that
/// arranges stood still there and on the disc. Every picture of a design is
/// written again from its pixels before the menu's engine sees it, and what
/// wrote it wrote a GIF's first picture and no more.
/// </remarks>
public sealed class AGifWrittenAgain : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwgif_" + Guid.NewGuid().ToString("N")[..8]);

    public AGifWrittenAgain() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    private string Saved(string base64, string name)
    {
        string path = Path.Combine(_folder, name);

        File.WriteAllBytes(path, Convert.FromBase64String(base64));
        return path;
    }

    private string Again(string source, string name = "again.gif")
    {
        string copy = Path.Combine(_folder, name);

        Assert.True(new WindowsImages().WriteAgain(source, copy));
        return copy;
    }

    /// <summary>
    /// One picture of a GIF as the file stores it, read by Windows' own
    /// decoder, which is not what wrote it: blue, green, red and alpha, a
    /// row after a row.
    /// </summary>
    private static byte[] Stored(string gif, int picture, out int wide)
    {
        using FileStream file = File.OpenRead(gif);
        var frame = System.Windows.Media.Imaging.BitmapDecoder.Create(
            file,
            System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
            System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames[picture];
        var pixels = new System.Windows.Media.Imaging.FormatConvertedBitmap(frame, System.Windows.Media.PixelFormats.Bgra32, null, 0);
        byte[] all = new byte[pixels.PixelWidth * pixels.PixelHeight * 4];

        pixels.CopyPixels(all, pixels.PixelWidth * 4, 0);
        wide = pixels.PixelWidth;
        return all;
    }

    private static Color At(string gif, int picture, int x, int y)
    {
        byte[] all = Stored(gif, picture, out int wide);
        int at = ((y * wide) + x) * 4;

        return Color.FromArgb(all[at + 3], all[at + 2], all[at + 1], all[at]);
    }

    private static int PicturesOf(string gif)
    {
        using FileStream file = File.OpenRead(gif);

        return System.Windows.Media.Imaging.BitmapDecoder.Create(
            file,
            System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
            System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames.Count;
    }

    /// <summary>A GIF of so many pictures, each one colour all over and different from the last.</summary>
    private string AGifOf(int pictures, int wide, int high, string name)
    {
        var encoder = new System.Windows.Media.Imaging.GifBitmapEncoder();

        for (int at = 0; at < pictures; at++)
        {
            byte[] pixels = new byte[wide * high * 4];

            for (int pixel = 0; pixel < pixels.Length; pixel += 4)
            {
                pixels[pixel] = (byte)(at * 37);
                pixels[pixel + 1] = (byte)(at * 91);
                pixels[pixel + 2] = (byte)(at * 53);
                pixels[pixel + 3] = 255;
            }

            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(
                System.Windows.Media.Imaging.BitmapSource.Create(
                    wide, high, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, pixels, wide * 4)));
        }

        string path = Path.Combine(_folder, name);

        using (FileStream file = File.Create(path))
        {
            encoder.Save(file);
        }

        return path;
    }

    // xniwo, discwright#98, 20 December 2026: a long strip of text added as
    // a GIF skipped most of itself, because a hundred pictures were kept
    // whatever their size. A small picture keeps as many as the memory a
    // hundred the size of the menu take.
    [Fact]
    public void A_small_gif_keeps_more_than_a_hundred_pictures()
    {
        string small = AGifOf(300, 40, 20, "small.gif");

        Assert.Equal(300, PicturesOf(Again(small, "small-again.gif")));
    }

    [Fact]
    public void A_small_gif_longer_than_was_ever_measured_keeps_the_most_measured()
    {
        string long_ = AGifOf(900, 8, 8, "long.gif");

        Assert.Equal(800, PicturesOf(Again(long_, "long-again.gif")));
    }

    [Fact]
    public void A_gif_the_size_of_the_menu_keeps_about_what_it_always_did()
    {
        string big = AGifOf(120, 760, 480, "big.gif");

        Assert.Equal(107, PicturesOf(Again(big, "big-again.gif")));
    }

    [Fact]
    public void Every_picture_is_written_again_at_its_own_time_and_it_goes_round_as_often()
    {
        string copy = Again(Saved(AMovingBackground.AGifThatMoves, "moving.gif"));
        PictureMotion? motion = new WindowsImages().MotionOf(copy);

        Assert.NotNull(motion);
        Assert.Equal([200, 300], motion.Milliseconds);
        Assert.Equal(0, motion.Loops);
        Assert.Equal(2, PicturesOf(copy));
    }

    [Fact]
    public void Each_picture_is_whole_as_it_showed_and_not_the_patch_the_file_stored()
    {
        // The file stores its second picture as the square alone. Written
        // again, each picture is the whole of what showed.
        string copy = Again(Saved(AMovingBackground.AGifThatMoves, "moving.gif"));

        Assert.Equal(Color.FromArgb(255, 0, 200, 0), At(copy, 0, 32, 20));
        Assert.Equal(Color.FromArgb(255, 0, 200, 0), At(copy, 0, 1, 1));
        Assert.Equal(Color.FromArgb(255, 220, 0, 220), At(copy, 1, 32, 20));
        Assert.Equal(Color.FromArgb(255, 0, 200, 0), At(copy, 1, 1, 1));
    }

    [Fact]
    public void Nothing_of_the_file_but_its_pixels_is_in_the_copy()
    {
        string source = Saved(AMovingBackground.AGifThatMoves, "moving.gif");
        byte[] copy = File.ReadAllBytes(Again(source));

        Assert.NotEqual(File.ReadAllBytes(source), copy);
        Assert.Equal("GIF89a", System.Text.Encoding.ASCII.GetString(copy, 0, 6));
        Assert.Equal(0x3B, copy[^1]);
    }

    [Fact]
    public void One_that_says_nothing_of_time_or_rounds_plays_once_at_a_tenth_of_a_second()
    {
        // As browsers show it, and so as its maker saw it: see MovingBackground.
        string copy = Again(Saved(AMovingBackground.AGifThatSaysNothing, "says nothing.gif"));
        PictureMotion? motion = new WindowsImages().MotionOf(copy);

        Assert.NotNull(motion);
        Assert.Equal([100, 100], motion.Milliseconds);
        Assert.Equal(1, motion.Loops);
        Assert.DoesNotContain("NETSCAPE", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(copy)), StringComparison.Ordinal);
    }

    [Fact]
    public void Where_a_picture_shows_nothing_the_copy_shows_nothing()
    {
        // The green is cleared away after it shows, so the square stands on
        // nothing: see-through, and not the green left under it.
        string copy = Again(Saved(AMovingBackground.AGifThatClears, "clears.gif"));

        Assert.Equal(Color.FromArgb(255, 0, 200, 0), At(copy, 0, 1, 1));
        Assert.Equal(Color.FromArgb(255, 220, 0, 220), At(copy, 1, 32, 20));
        Assert.Equal(0, At(copy, 1, 1, 1).A);
    }

    [Fact]
    public void A_still_gif_is_one_picture_as_it_was()
    {
        string still = Path.Combine(_folder, "still.gif");

        using (Bitmap one = new(20, 10))
        {
            using Graphics drawing = Graphics.FromImage(one);

            drawing.Clear(Color.Red);
            one.Save(still, ImageFormat.Gif);
        }

        string copy = Again(still);

        Assert.Null(new WindowsImages().MotionOf(copy));
        Assert.Equal(1, PicturesOf(copy));
    }

    [Fact]
    public void A_gif_asked_for_as_a_png_is_its_first_picture()
    {
        string copy = Path.Combine(_folder, "again.png");

        Assert.True(new WindowsImages().WriteAgain(Saved(AMovingBackground.AGifThatMoves, "moving.gif"), copy));

        using Image read = Image.FromFile(copy);

        Assert.Equal(ImageFormat.Png.Guid, read.RawFormat.Guid);
    }

    [Fact]
    public void Big_busy_pictures_come_back_pixel_for_pixel()
    {
        // Enough pixels, and enough unlike their neighbours, to fill the
        // table of runs many times over: 4096 of them, then it starts again.
        // Two pictures of 200 colours, written by Windows' own encoder, which
        // gives each no time.
        const int Wide = 320, High = 240;
        string source = Path.Combine(_folder, "busy.gif");
        Random dice = new(1212);
        var colours = new System.Windows.Media.Imaging.BitmapPalette(
            [.. Enumerable.Range(0, 200).Select(_ => System.Windows.Media.Color.FromRgb((byte)dice.Next(256), (byte)dice.Next(256), (byte)dice.Next(256)))]);
        byte[][] pictures = [new byte[Wide * High], new byte[Wide * High]];

        for (int at = 0; at < Wide * High; at++)
        {
            pictures[0][at] = (byte)dice.Next(200);
            pictures[1][at] = (byte)(((at % Wide) / 7 + (at / Wide) / 5) % 200);
        }

        var encoder = new System.Windows.Media.Imaging.GifBitmapEncoder();

        foreach (byte[] picture in pictures)
        {
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(System.Windows.Media.Imaging.BitmapSource.Create(
                Wide, High, 96, 96, System.Windows.Media.PixelFormats.Indexed8, colours, picture, Wide)));
        }

        using (FileStream file = File.Create(source))
        {
            encoder.Save(file);
        }

        Assert.Equal(2, PicturesOf(source));

        string copy = Again(source);

        Assert.Equal(2, PicturesOf(copy));

        for (int picture = 0; picture < 2; picture++)
        {
            byte[] now = Stored(copy, picture, out int wide);

            Assert.Equal(Wide, wide);
            Assert.Equal(Wide * High * 4, now.Length);

            for (int at = 0; at < Wide * High; at++)
            {
                System.Windows.Media.Color was = colours.Colors[pictures[picture][at]];

                if (now[at * 4] != was.B || now[(at * 4) + 1] != was.G || now[(at * 4) + 2] != was.R || now[(at * 4) + 3] != 255)
                {
                    Assert.Fail($"Picture {picture + 1} differs at {at % Wide}, {at / Wide}.");
                }
            }
        }
    }
}
