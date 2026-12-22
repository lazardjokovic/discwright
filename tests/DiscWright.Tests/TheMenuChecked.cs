using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// The menu checked while it is arranged. xniwo, discwright#98, 8 December
/// 2026: "a potential checklist to ensure the menu works". The owner chose
/// what it checks: that Install and Play can be reached, that Exit can, that
/// nothing runs off the menu, and that nothing sits on anything else.
/// </summary>
/// <remarks>
/// The rules run under cscript, over sweeps of boxes and every edge. What
/// measures the parts on the page is held by its text, since nothing here
/// has a page. That a default menu passes on both screens, and that each
/// thing it checks is found when it is so, was driven in the real mshta on
/// the test machine.
/// </remarks>
public sealed class TheMenuChecked : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwchecked_" + Guid.NewGuid().ToString("N")[..8]);

    public TheMenuChecked()
    {
        Directory.CreateDirectory(_folder);

        foreach (string each in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(TheMenusFiles.AsBuilt(each), Path.Combine(_folder, each));
        }
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private static string Editor => File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

    private static string Box(int left, int top, int wide, int high) =>
        string.Create(CultureInfo.InvariantCulture, $"{{ left: {left}, top: {top}, width: {wide}, height: {high} }}");

    // ------------------------------------------------- what sits on what

    [Fact]
    public void Two_parts_edge_to_edge_are_not_on_each_other_on_any_side()
    {
        string a = Box(100, 100, 50, 40);

        foreach (string b in new[] { Box(150, 100, 30, 40), Box(70, 100, 30, 40), Box(100, 140, 50, 20), Box(100, 80, 50, 20), Box(150, 140, 9, 9) })
        {
            Assert.Equal("[]", Ask($"shown(whatSitsOnWhat([{{ name: 'a', box: {a} }}, {{ name: 'b', box: {b} }}]))"));
        }
    }

    [Fact]
    public void Two_parts_are_on_each_other_only_when_they_cover_more_than_two_pixels_both_ways()
    {
        // Every overlap from none to five pixels across and down, with the
        // second box coming in from every side, asked in one run.
        string said = Ask(
            "(function () { var out = [], w, h, side, a = { left: 300, top: 200, width: 60, height: 50 }, b;"
                + " for (side = 0; side < 4; side++) { for (w = 0; w <= 5; w++) { for (h = 0; h <= 5; h++) {"
                + " b = side === 0 ? { left: 360 - w, top: 250 - h, width: 40, height: 30 } : side === 1 ? { left: 260 + w, top: 250 - h, width: 40, height: 30 }"
                + " : side === 2 ? { left: 360 - w, top: 170 + h, width: 40, height: 30 } : { left: 260 + w, top: 170 + h, width: 40, height: 30 };"
                + " out.push(whatSitsOnWhat([{ name: 'a', box: a }, { name: 'b', box: b }]).length); } } } return out.join(''); }())");

        StringBuilder expected = new();

        for (int side = 0; side < 4; side++)
        {
            for (int w = 0; w <= 5; w++)
            {
                for (int h = 0; h <= 5; h++)
                {
                    expected.Append(w > 2 && h > 2 ? '1' : '0');
                }
            }
        }

        Assert.Equal(expected.ToString(), said);
    }

    [Fact]
    public void A_part_inside_another_is_on_it_and_so_is_one_across_it()
    {
        Assert.Equal("[{one:a,other:b}]", Ask($"shown(whatSitsOnWhat([{{ name: 'a', box: {Box(100, 100, 300, 200)} }}, {{ name: 'b', box: {Box(150, 150, 10, 10)} }}]))"));
        Assert.Equal("[{one:a,other:b}]", Ask($"shown(whatSitsOnWhat([{{ name: 'a', box: {Box(100, 100, 300, 20)} }}, {{ name: 'b', box: {Box(200, 50, 20, 200)} }}]))"));
    }

    [Fact]
    public void Every_pair_is_said_once_in_the_order_the_parts_come_and_a_part_not_shown_is_left_out()
    {
        Assert.Equal(
            "[{one:a,other:b},{one:a,other:d},{one:b,other:d}]",
            Ask($"shown(whatSitsOnWhat([{{ name: 'a', box: {Box(0, 0, 100, 100)} }}, {{ name: 'b', box: {Box(50, 50, 100, 100)} }},"
                + $" {{ name: 'c', box: null }}, {{ name: 'd', box: {Box(60, 60, 10, 10)} }}, {{ name: 'e', box: {Box(500, 400, 10, 10)} }}]))"));
        Assert.Equal("[]", Ask("shown(whatSitsOnWhat([]))"));
        Assert.Equal("[]", Ask("shown(whatSitsOnWhat(null))"));
    }

    // ---------------------------------------------- what runs off the menu

    [Theory]
    [InlineData(-3, 100, 50, 40, "left")]
    [InlineData(100, -3, 50, 40, "top")]
    [InlineData(713, 100, 50, 40, "right")]
    [InlineData(100, 443, 50, 40, "bottom")]
    [InlineData(-3, -3, 50, 40, "left")]
    [InlineData(713, 443, 50, 40, "right")]
    [InlineData(-10, 100, 900, 40, "left")]
    [InlineData(100, -50, 40, 900, "top")]
    public void A_part_more_than_two_pixels_past_an_edge_runs_off_it_and_the_first_edge_is_said(int left, int top, int wide, int high, string edge)
    {
        Assert.Equal($"[{{name:a,edge:{edge}}}]", Ask($"shown(whatRunsOffTheMenu([{{ name: 'a', box: {Box(left, top, wide, high)} }}], null))"));
    }

    [Theory]
    [InlineData(-2, 100, 50, 40)]
    [InlineData(100, -2, 50, 40)]
    [InlineData(712, 100, 50, 40)]
    [InlineData(100, 442, 50, 40)]
    [InlineData(0, 0, 760, 480)]
    [InlineData(-2, -2, 764, 484)]
    public void A_part_on_the_menu_or_two_pixels_past_it_does_not(int left, int top, int wide, int high)
    {
        Assert.Equal("[]", Ask($"shown(whatRunsOffTheMenu([{{ name: 'a', box: {Box(left, top, wide, high)} }}], null))"));
    }

    [Fact]
    public void Every_part_off_the_menu_is_said_in_order_and_one_not_shown_is_left_out()
    {
        Assert.Equal(
            "[{name:a,edge:right},{name:c,edge:bottom}]",
            Ask($"shown(whatRunsOffTheMenu([{{ name: 'a', box: {Box(740, 0, 40, 40)} }}, {{ name: 'b', box: null }}, {{ name: 'c', box: {Box(0, 470, 40, 40)} }},"
                + $" {{ name: 'd', box: {Box(10, 10, 40, 40)} }}], null))"));
    }

    // A shape that cuts away the left 100 pixels of the menu and a square at
    // its top right, as whatIsOutside would give it.
    private const string AShape =
        "(function () { var o = [], x, y; for (y = 0; y < 480; y++) { for (x = 0; x < 760; x++) { o.push(x < 100 || (x >= 700 && y < 60) ? 1 : 0); } } return o; }())";

    [Theory]
    [InlineData(100, 100, 50, 40, "")]
    [InlineData(98, 100, 50, 40, "")]
    [InlineData(97, 100, 50, 40, "shape")]
    [InlineData(0, 0, 50, 40, "shape")]
    [InlineData(600, 0, 102, 40, "")]
    [InlineData(600, 0, 103, 40, "shape")]
    [InlineData(700, 58, 50, 40, "")]
    [InlineData(700, 57, 50, 40, "shape")]
    [InlineData(300, 200, 100, 100, "")]
    public void In_a_window_of_its_borders_shape_a_part_in_what_is_cut_away_is_said_a_pixel_or_two_in(int left, int top, int wide, int high, string cut)
    {
        string said = Ask($"shown(whatRunsOffTheMenu([{{ name: 'a', box: {Box(left, top, wide, high)} }}], {AShape}))");

        Assert.Equal(cut.Length == 0 ? "[]" : "[{name:a,edge:shape}]", said);
    }

    [Fact]
    public void An_edge_is_said_before_the_shape_and_a_window_of_the_menus_own_shape_cuts_nothing()
    {
        Assert.Equal("[{name:a,edge:left}]", Ask($"shown(whatRunsOffTheMenu([{{ name: 'a', box: {Box(-10, 100, 50, 40)} }}], {AShape}))"));
        Assert.Equal("[]", Ask($"shown(whatRunsOffTheMenu([{{ name: 'a', box: {Box(0, 0, 50, 40)} }}], null))"));
    }

    [Fact]
    public void What_is_cut_away_is_counted_inside_the_box_less_two_pixels_all_round()
    {
        Assert.Equal("0", Ask($"howMuchIsCutAway({Box(100, 100, 50, 40)}, {AShape})"));

        // 97 to 147 across, so 99 to 145 counted, and 99 is cut: one column
        // of 36 rows, 102 to 138.
        Assert.Equal("36", Ask($"howMuchIsCutAway({Box(97, 100, 50, 40)}, {AShape})"));
        // 0 to 52 across and 0 to 40 down, so 2 to 50 and 2 to 38 counted,
        // all of it cut: 48 by 36.
        Assert.Equal("1728", Ask($"howMuchIsCutAway({Box(0, 0, 52, 40)}, {AShape})"));
    }

    // ------------------------------------------------------- what it says

    private const string Nothing = "{ on: [], off: [], exitOn: [], exitOff: [] }";

    // The disc's own words as the page gives them, here for a disc of four
    // installers.
    private const string Installers =
        "{ part: function (p) { return p === 'list' ? 'the list' : p === 'heading' ? 'the heading' : p === 'corner' ? 'the small buttons' : p === 'exit' ? 'Exit' : p; },"
        + " game: function (i) { return ['Ashes', 'Lanternhold and the Winter of Seven Bells', 'Copper', 'Harbour Tales'][i]; },"
        + " list: 'Install and Play', lists: 'Install and Play' }";

    private static string Found(string chooser, params string[] games) => "{ chooser: " + chooser + ", games: [" + string.Join(", ", games) + "] }";

    private static string Screen(string on = "", string off = "", string exitOn = "", string exitOff = "") =>
        "{ on: [" + on + "], off: [" + off + "], exitOn: [" + exitOn + "], exitOff: [" + exitOff + "] }";

    private string Says(string found, string showing = "'chooser'", string say = Installers) => Ask(
        "(function () { var lines = whatTheChecksSay(" + found + ", " + showing + ", " + say + "), out = [], at;"
            + " for (at = 0; at < lines.length; at++) { out.push((lines[at].ok ? 'ok ' : 'no ') + lines[at].words + (lines[at].ok ? '' : ' [' + lines[at].screen + ' ' + lines[at].part + ']')); }"
            + " return out.join('|'); }())");

    [Theory]
    [InlineData("chooser", "'chooser'")]
    [InlineData("chooser", "1")]
    [InlineData("chooser", "2")]
    [InlineData("null", "0")]
    public void With_nothing_found_there_are_four_lines_and_all_are_ticked(string chooser, string showing)
    {
        string found = chooser == "null" ? Found("null", Nothing) : Found(Nothing, Nothing, Nothing, Nothing);

        Assert.Equal(
            "ok Install and Play can be reached.|ok Exit can be reached.|ok Nothing runs off the menu.|ok No part is on another.",
            Says(found, showing));
    }

    [Fact]
    public void The_first_line_calls_a_games_own_buttons_what_the_disc_calls_them()
    {
        string others = Installers.Replace("list: 'Install and Play', lists: 'Install and Play'", "list: 'The game\\'s own buttons', lists: 'Every game\\'s own buttons'", StringComparison.Ordinal);

        Assert.StartsWith("ok Every game's own buttons can be reached.|", Says(Found(Nothing, Nothing, Nothing), "0", others), StringComparison.Ordinal);
        Assert.StartsWith(
            "no The game's own buttons run off the bottom edge. On the screen for Lanternhold and the Winter of Seven Bells. [1 list]|",
            Says(Found(Nothing, Nothing, Screen(off: "{ name: 'list', edge: 'bottom' }")), "0", others),
            StringComparison.Ordinal);
    }

    [Fact]
    public void On_a_games_screen_the_list_is_its_own_buttons_and_on_the_main_menu_the_list_of_games()
    {
        string onTheMainMenu = Found(Screen(on: "{ one: 'heading', other: 'list' }"), Nothing, Nothing, Nothing);

        Assert.StartsWith("no The list of games overlaps the heading. [chooser list]|", Says(onTheMainMenu), StringComparison.Ordinal);
        Assert.StartsWith("no The list of games overlaps the heading. On the main menu. [chooser list]|", Says(onTheMainMenu, "0"), StringComparison.Ordinal);
        Assert.StartsWith(
            "no The list of games runs off the bottom edge. [chooser list]|",
            Says(Found(Screen(off: "{ name: 'list', edge: 'bottom' }"), Nothing)),
            StringComparison.Ordinal);

        string onTheThird = Found(Nothing, Nothing, Nothing, Screen(on: "{ one: 'heading', other: 'list' }"));

        Assert.StartsWith("no Install and Play overlap the heading. On the screen for Copper. [2 list]|", Says(onTheThird), StringComparison.Ordinal);
        Assert.StartsWith("no Install and Play overlap the heading. On the screen for Copper. [2 list]|", Says(onTheThird, "0"), StringComparison.Ordinal);
        Assert.StartsWith("no Install and Play overlap the heading. [2 list]|", Says(onTheThird, "2"), StringComparison.Ordinal);

        // As the second of two, the list is said where it is found first.
        Assert.StartsWith("no Install and Play overlap the heading. [2 list]|", Says(Found(Nothing, Nothing, Nothing, Screen(on: "{ one: 'list', other: 'heading' }")), "2"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_list_of_games_and_a_games_own_buttons_are_not_the_same_problem_but_the_line_for_everything_off_says_the_list_once()
    {
        string both = Found(Screen(off: "{ name: 'list', edge: 'bottom' }"), Screen(off: "{ name: 'list', edge: 'bottom' }"));

        Assert.Equal(
            ["no The list of games runs off the bottom edge. [chooser list]", "ok Exit can be reached.", "no Off the bottom edge: the list. [chooser list]", "ok No part is on another."],
            Says(both).Split('|'));
        Assert.Equal(
            ["no Install and Play run off the bottom edge. [0 list]", "ok Exit can be reached.", "no Off the bottom edge: the list. [0 list]", "ok No part is on another."],
            Says(both, "0").Split('|'));
    }

    [Theory]
    [InlineData("right", "no Install and Play run off the right edge. [0 list]", "no Off the right edge: the list. [0 list]")]
    [InlineData("bottom", "no Install and Play run off the bottom edge. [0 list]", "no Off the bottom edge: the list. [0 list]")]
    [InlineData("left", "no Install and Play run off the left edge. [0 list]", "no Off the left edge: the list. [0 list]")]
    [InlineData("top", "no Install and Play run off the top edge. [0 list]", "no Off the top edge: the list. [0 list]")]
    [InlineData("shape", "no Install and Play are cut away by the border's shape. [0 list]", "no Cut away by the border's shape: the list. [0 list]")]
    public void Install_and_Play_off_the_menu_say_how_and_so_does_the_line_for_everything_off_it(string edge, string first, string third)
    {
        string[] lines = Says(Found("null", Screen(off: "{ name: 'list', edge: '" + edge + "' }")), "0").Split('|');

        Assert.Equal([first, "ok Exit can be reached.", third, "ok No part is on another."], lines);
    }

    [Theory]
    [InlineData("{ one: 'exit', other: 'corner' }", "", "no Exit overlaps the small buttons. [0 exit]")]
    [InlineData("", "{ name: 'exit', edge: 'top' }", "no Exit runs off the top edge. [0 exit]")]
    [InlineData("", "{ name: 'exit', edge: 'shape' }", "no Exit is cut away by the border's shape. [0 exit]")]
    [InlineData("{ one: 'heading', other: 'list' }", "", "ok Exit can be reached.")]
    [InlineData("{ one: 'exit', other: 'corner' }, { one: 'exit', other: 'heading' }", "", "no Exit overlaps the small buttons. [0 exit]")]
    [InlineData("{ one: 'exit', other: 'corner' }", "{ name: 'exit', edge: 'top' }", "no Exit runs off the top edge. [0 exit]")]
    public void Exit_says_how_it_runs_off_or_else_what_it_overlaps_and_only_its_own_pairs_count(string exitOn, string exitOff, string line)
    {
        Assert.Equal(line, Says(Found("null", Screen(exitOn: exitOn, exitOff: exitOff)), "0").Split('|')[1]);
    }

    [Fact]
    public void Every_screen_is_looked_at_the_one_showing_first_then_the_main_menu_then_the_games_in_order()
    {
        string found = Found(
            Screen(exitOn: "{ one: 'exit', other: 'heading' }"),
            Screen(exitOn: "{ one: 'exit', other: 'corner' }"),
            Nothing,
            Screen(exitOn: "{ one: 'exit', other: 'list' }"));

        Assert.Equal("no Exit overlaps the heading. [chooser exit]", Says(found, "'chooser'").Split('|')[1]);
        Assert.Equal("no Exit overlaps the small buttons. [0 exit]", Says(found, "0").Split('|')[1]);
        Assert.Equal("no Exit overlaps the heading. On the main menu. [chooser exit]", Says(found, "1").Split('|')[1]);
        Assert.Equal("no Exit overlaps the list. [2 exit]", Says(found, "2").Split('|')[1]);

        string onlyOnGames = Found(Nothing, Nothing, Screen(exitOn: "{ one: 'exit', other: 'corner' }"), Nothing, Screen(exitOn: "{ one: 'exit', other: 'list' }"));

        Assert.Equal("no Exit overlaps the small buttons. On the screen for Lanternhold and the Winter of Seven Bells. [1 exit]", Says(onlyOnGames).Split('|')[1]);
        Assert.Equal("no Exit overlaps the small buttons. On the screen for Lanternhold and the Winter of Seven Bells. [1 exit]", Says(onlyOnGames, "2").Split('|')[1]);
        Assert.Equal("no Exit overlaps the list. [3 exit]", Says(onlyOnGames, "3").Split('|')[1]);
    }

    [Fact]
    public void The_discs_message_lying_over_a_part_or_off_the_menu_is_said_by_name()
    {
        // xniwo, 12 December 2026: the check's result lay over a button, and
        // nothing had said it would.
        string found = Found(
            Screen(on: "{ one: 'line', other: 'list' }", off: "{ name: 'line', edge: 'bottom' }"),
            Nothing);

        // Named as the page names its parts, not as these tests do.
        const string AsThePageNamesThem = "{ part: edNameInASentence, game: function (i) { return 'Ashes'; }, list: 'Install and Play', lists: 'Install and Play' }";
        string[] said = Says(found, "'chooser'", AsThePageNamesThem).Split('|');

        Assert.Contains("no Off the bottom edge: the disc's message. [chooser line]", said);
        Assert.Contains("no On each other: the disc's message and the list. [chooser line]", said);
    }

    [Fact]
    public void Each_thing_found_has_a_line_of_its_own_and_the_same_thing_on_several_screens_is_said_once()
    {
        string found = Found(
            Screen(on: "{ one: 'heading', other: 'corner' }", off: "{ name: 'heading', edge: 'right' }"),
            Screen(on: "{ one: 'heading', other: 'corner' }, { one: 'list', other: 'corner' }", off: "{ name: 'heading', edge: 'right' }, { name: 'corner', edge: 'top' }"),
            Screen(on: "{ one: 'list', other: 'corner' }", off: "{ name: 'corner', edge: 'top' }, { name: 'heading', edge: 'bottom' }"));

        Assert.Equal(
            [
                "no Install and Play overlap the small buttons. On the screen for Ashes. [0 list]",
                "ok Exit can be reached.",
                "no Off the right edge: the heading. [chooser heading]",
                "no Off the top edge: the small buttons. On the screen for Ashes. [0 corner]",
                "no Off the bottom edge: the heading. On the screen for Lanternhold and the Winter of Seven Bells. [1 heading]",
                "no On each other: the heading and the small buttons. [chooser heading]",
                "no On each other: the list and the small buttons. On the screen for Ashes. [0 list]"
            ],
            Says(found).Split('|'));

        // Showing the second game, what is on it is said about it.
        Assert.Equal(
            [
                "no Install and Play overlap the small buttons. [1 list]",
                "ok Exit can be reached.",
                "no Off the top edge: the small buttons. [1 corner]",
                "no Off the bottom edge: the heading. [1 heading]",
                "no Off the right edge: the heading. On the main menu. [chooser heading]",
                "no On each other: the list and the small buttons. [1 list]",
                "no On each other: the heading and the small buttons. On the main menu. [chooser heading]"
            ],
            Says(found, "1").Split('|'));
    }

    [Fact]
    public void A_disc_of_one_game_never_says_which_screen()
    {
        string said = Says(
            Found("null", Screen(on: "{ one: 'heading', other: 'corner' }", off: "{ name: 'heading', edge: 'left' }", exitOn: "{ one: 'exit', other: 'corner' }")),
            "0");

        Assert.Equal(
            ["ok Install and Play can be reached.", "no Exit overlaps the small buttons. [0 exit]", "no Off the left edge: the heading. [0 heading]", "no On each other: the heading and the small buttons. [0 heading]"],
            said.Split('|'));
    }

    [Fact]
    public void A_problem_is_added_once_by_what_matters_in_it_and_a_screen_once_by_what_it_is()
    {
        Assert.Equal(
            "[{a:1,b:2,s:x},{a:1,b:3,s:y}]",
            Ask("(function () { var p = []; addAProblemOnce(p, { a: 1, b: 2, s: 'x' }, ['a', 'b']); addAProblemOnce(p, { a: 1, b: 2, s: 'y' }, ['a', 'b']);"
                + " addAProblemOnce(p, { a: 1, b: 3, s: 'y' }, ['a', 'b']); return shown(p); }())"));

        // A screen is "chooser" or a game's number, and the number 0 is not
        // the main menu, nor the text "0".
        Assert.Equal("true false false false true", Ask("[aScreenIn([0, 'chooser'], 0), aScreenIn(['chooser'], 0), aScreenIn([0], '0'), aScreenIn([], 'chooser'), aScreenIn([2, 'chooser'], 'chooser')].join(' ')"));
    }

    // ------------------------------------------------ measured on the page
    //
    // The page's own functions, run under cscript with what draws a screen
    // stood in for by what writes down that it was asked.

    private const string StandIns =
        "SET = null; var said = []; theScreenShowing = function () { return 'game 0'; };"
        + " showChooser = function () { said.push('main menu'); theScreenShowing = function () { return 'chooserScreen'; }; };"
        + " showGame = function (i) { said.push('game ' + i); theScreenShowing = function () { return 'game ' + i; }; };"
        + " wearTheDesign = function () { said.push('worn'); };"
        + " edShowTheSmallButtons = function () {};"
        + " edShowTheLineWhileItIsChosen = function () { said.push('example'); };"
        + " edCheckThisScreen = function () { said.push('measured'); return theScreenShowing(); };";

    // The page's measures, each giving a box named by what it measured.
    private const string Measures =
        " edHeadings = function () { return [{ left: 1, top: 1, width: 1, height: 1 }]; }; theBoxAround = function (b) { return b.length ? { left: 0, top: 0, width: 9, height: b.length } : null; };"
        + " edTheList = function () { return { left: 2, top: 0, width: 1, height: 1 }; }; edActions = function () { return { left: 3, top: 0, width: 1, height: 1 }; };"
        + " edExit = function () { return { left: 4, top: 0, width: 1, height: 1 }; }; edTheLineForTheChecks = function () { return { left: 5, top: 0, width: 1, height: 1 }; }; edCornerButtons = function () { return [1, 2]; }; edWindowButtons = function () { return [1, 2, 3]; };"
        + " el = function (id) { return id; }; edBoxOf = function (id) { return { left: 100, top: 0, width: 1, height: 1, id: id }; };";

    [Theory]
    [InlineData("{}", "", "", "heading:9x1 list:2 actions:3 line:5 corner:9x2 windowButtons:9x3")]
    [InlineData("{ exit: { left: 1, top: 1, width: 1, height: 1 } }", "", "", "heading:9x1 list:2 actions:3 exit:4 line:5 corner:9x2 windowButtons:9x3")]
    [InlineData("{}", "music: 'music/a.mp3',", "sound,close", "heading:9x1 list:2 actions:3 line:5 corner:9x2 windowButtons:9x3 icon.sound:mute icon.close:shut")]
    // Sound on its own on a disc with no music: not on this disc, so not held
    // against anything, though it may be drawn faded while arranging. Close
    // is the window's, on every disc.
    [InlineData("{}", "", "sound,close", "heading:9x1 list:2 actions:3 line:5 corner:9x2 windowButtons:9x3 icon.close:shut")]
    public void The_parts_held_against_each_other_are_those_that_can_be_pressed_or_read(string design, string disc, string apart, string parts)
    {
        Assert.Equal(
            parts,
            Ask("(function () { DISC = { " + disc + " games: [], design: " + design + " };" + Measures
                + " anIconSitsApart = function (d, id) { return ('," + apart + ",').indexOf(',' + ({ mute: 'sound', sums: 'check', discManual: 'manual', discExtras: 'extras', openDisc: 'open', tuck: 'minimise', shut: 'close' })[id] + ',') >= 0; };"
                + " var p = edPartsToCheck(true), out = [], at; for (at = 0; at < p.length; at++) { out.push(p[at].name + ':' + (p[at].box.id || (p[at].box.width === 9 ? '9x' + p[at].box.height : p[at].box.left))); }"
                + " return out.join(' '); }())"));
    }

    [Fact]
    public void At_rest_the_message_is_not_among_the_parts()
    {
        // It is held against the rest only as they stand while it is said:
        // see onlyWhatTheLineIsIn.
        Assert.Equal(
            "heading list actions corner windowButtons",
            Ask("(function () { DISC = { games: [], design: {} };" + Measures
                + " anIconSitsApart = function () { return false; };"
                + " var p = edPartsToCheck(false), out = [], at; for (at = 0; at < p.length; at++) { out.push(p[at].name); } return out.join(' '); }())"));
    }

    [Theory]
    [InlineData("{}", "on:heading,list,actions,corner+line exit:exit,heading,list,corner+exit,line off:heading,list,actions,corner+line exitOff:exit")]
    [InlineData("{ exit: { left: 1, top: 1, width: 1, height: 1 } }", "on:heading,list,actions,exit,corner+line exit:exit,heading,list,actions,corner+exit,line off:heading,list,actions,exit,corner+line exitOff:exit")]
    public void Exit_is_held_against_every_other_part_but_the_box_it_is_in_and_the_border_is_looked_at(string design, string found)
    {
        // Before the plus, the screen at rest. After it, what the message is
        // in while it is said, measured inside that and nowhere else.
        Assert.Equal(
            found + " measured:said",
            Ask("(function () { var saying = false, when = []; DISC = { games: [], design: " + design + " }; arranging.outside = 'cut';"
                + " edPartsToCheck = function (said) { var p = [{ name: 'heading' }, { name: 'list' }, { name: 'actions' }]; if (theDesign().exit) { p.push({ name: 'exit' }); } p.push({ name: 'corner' });"
                + " if (said) { when.push(saying ? 'said' : 'at rest'); p.push({ name: 'line' }); } return p; };"
                + " edWhileTheLineSays = function (words, measure) { var got; saying = true; got = measure(); saying = false; return got; };"
                + " edExit = function () { return 'exit box'; };"
                + " function each(p) { var out = [], at; for (at = 0; at < p.length; at++) { out.push({ name: p[at].name }); } return out; }"
                + " function names(found, from) { var out = [], at; for (at = from; at < found.length; at++) { out.push(found[at].name); } return out; }"
                + " whatSitsOnWhat = each;"
                + " whatRunsOffTheMenu = function (p, outside) { return outside === 'cut' ? each(p) : []; };"
                + " function split(found, rest) { return names(found, 0).slice(0, rest).join(',') + '+' + names(found, rest).join(','); }"
                + " var f = edCheckThisScreen(), parts = theDesign().exit ? 5 : 4, held = theDesign().exit ? 5 : 4;"
                + " return 'on:' + split(f.on, parts) + ' exit:' + split(f.exitOn, held) + ' off:' + split(f.off, parts) + ' exitOff:' + names(f.exitOff, 0).join(',') + ' measured:' + when.join(','); }())"));
    }

    private static string Disc(int games) =>
        "SET = null; DISC = { games: [" + string.Join(", ", Enumerable.Range(0, games).Select(n => "{ name: 'Game " + n + "', runs: ['setup.exe'] }")) + "] };";

    [Theory]
    [InlineData(3, "game 0", 0, "main menu worn measured game 0 worn measured game 1 worn measured game 2 worn measured game 0 worn example", "chooserScreen|game 0,game 1,game 2")]
    [InlineData(3, "game 2", 2, "main menu worn measured game 0 worn measured game 1 worn measured game 2 worn measured game 2 worn example", "chooserScreen|game 0,game 1,game 2")]
    [InlineData(3, "chooserScreen", 1, "main menu worn measured game 0 worn measured game 1 worn measured game 2 worn measured main menu worn example", "chooserScreen|game 0,game 1,game 2")]
    [InlineData(1, "game 0", 0, "game 0 worn measured game 0 worn example", "null|game 0")]
    [InlineData(2, "game 1", 7, "main menu worn measured game 0 worn measured game 1 worn measured game 0 worn example", "chooserScreen|game 0,game 1")]
    public void Every_screen_the_disc_has_is_drawn_worn_and_measured_and_the_one_showing_put_back(int games, string showing, int shown, string steps, string found)
    {
        Assert.Equal(
            steps + " = " + found,
            Ask("(function () { " + Disc(games) + StandIns + " theScreenShowing = function () { return '" + showing + "'; }; arranging.game = " + shown + ";"
                + " var f = edWhatTheChecksFind(); return said.join(' ') + ' = ' + (f.chooser === null ? 'null' : f.chooser) + '|' + f.games.join(','); }())"));
    }

    [Theory]
    [InlineData(3, 0, 0)]
    [InlineData(3, 2, 2)]
    [InlineData(3, 3, 0)]
    [InlineData(3, 9, 0)]
    [InlineData(3, -1, 0)]
    [InlineData(1, 1, 0)]
    public void The_game_shown_is_the_first_until_a_check_shows_another_and_never_one_the_disc_has_not(int games, int asked, int shown)
    {
        Assert.Equal(shown.ToString(CultureInfo.InvariantCulture), Ask("(function () { " + Disc(games) + " arranging.game = " + asked + "; return edTheGameShown(); }())"));
    }

    [Fact]
    public void A_games_screen_drawn_by_the_editor_is_the_game_shown()
    {
        Assert.Equal(
            "game 0 game 2",
            Ask("(function () { " + Disc(3) + StandIns + " edHowWideAButtonIs = function () { return ''; }; edDrawAGamesScreen(); arranging.game = 2; edDrawAGamesScreen(); return said.join(' '); }())"));
        Assert.Contains("    game: 0,", Editor, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("chooserScreen", "chooser", "list", "chose list")]
    [InlineData("game 0", "chooser", "exit", "to chooser chose exit")]
    [InlineData("game 0", "0", "heading", "chose heading")]
    [InlineData("game 0", "2", "list", "to game 2 chose list")]
    [InlineData("game 2", "2", "corner", "chose corner")]
    [InlineData("game 2", "1", "icon.sound", "to game 1 chose icon.sound")]
    [InlineData("chooserScreen", "0", "list", "to game 0 chose list")]
    public void Show_goes_to_the_screen_a_check_is_about_only_when_it_is_not_showing_and_chooses_the_part(string showing, string screen, string part, string done)
    {
        Assert.Equal(
            done,
            Ask("(function () { " + Disc(3) + " var did = []; theScreenShowing = function () { return '" + showing + "'; };"
                + " arranging.game = " + (showing.StartsWith("game", StringComparison.Ordinal) ? showing[5..] : "0") + ";"
                + " edShow = function (which) { did.push('to ' + which + (which === 'game' ? ' ' + edTheGameShown() : '')); };"
                + " edChoose = function (p) { did.push('chose ' + p); }; edShowTheCheck('" + screen + "', '" + part + "'); return did.join(' '); }())"));
    }

    // A timer that only writes down that it was set, and hands back what it
    // would have run, for the test to run when it likes.
    private const string Timers =
        " var due = null; window = { setTimeout: function (f, ms) { due = f; out.push('timer ' + ms); return 7; }, clearTimeout: function (t) { out.push('cleared ' + t); } };";

    [Fact]
    public void Checked_at_once_the_first_time_then_once_the_changes_stop_and_never_under_a_drag()
    {
        string steps = Ask(
            "(function () { " + Disc(1) + " DISC.design = {}; var out = [], times = 0, says = { innerHTML: '' };" + Timers
                + " el = function (id) { return id === 'edChecksSay' ? says : null; }; theScreenShowing = function () { return 'game 0'; };"
                + " edWhatTheChecksFind = function () { times++; out.push('found ' + times);"
                + " return { chooser: null, games: [{ on: [], off: times > 1 ? [{ name: 'list', edge: 'bottom' }] : [], exitOn: [], exitOff: [] }] }; };"
                + " arranging.held = null; arranging.checked = null; arranging.checking = null;"
                + " out.push('|'); edChecks();"
                + " out.push('|'); due(); out.push('said ' + (says.innerHTML.indexOf('&#10007;') > 0));"
                + " out.push('|'); edChecks();"
                + " out.push('|'); DISC.design.list = { left: 10, top: 20, width: 100, height: 100 }; edChecks();"
                + " out.push('|'); edChecks();"
                + " out.push('|'); arranging.held = { part: 'list' }; due();"
                + " out.push('|'); arranging.held = null; due();"
                + " out.push('|'); edChecks();"
                + " out.push('|'); arranging.outside = [0]; arranging.outsideOf = 'border.png'; edChecks();"
                + " return out.join(' '); }())");

        Assert.Equal(
            [
                "",
                "found 1 timer 400",        // at once, and once more in a moment
                "found 2 said true",        // what it says written where it was
                "",                         // nothing changed, nothing done
                "timer 400",                // a change: in a moment
                "cleared 7 timer 400",      // another: the moment starts again
                "timer 400",                // under a drag: put off
                "found 3",                  // let go: looked at
                "",                         // nothing changed
                "timer 400"                 // what the border cuts away changed
            ],
            steps.Split('|').Select(step => step.Trim()).ToArray());
        Assert.Contains("var CHECK_AFTER = 400;", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_line_is_a_tick_or_a_cross_with_its_words_made_plain_and_a_cross_has_a_button_to_go_and_see()
    {
        string html = Ask(
            "(function () { DISC = { games: [{ name: 'Tom & Jerry <Deluxe>', runs: ['a.exe'] }, { name: 'B', runs: ['b.exe'] }] }; SET = null; var out = [];" + Timers
                + " theScreenShowing = function () { return 'chooserScreen'; };"
                + " edWhatTheChecksFind = function () { return { chooser: { on: [], off: [], exitOn: [], exitOff: [] },"
                + " games: [{ on: [], off: [{ name: 'list', edge: 'bottom' }], exitOn: [], exitOff: [] }, { on: [], off: [], exitOn: [], exitOff: [] }] }; };"
                + " arranging.held = null; arranging.checked = null; return edChecks(); }())");

        Assert.StartsWith("<h3>Before it goes on a disc</h3><div id=\"edChecksSay\"><div class=\"edNote edCheck\">", html, StringComparison.Ordinal);
        Assert.EndsWith("</div></div>", html, StringComparison.Ordinal);
        Assert.Contains(
            "<div class=\"edNote edCheck\"><b class=\"no\">&#10007;</b> Install and Play run off the bottom edge. On the screen for Tom &amp; Jerry &lt;Deluxe&gt;."
                + " <a class=\"edB\" href=\"#\" onclick=\"edShowTheCheck('0', 'list'); return false;\">Show</a></div>",
            html,
            StringComparison.Ordinal);
        Assert.Contains("<div class=\"edNote edCheck\"><b class=\"ok\">&#10003;</b> Exit can be reached.</div>", html, StringComparison.Ordinal);
        Assert.Contains("<div class=\"edNote edCheck\"><b class=\"ok\">&#10003;</b> No part is on another.</div>", html, StringComparison.Ordinal);
        Assert.Equal(4, html.Split("edNote edCheck").Length - 1);
        Assert.Equal(2, html.Split("edShowTheCheck(").Length - 1);
        Assert.DoesNotContain("<Deluxe>", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("['a.exe']|['b.exe']", "null", "Install and Play|Install and Play|G1")]
    [InlineData("['a.exe']", "null", "Install and Play|Install and Play|G0")]
    // A folder of files is installed and played like any other game.
    [InlineData("['a.exe']|[]", "null", "Install and Play|Install and Play|G1")]
    [InlineData("[]|['a.exe']", "null", "Install and Play|Install and Play|G1")]
    [InlineData("[]", "null", "Install and Play|Install and Play|G0")]
    [InlineData("['a.exe']|['b.exe']", "{}", "The game's own buttons|Every game's own buttons|G1")]
    public void A_games_own_buttons_are_called_Install_and_Play_only_on_a_disc_whose_every_game_is_installed(string runs, string set, string words)
    {
        string games = string.Join(", ", runs.Split('|').Select((r, n) => "{ name: 'G" + n + "', runs: " + r + ", plays: 'g.exe' }"));

        Assert.Equal(
            words,
            Ask("(function () { DISC = { games: [" + games + "] }; SET = " + set + "; var w = edTheChecksWords(); return w.list + '|' + w.lists + '|' + w.game(DISC.games.length - 1); }())"));
    }

    [Theory]
    [InlineData("{ name: 'G0', runs: [], plays: '' }", "The game's own buttons|The game's own buttons")]
    [InlineData("{ name: 'G0', runs: [] }", "The game's own buttons|The game's own buttons")]
    [InlineData("{ name: 'G0', runs: ['a.exe'], plays: 'g.exe' }, { name: 'G1', runs: [], plays: '' }", "The game's own buttons|Every game's own buttons")]
    // An installer is what starts the installing, whatever plays after.
    [InlineData("{ name: 'G0', runs: ['a.exe'] }", "Install and Play|Install and Play")]
    public void A_folder_of_files_with_no_program_picked_does_not_say_Play_and_the_checks_do_not_call_it_that(string games, string words)
    {
        Assert.Equal(
            words,
            Ask("(function () { DISC = { games: [" + games + "] }; SET = null; var w = edTheChecksWords(); return w.list + '|' + w.lists; }())"));
    }

    [Fact]
    public void The_checks_are_in_the_tools_after_what_arranging_shows_and_before_its_parts()
    {
        string tools = Between(Editor, "function edDrawTools()", "\n}\n");

        AssertInOrder(tools, "html += \"<h3>While arranging</h3>\";", "<label>Grid</label>", "html += edChecks();", "html += \"<h3>Its parts</h3>\";");
    }

    [Fact]
    public void A_cross_is_the_red_the_tools_already_say_a_problem_in()
    {
        Assert.Contains("\".edCheck b.ok { color: #7FD18B; } .edCheck b.no { color: #FF8A7A; }", Editor, StringComparison.Ordinal);
        Assert.Contains("html += \"<div class=\\\"edNote\\\" style=\\\"color: #FF8A7A\\\">\" + arranging.unsaved + \"</div>\";", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void What_a_shaped_border_cuts_away_is_kept_for_the_checks_and_let_go_with_the_border()
    {
        string outside = Between(Editor, "function edDrawTheOutside()", "\n}\n");

        AssertInOrder(outside, "arranging.outsideOf = wants;", "if (arranging.outside) {\n        arranging.outside = null;\n        edDrawTools();\n    }", "if (!wants || !canvas.getContext) {");
        AssertInOrder(outside, "picture.onload = function () {", "if (arranging.outsideOf !== wants) {\n            return;\n        }", "try {");
        AssertInOrder(outside, "edPaintTheOutside(pen, outside);", "arranging.outside = outside;\n            edDrawTools();", "} catch (cannotRead) {");
        Assert.Contains("    outside: null,", Editor, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("heading", "", "the heading")]
    [InlineData("list", "", "the list")]
    [InlineData("corner", "", "the small buttons")]
    [InlineData("windowButtons", "", "Close and minimise")]
    [InlineData("exit", "", "Exit")]
    [InlineData("actions", "", "Manual, Extras, Back and Exit")]
    [InlineData("actions", "exit: { left: 10, top: 10, width: 80, height: 30 }", "Manual, Extras and Back")]
    [InlineData("icon.sound", "", "the sound button")]
    [InlineData("icon.check", "", "the disc check button")]
    [InlineData("icon.manual", "", "the disc's manual button")]
    [InlineData("icon.extras", "", "the disc's extras button")]
    [InlineData("icon.open", "", "the button that opens the disc")]
    [InlineData("icon.minimise", "", "the minimise button")]
    [InlineData("icon.close", "", "the close button")]
    public void A_part_is_named_as_it_goes_in_the_middle_of_a_sentence(string part, string design, string words)
    {
        Assert.Equal(words, Ask("(function () { DISC = { games: [], design: { " + design + " } }; return edNameInASentence('" + part + "'); }())"));
    }

    [Fact]
    public void Every_small_button_has_a_name_in_a_sentence()
    {
        Assert.Equal(
            "7 of 7",
            Ask("(function () { var named = 0, at; DISC = { games: [], design: {} }; for (at = 0; at < ICONS_OF_A_MENU.length; at++) {"
                + " if (/^the /.test(edNameInASentence('icon.' + ICONS_OF_A_MENU[at].name))) { named++; } } return named + ' of ' + ICONS_OF_A_MENU.length; }())"));
    }

    // ------------------------------------------------ a set's install page

    private static string WithInstalls(string found, params string[] installs) =>
        found[..^1] + ", installs: [" + string.Join(", ", installs) + "] }";

    [Fact]
    public void An_install_page_that_runs_off_is_said_by_its_game_and_shows_the_panel()
    {
        string found = WithInstalls(Found(Nothing, Nothing, Nothing), "{ game: 1, off: [{ name: 'installPage', edge: 'bottom' }], on: [] }");

        Assert.Equal(
            "ok Install and Play can be reached.|ok Exit can be reached."
                + "|no Off the bottom edge: the install page of Lanternhold and the Winter of Seven Bells. [1 panel]|ok No part is on another.",
            Says(found, "0"));
    }

    [Fact]
    public void An_install_page_under_a_small_button_is_said_too()
    {
        string found = WithInstalls(Found(Nothing, Nothing, Nothing), "{ game: 0, off: [], on: [{ one: 'installPage', other: 'corner' }] }");

        Assert.Equal(
            "ok Install and Play can be reached.|ok Exit can be reached.|ok Nothing runs off the menu."
                + "|no On each other: the install page of Ashes and the small buttons. [0 panel]",
            Says(found, "'chooser'"));
    }

    [Fact]
    public void Several_install_pages_off_the_same_edge_are_said_once_about_the_first()
    {
        string found = WithInstalls(
            Found(Nothing, Nothing, Nothing, Nothing),
            "{ game: 2, off: [{ name: 'installPage', edge: 'shape' }], on: [] }",
            "{ game: 3, off: [{ name: 'installPage', edge: 'shape' }], on: [] }");

        Assert.Contains("|no Cut away by the border's shape: the install page of Copper. [2 panel]|", Says(found), StringComparison.Ordinal);
        Assert.DoesNotContain("Harbour Tales", Says(found), StringComparison.Ordinal);
    }

    [Fact]
    public void Checks_found_before_there_were_install_pages_say_what_they_said()
    {
        // A disc that is not a set has none, and found without the list at
        // all is the same as an empty one.
        Assert.Equal(
            Says(Found(Nothing, Nothing)),
            Says(WithInstalls(Found(Nothing, Nothing))));
    }

    [Fact]
    public void Every_game_a_set_gathers_has_its_install_page_drawn_and_measured()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));
        string finds = Between(editor, "function edWhatTheChecksFind() {", "\n}");

        // Within the loop over the games, only for one a set gathers, the
        // game shown first so whereItIs is asked about it.
        AssertInOrder(finds, "showGame(at);", "if (SET && whereItIs() === \"gathered\")", "edCheckTheInstallPage()", "install.game = at;", "found.installs.push(install);");

        // Drawn by the menu's own showWhere, measured by every part in it,
        // and put away again so nobody sees it.
        string page = Between(editor, "function edCheckTheInstallPage() {", "\n}");
        AssertInOrder(page, "showWhere();", "el(\"whereScreen\").children", "edBoxOf(kids[at])", "theBoxAround(around)", "el(\"whereScreen\").style.display = \"none\";",
            "el(\"gameScreen\").style.display = \"block\";", "whatRunsOffTheMenu([page], arranging.outside)");

        // And that is the menu's own install page, drawn from those children.
        string menu = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        Assert.Contains("function showWhere() {", menu, StringComparison.Ordinal);
        Assert.Contains("<div id=\"whereScreen\" style=\"display: none\">", menu, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_of_the_checks_is_in_the_menu_or_its_design()
    {
        foreach (string each in new[] { "menu.js", "design.js", "menu.hta.template" })
        {
            string text = File.ReadAllText(TheMenusFiles.AsBuilt(each));

            Assert.DoesNotContain("whatTheChecksSay", text, StringComparison.Ordinal);
            Assert.DoesNotContain("edChecks", text, StringComparison.Ordinal);
            Assert.DoesNotContain("whatSitsOnWhat", text, StringComparison.Ordinal);
            Assert.DoesNotContain("arranging.checked", text, StringComparison.Ordinal);
        }
    }

    // ------------------------------------------- said on the part, in hand

    [Fact]
    public void A_part_on_another_or_off_the_menu_is_in_the_way_and_no_other_is()
    {
        // xniwo, 12 December 2026: the checks said in a list that a part was
        // on another, and nothing said so on the part while it was put there.
        const string Found = "{ on: [{ one: 'heading', other: 'list' }], off: [{ name: 'corner', edge: 'left' }], exitOn: [{ one: 'exit', other: 'actions' }], exitOff: [] }";

        Assert.Equal("true", Ask($"String(isAPartInTheWay('heading', {Found}))"));
        Assert.Equal("true", Ask($"String(isAPartInTheWay('list', {Found}))"));
        Assert.Equal("true", Ask($"String(isAPartInTheWay('corner', {Found}))"));
        Assert.Equal("true", Ask($"String(isAPartInTheWay('exit', {Found}))"));
        Assert.Equal("true", Ask($"String(isAPartInTheWay('actions', {Found}))"));
        Assert.Equal("false", Ask($"String(isAPartInTheWay('windowButtons', {Found}))"));

        // The panel and a picture are what the others sit on.
        Assert.Equal("false", Ask($"String(isAPartInTheWay('panel', {Found}))"));
        Assert.Equal("false", Ask($"String(isAPartInTheWay('picture0', {Found}))"));
    }

    [Fact]
    public void Exit_off_the_menu_is_in_the_way_and_nothing_chosen_or_found_is_not()
    {
        Assert.Equal("true", Ask("String(isAPartInTheWay('exit', { on: [], off: [], exitOn: [], exitOff: [{ name: 'exit', edge: 'bottom' }] }))"));
        Assert.Equal("false", Ask("String(isAPartInTheWay('', { on: [{ one: '', other: 'list' }], off: [] }))"));
        Assert.Equal("false", Ask("String(isAPartInTheWay('list', null))"));
        Assert.Equal("false", Ask("String(isAPartInTheWay('list', {}))"));
    }

    [Fact]
    public void The_box_round_the_part_in_hand_is_measured_each_time_it_is_drawn_and_turns_red()
    {
        string drawn = Between(Editor, "function edDrawChosen() {", "\n}\n");
        string dressed = Between(Editor, "function edDressChosen() {", "\n}\n");
        string lines = Between(Editor, "function edDrawLines(lines, others) {", "\n}\n");

        Assert.Contains("arranging.inTheWay = isAPartInTheWay(arranging.part, edCheckThisScreen());\n    edDressChosen();", drawn, StringComparison.Ordinal);
        Assert.Contains("arranging.linedUp = !!html;\n    edDressChosen();", lines, StringComparison.Ordinal);
        Assert.Contains("el(\"edChosen\").className = (arranging.linedUp ? \"edLinedUp\" : \"\") + (arranging.inTheWay ? (arranging.linedUp ? \" \" : \"\") + \"edInTheWay\" : \"\");", dressed, StringComparison.Ordinal);

        // In the way is written after lined up, so it wins when a part is both.
        AssertInOrder(Editor, "\"#edChosen.edLinedUp { border-color: #FF4AD2; }\"", "\"#edChosen.edInTheWay { border: 2px solid #FF5A4A; background: rgba(255, 90, 74, 0.25); }\"", "\"#edChosen.edInTheWay .edHandle { background: #FF5A4A; }\"");
    }

    // -------------------------------------------------------------- helpers

    private static void AssertInOrder(string text, params string[] each)
    {
        int last = -1;

        foreach (string one in each)
        {
            int at = text.IndexOf(one, last + 1, StringComparison.Ordinal);

            Assert.True(at > last, $"`{one}` is not where it belongs, after what comes before it.");
            last = at;
        }
    }

    private static string Between(string text, string from, string to)
    {
        int start = text.IndexOf(from, StringComparison.Ordinal);

        Assert.True(start >= 0, $"No `{from}`.");

        int end = text.IndexOf(to, start + from.Length, StringComparison.Ordinal);

        Assert.True(end >= 0, $"No `{to}` after `{from}`.");

        return text[start..end];
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n"
                + "    function shown(o) { var k, out = []; if (o === null) { return \"null\"; } if (typeof o !== \"object\") { return String(o); }\n"
                + "      if (o instanceof Array) { for (k = 0; k < o.length; k++) { out.push(shown(o[k])); } return \"[\" + out.join(\",\") + \"]\"; }\n"
                + "      for (k in o) { out.push(k + \":\" + shown(o[k])); } return \"{\" + out.join(\",\") + \"}\"; }\n"
                + "    WScript.Echo(" + expression + ");\n  </script>\n</job>\n",
            new UTF8Encoding(false));

        ProcessStartInfo how = new()
        {
            FileName = "cscript.exe",
            WorkingDirectory = _folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(job);

        using Process? running = Process.Start(how);
        Assert.NotNull(running);

        string output = WaitingForAScript.WhatItSaid(running, 30_000);

        Assert.True(running.ExitCode == 0, $"cscript failed for `{expression}`:\n{output}");

        return output.Trim();
    }
}
