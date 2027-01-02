using System.Reflection;

using DiscWright.Linux.ThePage;
using DiscWright.Menu;

using SkiaSharp;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>
/// What is kept of a menu's window here, held to shape.exe, the program every
/// such disc carries, which does it on Windows.
/// </summary>
public sealed class AWindowCutToAShape : IDisposable
{
    private static readonly MethodInfo OnWindows =
        Assembly.Load(MenuWriter.WhatShapesTheWindow()).GetType("Shaper", throwOnError: true)!.GetMethod("Kept")!;

    private readonly string _folder = Directory.CreateTempSubdirectory("dw-shape").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>The line as the menu writes it.</summary>
    private static string Line(string from, int wide = 760, int high = 480) =>
        $"\"\\\\linux\\disc\\AUTORUN\\shape.exe\" \"DiscWright 1767340800000\" \"{from}\" {wide} {high}";

    private static IReadOnlyList<APieceOfAWindow> Kept(string from, int wide, int high, int pageWide = 760, int pageHigh = 480) =>
        TheShapeOfAWindow.Asked(Line(from, pageWide, pageHigh))!.KeptOf(wide, high)!;

    /// <summary>The window drawn with letters: # is kept.</summary>
    private static string[] Drawn(IEnumerable<APieceOfAWindow> kept, int wide, int high)
    {
        char[][] rows = [.. Enumerable.Range(0, high).Select(_ => new string('.', wide).ToCharArray())];

        foreach (APieceOfAWindow piece in kept)
        {
            for (int y = piece.Top; y < piece.Top + piece.High; y++)
            {
                Array.Fill(rows[y], '#', piece.Left, piece.Wide);
            }
        }

        return [.. rows.Select(row => new string(row))];
    }

    private string APicture(params string[] rows)
    {
        string path = Path.Combine(_folder, "a border & more.png");
        using SKBitmap picture = new(rows[0].Length, rows.Length, SKColorType.Rgba8888, SKAlphaType.Unpremul);

        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                picture.SetPixel(x, y, new SKColor(200, 100, 50, rows[y][x] switch { '#' => 255, '+' => 128, '-' => 127, _ => 0 }));
            }
        }

        using SKData png = picture.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(path, png.ToArray());

        return path;
    }

    [Fact]
    public void Any_picture_over_any_window_is_cut_as_on_Windows()
    {
        Random any = new(20270102);

        for (int time = 0; time < 400; time++)
        {
            int w = any.Next(1, 60), h = any.Next(1, 60), wide = any.Next(1, 130), high = any.Next(1, 130);
            bool[] inside = [.. Enumerable.Range(0, w * h).Select(_ => any.Next(3) > 0)];
            List<int> there = (List<int>)OnWindows.Invoke(null, [inside, w, h, wide, high, 0, 0])!;
            IEnumerable<int> here = TheShapeOfAWindow.Kept(inside, w, h, wide, high)
                .SelectMany(each => new[] { each.Left, each.Top, each.Left + each.Wide, each.Top + each.High });

            Assert.Equal(there, here);
        }
    }

    [Fact]
    public void What_is_see_through_from_the_edge_is_cut_away_and_a_hole_in_the_middle_is_not()
    {
        string path = APicture(
            "..####..",
            ".#....#.",
            "+#.##.#-",
            ".#....#.",
            "..####..");

        Assert.Equal(
            [
                "..####..",
                ".######.",
                "#######.",
                ".######.",
                "..####..",
            ],
            Drawn(Kept(PathsInThePage.Into(path), 8, 5), 8, 5));
    }

    [Fact]
    public void A_way_in_is_followed_from_every_side()
    {
        string[] picture =
        [
            "###.###",
            "###.###",
            "#######",
            "..###..",
            "#######",
            "###.###",
            "###.###",
        ];

        Assert.Equal(picture, Drawn(Kept(PathsInThePage.Into(APicture(picture)), 7, 7), 7, 7));
    }

    [Fact]
    public void Round_corners_grow_with_the_page_and_are_the_same_at_every_corner()
    {
        string[] once = Drawn(Kept("round:4", 20, 12, 20, 12), 20, 12);

        Assert.Equal("..################..", once[0]);
        Assert.Equal(new string('#', 20), once[4]);
        Assert.Equal(once, once.Reverse());
        Assert.All(once, row => Assert.Equal(row, new string([.. row.Reverse()])));

        // Twice as big, twice as round: the first whole row is the eighth.
        string[] twice = Drawn(Kept("round:4", 40, 24, 20, 12), 40, 24);
        Assert.Equal(".....##############################.....", twice[0]);
        Assert.Equal(new string('#', 40), twice[8]);

        Assert.All(Drawn(Kept("round:0", 20, 12, 20, 12), 20, 12), row => Assert.Equal(new string('#', 20), row));
    }

    [Theory]
    [InlineData("\"\\\\linux\\d\\AUTORUN\\other.exe\" \"t\" \"round:4\" 760 480")]
    [InlineData("\"\\\\linux\\d\\AUTORUN\\shape.exe\" \"t\" \"round:4\" 0 480")]
    [InlineData("\"\\\\linux\\d\\AUTORUN\\shape.exe\" \"t\" \"round:4\" 760 480 & more")]
    [InlineData("shape.exe x")]
    [InlineData("")]
    public void Another_line_asks_for_nothing(string line) => Assert.Null(TheShapeOfAWindow.Asked(line));

    [Fact]
    public void A_picture_that_is_none_cuts_nothing()
    {
        string path = Path.Combine(_folder, "none.png");
        Assert.Null(TheShapeOfAWindow.Asked(Line(path))!.KeptOf(760, 480));

        File.WriteAllText(path, "not a picture");
        Assert.Null(TheShapeOfAWindow.Asked(Line(path))!.KeptOf(760, 480));
    }
}
