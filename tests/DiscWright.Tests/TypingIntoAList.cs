using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The keys in the closed list of installed fonts. xniwo, discwright#98, 8
/// December 2026: "I can keep pressing the same keyboard letter to cycle
/// through fonts ... but it doesn't always seem to work."
/// </summary>
/// <remarks>
/// Measured in the real window that day: C pressed every second and a half
/// stayed on Calibri seventy times running and from Comic Sans went back to
/// Calibri, and pressed four times a second it walked on. The rule here is
/// the same at any pace. That the window follows it is seen in the real
/// window; these are the rule.
/// </remarks>
public class TypingIntoAList
{
    private static readonly string[] Fonts =
        ["Alien League", "Arial", "Calibri", "Calibri Bold", "Candara", "codicon", "Comic Sans MS", "Consolas", "Georgia", "Tahoma"];

    private static bool Any(int row) => true;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_letter_goes_on_to_the_next_name_under_it_whether_or_not_there_was_a_pause(bool afterAPause)
    {
        TypedIntoAList typed = new();
        List<int> went = [];
        int at = -1;

        for (int press = 0; press < 7; press++)
        {
            at = typed.Typed(Fonts, at, "c", afterAPause, Any);
            went.Add(at);
        }

        // Every name under C in turn, and round to the first after the last.
        Assert.Equal([2, 3, 4, 5, 6, 7, 2], went);
    }

    [Fact]
    public void A_letter_after_a_pause_goes_on_from_the_row_chosen_and_not_from_the_top()
    {
        Assert.Equal(7, new TypedIntoAList().Typed(Fonts, 6, "c", true, Any));
        Assert.Equal(7, new TypedIntoAList().Typed(Fonts, 6, "C", true, Any));
    }

    [Fact]
    public void Another_letter_after_a_pause_goes_to_the_first_name_under_that_letter()
    {
        TypedIntoAList typed = new();

        Assert.Equal(2, typed.Typed(Fonts, 9, "c", true, Any));
        Assert.Equal(8, typed.Typed(Fonts, 2, "g", true, Any));
        Assert.Equal(0, typed.Typed(Fonts, 8, "a", true, Any));
        Assert.Equal(1, typed.Typed(Fonts, 0, "a", true, Any));
    }

    [Fact]
    public void Letters_typed_without_a_pause_are_the_beginning_of_one_name()
    {
        TypedIntoAList typed = new();

        Assert.Equal(2, typed.Typed(Fonts, -1, "c", true, Any));
        Assert.Equal(5, typed.Typed(Fonts, 2, "o", false, Any));
        Assert.Equal(7, typed.Typed(Fonts, 5, "n", false, Any));

        // And the row chosen stays when it is called that already.
        Assert.Equal(7, typed.Typed(Fonts, 7, "s", false, Any));
    }

    [Fact]
    public void A_second_letter_stays_on_the_row_the_first_found_when_that_is_called_so()
    {
        TypedIntoAList typed = new();

        Assert.Equal(2, typed.Typed(Fonts, -1, "c", true, Any));

        // "ca" is Calibri, which it is on, and not Calibri Bold after it.
        Assert.Equal(2, typed.Typed(Fonts, 2, "a", false, Any));
    }

    [Fact]
    public void A_letter_after_a_pause_is_not_joined_to_the_one_before()
    {
        TypedIntoAList typed = new();

        Assert.Equal(2, typed.Typed(Fonts, -1, "c", true, Any));

        // A alone: the first name under A, and not "ca" for Calibri.
        Assert.Equal(0, typed.Typed(Fonts, 2, "a", true, Any));
    }

    [Fact]
    public void Letters_that_begin_no_name_let_the_last_one_begin_again()
    {
        TypedIntoAList typed = new();

        Assert.Equal(2, typed.Typed(Fonts, -1, "c", true, Any));

        // Nothing is called "cg": G alone, to the first name under G.
        Assert.Equal(8, typed.Typed(Fonts, 2, "g", false, Any));

        // And then "ge" is Georgia still.
        Assert.Equal(8, typed.Typed(Fonts, 8, "e", false, Any));
    }

    [Fact]
    public void A_letter_no_name_begins_with_goes_nowhere()
    {
        List<int> asked = [];

        Assert.Equal(-1, new TypedIntoAList().Typed(Fonts, 3, "z", true, row => { asked.Add(row); return true; }));
        Assert.Empty(asked);
    }

    [Fact]
    public void Nothing_typed_and_a_list_of_nothing_go_nowhere()
    {
        Assert.Equal(-1, new TypedIntoAList().Typed(Fonts, 3, string.Empty, true, Any));
        Assert.Equal(-1, new TypedIntoAList().Typed([], -1, "c", true, Any));
    }

    // A font that cannot be the menu's is turned away and the list goes
    // back to the one before, so stopping on it would stop there every time.
    [Fact]
    public void A_name_that_is_not_taken_is_stepped_over_to_the_next_under_the_letter()
    {
        TypedIntoAList typed = new();
        List<int> tried = [];

        int to = typed.Typed(Fonts, 4, "c", true, row => { tried.Add(row); return row != 5; });

        Assert.Equal(6, to);
        Assert.Equal([5, 6], tried);
    }

    [Fact]
    public void When_no_name_under_the_letter_is_taken_each_is_tried_once_and_it_goes_nowhere()
    {
        List<int> tried = [];

        int to = new TypedIntoAList().Typed(Fonts, 4, "c", true, row => { tried.Add(row); return false; });

        Assert.Equal(-1, to);
        Assert.Equal([5, 6, 7, 2, 3, 4], tried);
    }

    [Fact]
    public void A_pause_is_a_second()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), TypedIntoAList.APause);
    }

    [Theory]
    [InlineData(4, 1, 5)]
    [InlineData(4, -1, 3)]
    [InlineData(-1, 1, 0)]
    [InlineData(9, 1, 9)]
    [InlineData(0, -1, 0)]
    [InlineData(-1, -1, -1)]
    public void An_arrow_goes_one_row_and_stops_at_the_ends(int from, int by, int to)
    {
        Assert.Equal(to, TypedIntoAList.Stepped(Fonts.Length, from, by, Any));
    }

    [Fact]
    public void An_arrow_steps_over_a_row_that_is_not_taken_and_stays_where_it_was_when_none_is()
    {
        List<int> tried = [];

        Assert.Equal(6, TypedIntoAList.Stepped(Fonts.Length, 4, 1, row => { tried.Add(row); return row != 5; }));
        Assert.Equal([5, 6], tried);
        Assert.Equal(4, TypedIntoAList.Stepped(Fonts.Length, 6, -1, row => row != 5));
        Assert.Equal(8, TypedIntoAList.Stepped(Fonts.Length, 8, 1, _ => false));
    }
}
