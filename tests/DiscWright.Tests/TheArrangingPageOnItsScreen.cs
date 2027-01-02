using System.Diagnostics;

using DiscWright.Machine;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// The page a menu is arranged in comes back on the screen it was on, and
/// wears a title bar of its own colour.
/// </summary>
/// <remarks>
/// 29 December 2026, on a desktop of three screens: a page on the left or the
/// right one, written again by DiscWright, opened on the middle one every
/// time. And its title bar was Windows' white one over a dark page.
/// </remarks>
public sealed class TheArrangingPageOnItsScreen
{
    [Fact]
    public void Windows_itself_is_asked_which_screens_there_are()
    {
        // The corner of the main screen is always nought and nought.
        WhereThePageWas.Room main = Assert.NotNull(TheScreenMshtaSees.At(0, 0));

        Assert.True(main.Right > main.Left && main.Bottom > main.Top);
        Assert.Null(TheScreenMshtaSees.At(500_000, 500_000));
    }

    [Fact]
    public void The_page_and_this_program_agree_on_the_word_the_file_and_the_colour()
    {
        string place = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "Parts", "editor.js", "13-where-the-page-was.js"));
        string starts = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "Parts", "editor.js", "10-the-page-starts.js"));
        (byte red, byte green, byte blue) = TheArrangingPagesWindow.Bar;

        Assert.Contains($"var A_SCREEN_IS_THERE = \"{WhereThePageWas.Seen}\";", place, StringComparison.Ordinal);
        Assert.Contains($"\"{Path.GetFileName(WhereThePageWas.Kept)}\"", place, StringComparison.Ordinal);
        Assert.Contains($"background: #{red:X2}{green:X2}{blue:X2}; color: #D7DCE2; border-bottom: 1px solid", starts, StringComparison.Ordinal);
    }

    [Fact]
    public void Only_the_arranging_page_is_opened_with_more_than_opening()
    {
        List<string> plain = [], arranging = [];
        OnePreviewAtATime previews = new(
            menu => { plain.Add(menu); return null; },
            page => { arranging.Add(page); return null; });

        previews.Open(["menu.hta"]);
        previews.Open("arrange.hta", () => { });

        Assert.Equal(["menu.hta"], plain);
        Assert.Equal(["arrange.hta"], arranging);

        // And the one the real window uses is made that way.
        string code = File.ReadAllText(Repository.File("src", "DiscWright.Platform", "OnePreviewAtATime.cs"));
        Assert.Contains("new OnePreviewAtATime(ThroughMshta, page => TheArrangingPagesWindow.Opened(page, ThroughMshta))", code, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_page_that_never_shows_a_window_is_given_up_on() =>
        Assert.False(await TheArrangingPagesWindow.PaintWhenThere(Environment.ProcessId, TimeSpan.FromMilliseconds(60)));

    [Fact]
    public void A_page_that_did_not_open_is_nothing_to_paint() =>
        Assert.Null(TheArrangingPagesWindow.Opened("arrange.hta", _ => null));

    [Fact]
    public void Painting_no_window_in_a_colour_does_nothing_quietly() =>
        PaintingTheTitleBar.OfWindow(0, 0x26, 0x2A, 0x31);
}
