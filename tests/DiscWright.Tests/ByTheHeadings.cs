using System.Globalization;
using System.Xml.Linq;
using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The list of games sorted by pressing what its columns are called, and in a
/// window made wider. xniwo, discwright#98.
/// </summary>
public class ByTheHeadings
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static MakeADisc AListOf(params (string Name, int Bytes)[] games)
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();

        foreach ((string name, int bytes) in games)
        {
            screen.Adding.Add(TheMainWindowWithoutAWindow.AGame(name, bytes, parts: 1));
        }

        return screen;
    }

    private static MakeADisc Three() => AListOf(("Beta", 300), ("Alpha", 100), ("Gamma", 200));

    private static string Names(MakeADisc screen) => string.Join(" ", screen.WhatGoesOnIt.Select(each => each.Name));

    private static (string Name, string Size) Headings(MakeADisc screen) => (screen.Order.TheNamesHeading, screen.Order.TheSizesHeading);

    [Fact]
    public void Pressed_by_name_and_again_and_by_size_and_again()
    {
        MakeADisc screen = Three();
        Assert.Equal(("Name", "Size"), Headings(screen));

        screen.Order.SortTheGames(screen.Order.WhatPressingTheNamesDoes());
        Assert.Equal("Alpha Beta Gamma", Names(screen));
        Assert.Equal(("Name \u25B2", "Size"), Headings(screen));

        screen.Order.SortTheGames(screen.Order.WhatPressingTheNamesDoes());
        Assert.Equal("Gamma Beta Alpha", Names(screen));
        Assert.Equal(("Name \u25BC", "Size"), Headings(screen));

        screen.Order.SortTheGames(screen.Order.WhatPressingTheNamesDoes());
        Assert.Equal("Alpha Beta Gamma", Names(screen));

        screen.Order.SortTheGames(screen.Order.WhatPressingTheSizesDoes());
        Assert.Equal("Beta Gamma Alpha", Names(screen));
        Assert.Equal(("Name", "Size \u25BC"), Headings(screen));

        screen.Order.SortTheGames(screen.Order.WhatPressingTheSizesDoes());
        Assert.Equal("Alpha Gamma Beta", Names(screen));
        Assert.Equal(("Name", "Size \u25B2"), Headings(screen));
    }

    /// <summary>In that order already, the first press shows the arrow and the second turns them round.</summary>
    [Fact]
    public void A_list_that_is_in_order_already_can_be_turned_round()
    {
        MakeADisc screen = AListOf(("Alpha", 1), ("Beta", 2));
        List<string?> told = [];
        screen.Order.PropertyChanged += (_, said) => told.Add(said.PropertyName);

        screen.Order.SortTheGames(screen.Order.WhatPressingTheNamesDoes());
        Assert.Equal("Name \u25B2", screen.Order.TheNamesHeading);
        Assert.Contains(nameof(screen.Order.TheNamesHeading), told);
        Assert.Contains(nameof(screen.Order.TheSizesHeading), told);

        screen.Order.SortTheGames(screen.Order.WhatPressingTheNamesDoes());
        Assert.Equal("Beta Alpha", Names(screen));
    }

    /// <summary>An arrow over a list that is in no such order any more is a lie.</summary>
    [Fact]
    public void A_game_moved_or_added_out_of_order_takes_the_arrow_away_and_undo_brings_it_back()
    {
        MakeADisc screen = Three();
        screen.Order.SortTheGames(HowToSort.ByNameAToZ);

        screen.Order.MoveTheGameTo(screen.WhatGoesOnIt[0], screen.WhatGoesOnIt[2], after: true);
        Assert.Equal(("Name", "Size"), Headings(screen));

        // An order somebody made, so a heading asks as the list of ways does.
        Assert.NotNull(screen.Order.WhatSortingWouldLose(screen.Order.WhatPressingTheNamesDoes()));

        screen.Undo.Undo();
        Assert.Equal("Name \u25B2", screen.Order.TheNamesHeading);

        screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("Aardvark", 5, parts: 1));
        Assert.Equal("Name", screen.Order.TheNamesHeading);
    }

    /// <summary>Sorted from the list of ways, the headings say it as well.</summary>
    [Theory]
    [InlineData(HowToSort.ByNameAToZ, "Name \u25B2", "Size")]
    [InlineData(HowToSort.ByNameZToA, "Name \u25BC", "Size")]
    [InlineData(HowToSort.BiggestFirst, "Name", "Size \u25BC")]
    [InlineData(HowToSort.SmallestFirst, "Name", "Size \u25B2")]
    public void Every_way_of_sorting_shows_over_its_column(HowToSort how, string name, string size)
    {
        MakeADisc screen = Three();
        screen.Order.SortTheGames(how);

        Assert.Equal((name, size), Headings(screen));
    }

    // ---------------------------------------------------------------- the width

    /// <summary>Everything over the drawn width is the names', at every depth, so the sizes stay in one column.</summary>
    [Theory]
    [InlineData(0, 224)]
    [InlineData(400, 224)]
    [InlineData(AThingOnTheDisc.TheListWasDrawnAt, 224)]
    [InlineData(AThingOnTheDisc.TheListWasDrawnAt + 300, 524)]
    [InlineData(2100, 1846)]
    public void A_wider_list_gives_the_names_what_is_over(double list, double name)
    {
        AThingOnTheDisc file = new("skin.pak", 10, null, "data/skin.pak");
        AThingOnTheDisc folder = new AThingOnTheDisc("data", 0, null, "data").Holding(file);
        AThingOnTheDisc game = new AThingOnTheDisc("a game", 0, null, "a game").Holding(folder);

        Assert.All(new[] { game, folder, file }, row => Assert.Equal(name, (row.HowDeep * 19) + row.HowWideTheNameIsIn(list)));
    }

    /// <summary>What the list is in a window of the drawn size, worked out from the window.</summary>
    [Fact]
    public void The_list_was_drawn_at_what_it_says()
    {
        XElement window = XDocument.Load(Repository.File("src", "DiscWright.App", "MainWindow.xaml")).Root!;
        double wide = double.Parse((string)window.Attribute("Width")!, CultureInfo.InvariantCulture);

        // The frame, both margins, the gap and the right side, and the list's border.
        Assert.Equal(AThingOnTheDisc.TheListWasDrawnAt, wide - 16 - 56 - 28 - 340 - 2);
    }

    [Fact]
    public void The_headings_are_on_the_window_over_their_columns()
    {
        XDocument list = XDocument.Load(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml"));

        foreach ((string id, string says) in new[] { ("SortByTheNames", "TheNamesHeading"), ("SortByTheSizes", "TheSizesHeading") })
        {
            XElement heading = Assert.Single(
                list.Descendants(Wpf + "Button"), each => (string?)each.Attribute("AutomationProperties.AutomationId") == id);
            Assert.Equal(id, (string?)heading.Attribute("Click"));
            Assert.Equal("{Binding Order." + says + "}", (string?)heading.Attribute("Content"));
        }

        // The list, the empty list's words and the total each in its own row.
        XElement tree = Assert.Single(list.Descendants(Wpf + "TreeView"));
        Assert.Equal("1", (string?)tree.Attribute("Grid.Row"));
        Assert.Equal(["Auto", "*", "Auto"], tree.Parent!.Element(Wpf + "Grid.RowDefinitions")!.Elements().Select(each => (string?)each.Attribute("Height")));
    }
}
