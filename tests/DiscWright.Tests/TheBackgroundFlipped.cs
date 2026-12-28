using System.ComponentModel;
using System.Drawing;
using System.Xml.Linq;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Platform;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// The background picture turned over, left to right, upside down or both:
/// xniwo, discwright#98, 20 December 2026, "Being able to flip the
/// background horizontal or vertical also".
/// </summary>
/// <remarks>
/// Turned first, before it is fitted and before the part kept, so what the
/// window and the arranging page show is what the disc gets. The drawing is
/// checked by the pixel here; the small picture in the dialog is WPF's, which
/// this project cannot load, and is checked on the test machine.
/// </remarks>
public sealed class TheBackgroundFlipped : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dw-flipped-" + Guid.NewGuid().ToString("N"));

    public TheBackgroundFlipped() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    // ------------------------------------------------------------ the words

    [Theory]
    [InlineData(BackgroundFlip.None, null)]
    [InlineData(BackgroundFlip.Across, "Across")]
    [InlineData(BackgroundFlip.Down, "Down")]
    [InlineData(BackgroundFlip.Across | BackgroundFlip.Down, "Both")]
    public void Each_flip_is_written_as_a_word_and_read_back(BackgroundFlip flip, string? written)
    {
        Assert.Equal(written, FlipsInWords.Written(flip));
        Assert.Equal(flip, FlipsInWords.Read(written));
    }

    [Theory]
    [InlineData("across", BackgroundFlip.Across)]
    [InlineData(" BOTH ", BackgroundFlip.Across | BackgroundFlip.Down)]
    [InlineData("sideways", BackgroundFlip.None)]
    [InlineData("", BackgroundFlip.None)]
    [InlineData("3", BackgroundFlip.None)]
    public void A_word_typed_into_a_file_by_hand_is_read_kindly_or_not_at_all(string written, BackgroundFlip read) =>
        Assert.Equal(read, FlipsInWords.Read(written));

    // ------------------------------------------------------------ the pixels

    [Theory]
    [InlineData(BackgroundFit.Stretch)]
    [InlineData(BackgroundFit.Fill)]
    [InlineData(BackgroundFit.Fit)]
    public void Turned_across_the_left_of_the_picture_is_on_the_right(BackgroundFit how)
    {
        string picture = HalvesAcross(760, 480);

        using Bitmap plain = Written(picture, how, null, BackgroundFlip.None);
        using Bitmap turned = Written(picture, how, null, BackgroundFlip.Across);

        Assert.True(Red(plain.GetPixel(100, 240)), $"as it comes the left is {plain.GetPixel(100, 240)}");
        Assert.True(Blue(turned.GetPixel(100, 240)), $"turned across the left is {turned.GetPixel(100, 240)}");
        Assert.True(Red(turned.GetPixel(660, 240)), $"turned across the right is {turned.GetPixel(660, 240)}");
    }

    [Fact]
    public void Turned_down_the_top_is_at_the_bottom_and_both_does_both()
    {
        string picture = HalvesDown(760, 480);

        using Bitmap down = Written(picture, BackgroundFit.Stretch, null, BackgroundFlip.Down);
        Assert.True(Blue(down.GetPixel(380, 60)), $"turned down the top is {down.GetPixel(380, 60)}");
        Assert.True(Red(down.GetPixel(380, 420)), $"turned down the bottom is {down.GetPixel(380, 420)}");

        using Bitmap across = Written(picture, BackgroundFit.Stretch, null, BackgroundFlip.Across);
        Assert.True(Red(across.GetPixel(380, 60)), $"turned across only, the top is {across.GetPixel(380, 60)}");

        string halves = HalvesAcross(760, 480);
        using Bitmap both = Written(halves, BackgroundFit.Stretch, null, BackgroundFlip.Across | BackgroundFlip.Down);
        Assert.True(Blue(both.GetPixel(100, 240)), $"turned both ways the left is {both.GetPixel(100, 240)}");
    }

    [Fact]
    public void The_part_kept_is_a_part_of_the_picture_as_it_is_seen_turned()
    {
        // Twice as wide as the menu, red on the left and blue on the right.
        // Kept from the far left: as it comes that is red, and turned across
        // the far left of what is seen is blue. Turned after cropping, it
        // would have been the mirror of the red part, still red.
        string picture = HalvesAcross(1520, 480);
        KeptPart theLeft = new(0, 0.5, 1);

        using Bitmap plain = Written(picture, BackgroundFit.Fill, theLeft, BackgroundFlip.None);
        using Bitmap turned = Written(picture, BackgroundFit.Fill, theLeft, BackgroundFlip.Across);

        Assert.True(Red(plain.GetPixel(380, 240)), $"as it comes the part kept is {plain.GetPixel(380, 240)}");
        Assert.True(Blue(turned.GetPixel(380, 240)), $"turned the part kept is {turned.GetPixel(380, 240)}");
    }

    [Fact]
    public void Every_picture_of_a_moving_background_is_turned_as_the_still_one_is()
    {
        // Two pictures, four by two: red left and blue right, then green on
        // top and magenta below.
        string gif = Path.Combine(_folder, "moving.gif");
        File.WriteAllBytes(gif, Convert.FromBase64String(
            "R0lGODlhBAACAIEAAP8AAAAA/wAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQACgAAACwAAAAABAACAAAICQABAAgQQCDBgAAh+QQBCgACACwAAAAABAACAIEA/wD/AP8AAAAAAAAICQABCAQQoGCAgAA7"));

        WindowsImages images = new();
        PictureMotion motion = Assert.IsType<PictureMotion>(images.MotionOf(gif));
        string into = Path.Combine(_folder, "moving");
        Directory.CreateDirectory(into);

        images.WriteMovingBackground(
            gif,
            MovingBackground.Keeping(motion.Milliseconds),
            number => Path.Combine(into, MovingBackground.NameOf(number)),
            760,
            480,
            BackgroundFit.Stretch,
            KeptPart.TheMiddle,
            BackgroundFlip.Across | BackgroundFlip.Down);

        string[] written = [.. Directory.GetFiles(into).Order(StringComparer.Ordinal)];
        Assert.Equal(2, written.Length);

        using Bitmap first = new(written[0]);
        using Bitmap second = new(written[1]);

        Assert.True(Blue(first.GetPixel(100, 240)), $"the first picture's left is {first.GetPixel(100, 240)}");
        Assert.True(Magenta(second.GetPixel(380, 60)), $"the second picture's top is {second.GetPixel(380, 60)}");
    }

    // ------------------------------------------------------- onto the disc

    [Fact]
    public async Task The_disc_and_the_arranging_page_are_both_given_the_flip()
    {
        DiscArtwork turned = new(BackgroundPath: @"C:\art\bg.jpg", Flipped: BackgroundFlip.Down);

        ImagesThatRemember forADisc = new();
        await new CopyTheArtworkStep(forADisc).Run(Context(turned), CancellationToken.None);
        Assert.All(forADisc.Stills, each => Assert.Equal(BackgroundFlip.Down, each));

        ImagesThatRemember forThePage = new();
        await new CopyTheArtworkStep(forThePage, whole: true).Run(Context(turned), CancellationToken.None);
        Assert.Equal(BackgroundFlip.Down, Assert.Single(forThePage.Stills));

        ImagesThatRemember moving = new() { Moves = true };
        await new CopyTheArtworkStep(moving).Run(Context(turned with { BackgroundMoves = true }), CancellationToken.None);
        Assert.Equal(BackgroundFlip.Down, Assert.Single(moving.Moving));
    }

    // ------------------------------------------------------------ the screen

    [Fact]
    public void The_two_ticks_turn_the_picture_and_the_window_draws_it_turned()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Artwork.Background = @"C:\art\back.png";

        Assert.True(screen.Artwork.TheBackgroundCanBeFlipped);
        Assert.Equal(new APictureTurned(@"C:\art\back.png", BackgroundFlip.None), screen.Artwork.TheBackgroundShown);

        screen.Artwork.FlipAcross = true;
        Assert.Equal(BackgroundFlip.Across, screen.AsAProject().Artwork!.Flipped);

        screen.Artwork.FlipDown = true;
        Assert.Equal(BackgroundFlip.Across | BackgroundFlip.Down, screen.AsAProject().Artwork!.Flipped);
        Assert.Equal(new APictureTurned(@"C:\art\back.png", BackgroundFlip.Across | BackgroundFlip.Down), screen.Artwork.TheBackgroundShown);

        screen.Artwork.FlipAcross = false;
        Assert.False(screen.Artwork.FlipAcross);
        Assert.True(screen.Artwork.FlipDown);
        Assert.Equal(BackgroundFlip.Down, screen.AsAProject().Artwork!.Flipped);
    }

    [Fact]
    public void Another_picture_or_a_colour_starts_the_right_way_round_and_the_same_one_again_does_not()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.FlipAcross = true;

        screen.Artwork.Background = @"C:\art\back.png";
        Assert.True(screen.Artwork.FlipAcross);

        screen.Artwork.Background = @"C:\art\another.png";
        Assert.False(screen.Artwork.FlipAcross);

        screen.Artwork.FlipDown = true;
        screen.Artwork.BackgroundColourText = "#1B3A4B";

        Assert.False(screen.Artwork.FlipDown);
        Assert.False(screen.Artwork.TheBackgroundCanBeFlipped);
        Assert.Null(screen.Artwork.TheBackgroundShown);
        Assert.Equal(BackgroundFlip.None, screen.AsAProject().Artwork!.Flipped);
    }

    [Fact]
    public void Without_a_picture_there_is_nothing_to_turn()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();

        Assert.False(screen.Artwork.TheBackgroundCanBeFlipped);

        screen.Artwork.FlipAcross = true;

        Assert.False(screen.Artwork.FlipAcross);
    }

    [Fact]
    public void The_window_hears_about_a_flip_and_the_picture_it_draws()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Artwork.Background = @"C:\art\back.png";
        List<string?> heard = [];
        ((INotifyPropertyChanged)screen.Artwork).PropertyChanged += (_, said) => heard.Add(said.PropertyName);

        screen.Artwork.FlipDown = true;

        Assert.Contains(nameof(TheArtwork.FlipDown), heard);
        Assert.Contains(nameof(TheArtwork.FlipAcross), heard);
        Assert.Contains(nameof(TheArtwork.TheBackgroundShown), heard);
    }

    // ------------------------------------------------------------- the files

    [Fact]
    public void A_saved_project_carries_the_flip_and_comes_back_with_it()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("Hollow Knight", 1000));
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.FlipAcross = true;

        string written = TheProjectAsJson.Of(screen.AsAProject(), "2.3.0", "DVD5", @"C:\out", DateTimeOffset.UtcNow);

        Assert.Contains("\"BgFlip\": \"Across\"", written, StringComparison.Ordinal);

        OpenedProject back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(written)).Value;
        Assert.Equal(BackgroundFlip.Across, back.Artwork.BackgroundFlipped);

        MakeADisc opened = TheMainWindowWithoutAWindow.New();
        opened.OpenThis(new Reopened(
            new DiscProject(
                "OPENED",
                [TheMainWindowWithoutAWindow.AGame("Hollow Knight", 1000)],
                new DiscOptions(),
                Artwork: new DiscArtwork(BackgroundPath: @"C:\art\back.png", Flipped: BackgroundFlip.Down),
                Extras: null,
                AddOns: []),
            null,
            null,
            [],
            []));

        Assert.True(opened.Artwork.FlipDown);
        Assert.False(opened.Artwork.FlipAcross);
    }

    [Fact]
    public void A_project_the_right_way_round_says_nothing_about_it()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("Hollow Knight", 1000));
        screen.Artwork.Background = @"C:\art\back.png";

        string written = TheProjectAsJson.Of(screen.AsAProject(), "2.3.0", "DVD5", @"C:\out", DateTimeOffset.UtcNow);

        Assert.DoesNotContain("BgFlip", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_look_keeps_the_flip_with_its_picture_and_puts_it_back_after_it()
    {
        MakeADisc here = TheMainWindowWithoutAWindow.New();
        here.Artwork.Background = @"C:\art\back.png";
        here.Artwork.FlipDown = true;
        LooksOnePlace looks = new();

        new KeepingALook(looks, @"C:\looks", ALookOnTheScreen.Of(here)).Keep(@"C:\Users\me\turned.dwlook");
        Assert.Equal(BackgroundFlip.Down, looks.Held!.Flipped);

        // Onto a disc with another picture, turned its own way: the look's
        // picture goes on, which starts the right way round, then its flip.
        MakeADisc another = TheMainWindowWithoutAWindow.New();
        another.Artwork.Background = @"C:\art\other.png";
        another.Artwork.FlipAcross = true;

        new KeepingALook(looks, @"C:\looks", ALookOnTheScreen.Of(another)).Use(@"C:\Users\me\turned.dwlook");

        Assert.Equal(BackgroundFlip.Down, another.AsAProject().Artwork!.Flipped);
    }

    [Fact]
    public void A_look_as_a_file_writes_the_flip_only_for_a_picture_turned_over()
    {
        AKeptLook turned = new(Background: Path.Combine(_folder, "back.png"), Flipped: BackgroundFlip.Across | BackgroundFlip.Down);
        File.WriteAllBytes(turned.Background!, [1]);

        Assert.Contains("\"backgroundFlip\": \"Both\"", TheTextOf(turned), StringComparison.Ordinal);
        Assert.DoesNotContain("backgroundFlip", TheTextOf(turned with { Flipped = BackgroundFlip.None }), StringComparison.Ordinal);
        Assert.DoesNotContain("backgroundFlip", TheTextOf(new AKeptLook(BackgroundColour: "#1B3A4B", Flipped: BackgroundFlip.Down)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_look_that_2_2_0_would_open_without_its_flip_or_its_letters_is_one_it_says_no_to()
    {
        AKeptLook plain = new(Background: Path.Combine(_folder, "back.png"));
        File.WriteAllBytes(plain.Background!, [1]);

        Assert.Equal(1, TheFormatOf(plain));
        Assert.Equal(3, TheFormatOf(plain with { Flipped = BackgroundFlip.Across }));
        Assert.Equal(3, TheFormatOf(plain with { Look = MenuLook.Plain with { Names = MenuNames.Capitals } }));

        // Not less for an arrangement that needs less, and more for one that needs more.
        Assert.Equal(3, TheFormatOf(plain with { Flipped = BackgroundFlip.Across, Design = new MenuDesign(Bar: new DesignBar(700, 96, 300)) }));
        Assert.Equal(4, TheFormatOf(plain with { Flipped = BackgroundFlip.Across, Design = new MenuDesign(Scanlines: 30) }));

        // Turned over with no picture to turn is nothing written, and nothing to say.
        Assert.Equal(1, TheFormatOf(new AKeptLook(BackgroundColour: "#1B3A4B", Flipped: BackgroundFlip.Down)));
    }

    // ------------------------------------------------------------ the dialog

    [Fact]
    public void The_dialog_has_the_two_ticks_and_draws_every_picture_of_the_background_turned()
    {
        XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        string path = Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml");
        XElement dialog = XDocument.Load(path).Root!;

        static string? Id(XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

        XElement across = Assert.Single(dialog.Descendants(xaml + "CheckBox"), each => Id(each) == "FlipAcross");
        XElement down = Assert.Single(dialog.Descendants(xaml + "CheckBox"), each => Id(each) == "FlipDown");

        Assert.Equal("{Binding Artwork.FlipAcross}", (string?)across.Attribute("IsChecked"));
        Assert.Equal("{Binding Artwork.FlipDown}", (string?)down.Attribute("IsChecked"));
        Assert.Equal("Flip left to right", (string?)across.Attribute("Content"));
        Assert.Equal("Flip upside down", (string?)down.Attribute("Content"));
        Assert.Equal(
            "{Binding Artwork.TheBackgroundCanBeFlipped, Converter={StaticResource WhenSo}}",
            (string?)across.Parent!.Attribute("Visibility"));

        // The small picture, its tiles and its frame: all three turned, and
        // none drawn from the bare path, which would show it unturned.
        string text = File.ReadAllText(path);
        Assert.Equal(3, Count(text, "{Binding Artwork.TheBackgroundShown, Converter={StaticResource APicture}"));
        Assert.Equal(0, Count(text, "{Binding Artwork.Background, Converter={StaticResource APicture}"));

        string converter = File.ReadAllText(Repository.File("src", "DiscWright.App", "App.xaml.cs"));
        Assert.Contains("value is APictureTurned turned ? turned.Flipped", converter, StringComparison.Ordinal);
        Assert.Contains("TransformedBitmap over = new(small, new ScaleTransform(", converter, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(BackgroundFit.Fill)]
    [InlineData(BackgroundFit.Fit)]
    [InlineData(BackgroundFit.Stretch)]
    [InlineData(BackgroundFit.Tile)]
    public void A_see_through_picture_is_solid_over_the_menus_own_dark(BackgroundFit how)
    {
        // The disc lays the sharper copy over this one. Left see-through, both
        // were seen at once and half solid came out as three quarters.
        string picture = Path.Combine(_folder, "half.png");

        using (Bitmap half = new(1520, 960))
        {
            using (Graphics drawing = Graphics.FromImage(half))
            {
                drawing.Clear(Color.FromArgb(128, 255, 255, 255));
            }

            half.Save(picture);
        }

        using Bitmap made = Written(picture, how, null, BackgroundFlip.None);
        Color middle = made.GetPixel(380, 240);

        Assert.Equal(255, middle.A);
        Assert.InRange(middle.R, 0x85 - 3, 0x85 + 3);
        Assert.InRange(middle.B, 0x8B - 3, 0x8B + 3);
    }

    // --------------------------------------------------------------- helpers

    private static int Count(string text, string what) =>
        (text.Length - text.Replace(what, string.Empty, StringComparison.Ordinal).Length) / what.Length;

    private static string TheTextOf(AKeptLook look) => ALookFile.Write(look).Text;

    // The look's own, and not the one the arrangement inside it says.
    private static int TheFormatOf(AKeptLook look)
    {
        using System.Text.Json.JsonDocument written = System.Text.Json.JsonDocument.Parse(TheTextOf(look));

        return written.RootElement.GetProperty("format").GetInt32();
    }

    private Bitmap Written(string picture, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped)
    {
        string made = Path.Combine(_folder, Guid.NewGuid().ToString("N") + ".png");
        new WindowsImages().WriteBackground(picture, made, 760, 480, how, kept, flipped);

        return new Bitmap(made);
    }

    private string HalvesAcross(int wide, int tall) => Halves(wide, tall, across: true);

    private string HalvesDown(int wide, int tall) => Halves(wide, tall, across: false);

    /// <summary>Red in its first half and blue in its second, across or down.</summary>
    private string Halves(int wide, int tall, bool across)
    {
        string path = Path.Combine(_folder, Guid.NewGuid().ToString("N") + ".png");

        using (Bitmap picture = new(wide, tall))
        using (Graphics drawing = Graphics.FromImage(picture))
        {
            drawing.Clear(Color.Blue);
            drawing.FillRectangle(Brushes.Red, 0, 0, across ? wide / 2 : wide, across ? tall : tall / 2);
            picture.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }

        return path;
    }

    private static bool Red(Color c) => c.R > 200 && c.G < 60 && c.B < 60;

    private static bool Blue(Color c) => c.B > 200 && c.R < 60 && c.G < 60;

    private static bool Magenta(Color c) => c.R > 200 && c.B > 200 && c.G < 60;

    private static BuildContext Context(DiscArtwork artwork)
    {
        PlannedDisc disc = new(1, [], 0);

        return new BuildContext(
            new DiscProject("HOLLOW KNIGHT", [], new DiscOptions(), artwork),
            new DiscLayout([disc], 1_000_000, false),
            disc,
            @"C:\stage",
            new RecordingWriter());
    }

    /// <summary>Draws nothing and remembers which way each background was turned.</summary>
    private sealed class ImagesThatRemember : IImages
    {
        public bool Moves { get; init; }

        public List<BackgroundFlip> Stills { get; } = [];

        public List<BackgroundFlip> Moving { get; } = [];

        public ImageFacts Read(string path) => new(true, 1920, 1080, null);

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null) =>
            throw new InvalidOperationException("Asked to draw a background without saying which way it is turned.");

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped) =>
            Stills.Add(flipped);

        public PictureMotion? MotionOf(string path) => Moves ? new PictureMotion([100, 100], 0) : null;

        public void WriteMovingBackground(
            string source, IReadOnlyList<KeptPicture> pictures, Func<int, string> named,
            int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped) =>
            Moving.Add(flipped);
    }

    /// <summary>One look, kept and used again, without a disk.</summary>
    private sealed class LooksOnePlace : ILooksAsFiles
    {
        public AKeptLook? Held { get; set; }

        public Refusal? Keep(AKeptLook look, string file)
        {
            Held = look;
            return null;
        }

        public Outcome<AKeptLook> Use(string file, string into) => Held!;
    }
}
