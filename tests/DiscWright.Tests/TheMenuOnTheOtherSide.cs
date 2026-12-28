using System.Diagnostics;
using System.Text;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// "Put the list on the left", on the page a menu is arranged in: the whole
/// arrangement goes to the menu's other side in one press.
/// </summary>
/// <remarks>
/// The owner, 11 December 2026. The window's tick for it says nothing once a
/// panel is arranged, and the only other way was to move every part by hand.
/// </remarks>
public sealed class TheMenuOnTheOtherSide : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwotherside_" + Guid.NewGuid().ToString("N")[..8]);

    public TheMenuOnTheOtherSide()
    {
        Directory.CreateDirectory(_folder);

        foreach (string file in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(TheMenusFiles.AsBuilt(file), Path.Combine(_folder, file));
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
        catch (UnauthorizedAccessException)
        {
        }
    }

    // What the page would say: a panel 240 wide, three small buttons, three
    // buttons in a row on this screen and two on the other. said() is where
    // each part is, from the left, and nothing of a part with no place.
    private const string TheRules = """
        function as(look, close) { return { look: look || null, panelWide: 240, small: 3, inFront: 3, behind: 2, close: close || null }; }
        function pic(left, top, width, height) { return { file: 'a.png', left: left, top: top, width: width, height: height }; }
        function box(left, top, width, height) { return { left: left, top: top, width: width, height: height }; }
        function places(d) { var out = [], n = ['panel', 'heading', 'list', 'listOfAGame', 'bar', 'actions', 'exit', 'line', 'corner'], at;
          for (at = 0; at < n.length; at++) { if (d[n[at]]) { out.push(n[at] + ' ' + d[n[at]].left); } }
          for (at in (d.icons || {})) { if (d.icons[at].left !== undefined) { out.push(at + ' ' + d.icons[at].left); } }
          for (at = 0; d.pictures && at < d.pictures.length; at++) { out.push('picture' + at + ' ' + d.pictures[at].left); } return out.join(', '); }
        function over(d, a, twice) { d.pictures = d.pictures || []; theMenuOnTheOtherSide(d, a || as()); if (twice) { theMenuOnTheOtherSide(d, a || as()); } return places(d); }
        """;

    [Theory]
    // As it comes: the panel is against the other edge, and the small
    // buttons where the window's own tick has them.
    [InlineData("over({})", "panel 0, corner 642")]
    [InlineData("over({}, as({ listOn: 'left' }))", "panel 520, corner 16")]
    [InlineData("over({}, as({ corner: 'bottom' }))", "panel 0, corner 642")]
    // With no frame they stop short of Close and Minimise.
    [InlineData("over({}, as({ frame: 'none' }))", "panel 0, corner 584")]
    // And back: nothing is said of buttons that are where they come.
    [InlineData("over({}, as(), true)", "panel 520")]
    [InlineData("over({}, as({ listOn: 'left', frame: 'none' }), true)", "panel 0")]
    public void A_menu_nobody_arranged_changes_sides_as_the_windows_tick_has_it(string asked, string places)
    {
        Assert.Equal(places, Ask(asked));
    }

    [Fact]
    public void A_panel_given_a_place_by_it_is_dressed_as_it_came()
    {
        Assert.Equal(
            "0,0,240,480,#060E11,58",
            Ask("(function () { var p = theMenuOnTheOtherSide({ pictures: [] }, as()).panel; return [p.left, p.top, p.width, p.height, p.colour, p.opacity].join(','); }())"));
    }

    [Theory]
    // On the panel, everything keeps its place on it: the bar stays to the
    // right of its list, and the heading where it began.
    [InlineData(
        "{ panel: box(480, 20, 260, 440), heading: { left: 490, top: 30, width: 200 }, list: box(500, 100, 200, 200), bar: box(706, 100, 14, 200), exit: { left: 500, top: 400, width: 90 }, line: { left: 496, top: 430, width: 240 } }",
        "panel 20, heading 30, list 40, bar 246, exit 40, line 36, corner 642")]
    // Off it, each is as far from the one edge as it was from the other.
    [InlineData(
        "{ panel: box(480, 20, 260, 440), heading: { left: 40, top: 30, width: 200 }, exit: { left: 10, top: 440, width: 90 }, line: { left: 100, top: 430, width: 240 } }",
        "panel 20, heading 520, exit 660, line 420, corner 642")]
    // The bar of a list on its own goes with the list.
    [InlineData("{ panel: box(20, 20, 200, 100), list: box(500, 200, 200, 200), bar: box(706, 200, 14, 200) }", "panel 540, list 40, bar 246, corner 642")]
    // A row of three is as long as all three and the room between them.
    [InlineData("{ panel: box(480, 20, 260, 300), actions: { left: 10, top: 440, width: 100, row: true } }", "panel 20, actions 432, corner 642")]
    [InlineData("{ panel: box(480, 20, 260, 300), buttons: { gap: 20 }, actions: { left: 10, top: 440, width: 100, row: true } }", "panel 20, actions 410, corner 642")]
    [InlineData("{ panel: box(480, 20, 260, 300), actions: { left: 10, top: 340, width: 100, row: false } }", "panel 20, actions 650, corner 642")]
    // The small buttons, in a row, in a column, and one of them on its own.
    [InlineData("{ panel: box(480, 20, 260, 300), corner: { left: 40, top: 200, column: false } }", "panel 20, corner 618")]
    [InlineData("{ panel: box(480, 20, 260, 300), corner: { left: 40, top: 200, column: true } }", "panel 20, corner 690")]
    [InlineData("{ panel: box(480, 20, 260, 300), icons: { sound: { picture: 's.png', size: 50, left: 10, top: 300 }, open: { left: 500, top: 30 }, manual: { picture: 'm.png' } } }", "panel 20, corner 642, sound 700, open 40")]
    // Close stays where everybody looks for it.
    [InlineData("{ panel: box(480, 20, 260, 300), icons: { close: { left: 700, top: 300 } } }", "panel 20, corner 642, close 700")]
    // A logo on the other side, one on the panel, a frame round it, and a
    // picture as big as the menu.
    [InlineData("{ panel: box(480, 20, 260, 440), pictures: [pic(30, 40, 300, 100), pic(500, 30, 100, 40), pic(470, 10, 290, 460), pic(0, 0, 760, 480)] }", "panel 20, corner 642, picture0 430, picture1 40, picture2 0, picture3 0")]
    // Beside the panel and over it, but not on it.
    [InlineData("{ panel: box(480, 200, 260, 200), pictures: [pic(500, 20, 100, 40)] }", "panel 20, corner 642, picture0 160")]
    // A game's list of its own.
    [InlineData("{ panel: box(20, 20, 100, 100), list: box(500, 200, 200, 200), listOfAGame: box(450, 200, 100, 100) }", "panel 640, list 60, listOfAGame 210, corner 642")]
    public void Everything_changes_sides_and_what_is_on_the_panel_stays_on_it(string design, string places)
    {
        Assert.Equal(places, Ask("over(" + design + ")"));
    }

    [Theory]
    // Two pictures side by side are not changed over with one another.
    [InlineData("'picture0 picture1'", "panel 20, corner 642, picture0 510, picture1 630")]
    // One that the panel would carry off the menu goes by itself.
    [InlineData("'picture0 panel'", "panel 20, corner 642, picture0 630, picture1 510")]
    // Close does not go, whatever it is grouped with.
    [InlineData("'picture0 windowButtons'", "panel 20, corner 642, picture0 630, picture1 510")]
    public void Parts_grouped_stay_as_they_are_to_one_another(string group, string places)
    {
        Assert.Equal(places, Ask("over({ panel: box(480, 20, 260, 440), pictures: [pic(30, 40, 100, 100), pic(150, 40, 100, 100)], groups: [" + group + "] })"));
    }

    [Fact]
    public void A_picture_beside_the_panel_and_grouped_with_it_stays_on_its_side_of_it()
    {
        Assert.Equal(
            "panel 200, corner 642, picture0 140",
            Ask("over({ panel: box(420, 20, 140, 440), pictures: [pic(360, 40, 50, 50)], groups: ['panel picture0'] })"));
    }

    [Theory]
    [InlineData("{ left: 20, top: 10, column: false }", "corner 580")]
    [InlineData("{ left: 20, top: 10, column: true }", "corner 652")]
    [InlineData("{ left: 20, top: 60, column: false }", "corner 638")]
    public void The_small_buttons_never_land_on_close(string corner, string place)
    {
        Assert.Equal(
            "panel 20, " + place,
            Ask("over({ panel: box(480, 20, 260, 440), corner: " + corner + " }, as({ frame: 'none' }, box(698, 20, 52, 24)))"));
    }

    [Theory]
    [InlineData("{}", "right")]
    [InlineData("{ panel: box(20, 20, 260, 440) }", "left")]
    [InlineData("{ panel: box(262, 20, 260, 440) }", "")]
    [InlineData("{ panel: box(290, 20, 260, 440) }", "right")]
    [InlineData("{ panel: box(480, 20, 260, 440), list: box(20, 20, 200, 200) }", "left")]
    // Off the middle of a panel that is in the middle: it goes where the panel does.
    [InlineData("{ panel: box(230, 20, 300, 440), list: box(240, 30, 150, 200) }", "")]
    public void The_side_is_the_lists_or_the_panels_it_is_on(string design, string side)
    {
        Assert.Equal(side, Ask("theSideOf(theBoxTheListIsIn(" + design + ", null, 240))"));
    }

    [Fact]
    public void A_list_in_the_middle_has_no_other_side()
    {
        Assert.Equal("panel 250, picture0 10", Ask("over({ panel: box(250, 20, 260, 440), pictures: [pic(10, 10, 50, 50)] })"));
    }

    [Theory]
    [InlineData("false", "panel 20, corner 642, picture0 650 / panel 0, actions 541, corner 642, sound 720")]
    [InlineData("true", "panel 20, corner 642, picture0 650 / panel 0, actions 541, corner 642, sound 720")]
    public void Both_screens_go_when_each_has_places_of_its_own(string gameInFront, string places)
    {
        // The other screen's row is two buttons long, not three.
        Assert.Equal(
            places,
            Ask("(function () { var d = { panel: box(480, 20, 260, 440), pictures: [pic(10, 10, 100, 50)], gameInFront: " + gameInFront + ", onAGame: { actions: { left: 10, top: 440, width: 100, row: true }, icons: { sound: { left: 10, top: 300 } } } }; return over(d) + ' / ' + places(d.onAGame); }())"));
    }

    [Theory]
    // Anything at all, however unlikely: whatever was on the menu is still
    // on it, and is as high as it was.
    [InlineData("true")]
    // As somebody would have it, a list's bar beside it: and pressed again it
    // is all back where it was. Small buttons nobody had placed may be said
    // to be where they come beside a list on that side, away from it. A
    // list all but in the middle may be in the middle then, and stays.
    [InlineData("false")]
    public void Three_hundred_arrangements_go_over_and_come_back(string anything)
    {
        // Made up, and always the same ones.
        string came = Ask("""
            (function () {
                var seed = 28122026, fine = 0, wrong = '', turn, at, d, was, tops, some;
                function n(from, to) { seed = (seed * 1103 + 12345) % 1000003; return from + seed % (to - from + 1); }
                function b(least) { var w = n(least, 300), h = n(least, 300); return box(n(0, 760 - w), n(0, 480 - h), w, h); }
                function heights(d) { return places(d).length === 0 ? '' : shownTops(d); }
                function shownTops(d) { var out = [], k; for (k in d) { if (d[k] && d[k].top !== undefined && k !== 'corner') { out.push(k + d[k].top); } } return out.join(); }
                function on(d) { var all = thePartsWithAPlace(d, d.pictures, d, as()), k; for (k = 0; k < all.length; k++) { if (all[k].box.left < 0 || all[k].box.left + all[k].box.width > 760) { return false; } } return true; }
                for (turn = 0; turn < 300; turn++) {
                    d = { panel: b(120), pictures: [] };
                    if (n(0, 1)) { d.heading = b(80); }
                    if (n(0, 1)) { d.list = b(80); if (ANYTHING && n(0, 1)) { d.listOfAGame = b(80); } if (n(0, 1)) { d.bar = ANYTHING ? b(10) : box(Math.min(746, d.list.left + d.list.width + 2), d.list.top, 14, d.list.height); } }
                    if (n(0, 1)) { d.actions = b(60); d.actions.width = 100; d.actions.row = n(0, 1) === 1; d.actions.left = n(0, 400); }
                    if (n(0, 1)) { d.exit = b(60); }
                    if (n(0, 1)) { d.line = b(120); }
                    if (n(0, 1)) { d.corner = { left: n(20, 600), top: n(20, 300), column: n(0, 1) === 1 }; }
                    if (n(0, 1)) { d.icons = { sound: { left: n(0, 700), top: n(0, 400) } }; }
                    for (at = n(0, 4); at > 0; at--) { d.pictures.push(b(8)); }
                    if (ANYTHING && d.pictures.length > 1 && n(0, 1)) { d.groups = ['picture0 picture1' + (n(0, 1) ? ' panel' : '')]; }
                    was = places(d); tops = heights(d);
                    if (theSideOf(theBoxTheListIsIn(d, null, 240)) === '') { if (over(d) === was) { fine++; } continue; }
                    if (!on(d)) { wrong = wrong || 'made off the menu ' + was; }
                    some = over(d);
                    if (some !== was && on(d) && heights(d) === tops && (ANYTHING || theSideOf(theBoxTheListIsIn(d, null, 240)) === '' || over(d).replace(was.indexOf('corner') < 0 ? ', corner 642' : '-', '') === was)) { fine++; } else { wrong = wrong || was + ' > ' + some + ' > ' + places(d) + ' ' + (d.groups || ''); }
                }
                return fine + ' fine ' + wrong;
            }())
            """.Replace("ANYTHING", anything, StringComparison.Ordinal));

        Assert.True(came == "300 fine", came);
    }

    // ------------------------------------------------------------ the page

    private const string ThePage =
        "var things = {}; function a(id, off) { return { id: id, style: { display: off ? 'none' : '' } }; }"
        + " el = function (id) { return things[id]; }; edWindowButtons = function () { return []; }; edCornerButtons = function () { return [box(0, 0, 30, 30), null, box(36, 0, 30, 30)]; };"
        + " things.chooserBelow = { getElementsByTagName: function () { return [a('chooserManual'), a('chooserExtras', true), a('chooserExit')]; } };"
        + " things.gameBelow = { getElementsByTagName: function () { return [a('gameManual'), a('gameExtras'), a('back'), a('gameExit')]; } };"
        + " edTheListIsAGames = function () { return onAGame; }; PANEL_AS_IT_COMES = { width: 240 }; var onAGame = false; DISC = { look: null, design: { pictures: [] } };"
        + " edB = function (words, does) { return '[' + words + ': ' + does + ']'; };";

    [Fact]
    public void The_page_counts_what_is_shown_on_both_screens()
    {
        Assert.Equal(
            "2 and 4, 2 small | 4 and 2 | 1 and 3",
            Ask("(function () { " + ThePage + " var out = [], d = edAsItIsDrawn(DISC.design); out.push(d.inFront + ' and ' + d.behind + ', ' + d.small + ' small'); onAGame = true; d = edAsItIsDrawn(DISC.design); out.push(d.inFront + ' and ' + d.behind);"
                + " onAGame = false; DISC.design.exit = {}; d = edAsItIsDrawn(DISC.design); out.push(d.inFront + ' and ' + d.behind); return out.join(' | '); }())"));
    }

    [Fact]
    public void The_button_says_the_side_it_puts_the_list_on_and_one_undo_brings_it_all_back()
    {
        Assert.Equal(
            "Put the list on the left | 0 | Put the list on the right | 1 to undo | nothing, Put the list on the left",
            Ask("(function () { " + ThePage + " var out = []; function row() { return /\\[([^:]*): edPutItOnTheOtherSide\\(\\)\\]/.exec(edTheOtherSidesRow())[1]; }"
                + " edDraw = edDrawChosen = edSay = edSave = edDrawTools = edDrawTheOutside = wearTheDesign = edDrawAGamesScreen = edBackWhereItWas = function () {}; arranging.undo = []; arranging.redo = [];"
                + " edChanged = function (before) { if (before) { arranging.undo.push(before); } };"
                + " out.push(row()); edPutItOnTheOtherSide(); out.push(DISC.design.panel.left); out.push(row()); out.push(arranging.undo.length + ' to undo'); edUndo(); out.push((DISC.design.panel ? 'a panel' : 'nothing') + ', ' + row()); return out.join(' | '); }())"));
    }

    [Fact]
    public void There_is_no_button_for_a_list_in_the_middle()
    {
        Assert.Equal("[]", Ask("(function () { " + ThePage + " DISC.design.panel = box(250, 0, 260, 480); DISC.design.panel.colour = '#000000'; return '[' + edTheOtherSidesRow() + ']'; }())"));
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n    " + TheRules + "\n    WScript.Echo(String(" + expression + "));\n  </script>\n</job>\n",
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
