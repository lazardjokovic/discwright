using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The heading given a size of its own on the arranging page, over the one
/// the menu's text size gives it. The owner, 11 December 2026: "can the size
/// of the title be changed in the arrange menu?"
/// </summary>
public class TheHeadingsOwnSize
{
    [Theory]
    [InlineData("{ \"format\": 1, \"headingSize\": 30 }", 30)]
    [InlineData("{ \"format\": 1, \"headingSize\": 3 }", MenuDesign.HeadingSmallest)]
    [InlineData("{ \"format\": 1, \"headingSize\": 900 }", MenuDesign.HeadingLargest)]
    [InlineData("{ \"format\": 1, \"headingSize\": 27.6 }", 28)]
    public void A_design_reads_the_heading_s_size_within_the_bounds_the_page_keeps(string saved, int size)
    {
        Assert.Equal(size, MenuDesign.Read(saved)!.HeadingSize);
    }

    [Theory]
    [InlineData("{ \"format\": 1, \"headingSize\": 0 }")]
    [InlineData("{ \"format\": 1, \"headingSize\": -4 }")]
    [InlineData("{ \"format\": 1, \"headingSize\": \"big\" }")]
    public void Nothing_or_nonsense_is_the_look_s_size_and_a_design_of_only_that_is_no_design(string saved)
    {
        Assert.Null(MenuDesign.Read(saved));
    }

    [Fact]
    public void A_size_of_its_own_is_arranging_on_its_own_and_survives_being_written_and_read()
    {
        MenuDesign sized = new(HeadingSize: 24);

        Assert.NotNull(sized.OrNothingWhenPlain());
        Assert.NotEqual(new MenuDesign(), sized);
        Assert.NotEqual(new MenuDesign(HeadingSize: 25), sized);
        Assert.Equal(sized, MenuDesign.Read(Written(sized)));
        Assert.Contains("\"headingSize\":24", Written(sized), StringComparison.Ordinal);

        // A design without one is written as it always was.
        Assert.DoesNotContain("headingSize", Written(new MenuDesign(HeadingAlign: DesignAlign.Center)), StringComparison.Ordinal);
    }

    [Fact]
    public void The_menu_is_told_the_size_only_when_the_design_has_one()
    {
        MenuFacts facts = new("HOLLOW KNIGHT", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], true);

        Assert.Contains("headingSize: 36", MenuWriter.MenuPage(facts with { Design = new MenuDesign(HeadingSize: 36) }), StringComparison.Ordinal);
        Assert.DoesNotContain(
            "headingSize:",
            MenuWriter.MenuPage(facts with { Design = new MenuDesign(HeadingAlign: DesignAlign.Center) }),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MenuTextSize.Smaller, 13)]
    [InlineData(MenuTextSize.AsItIs, 15)]
    [InlineData(MenuTextSize.Largest, 19)]
    public void Only_the_page_that_arranges_is_told_the_size_the_look_gives_the_heading(MenuTextSize step, int pixels)
    {
        MenuFacts facts = new(
            "HOLLOW KNIGHT", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], true,
            Look: MenuLook.Plain with { TextSize = step });

        // Not on a disc, nor on a preview that does not arrange.
        Assert.DoesNotContain("theLooksHeadingSize", MenuWriter.MenuPage(facts), StringComparison.Ordinal);
        Assert.DoesNotContain("theLooksHeadingSize", MenuWriter.MenuPage(facts with { Arranging = true }), StringComparison.Ordinal);
        Assert.DoesNotContain("theLooksHeadingSize", MenuWriter.MenuPage(facts with { OnlyOneAtATime = false }), StringComparison.Ordinal);
        Assert.Contains(
            $"theLooksHeadingSize: {pixels},",
            MenuWriter.MenuPage(facts with { Arranging = true, OnlyOneAtATime = false }),
            StringComparison.Ordinal);
    }

    private static string Written(MenuDesign design)
    {
        using MemoryStream text = new();

        using (System.Text.Json.Utf8JsonWriter writing = new(text))
        {
            design.WriteTo(writing);
        }

        return System.Text.Encoding.UTF8.GetString(text.ToArray());
    }
}
