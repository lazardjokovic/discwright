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

    private void Save(SKBitmap picture, string name)
    {
        using SKData packed = picture.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(In(name), packed.ToArray());
    }
}
