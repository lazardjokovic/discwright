using System.Drawing;
using System.Drawing.Imaging;

using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// A picture over 20 MB or 4,096 pixels, made smaller for the menu rather than
/// refused. xniwo, discwright#98, 20 December 2026, met the refusal with
/// animations of 39.7 MB.
/// </summary>
public sealed class APictureTooBigForAMenu : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwtoobig_" + Guid.NewGuid().ToString("N")[..8]);

    public APictureTooBigForAMenu() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private string At(string name) => Path.Combine(_folder, name);

    [Theory]
    [InlineData("wide.png", 5000, 40, 4096, 33)]
    [InlineData("high.jpg", 60, 8192, 30, 4096)]
    [InlineData("both.png", 4500, 4500, 4096, 4096)]
    // A BMP is never packed, so what it may weigh is reached first.
    [InlineData("both.bmp", 4500, 4500, 2152, 2152)]
    [InlineData("just.png", 4096, 10, 4096, 10)]
    // So thin that its other side would come to nothing.
    [InlineData("thread.png", 9000, 1, 4096, 1)]
    public void One_too_long_keeps_its_shape_and_fits(string name, int wide, int high, int toWide, int toHigh)
    {
        using (Bitmap given = new(wide, high, PixelFormat.Format24bppRgb))
        {
            using Graphics drawing = Graphics.FromImage(given);
            drawing.Clear(Color.FromArgb(20, 120, 220));
            given.Save(At(name), name.EndsWith("jpg", StringComparison.Ordinal) ? ImageFormat.Jpeg : name.EndsWith("bmp", StringComparison.Ordinal) ? ImageFormat.Bmp : ImageFormat.Png);
        }

        byte[] before = File.ReadAllBytes(At(name));

        Assert.True(new WindowsImages().WriteAgain(At(name), At("made-" + name)));

        using Bitmap made = new(At("made-" + name));
        Assert.Equal(new Size(toWide, toHigh), made.Size);

        // One colour all over stays it to the very edges: no dark rim.
        foreach ((int x, int y) in new[] { (0, 0), (toWide - 1, toHigh - 1), (toWide / 2, toHigh / 2) })
        {
            Color seen = made.GetPixel(x, y);
            Assert.InRange(seen.R, 17, 23);
            Assert.InRange(seen.G, 117, 123);
            Assert.InRange(seen.B, 217, 223);
        }

        Assert.Equal(before, File.ReadAllBytes(At(name)));
    }

    [Fact]
    public void What_is_see_through_stays_so()
    {
        using (Bitmap given = new(5000, 100, PixelFormat.Format32bppArgb))
        {
            using Graphics drawing = Graphics.FromImage(given);
            drawing.Clear(Color.Transparent);
            drawing.FillRectangle(Brushes.Red, 0, 0, 2500, 100);
            given.Save(At("half.png"), ImageFormat.Png);
        }

        Assert.True(new WindowsImages().WriteAgain(At("half.png"), At("made.png")));

        using Bitmap made = new(At("made.png"));
        Assert.Equal(Color.FromArgb(255, 255, 0, 0).ToArgb(), made.GetPixel(1000, 40).ToArgb());
        Assert.Equal(0, made.GetPixel(3000, 40).A);
    }

    /// <summary>A photograph kept as a PNG packs to nearly nothing less, so it is made smaller until it does fit.</summary>
    [Fact]
    public void One_that_weighs_too_much_is_made_to_weigh_less()
    {
        // Noise: the worst there is to pack. 2,900 by 2,600 is under the
        // sides' limit, and about 22 MB.
        SaveNoise(At("noise.png"), 2900, 2600);
        Assert.True(new FileInfo(At("noise.png")).Length > HowBigAPictureMayBe.MostAPictureOfADesignWeighs);

        Assert.True(new WindowsImages().WriteAgain(At("noise.png"), At("made.png")));

        Assert.True(new FileInfo(At("made.png")).Length <= HowBigAPictureMayBe.MostAPictureOfADesignWeighs);
        using Bitmap made = new(At("made.png"));
        Assert.InRange(made.Width, 2000, 2899);
        Assert.InRange(made.Width / (double)made.Height, 1.11, 1.12);
    }

    /// <summary>It goes on moving, as long as it did, and smaller. Until 2.6.0 it stood still, and nothing said so.</summary>
    [Fact]
    public void An_animation_too_long_goes_on_moving()
    {
        WriteAGif(At("strip.gif"), 5000, 20, 4);
        WindowsImages images = new();

        Assert.True(images.WriteAgain(At("strip.gif"), At("made.gif")));

        Assert.Equal(4, images.MotionOf(At("made.gif"))!.Milliseconds.Count);
        Assert.Equal(images.MotionOf(At("strip.gif"))!.Milliseconds, images.MotionOf(At("made.gif"))!.Milliseconds);
        Assert.Equal((4096, 16), (images.Read(At("made.gif")).Width, images.Read(At("made.gif")).Height));
    }

    /// <summary>
    /// One whose pictures, written whole, come to more than a menu's may. The
    /// first one asked is a few of them, so it is not written whole for nothing.
    /// </summary>
    [Fact]
    public void An_animation_that_weighs_too_much_goes_on_moving()
    {
        WriteAGif(At("noise.gif"), 900, 700, 40, noise: true);
        WindowsImages images = new();

        Assert.True(images.WriteAgain(At("noise.gif"), At("made.gif")));

        ImageFacts made = images.Read(At("made.gif"));
        Assert.True(new FileInfo(At("made.gif")).Length <= HowBigAPictureMayBe.MostAPictureOfADesignWeighs);
        Assert.Equal(40, images.MotionOf(At("made.gif"))!.Milliseconds.Count);
        Assert.InRange(made.Width, 500, 899);
        Assert.InRange(made.Width / (double)made.Height, 1.27, 1.30);
    }

    /// <summary>The rules by themselves.</summary>
    [Fact]
    public void How_much_smaller_is_worked_out_from_its_sides_and_its_weight()
    {
        Assert.Equal(1, APictureMadeToFit.ByItsSides(4096, 4096, 4096, moves: false));
        Assert.Equal(0.5, APictureMadeToFit.ByItsSides(8192, 10, 4096, moves: false));
        Assert.Equal(1, APictureMadeToFit.ByItsSides(4096, 4096, 4096, moves: true));

        // A moving one that has to be smaller is no bigger than an old engine
        // can hold a hundred of.
        double by = APictureMadeToFit.ByItsSides(8192, 8192, 4096, moves: true);
        Assert.Equal(APictureMadeToFit.MostOfAMovingOne, 8192.0 * by * 8192 * by, 0);

        Assert.Equal(1, APictureMadeToFit.ByItsWeight(100, 100));
        Assert.Equal(0.47, APictureMadeToFit.ByItsWeight(400, 100), 6);
        Assert.Equal(1, APictureMadeToFit.Side(1, 0.1));
    }

    [Fact]
    public void A_pixel_made_of_several_is_what_they_come_to()
    {
        const int Red = unchecked((int)0xFFFF0000);
        const int Blue = unchecked((int)0xFF0000FF);

        // Red and blue make purple. Red and three of nothing is not half there.
        // Red twice and nothing twice is, and is red, not a dark red.
        Assert.Equal(unchecked((int)0xFF800080), Assert.Single(APictureMadeToFit.Averaged([Red, Blue, Red, Blue], 2, 2, 1, 1)));
        Assert.Equal(0, Assert.Single(APictureMadeToFit.Averaged([Red, 0, 0, 0], 2, 2, 1, 1)));
        Assert.Equal(Red, Assert.Single(APictureMadeToFit.Averaged([Red, Red, 0, 0], 2, 2, 1, 1)));
        // Three into two: every old pixel is in one of the new.
        Assert.Equal([Red, Blue], APictureMadeToFit.Averaged([Red, Blue, Blue], 3, 1, 2, 1));
    }

    /// <summary>The disc sets aside what one may come to, and never more than the most.</summary>
    [Theory]
    [InlineData("a.png", 1000, 1000)]
    [InlineData("a.gif", 1000, 10_000)]
    [InlineData("a.png", 90_000_000, 20_971_520)]
    [InlineData("a.gif", 90_000_000, 20_971_520)]
    public void The_disc_keeps_room_for_what_is_written(string file, long weighs, long room)
    {
        DiscProject without = new("DISC", [], new DiscOptions());
        DiscProject with = new("DISC", [], new DiscOptions(Design: new MenuDesign(Pictures: [new DesignPicture(@"C:\art\" + file, 0, 0, 10, 10)])));

        Assert.Equal(room, DiscOverhead.For(with, _ => weighs) - DiscOverhead.For(without, _ => weighs));
    }

    private static void SaveNoise(string path, int wide, int high)
    {
        int[] pixels = Noise(wide * high, 7);
        using Bitmap given = new(wide, high, PixelFormat.Format32bppArgb);
        BitmapData into = given.LockBits(new Rectangle(0, 0, wide, high), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        System.Runtime.InteropServices.Marshal.Copy(pixels, 0, into.Scan0, pixels.Length);
        given.UnlockBits(into);
        given.Save(path, ImageFormat.Png);
    }

    private static int[] Noise(int many, int seed)
    {
        Random chance = new(seed);
        int[] pixels = new int[many];

        for (int at = 0; at < many; at++)
        {
            pixels[at] = unchecked((int)0xFF000000) | chance.Next(0x1000000);
        }

        return pixels;
    }

    private static void WriteAGif(string path, int wide, int high, int many, bool noise = false)
    {
        List<AGifWritten.APicture> pictures = [];

        for (int at = 0; at < many; at++)
        {
            pictures.Add(new AGifWritten.APicture(
                noise ? Noise(wide * high, at) : [.. Enumerable.Repeat(unchecked((int)0xFF000000) | (40 * (at + 1)), wide * high)], 5 + at));
        }

        File.WriteAllBytes(path, AGifWritten.Of(wide, high, pictures, 0));
    }
}
