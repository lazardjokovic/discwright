using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The background zoomed and moved on the arranging page: the one framing
/// Artwork, music and extras sets too, given to the page whole, read back
/// from what the page saves, and carried by a look. Asked for by the owner on
/// 11 December 2026.
/// </summary>
public class TheBackgroundFramedWhileArranging
{
    [Theory]
    // Wider than the menu's shape: the height covers.
    [InlineData(1920, 1080, 854, 480, 2.25)]
    // City of Tears, the owner's own background: a hair taller, so the width covers.
    [InlineData(960, 608, 760, 482, 1.2632)]
    // Exactly the menu's shape and size: nothing to spare, sharp only as it is.
    [InlineData(760, 480, 760, 480, 1.0)]
    // Smaller than the menu: soft from the start, and said so as 1.
    [InlineData(380, 240, 760, 480, 1.0)]
    // Tall: the width covers.
    [InlineData(760, 1520, 760, 1520, 1.0)]
    public void The_whole_picture_is_drawn_at_the_size_that_just_covers_the_menu(
        int wide, int tall, int coverWide, int coverTall, double softPast)
    {
        TheBackgroundWhole whole = TheBackgroundWhole.Of(wide, tall, 760, 480)!;

        Assert.Equal((coverWide, coverTall), (whole.Width, whole.Height));
        Assert.Equal(softPast, whole.SoftPast, 3);
    }

    [Fact]
    public void A_picture_that_could_not_be_measured_has_no_whole()
    {
        Assert.Null(TheBackgroundWhole.Of(0, 480, 760, 480));
        Assert.Null(TheBackgroundWhole.Of(760, -1, 760, 480));
    }

    [Fact]
    public void Only_a_filled_picture_that_can_be_read_is_given_whole()
    {
        ImagesOfOneSize images = new(1920, 1080);

        Assert.NotNull(TheBackgroundWhole.Of(images, new DiscArtwork(BackgroundPath: @"C:\art\a.png"), 760, 480));
        Assert.Null(TheBackgroundWhole.Of(images, new DiscArtwork(BackgroundPath: @"C:\art\a.png", Shape: BackgroundFit.Fit), 760, 480));
        Assert.Null(TheBackgroundWhole.Of(images, new DiscArtwork(BackgroundPath: @"C:\art\a.png", Shape: BackgroundFit.Tile), 760, 480));
        Assert.Null(TheBackgroundWhole.Of(images, new DiscArtwork(BackgroundColour: "#102030"), 760, 480));
        Assert.Null(TheBackgroundWhole.Of(images, null, 760, 480));
        Assert.Null(TheBackgroundWhole.Of(new ImagesOfOneSize(0, 0, readable: false), new DiscArtwork(BackgroundPath: @"C:\art\a.png"), 760, 480));
    }

    [Fact]
    public void What_the_page_framed_is_read_from_beside_the_design_and_tidied()
    {
        Assert.Equal(
            new KeptPart(0.25, 0.75, 1.5),
            TheBackgroundWhole.FramedIn("{ \"format\": 1, \"backgroundKept\": { \"across\": 0.25, \"down\": 0.75, \"zoom\": 1.5 } }"));

        // A page can be written by hand: past the ends is put back on them,
        // and what is missing is the middle.
        Assert.Equal(new KeptPart(0, 1, 4), TheBackgroundWhole.FramedIn("{ \"backgroundKept\": { \"across\": -3, \"down\": 9, \"zoom\": 40 } }"));
        Assert.Equal(new KeptPart(0.5, 0.5, 2), TheBackgroundWhole.FramedIn("{ \"backgroundKept\": { \"zoom\": 2 } }"));

        // Nothing said, or nothing that can be read, is nothing framed: the
        // framing the disc has stays.
        Assert.Null(TheBackgroundWhole.FramedIn("{ \"format\": 1, \"panel\": { \"left\": 10 } }"));
        Assert.Null(TheBackgroundWhole.FramedIn("{ \"backgroundKept\": 3 }"));
        Assert.Null(TheBackgroundWhole.FramedIn("not json"));
        Assert.Null(TheBackgroundWhole.FramedIn(""));
        Assert.Null(TheBackgroundWhole.FramedIn(null));
    }

    [Fact]
    public void The_design_read_from_the_same_file_is_the_same_with_or_without_the_framing()
    {
        // The framing goes to the artwork and the rest to the design, from
        // the one file: neither may get in the other's way.
        const string Design = "{ \"format\": 1, \"panel\": { \"left\": 49, \"top\": 95, \"width\": 300, \"height\": 297, \"colour\": \"#060e11\", \"opacity\": 0 } }";
        const string Framed = "{ \"format\": 1, \"panel\": { \"left\": 49, \"top\": 95, \"width\": 300, \"height\": 297, \"colour\": \"#060e11\", \"opacity\": 0 },"
            + " \"backgroundKept\": { \"across\": 0.2, \"down\": 0.8, \"zoom\": 1.4 } }";

        Assert.NotNull(MenuDesign.Read(Framed));
        Assert.Equal(MenuDesign.Read(Design), MenuDesign.Read(Framed));
    }

    [Fact]
    public void Only_the_page_that_arranges_is_told_the_whole_background_and_how_it_is_framed()
    {
        MenuFacts facts = new("HOLLOW KNIGHT", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], true, BackdropFile: "background.png");

        Assert.DoesNotContain("backgroundWhole", MenuWriter.MenuPage(facts), StringComparison.Ordinal);

        string page = MenuWriter.MenuPage(facts with
        {
            WholeBackdrop = new TheBackgroundWhole(760, 482, 1.2632),
            BackdropKept = new KeptPart(0.25, 0.75, 1.5),
        });

        Assert.Contains("backgroundWhole: { width: 760, height: 482, softPast: 1.2632, across: 0.25, down: 0.75, zoom: 1.5, moves: false },", page, StringComparison.Ordinal);

        // With no picture there is nothing to frame, whatever was said.
        Assert.DoesNotContain(
            "backgroundWhole",
            MenuWriter.MenuPage(facts with { BackdropFile = null, WholeBackdrop = new TheBackgroundWhole(760, 482, 1.2632) }),
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_look_carries_how_its_background_was_framed()
    {
        AKeptLook kept = new(Background: @"C:\art\city.webp", Kept: new KeptPart(0.3, 0.6, 1.8));

        (string text, _) = ALookFile.Write(kept);
        AKeptLook back = Read(text);

        Assert.Equal(new KeptPart(0.3, 0.6, 1.8), back.Kept);
    }

    [Fact]
    public void A_look_framed_in_the_middle_or_not_filled_is_written_as_it_always_was()
    {
        Assert.DoesNotContain(TheBackgroundWhole.FieldName, ALookFile.Write(new AKeptLook(Background: @"C:\art\a.png")).Text, StringComparison.Ordinal);
        Assert.DoesNotContain(
            TheBackgroundWhole.FieldName,
            ALookFile.Write(new AKeptLook(Background: @"C:\art\a.png", Kept: KeptPart.TheMiddle)).Text,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            TheBackgroundWhole.FieldName,
            ALookFile.Write(new AKeptLook(Background: @"C:\art\a.png", Fit: BackgroundFit.Fit, Kept: new KeptPart(0, 0, 2))).Text,
            StringComparison.Ordinal);

        // And a look of a colour has no picture to frame, whatever it says.
        Assert.DoesNotContain(
            TheBackgroundWhole.FieldName,
            ALookFile.Write(new AKeptLook(BackgroundColour: "#102030", Kept: new KeptPart(0, 0, 2))).Text,
            StringComparison.Ordinal);
    }

    private static AKeptLook Read(string text) =>
        Assert.IsType<Outcome<AKeptLook>.Ok>(ALookFile.Read(text, @"C:\unpacked\look", _ => 10)).Value;

    private sealed class ImagesOfOneSize(int wide, int tall, bool readable = true) : IImages
    {
        public ImageFacts Read(string path) => new(readable, wide, tall, readable ? null : "It cannot be read.");

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null)
        {
        }
    }
}
