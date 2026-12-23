using DiscWright.Core;
using DiscWright.Menu;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The menu's buttons and its heading renamed by double clicking them on the
/// page a menu is arranged in. The owner, 11 December 2026: "and what about
/// renaming buttons and title on double click? It just tried it naturally".
/// The page's half is in ArrangingTheMenu; this is the window's.
/// </summary>
public class RenamingOnThePage
{
    [Fact]
    public void A_design_reads_the_words_for_the_buttons_tidied_as_the_page_tidies_them()
    {
        MenuDesign design = MenuDesign.Read(
            "{ \"format\": 1, \"words\": { \"Install\": \"  Begin \", \"Exit\": \"A very long word for leaving the menu\","
            + " \"Back\": \"Back\", \"Stop\": \"Halt\", \"Play\": 7, \"Manual\": \"   \" } }")!;

        Assert.Equal(
            new Dictionary<string, string> { ["Install"] = "Begin", ["Exit"] = "A very long word for leavi" },
            design.WordsOrNone);
    }

    [Fact]
    public void Words_and_nothing_else_are_a_design_and_they_survive_being_written_and_read()
    {
        MenuDesign worded = new(Words: new Dictionary<string, string> { ["Exit"] = "Leave", ["Install"] = "Begin" });

        Assert.NotNull(worded.OrNothingWhenPlain());
        Assert.Equal(worded, MenuDesign.Read(Written(worded)));
        Assert.NotEqual(worded, new MenuDesign(Words: new Dictionary<string, string> { ["Exit"] = "Leave" }));
        Assert.NotEqual(worded, new MenuDesign(Words: new Dictionary<string, string> { ["Exit"] = "Go", ["Install"] = "Begin" }));

        // In the menu's own order whatever order they were chosen in, so a
        // design written twice is the same file.
        Assert.Contains("\"words\":{\"Install\":\"Begin\",\"Exit\":\"Leave\"}", Written(worded), StringComparison.Ordinal);
        Assert.DoesNotContain("words", Written(new MenuDesign(HeadingSize: 20)), StringComparison.Ordinal);
        Assert.Null(MenuDesign.Read("{ \"format\": 1, \"words\": { \"Install\": \"Install\" } }"));
    }

    [Fact]
    public void The_menu_is_told_the_words_as_the_page_reads_them_and_a_name_cannot_end_its_script()
    {
        MenuFacts facts = new("HOLLOW KNIGHT", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], true);

        string page = MenuWriter.MenuPage(facts with
        {
            Design = new MenuDesign(Words: new Dictionary<string, string> { ["Copy and play"] = "Take </script> home", ["Exit"] = "Leave" }),
        });

        Assert.Contains("words: {\"Copy and play\": \"Take \\x3C/script\\x3E home\", \"Exit\": \"Leave\"}", page, StringComparison.Ordinal);
        Assert.DoesNotContain("words: {", MenuWriter.MenuPage(facts with { Design = new MenuDesign(HeadingSize: 20) }), StringComparison.Ordinal);
    }

    [Fact]
    public void The_heading_typed_on_the_page_is_read_from_beside_the_design_and_the_design_passes_over_it()
    {
        Assert.Equal("Hallownest", TheHeadingTypedOnThePage.In("{ \"format\": 1, \"menuHeading\": \"Hallownest\" }"));
        Assert.Equal(string.Empty, TheHeadingTypedOnThePage.In("{ \"menuHeading\": \"\" }"));
        Assert.Null(TheHeadingTypedOnThePage.In("{ \"menuHeading\": 4 }"));
        Assert.Null(TheHeadingTypedOnThePage.In("{ \"format\": 1 }"));
        Assert.Null(TheHeadingTypedOnThePage.In("not json"));
        Assert.Null(TheHeadingTypedOnThePage.In(null));

        Assert.Null(MenuDesign.Read("{ \"format\": 1, \"menuHeading\": \"Hallownest\" }"));
    }

    [Fact]
    public void A_heading_typed_on_the_page_is_the_window_s_heading_and_one_typed_in_the_window_is_not_put_back()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(new AFontOfOnesOwn.FontsThatSay(null));
        Action<string> saves = new WhatThePageSays(screen).Take;

        // The page starts from the window's heading, which is the disc's name.
        saves("{ \"format\": 1, \"menuHeading\": \"\" }");
        Assert.Equal(string.Empty, screen.Look.MenuHeading);

        saves("{ \"format\": 1, \"menuHeading\": \"The Knight of Hallownest\" }");
        Assert.Equal("The Knight of Hallownest", screen.Look.MenuHeading);
        Assert.Equal("The Knight of Hallownest", screen.Options.Look!.Heading);

        // Typed in Artwork, music and extras while the page is still open:
        // the page's next save, of something else, does not undo it.
        screen.Look.MenuHeading = "Typed in the window";
        saves("{ \"format\": 1, \"menuHeading\": \"The Knight of Hallownest\", \"headingSize\": 30 }");
        Assert.Equal("Typed in the window", screen.Look.MenuHeading);

        // Typed in the window before the page says anything of its own: the
        // page's first save hands back what it was opened with, and that is
        // no change of the page's.
        WhatThePageSays another = new(screen);
        screen.Look.MenuHeading = "Typed before its first save";
        another.Take("{ \"format\": 1, \"menuHeading\": \"Typed in the window\" }");
        Assert.Equal("Typed before its first save", screen.Look.MenuHeading);

        // The page opened again starts from what is here now.
        another.Opened();
        another.Take("{ \"format\": 1, \"menuHeading\": \"Typed in the window\" }");
        Assert.Equal("Typed in the window", screen.Look.MenuHeading);

        // Undone on the page, it goes back to what the page started from.
        saves("{ \"format\": 1, \"menuHeading\": \"\" }");
        Assert.Equal(string.Empty, screen.Look.MenuHeading);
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
