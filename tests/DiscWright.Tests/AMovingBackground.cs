using System.Diagnostics;
using System.Drawing;
using System.Text;

using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Menu;
using DiscWright.Platform;
using DiscWright.Staging;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// An animated WebP or GIF chosen as the background moves on the disc. The
/// owner, 5 December 2026, after the first test of an animated WebP showed
/// only its first picture; xniwo asked for it in discwright#98.
/// </summary>
/// <remarks>
/// The pictures are read and written here with Windows' own decoders, as the
/// app does. Which picture comes next runs under cscript in menu.js; the menu
/// changing picture on screen is driven in the lab's anim-menu.ps1, because
/// nothing here can watch an HTA draw.
/// </remarks>
public sealed class AMovingBackground : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwmove_" + Guid.NewGuid().ToString("N")[..8]);

    /// <summary>A preview's folder, which has to sit where the window puts one.</summary>
    private string? _alsoGone;

    public AMovingBackground() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        foreach (string? folder in new[] { _folder, _alsoGone })
        {
            if (folder is null || !Directory.Exists(folder))
            {
                continue;
            }

            try
            {
                foreach (FileInfo file in new DirectoryInfo(folder).EnumerateFiles("*", SearchOption.AllDirectories))
                {
                    file.Attributes = FileAttributes.Normal;
                }

                Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    // Made with Pillow and kept as text. 64 by 40, two pictures: all green,
    // then a 16 by 16 magenta square in the middle. Both files store the
    // second picture as the square alone, so a picture read back whole, with
    // green in its corner, was laid on the one before it.

    /// <summary>WebP, lossless, 200 and 300 ms, three times round.</summary>
    internal const string AWebPThatMoves =
        "UklGRoQAAABXRUJQVlA4WAoAAAACAAAAPwAAJwAAQU5JTQYAAAAAAAAAAwBBTk1GKAAAAAAAAAAAAD8AACcAAMgAAAJWUDhMDwAAAC8/wAkAB1DkiP4HIqL/AQBB"
        + "Tk1GKAAAAAwAAAYAAA8AAA8AACwBAABWUDhMEAAAAC8PwAMABxDlLnf/AxHR/wA=";

    /// <summary>GIF, 20 and 30 hundredths, for ever, each picture left for the next.</summary>
    internal const string AGifThatMoves =
        "R0lGODlhQAAoAIEAAADIAAAAAAAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQEFAAAACwAAAAAQAAoAAAIVAABCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLF"
        + "ixgzatzIsaPHjyBDihxJsqTJkyhTqlzJsqXLlzBjypxJs6bNmzhz6tzJs6fPn0CDCh1KtKjRowQDAgAh+QQEHgAAACwYAAwAEAAQAIEAyADcANwAAAAAAAAI"
        + "HQADCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLFgQEBADs=";

    /// <summary>GIF with no times at all and no loop count: played once, as browsers do.</summary>
    internal const string AGifThatSaysNothing =
        "R0lGODdhQAAoAIEAAADIAAAAAAAAAAAAACwAAAAAQAAoAAAIVAABCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLFixgzatzIsaPHjyBDihxJsqTJkyhTqlzJsqXL"
        + "lzBjypxJs6bNmzhz6tzJs6fPn0CDCh1KtKjRowQDAgAh+QQBAAACACwYAAwAEAAQAIEAyADcANwAAAAAAAAIHQADCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLF"
        + "gQEBADs=";

    /// <summary>
    /// <see cref="AGifThatMoves"/> with the green picture cleared away after
    /// it shows, its disposal byte made 2 by hand: the square then shows on
    /// nothing.
    /// </summary>
    internal const string AGifThatClears =
        "R0lGODlhQAAoAIEAAADIAAAAAAAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQIFAAAACwAAAAAQAAoAAAIVAABCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLF"
        + "ixgzatzIsaPHjyBDihxJsqTJkyhTqlzJsqXLlzBjypxJs6bNmzhz6tzJs6fPn0CDCh1KtKjRowQDAgAh+QQEHgAAACwYAAwAEAAQAIEAyADcANwAAAAAAAAI"
        + "HQADCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLFgQEBADs=";

    /// <summary>
    /// <see cref="AGifThatMoves"/> with the square put back after it shows,
    /// disposal 3 by hand, and a third picture that is the same square moved
    /// to the top left: green in the middle again, magenta in the corner.
    /// </summary>
    private const string AGifThatPutsBack =
        "R0lGODlhQAAoAIEAAADIAAAAAAAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQEFAAAACwAAAAAQAAoAAAIVAABCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLF"
        + "ixgzatzIsaPHjyBDihxJsqTJkyhTqlzJsqXLlzBjypxJs6bNmzhz6tzJs6fPn0CDCh1KtKjRowQDAgAh+QQMHgAAACwYAAwAEAAQAIEAyADcANwAAAAAAAAI"
        + "HQADCBxIsKDBgwgTKlzIsKHDhxAjSpxIsaLFgQEBACH5BAQeAAAALAAAAAAQABAAgQDIANwA3AAAAAAAAAgdAAMIHEiwoMGDCBMqXMiwocOHECNKnEixosWB"
        + "AQEAOw==";

    /// <summary>A still WebP, 64 by 40, in four coloured quarters.</summary>
    internal const string AStillWebP =
        "UklGRpAAAABXRUJQVlA4TIMAAAAvP8AJAH+gJgDQBH4qUJDgXD75rIbSSJKU86fIoXvKP5QP5l+dmgBAGtbFC++yhSFMYGY7GIX5D4D5gUAPbPCvo781LVsFV7j2"
        + "bLzsHTrMFiFHnfiApraVMLNRgUMDothFK2gcexjBDkZwfDtTRP8nIGlTofXj07cmPfT2QY3ucFo/AAA=";

    // ------------------------------------------------- which pictures are kept

    [Fact]
    public void A_still_picture_keeps_nothing()
    {
        Assert.Empty(MovingBackground.Keeping([]));
        Assert.Empty(MovingBackground.Keeping([100]));
    }

    [Fact]
    public void Every_picture_is_kept_at_its_own_time_when_there_are_few_enough()
    {
        // xniwo's own: 64 pictures at a tenth of a second.
        IReadOnlyList<KeptPicture> kept = MovingBackground.Keeping([.. Enumerable.Repeat(100, 64)]);

        Assert.Equal(64, kept.Count);
        Assert.Equal(Enumerable.Range(0, 64), kept.Select(picture => picture.From));
        Assert.All(kept, picture => Assert.Equal(100, picture.Milliseconds));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    public void A_picture_that_says_no_time_shows_for_a_tenth_of_a_second(int said)
    {
        Assert.Equal([100, 250], MovingBackground.Keeping([said, 250]).Select(picture => picture.Milliseconds));
    }

    // xniwo, discwright#98, 20 December 2026: a long strip of text added to
    // a menu as a GIF "seems to skip most of it": of its 3,150 pictures a
    // hundred were kept. The hundred was reckoned for a picture the size of
    // the menu. Measured in the menu's engine on 21 December 2026, a GIF
    // costs four bytes for every pixel of every picture, whatever its size,
    // so a small one can keep many more for the same memory.
    [Theory]
    // The size of the menu: about what it always kept.
    [InlineData(760, 480, 107)]
    // Small ones keep more, for the same 150 MB.
    [InlineData(300, 300, 436)]
    [InlineData(400, 100, 800)]
    // A strip across the menu: more than was ever measured, so the most measured.
    [InlineData(760, 60, 800)]
    [InlineData(1, 1, 800)]
    // Bigger than the menu: never fewer than it kept before.
    [InlineData(1520, 960, 100)]
    [InlineData(4096, 4096, 100)]
    // A size nobody can read is the size it was reckoned for.
    [InlineData(0, 0, 100)]
    [InlineData(-5, 20, 100)]
    public void How_many_pictures_an_animation_keeps_goes_by_the_memory_they_take(int wide, int high, int most)
    {
        Assert.Equal(most, MovingBackground.MostPicturesOf(wide, high));
    }

    [Fact]
    public void An_animation_given_room_for_more_keeps_more_and_still_runs_at_its_own_speed()
    {
        int[] times = [.. Enumerable.Range(0, 1000).Select(at => 40 + (at % 3) * 10)];

        // All of a short one.
        Assert.Equal(250, MovingBackground.Keeping([.. times.Take(250)], 436).Count);

        // And of a long one as many as there is room for, spread through it.
        IReadOnlyList<KeptPicture> kept = MovingBackground.Keeping(times, 436);

        Assert.Equal(436, kept.Count);
        Assert.Equal(0, kept[0].From);
        Assert.True(kept[^1].From >= 995, $"the last kept picture is {kept[^1].From}");
        Assert.Equal(times.Sum(), kept.Sum(picture => picture.Milliseconds));

        // Said nothing, it is the hundred a moving background keeps.
        Assert.Equal(MovingBackground.MostPictures, MovingBackground.Keeping(times).Count);
    }

    [Fact]
    public void A_long_animation_keeps_pictures_spread_through_it_and_runs_at_its_own_speed()
    {
        int[] times = [.. Enumerable.Range(0, 250).Select(at => 40 + (at % 3) * 10)];
        IReadOnlyList<KeptPicture> kept = MovingBackground.Keeping(times);

        Assert.Equal(MovingBackground.MostPictures, kept.Count);
        Assert.Equal(0, kept[0].From);

        // The last kept is near the end, not the hundredth of 250.
        Assert.True(kept[^1].From >= 240, $"the last kept picture is {kept[^1].From}");
        Assert.Equal(kept.Select(picture => picture.From).Distinct().Count(), kept.Count);

        // As long, start to end, as the whole.
        Assert.Equal(times.Sum(), kept.Sum(picture => picture.Milliseconds));
    }

    [Fact]
    public void Each_kept_picture_has_a_name_the_menu_and_the_disc_agree_on()
    {
        Assert.Equal("background-001.jpg", MovingBackground.NameOf(1));
        Assert.Equal("background-100.jpg", MovingBackground.NameOf(100));
    }

    // ------------------------------------------------- reading how it moves

    [Fact]
    public void Reads_how_a_webp_moves()
    {
        string webp = Saved(AWebPThatMoves, "moving.webp");

        if (!ThisWindowsReadsWebP(webp))
        {
            return;
        }

        PictureMotion? motion = new WindowsImages().MotionOf(webp);

        Assert.NotNull(motion);
        Assert.Equal([200, 300], motion.Milliseconds);
        Assert.Equal(3, motion.Loops);
    }

    [Fact]
    public void Reads_how_a_gif_moves()
    {
        PictureMotion? motion = new WindowsImages().MotionOf(Saved(AGifThatMoves, "moving.gif"));

        Assert.NotNull(motion);
        Assert.Equal([200, 300], motion.Milliseconds);
        Assert.Equal(0, motion.Loops);
    }

    [Fact]
    public void A_gif_that_says_nothing_plays_once_at_no_time_of_its_own()
    {
        PictureMotion? motion = new WindowsImages().MotionOf(Saved(AGifThatSaysNothing, "says nothing.gif"));

        Assert.NotNull(motion);
        Assert.Equal([0, 0], motion.Milliseconds);
        Assert.Equal(1, motion.Loops);
        Assert.Equal([100, 100], MovingBackground.Keeping(motion.Milliseconds).Select(picture => picture.Milliseconds));
    }

    [Fact]
    public void A_still_picture_does_not_move()
    {
        string png = Path.Combine(_folder, "still.png");

        using (Bitmap still = new(64, 40))
        {
            still.Save(png, System.Drawing.Imaging.ImageFormat.Png);
        }

        WindowsImages images = new();

        Assert.Null(images.MotionOf(png));
        Assert.Null(images.MotionOf(Saved(AStillWebP, "still.webp")));
        Assert.Null(images.MotionOf(Path.Combine(_folder, "not there.gif")));

        string notAPicture = Path.Combine(_folder, "words.gif");
        File.WriteAllText(notAPicture, "not a picture");
        Assert.Null(images.MotionOf(notAPicture));
    }

    [Fact]
    public void A_file_changed_since_it_was_last_asked_about_is_read_again()
    {
        // The answer is kept, because the plan asks on every change in the
        // window, and it is kept per file as it was then.
        string path = Path.Combine(_folder, "background.gif");
        WindowsImages images = new();

        File.WriteAllBytes(path, Convert.FromBase64String(AGifThatMoves));
        Assert.NotNull(images.MotionOf(path));

        using (Bitmap still = new(30, 30))
        {
            still.Save(path, System.Drawing.Imaging.ImageFormat.Gif);
        }

        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
        Assert.Null(images.MotionOf(path));
    }

    // ------------------------------------------------- writing the pictures

    [Theory]
    [InlineData("moving.webp")]
    [InlineData("moving.gif")]
    public void Writes_each_picture_whole_at_the_menus_size(string name)
    {
        string source = Saved(name.EndsWith(".gif", StringComparison.Ordinal) ? AGifThatMoves : AWebPThatMoves, name);

        if (!ThisWindowsReadsWebP(source))
        {
            return;
        }

        string[] written = Written(new WindowsImages(), source, BackgroundFit.Stretch);

        Assert.Equal(2, written.Length);

        using Bitmap first = new(written[0]);
        using Bitmap second = new(written[1]);

        Assert.Equal(760, first.Width);
        Assert.Equal(480, first.Height);
        Assert.Equal(760, second.Width);
        Assert.Equal(480, second.Height);

        Assert.True(Green(first.GetPixel(380, 240)), $"the first picture's middle is {first.GetPixel(380, 240)}");
        Assert.True(Magenta(second.GetPixel(380, 240)), $"the second picture's middle is {second.GetPixel(380, 240)}");

        // The square alone was stored, and what was written is whole.
        Assert.True(Green(second.GetPixel(40, 40)), $"the second picture's corner is {second.GetPixel(40, 40)}");
        Assert.True(Green(second.GetPixel(720, 440)), $"the second picture's far corner is {second.GetPixel(720, 440)}");
    }

    [Fact]
    public void A_gif_picture_cleared_away_leaves_the_menus_own_dark()
    {
        string[] written = Written(new WindowsImages(), Saved(AGifThatClears, "clears.gif"), BackgroundFit.Stretch);

        using Bitmap second = new(written[1]);

        Assert.True(Magenta(second.GetPixel(380, 240)), $"the middle is {second.GetPixel(380, 240)}");
        Assert.True(Dark(second.GetPixel(40, 40)), $"the corner is {second.GetPixel(40, 40)}, not the menu's dark");
    }

    [Fact]
    public void A_gif_picture_put_back_leaves_what_was_under_it()
    {
        string[] written = Written(new WindowsImages(), Saved(AGifThatPutsBack, "puts back.gif"), BackgroundFit.Stretch);

        Assert.Equal(3, written.Length);

        using Bitmap third = new(written[2]);

        Assert.True(Green(third.GetPixel(380, 240)), $"the middle is {third.GetPixel(380, 240)}, not put back");
        Assert.True(Magenta(third.GetPixel(40, 40)), $"the corner is {third.GetPixel(40, 40)}");
    }

    [Theory]
    [InlineData(BackgroundFit.Fit)]
    [InlineData(BackgroundFit.Tile)]
    [InlineData(BackgroundFit.Fill)]
    public void Each_picture_covers_the_menu_as_the_still_one_does(BackgroundFit how)
    {
        // The still one is drawn from the first picture, so the first moving
        // one must match it pixel for pixel, give or take the JPEG.
        string gif = Saved(AGifThatMoves, "moving.gif");
        string still = Path.Combine(_folder, "background.png");
        WindowsImages images = new();

        images.WriteBackground(gif, still, 760, 480, how, KeptPart.TheMiddle);
        string[] written = Written(images, gif, how);

        using Bitmap expected = new(still);
        using Bitmap first = new(written[0]);

        // Clear of the edges, where Fit leaves a band two pixels deep that a
        // JPEG blurs into the picture beside it.
        foreach ((int x, int y) in new[] { (10, 10), (380, 10), (750, 240), (380, 470), (100, 100), (380, 240) })
        {
            Color want = expected.GetPixel(x, y);
            Color got = first.GetPixel(x, y);

            // A see-through part shows the menu's own dark, which is what the
            // still one shows behind it.
            if (want.A == 0)
            {
                want = Color.FromArgb(0x0C, 0x13, 0x16);
            }

            Assert.True(
                Math.Abs(want.R - got.R) <= 12 && Math.Abs(want.G - got.G) <= 12 && Math.Abs(want.B - got.B) <= 12,
                $"{how} at {x},{y}: the still one is {want}, the moving one {got}");
        }
    }

    [Fact]
    public void Comes_down_in_quality_rather_than_over_what_was_set_aside()
    {
        string gif = Saved(AGifThatMoves, "moving.gif");

        long best = Written(new WindowsImages(), gif, BackgroundFit.Stretch).Sum(file => new FileInfo(file).Length);
        Directory.Delete(Path.Combine(_folder, "out"), recursive: true);
        long squeezed = Written(new WindowsImages(mostForAMovingBackground: 1), gif, BackgroundFit.Stretch)
            .Sum(file => new FileInfo(file).Length);

        Assert.True(squeezed < best, $"at the best quality {best} bytes, squeezed {squeezed}");
    }

    // ------------------------------------------------- the disc and the menu

    [Fact]
    public async Task A_disc_carries_the_pictures_and_a_menu_that_names_them()
    {
        string gif = Saved(AGifThatMoves, "moving.gif");
        string disc = await ADiscWith(gif);
        string autorun = Path.Combine(disc, "AUTORUN");

        // The still one stays, for the menu to be drawn on at once.
        Assert.True(File.Exists(Path.Combine(autorun, "background.png")));
        Assert.True(File.Exists(Path.Combine(autorun, "background-001.jpg")));
        Assert.True(File.Exists(Path.Combine(autorun, "background-002.jpg")));
        Assert.False(File.Exists(Path.Combine(autorun, "background-003.jpg")));

        string menu = File.ReadAllText(Path.Combine(autorun, "menu.hta")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("    backdropPictures: [\"background-001.jpg\", \"background-002.jpg\"],\n", menu, StringComparison.Ordinal);
        Assert.Contains("    backdropTimes: [200, 300],\n", menu, StringComparison.Ordinal);
        Assert.Contains("    backdropLoops: 0,\n", menu, StringComparison.Ordinal);
        Assert.Contains("background-image: url(\"background.png\")", menu, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_still_background_is_a_menu_as_it_always_was()
    {
        string png = Path.Combine(_folder, "still.png");

        using (Bitmap still = new(64, 40))
        {
            still.Save(png, System.Drawing.Imaging.ImageFormat.Png);
        }

        string disc = await ADiscWith(png);
        string menu = File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Empty(Directory.GetFiles(Path.Combine(disc, "AUTORUN"), "background-*.jpg"));
        Assert.Contains("    backdropPictures: [],\n", menu, StringComparison.Ordinal);
        Assert.Contains("    backdropTimes: [],\n", menu, StringComparison.Ordinal);
    }

    [Fact]
    public void The_preview_moves_as_the_disc_will()
    {
        string gif = Saved(AGifThatMoves, "moving.gif");
        DiscProject project = AProjectWith(gif);

        // Where the window puts one, the only kind of folder a preview may empty.
        string into = Path.Combine(Path.GetTempPath(), WhereAPreviewGoes.TheFolderTheyAllGoIn, Path.GetFileName(_folder));
        _alsoGone = into;

        Outcome<IReadOnlyList<string>> went = new APreviewOfTheMenu(new WindowsStageWriter(), new WindowsImages())
            .Write(project, new Medium("TEST", "a test disc", 700L * 1024 * 1024), path => new FileInfo(path).Length, into);

        string page = Assert.Single(Assert.IsType<Outcome<IReadOnlyList<string>>.Ok>(went).Value);
        string beside = Path.GetDirectoryName(page)!;

        Assert.True(File.Exists(Path.Combine(beside, "background-002.jpg")), $"nothing moving beside {page}");
        Assert.Contains("background-002.jpg", File.ReadAllText(page), StringComparison.Ordinal);
    }

    [Fact]
    public void The_menu_is_told_its_pictures_only_when_it_has_a_background()
    {
        MenuFacts facts = new("Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            BackdropPictures: ["background-001.jpg", "background-002.jpg"], BackdropTimes: [100, 250], BackdropLoops: 2);

        string moving = MenuWriter.MenuPage(facts with { BackdropFile = "background.png" }).Replace("\r\n", "\n", StringComparison.Ordinal);
        Assert.Contains("    backdropPictures: [\"background-001.jpg\", \"background-002.jpg\"],\n", moving, StringComparison.Ordinal);
        Assert.Contains("    backdropTimes: [100, 250],\n", moving, StringComparison.Ordinal);
        Assert.Contains("    backdropLoops: 2,\n", moving, StringComparison.Ordinal);

        // A colour won since, or a file somebody edited: no picture, nothing moving.
        string none = MenuWriter.MenuPage(facts with { BackdropColour = "#203040" }).Replace("\r\n", "\n", StringComparison.Ordinal);
        Assert.Contains("    backdropPictures: [],\n", none, StringComparison.Ordinal);
        Assert.Contains("    backdropTimes: [],\n", none, StringComparison.Ordinal);
    }

    [Fact]
    public void The_pointer_waits_while_the_preview_draws_the_pictures()
    {
        string window = File.ReadAllText(Repository.File("src", "DiscWright.App", "MainWindow.xaml.cs"))
            .Replace("\r\n", "\n", StringComparison.Ordinal);
        string handler = window[window.IndexOf("private void PreviewTheMenu(", StringComparison.Ordinal)..];
        handler = handler[..handler.IndexOf("\n    }\n", StringComparison.Ordinal)];

        int waits = handler.IndexOf("Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;", StringComparison.Ordinal);
        int writes = handler.IndexOf("_screen.Preview.PreviewTheMenu(into);", StringComparison.Ordinal);
        int stops = handler.IndexOf("Mouse.OverrideCursor = null;", StringComparison.Ordinal);

        Assert.True(waits > 0 && writes > waits && stops > writes, "the preview is not written under a waiting pointer");
        Assert.Contains("finally\n        {\n            System.Windows.Input.Mouse.OverrideCursor = null;", handler, StringComparison.Ordinal);
    }

    [Fact]
    public void The_plan_sets_aside_room_for_the_pictures()
    {
        DiscProject still = new("A DISC", [], new DiscOptions(), Artwork: new DiscArtwork(BackgroundPath: @"C:\art\back.webp"));
        DiscProject moving = still with { Artwork = still.Artwork! with { BackgroundMoves = true } };

        Assert.Equal(
            MovingBackground.MostBytes - TheBackgroundSharp.MostBytes,
            DiscOverhead.For(moving, _ => 2_000_000) - DiscOverhead.For(still, _ => 2_000_000));
    }

    [Fact]
    public void The_window_asks_the_file_whether_it_moves()
    {
        PicturesThatMove pictures = new() { Moving = @"C:\art\moving.webp" };
        MakeADisc window = TheMainWindowWithoutAWindow.New(pictures: pictures);

        window.Artwork.Background = @"C:\art\still.png";
        Assert.False(window.AsAProject().Artwork!.BackgroundMoves);

        window.Artwork.Background = @"C:\art\moving.webp";
        Assert.True(window.AsAProject().Artwork!.BackgroundMoves);
    }

    // ------------------------------------------------- the menu's script

    [Theory]
    [InlineData("thePictureAfter(0, 3, 0, 0)", "1,0")]
    [InlineData("thePictureAfter(1, 3, 0, 0)", "2,0")]
    // For ever: round again, and again.
    [InlineData("thePictureAfter(2, 3, 0, 0)", "0,1")]
    [InlineData("thePictureAfter(2, 3, 41, 0)", "0,42")]
    // Three times round: twice more after the first, and then it stays.
    [InlineData("thePictureAfter(2, 3, 0, 3)", "0,1")]
    [InlineData("thePictureAfter(2, 3, 1, 3)", "0,2")]
    [InlineData("thePictureAfter(2, 3, 2, 3)", "stays")]
    [InlineData("thePictureAfter(1, 2, 0, 1)", "stays")]
    public void Goes_round_as_many_times_as_the_file_says(string call, string expected)
    {
        Assert.Equal(expected, Ask($"(function () {{ var next = {call}; return next ? next.at + ',' + next.rounds : 'stays'; }}())"));
    }

    [Theory]
    // The first picture: due now, the next one its time from now.
    [InlineData("theNextPictureIsDue(5000, 0, 100)", "5100,100")]
    // Drawn 9 ms late: the next is still due on the beat, so the wait is shorter.
    [InlineData("theNextPictureIsDue(5109, 5100, 100)", "5200,91")]
    // Later than the picture is long: wait a little, never not at all.
    [InlineData("theNextPictureIsDue(5250, 5100, 100)", "5200,10")]
    // More than a second behind: counted again from now.
    [InlineData("theNextPictureIsDue(9000, 5100, 100)", "9100,100")]
    public void Each_picture_is_due_on_the_beat_and_not_after_the_last_was_drawn(string call, string expected)
    {
        Assert.Equal(expected, Ask($"(function () {{ var next = {call}; return next.due + ',' + next.wait; }}())"));
    }

    [Fact]
    public void The_page_starts_it_and_keeps_the_still_one_until_every_picture_is_in()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"))
            .Replace("\r\n", "\n", StringComparison.Ordinal);
        string start = page[page.IndexOf("function start()", StringComparison.Ordinal)..];

        Assert.Contains("startTheBackground();", start[..start.IndexOf("\n}\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        // Moving only once every picture is in, and none of them after one fails.
        Assert.Contains(
            "if (backdrop.pictures.length === names.length) {\n        showTheBackdropPicture(0);",
            page,
            StringComparison.Ordinal);
        Assert.Contains("picture.onerror = function () { backdrop.failed = true; };", page, StringComparison.Ordinal);
        Assert.Contains("if (backdrop.failed) {\n        return;\n    }", page, StringComparison.Ordinal);

        // One after another, which a CD reads straight through: each is asked
        // for when the last has arrived, and nothing asks for them in a loop.
        Assert.Contains(
            "picture.onload = function () { backdrop.loaded++; loadTheNextBackdropPicture(); };",
            page,
            StringComparison.Ordinal);
        string loading = page[page.IndexOf("function startTheBackground()", StringComparison.Ordinal)..];
        loading = loading[..loading.IndexOf("function showTheBackdropPicture(", StringComparison.Ordinal)];
        Assert.DoesNotContain("for (", loading, StringComparison.Ordinal);
        Assert.Contains(
            "var next = theNextPictureIsDue(new Date().getTime(), backdrop.due, DISC.backdropTimes[at]);",
            page,
            StringComparison.Ordinal);
        Assert.Contains("backdrop.due = next.due;", page, StringComparison.Ordinal);
        Assert.Contains("}, next.wait);", page, StringComparison.Ordinal);

        // Not an animated GIF: Esc, the key for going back, stops those.
        Assert.DoesNotContain(".gif", page, StringComparison.OrdinalIgnoreCase);
    }

    // ------------------------------------------------- helpers

    private sealed class PicturesThatMove : IImages
    {
        internal string? Moving { get; init; }

        public ImageFacts Read(string path) => new(true, 512, 512, null);

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null)
        {
        }

        public PictureMotion? MotionOf(string path) =>
            string.Equals(path, Moving, StringComparison.OrdinalIgnoreCase) ? new PictureMotion([100, 100], 0) : null;
    }

    private string Saved(string base64, string name)
    {
        string path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, Convert.FromBase64String(base64));
        return path;
    }

    private string[] Written(WindowsImages images, string source, BackgroundFit how)
    {
        string into = Path.Combine(_folder, "out");
        Directory.CreateDirectory(into);

        PictureMotion motion = images.MotionOf(source)!;
        images.WriteMovingBackground(
            source,
            MovingBackground.Keeping(motion.Milliseconds),
            number => Path.Combine(into, MovingBackground.NameOf(number)),
            760,
            480,
            how,
            KeptPart.TheMiddle);

        return [.. Directory.GetFiles(into).Order(StringComparer.Ordinal)];
    }

    private DiscProject AProjectWith(string background)
    {
        string game = Path.Combine(_folder, "game");
        Directory.CreateDirectory(game);
        File.WriteAllBytes(Path.Combine(game, "setup_a_game.exe"), new byte[1000]);

        ListedFile installer = new("setup_a_game.exe", 1000);

        return new DiscProject(
            "A GAME",
            [new GameFolder(game, GameKind.GogInstaller, "A Game", "A Game", installer, [installer], [], null)],
            new DiscOptions(),
            Artwork: new DiscArtwork(BackgroundPath: background, BackgroundMoves: new WindowsImages().MotionOf(background) is not null));
    }

    private async Task<string> ADiscWith(string background)
    {
        string output = Path.Combine(_folder, "discs");

        DiscBuilder builder = new(
            new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher(),
            "2.0.7+test", () => DateTimeOffset.UnixEpoch);

        Outcome<BuiltDiscs> built = await builder.Build(
            AProjectWith(background), new Medium("TEST", "a test disc", 700L * 1024 * 1024), output, null, CancellationToken.None);

        return Assert.Single(Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value.Discs).Folder;
    }

    private static bool Green(Color pixel) => pixel.G > 170 && pixel.R < 40 && pixel.B < 40;

    private static bool Magenta(Color pixel) => pixel.R > 180 && pixel.B > 180 && pixel.G < 40;

    /// <summary>The menu's own #0C1316, give or take the JPEG.</summary>
    private static bool Dark(Color pixel) =>
        Math.Abs(pixel.R - 0x0C) <= 8 && Math.Abs(pixel.G - 0x13) <= 8 && Math.Abs(pixel.B - 0x16) <= 8;

    /// <summary>A GIF is read everywhere; a WebP only where Windows has the codec.</summary>
    private static bool ThisWindowsReadsWebP(string path)
    {
        if (!path.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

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

    private string Ask(string expression)
    {
        string script = Path.Combine(_folder, "menu.js");

        if (!File.Exists(script))
        {
            File.Copy(TheMenusFiles.AsBuilt("menu.js"), script);
        }

        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n    WScript.Echo("
                + expression + ");\n  </script>\n</job>\n",
            new UTF8Encoding(false));

        ProcessStartInfo how = new()
        {
            FileName = "cscript.exe",
            WorkingDirectory = _folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(job);

        using Process? running = Process.Start(how);
        Assert.NotNull(running);

        string output = WaitingForAScript.WhatItSaid(running, 30_000);

        Assert.True(running.ExitCode == 0, $"cscript failed for `{expression}`:\n{output}");

        return output.Trim();
    }
}
