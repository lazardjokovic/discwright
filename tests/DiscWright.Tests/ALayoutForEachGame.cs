using System.Diagnostics;
using System.Text;

using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// One game's screen laid out for that game alone, chosen at the top of the
/// page that arranges.
/// </summary>
/// <remarks>
/// The page keeps the places of the screen in sight in front and the others
/// waiting, so what can go wrong is one game's places left in front of
/// another's, or written down as the main menu's. Most of these go from
/// screen to screen and look at who has what.
/// </remarks>
public sealed class ALayoutForEachGame : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dwlayout").FullName;

    public ALayoutForEachGame()
    {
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
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    // ------------------------------------------------- whose places are in front

    [Fact]
    public void One_game_moved_alone_moves_nothing_on_any_other_screen()
    {
        Assert.Equal(
            "main 500 | Bigfell 500 | Harbour 40 | Lantern 500 | Harbour 40 | main 500",
            Ask("(function () { go(1); layOneGameOut(D, 'Harbour', true); D.panel.left = 40; return round([-1, 0, 1, 2, 1, -1]); }())"));
    }

    [Fact]
    public void Placed_apart_as_well_the_three_never_mix()
    {
        Assert.Equal(
            "main 500 | Bigfell 200 | Harbour 40 | Lantern 200 | main 500 | Harbour 40",
            Ask("(function () { go(0); placeTheScreensApart(D, true); go(0); D.panel.left = 200; go(1); layOneGameOut(D, 'Harbour', true); D.panel.left = 40; return round([-1, 0, 1, 2, -1, 1]); }())"));
    }

    [Theory]
    [InlineData(false, 500)]
    [InlineData(true, 200)]
    public void It_begins_as_the_games_have_it_and_goes_back_to_that(bool apart, int left)
    {
        string ready = "go(1); " + (apart ? "placeTheScreensApart(D, true); go(1); D.panel.left = 200; " : "");

        Assert.Equal(
            left + " then 40 then " + left + " undefined undefined",
            Ask("(function () { " + ready + "layOneGameOut(D, 'Harbour', true); var out = D.panel.left; D.panel.left = 40; go(0); go(1); out += ' then ' + D.panel.left; layOneGameOut(D, 'Harbour', false); go(1);"
                + " return out + ' then ' + D.panel.left + ' ' + D.ofGames + ' ' + D.oneGameInFront; }())"));
    }

    [Theory]
    [InlineData("placeTheScreensApart(D, true)")]
    [InlineData("placeTheScreensApart(D, true); placeTheScreensApart(D, false)")]
    public void Placing_the_screens_apart_or_together_leaves_a_games_own_alone(string doing)
    {
        Assert.Equal(
            "Harbour 40 | main 500 | Bigfell 500 | Harbour 40",
            Ask("(function () { go(1); layOneGameOut(D, 'Harbour', true); D.panel.left = 40; " + doing + "; return round([1, -1, 0, 1]); }())"));
    }

    [Fact]
    public void Two_games_each_their_own_go_straight_from_one_to_the_other()
    {
        Assert.Equal(
            "Bigfell 10 | Harbour 40 | Bigfell 10 | main 500 | Lantern 500",
            Ask("(function () { go(0); layOneGameOut(D, 'Bigfell', true); D.panel.left = 10; go(1); layOneGameOut(D, 'Harbour', true); D.panel.left = 40; return round([0, 1, 0, -1, 2]); }())"));
    }

    [Fact]
    public void A_games_second_box_of_the_list_goes_with_the_places_it_belongs_to()
    {
        // The list placed, and somewhere else on a game's screen.
        Assert.Equal(
            "Harbour 70/none | Bigfell 60/70 | Harbour 71/none | main 60/70",
            Ask("(function () { D.list = { left: 60, top: 50, width: 200, height: 200 }; D.listOfAGame = { left: 70, top: 50, width: 200, height: 200 }; go(1); layOneGameOut(D, 'Harbour', true);"
                + " function lists(at) { go(at); return (at < 0 ? 'main' : theNameAGameIsKnownBy(DISC.games[at])) + ' ' + D.list.left + '/' + (D.listOfAGame ? D.listOfAGame.left : 'none'); }"
                + " var out = [lists(1)]; out.push(lists(0)); go(1); D.list.left = 71; out.push(lists(1)); out.push(lists(-1)); return out.join(' | '); }())"));
    }

    [Fact]
    public void Where_the_small_buttons_sit_is_the_games_own_and_what_they_wear_is_not()
    {
        Assert.Equal(
            "Harbour 9 s.png | main 5 t.png",
            Ask("(function () { D.icons = { sound: { picture: 's.png', pictureLit: '', pictureOff: '', size: 30, left: 5, top: 6 } }; go(1); layOneGameOut(D, 'Harbour', true); D.icons.sound.left = 9;"
                + " go(-1); go(1); var out = 'Harbour ' + D.icons.sound.left + ' ' + D.icons.sound.picture; D.icons.sound.picture = 't.png'; go(-1); return out + ' | main ' + D.icons.sound.left + ' ' + D.icons.sound.picture; }())"));
    }

    [Theory]
    // Changed on the game's own screen, it is changed on them all.
    [InlineData("go(1); D.panel.colour = '#112233'; D.panel.opacity = 90;")]
    // And changed anywhere else, it is changed there.
    [InlineData("go(-1); D.panel.colour = '#112233'; D.panel.opacity = 90;")]
    [InlineData("go(2); D.panel.colour = '#112233'; D.panel.opacity = 90;")]
    public void The_panels_colour_is_the_whole_menus_wherever_it_is_changed(string changed)
    {
        Assert.Equal(
            "40 #112233 90 | 500 #112233 90 | 500 #112233 90",
            Ask("(function () { go(1); layOneGameOut(D, 'Harbour', true); D.panel.left = 40; " + changed + " return colours([1, 0, -1]); }())"));
    }

    [Fact]
    public void Placed_apart_the_colour_is_the_games_screens_and_not_the_main_menus()
    {
        Assert.Equal(
            "40 #112233 90 | 500 #112233 90 | 500 #060E11 58",
            Ask("(function () { go(1); placeTheScreensApart(D, true); layOneGameOut(D, 'Harbour', true); D.panel.left = 40; D.panel.colour = '#112233'; D.panel.opacity = 90; return colours([1, 0, -1]); }())"));
    }

    [Theory]
    [InlineData("go(1); D.panel = { left: 40, top: 0, width: 200, height: 300, colour: '#112233', opacity: 90 };", "40 #112233 90 | 520 #112233 90")]
    [InlineData("go(1); D.panel = { left: 40, top: 0, width: 200, height: 300, colour: '#060E11', opacity: 58 };", "40 #060E11 58 | none")]
    [InlineData("go(-1); D.panel = { left: 10, top: 0, width: 200, height: 300, colour: '#112233', opacity: 90 };", "520 #112233 90 | 10 #112233 90")]
    public void A_panel_nobody_placed_is_put_where_it_comes_when_it_has_a_colour_to_show(string changed, string all)
    {
        Assert.Equal(all, Ask("(function () { PANEL_AS_IT_COMES = { width: 240 }; DISC.look = {}; D.panel = null; go(1); layOneGameOut(D, 'Harbour', true); " + changed + " return colours([1, -1]); }())"));
    }

    [Fact]
    public void The_two_colours_of_a_bar_are_the_whole_menus_too_and_its_place_is_not()
    {
        Assert.Equal(
            "9 #111111 #222222 | 5 #111111 #222222",
            Ask("(function () { D.bar = { left: 5, top: 5, width: 10, height: 100, track: '#060E11', face: '#1B2A30' }; go(1); layOneGameOut(D, 'Harbour', true); D.bar.left = 9; D.bar.track = '#111111'; D.bar.face = '#222222';"
                + " function bar(at) { go(at); return D.bar.left + ' ' + D.bar.track + ' ' + D.bar.face; } var a = bar(1); go(-1); return a + ' | ' + bar(-1); }())"));
    }

    [Fact]
    public void Written_with_the_games_screen_in_sight_the_page_keeps_what_it_had()
    {
        Assert.Equal(
            "#112233 #112233 #060E11",
            Ask("(function () { go(1); layOneGameOut(D, 'Harbour', true); D.panel.colour = '#112233'; var w = theDesignInItsOwnOrder(D); return w.panel.colour + ' ' + D.panel.colour + ' ' + D.ofGames[0].panel.colour; }())"));
    }

    // ------------------------------------------------- written and read

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    public void Whatever_is_in_sight_a_file_has_the_main_menu_in_front(int on)
    {
        const string Ready = "go(1); layOneGameOut(D, 'Harbour', true); D.panel.left = 40; ";
        string written = Ask("(function () { " + Ready + "go(" + on + "); return theDesignWritten(D); }())");
        MenuDesign read = MenuDesign.Read(written)!;
        DesignOfAGame own = Assert.Single(read.OfGames!);

        Assert.Equal((500, "Harbour", 40, 6), (read.Panel!.Left, own.Game, own.Places.Panel!.Left, read.TheFormatItNeeds));
        Assert.Contains("\"format\": 6", written, StringComparison.Ordinal);
        Assert.DoesNotContain("InFront", written, StringComparison.Ordinal);

        // And the design on the page is as it was.
        Assert.Equal(on == 1 ? "40" : "500", Ask("(function () { " + Ready + "go(" + on + "); theDesignWritten(D); return D.panel.left; }())"));
    }

    [Fact]
    public void The_app_writes_and_reads_it_as_it_was_and_tells_two_apart()
    {
        MenuDesign design = new(Panel: new DesignPanel(500, 0, 250, 480), OfGames: [Own("Harbour", 40), Own("Bigfell", 10)]);
        MenuDesign tidy = design.Tidied();

        Assert.Equal(tidy, MenuDesign.Read(tidy.Written()));
        Assert.NotEqual(tidy, tidy with { OfGames = [tidy.OfGames![0]] });
        Assert.NotEqual(tidy, (design with { OfGames = [Own("Harbour", 41), Own("Bigfell", 10)] }).Tidied());
        Assert.NotNull(new MenuDesign(OfGames: [Own("Harbour", 40)]).Tidied().OrNothingWhenPlain());
        Assert.DoesNotContain("ofGames", new MenuDesign(Panel: new DesignPanel(500, 0, 250, 480)).Written(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_app_and_the_page_keep_the_same_ones()
    {
        MenuDesign design = new(OfGames: [Own("Harbour", 40), Own("", 1), Own("Harbour", 2), Own("   ", 3), Own(new string('n', 301), 4), .. Enumerable.Range(0, 70).Select(each => Own("g" + each, each))]);
        string page = Ask("(function () { var all = [{ game: 'Harbour' }, { game: '' }, null, 7, { game: 'Harbour' }, { game: '   ' }, { game: new Array(302).join('n') }], at; for (at = 0; at < 70; at++) { all.push({ game: 'g' + at }); }"
            + " all = theDesignOf({ design: { ofGames: all } }, true).ofGames; return all.length + ' ' + all[0].game + ' ' + all[1].game + ' ' + all[all.length - 1].game; }())");
        IReadOnlyList<DesignOfAGame> kept = design.Tidied().OfGames!;

        Assert.Equal("60 Harbour g0 g58", page);
        Assert.Equal(page, $"{kept.Count} {kept[0].Game} {kept[1].Game} {kept[^1].Game}");
        Assert.Equal(6, design.Tidied().TheFormatItNeeds);
    }

    [Fact]
    public void A_disc_carries_the_layouts_of_the_games_on_it()
    {
        MenuDesign design = new(OfGames: [Own("Harbour", 40), Own("Bigfell", 10)]);

        Assert.Same(design, design.ForTheGames(["Harbour", "Bigfell", "Another"]));
        Assert.Equal(["Bigfell"], design.ForTheGames(["Bigfell"]).OfGames!.Select(own => own.Game));
    }

    [Theory]
    [InlineData("template", "Harbour 40, main 500")]
    [InlineData("panel", "none, main 500")]
    public void A_template_brings_them_and_a_panel_alone_does_not(string kind, string brings)
    {
        Assert.Equal(
            brings,
            Ask("(function () { go(1); layOneGameOut(D, 'Harbour', true); D.panel.left = 40; var d = aDesignWithAPart({ pictures: [] }, whatAFileSays(aPartToKeep(D, '" + kind + "', 0).text), 'C:/kept').design;"
                + " return (d.ofGames ? d.ofGames[0].game + ' ' + d.ofGames[0].panel.left : 'none') + ', main ' + d.panel.left; }())"));
    }

    [Fact]
    public void A_panel_from_a_file_is_worn_by_the_rest_and_a_games_own_stays()
    {
        Assert.Equal(
            "main 100, Harbour 40",
            Ask("(function () { go(1); layOneGameOut(D, 'Harbour', true); D.panel.left = 40; var d = aDesignWithAPart(D, whatAFileSays('{\"kind\": \"panel\", \"panel\": {\"left\": 100, \"top\": 0, \"width\": 250, \"height\": 480}}'), 'C:/kept').design; return 'main ' + d.panel.left + ', Harbour ' + d.ofGames[0].panel.left; }())"));
    }

    [Theory]
    // On the main menu or another game's screen all of it goes, the pictures with it.
    [InlineData(-1, "Harbour 0 | main 10 | Bigfell 10, picture 710")]
    [InlineData(0, "Harbour 0 | main 10 | Bigfell 10, picture 710")]
    // On the screen laid out on its own, that one and nothing else.
    [InlineData(1, "Harbour 0 | main 500 | Bigfell 500, picture 20")]
    public void Put_on_the_other_side_it_goes_as_far_as_what_is_moved_there_does(int on, string left)
    {
        Assert.Equal(
            left,
            Ask("(function () { DISC.look = {}; D.pictures = [{ file: 'a.png', left: 20, top: 5, width: 30, height: 30 }]; go(1); layOneGameOut(D, 'Harbour', true); D.panel.left = 510; go(" + on + ");"
                + " theMenuOnTheOtherSide(D, { look: {}, panelWide: 250, small: 1, inFront: 1, behind: 1, close: null }); return round([1, -1, 0]) + ', picture ' + D.pictures[0].left; }())"));
    }

    // ------------------------------------------------- the choice at the top

    [Theory]
    [InlineData(-1, 3, "")]
    [InlineData(0, 1, "")]
    [InlineData(0, 3, "Layout for[All games]*[Only Bigfell]")]
    [InlineData(1, 3, "Layout for[All games]*[Only My Harbour]")]
    public void It_is_offered_on_a_games_screen_of_a_disc_with_several(int on, int games, string says)
    {
        Assert.Equal(says, Ask("(function () { DISC.games.length = " + games + "; go(" + on + "); return words(edWhoTheLayoutIsFor()); }())"));
    }

    [Fact]
    public void Dropping_one_is_asked_first_and_only_of_the_game_it_was_asked_about()
    {
        Assert.Equal(
            "Layout for[All games][Only My Harbour]* | Drop its own layout?[Drop it][Keep it] | Layout for[All games]*[Only Bigfell] | Layout for[All games][Only My Harbour]* | Layout for[All games]*[Only My Harbour]",
            Ask("(function () { var out = []; function say() { out.push(words(edWhoTheLayoutIsFor())); } go(1); edLayThisGameOut(true); say(); edAskToDropTheLayout(true); say(); go(0); say();"
                + " go(1); edAskToDropTheLayout(false); say(); edAskToDropTheLayout(true); edLayThisGameOut(false); say(); return out.join(' | '); }())"));
    }

    [Fact]
    public void Pressed_again_it_changes_nothing_and_leaves_nothing_to_undo()
    {
        Assert.Equal("1", Ask("(function () { go(1); edLayThisGameOut(true); edLayThisGameOut(true); return String(done); }())"));
    }

    /// <summary>
    /// The line under the menu said "this game's screen alone" on the next
    /// game and on the main menu too. Seen on the test machine, 1 January 2027.
    /// </summary>
    [Theory]
    [InlineData("chooser", "", "")]
    [InlineData("game", "", "")]
    [InlineData("chooser", "{}", "about the first game")]
    public void What_was_said_of_one_screen_is_not_said_on_the_next(string to, string preview, string says) =>
        Assert.Equal(says, Ask($"(function () {{ var line; edSay = function () {{ line = arranging.note; }}; edDrawChosen = edDrawAGamesScreen = showChooser = function () {{}}; arranging.preview = {(preview.Length > 0 ? preview : "null")}; arranging.note = 'about the first game'; edShow('{to}'); return line; }}())"));

    [Theory]
    // The strip holds it, or the column does, and never both or neither.
    [InlineData(1200)]
    [InlineData(1400)]
    [InlineData(1719)]
    [InlineData(1720)]
    [InlineData(2560)]
    public void It_is_in_one_place_whatever_the_width(int wide)
    {
        Assert.Equal(
            "1 1",
            Ask("(function () { go(1); arranging.desk = { wide: " + wide + ", tools: 1 }; edTheGamesButton = function () { return ''; }; function many(html, what) { return html.split(what).length - 1; }"
                + " var all = edTheStrip() + edWhatTheStripLeaves(); return many(all, 'Layout for') + ' ' + many(all, '>Placed<'); }())"));
    }

    // ------------------------------------------------- helpers

    private static DesignOfAGame Own(string game, int left) => new(game, new MenuDesign(Panel: new DesignPanel(left, 0, 250, 480)));

    private const string APage = """
        SET = null;
        DISC = { design: { pictures: [], lineIn: 'corner', panel: { left: 500, top: 0, width: 250, height: 480, colour: '#060E11', opacity: 58 } }, games: [{ name: 'Bigfell' }, { name: 'My Harbour', match: 'Harbour' }, { name: 'Lantern' }] };
        var D = DISC.design, on = -1, done = 0;
        window = {}; document = { getElementById: function () { return null; } }; DESIGN = null;
        wearTheDesign = function () {};
        theScreenShowing = function () { return on < 0 ? 'chooserScreen' : 'gameScreen'; };
        edTheGameShown = function () { return on < 0 ? 0 : on; };
        edDrawTools = function () {}; edSayOnly = function () {};
        edDo = function (change) { done++; change(DISC.design); };
        function go(at) { on = at; thePicturesAreOn(at < 0 ? 'list' : 'games', at < 0 ? undefined : DISC.games[at]); }
        function round(all) { var out = [], at; for (at = 0; at < all.length; at++) { go(all[at]); out.push((all[at] < 0 ? 'main' : theNameAGameIsKnownBy(DISC.games[all[at]])) + ' ' + D.panel.left); } return out.join(' | '); }
        function colours(all) { var out = [], at; for (at = 0; at < all.length; at++) { go(all[at]); out.push(D.panel ? D.panel.left + ' ' + D.panel.colour + ' ' + D.panel.opacity : 'none'); } return out.join(' | '); }
        function words(html) { return html.replace(/<a class="edB on"[^>]*>([^<]*)<\/a>/g, '[$1]*').replace(/<a [^>]*>([^<]*)<\/a>/g, '[$1]').replace(/<[^>]*>/g, ''); }
        """;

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
