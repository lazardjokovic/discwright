using System.Diagnostics;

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
    // Three screens of 1920 by 1080 as they stood that day, each with a taskbar.
    private static WhereThePageWas.Room? OnThree(int x, int y) => (x, y) switch
    {
        ( >= -1920 and < 0, >= 214 and < 1294) => new(-1920, 214, 0, 1246),
        ( >= 0 and < 1920, >= 0 and < 1080) => new(0, 0, 1920, 1032),
        ( >= 1920 and < 3840, >= 0 and < 1080) => new(1920, 0, 3840, 1032),
        _ => null
    };

    [Theory]
    [InlineData("-1802 285 1798535784534", true)]
    [InlineData("2038 71 1798535805513", true)]
    [InlineData("118 67 1798535805513", true)]
    [InlineData("  -1802   285 1798535784534\r\n", true)]
    // Two hundred across and a hundred down are left to take hold of.
    [InlineData("-2120 285 1", true)]
    [InlineData("-2121 285 1", false)]
    [InlineData("3639 71 1", true)]
    [InlineData("3640 71 1", false)]
    [InlineData("-1802 1146 1", true)]
    [InlineData("-1802 1147 1", false)]
    // Above the left screen, which stands lower than the others.
    [InlineData("-1802 213 1", false)]
    [InlineData("118 -1 1", false)]
    // Not a note, or one with a word already.
    [InlineData("", false)]
    [InlineData("-1802 285", false)]
    [InlineData("left top 1", false)]
    [InlineData("-1802 285 1 seen", false)]
    [InlineData("99999999999 285 1", false)]
    [InlineData("2147483647 285 1", false)]
    public void The_note_gets_the_word_only_when_a_screen_is_under_the_page(string note, bool there)
    {
        string? said = WhereThePageWas.WithTheWord(note, OnThree);

        Assert.Equal(there ? string.Join(' ', note.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) + " seen" : null, said);
    }

    [Fact]
    public void A_screen_switched_off_since_gets_no_word()
    {
        Assert.NotNull(WhereThePageWas.WithTheWord("-1802 285 1", OnThree));
        Assert.Null(WhereThePageWas.WithTheWord("-1802 285 1", (x, y) => x < 0 ? null : OnThree(x, y)));
    }

    [Fact]
    public void The_note_on_disk_is_added_to_and_a_missing_one_is_not_made()
    {
        string note = Path.Combine(Path.GetTempPath(), "discwright-note-" + Guid.NewGuid().ToString("N") + ".txt");

        WhereThePageWas.SayAScreenIsThere(note, OnThree);
        Assert.False(File.Exists(note));

        try
        {
            File.WriteAllText(note, "-1802 285 1798535784534");
            WhereThePageWas.SayAScreenIsThere(note, OnThree);

            // Byte for byte: a mark at the front would be no number to the page.
            Assert.Equal("-1802 285 1798535784534 seen"u8.ToArray(), File.ReadAllBytes(note));

            // Held by something else, it is left alone and nothing is thrown.
            using FileStream held = new(note, FileMode.Open, FileAccess.Read, FileShare.None);
            WhereThePageWas.SayAScreenIsThere(note, OnThree);
        }
        finally
        {
            File.Delete(note);
        }
    }

    [Fact]
    public void Windows_itself_is_asked_which_screens_there_are()
    {
        // The corner of the main screen is always nought and nought.
        WhereThePageWas.Room main = Assert.NotNull(WhereThePageWas.ScreenAt(0, 0));

        Assert.True(main.Right > main.Left && main.Bottom > main.Top);
        Assert.Null(WhereThePageWas.ScreenAt(500_000, 500_000));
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
