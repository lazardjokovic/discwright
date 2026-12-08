using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The keys in a closed list, every way round: each letter from each row,
/// each name typed out, each arrow past each row that will not be taken.
/// What <see cref="TypingIntoAList"/> says once is asked here of every case
/// there is, against an answer worked out another way.
/// </summary>
/// <remarks>
/// The owner, 8 December 2026, of the tests for xniwo's fonts: "write every
/// single test you can". The fault this list had in 2.0.7 was one of pace
/// and place, a letter that worked from one row and not from another, which
/// is the kind a handful of examples walks straight past.
/// </remarks>
public class TypingIntoAListEveryWay
{
    private static readonly string[] Fonts =
        ["Alien League", "Arial", "Calibri", "Calibri Bold", "Candara", "codicon", "Comic Sans MS", "Consolas", "Georgia", "Tahoma"];

    private static bool Any(int row) => true;

    // ------------------------------------------------- one letter, every row

    public static TheoryData<char, int, bool> EveryLetterFromEveryRow()
    {
        TheoryData<char, int, bool> rows = [];

        foreach (char letter in "abcdefghijklmnopqrstuvwxyz")
        {
            for (int from = -1; from < Fonts.Length; from++)
            {
                rows.Add(letter, from, true);
                rows.Add(letter, from, false);
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(EveryLetterFromEveryRow))]
    public void A_letter_from_any_row_comes_to_the_next_name_under_it_or_nowhere(char letter, int from, bool afterAPause)
    {
        int[] under = [.. Enumerable.Range(0, Fonts.Length).Where(row => char.ToLowerInvariant(Fonts[row][0]) == letter)];
        int expected = under.Length == 0 ? -1 : under.Where(row => row > from).DefaultIfEmpty(under[0]).First();

        Assert.Equal(expected, new TypedIntoAList().Typed(Fonts, from, letter.ToString(), afterAPause, Any));
    }

    [Theory]
    [MemberData(nameof(EveryLetterFromEveryRow))]
    public void A_capital_goes_where_the_small_letter_goes(char letter, int from, bool afterAPause)
    {
        Assert.Equal(
            new TypedIntoAList().Typed(Fonts, from, letter.ToString(), afterAPause, Any),
            new TypedIntoAList().Typed(Fonts, from, letter.ToString().ToUpperInvariant(), afterAPause, Any));
    }

    [Theory]
    [InlineData('a', true)]
    [InlineData('a', false)]
    [InlineData('c', true)]
    [InlineData('c', false)]
    [InlineData('g', true)]
    [InlineData('g', false)]
    [InlineData('t', true)]
    [InlineData('t', false)]
    public void A_letter_pressed_over_and_over_visits_every_name_under_it_in_order_and_comes_round(char letter, bool slowly)
    {
        int[] under = [.. Enumerable.Range(0, Fonts.Length).Where(row => char.ToLowerInvariant(Fonts[row][0]) == letter)];
        TypedIntoAList typed = new();
        List<int> visited = [];
        int at = -1;

        // Three times round, at the pace of somebody looking or of somebody drumming.
        for (int press = 0; press < under.Length * 3; press++)
        {
            at = typed.Typed(Fonts, at, letter.ToString(), slowly, Any);
            visited.Add(at);
        }

        int[] thrice = [.. under, .. under, .. under];

        Assert.Equal(thrice, visited);
    }

    [Fact]
    public void Seventy_slow_presses_of_C_never_stay_on_one_font()
    {
        // What was measured in 2.0.7: seventy presses, Calibri seventy times.
        TypedIntoAList typed = new();
        int at = -1;

        for (int press = 0; press < 70; press++)
        {
            int next = typed.Typed(Fonts, at, "c", true, Any);

            Assert.NotEqual(at, next);
            Assert.StartsWith("c", Fonts[next], StringComparison.OrdinalIgnoreCase);
            at = next;
        }
    }

    [Fact]
    public void A_letter_with_one_name_under_it_stays_on_that_name()
    {
        TypedIntoAList typed = new();

        Assert.Equal(8, typed.Typed(Fonts, -1, "g", true, Any));
        Assert.Equal(8, typed.Typed(Fonts, 8, "g", true, Any));
        Assert.Equal(8, typed.Typed(Fonts, 8, "g", false, Any));
    }

    [Fact]
    public void The_same_letter_twice_is_the_next_name_even_where_a_name_begins_with_it_twice()
    {
        // A letter doubled goes on, as it does everywhere else in Windows.
        string[] names = ["Aardvark", "Abacus", "Zed"];
        TypedIntoAList typed = new();

        Assert.Equal(0, typed.Typed(names, -1, "a", true, Any));
        Assert.Equal(1, typed.Typed(names, 0, "a", false, Any));
        Assert.Equal(0, typed.Typed(names, 1, "a", false, Any));
    }

    // ------------------------------------------------- a name typed out

    public static TheoryData<int> EveryName() => [.. Enumerable.Range(0, Fonts.Length)];

    [Theory]
    [MemberData(nameof(EveryName))]
    public void A_name_typed_out_without_a_pause_comes_to_the_first_row_called_that(int row)
    {
        string name = Fonts[row];
        int first = Array.FindIndex(Fonts, each => each.StartsWith(name, StringComparison.OrdinalIgnoreCase));
        TypedIntoAList typed = new();
        int at = -1;

        for (int letter = 0; letter < name.Length; letter++)
        {
            at = typed.Typed(Fonts, at, name[letter].ToString(), letter == 0, Any);

            // Never off the names that begin with what has been typed so far.
            Assert.StartsWith(name[..(letter + 1)], Fonts[at], StringComparison.OrdinalIgnoreCase);
        }

        Assert.Equal(first, at);
    }

    [Theory]
    [MemberData(nameof(EveryName))]
    public void A_name_typed_out_in_capitals_comes_to_the_same_row(int row)
    {
        string name = Fonts[row].ToUpperInvariant();
        int first = Array.FindIndex(Fonts, each => each.StartsWith(name, StringComparison.OrdinalIgnoreCase));
        TypedIntoAList typed = new();
        int at = -1;

        for (int letter = 0; letter < name.Length; letter++)
        {
            at = typed.Typed(Fonts, at, name[letter].ToString(), letter == 0, Any);
        }

        Assert.Equal(first, at);
    }

    [Theory]
    [MemberData(nameof(EveryName))]
    public void A_name_typed_out_from_the_last_row_comes_to_the_same_row(int row)
    {
        string name = Fonts[row];
        int first = Array.FindIndex(Fonts, each => each.StartsWith(name, StringComparison.OrdinalIgnoreCase));
        TypedIntoAList typed = new();
        int at = Fonts.Length - 1;

        for (int letter = 0; letter < name.Length; letter++)
        {
            at = typed.Typed(Fonts, at, name[letter].ToString(), letter == 0, Any);
        }

        Assert.Equal(first, at);
    }

    [Theory]
    [InlineData("co", 5)]
    [InlineData("com", 6)]
    [InlineData("con", 7)]
    [InlineData("cal", 2)]
    [InlineData("calibri b", 3)]
    [InlineData("can", 4)]
    [InlineData("ar", 1)]
    [InlineData("al", 0)]
    [InlineData("ge", 8)]
    [InlineData("ta", 9)]
    [InlineData("comic sans", 6)]
    public void Letters_arriving_together_are_the_beginning_of_one_name(string together, int row)
    {
        // As a keyboard that writes several at once does.
        Assert.Equal(row, new TypedIntoAList().Typed(Fonts, -1, together, true, Any));
    }

    [Fact]
    public void A_space_is_a_letter_of_the_name()
    {
        TypedIntoAList typed = new();
        int at = -1;

        foreach (char letter in "comic s")
        {
            at = typed.Typed(Fonts, at, letter.ToString(), at == -1, Any);
        }

        Assert.Equal(6, at);
    }

    [Fact]
    public void A_name_that_begins_with_a_figure_answers_to_the_figure()
    {
        string[] names = ["8514oem", "Arial", "8-Bit Wonder"];
        TypedIntoAList typed = new();

        Assert.Equal(0, typed.Typed(names, -1, "8", true, Any));
        Assert.Equal(2, typed.Typed(names, 0, "8", true, Any));
        Assert.Equal(2, typed.Typed(names, 2, "-", false, Any));
    }

    // ------------------------------------------------- pauses

    [Fact]
    public void A_pause_in_the_middle_of_a_name_begins_again_with_the_next_letter()
    {
        TypedIntoAList typed = new();

        Assert.Equal(2, typed.Typed(Fonts, -1, "c", true, Any));

        // O alone, and nothing is under O.
        Assert.Equal(-1, typed.Typed(Fonts, 2, "o", true, Any));

        // Then C at once: "oc" is nothing, so C begins again and goes on from where it is.
        Assert.Equal(3, typed.Typed(Fonts, 2, "c", false, Any));
    }

    [Fact]
    public void After_a_pause_the_same_letters_find_the_same_name_again()
    {
        TypedIntoAList typed = new();

        Assert.Equal(2, typed.Typed(Fonts, -1, "c", true, Any));
        Assert.Equal(5, typed.Typed(Fonts, 2, "o", false, Any));
        Assert.Equal(7, typed.Typed(Fonts, 5, "n", false, Any));

        // And once more from Consolas after a pause: C goes round to Calibri.
        Assert.Equal(2, typed.Typed(Fonts, 7, "c", true, Any));
        Assert.Equal(5, typed.Typed(Fonts, 2, "o", false, Any));
        Assert.Equal(7, typed.Typed(Fonts, 5, "n", false, Any));
    }

    [Fact]
    public void Two_lists_do_not_share_what_was_typed()
    {
        TypedIntoAList one = new();
        TypedIntoAList other = new();

        Assert.Equal(2, one.Typed(Fonts, -1, "c", true, Any));

        // "o" in the other list is O alone, not "co".
        Assert.Equal(-1, other.Typed(Fonts, 2, "o", false, Any));
    }

    [Fact]
    public void Letters_that_stop_being_a_name_fall_back_to_the_last_letter()
    {
        TypedIntoAList typed = new();

        Assert.Equal(2, typed.Typed(Fonts, -1, "c", true, Any));
        Assert.Equal(2, typed.Typed(Fonts, 2, "a", false, Any));

        // "cat" is nothing, T is Tahoma.
        Assert.Equal(9, typed.Typed(Fonts, 2, "t", false, Any));

        // And "ta" is still Tahoma.
        Assert.Equal(9, typed.Typed(Fonts, 9, "a", false, Any));
    }

    // ------------------------------------------------- rows that are not taken

    public static TheoryData<int, int> EveryRowUnderCNotTakenFromEveryRow()
    {
        TheoryData<int, int> rows = [];

        foreach (int refused in new[] { 2, 3, 4, 5, 6, 7 })
        {
            for (int from = -1; from < Fonts.Length; from++)
            {
                rows.Add(refused, from);
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(EveryRowUnderCNotTakenFromEveryRow))]
    public void C_steps_over_whichever_font_is_not_taken_from_wherever_it_is(int refused, int from)
    {
        int[] under = [2, 3, 4, 5, 6, 7];
        int[] left = [.. under.Where(row => row != refused)];
        int expected = left.Where(row => row > from).DefaultIfEmpty(left[0]).First();

        Assert.Equal(expected, new TypedIntoAList().Typed(Fonts, from, "c", true, row => row != refused));
    }

    [Fact]
    public void A_name_typed_out_that_is_not_taken_goes_to_the_next_called_so_or_nowhere()
    {
        // "cal" with Calibri refused is Calibri Bold.
        Assert.Equal(3, new TypedIntoAList().Typed(Fonts, -1, "cal", true, row => row != 2));

        // "cod" with codicon refused is nothing by that name.
        Assert.Equal(-1, new TypedIntoAList().Typed(Fonts, -1, "cod", true, row => row != 5));
    }

    [Fact]
    public void Only_rows_of_the_list_are_ever_asked_for()
    {
        List<int> asked = [];
        TypedIntoAList typed = new();

        foreach (int from in new[] { -1, 0, 9, 5 })
        {
            foreach (string key in new[] { "c", "z", "co", "t", "a", "q" })
            {
                typed.Typed(Fonts, from, key, false, row =>
                {
                    asked.Add(row);
                    return false;
                });
            }
        }

        Assert.NotEmpty(asked);
        Assert.All(asked, row => Assert.InRange(row, 0, Fonts.Length - 1));
    }

    [Fact]
    public void A_row_past_the_end_of_the_list_is_not_a_reason_to_fall_over()
    {
        // A list that got shorter while a row far down it was chosen.
        Assert.Equal(2, new TypedIntoAList().Typed(Fonts, 400, "c", true, Any));
        Assert.Equal(5, new TypedIntoAList().Typed(Fonts, 400, "co", true, Any));
        Assert.Equal(2, new TypedIntoAList().Typed(Fonts, -400, "c", true, Any));
    }

    [Fact]
    public void A_list_of_one_name_answers_to_its_letter_and_to_no_other()
    {
        string[] one = ["Arial"];

        Assert.Equal(0, new TypedIntoAList().Typed(one, -1, "a", true, Any));
        Assert.Equal(0, new TypedIntoAList().Typed(one, 0, "a", true, Any));
        Assert.Equal(0, new TypedIntoAList().Typed(one, 0, "ar", true, Any));
        Assert.Equal(-1, new TypedIntoAList().Typed(one, 0, "b", true, Any));
        Assert.Equal(-1, new TypedIntoAList().Typed(one, 0, "a", true, _ => false));
    }

    // ------------------------------------------------- the arrows

    public static TheoryData<int, int, int> EveryArrowPastEveryRowsNotTaken()
    {
        TheoryData<int, int, int> rows = [];

        for (int refused = 0; refused < 32; refused++)
        {
            for (int from = -1; from < 5; from++)
            {
                rows.Add(refused, from, 1);
                rows.Add(refused, from, -1);
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(EveryArrowPastEveryRowsNotTaken))]
    public void An_arrow_comes_to_the_nearest_row_that_way_that_is_taken_or_stays(int refused, int from, int by)
    {
        // Five rows, and which of them are refused is the bits of a number.
        bool Taken(int row) => (refused & (1 << row)) == 0;

        IEnumerable<int> thatWay = by > 0
            ? Enumerable.Range(0, 5).Where(row => row > from)
            : Enumerable.Range(0, 5).Where(row => row < from).Reverse();

        int expected = thatWay.Where(Taken).DefaultIfEmpty(from).First();

        Assert.Equal(expected, TypedIntoAList.Stepped(5, from, by, Taken));
    }

    [Fact]
    public void An_arrow_in_a_list_of_nothing_stays()
    {
        Assert.Equal(-1, TypedIntoAList.Stepped(0, -1, 1, Any));
        Assert.Equal(-1, TypedIntoAList.Stepped(0, -1, -1, Any));
    }

    [Fact]
    public void An_arrow_that_goes_no_way_stays_and_asks_for_nothing()
    {
        int asked = 0;

        Assert.Equal(3, TypedIntoAList.Stepped(5, 3, 0, _ =>
        {
            asked++;
            return false;
        }));
        Assert.Equal(0, asked);
    }

    [Fact]
    public void An_arrow_asks_only_for_rows_of_the_list_and_each_once()
    {
        List<int> asked = [];

        Assert.Equal(1, TypedIntoAList.Stepped(6, 1, 1, row =>
        {
            asked.Add(row);
            return false;
        }));
        Assert.Equal([2, 3, 4, 5], asked);

        asked.Clear();

        Assert.Equal(4, TypedIntoAList.Stepped(6, 4, -1, row =>
        {
            asked.Add(row);
            return false;
        }));
        Assert.Equal([3, 2, 1, 0], asked);
    }

    [Fact]
    public void A_page_at_a_time_steps_by_that_many_and_stops_inside_the_list()
    {
        Assert.Equal(7, TypedIntoAList.Stepped(10, 2, 5, Any));
        Assert.Equal(7, TypedIntoAList.Stepped(10, 7, 5, Any));
        Assert.Equal(1, TypedIntoAList.Stepped(10, 6, -5, Any));
        Assert.Equal(1, TypedIntoAList.Stepped(10, 1, -5, Any));
    }
}
