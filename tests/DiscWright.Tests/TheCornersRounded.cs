using DiscWright.Core;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// How round the corners of a menu with no frame are cut, as the app keeps
/// it between the page that arranges and the disc.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "Rounded corner options for a
/// menu when there is no border frame added". The page writes the design;
/// the app reads it into the project and writes it into the disc's page, so
/// a field the app does not carry never reaches a disc.
/// </remarks>
public sealed class TheCornersRounded
{
    [Fact]
    public void What_the_page_wrote_is_read_and_written_again_as_it_was()
    {
        MenuDesign read = MenuDesign.Read("""{"format": 2, "rounded": 16}""")!;

        Assert.Equal(16, read.Rounded);
        Assert.Contains("\"rounded\": 16", read.Written(), StringComparison.Ordinal);
        Assert.Equal(read, MenuDesign.Read(read.Written()));
    }

    [Fact]
    public void A_design_that_never_said_is_square_and_written_as_it_always_was()
    {
        MenuDesign read = MenuDesign.Read("""{"format": 1, "headingAlign": "center"}""")!;

        Assert.Equal(0, read.Rounded);
        Assert.DoesNotContain("\"rounded\"", read.Written(), StringComparison.Ordinal);
        Assert.Equal(1, read.TheFormatItNeeds);
    }

    [Fact]
    public void Round_corners_are_written_as_the_newer_format_which_2_1_0_refuses_by_name()
    {
        // 2.1.0 would draw the menu square without a word, as if the corners
        // had never been asked for.
        Assert.Equal(MenuDesign.TheNewestFormat, new MenuDesign(Rounded: 12).TheFormatItNeeds);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(12, 12)]
    [InlineData(40, 40)]
    [InlineData(99, 40)]
    public void Tidied_the_corners_are_none_to_forty(int asked, int tidied)
    {
        Assert.Equal(tidied, new MenuDesign(Rounded: asked).Tidied().Rounded);
        Assert.Equal(40, MenuDesign.RoundedMost);
    }

    [Fact]
    public void A_window_cut_to_its_border_has_its_corners_from_it_and_one_whose_border_went_keeps_them()
    {
        Assert.Equal(0, new MenuDesign(Border: "border.png", Shaped: true, Rounded: 12).Tidied().Rounded);
        Assert.Equal(12, new MenuDesign(Border: "border.png", Rounded: 12).Tidied().Rounded);
        Assert.Equal(12, new MenuDesign(Shaped: true, Rounded: 12).Tidied().Rounded);
    }

    [Fact]
    public void Two_designs_that_differ_only_in_their_corners_are_two_and_round_corners_alone_are_a_design()
    {
        Assert.NotEqual(new MenuDesign(Rounded: 12), new MenuDesign(Rounded: 16));
        Assert.NotEqual(new MenuDesign(), new MenuDesign(Rounded: 12));
        Assert.NotNull(new MenuDesign(Rounded: 12).OrNothingWhenPlain());
    }
}
