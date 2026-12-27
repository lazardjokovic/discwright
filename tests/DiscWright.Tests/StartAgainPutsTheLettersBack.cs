using System.Globalization;
using DiscWright.Core;
using DiscWright.Menu;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// Start again, on the page a menu is arranged in, brings the menu's own dark
/// panel back, and dark letters chosen for a pale one were left on it, where
/// nobody could read them. The owner, 27 December 2026: "yes fix in both",
/// here and on the website. The page's half is in ArrangingTheMenu; this is
/// the window's.
/// </summary>
public class StartAgainPutsTheLettersBack
{
    private const string Dark = "#2a3138";

    private const string Light = "#dfe9ee";

    [Fact]
    public void The_colour_the_page_says_is_read_from_beside_the_design_and_the_design_passes_over_it()
    {
        Assert.Null(TheInkSaidOnThePage.In("{ \"menuInk\": \"\" }"));
        Assert.Equal("#abcdef", TheInkSaidOnThePage.In("{ \"menuInk\": \"#ABCDEF\" }"));
        Assert.Null(TheInkSaidOnThePage.In("{ \"menuInk\": \"red; } body {\" }"));
        Assert.Null(TheInkSaidOnThePage.In("{ \"menuInk\": 4 }"));
        Assert.Null(TheInkSaidOnThePage.In("{ \"format\": 1 }"));
        Assert.Null(TheInkSaidOnThePage.In("not json"));
        Assert.Null(TheInkSaidOnThePage.In(null));
        Assert.Null(MenuDesign.Read("{ \"format\": 1, \"menuInk\": \"#101820\" }"));
    }

    [Fact]
    public void The_window_takes_the_letters_put_back_and_the_undo_of_it_and_the_page_never_looks_behind()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        screen.Look.MenuInkText = Dark;
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        page.Take(Saying(Dark));
        Assert.Equal(Dark, screen.Look.MenuInk);

        page.Take(Saying(Light));
        Assert.Equal(Light, screen.Look.MenuInk);
        Assert.Equal(Light, screen.Look.MenuInkText);
        Assert.Equal(Light, screen.Options.Look?.Ink);
        Assert.Equal(written, page.WhatItIsWrittenFrom());

        page.Take(Saying(Dark));
        Assert.Equal(Dark, screen.Look.MenuInk);
        Assert.Equal(written, page.WhatItIsWrittenFrom());

        // Anything else on the window still tells the page it is behind.
        screen.Look.MenuHeadingHidden = true;
        Assert.NotEqual(written, page.WhatItIsWrittenFrom());
    }

    [Fact]
    public void A_colour_chosen_in_the_window_meanwhile_is_left_as_it_is_and_the_page_is_behind()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        screen.Look.MenuInkText = Dark;
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        screen.Look.MenuInkText = "#ffd24a";
        Assert.NotEqual(written, page.WhatItIsWrittenFrom());

        page.Take(Saying(Dark));
        page.Take(Saying(Light));
        page.Take(Saying(Dark));
        Assert.Equal("#ffd24a", screen.Look.MenuInk);
        Assert.NotEqual(written, page.WhatItIsWrittenFrom());

        // Another page, opened from what is here now, is not behind.
        page.Opened();
        page.Take(Saying(Light));
        Assert.Equal(Light, screen.Look.MenuInk);
        string second = page.WhatItIsWrittenFrom();
        page.Opened();
        Assert.NotEqual(second, page.WhatItIsWrittenFrom());
    }

    [Fact]
    public void Only_the_page_that_arranges_is_told_the_colour_and_only_when_one_was_chosen()
    {
        MenuFacts facts = new("HOLLOW KNIGHT", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], true);
        MenuFacts chosen = facts with { Look = new MenuLook(Ink: Dark) };

        Assert.Contains("    ink: \"" + Dark + "\",", MenuWriter.MenuPage(chosen with { Arranging = true, OnlyOneAtATime = false }), StringComparison.Ordinal);
        Assert.DoesNotContain("    ink: ", MenuWriter.MenuPage(facts with { Arranging = true, OnlyOneAtATime = false }), StringComparison.Ordinal);
        Assert.DoesNotContain("    ink: ", MenuWriter.MenuPage(chosen), StringComparison.Ordinal);
    }

    [Fact]
    public void The_letters_go_back_to_the_light_the_menu_writes_for_that_colour_everywhere_the_page_wears_it()
    {
        string script = MenuWriter.TheScriptOfADesign();

        Assert.Contains("LETTERS_LIGHT = \"" + MenuLook.TheHeadingsOwnInk + "\";", script, StringComparison.Ordinal);

        // The small lines as the disc will have them: without the dimmer
        // colour they would change under somebody's eyes on the next opening.
        string dimmer = MenuLook.TheHintsStyle(MenuLook.TheHeadingsOwnInk).Split("color: ")[^1].TrimEnd(';', ' ');
        Assert.StartsWith("rgba(", dimmer, StringComparison.Ordinal);
        Assert.Contains("LETTERS_LIGHT_DIMMER = \"" + dimmer + "\";", script, StringComparison.Ordinal);

        // As many places as the page's style has: one more there is one more
        // to put back here.
        string styles = File.ReadAllText(Path.Combine(TheMenusFiles.PartsOf("menu.hta.template"), "22-the-styles.html"));

        Assert.Equal(11, styles.Split("INK%%").Length - 1);
    }

    private static string Saying(string ink) =>
        string.Create(CultureInfo.InvariantCulture, $"{{ \"format\": 1, \"menuHeading\": \"\", \"menuInk\": \"{ink}\" }}");
}
