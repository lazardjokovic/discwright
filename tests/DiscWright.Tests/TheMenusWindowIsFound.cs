using DiscWright.Platform;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// Which of a menu's windows is put back in front. After a page had asked for
/// a file, Windows' own answer was a window with no name, and a refusal was
/// said behind DiscWright: seen on the test machine, 31 December 2026.
/// </summary>
public sealed class TheMenusWindowIsFound
{
    [Fact]
    public void The_menus_own_kind_comes_before_any_other_that_has_a_name()
    {
        Assert.Equal(7, TheMenusWindow.Choose([("Something", 3), (TheMenusWindow.Kind, 7), (TheMenusWindow.Kind, 9)]));
        Assert.Equal(3, TheMenusWindow.Choose([("Something", 3)]));
        Assert.Equal(0, TheMenusWindow.Choose([]));
    }

    [Fact]
    public void A_program_with_no_window_has_none()
    {
        Assert.Equal(0, TheMenusWindow.Of(int.MaxValue));
    }

    [Fact]
    public void The_page_is_put_in_front_by_that_and_not_by_Windows_own_guess()
    {
        string source = File.ReadAllText(Repository.File("src", "DiscWright.Platform", "OnePreviewAtATime.cs"));

        Assert.Contains("TheMenusWindow.Of(shown.Id)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("MainWindowHandle", source, StringComparison.Ordinal);
    }
}
