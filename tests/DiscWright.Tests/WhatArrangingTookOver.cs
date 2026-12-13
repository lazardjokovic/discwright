using System.ComponentModel;
using System.Text.RegularExpressions;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The layout choices older than arranging, greyed out once what they chose
/// was arranged, with a line saying where it is chosen now.
/// </summary>
/// <remarks>
/// Decided by the owner on 11 December 2026. That a greyed choice really does
/// nothing to the menu is the page's, held in <see cref="ArrangingTheMenu"/>;
/// this is the window's half.
/// </remarks>
public class WhatArrangingTookOver
{
    private const string APanel = "\"panel\": { \"left\": 262, \"top\": 10, \"width\": 240, \"height\": 370 }";
    private const string ACorner = "\"corner\": { \"left\": 300, \"top\": 420 }";

    [Fact]
    public void Nothing_arranged_leaves_every_choice_as_it_was()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);

        Assert.True(screen.Look.ColumnWidthCanBeChosen);
        Assert.True(screen.Look.ListSideCanBeChosen);
        Assert.True(screen.Look.CornerCanBeChosen);
        Assert.Equal(string.Empty, screen.Look.WhatArrangingTookOver);
        Assert.Equal("The small buttons, music and the disc check among them, sit top left, away from the list.", screen.Look.WhereTheCornerButtonsSit);
    }

    [Fact]
    public void A_design_that_moved_neither_the_panel_nor_the_small_buttons_greys_nothing()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);

        screen.TakeTheDesign("{ \"format\": 1, \"heading\": { \"left\": 20, \"top\": 20, \"width\": 300 } }");

        Assert.True(screen.IsArranged);
        Assert.True(screen.Look.ColumnWidthCanBeChosen);
        Assert.True(screen.Look.ListSideCanBeChosen);
        Assert.True(screen.Look.CornerCanBeChosen);
        Assert.Equal(string.Empty, screen.Look.WhatArrangingTookOver);
    }

    [Fact]
    public void A_panel_put_somewhere_takes_the_width_and_leaves_the_side_to_the_small_buttons()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);

        screen.TakeTheDesign("{ \"format\": 1, " + APanel + " }");

        Assert.False(screen.Look.ColumnWidthCanBeChosen);

        // The side still says which corner the small buttons keep to.
        Assert.True(screen.Look.ListSideCanBeChosen);
        Assert.True(screen.Look.CornerCanBeChosen);
        Assert.Equal(
            "The panel was put where it is in Arrange the menu, so its width is changed there now. List of buttons on the left only says which side the small buttons keep away from.",
            screen.Look.WhatArrangingTookOver);

        // And there is no list on a side for them to be away from.
        Assert.Equal("The small buttons, music and the disc check among them, sit top left.", screen.Look.WhereTheCornerButtonsSit);
    }

    [Fact]
    public void Small_buttons_put_somewhere_take_their_corner()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);

        screen.TakeTheDesign("{ \"format\": 1, " + ACorner + " }");

        Assert.True(screen.Look.ColumnWidthCanBeChosen);
        Assert.True(screen.Look.ListSideCanBeChosen);
        Assert.False(screen.Look.CornerCanBeChosen);
        Assert.Equal(
            "The small buttons were put where they are in Arrange the menu, so Small buttons in the bottom corner is changed there now.",
            screen.Look.WhatArrangingTookOver);
        Assert.Equal(
            "The small buttons, music and the disc check among them, sit where they were put in Arrange the menu.",
            screen.Look.WhereTheCornerButtonsSit);
    }

    [Fact]
    public void Both_put_somewhere_take_all_three()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);

        screen.TakeTheDesign("{ \"format\": 1, " + APanel + ", " + ACorner + " }");

        Assert.False(screen.Look.ColumnWidthCanBeChosen);
        Assert.False(screen.Look.ListSideCanBeChosen);
        Assert.False(screen.Look.CornerCanBeChosen);
        Assert.Equal(
            "The panel and the small buttons were put where they are in Arrange the menu, so Column width, List of buttons on the left and Small buttons in the bottom corner are changed there now.",
            screen.Look.WhatArrangingTookOver);
    }

    [Fact]
    public void The_window_hears_when_a_design_arrives_and_when_it_goes()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        List<string?> heard = [];
        ((INotifyPropertyChanged)screen.Look).PropertyChanged += (_, e) => heard.Add(e.PropertyName);

        screen.TakeTheDesign("{ \"format\": 1, " + APanel + ", " + ACorner + " }");

        foreach (string name in new[] { "ColumnWidthCanBeChosen", "ListSideCanBeChosen", "CornerCanBeChosen", "WhatArrangingTookOver", "WhereTheCornerButtonsSit" })
        {
            Assert.Contains(name, heard);
        }

        // Start again in the arranging page takes it off, and the choices
        // come back with the window told.
        heard.Clear();
        screen.TakeTheDesign("{ \"format\": 1 }");

        Assert.Contains("CornerCanBeChosen", heard);
        Assert.True(screen.Look.ColumnWidthCanBeChosen);
        Assert.True(screen.Look.ListSideCanBeChosen);
        Assert.True(screen.Look.CornerCanBeChosen);
        Assert.Equal(string.Empty, screen.Look.WhatArrangingTookOver);
    }

    [Fact]
    public void The_window_greys_exactly_those_three_and_says_why()
    {
        string page = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml"));

        Assert.Equal("Look.ColumnWidthCanBeChosen", WhatGreys(page, "MenuColumnWidth"));
        Assert.Equal("Look.ListSideCanBeChosen", WhatGreys(page, "ListOnTheLeft"));
        Assert.Equal("Look.CornerCanBeChosen", WhatGreys(page, "CornerAtTheBottom"));

        // Both still obeyed whatever was arranged: a heading put somewhere is
        // still hidden by its tick, and a window cut to its border's shape
        // needs the frame off.
        Assert.Null(WhatGreys(page, "MenuHeadingHidden"));
        Assert.Null(WhatGreys(page, "MenuWithoutAFrame"));

        Assert.Contains("Text=\"{Binding Look.WhatArrangingTookOver}\"", page, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.AutomationId=\"WhatArrangingTookOver\"", page, StringComparison.Ordinal);
    }

    /// <summary>What the control with this id is greyed by, or nothing when it never is.</summary>
    private static string? WhatGreys(string page, string id)
    {
        int at = page.IndexOf("AutomationProperties.AutomationId=\"" + id + "\"", StringComparison.Ordinal);
        Assert.True(at > 0, id + " is not in the window");
        int starts = page.LastIndexOf('<', at);
        Match greys = Regex.Match(page[starts..at], "IsEnabled=\"\\{Binding ([^}]+)\\}\"");

        return greys.Success ? greys.Groups[1].Value : null;
    }
}
