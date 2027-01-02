using DiscWright.Core;
using DiscWright.Linux;

using SkiaSharp;

namespace DiscWright.Tests;

/// <summary>
/// What only the Linux pictures can get wrong. That they look like the ones
/// Windows makes is in <c>WhatWindowsMakesOfPicturesToo</c>, which needs both
/// and runs on Windows.
/// </summary>
public sealed class PicturesMadeOnLinux : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwpict_" + Guid.NewGuid().ToString("N")[..8]);

    public PicturesMadeOnLinux() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string In(string name) => Path.Combine(_folder, name);

    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    [InlineData(45)]
    [InlineData(-90)]
    [InlineData(180)]
    public void Turned_about_the_middle_the_middle_stays_where_it_is(int degrees)
    {
        using (SKBitmap square = new(1000, 600))
        {
            square.Erase(SKColors.Black);
            using SKCanvas canvas = new(square);
            canvas.DrawRect(400, 200, 200, 200, new SKPaint { Color = SKColors.White });
            Save(square, "square.png");
        }

        new SkiaImages().WriteBackground(In("square.png"), In("made.png"), 500, 300, BackgroundFit.Fill, new KeptPart(Zoom: 1.2, Turned: degrees));

        using SKBitmap made = SKBitmap.Decode(In("made.png"));
        double all = 0, across = 0, down = 0;

        for (int y = 0; y < made.Height; y++)
        {
            for (int x = 0; x < made.Width; x++)
            {
                double white = made.GetPixel(x, y).Red;
                (all, across, down) = (all + white, across + (white * (x + 0.5)), down + (white * (y + 0.5)));
            }
        }

        Assert.InRange(across / all, 249.9, 250.1);
        Assert.InRange(down / all, 149.9, 150.1);
    }

    [Fact]
    public void A_small_one_made_big_keeps_its_own_colour_at_the_rim()
    {
        using (SKBitmap small = new(8, 8))
        {
            small.Erase(SKColors.Red);
            using SKCanvas canvas = new(small);
            canvas.DrawRect(4, 0, 4, 8, new SKPaint { Color = SKColors.Blue });
            Save(small, "small.png");
        }

        new SkiaImages().WriteBackground(In("small.png"), In("made.png"), 760, 480, BackgroundFit.Stretch);

        using SKBitmap made = SKBitmap.Decode(In("made.png"));
        Assert.Equal(SKColors.Red, made.GetPixel(0, 240));
        Assert.Equal(SKColors.Blue, made.GetPixel(759, 240));
    }

    [Fact]
    public void Of_an_icon_file_the_biggest_picture_is_taken_wherever_it_stands()
    {
        byte[] Pixels(int size, byte grey) => [.. Enumerable.Range(0, size * size).SelectMany(_ => new byte[] { grey, grey, grey, 255 })];
        File.WriteAllBytes(In("an.ico"), DiscWright.Machine.AnIconFile.From([(64, Pixels(64, 200)), (16, Pixels(16, 10))]));

        ImageFacts facts = new SkiaImages().Read(In("an.ico"));
        Assert.Equal((64, 64), (facts.Width, facts.Height));

        Assert.True(new SkiaImages().WriteAgain(In("an.ico"), In("an.png")));
        using SKBitmap made = SKBitmap.Decode(In("an.png"));
        Assert.Equal(200, made.GetPixel(30, 30).Red);
    }

    [Theory]
    [InlineData(".png")]
    [InlineData(".jpg")]
    [InlineData(".gif")]
    [InlineData(".bmp")]
    public void Written_again_as_each_kind_it_is_that_kind_and_the_same_picture(string kind)
    {
        using (SKBitmap halves = new(40, 30))
        {
            halves.Erase(SKColors.Blue);
            using SKCanvas canvas = new(halves);
            canvas.DrawRect(0, 0, 40, 15, new SKPaint { Color = SKColors.Red });
            Save(halves, "halves.png");
        }

        Assert.True(new SkiaImages().WriteAgain(In("halves.png"), In("again" + kind)));

        using SKCodec codec = SKCodec.Create(In("again" + kind));
        Assert.Equal(kind switch { ".png" => SKEncodedImageFormat.Png, ".jpg" => SKEncodedImageFormat.Jpeg, ".gif" => SKEncodedImageFormat.Gif, _ => SKEncodedImageFormat.Bmp }, codec.EncodedFormat);
        using SKBitmap read = SKBitmap.Decode(codec);
        Assert.InRange(read.GetPixel(20, 4).Red, 250, 255);
        Assert.InRange(read.GetPixel(20, 26).Blue, 250, 255);
    }

    private int[] PixelsOf(byte[] tiff)
    {
        File.WriteAllBytes(In("a.tif"), tiff);
        Assert.True(new SkiaImages().WriteAgain(In("a.tif"), In("a.png")));
        using SKBitmap made = SKBitmap.Decode(In("a.png"), new SKImageInfo(tiff.Length, 1, SKColorType.Bgra8888, SKAlphaType.Unpremul) with { Width = SKBitmap.DecodeBounds(In("a.png")).Width });

        return [.. made.Pixels.Select(each => unchecked((int)(uint)each))];
    }

    /// <summary>The numbers are what Windows makes of the same bytes, looked at on 2 January 2027.</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(2)]
    public void A_tiff_that_can_be_seen_through_keeps_its_colours(int? said)
    {
        int[] pixels = PixelsOf(ATiffMade.Of(ATiffMade.Colour, 4, said, 200, 100, 50, 255, 200, 100, 50, 128));
        Assert.Equal([unchecked((int)0xFFC86432), unchecked((int)0x80C86432)], pixels);

        pixels = PixelsOf(ATiffMade.Of(ATiffMade.Grey, 2, said, 200, 255, 50, 128));
        Assert.Equal([unchecked((int)0xFFC8C8C8), unchecked((int)0x80323232)], pixels);
    }

    [Fact]
    public void One_whose_colours_are_darkened_already_is_lightened_again()
    {
        int pixel = PixelsOf(ATiffMade.Of(ATiffMade.Colour, 4, 1, 100, 50, 25, 128))[0];

        Assert.Equal(0x80, pixel >>> 24);
        Assert.InRange((pixel >> 16) & 0xFF, 198, 200);
        Assert.InRange(pixel & 0xFF, 49, 51);
    }

    [Fact]
    public void One_made_for_a_printer_looks_as_it_would_on_paper()
    {
        int[] pixels = PixelsOf(ATiffMade.Of(ATiffMade.Inks, 4, null, 0, 0, 0, 0, 255, 0, 0, 0, 0, 255, 255, 0, 0, 0, 0, 255, 0, 0, 0, 128));

        Assert.Equal([0xFFFFFE, 0x009ED6, 0xE5322C, 0x181717], pixels[..4].Select(each => each & 0xFFFFFF));
        Assert.InRange(pixels[4] & 0xFF, 145, 163);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void A_jpeg_made_for_a_printer_looks_as_it_would_on_paper_too(bool mixed, bool inSteps)
    {
        // Cyan all over, and black all over the lower half.
        byte[] inks = [.. Enumerable.Range(0, 64 * 64).SelectMany(at => at < 64 * 32 ? new byte[] { 255, 0, 0, 0 } : [0, 0, 0, 255])];
        File.WriteAllBytes(In("cover.jpg"), AJpegInInks.Of(64, inks, mixed, inSteps));

        Assert.Equal((64, 64), (new SkiaImages().Read(In("cover.jpg")).Width, new SkiaImages().Read(In("cover.jpg")).Height));
        Assert.True(new SkiaImages().WriteAgain(In("cover.jpg"), In("cover.png")));

        using SKBitmap made = SKBitmap.Decode(In("cover.png"));
        SKColor cyan = made.GetPixel(30, 10), black = made.GetPixel(30, 50);
        Assert.InRange(cyan.Red, 0, 6);
        Assert.InRange(cyan.Green, 154, 162);
        Assert.InRange(cyan.Blue, 210, 218);
        Assert.InRange(black.Red, 20, 30);
    }

    [Fact]
    public void A_jpeg_made_for_a_printer_that_is_damaged_is_shown_or_refused_and_nothing_worse()
    {
        Damaged(AJpegInInks.Of(64, [.. Enumerable.Range(0, 64 * 64 * 4).Select(at => (byte)(at * 7))], mixed: true), 3);
    }

    [Fact]
    public void A_tiff_that_is_damaged_is_shown_or_refused_and_nothing_worse()
    {
        Damaged(ATiffMade.Of(ATiffMade.Colour, 4, 2, [.. Enumerable.Range(0, 80).Select(at => (byte)(at * 7))]), 1);
        Damaged(ATiffMade.Of(ATiffMade.Colour, 3, null, [.. Enumerable.Range(0, 60).Select(at => (byte)(at * 7))]), 1);
    }

    private void Damaged(byte[] whole, int step)
    {
        for (int at = 2; at < whole.Length; at += step)
        {
            byte[] damaged = [.. whole];
            damaged[at] ^= 0xFF;

            foreach (byte[] each in new[] { damaged, whole[..at] })
            {
                File.WriteAllBytes(In("damaged"), each);
                _ = new SkiaImages().Read(In("damaged"));

                try
                {
                    new SkiaImages().WriteBackground(In("damaged"), In("made.png"), 20, 20, BackgroundFit.Fill);
                }
                catch (InvalidDataException)
                {
                    // Refused, which the window says in a sentence.
                }
            }
        }
    }

    [Fact]
    public void Its_tables_may_stand_before_its_size()
    {
        byte[] jpeg = AJpegInInks.Of(8, [.. Enumerable.Repeat(new byte[] { 255, 0, 0, 0 }, 64).SelectMany(each => each)], mixed: false);
        int table = jpeg.AsSpan().IndexOf((ReadOnlySpan<byte>)[0xFF, 0xC4]);
        int length = 2 + ((jpeg[table + 2] << 8) | jpeg[table + 3]);
        File.WriteAllBytes(In("cover.jpg"), [.. jpeg[..2], .. jpeg[table..(table + length)], .. jpeg[2..]]);

        Assert.True(new SkiaImages().WriteAgain(In("cover.jpg"), In("cover.png")));
        using SKBitmap made = SKBitmap.Decode(In("cover.png"));
        Assert.InRange(made.GetPixel(4, 4).Green, 150, 166);
    }

    [Fact]
    public void One_cut_short_is_refused_as_it_is_chosen()
    {
        byte[] tiff = ATiffMade.Of(ATiffMade.Colour, 3, null, [.. Enumerable.Repeat((byte)9, 300)]);

        File.WriteAllBytes(In("whole.tif"), tiff);
        Assert.True(new SkiaImages().Read(In("whole.tif")).Readable);

        for (int length = 1; length < tiff.Length; length++)
        {
            File.WriteAllBytes(In("cut.tif"), tiff[..length]);
            Assert.False(new SkiaImages().Read(In("cut.tif")).Readable, $"{length} of {tiff.Length}");
        }
    }

    private void Save(SKBitmap picture, string name)
    {
        using SKData packed = picture.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(In(name), packed.ToArray());
    }
}
