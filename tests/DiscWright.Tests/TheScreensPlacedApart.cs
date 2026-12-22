using DiscWright.Core;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The games' screens placed on their own, apart from the main menu, as the
/// app keeps them between the page that arranges and the disc.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "Making the Main Menu and Game
/// menu positioning completely independent".
/// </remarks>
public sealed class TheScreensPlacedApart
{
    private static readonly MenuDesign Places = new(
        Panel: new DesignPanel(20, 30, 300, 400),
        HeadingAlign: DesignAlign.Center,
        HeadingSize: 30,
        Heading: new DesignHeading(30, 40, 280),
        Actions: new DesignActions(30, 380, 260, true),
        Exit: new DesignExit(30, 430, 200),
        Line: new DesignLine(330, 440, 300),
        List: new DesignList(30, 100, 250, 260),
        Bar: new DesignBar(290, 100, 260),
        Corner: new DesignCorner(600, 20, true),
        Icons: new DesignIcons(Sound: new DesignIcon(Place: new DesignPlace(5, 6))));

    [Fact]
    public void Every_place_is_written_and_read_again_as_it_was()
    {
        MenuDesign design = new(Panel: new DesignPanel(500, 0, 250, 480), OnAGame: Places);
        MenuDesign read = MenuDesign.Read(design.Written())!;

        Assert.Equal(design, read);
        Assert.Equal(Places, read.OnAGame);
        Assert.Equal(3, read.TheFormatItNeeds);
        Assert.NotEqual(design, design with { OnAGame = null });
        Assert.NotEqual(design, design with { OnAGame = Places with { HeadingSize = 31 } });
    }

    [Fact]
    public void A_set_of_places_keeps_nothing_that_belongs_to_the_whole_menu()
    {
        MenuDesign crowded = Places with
        {
            Border = "b.png", Shaped = true, Buttons = new DesignButtons(),
            WindowButtons = new DesignPlace(3, 4), Pictures = [new DesignPicture("a.png", 1, 2, 30, 40)],
            Icons = new DesignIcons(Sound: new DesignIcon("s.png", Place: new DesignPlace(5, 6)), Check: new DesignIcon("c.png"), Close: new DesignIcon(Place: new DesignPlace(7, 8))), Words = new Dictionary<string, string> { ["Play"] = "Go" },
            Progress = new DesignProgress(), Rounded = 9, Fade = true, OnAGame = Places, ListOfAGame = Places.List,
        };

        MenuDesign tidy = new MenuDesign(OnAGame: crowded).Tidied();

        Assert.Equal(Places, tidy.OnAGame);
        Assert.Null(tidy.OnAGame!.OnAGame);
        Assert.Empty(tidy.Files);
    }

    [Fact]
    public void Places_on_a_games_screen_are_kept_on_the_stage_like_any()
    {
        MenuDesign tidy = new MenuDesign(OnAGame: new MenuDesign(Panel: new DesignPanel(9999, -5, 300, 400))).Tidied();

        Assert.Equal(new DesignPanel(MenuDesign.StageWidth - 300, 0, 300, 400), tidy.OnAGame!.Panel);
    }

    [Fact]
    public void Placed_apart_the_list_has_no_second_box_beside_the_one_there()
    {
        DesignList list = new(30, 100, 250, 260);

        Assert.Null(new MenuDesign(List: list, ListOfAGame: list, OnAGame: Places).Tidied().ListOfAGame);
        Assert.Equal(list, new MenuDesign(List: list, ListOfAGame: list).Tidied().ListOfAGame);
    }

    [Theory]
    [InlineData("{\"onAGame\": {}}", MenuDesign.LineUnderTheButtons)]
    [InlineData("{\"onAGame\": {\"lineIn\": \"corner\"}}", MenuDesign.LineInItsCorner)]
    public void Placed_apart_with_nothing_moved_yet_is_still_placed_apart(string file, string lineIn)
    {
        MenuDesign read = MenuDesign.Read(file)!;

        Assert.Equal(lineIn, read.OnAGame!.LineIn);
        Assert.Equal(read, MenuDesign.Read(read.Written()));
    }

    [Fact]
    public void A_design_without_it_is_written_as_it_always_was()
    {
        MenuDesign design = new(Panel: new DesignPanel(500, 0, 250, 480));

        Assert.DoesNotContain("onAGame", design.Written(), StringComparison.Ordinal);
        Assert.Equal(1, design.TheFormatItNeeds);
    }
}
