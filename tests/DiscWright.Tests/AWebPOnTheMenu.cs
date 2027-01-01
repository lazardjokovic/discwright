using System.Drawing;
using System.IO.Compression;

using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.Staging;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// A WebP can be added to a menu like any other picture, and goes onto the
/// disc as what the menu's engine can show: a GIF when it moves and a PNG
/// when it is still.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "Adding 'webp' for 'add images'
/// might fix slowdown with menu overload of animated images". The menu's
/// engine cannot show a WebP at all, so it cannot be lighter there than the
/// GIF it becomes, but it no longer has to be converted by hand first.
/// </remarks>
public sealed class AWebPOnTheMenu : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwwebp_" + Guid.NewGuid().ToString("N")[..8]);

    private string? _alsoGone;

    public AWebPOnTheMenu() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        foreach (string? folder in new[] { _folder, _alsoGone })
        {
            try
            {
                if (folder is not null)
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    // ------------------------------------------------------ what it is called

    [Fact]
    public void On_a_disc_a_webp_is_a_gif_when_it_moves_and_a_png_when_it_is_still()
    {
        string[] files = [@"C:\art\border.png", @"C:\art\fire.webp", @"C:\art\logo.WEBP"];
        Func<string, bool> moves = file => file.EndsWith("fire.webp", StringComparison.Ordinal);

        Assert.Equal("design/2.gif", MenuDesign.NameOnTheDisc(files, files[1], moves));
        Assert.Equal("design/3.png", MenuDesign.NameOnTheDisc(files, files[2], moves));

        // Nobody to ask whether it moves: still, as a picture that cannot be
        // read is taken to be everywhere else.
        Assert.Equal("design/2.png", MenuDesign.NameOnTheDisc(files, files[1]));

        // Every other kind is what it was, whatever is said about it.
        Assert.Equal("design/1.png", MenuDesign.NameOnTheDisc(files, files[0], _ => true));
    }

    [Fact]
    public void The_design_a_disc_carries_names_a_webp_as_it_was_written()
    {
        MenuDesign design = new(Pictures: [new DesignPicture(@"C:\art\fire.webp", 0, 0, 64, 40), new DesignPicture(@"C:\art\logo.webp", 0, 0, 64, 40)]);

        MenuDesign carried = design.AsADiscCarriesIt(file => file.EndsWith("fire.webp", StringComparison.Ordinal));

        Assert.Equal(["design/1.gif", "design/2.png"], carried.PicturesOrNone.Select(picture => picture.File));
    }

    [Fact]
    public void The_step_that_copies_and_the_step_that_names_ask_the_same_question()
    {
        string copies = File.ReadAllText(Repository.File("src", "DiscWright.Core", "Staging", "CopyTheDesignStep.cs"));
        string names = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "WriteTheMenuStep.cs"));

        Assert.Contains("MenuDesign.NameOnTheDisc(files, file, Moves)", copies, StringComparison.Ordinal);
        Assert.Contains("private bool Moves(string file) => pictures?.MotionOf(file) is not null;", copies, StringComparison.Ordinal);
        Assert.Contains("AsADiscCarriesIt(file => pictures?.MotionOf(file) is not null)", names, StringComparison.Ordinal);
    }

    // ------------------------------------------------------ written as a GIF

    [Fact]
    public void A_moving_webp_written_as_a_gif_moves_as_it_did()
    {
        string webp = Saved(AMovingBackground.AWebPThatMoves, "fire.webp");

        if (!ThisWindowsReadsWebP(webp))
        {
            return;
        }

        string gif = Path.Combine(_folder, "1.gif");

        Assert.True(new WindowsImages().WriteAgain(webp, gif));

        // The same two pictures for the same time, as many times round.
        PictureMotion motion = Assert.IsType<PictureMotion>(new WindowsImages().MotionOf(gif));
        Assert.Equal([200, 300], motion.Milliseconds);
        Assert.Equal(3, motion.Loops);

        // Green, then the magenta square on what the green left.
        using Image read = Image.FromFile(gif);
        System.Drawing.Imaging.FrameDimension time = new(read.FrameDimensionsList[0]);

        Assert.Equal(64, read.Width);
        Assert.Equal(40, read.Height);
        Assert.Equal(2, read.GetFrameCount(time));

        read.SelectActiveFrame(time, 0);
        Assert.True(Green(((Bitmap)read).GetPixel(32, 20)));

        read.SelectActiveFrame(time, 1);
        Assert.True(Magenta(((Bitmap)read).GetPixel(32, 20)));
        Assert.True(Green(((Bitmap)read).GetPixel(2, 2)));
    }

    [Fact]
    public void A_still_webp_written_as_a_png_keeps_its_colours()
    {
        string webp = Saved(AMovingBackground.AStillWebP, "logo.webp");

        if (!ThisWindowsReadsWebP(webp))
        {
            return;
        }

        string png = Path.Combine(_folder, "2.png");

        Assert.True(new WindowsImages().WriteAgain(webp, png));
        Assert.Null(new WindowsImages().MotionOf(png));

        using Bitmap read = new(png);
        Assert.Equal(64, read.Width);
        Assert.Equal(40, read.Height);
    }

    // ------------------------------------------------------ on a real menu

    [Fact]
    public void A_preview_carries_a_moving_webp_as_a_gif_and_a_still_one_as_a_png_and_names_them_so()
    {
        string moving = Saved(AMovingBackground.AWebPThatMoves, "fire.webp");
        string still = Saved(AMovingBackground.AStillWebP, "logo.webp");

        if (!ThisWindowsReadsWebP(moving))
        {
            return;
        }

        MenuDesign design = new(Pictures: [new DesignPicture(moving, 10, 10, 64, 40), new DesignPicture(still, 100, 10, 64, 40)]);
        string into = Path.Combine(Path.GetTempPath(), WhereAPreviewGoes.TheFolderTheyAllGoIn, Path.GetFileName(_folder));
        _alsoGone = into;

        Outcome<IReadOnlyList<string>> went = new APreviewOfTheMenu(new WindowsStageWriter(), new WindowsImages())
            .Write(AProjectWith(design), new Medium("TEST", "a test disc", 700L * 1024 * 1024), path => new FileInfo(path).Length, into);

        string page = Assert.Single(Assert.IsType<Outcome<IReadOnlyList<string>>.Ok>(went).Value);
        string beside = Path.GetDirectoryName(page)!;
        string written = File.ReadAllText(page);

        Assert.NotNull(new WindowsImages().MotionOf(Path.Combine(beside, "design", "1.gif")));
        Assert.True(File.Exists(Path.Combine(beside, "design", "2.png")));
        Assert.Empty(Directory.GetFiles(Path.Combine(beside, "design"), "*.webp"));
        Assert.Contains("design/1.gif", written, StringComparison.Ordinal);
        Assert.Contains("design/2.png", written, StringComparison.Ordinal);
        Assert.DoesNotContain(".webp", written, StringComparison.OrdinalIgnoreCase);
    }

    // ------------------------------------------------------ in the page's check

    [Fact]
    public void The_page_is_answered_with_a_gif_for_a_moving_webp_and_a_png_for_a_still_one()
    {
        string moving = Saved(AMovingBackground.AWebPThatMoves, "fire.webp");
        string still = Saved(AMovingBackground.AStillWebP, "logo.webp");

        if (!ThisWindowsReadsWebP(moving))
        {
            return;
        }

        string page = Path.Combine(_folder, "AUTORUN");
        string asked = Path.Combine(page, PicturesThePageAsksFor.AskedFolder);
        Directory.CreateDirectory(asked);
        File.WriteAllText(Path.Combine(asked, "1.txt"), moving, System.Text.Encoding.Unicode);
        File.WriteAllText(Path.Combine(asked, "2.txt"), still, System.Text.Encoding.Unicode);

        new PicturesThePageAsksFor(new WindowsImages()).Answer(page);

        string answers = Path.Combine(page, PicturesThePageAsksFor.CheckedFolder);
        Assert.Equal(["1.gif", "2.png"], Directory.GetFiles(answers).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.NotNull(new WindowsImages().MotionOf(Path.Combine(answers, "1.gif")));
    }

    // ------------------------------------------------------ kept in a look

    [Fact]
    public void A_look_keeps_a_moving_webp_of_its_design_moving_both_ways()
    {
        string moving = Saved(AMovingBackground.AWebPThatMoves, "fire.webp");

        if (!ThisWindowsReadsWebP(moving))
        {
            return;
        }

        LooksAsFiles looks = new(new WindowsImages());
        string file = Path.Combine(_folder, "fire" + ALookFile.Ending);

        Assert.Null(looks.Keep(new AKeptLook(Design: new MenuDesign(Pictures: [new DesignPicture(moving, 0, 0, 64, 40)])), file));

        using (ZipArchive zip = ZipFile.OpenRead(file))
        {
            using MemoryStream inside = new();
            zip.GetEntry("fire.webp")!.Open().CopyTo(inside);
            Assert.Equal(File.ReadAllBytes(moving), inside.ToArray());
        }

        Outcome<AKeptLook> used = looks.Use(file, Path.Combine(_folder, "used"));
        Assert.False(used is Outcome<AKeptLook>.No refused, used is Outcome<AKeptLook>.No no ? no.Refusal.Headline + ": " + no.Refusal.Because : "");
        AKeptLook back = Assert.IsType<Outcome<AKeptLook>.Ok>(used).Value;
        string picture = Assert.Single(back.Design!.PicturesOrNone).File;

        Assert.Equal(File.ReadAllBytes(moving), File.ReadAllBytes(picture));
        Assert.NotNull(new WindowsImages().MotionOf(picture));
    }

    [Fact]
    public void A_look_still_writes_a_still_webp_of_its_design_again()
    {
        string still = Saved(AMovingBackground.AStillWebP, "logo.webp");

        if (!ThisWindowsReadsWebP(still))
        {
            return;
        }

        LooksAsFiles looks = new(new WindowsImages());
        string file = Path.Combine(_folder, "logo" + ALookFile.Ending);

        Assert.Null(looks.Keep(new AKeptLook(Design: new MenuDesign(Pictures: [new DesignPicture(still, 0, 0, 64, 40)])), file));

        using ZipArchive zip = ZipFile.OpenRead(file);
        using MemoryStream inside = new();
        zip.GetEntry("logo.webp")!.Open().CopyTo(inside);

        Assert.NotEqual(File.ReadAllBytes(still), inside.ToArray());
    }

    // ---------------------------------------------------------- helpers

    private string Saved(string base64, string name)
    {
        string path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, Convert.FromBase64String(base64));
        return path;
    }

    private DiscProject AProjectWith(MenuDesign design)
    {
        string game = Path.Combine(_folder, "game");
        Directory.CreateDirectory(game);
        File.WriteAllBytes(Path.Combine(game, "setup_a_game.exe"), new byte[1000]);

        ListedFile installer = new("setup_a_game.exe", 1000);

        return new DiscProject(
            "A GAME",
            [new GameFolder(game, GameKind.GogInstaller, "A Game", "A Game", installer, [installer], [], null)],
            new DiscOptions(Design: design));
    }

    private static bool Green(Color pixel) => pixel.G > 170 && pixel.R < 40 && pixel.B < 40;

    private static bool Magenta(Color pixel) => pixel.R > 180 && pixel.B > 180 && pixel.G < 40;

    /// <summary>Windows 10 and 11 ship a WebP codec; a server image may not.</summary>
    private static bool ThisWindowsReadsWebP(string path)
    {
        try
        {
            using FileStream file = File.OpenRead(path);
            return System.Windows.Media.Imaging.BitmapDecoder.Create(
                file,
                System.Windows.Media.Imaging.BitmapCreateOptions.None,
                System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames.Count > 0;
        }
        catch (NotSupportedException)
        {
            return false;
        }
    }
}
