using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The background written a second time with more of the picture in it, for a
/// menu drawn bigger than it is laid out. xniwo, discwright#98, 28 December
/// 2026: Try it was sharper than the finished menu.
/// </summary>
public sealed class TheSharperBackground
{
    [Theory]
    // Twice the menu's size and no more, however big the picture.
    [InlineData(1520, 960, BackgroundFit.Fill, 1.0, 1520, 960)]
    [InlineData(3840, 2160, BackgroundFit.Fill, 1.0, 1520, 960)]
    // As much as is in the picture, when that is less.
    [InlineData(1140, 720, BackgroundFit.Fill, 1.0, 1140, 720)]
    // The shorter way is what runs out: 2000 across, but 600 down.
    [InlineData(2000, 600, BackgroundFit.Fill, 1.0, 950, 600)]
    // Zoomed in, there is less of it behind the menu.
    [InlineData(1520, 960, BackgroundFit.Fill, 1.5, 1013, 640)]
    [InlineData(1520, 960, BackgroundFit.Fill, 2.0, null, null)]
    // Nothing more to show: no second copy.
    [InlineData(760, 480, BackgroundFit.Fill, 1.0, null, null)]
    [InlineData(800, 505, BackgroundFit.Fill, 1.0, null, null)]
    [InlineData(64, 64, BackgroundFit.Fill, 1.0, null, null)]
    // Shown whole, the way it has the most in counts.
    [InlineData(1520, 200, BackgroundFit.Fit, 1.0, 1520, 960)]
    [InlineData(1520, 200, BackgroundFit.Stretch, 1.0, 1520, 960)]
    // Tiled is at its own size.
    [InlineData(3840, 2160, BackgroundFit.Tile, 1.0, null, null)]
    public void Is_as_big_as_the_picture_has_detail_for(int wide, int high, BackgroundFit how, double zoom, int? toWide, int? toHigh)
    {
        DiscArtwork artwork = new(BackgroundPath: @"C:\art\a.png", Shape: how, Kept: new KeptPart(0.5, 0.5, zoom));
        (int, int)? made = TheBackgroundSharp.SizeFor(new Pictures(wide, high), artwork, 760, 480);

        Assert.Equal(toWide is null ? null : (toWide.Value, toHigh!.Value), made);
    }

    [Fact]
    public void Is_not_made_for_a_picture_that_moves_or_cannot_be_read_or_is_not_there()
    {
        DiscArtwork artwork = new(BackgroundPath: @"C:\art\a.gif");

        Assert.Null(TheBackgroundSharp.SizeFor(new Pictures(1920, 1080) { Moves = true }, artwork, 760, 480));
        Assert.Null(TheBackgroundSharp.SizeFor(new Pictures(0, 0), artwork, 760, 480));
        Assert.Null(TheBackgroundSharp.SizeFor(new Pictures(1920, 1080), new DiscArtwork(), 760, 480));
        Assert.Null(TheBackgroundSharp.SizeFor(new Pictures(1920, 1080), null, 760, 480));
    }

    [Fact]
    public void Is_named_over_the_small_one_in_a_rule_an_old_engine_passes_over()
    {
        MenuFacts facts = new("Game", "app", 1, 1, "Install", ["Install", "Exit"], true, BackdropFile: "background.png");

        string with = MenuWriter.MenuPage(facts with { SharpBackdropFile = TheBackgroundSharp.FileName });
        const string first = "background-image: url(\"background.png\"); background-repeat: no-repeat;";
        const string second = " background-image: url(\"background-large.png\"), url(\"background.png\"); background-size: 760px 480px;";

        Assert.Contains(first + second, with, StringComparison.Ordinal);
        Assert.DoesNotContain("background-large", MenuWriter.MenuPage(facts), StringComparison.Ordinal);
    }

    [Fact]
    public void Has_room_kept_for_it_on_every_disc()
    {
        DiscProject With(DiscArtwork artwork) => new("A", [], new DiscOptions(), artwork);

        long still = DiscOverhead.For(With(new DiscArtwork(BackgroundPath: @"C:\a.png")), _ => 0);
        long none = DiscOverhead.For(With(new DiscArtwork()), _ => 0);

        Assert.Equal(TheBackgroundSharp.MostBytes, still - none);

        // More than the noisiest picture takes: three bytes for each pixel.
        Assert.True(TheBackgroundSharp.MostBytes > 1520L * 960 * 3 * 1.05);
    }

    private sealed class Pictures(int wide, int high) : IImages
    {
        public bool Moves { get; init; }

        public ImageFacts Read(string path) => new(wide > 0, wide, high, null);

        public PictureMotion? MotionOf(string path) => Moves ? new PictureMotion([100, 100, 100], 0) : null;

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null)
        {
        }
    }
}
