using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// Which of a disc's games is in sight while its menu is arranged: the button
/// beside A game's screen, and the list of every game it opens.
/// </summary>
/// <remarks>
/// A tester, 26 December 2026: "I can't figure out how to swap to different
/// games when arranging the menu. Only time I've been able to is if the
/// program detects things to fix". A game's screen was always the first
/// game's.
/// </remarks>
public sealed class WhichGameIsShown : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwwhichgame_" + Guid.NewGuid().ToString("N")[..8]);

    public WhichGameIsShown()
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

    // A page with a strip and a list, as far as the list of games can tell:
    // rows 27 high under 40 of words, in a list that shows 200.
    private const string APage = """
        SET = null;
        DISC = { design: {}, games: [{ name: 'Bigfell' }, { name: 'Tom & Jerry <Deluxe>' }, { name: 'Harbour' }] };
        var on = 'chooserScreen', did = [], things = {};
        theScreenShowing = function () { return on; };
        edShow = function (which) { did.push('to ' + which + (which === 'game' ? ' ' + edTheGameShown() : '')); on = which === 'game' ? 'gameScreen' : 'chooserScreen'; };
        edDrawTools = function () { did.push('tools drawn'); };
        window = {}; document = { body: { appendChild: function (made) { things[made.id] = made; } }, createElement: function () { return { style: {}, innerHTML: '', scrollTop: 0, clientHeight: 200, parentNode: null }; } };
        things.edButton = { className: 'edB', tagName: 'A' };
        things.edWhichGame = { id: 'edWhichGame', getElementsByTagName: function () { return [things.edButton]; }, getBoundingClientRect: function () { return { left: leftOfIt }; } };
        things.edButton.parentNode = things.edWhichGame;
        var leftOfIt = 559;
        el = function (id) { var n = /^edGame(\d+)$/.exec(id); return n ? { offsetTop: 40 + 27 * Number(n[1]), offsetHeight: 27 } : things[id]; };
        function games(many) { var at; DISC.games = []; for (at = 0; at < many; at++) { DISC.games.push({ name: 'Game ' + at }); } }
        function is() { return things.edGames.style.display === 'none' ? 'shut' : 'open on ' + arranging.picking; }
        function press(what) { window.event = { srcElement: what }; window.event.button = 1; edPressedAnywhere(); }
        arranging.desk = theDeskAt(1, 1920, 1152);
        edMakeTheGames();
        """;

    // ------------------------------------------------- the button

    [Theory]
    [InlineData(3, 0, "chooserScreen", "3 games")]
    [InlineData(3, 2, "chooserScreen", "3 games")]
    [InlineData(3, 0, "gameScreen", "1 of 3")]
    [InlineData(3, 2, "gameScreen", "3 of 3")]
    [InlineData(2, 1, "gameScreen", "2 of 2")]
    [InlineData(40, 11, "gameScreen", "12 of 40")]
    [InlineData(3, 9, "gameScreen", "1 of 3")]
    public void The_button_says_which_game_is_shown_or_how_many_there_are(int many, int shown, string screen, string says)
    {
        Assert.Equal(
            says + " &#9662;",
            Ask("(function () { games(" + many + "); arranging.game = " + shown + "; on = '" + screen + "'; return edTheGamesButton().replace(/<[^>]*>/g, ''); }())"));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(12, true)]
    public void It_is_on_the_strip_and_on_the_strip_of_a_screen_looked_at_only_with_a_game_to_choose(int many, bool there)
    {
        Assert.Equal(
            there ? "there there" : "not not",
            Ask("(function () { var out = []; games(" + many + "); arranging.sizes = [1]; out.push(edTheStrip()); arranging.preview = { screen: 0, scaling: 1 }; out.push(edTheStrip());"
                + " return (out[0].indexOf('edOpenTheGames()') > 0 ? 'there' : 'not') + ' ' + (out[1].indexOf('edOpenTheGames()') > 0 ? 'there' : 'not'); }())"));
    }

    // A strip a few pixels too short cuts its last button off: 1342 is the
    // strip of a screen 1366 wide.
    [Theory]
    [InlineData(1309, 1, false)]
    [InlineData(1310, 1, true)]
    [InlineData(1327, 2, false)]
    [InlineData(1328, 9, true)]
    [InlineData(1341, 10, false)]
    [InlineData(1342, 10, true)]
    [InlineData(1342, 99, true)]
    [InlineData(1342, 100, false)]
    [InlineData(1356, 120, true)]
    public void The_strip_holds_everything_only_with_room_for_the_button_as_well(int wide, int many, bool holds)
    {
        Assert.Equal(holds ? "true" : "false", Ask("theStripHoldsAll(" + wide + ", " + many + ")"));
        Assert.Equal(
            holds ? "strip label" : "column none",
            Ask("(function () { var strip, looked; games(" + many + "); arranging.sizes = [1]; arranging.desk = { wide: " + wide + ", tools: 1 }; strip = edTheStrip(); arranging.preview = { screen: 0, scaling: 1 }; looked = edTheStrip();"
                + " return (strip.indexOf('>Grid<') > 0 && edWhatTheStripLeaves() === '' ? 'strip' : strip.indexOf('>Grid<') < 0 && edWhatTheStripLeaves().indexOf('>Grid<') > 0 ? 'column' : 'TWICE OR NOWHERE') + (looked.indexOf('On a screen of') > 0 ? ' label' : ' none'); }())"));
    }

    // ------------------------------------------------- the list

    [Fact]
    public void The_list_has_every_game_by_its_name_and_says_they_are_arranged_alike()
    {
        string list = Ask("(function () { on = 'gameScreen'; arranging.game = 1; edOpenTheGames(); return things.edGames.innerHTML; }())");

        Assert.StartsWith("<div class=\"edNote\">They all share one arrangement: a part moved on one game's screen moves on the others. A picture can be for one game alone: choose the picture, then One game.</div>", list, StringComparison.Ordinal);
        Assert.EndsWith(
            "<a class=\"edGame\" id=\"edGame0\" href=\"#\" onclick=\"edPickTheGame(0); return false;\">Bigfell</a>"
                + "<a class=\"edGame at on\" id=\"edGame1\" href=\"#\" onclick=\"edPickTheGame(1); return false;\">Tom &amp; Jerry &lt;Deluxe&gt;</a>"
                + "<a class=\"edGame\" id=\"edGame2\" href=\"#\" onclick=\"edPickTheGame(2); return false;\">Harbour</a>",
            list,
            StringComparison.Ordinal);
    }

    [Fact]
    public void On_the_main_menu_no_game_is_lit_as_the_one_in_sight()
    {
        Assert.Equal("edGame at, edGame, edGame", Ask("(function () { var kinds = []; edOpenTheGames(); things.edGames.innerHTML.replace(/class=\"(edGame[^\"]*)\"/g, function (all, kind) { kinds.push(kind); }); return kinds.join(', '); }())"));
    }

    [Theory]
    [InlineData(0, "chooserScreen")]
    [InlineData(1, "chooserScreen")]
    [InlineData(2, "chooserScreen")]
    [InlineData(0, "gameScreen")]
    [InlineData(2, "gameScreen")]
    public void A_game_chosen_is_the_one_shown_and_A_games_screen_stays_with_it(int game, string from)
    {
        Assert.Equal(
            "to game " + game + " | shut | " + (game + 1) + " of 3 | to game " + game,
            Ask("(function () { var out = []; on = '" + from + "'; edOpenTheGames(); edPickTheGame(" + game + "); out.push(did.join(',')); out.push(is()); out.push(/>(\\d of \\d)/.exec(edTheGamesButton())[1]);"
                + " did = []; edShow('chooser'); did = []; edShow('game'); out.push(did.join(',')); return out.join(' | '); }())"));
    }

    // Shut without the tools drawn again: written afresh between the press
    // and its letting go, the button pressed would be gone and do nothing.
    [Fact]
    public void A_press_anywhere_else_shuts_it_and_takes_nothing_from_what_was_pressed()
    {
        Assert.Equal(
            "shut edB | open on 0 edB on | open on 0 | open on 0 | shut edB | shut | nothing drawn",
            Ask("(function () { var out = []; out.push(is() + ' ' + things.edButton.className); edOpenTheGames(); out.push(is() + ' ' + things.edButton.className);"
                + " press({ id: 'edGame1', parentNode: things.edGames }); out.push(is()); press(things.edButton); out.push(is());"
                + " press({ id: 'edTools', parentNode: null }); out.push(is() + ' ' + things.edButton.className); press({ id: 'edTools', parentNode: null }); out.push(is());"
                + " out.push(did.length ? did.join(',') : 'nothing drawn'); return out.join(' | '); }())"));
    }

    [Fact]
    public void The_same_button_shuts_it()
    {
        Assert.Equal("open on 0, shut", Ask("(function () { var out = []; edOpenTheGames(); out.push(is()); edOpenTheGames(); out.push(is()); return out.join(', '); }())"));
    }

    // ------------------------------------------------- where it opens

    // Whole across the window, and never lower than its foot, on every
    // screen and however big the tools are drawn.
    [Theory]
    [InlineData(1024, 728)]
    [InlineData(1280, 672)]
    [InlineData(1366, 728)]
    [InlineData(1920, 1032)]
    [InlineData(2560, 1392)]
    [InlineData(3840, 2112)]
    public void It_opens_under_its_button_inside_the_window(int wide, int high)
    {
        Assert.Equal(
            "under, inside, inside",
            Ask("(function () { var out = [], d = arranging.desk = theDeskAt(1, " + wide + ", " + high + "), s; function px(v) { return parseFloat(v); }"
                + " leftOfIt = 559 * d.tools; edOpenTheGames(); s = things.edGames.style; out.push(px(s.left) === leftOfIt && px(s.top) > 30 * d.tools && px(s.top) < ED_STRIP_HIGH * d.tools ? 'under' : 'AT ' + s.left + ' ' + s.top);"
                + " out.push(px(s.top) + px(s.maxHeight) * d.tools <= d.high ? 'inside' : 'PAST THE FOOT');"
                + " edShutTheGames(); leftOfIt = d.wide - 20; edOpenTheGames(); out.push(px(s.left) + px(s.width) * d.tools <= d.wide ? 'inside' : 'PAST THE SIDE'); return out.join(', '); }())"));
    }

    // ------------------------------------------------- the keys

    [Theory]
    [InlineData(0, 40, 3, 1)]
    [InlineData(2, 40, 3, 2)]
    [InlineData(2, 38, 3, 1)]
    [InlineData(0, 38, 3, 0)]
    [InlineData(1, 36, 3, 0)]
    [InlineData(0, 35, 3, 2)]
    [InlineData(1, 65, 3, 1)]
    public void The_arrows_go_one_up_or_down_and_never_past_either_end(int at, int key, int many, int to)
    {
        Assert.Equal(to.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("theGameAKeyGoesTo(" + at + ", " + key + ", " + many + ")"));
    }

    // The list part is chosen: with the list of games open its arrows and its
    // Delete are not the menu's, and shut again they are.
    [Theory]
    [InlineData("null")]
    [InlineData("{ screen: 0, scaling: 1 }")]
    public void While_it_is_open_the_keys_are_its_own_even_over_a_screen_looked_at(string preview)
    {
        Assert.Equal(
            "false open on 1 | false open on 2 | false shut to game 2 | false open on 2 | false shut",
            Ask("(function () { var out = []; arranging.preview = " + preview + "; edChanged = function () { did.push('MOVED'); }; edStopThePreview = function () { did.push('LEFT'); }; edChoose = function () { did.push('CHOSE'); };"
                + " function key(k) { window.event = { keyCode: k, srcElement: { tagName: 'BODY' } }; did = []; out.push(edKey() + ' ' + is() + (did.length ? ' ' + did.join(',') : '')); }"
                + " edOpenTheGames(); key(40); key(40); key(13); edOpenTheGames(); key(46); key(27); return out.join(' | '); }())"));
    }

    [Fact]
    public void A_long_list_opens_with_the_game_shown_in_sight_and_follows_the_keys()
    {
        // 40 of words and 27 a row, 200 in sight: row 20 ends at 607.
        Assert.Equal(
            "407 434 0 40",
            Ask("(function () { var out = [], list = things.edGames; games(40); on = 'gameScreen'; arranging.game = 20; edOpenTheGames(); out.push(list.scrollTop); edKeyOnTheGames(40); out.push(list.scrollTop);"
                + " edShutTheGames(); arranging.game = 0; edOpenTheGames(); out.push(list.scrollTop); list.scrollTop = 150; edBringTheGameIntoSight(); out.push(list.scrollTop); return out.join(' '); }())"));
    }

    [Fact]
    public void The_page_makes_the_list_and_begins_with_it_shut()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string starts = editor[editor.IndexOf("function startArranging() {", StringComparison.Ordinal)..];

        Assert.InRange(starts.IndexOf("    edMakeTheGames();\n", StringComparison.Ordinal), 0, starts.IndexOf("    edPlaceTheDesk(", StringComparison.Ordinal));
        Assert.Contains("    picking: null,", editor, StringComparison.Ordinal);
        // Over the columns, moved ones too, which are at 61 and 62.
        Assert.Contains("overflow-x: hidden; overflow-y: auto; z-index: 70;", editor, StringComparison.Ordinal);
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n    " + APage + "\n    WScript.Echo(String(" + expression + "));\n  </script>\n</job>\n",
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
