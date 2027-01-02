using System.Diagnostics;
using System.Globalization;
using System.Text;
using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Menu;
using DiscWright.Platform;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// A menu whose parts somebody arranged: what a design may hold, what a disc
/// carries of it, and what only the page it is arranged in has.
/// </summary>
/// <remarks>
/// The prototype of December 2026. The rules of the page are in menu.js and
/// the rules of arranging in editor.js, and both run here under cscript. That
/// the page then draws what they say, and that a window really takes the
/// shape of its border, was watched on a clean Windows 11 under the real
/// mshta, not proved here.
/// </remarks>
public sealed class ArrangingTheMenu : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwarrange_" + Guid.NewGuid().ToString("N")[..8]);

    public ArrangingTheMenu()
    {
        Directory.CreateDirectory(_folder);
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));
        File.Copy(TheMenusFiles.AsBuilt("design.js"), Path.Combine(_folder, "design.js"));
        File.Copy(TheMenusFiles.AsBuilt("editor.js"), Path.Combine(_folder, "editor.js"));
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

    // ------------------------------------------------- what a design may hold

    // -------------------------------------------- a picture off the edge

    [Theory]
    [InlineData(-500, -500, 100, 60, -50, -30)]     // off the top left: half of it stays
    [InlineData(5000, 5000, 100, 60, 710, 450)]     // off the bottom right
    [InlineData(-20, 470, 101, 61, -20, 449)]       // an odd size: the middle pixel stays on
    [InlineData(-51, 0, 101, 61, -50, 0)]
    [InlineData(5000, 5000, 101, 61, 709, 449)]     // and at the far edges, where the odd pixel rounds the other way
    [InlineData(300, 200, 100, 60, 300, 200)]       // on the menu: as it was
    public void A_picture_may_hang_off_an_edge_with_its_middle_on_the_menu_and_the_page_agrees(int left, int top, int wide, int high, int atLeft, int atTop)
    {
        // xniwo, 12 December 2026: a picture could not be put slightly off
        // the menu. What a project file says and what the page draws have to
        // be the same box, to the pixel.
        MenuDesign? design = MenuDesign.Read($"{{ \"pictures\": [ {{ \"file\": \"a.png\", \"left\": {left}, \"top\": {top}, \"width\": {wide}, \"height\": {high} }} ] }}");

        Assert.NotNull(design);
        Assert.Equal([new DesignPicture("a.png", atLeft, atTop, wide, high)], design.PicturesOrNone);
        Assert.Equal($"{{left:{atLeft},top:{atTop},width:{wide},height:{high}}}",
            Ask($"shown(aPicturesBox({{ left: {left}, top: {top}, width: {wide}, height: {high} }}))"));
    }

    [Fact]
    public void What_hangs_off_the_menu_is_cut_away_by_what_holds_the_pictures()
    {
        // The page that arranges does not end at the menu's edge as a disc's
        // window does: the picture ran out over the tools beside it. Cut by
        // what holds them all, the size of the menu, and not picture by
        // picture: a clip of a picture's own box is turned with it.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string drawn = File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("#pictures { position: absolute; left: 0; top: 0; width: 760px; height: 480px; overflow: hidden; }\n#pictures img { position: absolute; }", page, StringComparison.Ordinal);
        Assert.Contains("<div id=\"stage\">\n    <div id=\"pictures\"></div>", page, StringComparison.Ordinal);
        Assert.DoesNotContain(".style.clip", drawn, StringComparison.Ordinal);
        Assert.Contains("box = file ? aPicturesBox(picture) : null;", drawn, StringComparison.Ordinal);
    }

    // ----------------------------- the list, with a place on a game's screen

    private const string TwoLists = "{ list: { left: 40, top: 60, width: 200, height: 300 }, listOfAGame: { left: 300, top: 250, width: 160, height: 90 } }";

    [Fact]
    public void A_games_screen_may_have_a_box_of_its_own_for_the_list_and_the_page_agrees()
    {
        // xniwo, 13 December 2026: the one box held the games on the main
        // menu and Install on a game's screen, and sized for the first left
        // a large space between Install and Back on the second. The owner:
        // a place for each screen.
        MenuDesign? design = MenuDesign.Read("""{ "list": { "left": 40, "top": 60, "width": 200, "height": 300 }, "listOfAGame": { "left": 9999, "top": 9999, "width": 5, "height": 5 } }""");

        Assert.NotNull(design);
        Assert.Equal(new DesignList(40, 60, 200, 300), design.List);
        Assert.Equal(new DesignList(658, 442, 80, 38), design.ListOfAGame);
        Assert.Contains(
            "\"listOfAGame\":{\"left\":658,\"top\":442,\"width\":80,\"height\":38}",
            string.Concat(design.Written().Where(each => !char.IsWhiteSpace(each))),
            StringComparison.Ordinal);
        Assert.Equal(
            "{left:658,top:442,width:80,height:38}",
            Ask("shown(theDesignOf({ design: { list: { left: 40, top: 60, width: 200, height: 300 }, listOfAGame: { left: 9999, top: 9999, width: 5, height: 5 } } }, true).listOfAGame)"));
        Assert.NotEqual(design, design with { ListOfAGame = new DesignList(1, 1, 100, 100) });
    }

    [Fact]
    public void A_list_in_the_panel_has_no_box_on_a_games_screen_either()
    {
        MenuDesign? design = MenuDesign.Read("""{ "exit": { "left": 1, "top": 1, "width": 100 }, "listOfAGame": { "left": 300, "top": 250, "width": 160, "height": 90 } }""");

        Assert.NotNull(design);
        Assert.Null(design.ListOfAGame);
        Assert.DoesNotContain("listOfAGame", design.Written(), StringComparison.Ordinal);
        Assert.Equal("undefined", Ask("String(theDesignOf({ design: { listOfAGame: { left: 300, top: 250, width: 160, height: 90 } } }, true).listOfAGame)"));
        Assert.Equal("null", Ask("String(theListsBoxOn({ listOfAGame: { left: 1 } }, true))"));
        Assert.Equal("null", Ask("String(theListsBoxOn(null, true))"));
    }

    // ------------------------------------------------ a bar of the menu's own

    [Fact]
    public void A_design_may_have_a_bar_of_its_own_and_the_page_agrees()
    {
        // The owner, 13 December 2026: the bar "should be fully customizable
        // and be able to be moved anywhere".
        MenuDesign? design = MenuDesign.Read("""{ "bar": { "left": 300, "top": 80, "height": 240, "width": 10, "track": "#e8d9b0", "face": "#7A5A2E", "round": true } }""");

        Assert.NotNull(design);
        Assert.Equal(new DesignBar(300, 80, 240, 10, "#e8d9b0", "#7a5a2e", true), design.Bar);
        Assert.Contains(
            "\"bar\":{\"left\":300,\"top\":80,\"height\":240,\"width\":10,\"track\":\"#e8d9b0\",\"face\":\"#7a5a2e\",\"round\":true}",
            string.Concat(design.Written().Where(each => !char.IsWhiteSpace(each))),
            StringComparison.Ordinal);
        Assert.Equal(design, MenuDesign.Read(design.Written()));
        Assert.Equal(
            "{left:300,top:80,height:240,width:10,track:#E8D9B0,face:#7A5A2E,round:true}",
            Ask("shown(theDesignOf({ design: { bar: { left: 300, top: 80, height: 240, width: 10, track: '#e8d9b0', face: '#7A5A2E', round: true } } }, true).bar)"));
        Assert.NotEqual(design, design with { Bar = new DesignBar(1, 1, 100) });
        Assert.NotNull(new MenuDesign(Bar: new DesignBar(1, 1, 100)).OrNothingWhenPlain());
    }

    [Theory]
    // Said with nothing but where: as wide as it comes, in the colours of the page's own bar, square.
    [InlineData("""{ "left": 10, "top": 20, "height": 100 }""", 10, 20, 100, 12, "#060e11", "#1b2a30")]
    // Kept on the stage, no narrower, wider, shorter or longer than may be.
    [InlineData("""{ "left": 9999, "top": 9999, "height": 5, "width": 1 }""", 754, 440, 40, 6, "#060e11", "#1b2a30")]
    [InlineData("""{ "left": -5, "top": -5, "height": 9999, "width": 99 }""", 0, 0, 480, 30, "#060e11", "#1b2a30")]
    // A colour that is not one is the one it comes in.
    [InlineData("""{ "left": 10, "top": 20, "height": 100, "track": "red", "face": "url(x)" }""", 10, 20, 100, 12, "#060e11", "#1b2a30")]
    public void A_bar_is_kept_where_it_can_be_used(string said, int left, int top, int height, int width, string track, string face)
    {
        MenuDesign? design = MenuDesign.Read("{ \"bar\": " + said + " }");

        Assert.NotNull(design);
        Assert.Equal(new DesignBar(left, top, height, width, track, face), design.Bar);
        Assert.DoesNotContain("round", design.Written(), StringComparison.Ordinal);
        Assert.Equal(
            $"{left},{top},{height},{width},{track.ToUpperInvariant()},{face.ToUpperInvariant()},false",
            Ask("(function () { var b = theDesignOf({ design: { bar: " + said + " } }, true).bar; return [b.left, b.top, b.height, b.width, b.track, b.face, b.round].join(','); }())"));
    }

    [Fact]
    public void A_design_that_says_nothing_of_a_bar_has_none()
    {
        MenuDesign? design = MenuDesign.Read("""{ "exit": { "left": 1, "top": 1, "width": 100 }, "bar": "yes" }""");

        Assert.NotNull(design);
        Assert.Null(design.Bar);
        Assert.DoesNotContain("bar", design.Written(), StringComparison.Ordinal);
        Assert.Equal("null", Ask("String(theDesignOf({ design: { exit: { left: 1, top: 1, width: 100 } } }, true).bar)"));
        Assert.Equal("null", Ask("String(theDesignOf({ design: { bar: 'yes' } }, true).bar)"));
        Assert.Equal("[]", Ask("'[' + theRulesTheBarWears(theDesignOf({ design: { exit: { left: 1, top: 1, width: 100 } } }, true)) + theRulesTheBarWears(null) + ']'"));
    }

    [Fact]
    public void A_design_may_say_how_its_install_bar_looks_and_the_page_agrees()
    {
        // The owner, 18 December 2026: the progress bar "should be
        // customizable in arrange menu".
        MenuDesign? design = MenuDesign.Read("""{ "progress": { "fill": "#7A5A2E", "track": "#e8d9b0", "height": 8, "round": true } }""");

        Assert.NotNull(design);
        Assert.Equal(new DesignProgress("#7a5a2e", "#e8d9b0", 8, true), design.Progress);
        Assert.Contains(
            "\"progress\":{\"fill\":\"#7a5a2e\",\"track\":\"#e8d9b0\",\"height\":8,\"round\":true}",
            string.Concat(design.Written().Where(each => !char.IsWhiteSpace(each))),
            StringComparison.Ordinal);
        Assert.Equal(design, MenuDesign.Read(design.Written()));
        Assert.Equal(
            "{fill:#7A5A2E,track:#E8D9B0,height:8,round:true}",
            Ask("shown(theDesignOf({ design: { progress: { fill: '#7A5A2E', track: '#e8d9b0', height: 8, round: true } } }, true).progress)"));
        Assert.NotEqual(design, design with { Progress = new DesignProgress() });
        Assert.NotEqual(design, design with { Progress = null });
        Assert.NotNull(new MenuDesign(Progress: new DesignProgress()).OrNothingWhenPlain());

        // A DiscWright from before it reads the design and draws the bar as
        // it always came, so the design does not ask for the newer format.
        Assert.Equal(1, design.TheFormatItNeeds);
        Assert.Equal("1", Ask("theFormatADesignNeeds({ progress: { fill: '#7A5A2E', track: '#E8D9B0', height: 8, round: true } })"));

        // And arranging it alone does not move the message out of its corner.
        Assert.Equal("corner", Ask("theDesignOf({ design: { progress: { height: 8 } } }, true).lineIn"));
    }

    [Theory]
    // Said with nothing: the bar as it always came.
    [InlineData("{ }", "#00bec8", "#1a2429", 4)]
    // No thinner or thicker than may be.
    [InlineData("""{ "height": 1 }""", "#00bec8", "#1a2429", 2)]
    [InlineData("""{ "height": 99 }""", "#00bec8", "#1a2429", 16)]
    [InlineData("""{ "height": 16 }""", "#00bec8", "#1a2429", 16)]
    [InlineData("""{ "height": 2 }""", "#00bec8", "#1a2429", 2)]
    // A colour that is not one is the one it comes in, each on its own.
    [InlineData("""{ "fill": "red", "track": "#102030" }""", "#00bec8", "#102030", 4)]
    [InlineData("""{ "fill": "#A0B0C0", "track": "url(x)" }""", "#a0b0c0", "#1a2429", 4)]
    public void An_install_bar_is_kept_to_what_can_be_drawn(string said, string fill, string track, int height)
    {
        MenuDesign? design = MenuDesign.Read("{ \"progress\": " + said + " }");

        Assert.NotNull(design);
        Assert.Equal(new DesignProgress(fill, track, height), design.Progress);
        Assert.DoesNotContain("round", design.Written(), StringComparison.Ordinal);
        Assert.Equal(
            $"{fill.ToUpperInvariant()},{track.ToUpperInvariant()},{height},false",
            Ask("(function () { var b = theDesignOf({ design: { progress: " + said + " } }, true).progress; return [b.fill, b.track, b.height, b.round].join(','); }())"));
    }

    [Fact]
    public void A_design_that_says_nothing_of_the_install_bar_leaves_it_as_it_came()
    {
        MenuDesign? design = MenuDesign.Read("""{ "exit": { "left": 1, "top": 1, "width": 100 }, "progress": "yes" }""");

        Assert.NotNull(design);
        Assert.Null(design.Progress);
        Assert.DoesNotContain("progress", design.Written(), StringComparison.Ordinal);
        Assert.Equal("null", Ask("String(theDesignOf({ design: { exit: { left: 1, top: 1, width: 100 } } }, true).progress)"));
        Assert.Equal("null", Ask("String(theDesignOf({ design: { progress: 'yes' } }, true).progress)"));
        Assert.Equal(
            "[]",
            Ask("'[' + theRulesTheInstallBarWears(theDesignOf({ design: { exit: { left: 1, top: 1, width: 100 } } }, true)) + theRulesTheInstallBarWears(null) + ']'"));

        // The page's own rules are then the only ones, in the colours it always had.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Contains("#restoreBar { margin-top: 18px; height: 4px; background: #1A2429; }", page, StringComparison.Ordinal);
        Assert.Contains("#restoreBarIn { height: 4px; width: 0; background: #00BEC8; }", page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_install_bar_is_drawn_in_the_colours_thickness_and_ends_the_design_says()
    {
        Assert.Equal(
            "#restoreBar { height: 8px; background: #E8D9B0; font-size: 1px; overflow: hidden; } | #restoreBarIn { height: 8px; background: #7A5A2E; } |",
            Ask("theRulesTheInstallBarWears(theDesignOf({ design: { progress: { fill: '#7a5a2e', track: '#e8d9b0', height: 8 } } }, true)).split('\\n').join(' | ')"));

        // Round ends are half its thickness, an odd one rounded up.
        Assert.Equal(
            "#restoreBar { height: 7px; background: #1A2429; font-size: 1px; overflow: hidden; border-radius: 4px; } | #restoreBarIn { height: 7px; background: #00BEC8; border-radius: 4px; } |",
            Ask("theRulesTheInstallBarWears(theDesignOf({ design: { progress: { height: 7, round: true } } }, true)).split('\\n').join(' | ')"));

        // Neither rule says how far it is filled or whether it shows: the
        // page's own script sets those as a game installs.
        Assert.Equal("no", Ask("/width|display/.test(theRulesTheInstallBarWears({ progress: { fill: '#000000', track: '#FFFFFF', height: 4, round: true } })) ? 'yes' : 'no'"));

        // Written with the rest of what a design draws, after them.
        string script = File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("+ theRulesTheBarWears(DESIGN)\n                + theRulesTheGamesButtonsWear(DESIGN, theHeadingsInk()) + theRulesOfTheButtonsShadow(DESIGN, theHeadingsInk())\n                + theRulesTheInstallBarWears(DESIGN)", script, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_disc_is_told_of_its_install_bar()
    {
        string disc = await ADiscWith(new MenuDesign(Progress: new DesignProgress("#7a5a2e", "#e8d9b0", 8, true)), noFrame: true);
        string menu = File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta"));

        Assert.Contains("progress: {fill: \"#7a5a2e\", track: \"#e8d9b0\", height: 8, round: true}", menu, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(disc, "AUTORUN", "design.js")));

        string square = File.ReadAllText(Path.Combine(await ADiscWith(new MenuDesign(Progress: new DesignProgress()), noFrame: true), "AUTORUN", "menu.hta"));

        Assert.Contains("progress: {fill: \"#00bec8\", track: \"#1a2429\", height: 4}", square, StringComparison.Ordinal);
    }

    [Fact]
    public void The_install_bar_is_drawn_part_full_while_the_message_is_chosen_and_put_away_after()
    {
        // A menu at rest shows no bar, so there would be nothing to look at
        // while its colours are chosen.
        Assert.Equal(
            "block 60% | none 0",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var first; arranging.part = 'line'; edShowTheLineWhileItIsChosen();"
                + " first = things.restoreBar.style.display + ' ' + things.restoreBarIn.style.width;"
                + " arranging.part = 'panel'; edShowTheLineWhileItIsChosen();"
                + " return first + ' | ' + things.restoreBar.style.display + ' ' + things.restoreBarIn.style.width;"));

        // Chosen again it is not started over, and once put away it is left
        // alone: a game installing in a menu tried from here has the bar then.
        Assert.Equal(
            "block 61% block 0",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var first; arranging.part = 'line'; edShowTheLineWhileItIsChosen(); things.restoreBarIn.style.width = '61%'; edShowTheLineWhileItIsChosen();"
                + " first = things.restoreBar.style.display + ' ' + things.restoreBarIn.style.width;"
                + " arranging.part = 'exit'; edShowTheLineWhileItIsChosen(); things.restoreBar.style.display = 'block'; arranging.part = 'panel'; edShowTheLineWhileItIsChosen();"
                + " return first + ' ' + things.restoreBar.style.display + ' ' + things.restoreBarIn.style.width;"));
    }

    [Fact]
    public void The_install_bars_tools_are_with_the_messages_and_change_the_design()
    {
        // Untouched, the design says nothing of it, whatever is looked at.
        // The first thing changed gives it the rest as it comes.
        Assert.Equal(
            "undefined | pressed | {fill:#00BEC8,track:#1A2429,height:4,round:true}",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var before, did; edChoose('line'); before = String(theDesign().progress);"
                + " did = pressTheButton('Round');"
                + " return before + ' | ' + did + ' | ' + shown(theDesign().progress);"));

        // A swatch, a colour typed, one that is no colour, thicker and thinner, the ends.
        Assert.Equal(
            "{fill:#FF0000,track:#1A2429,height:4,round:false}"
            + " {fill:#FF0000,track:#00FF00,height:4,round:false}"
            + " {fill:#FF0000,track:#00FF00,height:4,round:false}"
            + " {fill:#FF0000,track:#00FF00,height:6,round:false}"
            + " {fill:#FF0000,track:#00FF00,height:5,round:true}",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var a, b, c, d; edChoose('line'); edColour('progress.fill', '#FF0000'); a = shown(theDesign().progress);"
                + " typed('progress.track', '#00ff00'); b = shown(theDesign().progress);"
                + " typed('progress.fill', 'red'); typed('progress.height', '9'); c = shown(theDesign().progress);"
                + " pressTheButton('+'); pressTheButton('+'); d = shown(theDesign().progress);"
                + " pressTheButton('&#8211;'); pressTheButton('Round');"
                + " return a + ' ' + b + ' ' + c + ' ' + d + ' ' + shown(theDesign().progress);"));

        // No thicker or thinner than may be, however often it is pressed.
        Assert.Equal(
            "16 2",
            AskOfAMenuStoodInFor("chooser", 28, "{ progress: { height: 15 } }",
                "var most, at; edChoose('line'); for (at = 0; at < 5; at++) { edStep('progress.height', 1); } most = theDesign().progress.height;"
                + " for (at = 0; at < 30; at++) { edStep('progress.height', -1); }"
                + " return most + ' ' + theDesign().progress.height;"));

        // Put back, the design says nothing of it again, and what is saved says so too.
        Assert.Equal(
            "true pressed null no button says The usual bar false",
            AskOfAMenuStoodInFor("chooser", 28, "{ progress: { fill: '#112233', round: true } }",
                "var had, did; edChoose('line'); had = theDesignWritten(theDesign()).indexOf('\"progress\"') !== -1;"
                + " did = pressTheButton('The usual bar');"
                + " return had + ' ' + did + ' ' + String(theDesign().progress) + ' ' + pressTheButton('The usual bar') + ' '"
                + " + (theDesignWritten(theDesign()).indexOf('progress') !== -1);"));

        // The tools are drawn under the message's, whichever way the message rests, and nowhere else.
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("    return html + edTheInstallBarsTools(design);\n}\n\nfunction edExitsOwn(design) {", editor, StringComparison.Ordinal);
        Assert.Equal(2, editor.Split("edTheInstallBarsTools(").Length - 1);
        Assert.Equal(
            "true true false",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var inCorner, apart; edChoose('line'); inCorner = theTools().indexOf('<h3>The install bar</h3>') !== -1;"
                + " edDo(function (d) { d.line = { left: 40, top: 300, width: 300 }; }); apart = theTools().indexOf('<h3>The install bar</h3>') !== -1;"
                + " edChoose('panel');"
                + " return inCorner + ' ' + apart + ' ' + (theTools().indexOf('<h3>The install bar</h3>') !== -1);"));
    }

    [Fact]
    public void What_is_saved_while_arranging_carries_the_install_bar_to_this_program()
    {
        string saved = AskOfAMenuStoodInFor("chooser", 28, "{}",
            "edChoose('line'); edColour('progress.fill', '#B8743A'); edColour('progress.track', '#3A1A0E'); edStep('progress.height', 2); pressTheButton('Round');"
            + " return theDesignWritten(theDesign());");

        Assert.Equal(new DesignProgress("#b8743a", "#3a1a0e", 6, true), MenuDesign.Read(saved)!.Progress);
    }

    [Fact]
    public async Task A_disc_is_told_of_its_bar()
    {
        string disc = await ADiscWith(new MenuDesign(Bar: new DesignBar(300, 80, 240, 10, "#e8d9b0", "#7a5a2e", true)), noFrame: true);
        string menu = File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta"));

        Assert.Contains("bar: {left: 300, top: 80, height: 240, width: 10, track: \"#e8d9b0\", face: \"#7a5a2e\", round: true}", menu, StringComparison.Ordinal);

        string square = File.ReadAllText(Path.Combine(await ADiscWith(new MenuDesign(Bar: new DesignBar(300, 80, 240)), noFrame: true), "AUTORUN", "menu.hta"));

        Assert.Contains("bar: {left: 300, top: 80, height: 240, width: 12, track: \"#060e11\", face: \"#1b2a30\"}", square, StringComparison.Ordinal);
    }

    [Theory]
    // A list showing 200 of 800, in a bar 240 long: a slider of a quarter, at the top, half way, and the end.
    [InlineData(240, 200, 800, 0, "0 60")]
    [InlineData(240, 200, 800, 300, "90 60")]
    [InlineData(240, 200, 800, 600, "180 60")]
    // Moved further than there is, or less than nothing: at an end.
    [InlineData(240, 200, 800, 9999, "180 60")]
    [InlineData(240, 200, 800, -50, "0 60")]
    // Never too small to take hold of.
    [InlineData(240, 40, 4000, 0, "0 18")]
    [InlineData(240, 40, 4000, 3960, "222 18")]
    // Nor longer than its bar.
    [InlineData(40, 399, 400, 1, "0 40")]
    // A list that shows all it holds has nothing to slide.
    [InlineData(240, 200, 200, 0, "none")]
    [InlineData(240, 200, 150, 0, "none")]
    [InlineData(240, 0, 800, 0, "none")]
    [InlineData(0, 200, 800, 0, "none")]
    public void The_slider_is_as_much_of_the_bar_as_the_list_shows_and_as_far_down_it(int bar, int shows, int all, int at, string slider)
    {
        Assert.Equal(slider, Ask($"(function () {{ var s = whereTheSliderIs({bar}, {shows}, {all}, {at}); return s ? s.top + ' ' + s.height : 'none'; }}())"));
    }

    [Theory]
    // Buttons 47 apart, 200 showing of 800: the slider half way is 300 down, which is 282 on a whole button.
    [InlineData(240, 60, 90, 200, 800, 47, "282")]
    [InlineData(240, 60, 0, 200, 800, 47, "0")]
    // Near the end is the end, and not the last whole button short of it.
    [InlineData(240, 60, 180, 200, 800, 47, "600")]
    [InlineData(240, 60, 175, 200, 800, 47, "600")]
    [InlineData(240, 60, 170, 200, 800, 47, "564")]
    // Dragged past either end.
    [InlineData(240, 60, -40, 200, 800, 47, "0")]
    [InlineData(240, 60, 900, 200, 800, 47, "600")]
    // No buttons to measure: to the pixel.
    [InlineData(240, 60, 90, 200, 800, 0, "300")]
    // Nothing to scroll, or a slider as long as its bar.
    [InlineData(240, 60, 90, 200, 200, 47, "0")]
    [InlineData(240, 240, 0, 200, 800, 47, "0")]
    public void A_slider_dragged_leaves_the_list_on_a_whole_button(int bar, int sliderHigh, int sliderTop, int shows, int all, int step, string leaves)
    {
        Assert.Equal(leaves, Ask($"String(whereASliderLeavesAList({bar}, {sliderHigh}, {sliderTop}, {shows}, {all}, {step}))"));
    }

    [Fact]
    public void A_slider_put_where_a_list_is_leaves_the_list_where_it_was()
    {
        // Every whole button of a list of 20, 47 apart, showing four of them.
        for (int row = 0; row <= 16; row++)
        {
            Assert.Equal(
                (row * 47).ToString(System.Globalization.CultureInfo.InvariantCulture),
                Ask($"(function () {{ var s = whereTheSliderIs(300, 188, 940, {row * 47}); return String(whereASliderLeavesAList(300, s.height, s.top, 188, 940, 47)); }}())"));
        }
    }

    [Theory]
    // Above the slider a page up, below it a page down: four whole buttons of 47 in 200.
    [InlineData(10, 90, 60, 200, 47, "-4")]
    [InlineData(89, 90, 60, 200, 47, "-4")]
    [InlineData(150, 90, 60, 200, 47, "4")]
    [InlineData(239, 90, 60, 200, 47, "4")]
    // On the slider itself, none: that takes hold of it.
    [InlineData(90, 90, 60, 200, 47, "0")]
    [InlineData(149, 90, 60, 200, 47, "0")]
    // Never less than one, on a list that shows less than a button or has none to measure.
    [InlineData(10, 90, 60, 30, 47, "-1")]
    [InlineData(200, 90, 60, 200, 0, "1")]
    public void A_press_on_the_bar_turns_a_page_of_whole_buttons(int pressed, int sliderTop, int sliderHigh, int shows, int step, string turns)
    {
        Assert.Equal(turns, Ask($"String(howManyButtonsAPressOnTheBarTurns({pressed}, {sliderTop}, {sliderHigh}, {shows}, {step}))"));
    }

    [Fact]
    public void A_bar_of_the_menus_own_takes_windows_bar_off_every_list_and_is_drawn_where_it_was_put()
    {
        string rules = Ask("theRulesTheBarWears(theDesignOf({ design: { bar: { left: 300, top: 80, height: 240, width: 10, track: '#E8D9B0', face: '#7A5A2E' } } }, true)).replace(/\\n/g, '|')");

        Assert.Equal(
            "#gameList, #addOns, #underAll { overflow-y: hidden !important; }|"
            + "#bar { position: absolute; left: 300px; top: 80px; width: 10px; height: 240px; background: #E8D9B0; z-index: 6; display: none; font-size: 1px; overflow: hidden; }|"
            + "#barSlider { position: absolute; left: 0; top: 0; width: 10px; height: 18px; background: #7A5A2E; font-size: 1px; cursor: default; }|"
            + "#barSlider:hover, #barSlider.held { background: #927854; }|",
            rules);

        // Round ends are half its width, and a light slider goes darker under the pointer.
        string round = Ask("theRulesTheBarWears(theDesignOf({ design: { bar: { left: 300, top: 80, height: 240, width: 9, track: '#102030', face: '#E0E0E0', round: true } } }, true))");

        Assert.Equal(2, System.Text.RegularExpressions.Regex.Count(round, "border-radius: 5px;"));
        Assert.Contains("#barSlider:hover, #barSlider.held { background: #B8B8B8; }", round, StringComparison.Ordinal);
    }

    [Fact]
    public void The_menu_draws_its_bar_keeps_it_up_and_does_not_drag_the_window_by_it()
    {
        string script = File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string menu = File.ReadAllText(TheMenusFiles.AsBuilt("menu.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("+ theRulesTheOtherButtonsFollow(DESIGN, howMuchOfASmallButtonIsDrawn()) + theRulesTheSmallButtonsWear(DESIGN, howMuchOfASmallButtonIsDrawn()) + theRulesTheBarWears(DESIGN)\n", script, StringComparison.Ordinal);
        Assert.Contains("    placeTheWindowsButtons();\n    theBarIsThere();", script, StringComparison.Ordinal);
        Assert.Contains("design.bar = theBarOf(given.bar);", script, StringComparison.Ordinal);

        // Kept up when a list scrolls, and a few times a second for everything nothing tells it of.
        Assert.Contains("list.attachEvent(\"onscroll\", theBarKeepsUp);", script, StringComparison.Ordinal);
        Assert.Contains("window.setInterval(theBarKeepsUp, 300);", script, StringComparison.Ordinal);

        // A press on it is not a press on the picture, which moves a menu with no frame.
        Assert.Contains("|| String(node.id || \"\") === \"bar\") {", menu, StringComparison.Ordinal);
        Assert.Equal("true true false", Ask("isSomethingToPress({ id: 'bar' }) + ' ' + isSomethingToPress({ id: 'barSlider', parentNode: { id: 'bar' } }) + ' ' + isSomethingToPress({ id: 'stage' })"));

        // While somebody arranges, the bar is a part to move and not a bar to press.
        Assert.Contains("typeof ARRANGING !== \"undefined\" && ARRANGING) {\n        return false;", script, StringComparison.Ordinal);
    }

    [Fact]
    public void The_bar_moves_the_first_list_showing_that_holds_more_than_it_shows()
    {
        const string Page = "(function () { var lists = { gameList: { offsetHeight: 0, scrollHeight: 900, clientHeight: 200 },"
            + " addOns: { offsetHeight: 120, scrollHeight: 120, clientHeight: 120 }, underAll: { offsetHeight: 90, scrollHeight: 300, clientHeight: 90, name: 'under' } };"
            + " document = { getElementById: function (id) { return lists[id] || null; } }; THE_LISTS_THAT_SCROLL = ['gameList', 'addOns', 'underAll'];";

        // The games are not showing, the add-ons show all they hold: the buttons under them.
        Assert.Equal("under", Ask(Page + " return theListTheBarMoves().name; }())"));
        Assert.Equal("null", Ask(Page + " lists.underAll.scrollHeight = 90; return String(theListTheBarMoves()); }())"));
    }

    // ------------------------------------------------ the bar as a part of the page

    private const string ABar = "{ left: 300, top: 80, height: 240, width: 10, track: '#E8D9B0', face: '#7A5A2E', round: true }";

    [Fact]
    public void A_bar_of_its_own_is_written_into_the_design_and_goes_with_a_template_and_with_the_panel()
    {
        // Left out of what the page writes, the first bar anybody placed was
        // on the page and gone from Try it: seen on the test machine.
        Assert.Contains(
            "\"bar\":{\"left\":300,\"top\":80,\"height\":240,\"width\":10,\"track\":\"#E8D9B0\",\"face\":\"#7A5A2E\",\"round\":true}",
            Ask("theDesignWritten(theDesignOf({ design: { bar: " + ABar + " } }, true)).replace(/\\s+/g, '')"),
            StringComparison.Ordinal);
        Assert.DoesNotContain("bar", Ask("theDesignWritten(theDesignOf({ design: { exit: { left: 1, top: 1, width: 100 } } }, true))"), StringComparison.Ordinal);

        const string Dressed = "{ bar: " + ABar + ", buttons: { colour: '#102030' }, panel: { left: 10, top: 10, width: 200, height: 200 } }";

        Assert.Equal(
            "true true false",
            Ask("(function () { var d = theDesignOf({ design: " + Dressed + " }, true);"
                + " return !!whatAFileSays(aPartToKeep(d, 'template').text).bar + ' ' + !!whatAFileSays(aPartToKeep(d, 'panel').text).bar"
                + " + ' ' + !!whatAFileSays(aPartToKeep(d, 'buttons').text).bar; }())"));
    }

    [Theory]
    // Buttons ending at 686, a list from 120 and 235 tall: the bar Windows draws is 17 wide at the end of the 22 kept beside them.
    [InlineData(686, 120, 235, "691,120,17,235")]
    [InlineData(240, 60, 300, "245,60,17,300")]
    public void The_lists_own_bar_stands_at_the_end_of_the_room_kept_beside_its_buttons(int buttonsRight, int top, int high, string box)
    {
        Assert.Equal(box, Ask($"(function () {{ var b = whereAListsOwnBarStands({buttonsRight}, {top}, {high}, BESIDE_THE_BUTTONS, A_LISTS_BAR_IS); return [b.left, b.top, b.width, b.height].join(','); }}())"));
    }

    [Theory]
    // A panel given a colour: the bar starts in what the list's own wore on it.
    [InlineData("{ panel: { left: 490, top: 40, width: 250, height: 400, colour: '#E8D9B0', opacity: 58 } }", "#E8D9B0 #B5A989")]
    [InlineData("{ panel: { left: 490, top: 40, width: 250, height: 400, colour: '#2B0F14', opacity: 100 } }", "#2B0F14 #5A4448")]
    // The panel as it comes, one that does not show, and none: the page's own.
    [InlineData("{ panel: { left: 490, top: 40, width: 250, height: 400, colour: '#060E11', opacity: 58 } }", "#060E11 #1B2A30")]
    [InlineData("{ panel: { left: 490, top: 40, width: 250, height: 400, colour: '#E8D9B0', opacity: 0 } }", "#060E11 #1B2A30")]
    [InlineData("{ exit: { left: 1, top: 1, width: 100 } }", "#060E11 #1B2A30")]
    public void A_bar_given_a_place_starts_in_the_colours_the_lists_own_wore(string design, string colours)
    {
        Assert.Equal(colours, Ask("(function () { var c = theColoursABarComesIn(theDesignOf({ design: " + design + " }, true)); return c.track + ' ' + c.face; }())"));
        Assert.Equal("#060E11 #1B2A30", Ask("(function () { var c = theColoursABarComesIn(null); return c.track + ' ' + c.face; }())"));
    }

    [Fact]
    public void The_page_treats_the_bar_as_a_part_that_moves_stretches_and_goes_back_beside_the_list()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string script = File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Moved, stretched, and let go beside the list it is the list's own again.
        Assert.Contains("|| part === \"line\" || part === \"list\" || part === \"bar\" || !!edIconNamed(part);", editor, StringComparison.Ordinal);
        Assert.Contains("return part === \"panel\" || part === \"list\" || part === \"bar\" || part === \"line\" || part.indexOf(\"picture\") === 0;", editor, StringComparison.Ordinal);
        Assert.Contains("var THE_PARTS_THAT_GO_BACK = { heading: 1, list: 1, actions: 1, exit: 1, line: 1, bar: 1 };", editor, StringComparison.Ordinal);

        // Judged by where the drag would have it: a bar wider than the list's own is stopped short of there by the menu's edge.
        Assert.Contains("isNearWhereItCameFrom(part === \"bar\" ? { left: held.box.left + dx, top: held.box.top + dy } : box, held.home);", editor, StringComparison.Ordinal);

        // Shown what it comes back to, and told so.
        Assert.Contains("lines = part === \"bar\" && others ? whatLinesUp(box, edBoxesOf(others)) : null;", editor, StringComparison.Ordinal);
        Assert.Contains("<b>Back beside the list</b>", editor, StringComparison.Ordinal);

        // Taken hold of where Windows draws it, while a list has one, and wherever the design put it.
        Assert.Contains("if ((theDesign().bar || edIsChosen(\"bar\") || theListTheBarMoves()) && isIn(edTheBar(), x, y)) { return \"bar\"; }", editor, StringComparison.Ordinal);
        Assert.True(
            editor.IndexOf("isIn(edTheBar(), x, y)) { return \"bar\"; }", StringComparison.Ordinal)
                < editor.IndexOf("isIn(edTheList(), x, y)) { return \"list\"; }", StringComparison.Ordinal));
        Assert.Contains("return bar ? { left: bar.left, top: bar.top, width: bar.width, height: bar.height } : edWhereTheListsBarComes();", editor, StringComparison.Ordinal);

        // Never narrower or wider than a bar may be, never shorter, and it keeps what it wore.
        Assert.Contains("width: Math.max(BAR_NARROWEST, Math.min(BAR_WIDEST, box.width)),\n            track: was.track, face: was.face, round: was.round === true", editor, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, dy, BAR_NARROWEST, BAR_SHORTEST, false,", editor, StringComparison.Ordinal);

        // Made where the list's own stands, in the colours that one wore.
        Assert.Contains("wears = theColoursABarComesIn(design);", editor, StringComparison.Ordinal);
        Assert.Contains("comes = edWhereTheListsBarComes() ||", editor, StringComparison.Ordinal);

        // Among the parts, with tools of its own, checked with the rest, and lined up with by the others.
        Assert.Contains("edPartRow(\"bar\", \"List's bar\", design.bar ? \"on its own\" : \"beside the list\")", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"Back beside the list\", \"edDo(function (d) { d.bar = null; })\")", editor, StringComparison.Ordinal);
        Assert.Contains("if (theDesign().bar) {\n        parts.push({ name: \"bar\", box: edTheBar() });\n    }", editor, StringComparison.Ordinal);
        Assert.Contains("if (design.bar) { there(\"bar\", edTheBar()); }", editor, StringComparison.Ordinal);
        Assert.Contains("if (name === \"bar\") { return make ? edBarOf(design) : design.bar || theColoursABarComesIn(design); }", editor, StringComparison.Ordinal);

        // And while somebody arranges it is there to be moved, whatever the disc holds.
        Assert.Contains("if (!to && DESIGN && DESIGN.bar && typeof ARRANGING !== \"undefined\" && ARRANGING) {\n        to = { top: 0, height: Math.round(DESIGN.bar.height * 0.4) };", script, StringComparison.Ordinal);
    }

    // ------------------------------------------------ a picture turned by hand

    // A picture 100 by 60 with its middle at 300, 200.
    private const string APictureToTurn = "{ left: 250, top: 170, width: 100, height: 60 }";

    [Theory]
    // Straight up is not turned, and round by the clock from there.
    [InlineData(300, 100, false, "0")]
    [InlineData(400, 200, false, "90")]
    [InlineData(300, 300, false, "180")]
    [InlineData(200, 200, false, "270")]
    [InlineData(400, 100, false, "45")]
    [InlineData(200, 100, false, "315")]
    // Within four of a fifteenth, it is the fifteenth: 86 and 94 are 90, 33 is 30.
    [InlineData(400, 193, false, "90")]
    [InlineData(400, 207, false, "90")]
    [InlineData(365, 100, false, "30")]
    // Just short of straight up comes round to 0 and not to 360.
    [InlineData(295, 100, false, "0")]
    // Five away is left where it is.
    [InlineData(400, 191, false, "85")]
    // Freely, nothing pulls.
    [InlineData(400, 193, true, "86")]
    [InlineData(295, 100, true, "357")]
    // On the middle there is no direction.
    [InlineData(300, 200, false, "null")]
    [InlineData(301, 201, true, "null")]
    public void A_picture_is_turned_to_where_its_handle_is_dragged(int x, int y, bool freely, string turned)
    {
        // The owner, 13 December 2026: a handle to drag, beside the quarters
        // and the number.
        Assert.Equal(turned, Ask($"String(howFarAPictureIsTurnedTo({APictureToTurn}, {x}, {y}, {(freely ? "true" : "false")}))"));
    }

    [Theory]
    // 22 off the top of a picture nobody turned, and round its middle with the turn.
    [InlineData(APictureToTurn, "0", "300,148")]
    [InlineData(APictureToTurn, "90", "352,200")]
    [InlineData(APictureToTurn, "180", "300,252")]
    [InlineData(APictureToTurn, "270", "248,200")]
    [InlineData(APictureToTurn, "undefined", "300,148")]
    // Never off the menu, where it could not be taken hold of.
    [InlineData("{ left: 250, top: 0, width: 100, height: 60 }", "0", "300,6")]
    [InlineData("{ left: 700, top: 170, width: 100, height: 60 }", "90", "754,200")]
    [InlineData("{ left: 250, top: 440, width: 100, height: 60 }", "180", "300,474")]
    [InlineData("{ left: -40, top: 170, width: 60, height: 60 }", "270", "6,200")]
    public void The_turning_handle_stands_off_the_picture_and_goes_round_with_it(string box, string turned, string where)
    {
        Assert.Equal(where, Ask($"(function () {{ var to = whereTheTurningHandleIs({box}, {turned}, 760, 480); return to.x + ',' + to.y; }}())"));
    }

    [Fact]
    public void The_handle_dragged_from_where_it_stands_leaves_the_picture_as_it_is()
    {
        // Taken hold of and not moved round, whatever the turn, pulled or not.
        foreach (int turned in new[] { 0, 15, 45, 90, 137, 180, 222, 270, 300, 345, 359 })
        {
            Assert.Equal(
                turned.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Ask($"(function () {{ var box = {{ left: 200, top: 100, width: 200, height: 200 }}, to = whereTheTurningHandleIs(box, {turned}, 760, 480); return String(howFarAPictureIsTurnedTo(box, to.x, to.y, true)); }}())"));
        }
    }

    [Fact]
    public void The_page_has_a_handle_that_turns_a_picture_or_the_heading()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string place = editor[editor.IndexOf("function edPlaceTheTurningHandle(box) {", StringComparison.Ordinal)..];
        place = place[..place.IndexOf("\n}\n", StringComparison.Ordinal)];
        string turn = editor[editor.IndexOf("function edTurnThePartInHand(held, at) {", StringComparison.Ordinal)..];
        turn = turn[..turn.IndexOf("\n}\n", StringComparison.Ordinal)];

        // A handle like the rest, so a press on it is taken as theirs is.
        Assert.Contains("<div class=\\\"edHandle\\\" id=\\\"edHturn\\\"", editor, StringComparison.Ordinal);
        Assert.Contains("    edPlaceTheTurningHandle(box);\n}", editor, StringComparison.Ordinal);

        // Hidden for everything that is not turned.
        Assert.Contains("if (!it) {\n        h.style.display = \"none\";\n        return;\n    }", place, StringComparison.Ordinal);
        Assert.Contains("to = whereTheTurningHandleIs(box, it.of[it.name], STAGE_WIDE, STAGE_HIGH);", place, StringComparison.Ordinal);

        // Dragged, it turns and stretches nothing; Alt turns freely.
        Assert.Contains("    if (held.handle === \"turn\") {\n        edTurnThePartInHand(held, at);\n        return;\n    }", editor, StringComparison.Ordinal);
        Assert.Contains("howFarAPictureIsTurnedTo(held.box, at.x, at.y, window.event.altKey)", turn, StringComparison.Ordinal);
        Assert.Contains("if (turned === null) {\n        return;\n    }", turn, StringComparison.Ordinal);

        // A picture turned back to upright is written as one never turned.
        Assert.Contains("if (turned === 0) {\n        delete it.of[it.name];\n    } else {\n        it.of[it.name] = turned;\n    }", turn, StringComparison.Ordinal);

        // What was said while it turned is not left on the page.
        Assert.Contains("if (held.handle === \"turn\") {\n            arranging.note = \"\";\n        }", editor, StringComparison.Ordinal);
    }

    // ------------------------------------------------ the other buttons

    private const string CreamButtons = "{ height: 38, gap: 9, align: 'left', colour: '#D8C596', opacity: 85, edge: '#7A5A2E' }";

    private string TheOtherButtons(string design, int drawn = 85) =>
        Ask($"theRulesTheOtherButtonsFollow(theDesignOf({{ design: {design} }}), {drawn}).replace(/\\n/g, '|')");

    [Fact]
    public void The_button_to_press_next_takes_the_colour_a_design_gave_the_buttons()
    {
        // Seen on 13 December 2026 on the first light templates: a cream menu
        // whose Install stayed dark teal with white letters.
        string rules = TheOtherButtons($"{{ buttons: {CreamButtons} }}");

        Assert.StartsWith(
            ".btn.next { background: #BAA981; background: rgba(186, 169, 129, 0.85); border-color: #27231B; color: #27231B; }|",
            rules,
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_button_to_press_next_is_never_fainter_than_seventy_in_a_hundred()
    {
        string rules = TheOtherButtons("{ buttons: { height: 38, gap: 9, align: 'left', colour: '#14263E', opacity: 20, edge: '#4E78A8' } }");

        // A dark button goes towards white, and stands out however faint the rest are.
        Assert.StartsWith(
            ".btn.next { background: #354459; background: rgba(53, 68, 89, 0.70); border-color: #D5D8DC; color: #D5D8DC; }|",
            rules,
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_button_that_cannot_be_pressed_fades_towards_the_buttons_colour()
    {
        Assert.Contains(
            "|.btn.dead { background: #D8C596; background: rgba(216, 197, 150, 0.18); border-color: #BAA981; color: #82765A; }|",
            TheOtherButtons($"{{ buttons: {CreamButtons} }}"),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("mute")]
    [InlineData("sums")]
    [InlineData("discManual")]
    [InlineData("discExtras")]
    [InlineData("openDisc")]
    [InlineData("tuck")]
    [InlineData("shut")]
    public void Every_small_button_takes_the_buttons_colour_its_edge_and_letters_that_read_on_it(string id)
    {
        string rules = TheOtherButtons($"{{ buttons: {CreamButtons} }}");

        Assert.Contains(
            $"|#{id} {{ background: #D8C596; background: rgba(216, 197, 150, 0.85); border-color: #7A5A2E; color: #27231B; }}|",
            rules,
            StringComparison.Ordinal);
        Assert.Contains($"|#{id}.off, #{id}.busy, #{id}.dead {{ border-color: #BAA981; color: #82765A; }}|", rules, StringComparison.Ordinal);
    }

    [Theory]
    // As much of the box as the look's backing draws.
    [InlineData(55, "#shut { background: #D8C596; background: rgba(216, 197, 150, 0.55); border-color: #7A5A2E;")]
    [InlineData(100, "#shut { background: #D8C596; border-color: #7A5A2E;")]
    // No box at all stays no box.
    [InlineData(0, "#shut { border-color: #7A5A2E;")]
    public void A_small_button_keeps_as_much_of_its_box_as_the_look_draws(int drawn, string rule)
    {
        Assert.Contains("|" + rule, TheOtherButtons($"{{ buttons: {CreamButtons} }}", drawn), StringComparison.Ordinal);
    }

    [Fact]
    public void Buttons_with_no_edge_give_the_small_ones_an_edge_of_their_own()
    {
        Assert.Contains(
            "|#mute { background: #D8C596; background: rgba(216, 197, 150, 0.85); border-color: #8C8062; color: #27231B; }|",
            TheOtherButtons("{ buttons: { height: 38, gap: 9, align: 'left', colour: '#D8C596', opacity: 85, edge: 'none' } }"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_dash_goes_darker_under_the_pointer_and_the_cross_is_left_its_red()
    {
        string rules = TheOtherButtons($"{{ buttons: {CreamButtons} }}");

        Assert.EndsWith("|#tuck:hover { background: #A89A75; border-color: #27231B; color: #27231B; }|", rules, StringComparison.Ordinal);
        Assert.DoesNotContain("#shut:hover", rules, StringComparison.Ordinal);
    }

    [Fact]
    public void A_small_button_with_a_picture_of_its_own_is_left_to_it()
    {
        string rules = TheOtherButtons(
            $"{{ buttons: {CreamButtons}, icons: {{ sound: {{ picture: 'sound.png' }}, minimise: {{ picture: 'dash.png' }} }} }}");

        Assert.DoesNotContain("#mute", rules, StringComparison.Ordinal);
        Assert.DoesNotContain("#tuck", rules, StringComparison.Ordinal);
        Assert.Contains("|#sums { ", rules, StringComparison.Ordinal);
        Assert.Contains("|#shut { ", rules, StringComparison.Ordinal);
    }

    [Theory]
    // No design, and one that says nothing of the buttons.
    [InlineData("null")]
    [InlineData("{ panel: { left: 490, top: 40, width: 250, height: 400, colour: '#E8D9B0', opacity: 58 } }")]
    // The colour buttons come in, however it is written: the page dresses those already.
    [InlineData("{ buttons: { height: 38, gap: 9, align: 'left', colour: '#122026', opacity: 22, edge: '#27353b' } }")]
    [InlineData("{ buttons: { height: 44, gap: 9, align: 'center', colour: '#122026', opacity: 60, edge: '#FFFFFF' } }")]
    // Buttons that wear a picture have no colour to follow.
    [InlineData("{ buttons: { height: 38, gap: 9, align: 'left', picture: 'button.png', colour: '#D8C596', opacity: 85, edge: '#7A5A2E' } }")]
    public void A_menu_whose_buttons_were_given_no_colour_is_dressed_as_it_always_was(string design)
    {
        Assert.Equal("[]", Ask($"'[' + theRulesTheOtherButtonsFollow(theDesignOf({{ design: {design} }}), 85) + ']'"));
    }

    [Fact]
    public void The_menu_writes_those_rules_with_the_backing_its_page_draws()
    {
        string script = File.ReadAllText(TheMenusFiles.AsBuilt("design.js"));

        Assert.Contains("+ theRulesTheOtherButtonsFollow(DESIGN, howMuchOfASmallButtonIsDrawn())", script, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("rgba(6, 14, 17, 0.85)", "85")]
    [InlineData("rgba(6, 14, 17, 0.55)", "55")]
    [InlineData("RGBA(6,14,17,1)", "100")]
    [InlineData("transparent", "0")]
    // A solid colour, as an engine with no rgba has it.
    [InlineData("#060e11", "100")]
    public void How_much_of_a_small_button_is_drawn_is_read_from_the_pages_own_rule(string colour, string drawn)
    {
        Assert.Equal(
            drawn,
            Ask("(function () { document = { styleSheets: [{ rules: [{ selectorText: 'BODY', style: { backgroundColor: 'red' } }, "
                + $"{{ selectorText: '.corner', style: {{ backgroundColor: '{colour}' }} }}] }}] }}; return String(howMuchOfASmallButtonIsDrawn()); }}())"));
    }

    [Fact]
    public void A_page_whose_rules_cannot_be_read_has_small_buttons_as_they_come()
    {
        Assert.Equal("85", Ask("(function () { document = { styleSheets: [] }; return String(howMuchOfASmallButtonIsDrawn()); }())"));
        Assert.Equal("85", Ask("(function () { document = { styleSheets: [{ rules: [{ selectorText: 'BODY', style: {} }] }] }; return String(howMuchOfASmallButtonIsDrawn()); }())"));
    }

    // ------------------------------------------------ the lists' scrollbars

    [Theory]
    // A cream panel: the bar is cream, its slider and arrows darker.
    [InlineData("#E8D9B0", 58, "#gameList, #addOns, #underAll { scrollbar-face-color: #B5A989; scrollbar-track-color: #E8D9B0; scrollbar-arrow-color: #585243; scrollbar-shadow-color: #E8D9B0; scrollbar-highlight-color: #E8D9B0; scrollbar-3dlight-color: #E8D9B0; scrollbar-darkshadow-color: #E8D9B0; }")]
    // A dark red one: lighter instead.
    [InlineData("#2B0F14", 100, "#gameList, #addOns, #underAll { scrollbar-face-color: #5A4448; scrollbar-track-color: #2B0F14; scrollbar-arrow-color: #AEA4A6; scrollbar-shadow-color: #2B0F14; scrollbar-highlight-color: #2B0F14; scrollbar-3dlight-color: #2B0F14; scrollbar-darkshadow-color: #2B0F14; }")]
    // The colour a panel comes in: the page's own bar, and nothing written.
    [InlineData("#060E11", 58, "")]
    [InlineData("#060e11", 58, "")]
    // A panel that does not show has no colour to follow.
    [InlineData("#E8D9B0", 0, "")]
    public void A_scrolling_lists_bar_wears_the_panels_colour_when_the_panel_was_given_one(string colour, int opacity, string rules)
    {
        // The owner, 13 December 2026: the bar should be the menu's to
        // dress. It stayed nearly black down the side of a cream panel.
        Assert.Equal(
            rules,
            Ask($"theRulesTheScrollbarsWear(theDesignOf({{ design: {{ panel: {{ left: 490, top: 40, width: 250, height: 400, colour: '{colour}', opacity: {opacity} }} }} }})).replace(/\\n/g, '')"));
    }

    [Fact]
    public void A_menu_with_no_panel_of_its_own_keeps_the_bar_the_page_has()
    {
        Assert.Equal("[]", Ask("'[' + theRulesTheScrollbarsWear(theDesignOf({ design: { list: { left: 40, top: 60, width: 200, height: 300 } } })) + ']'"));
        Assert.Equal("[]", Ask("'[' + theRulesTheScrollbarsWear(null) + ']'"));

        string script = File.ReadAllText(TheMenusFiles.AsBuilt("design.js"));

        Assert.Contains("+ theRulesOfABackingBroughtAlong(DESIGN, sits) + theRulesTheScrollbarsWear(DESIGN)", script, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("#000000", "0")]
    [InlineData("#FFFFFF", "255")]
    [InlineData("#E8D9B0", "217")]
    [InlineData("#2B0F14", "24")]
    [InlineData("nonsense", "0")]
    public void A_colour_is_as_light_as_the_eye_finds_it(string colour, string light)
    {
        Assert.Equal(light, Ask($"String(howLightAColourIs('{colour}'))"));
    }

    [Theory]
    [InlineData("#000000", "#FFFFFF", 0, "#000000")]
    [InlineData("#000000", "#FFFFFF", 100, "#FFFFFF")]
    [InlineData("#000000", "#FFFFFF", 50, "#808080")]
    [InlineData("#102030", "#000000", 50, "#081018")]
    [InlineData("#102030", "#FFFFFF", 250, "#FFFFFF")]
    public void One_colour_goes_part_of_the_way_to_another(string from, string to, int share, string comes)
    {
        Assert.Equal(comes, Ask($"aColourTowards('{from}', '{to}', {share})"));
    }

    [Fact]
    public void Each_screen_is_given_the_box_it_has()
    {
        string design = $"theDesignOf({{ design: {TwoLists} }}, true)";

        Assert.Equal("{left:40,top:60,width:200,height:300}", Ask($"shown(theListsBoxOn({design}, false))"));
        Assert.Equal("{left:300,top:250,width:160,height:90}", Ask($"shown(theListsBoxOn({design}, true))"));
        Assert.Equal("{left:40,top:60,width:200,height:300}", Ask("shown(theListsBoxOn(theDesignOf({ design: { list: { left: 40, top: 60, width: 200, height: 300 } } }, true), true))"));

        string rules = Ask($"theRulesOfWhatSitsApart({design}, {{ left: 490, top: 40, width: 250, height: 400 }}).replace(/\\n/g, ' | ')");

        Assert.Contains("#chooserOwn { position: absolute; left: -450px; top: 20px; width: 200px; } | #gameOwn { position: absolute; left: -190px; top: 210px; width: 160px; }", rules, StringComparison.Ordinal);
        Assert.DoesNotContain("#chooserOwn, #gameOwn", rules, StringComparison.Ordinal);

        // Each brings the panel's colour by where it is: the main menu's is
        // off the panel here, and a game's put down on it.
        string backing = Ask("theRulesOfABackingBroughtAlong(theDesignOf({ design: { list: { left: 40, top: 60, width: 200, height: 300 }, listOfAGame: { left: 500, top: 100, width: 160, height: 90 } } }, true), { left: 490, top: 40, width: 250, height: 400 })");

        Assert.Contains("#chooserOwn { background:", backing, StringComparison.Ordinal);
        Assert.DoesNotContain("#gameOwn", backing, StringComparison.Ordinal);

        // The page asks for this screen's, and a name is cut to a game's.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Contains("room = theRoomOfAListApart(DESIGNED ? theListsBoxOn(DESIGN, listId !== \"gameList\").height : 0, list.offsetTop + line);", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_disc_is_told_where_a_games_screen_has_the_list()
    {
        string disc = await ADiscWith(new MenuDesign(List: new DesignList(40, 60, 200, 300), ListOfAGame: new DesignList(300, 250, 160, 90)), noFrame: true);

        Assert.Contains(
            "list: {left: 40, top: 60, width: 200, height: 300}, listOfAGame: {left: 300, top: 250, width: 160, height: 90}",
            File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta")),
            StringComparison.Ordinal);
    }

    [Fact]
    public void On_a_games_screen_the_checks_hold_the_list_to_what_it_holds_and_not_to_an_empty_box()
    {
        const string Tall = "{ list: { left: 490, top: 80, width: 200, height: 300 } }";
        const string Measured = "var p = edPartsToCheck(), at, box; for (at = 0; at < p.length; at++) { if (p[at].name === 'list') { box = p[at].box; } } return shown(edTheList()) + ' checked ' + shown(box);";

        // Install, three add-ons and the line under them, in a box 300 tall.
        Assert.Equal(
            "{left:500,top:100,width:200,height:300} checked {left:500,top:100,width:200,height:212}",
            AskOfAMenuStoodInFor("game", 28, Tall, Measured));

        // The main menu's is its box, which may be drawn for more games.
        Assert.Equal(
            "{left:500,top:100,width:200,height:300} checked {left:500,top:100,width:200,height:300}",
            AskOfAMenuStoodInFor("chooser", 28, Tall, Measured));

        // And never more than the box, when it holds more than shows.
        Assert.Equal(
            "{left:500,top:100,width:200,height:60} checked {left:500,top:100,width:200,height:60}",
            AskOfAMenuStoodInFor("game", 28, "{ list: { left: 490, top: 80, width: 200, height: 60 } }", Measured));
    }

    [Fact]
    public void A_games_screen_is_given_the_list_a_place_of_its_own_and_changed_without_the_main_menus()
    {
        const string One = "{ list: { left: 490, top: 80, width: 200, height: 300 } }";

        Assert.Equal(
            "list | listOfAGame {left:490,top:80,width:200,height:212} | game {left:490,top:200,width:200,height:120} main {left:490,top:80,width:200,height:300} | main {left:100,top:80,width:200,height:300} game {left:490,top:200,width:200,height:120} | null",
            AskOfAMenuStoodInFor("game", 28, One,
                "var out = [edWhichListIsInSight(theDesign())], d; arranging.part = 'list';"
                + " edListOfAGameOnItsOwn(true); d = theDesign(); out.push(edWhichListIsInSight(d) + ' ' + shown(d.listOfAGame));"
                + " typed('listOfAGame.top', '200'); typed('listOfAGame.height', '120'); d = theDesign(); out.push('game ' + shown(d.listOfAGame) + ' main ' + shown(d.list));"
                + " showChooser(); typed('list.left', '100'); d = theDesign(); out.push('main ' + shown(d.list) + ' game ' + shown(d.listOfAGame));"
                + " showGame(0); edListOfAGameOnItsOwn(false); out.push(String(theDesign().listOfAGame));"
                + " return out.join(' | ');"));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Dragged, stretched, and one more or fewer: each the box in sight.
        Assert.Contains("design[edWhichListIsInSight(design)] = aListsBoxClearOfItsBar({ left: box.left, top: box.top, width: box.width, height: box.height }, \"\");", editor, StringComparison.Ordinal);
        Assert.Contains("design[edWhichListIsInSight(design)].height = aListsBoxOfWholeButtons(", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"As on the main menu\", \"edListOfAGameOnItsOwn(false)\")", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"Its own place here\", \"edListOfAGameOnItsOwn(true)\")", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"Back in the panel\", \"edDo(function (d) { d.list = null; d.listOfAGame = null; })\")", editor, StringComparison.Ordinal);

        // And it goes with a panel or a whole template kept as a file.
        Assert.Contains("    if (tidy.listOfAGame) { kept.listOfAGame = tidy.listOfAGame; }", editor, StringComparison.Ordinal);
        Assert.Contains("            says.listOfAGame = tidy.listOfAGame;", editor, StringComparison.Ordinal);
        Assert.Contains("        given.listOfAGame = said.listOfAGame;", editor, StringComparison.Ordinal);
        Assert.Contains("        now.listOfAGame = clean.listOfAGame;", editor, StringComparison.Ordinal);
    }

    [Fact]
    public void Dragged_on_a_games_screen_the_list_with_a_place_there_moves_alone()
    {
        Assert.Equal(
            "game {left:300,top:120,width:200,height:300} main {left:490,top:80,width:200,height:300}",
            AskOfAMenuStoodInFor("game", 28, "{ list: { left: 490, top: 80, width: 200, height: 300 }, listOfAGame: { left: 490, top: 80, width: 200, height: 300 } }",
                "edChoose('list'); drag(600, 300, 400, 320, { alt: true }); return 'game ' + shown(theDesign().listOfAGame) + ' main ' + shown(theDesign().list);"));
    }

    [Fact]
    public void A_list_a_games_screen_has_for_its_own_is_not_dropped_back_in_the_panel_with_the_main_menus()
    {
        const string Two = "{ list: { left: 490, top: 80, width: 200, height: 300 }, listOfAGame: { left: 490, top: 80, width: 200, height: 300 } }";
        const string Dropped = "edChoose('list'); drag(600, 300, 604, 302); var d = theDesign(); return (d.list ? 'main has its box' : 'main in the panel') + ', ' + (d.listOfAGame ? 'game has its box' : 'game has none') + ', offered ' + (theTools().indexOf('d.listOfAGame = null') >= 0);";

        Assert.Equal("main has its box, game has its box, offered false", AskOfAMenuStoodInFor("game", 28, Two, Dropped));

        // The box both screens share goes back as it always did.
        Assert.Equal("main in the panel, game has none, offered false", AskOfAMenuStoodInFor("chooser", 28, Two, Dropped));
        Assert.Equal("true", AskOfAMenuStoodInFor("chooser", 28, Two, "edChoose('list'); edDrawTools(); return String(theTools().indexOf('d.listOfAGame = null') >= 0);"));
    }

    [Theory]
    // Minimise somewhere of its own: Close goes where it is dragged, and no further.
    [InlineData("{ windowButtons: { left: 600, top: 30 }, icons: { minimise: { left: 20, top: 20 } } }", "{left:500,top:80}")]
    // The two together are placed by Minimise.
    [InlineData("{ windowButtons: { left: 600, top: 30 } }", "{left:500,top:80}")]
    public void Close_dragged_without_Minimise_does_not_jump(string design, string placed)
    {
        Assert.Equal(
            placed,
            AskOfAMenuStoodInFor("chooser", 28, design,
                "var apart = !!theDesign().icons; node('tuck', null, apart ? 30 : 610, apart ? 40 : 50, 22, 21); node('shut', null, 638, 50, 22, 21);"
                + " edChoose('windowButtons'); drag(638, 40, 538, 90, { alt: true }); return shown(theDesign().windowButtons);"));
    }

    [Theory]
    // Letters lost on the menu's own dark panel, and ones that are not.
    [InlineData("#2A3138", "#DFE9EE")]
    [InlineData("#3B2A1A", "#DFE9EE")]
    [InlineData("#000000", "#DFE9EE")]
    [InlineData("#7F1D1D", "#DFE9EE")]
    [InlineData("#E8C66A", "#E8C66A")]
    [InlineData("#7CFF9B", "#7CFF9B")]
    [InlineData("#FFFFFF", "#FFFFFF")]
    public void Start_again_puts_back_letters_lost_on_the_dark_panel_in_one_step(string chosen, string after)
    {
        const string Then = " function told() { return shown(whatAFileSays(theDesignWritten(theDesign())).menuInk) + (theDesign().panel ? ' pale' : ' dark') + (theRulesOfLettersPutBack(theDesign()) ? ' put back' : ''); }"
            + " var out = []; edWithWhatIsTheWindows(theDesign()); out.push(told());"
            + " edStartAgain(); out.push(told()); edUndo(); out.push(told()); edRedo(); out.push(told()); edStartAgain(); out.push(told()); return out.join(' | ');";

        string started = after + " dark put back";

        Assert.Equal(
            string.Join(" | ", chosen + " pale put back", started, chosen + " pale put back", started, started),
            AskOfAMenuStoodInFor("chooser", 28, "{ panel: { left: 10, top: 10, width: 240, height: 370, colour: '#F0E6D2', opacity: 90 } }", "DISC.ink = '" + chosen + "';" + Then));
    }

    [Fact]
    public void A_menu_with_no_colour_chosen_for_its_letters_says_so_and_wears_their_own()
    {
        Assert.Equal(
            "[] [] #DFE9EE",
            AskOfAMenuStoodInFor("chooser", 28, "{ headingSize: 30 }",
                "edWithWhatIsTheWindows(theDesign()); var was = '[' + theDesign().menuInk + ']'; edStartAgain(); return was + ' [' + theDesign().menuInk + '] ' + /^body \\{ color: (#[0-9A-F]+)/.exec(theRulesOfLettersPutBack(theDesign()))[1];"));

        // What is not a colour never reaches the page's style.
        Assert.Equal("[]", AskOfAMenuStoodInFor("chooser", 28, "{ menuInk: 'red; } body {' }", "return '[' + theDesignOf(DISC, true).menuInk + ']';"));
    }

    [Fact]
    public void A_heading_and_a_framing_taken_back_are_said_as_the_page_was_opened_with_them()
    {
        const string Opened = "DISC.look.heading = 'My Games'; DISC.backgroundWhole = { width: 900, height: 600, across: 0.25, down: 0.75, zoom: 1.5 };"
            + " function told() { var s = whatAFileSays(theDesignWritten(theDesign())), k = s.backgroundKept; return s.menuHeading + ' ' + (k ? k.across + ' ' + k.down + ' ' + k.zoom : 'NOT SAID'); }"
            + " var out = []; edWithWhatIsTheWindows(theDesign()); out.push(told());"
            + " edDo(function (d) { d.menuHeading = 'Another'; d.backgroundKept = aFraming(0, 0, 3); }); out.push(told());";

        Assert.Equal(
            "My Games 0.25 0.75 1.5 | Another 0 0 3 | My Games 0.25 0.75 1.5 | Another 0 0 3 | My Games 0.25 0.75 1.5",
            AskOfAMenuStoodInFor("chooser", 28, "{}", Opened + " edUndo(); out.push(told()); edRedo(); out.push(told()); edStartAgain(); out.push(told()); return out.join(' | ');"));

        // A picture that is not framed says nothing of a framing.
        Assert.Equal("undefined", AskOfAMenuStoodInFor("chooser", 28, "{}", "return typeof edWithWhatIsTheWindows({}).backgroundKept;"));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);
        Assert.Contains("    edWithWhatIsTheWindows(theDesign());\n", editor, StringComparison.Ordinal);

        // A template put on leaves both as they are.
        Assert.Contains("        got.design.menuHeading = design.menuHeading;\n        got.design.menuInk = design.menuInk;\n        got.design.menuFont = design.menuFont;\n        got.design.menuLook = design.menuLook;\n        got.design.menuFrame = design.menuFrame;\n        got.design.backgroundKept = design.backgroundKept;\n        DISC.design = got.design;\n", editor, StringComparison.Ordinal);
    }

    [Fact]
    public void The_menu_with_its_frame_the_other_way_is_written_beside_the_page_that_arranges_and_nowhere_else()
    {
        string arranged = APreviewWith(null, toArrange: true);
        string asChosen = File.ReadAllText(Path.Combine(arranged, "menu.hta")), other = File.ReadAllText(Path.Combine(arranged, MenuWriter.TheMenuFramedTheOtherWay));

        // The project here has no frame, so the other has one.
        Assert.Contains("caption=\"no\"", asChosen, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("caption=\"yes\"", other, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("frame: \"none\"", asChosen, StringComparison.Ordinal);
        Assert.Contains("frame: \"window\"", other, StringComparison.Ordinal);
        Assert.Contains("\"" + MenuWriter.TheMenuFramedTheOtherWay + "\"", File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")), StringComparison.Ordinal);

        Assert.False(File.Exists(Path.Combine(APreviewWith(null, toArrange: false), MenuWriter.TheMenuFramedTheOtherWay)));
    }

    [Theory]
    [InlineData("template")]
    [InlineData("panel")]
    public void Where_the_discs_message_rests_goes_with_a_menu_kept_as_a_file(string kind)
    {
        // In the corner of a menu that arranges something: unsaid, it
        // came back under the buttons. And under them on one that arranges
        // nothing a place goes by: unsaid, it came back in the corner.
        const string Back = "(function (d) {{ var kept = aPartToKeep(theDesignOf({{ design: d }}, true), '{0}', 0); return aDesignWithAPart({{}}, whatAFileSays(kept.text), 'C:/kept').design.lineIn; }}({1}))";

        const string APanelOfItsOwn = "{ panel: { left: 10, top: 20, width: 240, height: 400 }";

        Assert.Equal("corner", Ask(string.Format(CultureInfo.InvariantCulture, Back, kind, APanelOfItsOwn + ", lineIn: 'corner' }")));
        Assert.Equal("panel", Ask(string.Format(CultureInfo.InvariantCulture, Back, kind, APanelOfItsOwn + ", lineIn: 'panel' }")));

        if (kind == "template")
        {
            Assert.Equal("panel", Ask(string.Format(CultureInfo.InvariantCulture, Back, kind, "{ fade: true, lineIn: 'panel' }")));
        }
    }

    // ------------------------------------- the line the disc talks on, moved

    [Theory]
    [InlineData(100, 300, 300, 100, 300, 300)]
    [InlineData(9999, 9999, 50, 640, 448, 120)]     // two lines of it above the foot, and never narrower than reads
    [InlineData(-5, -5, 5000, 0, 0, 760)]
    public void The_discs_message_may_be_given_a_place_and_the_page_agrees(int left, int top, int wide, int atLeft, int atTop, int asWide)
    {
        // xniwo, 12 December 2026: under the buttons, the check's result lay
        // over what had been put down there. The owner: a check, and a
        // place of its own, both.
        MenuDesign? design = MenuDesign.Read($"{{ \"line\": {{ \"left\": {left}, \"top\": {top}, \"width\": {wide} }} }}");

        Assert.NotNull(design);
        Assert.Equal(new DesignLine(atLeft, atTop, asWide), design.Line);
        Assert.Contains(
            $"\"line\":{{\"left\":{atLeft},\"top\":{atTop},\"width\":{asWide}}}",
            string.Concat(design.Written().Where(each => !char.IsWhiteSpace(each))),
            StringComparison.Ordinal);
        Assert.Equal(
            $"{{left:{atLeft},top:{atTop},width:{asWide}}}",
            Ask($"shown(theDesignOf({{ design: {{ line: {{ left: {left}, top: {top}, width: {wide} }} }} }}, true).line)"));
    }

    [Fact]
    public void A_design_that_moved_nothing_but_the_message_is_still_a_design()
    {
        Assert.NotNull(new MenuDesign(Line: new DesignLine(1, 2, 200)).OrNothingWhenPlain());
        Assert.NotEqual(new MenuDesign(Line: new DesignLine(1, 2, 200)), new MenuDesign(Line: new DesignLine(1, 3, 200)));
        Assert.Null(MenuDesign.Read("{}")?.Line);
    }

    [Fact]
    public void The_discs_message_is_placed_from_the_panels_corner_and_loses_the_gap_over_it()
    {
        const string Design = "theDesignOf({ design: { line: { left: 100, top: 300, width: 300 } } }, true)";
        const string Panel = "{ left: 490, top: 40, width: 250, height: 400 }";

        Assert.Contains(
            "#underAll { position: absolute; left: -390px; top: 260px; width: 300px; } | #stillWanted { margin-top: 0; } | #restoreBar { margin: 0 0 12px 0; }",
            Ask($"theRulesOfWhatSitsApart({Design}, {Panel}).replace(/\\n/g, ' | ')"),
            StringComparison.Ordinal);
        Assert.DoesNotContain("#underAll", Ask($"theRulesOfWhatSitsApart(theDesignOf({{ design: {{ exit: {{ left: 1, top: 1, width: 100 }} }} }}, true), {Panel})"), StringComparison.Ordinal);

        // Off the panel it brings the panel's colour, on its words alone;
        // put down on the panel, nothing, which would be the backing twice.
        Assert.Contains(
            "#stillWanted { background: #060E11; background: rgba(6, 14, 17, 0.58); padding: 0 8px; }",
            Ask($"theRulesOfABackingBroughtAlong({Design}, {Panel})"),
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "#stillWanted",
            Ask($"theRulesOfABackingBroughtAlong(theDesignOf({{ design: {{ line: {{ left: 500, top: 300, width: 200 }} }} }}, true), {Panel})"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Given_a_place_the_message_takes_no_room_from_the_list_and_runs_to_the_foot_of_the_menu()
    {
        const string Apart = "theDesignOf({ design: { line: { left: 100, top: 300, width: 300 } } }, true)";

        Assert.Equal("true", Ask($"String(theLineSitsApart({Apart}))"));
        Assert.Equal("false", Ask("String(theLineSitsApart(theDesignOf({ design: { lineIn: 'panel' } }, true)))"));

        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Wherever it has a place of its own, its corner among them.
        Assert.Contains("said = whereTheLineIs() ? 0 : (under.offsetHeight || 0);", page, StringComparison.Ordinal);
        Assert.Contains("kept.style.height = theRoomAListLeft(list, below, line, said, panel) + \"px\";", page, StringComparison.Ordinal);
        Assert.Contains("    if (whereTheLineIs()) {\n        room = WINDOW_HIGH_OF_A_MENU - whereTheLineIs().top;\n    }", page, StringComparison.Ordinal);
    }

    // ------------------------------------------------- the message's corner

    [Theory]
    // The panel against the right edge, as it comes: the corner on the left.
    [InlineData(510, 250, false, false, "{left:24,top:408,width:400}")]
    // Against the left edge: the corner on the right, clear of the panel.
    [InlineData(0, 250, false, false, "{left:274,top:408,width:400}")]
    // Inside a border, clear of its foot and its side. Where the five looks put it by hand.
    [InlineData(478, 250, true, false, "{left:40,top:372,width:398}")]
    // The small buttons' row along the foot: above it.
    [InlineData(510, 250, false, true, "{left:24,top:362,width:400}")]
    // A panel nearer the middle leaves less, and the words have what there is.
    [InlineData(300, 250, false, false, "{left:24,top:408,width:252}")]
    // The wider side wins.
    [InlineData(200, 250, false, false, "{left:474,top:408,width:262}")]
    // And no room for words on either side is no corner: under the buttons.
    [InlineData(100, 560, false, false, "null")]
    public void The_message_goes_in_the_bottom_corner_away_from_the_panel(int panelLeft, int panelWide, bool bordered, bool rowAtTheFoot, string where)
    {
        // The owner, 16 December 2026: "maybe all messages by default should
        // be in the bottom left so they never mess with the buttons".
        Assert.Equal(where, Ask(FormattableString.Invariant(
            $"shown(theCornerTheLineTakes({panelLeft}, {panelWide}, {(bordered ? "true" : "false")}, {(rowAtTheFoot ? "true" : "false")}))")));
    }

    [Theory]
    // A menu as it comes: its corner.
    [InlineData("{}", "corner")]
    [InlineData("{ pictures: [] }", "corner")]
    // Something arranged and nothing said: made before the corner was the
    // rule, and left as whoever arranged it saw it.
    [InlineData("{ exit: { left: 600, top: 430, width: 110 } }", "panel")]
    [InlineData("{ border: 'design/1.png' }", "panel")]
    [InlineData("{ headingSize: 30 }", "panel")]
    // Said in a word, it is as said, whatever else there is.
    [InlineData("{ lineIn: 'panel' }", "panel")]
    [InlineData("{ exit: { left: 600, top: 430, width: 110 }, lineIn: 'corner' }", "corner")]
    // Any other word is no word.
    [InlineData("{ lineIn: 'elsewhere' }", "corner")]
    [InlineData("{ exit: { left: 600, top: 430, width: 110 }, lineIn: 7 }", "panel")]
    // And with a place of its own the word is idle.
    [InlineData("{ line: { left: 100, top: 300, width: 300 }, lineIn: 'corner' }", "")]
    public void Where_the_message_rests_is_its_corner_unless_a_design_from_before_keeps_it_under_the_buttons(string design, string rests)
    {
        Assert.Equal(rests, Ask("theDesignOf({ design: " + design + " }, true).lineIn"));

        // And tidied twice it rests where it did: the page tidies its own
        // design again each time something is taken into it.
        Assert.Equal(rests, Ask("theDesignOf({ design: theDesignOf({ design: " + design + " }, true) }, true).lineIn"));
    }

    [Fact]
    public void A_line_in_its_corner_is_given_the_corner_as_its_place_once_the_panel_is_known()
    {
        const string Right = "{ left: 510, top: 0, width: 250, height: 480 }";

        Assert.Equal("{left:24,top:408,width:400}", Ask("shown(withTheLineInItsCorner(theDesignOf({ design: {} }, true), " + Right + ", false).line)"));
        Assert.Equal("true", Ask("String(theLineSitsApart(withTheLineInItsCorner(theDesignOf({ design: {} }, true), " + Right + ", false)))"));

        // Inside a border it stands clear of it, and over a row at the foot.
        Assert.Equal(
            "{left:40,top:326,width:400}",
            Ask("shown(withTheLineInItsCorner(theDesignOf({ design: { border: 'design/1.png', lineIn: 'corner' } }, true), " + Right + ", true).line)"));

        // Under the buttons, it has no place of its own.
        Assert.Equal("false", Ask("String(theLineSitsApart(withTheLineInItsCorner(theDesignOf({ design: { lineIn: 'panel' } }, true), " + Right + ", false)))"));

        // Where somebody put it is where it is.
        Assert.Equal(
            "{left:100,top:300,width:300}",
            Ask("shown(withTheLineInItsCorner(theDesignOf({ design: { line: { left: 100, top: 300, width: 300 } } }, true), " + Right + ", false).line)"));

        // A panel that leaves no side for words keeps the line.
        Assert.Equal(
            "false",
            Ask("String(theLineSitsApart(withTheLineInItsCorner(theDesignOf({ design: {} }, true), { left: 100, top: 0, width: 560, height: 480 }, false)))"));

        // No design at all is not this function's: the page's own does it.
        Assert.Equal("null", Ask("shown(withTheLineInItsCorner(null, " + Right + ", false))"));

        string script = File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Before any rule is written, so the rules that place a line and
        // bring its backing along find it. A row somebody placed is theirs.
        Assert.Contains(
            "    sits = whereThePanelSits(DESIGN, DISC.look, PANEL_AS_IT_COMES.width);\n"
                + "    DESIGN = withTheLineInItsCorner(DESIGN, sits, !(DESIGN && DESIGN.corner) && cornerIsAtTheBottom(DISC.look));\n",
            script,
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_menu_nobody_arranged_puts_the_message_in_its_corner_by_the_same_sum()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // It carries no design.js, so the page does it, from the one sum.
        Assert.Contains(
            "    if (DESIGNED) {\n        wearTheDesign();\n        takeTheShapeOfTheBorder();\n    }\n",
            page,
            StringComparison.Ordinal);

        // Asked of the design and not of the script: a preview brings
        // design.js for a menu nobody arranged, and kept the line under the
        // buttons where the disc would not. Seen on the test machine.
        Assert.Contains("    if (!DESIGN) {\n        putTheLineInItsCorner();\n    }\n", page, StringComparison.Ordinal);
        Assert.Equal("null", Ask("String(theDesignOf({}, false))"));
        Assert.Contains(
            "THE_LINES_CORNER = theCornerTheLineTakes(panel.offsetLeft, panel.offsetWidth, false, cornerIsAtTheBottom(DISC.look));",
            page,
            StringComparison.Ordinal);
        Assert.Contains("under.style.left = (THE_LINES_CORNER.left - panel.offsetLeft) + \"px\";", page, StringComparison.Ordinal);
        Assert.Contains("under.style.top = (THE_LINES_CORNER.top - panel.offsetTop) + \"px\";", page, StringComparison.Ordinal);
        Assert.Contains("under.style.width = THE_LINES_CORNER.width + \"px\";", page, StringComparison.Ordinal);

        // After the panel is on its side, which is what the corner is away from.
        Assert.True(page.IndexOf("    putTheListOnItsSide();", StringComparison.Ordinal) < page.IndexOf("    if (!DESIGN) {\n        putTheLineInItsCorner();", StringComparison.Ordinal));
        Assert.True(page.IndexOf("    putTheListOnItsSide();", StringComparison.Ordinal) > 0);

        // An arranged menu is asked of its design, and no other of design.js.
        Assert.Matches(
            @"function whereTheLineIs\(\) \{\s*if \(DESIGNED && DESIGN\) \{\s*return theLineSitsApart\(DESIGN\) \? DESIGN\.line : null;\s*\}\s*return THE_LINES_CORNER;\s*\}",
            page);

        // The panel's own colour, to the letter: what design.js brings along
        // with a part off the panel. Behind the words themselves is a patch
        // of the same colour, stronger: see TheMessageOverAnyPicture.
        string panels = System.Text.RegularExpressions.Regex.Match(page, @"#panel \{[^}]*?(background: #[0-9A-F]{6}; background: rgba\([^)]*\);)").Groups[1].Value;

        Assert.Equal("background: #060E11; background: rgba(6, 14, 17, 0.58);", panels);
        Assert.Contains("#underAll.inItsCorner #stillWanted { margin-top: 0; padding: 0 8px; }", page, StringComparison.Ordinal);
        Assert.Contains("#underAll.inItsCorner { position: absolute; margin: -8px; padding: 8px; }", page, StringComparison.Ordinal);
        Assert.Contains("#underAll.inItsCorner #restoreBar { margin: 0 0 12px 0; }", page, StringComparison.Ordinal);
        Assert.Equal("{solid:#060E11,clear:rgba(6, 14, 17, 0.58)}", Ask("shown(theSameColourThrough('#060E11', 58))"));
    }

    [Fact]
    public void Where_the_message_rests_goes_from_arranging_to_this_program_and_back()
    {
        // A menu as it comes, opened and shut: still no design at all.
        Assert.Contains("\"lineIn\": \"corner\"", Ask("theDesignWritten(theDesignOf({ design: {} }, true))"), StringComparison.Ordinal);
        Assert.Null(MenuDesign.Read(Ask("theDesignWritten(theDesignOf({ design: {} }, true))")));
        Assert.Null(MenuDesign.Read("""{ "lineIn": "corner" }"""));

        // Under the buttons by choice, and nothing else: that is a design.
        MenuDesign under = Assert.IsType<MenuDesign>(MenuDesign.Read(Ask("theDesignWritten(theDesignOf({ design: { lineIn: 'panel' } }, true))")));

        Assert.Equal(new MenuDesign(LineIn: MenuDesign.LineUnderTheButtons), under);
        Assert.Equal(under, MenuDesign.Read(under.Written()));
        Assert.Equal(1, under.TheFormatItNeeds);

        // In its corner on a menu with something arranged.
        MenuDesign corner = Assert.IsType<MenuDesign>(MenuDesign.Read(
            Ask("theDesignWritten(theDesignOf({ design: { exit: { left: 600, top: 430, width: 110 }, lineIn: 'corner' } }, true))")));

        Assert.Equal(new MenuDesign(Exit: new DesignExit(600, 430, 110), LineIn: MenuDesign.LineInItsCorner), corner);
        Assert.Equal(corner, MenuDesign.Read(corner.Written()));

        // 2.1.0 knows nothing of the word and passes over it, so it asks
        // nothing of the format.
        Assert.Equal(1, corner.TheFormatItNeeds);
        Assert.Equal("1", Ask("String(theFormatADesignNeeds({ lineIn: 'corner', exit: { left: 600, top: 430, width: 110 } }))"));

        // One made before the word: unsaid, and written back unsaid.
        MenuDesign before = Assert.IsType<MenuDesign>(MenuDesign.Read("""{ "exit": { "left": 600, "top": 430, "width": 110 } }"""));

        Assert.Null(before.LineIn);
        Assert.DoesNotContain("lineIn", before.Written(), StringComparison.Ordinal);

        // A place of its own, and the word is dropped; any other word is none.
        Assert.Null(MenuDesign.Read("""{ "line": { "left": 100, "top": 300, "width": 300 }, "lineIn": "corner" }""")!.LineIn);
        Assert.Null(MenuDesign.Read("""{ "exit": { "left": 600, "top": 430, "width": 110 }, "lineIn": "elsewhere" }""")!.LineIn);
        Assert.Null(MenuDesign.Read("""{ "lineIn": "elsewhere" }"""));
        Assert.Null(MenuDesign.Read("""{ "lineIn": 7 }"""));
        Assert.DoesNotContain("lineIn", Ask("theDesignWritten(theDesignOf({ design: { line: { left: 100, top: 300, width: 300 }, lineIn: 'corner' } }, true))"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_disc_is_told_where_its_message_rests_and_a_menu_nobody_arranged_is_told_nothing()
    {
        string corner = await ADiscWith(new MenuDesign(Exit: new DesignExit(600, 430, 110), LineIn: MenuDesign.LineInItsCorner), noFrame: false);

        Assert.Contains("lineIn: \"corner\"", File.ReadAllText(Path.Combine(corner, "AUTORUN", "menu.hta")), StringComparison.Ordinal);

        string under = await ADiscWith(new MenuDesign(LineIn: MenuDesign.LineUnderTheButtons), noFrame: false);

        Assert.Contains("lineIn: \"panel\"", File.ReadAllText(Path.Combine(under, "AUTORUN", "menu.hta")), StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(under, "AUTORUN", "design.js")));

        string before = await ADiscWith(new MenuDesign(Exit: new DesignExit(600, 430, 110)), noFrame: false);

        Assert.DoesNotContain("lineIn:", File.ReadAllText(Path.Combine(before, "AUTORUN", "menu.hta")), StringComparison.Ordinal);

        // Nobody arranged it: no design, no design.js, and the page's own
        // corner. See A_menu_nobody_arranged_puts_the_message_in_its_corner.
        string plain = await ADiscWith(null, noFrame: false);

        Assert.False(File.Exists(Path.Combine(plain, "AUTORUN", "design.js")));
        Assert.Contains("putTheLineInItsCorner();", File.ReadAllText(Path.Combine(plain, "AUTORUN", "menu.hta")), StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_says_where_the_message_rests_from_the_first_so_arranging_something_else_does_not_move_it()
    {
        // A menu as it comes has the message in its corner. Unsaid, the
        // first picture dropped on it would make it a design that arranges
        // something and says nothing, which is under the buttons.
        Assert.Equal(
            "corner then corner then corner",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var a = theDesign().lineIn, b, c; theDesign().exit = { left: 600, top: 430, width: 110 }; b = theDesign().lineIn;"
                + " c = theDesignOf(DISC, true).lineIn; return a + ' then ' + b + ' then ' + c;"));

        // One made before keeps it under the buttons, and says so from now on.
        Assert.Equal(
            "panel",
            AskOfAMenuStoodInFor("chooser", 28, "{ exit: { left: 600, top: 430, width: 110 } }", "return theDesign().lineIn;"));

        // The two buttons, and beginning again.
        Assert.Equal(
            "panel then corner then corner",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var a, b, c; edDo(function (d) { d.line = null; d.lineIn = 'panel'; }); a = theDesignOf(DISC, true).lineIn;"
                + " edDo(function (d) { d.line = null; d.lineIn = 'corner'; }); b = theDesignOf(DISC, true).lineIn;"
                + " edDo(function (d) { d.line = null; d.lineIn = 'panel'; }); edStartAgain(); c = theDesign().lineIn; return a + ' then ' + b + ' then ' + c;"));

        // Dragged somewhere and brought back, it rests where it rested.
        Assert.Equal(
            "{left:200,top:290,width:200} then corner",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var out; edChoose('line'); edShowTheLineWhileItIsChosen(); drag(600, 460, 300, 300, { alt: true }); out = shown(theDesign().line);"
                + " theDesign().line = null; return out + ' then ' + theDesignOf(DISC, true).lineIn;"));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // The checks hold the line as the menu shows it, corner and all.
        Assert.Contains("    return theLineSitsApart(DESIGN)\n        ? theRoomALineIsGiven(edBoxOf(line), edBoxOf(holds))", editor, StringComparison.Ordinal);
        Assert.Contains("part === \"line\" && theDesign().lineIn === \"corner\" ? \"<b>Back in its corner</b>", editor, StringComparison.Ordinal);

        // A look or a panel taken brings where its message rests.
        Assert.Contains("        now.line = clean.line;\n        now.lineIn = clean.lineIn;\n", editor, StringComparison.Ordinal);
        Assert.Contains("        given.line = said.line;\n        given.lineIn = said.lineIn;\n", editor, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_disc_is_told_where_its_message_was_put()
    {
        string disc = await ADiscWith(new MenuDesign(Line: new DesignLine(100, 300, 300)), noFrame: true);

        Assert.Contains("line: {left: 100, top: 300, width: 300}", File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta")), StringComparison.Ordinal);
    }

    /// <summary>
    /// The stand-in menu fitted as a disc fits it: while the line says
    /// something the list gives it a button's room, so Exit, the line and
    /// what holds the line all stand that much higher, or lower for a number
    /// below nothing. What the line said while it was fitted is kept.
    /// </summary>
    private static string FittedRoundTheLine(int gives) =>
        "var heard = []; function stand(id, top) { var r = things[id].getBoundingClientRect(); things[id].getBoundingClientRect = function () { return { left: r.left, top: top, right: r.right, bottom: top + r.bottom - r.top }; }; }"
        + " fitThePanel = function () { var up = things.stillWanted.style.display === 'block' && things.stillWanted.innerText !== '' ? " + gives.ToString(CultureInfo.InvariantCulture) + " : 0;"
        + " if (up) { heard.push(things.stillWanted.innerText); } stand('chooserExit', 428 - up); stand('underAll', 452 - up); stand('stillWanted', 470 - up); };"
        + " function ofTheLine(found) { var out = [], at; for (at = 0; at < found.length; at++) { if (shown(found[at]).indexOf('line') >= 0) { out.push(shown(found[at])); } } return '[' + out.join(',') + ']'; }";

    [Fact]
    public void The_checks_measure_the_message_and_everything_else_as_they_stand_together()
    {
        // The line was measured with the screen fitted round it and Exit as
        // the screen stands at rest, 47 lower: a line that fits was said to
        // lie over Exit and to run off the foot of the menu. Three crosses on
        // a full disc nobody had arranged, on the test machine.
        Assert.Equal(
            "on [] off [] exit [] | said [Installing the game. This menu waits for the installer and says when it is done.] | display=none words=[] exit back at 408",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                FittedRoundTheLine(47)
                + " var f = edCheckThisScreen();"
                + " return 'on ' + ofTheLine(f.on) + ' off ' + ofTheLine(f.off) + ' exit ' + ofTheLine(f.exitOn) + ' | said [' + heard[0] + '] | display=' + things.stillWanted.style.display"
                + " + ' words=[' + things.stillWanted.innerText + '] exit back at ' + edExit().top;"));

        // Where the screen fitted round it pushes it past the foot, it is
        // said to run off: 470 down a menu of 480, and 32 tall.
        Assert.Equal(
            "on [] off [{name:line,edge:bottom}] exit []",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                FittedRoundTheLine(-20)
                + " var f = edCheckThisScreen(); return 'on ' + ofTheLine(f.on) + ' off ' + ofTheLine(f.off) + ' exit ' + ofTheLine(f.exitOn);"));

        // And measured the old way, the line fitted and Exit at rest, the
        // same menu that fits would have Exit under the line: what was said.
        Assert.Equal(
            "[{one:exit,other:line}]",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                FittedRoundTheLine(47)
                + " var atRest = edExit(), line = edWhileTheLineSays('It is said.', function () { return edTheLineForTheChecks(); });"
                + " return shown(whatSitsOnWhat([{ name: 'exit', box: atRest }, { name: 'line', box: line }]));"));
    }

    [Fact]
    public void The_message_in_the_panel_is_held_to_what_shows_of_it_and_apart_to_three_lines()
    {
        // In the panel the menu cuts it to the room there is, so what shows
        // is what there is to be in anything's way.
        Assert.Equal(
            "{left:500,top:450,width:200,height:32}",
            AskOfAMenuStoodInFor("chooser", 28, "{}", "return shown(edWhileTheLineSays('It is said.', function () { return edTheLineForTheChecks(); }));"));

        // With a place of its own it has the room of three lines from there.
        Assert.Equal(
            "48",
            AskOfAMenuStoodInFor("chooser", 28, "{ line: { left: 40, top: 380, width: 300 } }",
                "return String(edWhileTheLineSays('It is said.', function () { return edTheLineForTheChecks(); }).height);"));
    }

    [Fact]
    public void The_box_drawn_round_the_message_is_measured_by_its_example_and_put_away_again()
    {
        // A disc at rest says nothing, so there was nothing to measure.
        Assert.Equal(
            "{left:500,top:450,width:200,height:48} display=none words=[]",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "return shown(edTheLine()) + ' display=' + things.stillWanted.style.display + ' words=[' + things.stillWanted.innerText + ']';"));

        // What the disc itself is saying is measured as it is and left alone.
        Assert.Equal(
            "{left:500,top:450,width:200,height:48} display=block words=[Disc 2 is wanted.]",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "things.stillWanted.style.display = 'block'; things.stillWanted.innerText = 'Disc 2 is wanted.';"
                + " return shown(edTheLine()) + ' display=' + things.stillWanted.style.display + ' words=[' + things.stillWanted.innerText + ']';"));
    }

    [Theory]
    [InlineData("[{ name: 'list', edge: 'bottom' }, { name: 'line', edge: 'bottom' }]", "[{name:line,edge:bottom}]")]
    [InlineData("[{ one: 'heading', other: 'list' }, { one: 'exit', other: 'line' }, { one: 'line', other: 'corner' }]", "[{one:exit,other:line},{one:line,other:corner}]")]
    [InlineData("[{ one: 'heading', other: 'list' }]", "[]")]
    [InlineData("[]", "[]")]
    [InlineData("null", "[]")]
    public void Of_what_is_found_while_the_message_is_said_only_what_the_message_is_in_is_news(string found, string kept)
    {
        Assert.Equal(kept, Ask("shown(onlyWhatTheLineIsIn(" + found + "))"));
    }

    [Theory]
    [InlineData("{ left: 5, top: 100, width: 200, height: 32 }", "{ left: 5, top: 82, width: 200, height: 50 }", "{left:5,top:100,width:200,height:32}")]
    [InlineData("{ left: 5, top: 100, width: 200, height: 400 }", "{ left: 5, top: 82, width: 200, height: 98 }", "{left:5,top:100,width:200,height:80}")]
    [InlineData("{ left: 5, top: 100, width: 200, height: 64 }", "null", "{left:5,top:100,width:200,height:64}")]
    [InlineData("null", "{ left: 5, top: 82, width: 200, height: 50 }", "null")]
    public void In_the_panel_the_message_has_the_room_that_shows_and_no_more(string words, string holds, string room)
    {
        Assert.Equal(room, Ask($"(function () {{ var r = theRoomALineHasInThePanel({words}, {holds}); return r ? shown(r) : 'null'; }}())"));
    }

    [Theory]
    [InlineData("{ left: 5, top: 100, width: 200, height: 32 }", "{ left: 5, top: 82, width: 200, height: 50 }", "{left:5,top:100,width:200,height:48}")]      // never less than three lines
    [InlineData("{ left: 5, top: 100, width: 200, height: 64 }", "{ left: 5, top: 82, width: 200, height: 82 }", "{left:5,top:100,width:200,height:64}")]
    [InlineData("{ left: 5, top: 100, width: 200, height: 400 }", "{ left: 5, top: 82, width: 200, height: 98 }", "{left:5,top:100,width:200,height:80}")]    // no more than shows: the rest scrolls
    [InlineData("{ left: 5, top: 100, width: 200, height: 64 }", "null", "{left:5,top:100,width:200,height:64}")]
    [InlineData("null", "{ left: 5, top: 82, width: 200, height: 50 }", "null")]
    public void The_message_is_given_the_room_that_shows_and_three_lines_at_least(string words, string holds, string room)
    {
        // Measured by its two-line example alone, the checks passed a button
        // that the three lines a preview says then lay over. Test machine.
        Assert.Equal(room, Ask($"(function () {{ var r = theRoomALineIsGiven({words}, {holds}); return r ? shown(r) : 'null'; }}())"));
    }

    [Fact]
    public void Chosen_the_message_shows_an_example_to_take_hold_of_and_loses_it_when_another_part_is()
    {
        Assert.Equal(
            "block [128 files checked. Every one of them is byte for byte what was burned.] line | none []",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var first; arranging.part = 'line'; edShowTheLineWhileItIsChosen();"
                + " first = things.stillWanted.style.display + ' [' + things.stillWanted.innerText + '] ' + edPartAt(600, 460);"
                + " arranging.part = 'panel'; edShowTheLineWhileItIsChosen();"
                + " return first + ' | ' + things.stillWanted.style.display + ' [' + things.stillWanted.innerText + ']';"));

        // Saying nothing it is not there to be pressed: what is under it answers.
        Assert.Equal("buttons", AskOfAMenuStoodInFor("chooser", 28, "{}", "return edPartAt(600, 460);"));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("    edShowTheLineWhileItIsChosen();\n    box = arranging.part ? edBoxOfPart(arranging.part) : null;", editor, StringComparison.Ordinal);

        // And put back after the checks, which draw every screen and with
        // each one take away what the last had said.
        Assert.Contains("    wearTheDesign();\n\n    // Drawing each screen put the line's example away", editor, StringComparison.Ordinal);
        Assert.Contains("    edShowTheLineWhileItIsChosen();\n    return found;\n}", editor, StringComparison.Ordinal);
    }

    // ------------------------------------------- each of a part made of several

    [Fact]
    public void Choosing_the_buttons_under_the_list_outlines_each_of_them()
    {
        // xniwo, discwright#98, 20 December 2026: "Highlight all that is
        // hidden". One box round them all said nothing of where each was.
        Assert.Equal(
            "500,314 200x38 | 500,361 200x38 | 500,408 200x38",
            AskOfAMenuStoodInFor("chooser", 28, "{}", "var b = edEachOf('actions'), s = [], i; for (i = 0; i < b.length; i++) { s.push(b[i].left + ',' + b[i].top + ' ' + b[i].width + 'x' + b[i].height); } return s.join(' | ');"));
    }

    [Fact]
    public void Exit_put_apart_is_not_one_of_them()
    {
        Assert.Equal(
            "500,314 200x38 | 500,361 200x38",
            AskOfAMenuStoodInFor("chooser", 28, "{ exit: { left: 20, top: 20 } }", "var b = edEachOf('actions'), s = [], i; for (i = 0; i < b.length; i++) { s.push(b[i].left + ',' + b[i].top + ' ' + b[i].width + 'x' + b[i].height); } return s.join(' | ');"));
    }

    [Fact]
    public void A_part_that_is_one_thing_is_not_outlined_again()
    {
        Assert.Equal(
            "0 0 0 0",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "return [edEachOf('panel').length, edEachOf('list').length, edEachOf('heading').length, edEachOf('exit').length].join(' ');"));
    }

    [Fact]
    public void Only_the_ones_the_screen_shows_are_outlined_and_one_alone_is_not()
    {
        Assert.Equal(
            "2 | 0",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var two, one; things.chooserManual.offsetWidth = 0; two = edEachOf('actions').length;"
                + " things.chooserExtras.offsetWidth = 0; one = edEachOf('actions').length; return two + ' | ' + one;"));
    }

    [Fact]
    public void Each_is_outlined_by_a_dotted_box_over_everything_on_the_menu()
    {
        Assert.Equal(
            "<div class=\"edEach\" style=\"left: 1px; top: 2px; width: 3px; height: 4px;\"></div>"
            + "<div class=\"edEach\" style=\"left: 5px; top: 6px; width: 7px; height: 8px;\"></div>",
            Ask("edOutlined([{ left: 1, top: 2, width: 3, height: 4 }, { left: 5, top: 6, width: 7, height: 8 }])"));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("    box = arranging.part ? edBoxOfPart(arranging.part) : null;\n    el(\"edEach\").innerHTML = box ? edOutlined(edEachOf(arranging.part)) : \"\";\n", editor, StringComparison.Ordinal);
        Assert.Contains("<div id=\\\"edEach\\\"></div>", editor, StringComparison.Ordinal);
        Assert.Contains(".edEach { position: absolute; border: 1px dotted #FFD24A;", editor, StringComparison.Ordinal);
    }

    // ------------------------------------------- the games' words and the lit ring

    [Fact]
    public void The_games_words_and_the_ring_of_a_lit_button_wear_colours_of_their_own()
    {
        // xniwo, discwright#98, 20 December 2026: "A game's text colour in the
        // menu could have a different colour to it's box border", a colour
        // "for any menu option when highlighted", and its thickness.
        string rules = Ask("theRulesTheButtonsWear(theDesignOf({ design: { buttons: { edge: '#123456', words: '#FF8800', lit: '#00FF66', litWidth: 3 } } }, true), '#dfe9ee').replace(/\\n/g, ' | ')");

        Assert.Contains("border: 1px solid #123456;", rules, StringComparison.Ordinal);
        Assert.Contains(".btn { color: #FF8800; }", rules, StringComparison.Ordinal);
        Assert.Contains(".btn[data-keys] { border-color: #00FF66; box-shadow: inset 0 0 0 3px #00FF66; }", rules, StringComparison.Ordinal);

        // A button that cannot be pressed is never lit, whatever the ring.
        Assert.Contains(".btn.dead[data-keys] { border-color: #1A2429; box-shadow: none; }", rules, StringComparison.Ordinal);
    }

    [Fact]
    public void A_thicker_ring_with_no_colour_of_its_own_is_the_headings_colour()
    {
        Assert.Contains(
            ".btn[data-keys] { border-color: #dfe9ee; box-shadow: inset 0 0 0 2px #dfe9ee; }",
            Ask("theRulesTheButtonsWear(theDesignOf({ design: { buttons: { litWidth: 2 } } }, true), '#dfe9ee')"),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ }")]
    [InlineData("{ words: '', lit: '', litWidth: 1 }")]
    [InlineData("{ words: 'orange', lit: 'bright', litWidth: 0 }")]
    public void Buttons_that_say_nothing_of_them_are_lit_as_the_menu_comes(string buttons)
    {
        string rules = Ask("theRulesTheButtonsWear(theDesignOf({ design: { buttons: " + buttons + " } }, true), '#dfe9ee')");

        Assert.DoesNotContain("color:", rules, StringComparison.Ordinal);
        Assert.DoesNotContain("data-keys", rules, StringComparison.Ordinal);
    }

    [Fact]
    public void The_ring_is_kept_between_one_pixel_and_four_and_a_word_that_is_no_colour_is_none()
    {
        Assert.Equal(
            "4 1 1 3 || #ABCDEF",
            Ask("(function () { function b(x) { return theDesignOf({ design: { buttons: x } }, true).buttons; }"
                + " return [b({ litWidth: 9 }).litWidth, b({ litWidth: 0 }).litWidth, b({ litWidth: 'x' }).litWidth, b({ litWidth: 3 }).litWidth].join(' ')"
                + " + ' |' + b({ words: 'red' }).words + '| ' + b({ lit: '#abcdef' }).lit; }())"));
    }

    [Fact]
    public void A_button_wearing_a_picture_is_lit_by_its_lit_picture_and_nothing_else()
    {
        string rules = Ask("theRulesTheButtonsWear(theDesignOf({ design: { buttons: { picture: 'b.png', words: '#FF8800', lit: '#00FF66', litWidth: 3 } } }, true), '#dfe9ee')");

        Assert.DoesNotContain("#00FF66", rules, StringComparison.Ordinal);
        Assert.DoesNotContain("#FF8800", rules, StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_sets_the_words_the_ring_and_the_edge_and_takes_them_back()
    {
        Assert.Equal(
            "#FF8800 #00FF66 #123456 2 |  | #FF8800 3 4 | #ABCDEF",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var b, said = []; edKeepTheDesk = function () {};"
                + " edColour('buttons.words', '#FF8800'); edColour('buttons.lit', '#00FF66'); edColour('buttons.edge', '#123456'); edStep('buttons.litWidth', 1);"
                + " b = theDesign().buttons; said.push([b.words, b.lit, b.edge, b.litWidth].join(' '));"
                + " edDo(function (d) { edButtonsOf(d).lit = ''; }); said.push(theDesign().buttons.lit);"
                + " edStep('buttons.litWidth', 1); edStep('buttons.litWidth', 1); edStep('buttons.litWidth', 1); edStep('buttons.litWidth', 1);"
                + " said.push(theDesign().buttons.words + ' 3 ' + theDesign().buttons.litWidth);"
                + " el = function () { return { value: '#abcdef', style: {} }; }; edTyped('buttons.words'); said.push(theDesign().buttons.words);"
                + " return said.join(' | ');"));
    }

    // ------------------------------------------- the rows every part has

    // xniwo, discwright#98, 20 December 2026: buttons that work for any part.
    // The seven rows are the same for every part, and grey where a part has
    // no such thing. This is the table the owner said yes to.
    [Theory]
    [InlineData("background", "", "")]
    [InlineData("border", "", "corners [Itself]")]
    [InlineData("border", "border: 'b.png', shaped: true", "[Itself]")]
    [InlineData("panel", "", "place wide high Fill solid")]
    [InlineData("buttons", "", "Fill Edge Letters Ring solid words [Usual Lit]")]
    [InlineData("buttons", "buttons: { picture: 'b.png' }", "words [Usual Lit]")]
    [InlineData("list", "", "place wide high Fill Edge Letters solid")]
    [InlineData("heading", "", "place wide Letters words")]
    [InlineData("actions", "", "place wide")]
    [InlineData("exit", "", "place wide")]
    [InlineData("line", "", "place wide Bar Behind progress")]
    [InlineData("bar", "", "place wide high Slider Behind bar")]
    [InlineData("corner", "", "place Fill Edge Sign solid")]
    [InlineData("windowButtons", "", "place Fill Edge Sign solid")]
    [InlineData("icon.check", "", "place [Usual Lit]")]
    [InlineData("icon.sound", "", "place [Usual Lit Off]")]
    [InlineData("picture0", "", "place wide high solid [Itself]")]
    [InlineData("picture2", "", "")]
    // Several: what every one of them has.
    [InlineData("panel picture0 picture1", "", "place wide high solid")]
    [InlineData("panel buttons", "", "Fill solid")]
    [InlineData("panel buttons", "buttons: { picture: 'b.png' }", "")]
    [InlineData("bar line", "", "place wide Behind ends")]
    [InlineData("heading buttons", "", "Letters words")]
    [InlineData("heading exit", "", "place wide")]
    [InlineData("list corner", "", "place Fill Edge solid")]
    [InlineData("icon.sound icon.check", "", "place")]
    public void Which_part_has_a_use_for_which_row(string parts, string design, string expected)
    {
        Assert.Equal(
            expected,
            Ask("(function () { var r = theRowsTheyShare('" + parts + "'.split(' '), { pictures: [{}, {}]" + (design.Length > 0 ? ", " + design : "") + " }), out = [], at, words;"
                + " function said(each) { words = []; for (at = 0; at < each.length; at++) { words.push(each[at].word); } return words.join(' '); }"
                + " if (r.place) { out.push('place'); } if (r.wide) { out.push('wide'); } if (r.high) { out.push('high'); } if (r.colours.length) { out.push(said(r.colours)); }"
                + " if (r.solid) { out.push('solid'); } if (r.words) { out.push('words'); } if (r.ends) { out.push(r.ends.indexOf(' ') > 0 ? 'ends' : r.ends); }"
                + " if (r.pictures.length) { out.push('[' + said(r.pictures) + ']'); } return out.join(' '); }())"));
    }

    // A row of the tools by its label, one of its buttons pressed, whether
    // one can be, and what Reset says it goes back to.
    private const string ARowOfTheTools =
        "edDraw = edDrawChosen = edSay = edSave = function () {}; theNextShownButton = function () { return null; };"
        + " function rowOf(label) { var each = theTools().split('<div class=\"edRow'), at; for (at = 0; at < each.length; at++) { if (each[at].indexOf('<label>' + label + '</label>') >= 0 && each[at].indexOf('>Reset</a>') > 0) { return each[at]; } } }"
        + " function does(label, word) { var r = rowOf(label), end = r.indexOf('; return false;\">' + word + '</a>'); return r.substring(r.lastIndexOf('onclick=\"', end) + 9, end); }"
        + " function pressed(label, word) { eval(does(label, word)); edDrawTools(); }"
        + " function reset(label) { return (does(label, 'Reset') ? 'back to ' : 'grey at ') + /title=\"Back to ([^\"]*)\"/.exec(rowOf(label))[1]; }";

    // xniwo, discwright#98, 25 December 2026: "A 'Default', 'Reset', or '100%'
    // button next to any - and + zoom function in the menu".
    [Theory]
    [InlineData("buttons", "Height", "+", "DISC.design.buttons.height", "grey at 38 | 40, back to 38 | 38, grey at 38")]
    [InlineData("buttons", "Height", "&#8211;", "DISC.design.buttons.height", "grey at 38 | 36, back to 38 | 38, grey at 38")]
    [InlineData("buttons", "Gap", "+", "DISC.design.buttons.gap", "grey at 9 | 10, back to 9 | 9, grey at 9")]
    [InlineData("buttons", "Ring", "+", "DISC.design.buttons.litWidth", "grey at 1 | 2, back to 1 | 1, grey at 1")]
    [InlineData("buttons", "Solid", "+", "DISC.design.buttons.opacity", "grey at 22 | 32, back to 22 | 22, grey at 22")]
    [InlineData("panel", "Solid", "&#8211;", "DISC.design.panel.opacity", "grey at 58 | 48, back to 58 | 58, grey at 58")]
    [InlineData("picture0", "Solid", "&#8211;", "edValueOfEach('picture0.opacity')", "grey at 100 | 90, back to 100 | 100, grey at 100")]
    [InlineData("heading", "Letters", "+", "edHeadingSize()", "grey at 17, as the look says | 18, back to 17, as the look says | 17, grey at 17, as the look says")]
    [InlineData("line", "Thick", "+", "DISC.design.progress.height", "grey at 4 | 5, back to 4 | 4, grey at 4")]
    [InlineData("icon.sound", "Size", "+", "edIconOf(DISC.design, 'sound').size || 30", "grey at 30 | 32, back to 30 | 30, grey at 30")]
    [InlineData("icon.close", "Size", "&#8211;", "edIconOf(DISC.design, 'close').size || 24", "grey at 24 | 22, back to 24 | 24, grey at 24")]
    [InlineData("border", "Corners", "+", "DISC.design.rounded", "grey at 12 px | 16, back to 12 px | 12, grey at 12 px")]
    [InlineData("background", "Zoom %", "+", "inHundreds(DISC.design.backgroundKept.zoom)", "grey at 100% | 110, back to 100% | 100, grey at 100%")]
    public void Every_number_with_a_minus_and_a_plus_goes_back_to_what_it_comes_as(string part, string label, string press, string value, string expected)
    {
        Assert.Equal(
            expected,
            AskOfAMenuStoodInFor("chooser", 28, "{ rounded: 12, icons: { sound: { picture: 'C:/a.png' }, close: { picture: 'C:/b.png' } }, pictures: [{ file: 'a.png', left: 70, top: 150, width: 180, height: 120 }] }",
                ARowOfTheTools + " var out = []; DISC.theLooksHeadingSize = 17; DISC.backgroundWhole = { file: 'c.png', wide: 1520, high: 960, across: 0.5, down: 0.5, zoom: 1, softPast: 2 }; edChoose('" + part + "'); edDrawTools();"
                + " out.push(reset('" + label + "')); pressed('" + label + "', '" + press + "'); out.push((" + value + ") + ', ' + reset('" + label + "')); pressed('" + label + "', 'Reset');"
                + " out.push((" + value + ") + ', ' + reset('" + label + "')); return out.join(' | ');"));
    }

    [Fact]
    public void No_row_has_a_minus_and_a_plus_without_a_reset_but_how_many_the_list_shows()
    {
        Assert.Equal(
            "list: Shows",
            AskOfAMenuStoodInFor("chooser", 28, "{ rounded: 12, list: { left: 20, top: 30, width: 200, height: 200 }, icons: { sound: { picture: 'C:/a.png' } }, pictures: [{ file: 'a.png', left: 70, top: 150, width: 180, height: 120 }] }",
                ARowOfTheTools + " var out = [], parts = ['background', 'border', 'panel', 'buttons', 'list', 'heading', 'actions', 'exit', 'line', 'bar', 'corner', 'windowButtons', 'icon.sound', 'icon.close', 'picture0'], at, rows, n;"
                + " DISC.backgroundWhole = { file: 'c.png', wide: 1520, high: 960, across: 0.5, down: 0.5, zoom: 1, softPast: 2 };"
                + " for (at = 0; at < parts.length; at++) { edChoose(parts[at]); rows = edTheChosensTools().split('<div class=\"edRow'); for (n = 1; n < rows.length; n++) {"
                + " if (rows[n].indexOf('>+</a>') >= 0 && rows[n].indexOf('>Reset</a>') < 0) { out.push(parts[at] + ': ' + /<label>([^<]*)</.exec(rows[n])[1]); } } } return out.join(', ');"));
    }

    // It wrote how solid they come as a choice of its own, so a menu put back
    // still said it was arranged, and one that says so needs a newer app.
    [Fact]
    public void The_small_buttons_put_back_say_nothing_of_themselves()
    {
        Assert.Equal(
            "back to 85 | nothing | #112233 only | nothing, no corner, grey",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                ARowOfTheTools + " var out = [], shown = /edDo\\(function \\(d\\) \\{ d\\.corner = null;[^\"]*\\}\\)/; function own() { var s = theDesign().smallButtons; return !s ? 'nothing' : s.colour + (s.opacity === undefined ? ' only' : ' ' + s.opacity); }"
                + " edChoose('corner'); edDrawTools(); pressed('Solid', '&#8211;'); out.push(reset('Solid')); pressed('Solid', 'Reset'); out.push(own());"
                + " DISC.design.smallButtons = { colour: '#112233' }; edDrawTools(); pressed('Solid', '&#8211;'); pressed('Solid', 'Reset'); out.push(own());"
                + " eval(shown.exec(theTools())[0]); edDrawTools(); out.push(own() + ', ' + (theDesign().corner ? 'A CORNER' : 'no corner') + ', ' + (shown.test(theTools()) ? 'NOT GREY' : 'grey')); return out.join(' | ');"));
    }

    [Fact]
    public void Reset_with_several_parts_chosen_puts_each_back_to_its_own()
    {
        Assert.Equal(
            "grey at 58 and 22 | 68 68, back to 58 and 22 | 58 22, grey at 58 and 22 | 70 22, back to 58 and 22 | 58 30, back to 58 and 22",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                ARowOfTheTools + " var out = []; function both() { return DISC.design.panel.opacity + ' ' + DISC.design.buttons.opacity; } arranging.several = ['panel', 'buttons']; edChoose('several'); edDrawTools();"
                + " out.push(reset('Solid')); pressed('Solid', '+'); out.push(both() + ', ' + reset('Solid')); pressed('Solid', 'Reset'); out.push(both() + ', ' + reset('Solid'));"
                + " DISC.design.panel.opacity = 70; edDrawTools(); out.push(both() + ', ' + reset('Solid')); DISC.design.panel.opacity = 58; DISC.design.buttons.opacity = 30; edDrawTools(); out.push(both() + ', ' + reset('Solid')); return out.join(' | ');"));
    }

    // The background's looks at the same place when it is no longer zoomed,
    // and Centre, which has nothing to do with how much, is grey in the middle.
    [Theory]
    [InlineData("{ across: 0.25, down: 1, zoom: 2 }", "0.25 1 1, Centre can be pressed")]
    [InlineData("{ across: 0.5, down: 0.5, zoom: 2 }", "0.5 0.5 1, Centre is grey")]
    public void The_backgrounds_reset_leaves_where_it_is_looked_at(string kept, string expected)
    {
        Assert.Equal(
            expected,
            AskOfAMenuStoodInFor("chooser", 28, "{ backgroundKept: " + kept + " }",
                ARowOfTheTools + " var its; DISC.backgroundWhole = { file: 'c.png', wide: 1520, high: 960, across: 0.5, down: 0.5, zoom: 1, softPast: 2 }; edChoose('background'); edDrawTools(); pressed('Zoom %', 'Reset');"
                + " its = DISC.design.backgroundKept; return [its.across, its.down, its.zoom].join(' ') + (/onclick=\"; return false;\">Centre</.test(theTools()) ? ', Centre is grey' : ', Centre can be pressed');"));
    }

    [Fact]
    public void Every_part_has_the_same_rows_in_the_same_order_and_the_ones_it_has_no_use_for_are_grey()
    {
        // The rows, their kind and their buttons are the same for every part,
        // so nothing moves when another is chosen. What is grey is no button.
        // The bar is not there on a disc whose list shows everything, until
        // it is given a place.
        string said = AskOfAMenuStoodInFor("chooser", 28, "{ corner: { left: 16, top: 16 }, icons: { sound: { left: 60, top: 16 } }, pictures: [{ file: 'a.png', left: 70, top: 150, width: 180, height: 120 }] }",
            "theNextShownButton = function () { return null; }; var out = [], parts = ['background', 'border', 'panel', 'buttons', 'list', 'heading', 'actions', 'exit', 'line', 'bar', 'corner', 'icon.sound', 'picture0'], at, t, rows, n, row, one;"
            + " for (at = 0; at < parts.length; at++) { edChoose(parts[at]); t = edTheChosensTools(); rows = t.substring(t.indexOf('<h3>'), t.indexOf('<h3>Only this part')).split('<div class=\"edRow').slice(1, 11); one = [];"
            + " for (n = 0; n < 9; n++) { row = rows[n]; one.push((/<label>([^<]*)</.exec(row) || ['', '-'])[1] + (row.indexOf(' edNone') === 0 ? ' grey' + (/onclick=\"ed|onchange|<input(?![^>]*disabled)/.test(row) ? ' BUT DOES' : '') : '')); }"
            + " out.push(parts[at] + ': ' + one.join(', ')); } return out.join('\\n');");

        Assert.Equal(
            """
            background: Place grey, Size grey, Colour grey,  grey, - grey, Solid grey, Words grey, Ends grey, Picture grey
            border: Place grey, Size grey, Colour grey,  grey, - grey, Solid grey, Words grey, Corners, Picture
            panel: Place, Size, Colour, , -, Solid, Words grey, Ends grey, Picture grey
            buttons: Place grey, Size grey, Colour, , -, Solid, Words, Ends grey, Picture
            list: Place, Size, Colour, , -, Solid, Words grey, Ends grey, Picture grey
            heading: Place, Size, Colour, , -, Solid grey, Words, Ends grey, Picture grey
            actions: Place, Size, Colour grey,  grey, - grey, Solid grey, Words grey, Ends grey, Picture grey
            exit: Place, Size, Colour grey,  grey, - grey, Solid grey, Words grey, Ends grey, Picture grey
            line: Place, Size, Colour, , -, Solid grey, Words grey, Ends, Picture grey
            bar: Place grey, Size grey, Colour, , -, Solid grey, Words grey, Ends, Picture grey
            corner: Place, Size grey, Colour, , -, Solid, Words grey, Ends grey, Picture grey
            icon.sound: Place, Size grey, Colour grey,  grey, - grey, Solid grey, Words grey, Ends grey, Picture
            picture0: Place, Size, Colour grey,  grey, - grey, Solid, Words grey, Ends grey, Picture
            """.Replace("\r\n", "\n", StringComparison.Ordinal),
            said.Replace("\r\n", "\n", StringComparison.Ordinal));
    }

    [Theory]
    // Sitting with the others, each gets a place of its own by a number
    // typed, as it does by being dragged. The rest of it is where it was.
    [InlineData("heading", "left", "40", "heading")]
    [InlineData("exit", "top", "20", "exit")]
    [InlineData("actions", "width", "150", "actions")]
    [InlineData("list", "left", "60", "list")]
    [InlineData("panel", "width", "240", "panel")]
    public void A_place_typed_for_a_part_that_sat_with_the_others_gives_it_one_of_its_own(string part, string key, string typed, string kept)
    {
        Assert.Equal(
            "none | " + typed + ", the other as it was: true | none",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var other = '" + (key == "left" ? "top" : "left") + "', was, own, out; edChoose('" + part + "'); was = edWhereItIs('" + part + "')[other]; out = [theDesign()." + kept + " ? 'some' : 'none'];"
                + " typed('" + part + "." + key + "', '" + typed + "'); own = theDesign()." + kept + "; out.push(own." + key + " + ', the other as it was: ' + (own[other] === was)); edUndo(); out.push(theDesign()." + kept + " ? 'some' : 'none'); return out.join(' | ');"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("wide")]
    public void No_number_typed_gives_a_part_no_place_of_its_own(string typed)
    {
        Assert.Equal("null", AskOfAMenuStoodInFor("chooser", 28, "{}", "edChoose('heading'); typed('heading.left', '" + typed + "'); return String(theDesign().heading || null);"));
    }

    private const string APanelAndTwoPictures =
        "{ panel: { left: 500, top: 0, width: 240, height: 480, colour: '#060E11', opacity: 58 }, pictures: [{ file: 'a.png', left: 70, top: 150, width: 180, height: 120 }, { file: 'b.png', left: 300, top: 200, width: 100, height: 60, opacity: 40 }] }";

    [Theory]
    // One press makes the panel and two pictures equally solid: from what the
    // first of them was. The box is empty while they differ.
    [InlineData("pressTheButton('+')", "68 68 68")]
    [InlineData("typed(id, '35')", "35 35 35")]
    [InlineData("typed(id, '')", "58 undefined 40")]
    [InlineData("typed(id, 'much')", "58 undefined 40")]
    public void Several_parts_are_made_equally_solid_at_once(string does, string expected)
    {
        Assert.Equal(
            "[] then " + expected,
            AskOfAMenuStoodInFor("chooser", 28, APanelAndTwoPictures,
                "var id = 'panel.opacity picture0.opacity picture1.opacity', was, d; edChooseThese(['panel', 'picture0', 'picture1']); was = '[' + /id=\"panel\\.opacity[^\"]*\" value=\"([^\"]*)\"/.exec(theTools())[1] + ']';"
                + " " + does + "; d = theDesign(); return was + ' then ' + d.panel.opacity + ' ' + d.pictures[0].opacity + ' ' + d.pictures[1].opacity;"));
    }

    [Theory]
    // Moved together by the box around them, and stopped together where the
    // first of them would be: a picture may hang half off the menu.
    [InlineData("left", "100", "100,150 180x120 | 330,200 100x60")]
    [InlineData("top", "0", "70,0 180x120 | 300,50 100x60")]
    [InlineData("left", "700", "480,150 180x120 | 710,200 100x60")]
    // A size is the same for each, and the places stay.
    [InlineData("width", "90", "70,150 90x120 | 300,200 90x60")]
    [InlineData("height", "50", "70,150 180x50 | 300,200 100x50")]
    [InlineData("width", "", "70,150 180x120 | 300,200 100x60")]
    [InlineData("left", "", "70,150 180x120 | 300,200 100x60")]
    public void A_place_typed_for_several_moves_them_together_and_a_size_is_given_to_each(string key, string typed, string expected)
    {
        Assert.Equal(
            expected,
            AskOfAMenuStoodInFor("chooser", 28, APanelAndTwoPictures,
                "var out = [], at, p; node('picture0', null, 80, 170, 180, 120); node('picture1', null, 310, 220, 100, 60); edChooseThese(['picture0', 'picture1']); typed('several." + key + "', '" + typed + "');"
                + " for (at = 0; at < 2; at++) { p = theDesign().pictures[at]; out.push(p.left + ',' + p.top + ' ' + p.width + 'x' + p.height); } return out.join(' | ');"));
    }

    [Fact]
    public void Several_say_the_size_they_share_and_nothing_where_they_differ()
    {
        Assert.Equal(
            "left 70 top 150 wide  high 60",
            AskOfAMenuStoodInFor("chooser", 28, "{ pictures: [{ file: 'a.png', left: 70, top: 150, width: 180, height: 60 }, { file: 'b.png', left: 300, top: 200, width: 100, height: 60 }] }",
                "var t; function box(id) { return new RegExp('id=\"several.' + id + '\" value=\"([^\"]*)\"').exec(t)[1]; } node('picture0', null, 80, 170, 180, 60); node('picture1', null, 310, 220, 100, 60); edChooseThese(['picture0', 'picture1']); t = theTools();"
                + " return 'left ' + box('left') + ' top ' + box('top') + ' wide ' + box('width') + ' high ' + box('height');"));
    }

    [Fact]
    public void The_boxes_say_what_the_design_says_and_a_picture_nobody_made_see_through_is_all_solid()
    {
        // The menu is drawn again after the tools are, so a place just typed
        // is read off the design, not off where the part still stands.
        Assert.Equal(
            "heading 500 then 40 | picture 100 | three []",
            AskOfAMenuStoodInFor("chooser", 28, APanelAndTwoPictures,
                "var out; function box(id) { return new RegExp('id=\"' + id + '\" value=\"([^\"]*)\"').exec(theTools())[1]; } edChoose('heading'); out = 'heading ' + box('heading.left'); typed('heading.left', '40'); out += ' then ' + box('heading.left');"
                + " edChoose('picture0'); out += ' | picture ' + box('picture0.opacity|picture.opacity'.split('|')[theTools().indexOf('picture0.opacity') < 0 ? 1 : 0]); edChooseThese(['panel', 'picture0', 'picture1']);"
                + " return out + ' | three [' + box('panel.opacity picture0.opacity picture1.opacity') + ']';"));
    }

    [Fact]
    public void The_colour_row_turns_to_each_colour_a_part_has_and_can_leave_one_out()
    {
        Assert.Equal(
            "Fill #122026 | Edge #27353B | #000000 | no line [] | Letters [] #FFFFFF then [] | a panel: Fill #060E11 | the buttons again: Letters",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var out = []; function now() { return /class=\"edB on\"[^>]*>(Fill|Edge|Letters|Ring)</.exec(theTools())[1]; } function box() { return /<input class=\"c\" id=\"[^\"]*\" value=\"([^\"]*)\"/.exec(theTools())[1]; }"
                + " edChoose('buttons'); out.push(now() + ' ' + box()); pressTheButton('Edge'); out.push(now() + ' ' + box()); edColour('buttons.edge', '#000000'); out.push(box()); pressTheButton('No line'); out.push('no line [' + theDesign().buttons.edge + ']');"
                + " pressTheButton('Letters'); typed('buttons.words', '#FFFFFF'); out.push('Letters [] ' + theDesign().buttons.words); typed('buttons.words', ''); out[out.length - 1] += ' then [' + theDesign().buttons.words + ']';"
                + " edChoose('panel'); out.push('a panel: ' + now() + ' ' + box()); edChoose('buttons'); out.push('the buttons again: ' + now()); return out.join(' | ');"));
    }

    [Theory]
    [InlineData("typed(ids, '#112233')", "#112233 #112233")]
    [InlineData("edColour(ids, '#445566')", "#445566 #445566")]
    [InlineData("typed(ids, 'red')", "#060E11 #122026")]
    [InlineData("typed(ids, '')", "#060E11 #122026")]
    public void A_colour_several_share_is_given_to_each(string does, string expected)
    {
        Assert.Equal(
            expected,
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var ids = 'panel.colour buttons.colour'; edPanelOf(theDesign()); edButtonsOf(theDesign()); arranging.part = 'panel'; " + does + "; return theDesign().panel.colour + ' ' + theDesign().buttons.colour;"));
    }

    [Fact]
    public void Words_and_ends_are_set_for_every_part_they_stand_for()
    {
        Assert.Equal(
            "right right | true true | false false | 12 0 and again 20",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "theNextShownButton = function () { return null; }; var out = [], d; edAlign('heading buttons', 'right'); d = theDesign(); out.push(d.headingAlign + ' ' + d.buttons.align);"
                + " edMakeRound('bar progress', true); out.push(d.bar.round + ' ' + d.progress.round); edMakeRound('bar progress', false); out.push(d.bar.round + ' ' + d.progress.round);"
                + " edMakeRound('corners', true); out.push(d.rounded); edMakeRound('corners', false); out[3] += ' ' + d.rounded; d.rounded = 20; edMakeRound('corners', true); out[3] += ' and again ' + d.rounded; return out.join(' | ');"));
    }

    [Fact]
    public void A_step_starts_from_what_is_shown_where_nobody_has_changed_it()
    {
        Assert.Equal(
            "solid 90 | two bigger: true",
            AskOfAMenuStoodInFor("chooser", 28, APanelAndTwoPictures,
                "var out; edDrawTheOutside = edDrawTheGrid = function () {}; edChoose('picture0'); edStep('picture.opacity', -10); out = 'solid ' + theDesign().pictures[0].opacity;"
                + " edChoose('icon.sound'); edIconOf(theDesign(), 'sound').picture = 'a.png'; edStep('icon.size', 2); return out + ' | two bigger: ' + (theDesign().icons.sound.size === howBigAnIconComes(false) + 2);"));
    }

    [Theory]
    // The one they share is lit, and none is where they differ.
    [InlineData("edTheWordsRow(d, 'heading buttons')", "d.headingAlign = 'left';", "Left")]
    [InlineData("edTheWordsRow(d, 'heading buttons')", "d.headingAlign = 'right';", "")]
    [InlineData("edTheEndsRow(d, 'bar progress')", "", "Square")]
    [InlineData("edTheEndsRow(d, 'bar progress')", "edBarOf(d).round = true;", "")]
    [InlineData("edTheEndsRow(d, 'bar progress')", "edBarOf(d).round = edInstallBarOf(d).round = true;", "Round")]
    public void A_row_several_share_lights_what_they_agree_on(string row, string first, string lit)
    {
        Assert.Equal(
            "[" + lit + "]",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "theNextShownButton = function () { return null; }; var d = theDesign(), found; " + first + " found = /class=\"edB on\"[^>]*>([^<]*)</.exec(" + row + "); return '[' + (found ? found[1] : '') + ']';"));
    }

    [Fact]
    public void The_picture_row_dresses_the_buttons_and_the_small_buttons_and_takes_it_off_again()
    {
        // The lit one is only ever seen in place of the usual one, so it is
        // not offered before it, and goes with it.
        Assert.Equal(
            "lit first: not offered | p.png l.png, says l.png | p.png [] | [] [] | sound u.png o.png | [] [] 0",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var out = [], ask = 'p.png', b, i; edDrawTheOutside = edDrawTheGrid = function () {}; edWhenChecked = function (file, then) { then(file); }; edAskForAPicture = function () { return ask; }; edChoose('buttons'); pressTheButton('Lit');"
                + " out.push('lit first: ' + (theTools().indexOf(\"edChooseButtonPicture('pictureLit')\") < 0 ? 'not offered' : 'OFFERED')); pressTheButton('Usual'); pressTheButton('Choose...'); ask = 'l.png'; pressTheButton('Lit'); pressTheButton('Choose...');"
                + " b = theDesign().buttons; out.push(b.picture + ' ' + b.pictureLit + ', says ' + /edFileOf\">([^<]*)</.exec(theTools())[1]); pressTheButton('Take it off'); out.push(b.picture + ' [' + b.pictureLit + ']'); b.pictureLit = 'l.png';"
                + " pressTheButton('Usual'); pressTheButton('Take it off'); out.push('[' + b.picture + '] [' + b.pictureLit + ']');"
                + " edChoose('icon.sound'); ask = 'u.png'; pressTheButton('Choose...'); ask = 'o.png'; arranging.pictureShown = 'Off'; edDrawTools(); pressTheButton('Choose...'); i = theDesign().icons.sound; out.push('sound ' + i.picture + ' ' + i.pictureOff); i.size = 40;"
                + " pressTheButton('Usual'); pressTheButton('Take it off'); out.push('[' + i.picture + '] [' + i.pictureOff + '] ' + i.size); return out.join(' | ');"));
    }

    [Fact]
    public void Another_file_for_a_picture_stays_where_it_was_as_it_was()
    {
        Assert.Equal(
            "{file:c.png,left:70,top:150,width:180,height:120,turned:15,opacity:40} | the dialog closed: c.png | taken off: 0",
            AskOfAMenuStoodInFor("chooser", 28, "{ pictures: [{ file: 'a.png', left: 70, top: 150, width: 180, height: 120, turned: 15, opacity: 40 }] }",
                "var out = [], ask = 'c.png', p; edWhenChecked = function (file, then) { then(file); }; edAskForAPicture = function () { return ask; }; edChoose('picture0'); pressTheButton('Another...'); p = theDesign().pictures[0];"
                + " out.push('{file:' + p.file + ',left:' + p.left + ',top:' + p.top + ',width:' + p.width + ',height:' + p.height + ',turned:' + p.turned + ',opacity:' + p.opacity + '}');"
                + " ask = ''; pressTheButton('Another...'); out.push('the dialog closed: ' + theDesign().pictures[0].file); pressTheButton('Take it off'); out.push('taken off: ' + theDesign().pictures.length); return out.join(' | ');"));
    }

    [Fact]
    public void Choosing_a_part_and_looking_at_its_tools_changes_nothing_of_the_design()
    {
        Assert.Equal(
            "as it was",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "theNextShownButton = function () { return null; }; var was = theDesignWritten(theDesign()), parts = ['background', 'border', 'panel', 'buttons', 'list', 'heading', 'actions', 'exit', 'line', 'bar', 'corner', 'windowButtons', 'icon.sound'], at;"
                + " for (at = 0; at < parts.length; at++) { edChoose(parts[at]); } edChooseThese(['panel', 'heading', 'list']); return was === theDesignWritten(theDesign()) ? 'as it was' : theDesignWritten(theDesign());"));
    }

    [Fact]
    public void A_colour_goes_to_windows_box_as_blue_green_red_and_comes_back_as_red_green_blue()
    {
        // Measured on the test machine, 22 December 2026: handed 0x3366CC,
        // the box gave back 0xCC6633, and the same when it was closed.
        Assert.Equal(
            "3368652 0 0 | #CC6633 #0000FF #000000 [] []",
            Ask("aColourAsWindowsTakesIt('#CC6633') + ' ' + aColourAsWindowsTakesIt('red') + ' ' + aColourAsWindowsTakesIt('') + ' | '"
                + " + aColourWindowsGave(13395507) + ' ' + aColourWindowsGave(255) + ' ' + aColourWindowsGave(0)"
                + " + ' [' + aColourWindowsGave(-1) + '] [' + aColourWindowsGave('blue') + ']'"));
    }

    [Fact]
    public void Any_colour_chosen_in_windows_box_is_worn_and_a_box_closed_changes_nothing()
    {
        // xniwo, discwright#98, 20 December 2026: "A custom colour picker for
        // editor components such as panel, button, bar".
        Assert.Equal(
            "#112233 1 | #112233 1 | #112233 1",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var said = [], undo; function asked(colour) { edAskWindowsForAColour = function () { return colour; }; edPickAColour('panel.colour', theDesign().panel ? theDesign().panel.colour : '#060E11');"
                + " said.push(theDesign().panel.colour + ' ' + arranging.undo.length); }"
                + " asked('#112233'); asked('#112233'.toLowerCase()); asked(''); return said.join(' | ');"));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Beside the one row every colour is in, and through the engine's own helper.
        Assert.Contains("edB(\"Any...\", \"edPickAColour('\" + ids + \"', '\" + value + \"')\", false, !colour)", editor, StringComparison.Ordinal);
        Assert.Contains("classid=\\\"clsid:3050f819-98b5-11cf-bb82-00aa00bdce0b\\\"", editor, StringComparison.Ordinal);
        Assert.Contains("return aColourWindowsGave(el(\"edColourAsker\").ChooseColorDlg(aColourAsWindowsTakesIt(colour)));", editor, StringComparison.Ordinal);
    }

    [Fact]
    public void Kept_showing_the_message_stays_whatever_is_chosen_and_goes_when_it_is_not()
    {
        // xniwo, discwright#98, 20 December 2026: "Choose to make the
        // verification message show or hide in the editor instead of
        // disappearing when you click away."
        Assert.Equal(
            "block block | none none",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var first; edKeepTheDesk = function () {}; edShowTheMessage(true); arranging.part = 'panel'; edShowTheLineWhileItIsChosen();"
                + " first = things.stillWanted.style.display + ' ' + things.restoreBar.style.display;"
                + " edShowTheMessage(false);"
                + " return first + ' | ' + things.stillWanted.style.display + ' ' + things.restoreBar.style.display;"));

        // A screen drawn under it, as the checks draw every one, puts the bar
        // away: it comes back with the message. Seen on the test machine: a
        // page opened with the message kept showing had no bar.
        Assert.Equal(
            "block block",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "edKeepTheDesk = function () {}; edShowTheMessage(true); arranging.part = 'panel'; things.restoreBar.style.display = 'none'; edShowTheLineWhileItIsChosen();"
                + " return things.stillWanted.style.display + ' ' + things.restoreBar.style.display;"));

        // Kept showing, it is there to be taken hold of like any other part.
        Assert.Equal(
            "line",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "edKeepTheDesk = function () {}; edShowTheMessage(true); arranging.part = ''; edShowTheLineWhileItIsChosen(); return edPartAt(600, 460);"));

        // Offered beside the grid, with the way it is lit, and kept with it.
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains(
            "edB(\"When chosen\", \"edShowTheMessage(false)\", !arranging.messageShown) + edB(\"Always\", \"edShowTheMessage(true)\", arranging.messageShown);",
            editor, StringComparison.Ordinal);
        Assert.Contains("    arranging.messageShown = shown === true;\n    edShowTheLineWhileItIsChosen();\n    edDrawChosen();\n    edDrawTools();\n    edKeepTheDesk();", editor, StringComparison.Ordinal);
    }

    [Fact]
    public void With_two_columns_the_parts_stay_in_sight_beside_what_is_chosen()
    {
        // xniwo, discwright#98, 20 December 2026: "Consider a two-column or
        // expanded editor layout, to avoid cut offs. That way you can lock
        // the positions of most editor options."
        Assert.Equal(
            "Nothing chosen | the panel | the list | parts the same: true | no tabs",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var out = [], parts; function rows() { return things.edParts.innerHTML.replace(/ on\"/g, '\"'); } function has(w) { return things.edTools.innerHTML.indexOf('<h3>' + w + '</h3>') >= 0; }"
                + " edChoose(''); parts = rows(); out.push(has('Nothing chosen') ? 'Nothing chosen' : 'something');"
                + " edChoose('panel'); out.push(has(\"The menu's panel\") ? 'the panel' : 'no panel'); edChoose('list'); out.push(has('The list') ? 'the list' : 'no list');"
                + " out.push('parts the same: ' + (parts === rows() && parts.indexOf('Its parts') >= 0 && parts.indexOf('Before it goes on a disc') >= 0));"
                + " out.push(theTools().indexOf('edShowTheTab') >= 0 ? 'tabs' : 'no tabs'); return out.join(' | ');"));
    }

    [Fact]
    public void With_one_column_the_parts_and_the_part_chosen_take_turns_in_it()
    {
        Assert.Equal(
            "parts | chosen part | parts | several chosen from the parts: parts | nothing chosen: parts",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var out = []; arranging.desk = theDeskAt(1, 1366, 728); function shows() { var t = things.edTools.innerHTML; return t.indexOf('Its parts') >= 0 ? 'parts' : t.indexOf(\"<h3>The menu's panel</h3>\") >= 0 ? 'chosen part' : 'other'; }"
                + " edChoose(''); out.push(shows()); edChoose('panel'); out.push(shows()); pressTheButton('Parts'); out.push(shows());"
                + " edChoose('several'); out.push('several chosen from the parts: ' + shows()); edChoose('panel'); edChoose(''); out.push('nothing chosen: ' + shows()); return out.join(' | ');"));
    }

    [Theory]
    // On a strip long enough, all of it. On a short one, how the screens are
    // placed, the grid and the message are with the parts, once.
    [InlineData(1920, 1152, "strip: screens placed grid message; parts:")]
    [InlineData(1560, 852, "strip: screens placed grid message; parts:")]
    [InlineData(1440, 852, "strip: screens placed grid message; parts:")]
    // The sizes are not on it any more, so a laptop has room for the rest.
    [InlineData(1366, 728, "strip: screens placed grid message; parts:")]
    [InlineData(1280, 672, "strip: screens; parts: placed grid message")]
    // Wide enough in the screen's pixels and not in the strip's own, which
    // is drawn at 125% here.
    [InlineData(1600, 1400, "strip: screens; parts: placed grid message")]
    public void What_the_strip_has_no_room_for_is_with_the_menus_parts(int roomWide, int roomHigh, string expected)
    {
        Assert.Equal(
            expected,
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var words = { screens: 'The main menu</a>', placed: '>Placed<', grid: '>Grid<', message: '>When chosen<' }; arranging.desk = theDeskAt(1, " + roomWide + ", " + roomHigh + "); edChoose('');"
                + " function holds(t) { var said = '', w; for (w in words) { if (t.indexOf(words[w]) >= 0) { said += ' ' + w; } } return said; }"
                + " return 'strip:' + holds(things.edAlways.innerHTML) + '; parts:' + holds(arranging.desk.columns === 2 ? things.edParts.innerHTML : things.edTools.innerHTML);"));
    }

    [Theory]
    [InlineData(1920, 1152)]
    [InlineData(1366, 728)]
    public void What_the_page_has_to_say_is_in_sight_whatever_is_chosen(int roomWide, int roomHigh)
    {
        // It was at the end of the tools, or among the parts: out of sight
        // with a part chosen that has many.
        Assert.Equal(
            "true true",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "arranging.desk = theDeskAt(1, " + roomWide + ", " + roomHigh + "); arranging.part = 'panel'; arranging.tab = 'part'; edTell('Kept as a file.'); arranging.unsaved = 'It could not be saved.'; edDrawTools();"
                + " var t = theTools(); function early(w) { var at = t.indexOf(w), first = t.indexOf('edGroup'); return at >= 0 && at < first; } return early('Kept as a file.') + ' ' + early('It could not be saved.');"));
    }

    // Said above the parts, and Add a picture is below them: with twenty
    // pictures on the list the column is scrolled past what was said. The
    // column it is not said in stays where it was, and so does this one when
    // there is nothing wrong.
    [Theory]
    [InlineData(1920, 1152, "parts 300, tools 200 | parts 0, tools 200")]
    [InlineData(1366, 728, "parts 300, tools 200 | parts 300, tools 0")]
    public void What_went_wrong_is_brought_into_sight(int roomWide, int roomHigh, string expected)
    {
        Assert.Equal(
            expected,
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "arranging.desk = theDeskAt(1, " + roomWide + ", " + roomHigh + "); things.edParts.scrollTop = 300; things.edTools.scrollTop = 200;"
                + " function at() { return 'parts ' + things.edParts.scrollTop + ', tools ' + things.edTools.scrollTop; }"
                + " edTell('Kept as a file.'); var said = at(); edTell('That would not open.', true); return said + ' | ' + at();"));
    }

    [Theory]
    [InlineData(1920, 1152)]
    [InlineData(1366, 728)]
    public void A_disc_of_one_game_has_no_screens_to_choose_between(int roomWide, int roomHigh)
    {
        Assert.Equal(
            "true | false false false",
            AskOfAMenuStoodInFor("game", 28, "{}",
                "var many; function has(w) { return theTools().indexOf(w) >= 0; } arranging.desk = theDeskAt(1, " + roomWide + ", " + roomHigh + "); edChoose(''); many = has('The main menu</a>') && has('>Placed<');"
                + " DISC.games = [{}]; things.edParts.innerHTML = ''; edDrawTools(); return many + ' | ' + has('The main menu</a>') + ' ' + has(\"A game's screen</a>\") + ' ' + has('>Placed<');"));
    }

    [Fact]
    public void The_strip_has_a_line_between_one_and_the_next_and_none_after_the_last()
    {
        Assert.Equal(
            "edBit edFirst,edBit,edBit edLast | edBit edFirst,edBit edLast",
            Ask("(function () { function kinds(h) { var m = h.match(/class=\"edBit[^\"]*/g), at; for (at = 0; at < m.length; at++) { m[at] = m[at].substring(7); } return m.join(','); }"
                + " return kinds(edBitsInARow('a', ['b', '', 'c', ''])) + ' | ' + kinds(edBitsInARow('a', ['', 'b'])); }())"));
    }

    [Fact]
    public void The_other_tab_is_shown_from_its_top()
    {
        Assert.Equal(
            "0",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "arranging.desk = theDeskAt(1, 1366, 728); edChoose('panel'); things.edTools.scrollTop = 300; pressTheButton('Parts'); return String(things.edTools.scrollTop);"));
    }

    [Fact]
    public void Another_screen_is_looked_at_with_the_tools_away_and_gone_back_from_as_it_was()
    {
        // The owner, 22 December 2026: "users should be able to preview how
        // would menu look on different resolutions".
        Assert.Equal(
            "nothing chosen, tools none, screen block, 1920 by 1080 at 100%, a sheet behind the menu | drawn at 150%, 3840 by 2160 at 100% | does not take hold, still previewing | list chosen at 1.5, tools block, screen none, clip auto, sheet back true, said of a screen: false, design as it was: true",
            AskOfAMenuStoodInFor("chooser", 28, "{ list: { left: 20, top: 30, width: 200, height: 200 } }",
                "var out = [], was; screen = { width: 1920, height: 1200, availWidth: 1920, availHeight: 1152 }; document.documentElement = { clientWidth: 1896, clientHeight: 1092 }; edDrawTheGrid = function () {};"
                + " edDrawTheHandlesAt = function () {}; arranging.size = 1.5; arranging.desk = theDeskAt(1.5, 1920, 1152); edChoose('list'); was = theDesignWritten(theDesign());"
                + " pressTheButton('Preview on...'); out.push((arranging.part === '' ? 'nothing' : arranging.part) + ' chosen, tools ' + things.edTools.style.display + ', screen ' + things.edScreen.style.display + ', ' + /\\d+ by \\d+ at \\d+%/.exec(said())[0] + (things.edBehind.style.left === things.stage.style.left && things.edBehind.style.top === things.stage.style.top && things.edBehind.style.width === Math.round(760 * arranging.size) + 'px' ? ', a sheet behind the menu' : ', NO SHEET'));"
                + " pressTheButton('3840 by 2160'); out.push(/drawn at \\d+%/.exec(said())[0] + ', ' + /\\d+ by \\d+ at \\d+%/.exec(said())[0]);"
                + " press(60, 60); out.push((arranging.held ? 'takes hold' : 'does not take hold') + ', ' + (arranging.preview ? 'still previewing' : 'gone back')); letGo();"
                + " pressTheButton('1366 by 768'); pressTheButton('200%'); edStopThePreview(); out.push(arranging.part + ' chosen at ' + arranging.size + ', tools ' + things.edTools.style.display + ', screen ' + things.edScreen.style.display + ', clip ' + things.stage.style.clip + ', sheet back ' + (things.edBehind.style.width === arranging.desk.stageWide + 'px' && things.edBehind.style.left === things.stage.style.left)"
                + " + ', said of a screen: ' + (said().indexOf('The menu is drawn at') >= 0) + ', design as it was: ' + (was === theDesignWritten(theDesign()))); return out.join(' | ');"));
    }

    [Theory]
    // The same presses while arranging, to know that they land on something.
    [InlineData("null", "takes hold, twice: list")]
    [InlineData("{ screen: 1, scaling: 1 }", "does not, twice: nothing")]
    public void A_press_on_another_screen_looked_at_does_nothing(string preview, string expected)
    {
        Assert.Equal(
            expected,
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var held; arranging.preview = " + preview + "; press(560, 150); held = arranging.held ? 'takes hold' : 'does not'; arranging.held = null; arranging.part = '';"
                + " point(560, 150); edPressedTwice(); return held + ', twice: ' + (arranging.part || 'nothing');"));
    }

    // xniwo, discwright#98, 25 December 2026: the zoom and Preview on had the
    // same numbers in the same place.
    [Fact]
    public void The_zoom_is_in_the_corner_and_goes_a_size_at_a_time_and_back_to_the_one_that_fits()
    {
        Assert.Equal(
            "150%, no more | to 1.25, no Fit | to 1, no less | to 1.25 | to 1.5 | to 1.25 | no sizes in the strip",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var out = []; edResize = function (s) { out.push('to ' + s); arranging.size = s; edDrawTheZoom(); }; function can(w) { return things.edZoom.innerHTML.indexOf('return false;\">' + w + '</a>') > 0 && things.edZoom.innerHTML.indexOf('onclick=\"; return false;\">' + w + '</a>') < 0; }"
                + " function go(w) { var h = things.edZoom.innerHTML, e = h.indexOf('; return false;\">' + w + '</a>'); eval(h.substring(h.lastIndexOf('onclick=\"', e) + 9, e)); }"
                + " function size() { return /<b>(.*?)<\\/b>/.exec(things.edZoom.innerHTML)[1]; }"
                + " arranging.sizes = [1, 1.25, 1.5]; arranging.fits = 1.25; arranging.size = 1.5; arranging.desk = theDeskAt(1.5, 1920, 1032); edDrawTools();"
                + " out.push(size() + (can('+') ? '' : ', no more') + (can('Fit') ? '' : ', no Fit'));"
                + " go('&#8211;'); out[1] += can('Fit') ? '' : ', no Fit'; go('&#8211;'); out[2] += can('&#8211;') ? '' : ', no less'; go('+'); go('+'); go('Fit');"
                + " out.push(things.edAlways.innerHTML.indexOf('%') < 0 ? 'no sizes in the strip' : 'STILL IN THE STRIP'); return out.join(' | ');"));
    }

    [Theory]
    [InlineData("[1]", "null", "none")]
    [InlineData("[1, 1.25]", "null", "block")]
    [InlineData("[1, 1.25]", "{ screen: 1, scaling: 1 }", "none")]
    public void The_zoom_is_there_with_a_size_to_choose_and_not_over_another_screen(string sizes, string preview, string shown)
    {
        Assert.Equal(
            shown + (shown == "none" ? " and empty" : " and says it"),
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "arranging.sizes = " + sizes + "; arranging.preview = " + preview + "; edDrawTools(); return things.edZoom.style.display + (things.edZoom.innerHTML ? ' and says it' : ' and empty');"));
    }

    [Theory]
    // Along the foot of the tools, which end where it begins, drawn as big as
    // they are; and on a screen with one size they have all of the column.
    [InlineData(1920, 1032, "864 then 934 to 972")]
    [InlineData(3840, 2112, "1260 then 1995 to 2052")]
    [InlineData(1366, 728, "598 then 668 to 668")]
    public void The_tools_end_where_the_zoom_begins(int roomWide, int roomHigh, string expected)
    {
        Assert.Equal(
            expected,
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var t, z; screen = { width: " + roomWide + ", availWidth: " + roomWide + ", availHeight: " + roomHigh + " }; edDrawTheHandlesAt = function () {}; theWindowWasMadeAnotherSize = function () { return false; };"
                + " document.documentElement = {}; edLookWhichSizesFit(); edPlaceTheDesk(arranging.fits); t = things.edTools.style; z = things.edZoom.style;"
                + " return parseInt(t.height, 10) + ' then ' + parseInt(z.top, 10) + ' to ' + Math.round(parseInt(z.top, 10) + (z.height === 'auto' ? 0 : parseInt(z.height, 10)) * arranging.desk.tools);"));
    }

    // Another screen keeps the real size, going back leaves it, and what is
    // seen of the menu is cut to the room so it is not over the words.
    [Fact]
    public void A_screen_is_looked_at_as_big_as_it_really_is_when_asked_to_be()
    {
        Assert.Equal(
            "57% whole auto | real scale(1.25) auto, 1856 by 828 seen, the menu at 473px, its button lit | real scale(1.5) rect | real scale(1.5) rect | whole again | whole when opened again",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var out = []; screen = { width: 1920, height: 1080, availWidth: 1920, availHeight: 1032 }; document.documentElement = { clientWidth: 1896, clientHeight: 972 }; edDrawTheGrid = edDrawTheHandlesAt = function () {}; arranging.desk = theDeskAt(1.5, 1920, 1032);"
                + " function how() { return (arranging.preview.real ? 'real ' + things.stage.style.msTransform : 'whole') + ' ' + things.stage.style.clip.substring(0, 4); }"
                + " edPreviewOn(2, 1.25); out.push((/here at (\\d+)%/.exec(said())[1] + '%') + ' ' + how()); pressTheButton('Real size');"
                + " out.push(how() + ', ' + parseInt(things.edScreen.style.width, 10) + ' by ' + parseInt(things.edScreen.style.height, 10) + ' seen, the menu at ' + things.stage.style.left + (/class=\"edB on\"[^>]*>Real size</.test(things.edAlways.innerHTML) ? ', its button lit' : '')); arranging.desk = theDeskAt(1, 1366, 728); pressTheButton('3840 by 2160'); out.push(how());"
                + " pressTheButton('150%'); out.push(how()); pressTheButton('Real size'); out.push(arranging.preview.real ? 'STILL REAL' : 'whole again');"
                + " pressTheButton('Real size'); edPlaceTheDesk = function () {}; edStopThePreview(); edPreviewOn(1, 1); out.push(arranging.preview.real ? 'REAL' : 'whole when opened again'); return out.join(' | ');"));
    }

    [Fact]
    public void Several_parts_chosen_are_still_chosen_after_a_look_at_another_screen()
    {
        Assert.Equal(
            "several: list panel",
            AskOfAMenuStoodInFor("chooser", 28, "{ list: { left: 20, top: 30, width: 200, height: 200 }, panel: { left: 300, top: 50, width: 300, height: 200 } }",
                "screen = { width: 1920, height: 1200, availWidth: 1920, availHeight: 1152 }; document.documentElement = { clientWidth: 1896, clientHeight: 1092 }; edDrawTheGrid = edDrawTheHandlesAt = function () {};"
                + " arranging.desk = theDeskAt(1.5, 1920, 1152); arranging.several = ['list', 'panel']; edChoose('several'); edPreviewOn(0, 2); edPreviewOn(1, 1); edStopThePreview(); return arranging.part + ': ' + arranging.several.join(' ');"));
    }

    [Fact]
    public void On_a_screen_too_small_the_menu_is_cut_off_where_that_screen_ends()
    {
        // 683 by 384, which none of the screens it offers is: less the
        // taskbar and the title bar, 683 by 305 of the menu's 760 by 480.
        Assert.Equal(
            "rect(0px, 683px, 305px, 0px) then auto",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var cut; screen = { width: 1920, height: 1200, availWidth: 1920, availHeight: 1152 }; document.documentElement = { clientWidth: 1896, clientHeight: 1092 }; edDrawTheGrid = edDrawTheHandlesAt = function () {};"
                + " arranging.desk = theDeskAt(1.5, 1920, 1152); ED_SCREENS[0] = { wide: 683, high: 384 }; edPreviewOn(0, 1); cut = things.stage.style.clip; edPreviewOn(1, 1); return cut + ' then ' + things.stage.style.clip;"));
    }

    [Fact]
    public void A_title_bar_is_written_in_as_much_bigger_as_Windows_draws_it()
    {
        // The menu has no room to grow on this screen: only what Windows draws does.
        Assert.Equal(
            "true, the menu the same: true",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "function big() { return parseInt(/font-size: (\\d+)px/.exec(things.edScreen.innerHTML)[1], 10); } var once, twice, was; screen = { width: 1920, height: 1200, availWidth: 1920, availHeight: 1152 }; document.documentElement = { clientWidth: 1896, clientHeight: 1092 }; edDrawTheGrid = edDrawTheHandlesAt = function () {};"
                + " arranging.desk = theDeskAt(1.5, 1920, 1152); edPreviewOn(0, 1); once = big(); was = things.stage.style.msTransform; edPreviewOn(0, 2); twice = big(); return (twice >= 2 * once - 1 && twice > once) + ', the menu the same: ' + (was === things.stage.style.msTransform);"));
    }

    [Theory]
    [InlineData(27, "false")]
    [InlineData(90, "true")]
    [InlineData(37, "true")]
    public void While_another_screen_is_looked_at_only_escape_does_anything(int key, string stillLooking)
    {
        Assert.Equal(
            stillLooking + " and nothing undone",
            AskOfAMenuStoodInFor("chooser", 28, "{ list: { left: 20, top: 30, width: 200, height: 200 } }",
                "var undone = 0; screen = { width: 1366, height: 768, availWidth: 1366, availHeight: 728 }; document.documentElement = { clientWidth: 1342, clientHeight: 668 }; edDrawTheGrid = edDrawTheHandlesAt = function () {}; edUndo = function () { undone++; };"
                + " arranging.desk = theDeskAt(1, 1366, 728); edPreviewOn(0, 1); window.event = { keyCode: " + key + ", ctrlKey: " + (key == 90 ? "true" : "false") + ", srcElement: null }; edKey();"
                + " return !!arranging.preview + ' and ' + (undone ? 'undone' : 'nothing undone');"));
    }

    // ------------------------------------------- how big the menu opens

    private const string ABigScreen =
        "var out = []; screen = { width: 1920, height: 1080, availWidth: 1920, availHeight: 1032 }; document.documentElement = { clientWidth: 1896, clientHeight: 972 }; edDrawTheGrid = edDrawTheHandlesAt = function () {}; arranging.desk = theDeskAt(1.5, 1920, 1032);"
        + " function lit() { return /class=\"edB on\"[^>]*>([^<]*)</.exec(things.edSays.innerHTML)[1]; }"
        + " function how() { return lit() + ', drawn at ' + /drawn at (\\d+)%/.exec(said())[1] + ', kept as ' + (whatAFileSays(theDesignWritten(theDesign())).opensAt || 'nothing') + (/no room for (\\d+)%/.test(said()) ? ', no room for ' + RegExp.$1 : ''); }"
        + " function key(code) { window.event = { keyCode: code, ctrlKey: true, srcElement: null }; return edKey(); }";

    [Fact]
    public void How_big_the_menu_opens_is_chosen_where_it_is_seen()
    {
        Assert.Equal(
            "to suit the screen, drawn at 100, kept as nothing | at 150%, drawn at 150, kept as 150 | at 300%, drawn at 200, kept as 300, no room for 300 | at 300%, drawn at 300, kept as 300 | at 100%, drawn at 100, kept as 100 | to suit the screen, drawn at 150, kept as nothing",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                ABigScreen + " edPreviewOn(1, 1); out.push(how()); pressTheButton('at 150%'); out.push(how()); pressTheButton('at 300%'); out.push(how()); pressTheButton('3840 by 2160'); out.push(how());"
                + " pressTheButton('at 100%'); out.push(how()); pressTheButton('to suit the screen'); out.push(how()); return out.join(' | ');"));
    }

    // Every one of them is there, and drawn as one of the design's changes:
    // one step back on the arranging page undoes it.
    [Fact]
    public void The_size_is_a_change_like_any_other()
    {
        Assert.Equal(
            "8 to choose from, 1 to undo, then by the screen again",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                ABigScreen + " var many; edPreviewOn(1, 1); many = things.edSays.innerHTML.match(/class=\"edB/g).length; pressTheButton('at 200%'); edPlaceTheDesk = function () {}; edStopThePreview(); many += ' to choose from, ' + arranging.undo.length + ' to undo';"
                + " edUndo(); return many + ', then ' + (theDesign().opensAt ? 'STILL ' + theDesign().opensAt : 'by the screen again');"));
    }

    // The keys a finished menu has, here on the screen looked at.
    [Theory]
    [InlineData("edPreviewOn(1, 1)", "at 125% at 150% at 200% at 200% / at 150% at 125% at 100% at 100% / to suit the screen")]
    [InlineData("edPreviewOn(0, 1)", "at 125% at 125% at 125% at 125% / at 100% at 100% at 100% at 100% / to suit the screen")]
    // Where the screen would have it at 150%, on from there.
    [InlineData("edPreviewOn(3, 1)", "at 200% at 250% at 300% at 400% / at 300% at 250% at 200% at 150% / to suit the screen")]
    // No room for more than it has: still the screen's to say.
    [InlineData("edPreviewOn(0, 2)", "to suit the screen to suit the screen to suit the screen to suit the screen / to suit the screen to suit the screen to suit the screen to suit the screen / to suit the screen")]
    public void The_same_keys_as_on_a_finished_menu_choose_it(string screen, string expected)
    {
        Assert.Equal(
            expected,
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                ABigScreen + " var at; " + screen + "; for (at = 0; at < 4; at++) { key(187); out.push(lit()); } out.push('/'); for (at = 0; at < 4; at++) { key(109); out.push(lit()); } out.push('/'); key(48); out.push(lit()); return out.join(' ');"));
    }

    [Fact]
    public void And_so_does_ctrl_with_the_wheel()
    {
        Assert.Equal(
            "false at 125%, false to suit the screen",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                ABigScreen + " edPreviewOn(1, 1); window.event = { ctrlKey: true, wheelDelta: 120 }; out.push(edWheel() + ' ' + lit()); pressTheButton('to suit the screen'); window.event = { ctrlKey: true, wheelDelta: -120 }; out.push(edWheel() + ' ' + lit()); return out.join(', ');"));
    }

    // While it is arranged they are the zoom's, in the corner, and choose
    // nothing for the disc. Not while a word is typed.
    [Fact]
    public void While_it_is_arranged_the_keys_are_the_zooms()
    {
        Assert.Equal(
            "1.5: false 1.25 false 1 false 1 false 1.25 false 1.5, fits, true 1.5, opens at nothing",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                ABigScreen + " function press(code) { out.push(key(code) + ' ' + arranging.size); } edPlaceTheDesk = function (size) { arranging.size = size; }; edResize = function (size) { arranging.size = size; }; edLookWhichSizesFit(); arranging.size = arranging.fits;"
                + " press(189); press(189); press(109); press(107); press(48); var typed; window.event = { keyCode: 189, ctrlKey: true, srcElement: { tagName: 'INPUT' } }; typed = edKey() + ' ' + arranging.size;"
                + " return arranging.fits + ': ' + out.join(' ') + (arranging.size === arranging.fits ? ', fits' : '') + ', ' + typed + ', opens at ' + (theDesign().opensAt || 'nothing');"));
    }

    // The whole menu kept as a file says it, as the whole menu's own, and a
    // part of one does not.
    [Theory]
    [InlineData("template", "200 200")]
    [InlineData("panel", "nothing 125")]
    [InlineData("buttons", "nothing 125")]
    public void A_whole_menu_kept_as_a_file_takes_its_size_along(string kind, string expected)
    {
        Assert.Equal(
            expected,
            Ask("(function () { var from = { opensAt: 200, panel: { left: 1, top: 2, width: 300, height: 200 }, buttons: { height: 40 } }, kept, took;"
                + " kept = whatAFileSays(aPartToKeep(from, '" + kind + "', 0).text); took = aDesignWithAPart({ opensAt: 125 }, kept, 'C:/kept').design; return (kept.opensAt || 'nothing') + ' ' + (took.opensAt || 'nothing'); }())"));

        // And a file that holds nothing else is a menu all the same.
        Assert.Equal("200", Ask("String(aDesignWithAPart({}, whatAFileSays(aPartToKeep({ opensAt: 200 }, 'template', 0).text), 'C:/kept').design.opensAt)"));
    }

    [Theory]
    [InlineData(1366, 0)]
    [InlineData(1536, 0)]
    [InlineData(1920, 1)]
    [InlineData(2560, 2)]
    [InlineData(5120, 3)]
    [InlineData(1024, 0)]
    public void It_begins_with_the_screen_most_like_this_one(int wide, int expected)
    {
        Assert.Equal(
            expected.ToString(System.Globalization.CultureInfo.InvariantCulture) + " 1",
            Ask("(function () { var got; screen = { width: " + wide + " }; edPreviewOn = function (s, z) { got = s + ' ' + z; }; edPreviewOnAScreen(); return got; }())"));
    }

    [Theory]
    [InlineData(96, "1")]
    [InlineData(120, "1.25")]
    [InlineData(144, "1.5")]
    // 175%, which is not one of the four: the one below it.
    [InlineData(168, "1.5")]
    [InlineData(192, "2")]
    [InlineData(288, "2")]
    public void And_at_the_scaling_this_one_has(int dots, string scaling)
    {
        Assert.Equal(
            "1 " + scaling,
            Ask("(function () { var got; screen = { width: 1920, deviceXDPI: " + dots + " }; edPreviewOn = function (s, z) { got = s + ' ' + z; }; edPreviewOnAScreen(); return got; }())"));
    }

    [Fact]
    public void How_the_screens_are_placed_and_what_the_grid_does_are_said_under_the_menu_when_chosen()
    {
        Assert.Equal(
            "the main menu only | share their places | Every 10 pixels | nothing of the grid",
            AskOfAMenuStoodInFor("chooser", 28, "{ panel: { left: 10, top: 20, width: 240, height: 200 } }",
                "var out = []; edDrawTheGrid = edKeepTheDesk = function () {}; function has(w) { return said().indexOf(w) >= 0 ? w : 'not said: ' + said(); } edDrawTools();"
                + " pressTheButton('Each its own way'); out.push(has('the main menu only')); pressTheButton('Together'); out.push(has('share their places'));"
                + " pressTheButton('Points'); out.push(has('Every 10 pixels')); pressTheButton('Off'); out.push(said().indexOf('Every 10') >= 0 ? 'still said' : 'nothing of the grid'); return out.join(' | ');"));
    }

    [Fact]
    public void The_message_is_stretched_by_its_sides_and_keeps_its_width_when_moved()
    {
        Assert.Equal(
            "true true true false false false",
            Ask("edStretches('line') + ' ' + edStretchesBy('line', 'e') + ' ' + edStretchesBy('line', 'w') + ' ' + edStretchesBy('line', 'n')"
                + " + ' ' + edStretchesBy('line', 'se') + ' ' + edStretchesBy('exit', 'e')"));

        // Moved it keeps the width it had; stretched it takes the new one.
        Assert.Equal(
            "{left:300,top:100,width:240} {left:300,top:100,width:180}",
            Ask("(function () { var a, b; DISC = { design: { line: { left: 1, top: 2, width: 240 } } }; edPut('line', { left: 300, top: 100, width: 5, height: 5 });"
                + " a = shown(DISC.design.line); edPut('line', { left: 300, top: 100, width: 180, height: 5 }, true); b = shown(DISC.design.line); return a + ' ' + b; }())"));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Stretched by a side, the height stays as it is and it is never
        // narrower than a few words; the drag says it was a stretch.
        Assert.Contains("? aBoxStretched(held.box, held.handle, dx, 0, LINE_NARROWEST, 8, false,", editor, StringComparison.Ordinal);
        Assert.Contains("    edPut(part, box, !!held.handle);", editor, StringComparison.Ordinal);
        Assert.Contains("        show = edStretchesBy(arranging.part, handles[at]);", editor, StringComparison.Ordinal);
    }

    [Fact]
    public void The_message_is_dragged_out_typed_into_place_and_put_back()
    {
        Assert.Equal(
            "{left:200,top:290,width:200} then {left:40,top:290,width:320} then null",
            AskOfAMenuStoodInFor("chooser", 28, "{}",
                "var out, typedIn; edChoose('line'); edShowTheLineWhileItIsChosen(); drag(600, 460, 300, 300, { alt: true }); out = shown(theDesign().line);"
                + " typed('line.left', '40'); typed('line.width', '320'); typedIn = shown(theDesign().line);"
                + " edPut('line', { left: 300, top: 100, width: 5, height: 5 });"
                + " edDo(function (d) { d.line = null; });"
                + " return out + ' then ' + typedIn + ' then ' + String(theDesign().line);"));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("design.line = { left: box.left, top: box.top, width: design.line && !stretched ? design.line.width : box.width };", editor, StringComparison.Ordinal);
        Assert.Contains("html += edPartRow(\"line\", \"Message\", design.line ? \"on its own\" : design.lineIn === \"corner\" ? \"in its corner\" : \"in the panel\");", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"Under the buttons\", \"edDo(function (d) { d.line = null; d.lineIn = 'panel'; })\", !design.line && !corner)", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"In its corner\", \"edDo(function (d) { d.line = null; d.lineIn = 'corner'; })\", corner)", editor, StringComparison.Ordinal);

        // And it goes with a panel or a whole template kept as a file.
        Assert.Contains("    if (tidy.line) { kept.line = tidy.line; }", editor, StringComparison.Ordinal);
        Assert.Contains("    if ((whole || says.kind === \"panel\") && tidy.line) {\n        says.line = tidy.line;", editor, StringComparison.Ordinal);
        Assert.Contains("        given.line = said.line;", editor, StringComparison.Ordinal);
        Assert.Contains("        now.line = clean.line;", editor, StringComparison.Ordinal);
    }

    // ------------------------------- a picture turned, flipped, see-through

    [Fact]
    public void What_a_picture_wears_is_read_tidied_and_written_and_the_page_agrees()
    {
        // xniwo, 12 December 2026, and the owner: all three at once.
        const string Given = """{ "pictures": [ { "file": "a.png", "left": 10, "top": 20, "width": 100, "height": 60, "opacity": 40, "turned": 450, "flipAcross": true, "flipDown": true } ] }""";
        MenuDesign? design = MenuDesign.Read(Given);

        Assert.NotNull(design);
        Assert.Equal([new DesignPicture("a.png", 10, 20, 100, 60, 40, 90, true, true)], design.PicturesOrNone);
        Assert.Contains("\"opacity\":40,\"turned\":90,\"flipAcross\":true,\"flipDown\":true", string.Concat(design.Written().Where(each => !char.IsWhiteSpace(each))), StringComparison.Ordinal);
        Assert.Equal("{left:10,top:20,width:100,height:60,opacity:40,turned:90,flipAcross:true,flipDown:true}",
            Ask("shown(aPicturesBox({ left: 10, top: 20, width: 100, height: 60, opacity: 40, turned: 450, flipAcross: true, flipDown: true }))"));
    }

    [Theory]
    [InlineData(0, 5)]          // never quite nothing: it could not be found again
    [InlineData(-30, 5)]
    [InlineData(250, 100)]
    [InlineData(73, 73)]
    public void A_picture_is_never_quite_see_through_and_never_more_than_solid(int given, int kept)
    {
        MenuDesign? design = MenuDesign.Read($"{{ \"pictures\": [ {{ \"file\": \"a.png\", \"left\": 0, \"top\": 0, \"width\": 50, \"height\": 50, \"opacity\": {given} }} ] }}");

        Assert.NotNull(design);
        Assert.Equal(kept, design.PicturesOrNone[0].Opacity);
        Assert.Equal(kept == 100 ? "undefined" : kept.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Ask($"String(aPicturesBox({{ left: 0, top: 0, width: 50, height: 50, opacity: {given} }}).opacity)"));
    }

    [Theory]
    [InlineData(-90, 270)]
    [InlineData(360, 0)]
    [InlineData(725, 5)]
    [InlineData(45, 45)]
    public void A_picture_is_turned_by_less_than_once_round(int given, int kept)
    {
        MenuDesign? design = MenuDesign.Read($"{{ \"pictures\": [ {{ \"file\": \"a.png\", \"left\": 0, \"top\": 0, \"width\": 50, \"height\": 50, \"turned\": {given} }} ] }}");

        Assert.NotNull(design);
        Assert.Equal(kept, design.PicturesOrNone[0].Turned);
        Assert.Equal(kept == 0 ? "undefined" : kept.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Ask($"String(aPicturesBox({{ left: 0, top: 0, width: 50, height: 50, turned: {given} }}).turned)"));
    }

    [Fact]
    public void A_picture_nobody_turned_is_written_as_it_always_was()
    {
        MenuDesign? design = MenuDesign.Read("""{ "pictures": [ { "file": "a.png", "left": 10, "top": 20, "width": 100, "height": 60, "opacity": 100, "turned": 0, "flipAcross": false } ] }""");

        Assert.NotNull(design);

        string written = design.Written();

        Assert.DoesNotContain("opacity", written, StringComparison.Ordinal);
        Assert.DoesNotContain("turned", written, StringComparison.Ordinal);
        Assert.DoesNotContain("flip", written, StringComparison.Ordinal);
        Assert.Equal("{left:10,top:20,width:100,height:60}",
            Ask("shown(aPicturesBox({ left: 10, top: 20, width: 100, height: 60, opacity: 100, turned: 0, flipAcross: false, flipDown: 'yes' }))"));
    }

    [Fact]
    public void The_page_draws_a_picture_as_solid_as_it_is_turned_and_flipped()
    {
        Assert.Equal("", Ask("howAPictureIsTurned({ left: 1 })"));
        Assert.Equal("rotate(90deg)", Ask("howAPictureIsTurned({ turned: 90 })"));
        Assert.Equal("scaleX(-1)", Ask("howAPictureIsTurned({ flipAcross: true })"));
        Assert.Equal("rotate(45deg) scaleX(-1) scaleY(-1)", Ask("howAPictureIsTurned({ turned: 45, flipAcross: true, flipDown: true })"));

        string drawn = File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("picture.style.opacity = DESIGN.pictures[at].opacity ? String(DESIGN.pictures[at].opacity / 100) : \"\";", drawn, StringComparison.Ordinal);
        Assert.Contains("picture.style.msTransform = howAPictureIsTurned(DESIGN.pictures[at]);", drawn, StringComparison.Ordinal);
        Assert.Contains("picture.style.transform = howAPictureIsTurned(DESIGN.pictures[at]);", drawn, StringComparison.Ordinal);
    }

    [Fact]
    public void Moving_a_picture_or_keeping_it_as_a_file_carries_what_it_wears()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Dragged or stretched, kept as a part, and used from a part: each
        // told the picture again by its place alone.
        Assert.Contains("design.pictures[at] = wearingWhatAPictureWore({ file: first.file, left: box.left, top: box.top, width: box.width, height: box.height }, first);", editor, StringComparison.Ordinal);
        Assert.Contains("picture = wearingWhatAPictureWore({ file: beside(picture.file), left: picture.left, top: picture.top, width: picture.width, height: picture.height }, picture);\n                says.pictures.push(", editor, StringComparison.Ordinal);
        Assert.Contains("picture = wearingWhatAPictureWore({ file: beside(picture.file), left: picture.left, top: picture.top, width: picture.width, height: picture.height }, picture);\n                given.pictures.push(", editor, StringComparison.Ordinal);
        Assert.Equal("{file:x.png,left:1,opacity:30,turned:180,flipDown:true}",
            Ask("shown(wearingWhatAPictureWore({ file: 'x.png', left: 1 }, { opacity: 30, turned: 180, flipDown: true, flipAcross: 1 }))"));
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("90", 270)]     // turned a quarter and flipped across still points the way it did
    [InlineData("270", 90)]
    [InlineData("180", 180)]
    [InlineData("30", 330)]
    [InlineData("undefined", 0)]
    [InlineData("-90", 90)]
    public void A_picture_flipped_as_it_is_seen_is_turned_the_other_way_round(string turned, int after)
    {
        Assert.Equal(after.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask($"String(aFlipTurnsItBack({turned}))"));
    }

    [Fact]
    public void The_tools_turn_a_picture_by_quarters_flip_it_and_take_how_solid_it_is()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("edNumber(\"Turned\", \"picture.turned\", picture.turned || 0)", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"Left\", \"edTurnPicture(\" + at + \", -90)\") + edB(\"Right\", \"edTurnPicture(\" + at + \", 90)\")", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"Across\", \"edFlipPicture(\" + at + \", 'flipAcross')\", picture.flipAcross === true) + edB(\"Down\", \"edFlipPicture(\" + at + \", 'flipDown')\", picture.flipDown === true)", editor, StringComparison.Ordinal);
        Assert.Contains("design.pictures[at].turned = (((Number(design.pictures[at].turned) || 0) + by) % 360 + 360) % 360;", editor, StringComparison.Ordinal);

        // xniwo, 20 December 2026: "The flip buttons can be cut off when
        // adding an image." Measured on the test machine: the four in one
        // row are 295 pixels wide, the tools have 263 beside their scroll
        // bar, and a row does not wrap, so Flip down showed 25 of its 71
        // pixels at every size the page is drawn at. Two rows of two.
        Assert.Contains("edB(\"Right\", \"edTurnPicture(\" + at + \", 90)\") + \"</div>\";", editor, StringComparison.Ordinal);
        Assert.Contains("html += \"<div class=\\\"edRow\\\"><label>Flip</label>\" + edB(\"Across\",", editor, StringComparison.Ordinal);
        Assert.Contains("design.pictures[at][which] = design.pictures[at][which] !== true;\n            design.pictures[at].turned = aFlipTurnsItBack(design.pictures[at].turned);", editor, StringComparison.Ordinal);

        // And the box round a chosen picture is where the design has it, not
        // the box round the corners of a turned one.
        Assert.Contains("if (part.indexOf(\"picture\") === 0) { return edBoxOfAPicture(Number(part.substring(7))); }", editor, StringComparison.Ordinal);
    }

    [Fact]
    public void Only_a_picture_is_dragged_or_nudged_off_the_menu()
    {
        const string APicture = "{ left: 100, top: 100, width: 100, height: 60 }";

        Assert.Equal("-50,-30", Ask("(function () { var b = aBoxMoved(" + APicture + ", -5000, -5000, false, null, 0, true); return b.left + ',' + b.top; }())"));
        Assert.Equal("710,450", Ask("(function () { var b = aBoxMoved(" + APicture + ", 5000, 5000, false, null, 0, true); return b.left + ',' + b.top; }())"));
        Assert.Equal("0,0", Ask("(function () { var b = aBoxMoved(" + APicture + ", -5000, -5000, false, null, 0, false); return b.left + ',' + b.top; }())"));
        Assert.Equal("660,420", Ask("(function () { var b = aBoxMoved(" + APicture + ", 5000, 5000, false, null, 0); return b.left + ',' + b.top; }())"));
    }

    [Fact]
    public void A_picture_hanging_off_one_side_is_not_jumped_back_by_a_pull_at_the_other()
    {
        const string Hanging = "{ left: -40, top: -20, width: 100, height: 60 }";

        // The right edge pulled ten in: the left stays where it hangs.
        Assert.Equal("-40,-20,90,60", Ask("(function () { var b = aBoxStretched(" + Hanging + ", 'e', -10, 0, 8, 8, false, null, 0, true); return [b.left, b.top, b.width, b.height].join(','); }())"));

        // The edge in hand still stops at the menu's.
        Assert.Equal("0,-20,60,60", Ask("(function () { var b = aBoxStretched(" + Hanging + ", 'w', -500, 0, 8, 8, false, null, 0, true); return [b.left, b.top, b.width, b.height].join(','); }())"));

        // And a part that is not a picture is kept on the menu, as it was.
        Assert.Equal("0,0,50,40", Ask("(function () { var b = aBoxStretched(" + Hanging + ", 'e', -10, 0, 8, 8, false, null, 0, false); return [b.left, b.top, b.width, b.height].join(','); }())"));
    }

    [Fact]
    public void A_design_read_from_a_file_is_kept_on_the_stage()
    {
        // A design is the first thing in a project somebody may have
        // downloaded, so nothing in it is taken as it comes.
        MenuDesign? read = MenuDesign.Read("""
            {
              "border": "border.png",
              "shaped": true,
              "panel": { "left": -50, "top": 900, "width": 10, "height": 9999, "colour": "red", "opacity": 400 },
              "buttons": { "height": 5, "gap": 99, "align": "sideways", "colour": "#abcdef", "opacity": -3, "edge": "none" },
              "corner": { "left": 5000, "top": -5, "column": true },
              "windowButtons": { "left": 5000, "top": 5000 },
              "pictures": [ { "file": "logo.png", "left": 700, "top": 2, "width": 300, "height": 40.4 }, { "left": 1 } ]
            }
            """);

        Assert.NotNull(read);
        Assert.Equal(new DesignPanel(0, 0, 150, 480, DesignPanel.TheColourItComesIn, 100), read.Panel);
        Assert.Equal(24, read.Buttons!.Height);
        Assert.Equal(30, read.Buttons.Gap);
        Assert.Equal(DesignAlign.Left, read.Buttons.Align);
        Assert.Equal(0, read.Buttons.Opacity);
        Assert.Null(read.Buttons.Edge);
        Assert.Equal(new DesignCorner(730, 0, true), read.Corner);
        Assert.Equal(new DesignPlace(708, 457), read.WindowButtons);
        // A picture may hang off an edge, its middle kept on the menu.
        Assert.Equal([new DesignPicture("logo.png", 610, 2, 300, 40)], read.PicturesOrNone);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a design")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{ \"format\": 1 }")]
    [InlineData("{ \"shaped\": true }")]
    public void What_is_not_a_design_or_arranges_nothing_is_no_design(string text)
    {
        // Nothing rather than a refusal: a design is decoration, and nothing
        // is how a project nobody arranged stays the project it was.
        Assert.Null(MenuDesign.Read(text));
    }

    [Fact]
    public void A_file_whose_name_would_end_the_pages_quotes_is_dropped()
    {
        MenuDesign? read = MenuDesign.Read("""{ "border": "a\"b.png", "pictures": [ { "file": "ok.png" }, { "file": "<x>.png" } ] }""");

        Assert.NotNull(read);
        Assert.Null(read.Border);
        Assert.Equal("ok.png", Assert.Single(read.PicturesOrNone).File);
    }

    [Fact]
    public void A_design_written_and_read_again_is_the_same_design()
    {
        MenuDesign design = EverythingArranged(@"C:\art\border.png", @"C:\art\button.png", @"C:\art\lit.png", @"C:\art\logo.jpg");

        Assert.Equal(design, MenuDesign.Read(design.Written()));

        // And two that hold the same pictures are equal, which the compiler's
        // own comparison of two lists would deny.
        Assert.Equal(design, design with { Pictures = [.. design.PicturesOrNone] });
        Assert.NotEqual(design, design with { Pictures = [new DesignPicture(@"C:\art\logo.jpg", 1, 1, 100, 100)] });
    }

    [Fact]
    public void A_disc_calls_each_file_by_a_number_and_its_own_kind()
    {
        MenuDesign design = EverythingArranged(@"C:\art\My Border.PNG", @"C:\art\button.png", @"C:\art\lit.gif", @"C:\art\logo.jpg");

        // The lit picture is also placed as a picture: one file, one number.
        design = design with { Pictures = [.. design.PicturesOrNone, new DesignPicture(@"C:\ART\LIT.gif", 0, 0, 50, 50)] };

        MenuDesign carried = design.AsADiscCarriesIt();

        Assert.Equal(4, design.Files.Count);
        Assert.Equal("design/1.png", carried.Border);
        Assert.Equal("design/2.png", carried.Buttons!.Picture);
        Assert.Equal("design/3.gif", carried.Buttons.PictureLit);
        Assert.Equal(["design/4.jpg", "design/3.gif"], carried.PicturesOrNone.Select(picture => picture.File));
    }

    // ------------------------------------------------------- what a project keeps

    [Fact]
    public void A_project_saved_and_opened_again_has_the_menu_as_it_was_arranged()
    {
        MenuDesign design = EverythingArranged(@"C:\art\border.png", @"C:\art\button.png", @"C:\art\lit.png", @"C:\art\logo.jpg");

        string saved = TheProjectAsJson.Of(
            AProjectWith(design, noFrame: true), "2.0.7+test", "DVD5", @"C:\out", DateTimeOffset.UnixEpoch);

        OpenedProject opened = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value;

        // Every picture where it is on this machine, as the background is kept.
        Assert.Equal(design, opened.Options.Design);
    }

    [Fact]
    public void A_project_nobody_arranged_says_nothing_about_a_design()
    {
        string saved = TheProjectAsJson.Of(
            AProjectWith(null, noFrame: true), "2.0.7+test", "DVD5", @"C:\out", DateTimeOffset.UnixEpoch);

        // Not a word of it, so the file is the file every version before wrote.
        Assert.DoesNotContain("MenuDesign", saved, StringComparison.Ordinal);
        Assert.Null(Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value.Options.Design);
    }

    [Fact]
    public void A_design_in_a_project_file_is_tidied_like_one_downloaded()
    {
        string saved = TheProjectAsJson.Of(
            AProjectWith(new MenuDesign(Panel: new DesignPanel(100, 50, 300, 200)), noFrame: true),
            "2.0.7+test", "DVD5", @"C:\out", DateTimeOffset.UnixEpoch);

        // Somebody edits the file by hand, or somebody else made it.
        string meddled = saved.Replace("\"left\": 100", "\"left\": 99999", StringComparison.Ordinal);

        Assert.NotEqual(saved, meddled);

        Assert.Equal(
            new DesignPanel(460, 50, 300, 200),
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(meddled)).Value.Options.Design!.Panel);
    }

    [Fact]
    public void The_room_a_disc_has_counts_the_designs_pictures()
    {
        MenuDesign design = new(Border: @"C:\art\border.png", Pictures: [new DesignPicture(@"C:\art\logo.png", 0, 0, 50, 50)]);

        long with = DiscOverhead.For(AProjectWith(design, noFrame: true), _ => 1_000_000);
        long without = DiscOverhead.For(AProjectWith(null, noFrame: true), _ => 1_000_000);

        Assert.Equal(2_000_000, with - without);
    }

    // ------------------------------------------------------ what a disc carries

    [Fact]
    public async Task A_disc_carries_the_design_and_its_pictures_and_nothing_to_arrange_with()
    {
        string border = APicture("border.png", 11), button = APicture("button.png", 22), logo = APicture("logo.jpg", 33);

        MenuDesign design = new(
            Border: border,
            Shaped: true,
            Panel: new DesignPanel(100, 50, 300, 200),
            Buttons: new DesignButtons(Picture: button),
            Pictures: [new DesignPicture(logo, 10, 20, 100, 50)]);

        string disc = await ADiscWith(design, noFrame: true);
        string menu = Path.Combine(disc, "AUTORUN");
        string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

        // The same pictures, pixel for pixel where the kind keeps every pixel.
        Assert.Equal(ThePixelsOf(border), ThePixelsOf(Path.Combine(menu, "design", "1.png")));
        Assert.Equal(ThePixelsOf(button), ThePixelsOf(Path.Combine(menu, "design", "2.png")));
        Assert.Equal(ThePixelsOf(logo).Length, ThePixelsOf(Path.Combine(menu, "design", "3.jpg")).Length);

        Assert.Contains("    design: {border: \"design/1.png\", shaped: true, panel: {left: 100, top: 50, width: 300, height: 200,", page, StringComparison.Ordinal);
        Assert.Contains("file: \"design/3.jpg\", left: 10, top: 20, width: 100, height: 50", page, StringComparison.Ordinal);

        // Nothing of where the pictures came from on somebody's machine.
        Assert.DoesNotContain(_folder.Replace(@"\", @"\\", StringComparison.Ordinal), page, StringComparison.OrdinalIgnoreCase);

        // What cuts the window to its border's outline, because it asked.
        Assert.Equal(MenuWriter.WhatShapesTheWindow(), File.ReadAllBytes(Path.Combine(menu, "shape.exe")));

        // What draws a design, because this disc has one.
        Assert.Equal(MenuWriter.TheScriptOfADesign(), File.ReadAllText(Path.Combine(menu, "design.js")));
        Assert.Contains("<script language=\"JScript\" src=\"design.js\"></script>", page, StringComparison.Ordinal);

        // And a disc's menu is not for changing.
        Assert.False(File.Exists(Path.Combine(menu, "editor.js")));
        Assert.False(File.Exists(Path.Combine(menu, MenuWriter.ThePageThatArranges)));
        Assert.False(File.Exists(Path.Combine(menu, MenuDesign.FileName)));
        Assert.DoesNotContain("arranging: true", page, StringComparison.Ordinal);
        Assert.DoesNotContain("src=\"editor.js\"", page, StringComparison.Ordinal);
        Assert.DoesNotMatch(MenuWriter.PlaceholderPattern, page);
    }

    [Fact]
    public void What_shapes_the_window_says_it_knows_about_a_screen_set_larger()
    {
        // On a screen set to 150 percent, a program that does not say so is
        // told the menu's window is two thirds its size, and the menu was cut
        // to its top left corner. The call is in what a disc carries, not only
        // in the source kept beside it.
        Assert.True(Holds(MenuWriter.WhatShapesTheWindow(), System.Text.Encoding.ASCII.GetBytes("SetProcessDPIAware")));
    }

    [Fact]
    public async Task Every_disc_of_a_set_carries_the_design()
    {
        // A menu arranged once is the menu of the whole set: somebody who puts
        // disc 2 in first must not meet the plain menu there, or a border's
        // name with no picture behind it.
        string border = APicture("border.png", 11), button = APicture("button.png", 22), logo = APicture("logo.jpg", 33);

        MenuDesign design = new(
            Border: border,
            Shaped: true,
            Panel: new DesignPanel(100, 50, 300, 200),
            Buttons: new DesignButtons(Picture: button),
            Pictures: [new DesignPicture(logo, 10, 20, 100, 50)]);

        string game = Path.Combine(_folder, "long game");
        Directory.CreateDirectory(game);

        ListedFile[] files =
        [
            new("setup_a_long_game.exe", 4000), new("setup_a_long_game-1.bin", 4000), new("setup_a_long_game-2.bin", 4000)
        ];

        foreach (ListedFile file in files)
        {
            File.WriteAllBytes(Path.Combine(game, file.Name), new byte[file.Bytes]);
        }

        DiscProject project = new(
            "A LONG GAME",
            [new GameFolder(game, GameKind.GogInstaller, "A Long Game", "A Long Game", files[0], files, [], null)],
            new DiscOptions(Look: new MenuLook(NoFrame: true).OrNothingWhenPlain(), Design: design, CutFiles: false));

        DiscBuilder builder = new(
            new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher(),
            "2.0.7+test", () => DateTimeOffset.UnixEpoch);

        // Room for the menu, its design and one of the three files, so three discs.
        long room = DiscOverhead.For(project, path => new FileInfo(path).Length) + 5000;

        Outcome<BuiltDiscs> built = await builder.Build(
            project, new Medium("TEST", "a test disc", room),
            Path.Combine(_folder, "set"), null, CancellationToken.None);

        IReadOnlyList<BuiltDisc> discs = Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value.Discs;

        Assert.Equal(3, discs.Count);

        foreach (BuiltDisc disc in discs)
        {
            string menu = Path.Combine(disc.Folder, "AUTORUN");
            string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

            Assert.Equal(ThePixelsOf(border), ThePixelsOf(Path.Combine(menu, "design", "1.png")));
            Assert.Equal(ThePixelsOf(button), ThePixelsOf(Path.Combine(menu, "design", "2.png")));
            Assert.True(File.Exists(Path.Combine(menu, "design", "3.jpg")));
            Assert.Contains("    design: {border: \"design/1.png\", shaped: true, panel: {left: 100, top: 50, width: 300, height: 200,", page, StringComparison.Ordinal);
            Assert.Equal(MenuWriter.WhatShapesTheWindow(), File.ReadAllBytes(Path.Combine(menu, "shape.exe")));
            Assert.Equal(MenuWriter.TheScriptOfADesign(), File.ReadAllText(Path.Combine(menu, "design.js")));
            Assert.False(File.Exists(Path.Combine(menu, "editor.js")));
        }
    }

    [Fact]
    public async Task A_disc_nobody_arranged_has_nothing_of_any_of_this()
    {
        string disc = await ADiscWith(null, noFrame: true);
        string menu = Path.Combine(disc, "AUTORUN");
        string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

        Assert.False(Directory.Exists(Path.Combine(menu, "design")));
        Assert.False(File.Exists(Path.Combine(menu, "shape.exe")));
        Assert.False(File.Exists(Path.Combine(menu, "editor.js")));
        Assert.False(File.Exists(Path.Combine(menu, "design.js")));
        Assert.DoesNotContain("src=\"design.js\"", page, StringComparison.Ordinal);
        Assert.DoesNotContain("    design: ", page, StringComparison.Ordinal);
        Assert.DoesNotContain("arranging: true", page, StringComparison.Ordinal);
        Assert.DoesNotMatch(MenuWriter.PlaceholderPattern, page);
    }

    [Fact]
    public async Task A_menu_with_a_frame_is_not_given_what_shapes_a_window()
    {
        // Only a window with no frame can be cut to a shape: with one, the
        // frame would be cut through.
        string disc = await ADiscWith(new MenuDesign(Border: APicture("border.png", 11), Shaped: true), noFrame: false);

        Assert.True(File.Exists(Path.Combine(disc, "AUTORUN", "design", "1.png")));
        Assert.False(File.Exists(Path.Combine(disc, "AUTORUN", "shape.exe")));
    }

    [Fact]
    public async Task A_picture_that_has_gone_is_left_out_and_the_disc_is_still_made()
    {
        string border = APicture("border.png", 11);

        string disc = await ADiscWith(
            new MenuDesign(Border: border, Pictures: [new DesignPicture(Path.Combine(_folder, "gone.png"), 0, 0, 50, 50)]),
            noFrame: true);

        Assert.True(File.Exists(Path.Combine(disc, "AUTORUN", "design", "1.png")));
        Assert.False(File.Exists(Path.Combine(disc, "AUTORUN", "design", "2.png")));
        Assert.True(File.Exists(Path.Combine(disc, "AUTORUN", "menu.hta")));
    }

    [Fact]
    public async Task A_disc_is_told_what_a_picture_wears_and_nothing_of_one_that_wears_nothing()
    {
        string disc = await ADiscWith(
            new MenuDesign(Pictures:
            [
                new DesignPicture(APicture("turned.png", 40), 10, 20, 50, 40, Opacity: 60, Turned: 270, FlipAcross: true),
                new DesignPicture(APicture("plain.png", 90), 100, 20, 50, 40),
                new DesignPicture(APicture("down.png", 140), 200, 20, 50, 40, FlipDown: true),
            ]),
            noFrame: true);

        string page = File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta"));

        Assert.Contains("{file: \"design/1.png\", left: 10, top: 20, width: 50, height: 40, opacity: 60, turned: 270, flipAcross: true}", page, StringComparison.Ordinal);
        Assert.Contains("{file: \"design/2.png\", left: 100, top: 20, width: 50, height: 40}", page, StringComparison.Ordinal);
        Assert.Contains("{file: \"design/3.png\", left: 200, top: 20, width: 50, height: 40, flipDown: true}", page, StringComparison.Ordinal);
    }

    // ------------------------------------------- each small button, on its own

    private const string TheIconsOf = "theDesignOf({ design: { icons: ";

    [Fact]
    public void A_small_button_keeps_a_picture_a_size_and_a_place_and_nothing_else()
    {
        // Lit, off and a size are faces of a picture: with none, nothing.
        Assert.Equal("null", Ask("shown(" + TheIconsOf + "{ sound: { pictureLit: 'C:/a/lit.png', pictureOff: 'C:/a/off.png', size: 40 } } } }, true).icons)"));

        Assert.Equal(
            "{sound:{picture:C:/a/s.png,pictureLit:C:/a/lit.png,pictureOff:C:/a/off.png,size:40}}",
            Ask("shown(" + TheIconsOf + "{ sound: { picture: 'C:/a/s.png', pictureLit: 'C:/a/lit.png', pictureOff: 'C:/a/off.png', size: 40 } } } }, true).icons)"));

        Assert.Equal(
            "16 64 0",
            Ask("(function () { function s(v) { return " + TheIconsOf + "{ close: { picture: 'C:/a/x.png', size: v } } } }, true).icons.close.size; } return s(5) + ' ' + s(500) + ' ' + s('big'); }())"));
    }

    [Fact]
    public void A_small_button_sits_apart_only_with_both_numbers_and_never_off_the_stage()
    {
        // One of the row is 30 across, one of the window's 24, and one with a picture as big as it was made.
        Assert.Equal(
            "{check:{picture:,pictureLit:,pictureOff:,size:0,left:730,top:0},close:{picture:,pictureLit:,pictureOff:,size:0,left:736,top:456}}",
            Ask("shown(" + TheIconsOf + "{ check: { left: 9999, top: -5 }, close: { left: 9999, top: 9999 } } } }, true).icons)"));

        Assert.Equal(
            "696 416",
            Ask("(function () { var i = " + TheIconsOf + "{ open: { picture: 'C:/a/o.png', size: 64, left: 9999, top: 9999 } } } }, true).icons.open; return i.left + ' ' + i.top; }())"));

        Assert.Equal("null", Ask("shown(" + TheIconsOf + "{ check: { left: 40 }, sound: { top: 9 }, open: { left: '5', top: '6' } } } }, true).icons)"));

        Assert.Equal(
            "true false false false",
            Ask("(function () { var d = " + TheIconsOf + "{ check: { left: 5, top: 5 }, sound: { picture: 'C:/a.png' } } } }, true);"
                + " return anIconSitsApart(d, 'sums') + ' ' + anIconSitsApart(d, 'mute') + ' ' + anIconSitsApart(d, 'shut') + ' ' + anIconSitsApart(null, 'sums'); }())"));
    }

    private const string ADiscWithNothing =
        "{ look: { discsOwn: 'list', openTheDisc: false }, music: '', moveSound: '', pressSound: '', checksums: false, manual: '', extras: '' }";

    private string WhyNot(string disc) =>
        Ask("(function () { var d = " + disc + ", n = ['sound', 'check', 'manual', 'extras', 'open'], out = [], i;"
            + " for (i = 0; i < n.length; i++) { out.push(n[i] + '=' + (whyThisDiscHasNoUseFor(d, n[i]) ? 'no' : 'yes')); } return out.join(' '); }())");

    [Fact]
    public void The_small_buttons_a_disc_has_no_use_for_are_named_by_the_rules_the_page_goes_by()
    {
        // The arranging page shows every small button, and fades those that
        // Try it will leave out. 11 December 2026: the page had three where
        // The Witcher's menu had the check alone, and nothing said so.
        Assert.Equal("sound=no check=no manual=no extras=no open=no", WhyNot(ADiscWithNothing));

        Assert.Equal(
            "sound=yes check=yes manual=yes extras=yes open=yes",
            WhyNot("{ look: { discsOwn: 'small', openTheDisc: true }, music: 'music/a.mp3', checksums: true, manual: 'MANUAL', extras: 'EXTRAS' }"));

        // Sounds without music still have something to turn off.
        Assert.Equal("sound=yes", WhyNot("{ look: {}, pressSound: 'press.wav' }").Split(' ')[0]);

        // A manual chosen but kept as a row in the list is not a small button,
        // and one ticked as a small button with no manual chosen is nothing.
        Assert.Equal(
            "manual=no extras=yes",
            string.Join(' ', WhyNot("{ look: { discsOwn: 'extras' }, manual: 'MANUAL', extras: 'EXTRAS' }").Split(' ')[2..4]));
        Assert.Equal(
            "manual=no extras=no",
            string.Join(' ', WhyNot("{ look: { discsOwn: 'small' }, manual: '', extras: '' }").Split(' ')[2..4]));

        Assert.Equal("", Ask("whyThisDiscHasNoUseFor(null, 'sound')"));
        Assert.Equal("", Ask("whyThisDiscHasNoUseFor(" + ADiscWithNothing + ", 'close')"));
    }

    [Fact]
    public void Every_small_button_of_the_page_is_faded_by_a_rule_of_its_own()
    {
        // The page fades a button by its id, and the rules know it by its
        // name. One whose id named nothing would never be faded, on any disc.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        System.Text.RegularExpressions.Match row = System.Text.RegularExpressions.Regex.Match(page, @"var CORNER_BUTTONS = \[([^\]]*)\];");
        Assert.True(row.Success, "The page no longer names its small buttons in CORNER_BUTTONS.");

        string ids = row.Groups[1].Value.Replace("\"", "'");
        Assert.Equal(
            "mute=sound:no sums=check:no discManual=manual:no discExtras=extras:no openDisc=open:no",
            Ask("(function () { var ids = [" + ids + "], out = [], i, n; for (i = 0; i < ids.length; i++) { n = theIconOfAButton(ids[i]);"
                + " out.push(ids[i] + '=' + n + ':' + (whyThisDiscHasNoUseFor(" + ADiscWithNothing + ", n) ? 'no' : 'yes')); } return out.join(' '); }())"));

        // Music chosen is the sound button kept, though the arranging page
        // never starts the music and so never shows it of itself.
        Assert.Equal("", Ask("whyThisDiscHasNoUseFor({ look: {}, music: 'music/a.mp3' }, theIconOfAButton('mute'))"));
    }

    private string Shown(string disc, bool showTheOthers) =>
        Ask("(function () { var s = theSmallButtonsShownWhileArranging(" + disc + ", " + (showTheOthers ? "true" : "false") + "), ids = ['mute', 'sums', 'discManual', 'discExtras', 'openDisc'], out = [], i;"
            + " for (i = 0; i < ids.length; i++) { out.push(ids[i] + '=' + s[ids[i]]); } return out.join(' ') + (s.shut || s.tuck ? ' and the window too' : ''); }())");

    [Fact]
    public void The_arranging_page_hides_the_small_buttons_a_disc_has_not_until_asked_to_show_them()
    {
        // 11 December 2026: faded but still drawn, the missing buttons counted
        // in the lines, the row's box and the place of every other button, so
        // what was lined up was not what Try it showed. The owner asked for
        // them hidden, and shown faded only when asked.
        string theCheckAlone = "{ look: { discsOwn: 'list', openTheDisc: false }, checksums: true, music: '', extras: 'EXTRAS' }";

        Assert.Equal(
            "mute=hidden sums=shown discManual=hidden discExtras=hidden openDisc=hidden",
            Shown(theCheckAlone, false));
        Assert.Equal(
            "mute=faded sums=shown discManual=faded discExtras=faded openDisc=faded",
            Shown(theCheckAlone, true));

        // A disc with every one of them hides nothing either way, and one with
        // none of them draws none until asked.
        string everything = "{ look: { discsOwn: 'small', openTheDisc: true }, music: 'music/a.mp3', checksums: true, manual: 'MANUAL', extras: 'EXTRAS' }";
        Assert.Equal(Shown(everything, true), Shown(everything, false));
        Assert.DoesNotContain("hidden", Shown(everything, false));
        Assert.DoesNotContain("shown", Shown(ADiscWithNothing, false));

        // Close and minimise are the window's, always there, and not the row's.
        Assert.DoesNotContain("the window too", Shown(everything, true));
    }

    [Fact]
    public void Every_screen_the_arranging_page_draws_hides_the_small_buttons_again()
    {
        // showGame shows the disc's own manual and extras by the menu's rules
        // and knows nothing of arranging, so without this the first game's
        // screen brought back what the page had hidden. Read from the source;
        // the VM run looks at the page itself.
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));
        System.Text.RegularExpressions.Match drawn = System.Text.RegularExpressions.Regex.Match(
            editor, @"\nfunction edDrawAGamesScreen\(\).*?\n\}", System.Text.RegularExpressions.RegexOptions.Singleline);

        Assert.True(drawn.Success, "edDrawAGamesScreen is gone from editor.js.");
        Assert.Contains("edShowTheSmallButtons()", drawn.Value);
        Assert.True(
            drawn.Value.IndexOf("showGame(", StringComparison.Ordinal) < drawn.Value.IndexOf("edShowTheSmallButtons()", StringComparison.Ordinal),
            "The small buttons are shown before the screen is drawn, which shows them again its own way.");
    }

    [Fact]
    public void Why_a_small_button_is_faded_names_what_to_choose_or_tick_in_the_app()
    {
        // The words of the app's own boxes, so the reason can be acted on.
        Assert.Equal("No music or sounds are chosen for this disc.", Ask("whyThisDiscHasNoUseFor(" + ADiscWithNothing + ", 'sound')"));
        Assert.Contains("\"A list of what every file should be\" is not ticked", Ask("whyThisDiscHasNoUseFor(" + ADiscWithNothing + ", 'check')"));
        Assert.Equal("No manual is chosen for the disc.", Ask("whyThisDiscHasNoUseFor(" + ADiscWithNothing + ", 'manual')"));
        Assert.Equal("No extras folder is chosen for the disc.", Ask("whyThisDiscHasNoUseFor(" + ADiscWithNothing + ", 'extras')"));
        Assert.Equal(
            "It is a row in the list. Tick \"Disc manual as a small button\" to have it here.",
            Ask("whyThisDiscHasNoUseFor({ look: { discsOwn: 'list' }, manual: 'MANUAL' }, 'manual')"));
        Assert.Equal("\"A small button that opens the disc\" is not ticked.", Ask("whyThisDiscHasNoUseFor(" + ADiscWithNothing + ", 'open')"));

        Assert.Equal("a picture, on its own, not on this disc", Ask("theWayAnIconIsSaid(true, true, true)"));
        Assert.Equal("not on this disc", Ask("theWayAnIconIsSaid(false, false, true)"));
        Assert.Equal("a picture", Ask("theWayAnIconIsSaid(true, false, false)"));
        Assert.Equal("", Ask("theWayAnIconIsSaid(false, false, false)"));
    }

    [Fact]
    public void The_boxes_a_reason_names_are_the_apps_own()
    {
        // A reason that names a box the app does not have sends somebody
        // looking for nothing.
        string main = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheDiscItself.xaml"));
        string more = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml"));

        Assert.Contains("Content=\"{Binding Plan.TheListsTick}\"", main);
        Assert.Equal("A list of what every file should be", DiscWright.ViewModels.Areas.ThePlan.TheListsTickAsItComes);
        Assert.Contains("Content=\"Disc manual as a small button\"", more);
        Assert.Contains("Content=\"Disc extras as a small button\"", more);
        Assert.Contains("Content=\"A small button that opens the disc\"", more);
    }

    [Fact]
    public void A_design_names_only_the_small_buttons_a_menu_has_and_on_a_disc_only_its_own_files()
    {
        Assert.Equal("null", Ask("shown(" + TheIconsOf + "{ rocket: { picture: 'C:/a/r.png' }, sound: 'loud', check: null, close: 7 } } }, true).icons)"));
        Assert.Equal("null", Ask("shown(" + TheIconsOf + "'all of them' } }, true).icons)"));

        Assert.Equal(
            "{close:{picture:design/9.png,pictureLit:,pictureOff:,size:0}}",
            Ask("shown(" + TheIconsOf + "{ sound: { picture: 'C:/a/s.png' }, check: { picture: '../../x.png' }, close: { picture: 'design/9.png', pictureLit: 'C:/lit.png' } } } }, false).icons)"));
    }

    [Fact]
    public void A_design_tidied_twice_is_the_same_design()
    {
        // The page hands what it tidied back in after every number typed.
        Assert.Equal(
            "same",
            Ask("(function () { var once = theDesignOf({ design: { border: 'C:/b.png', panel: { left: 1, top: 2, width: 200, height: 300 },"
                + " icons: { sound: { picture: 'C:/s.png', pictureOff: 'C:/o.png', size: 40, left: 100, top: 200 }, close: { left: 9, top: 9 }, open: { picture: 'C:/unsized.png' } },"
                + " heading: { left: 30, top: 40, width: 300 }, actions: { left: 50, top: 400, width: 130, row: true } } }, true);"
                + " var twice = theDesignOf({ design: once }, true); return shown(once) === shown(twice) ? 'same' : shown(once) + ' / ' + shown(twice); }())"));
    }

    [Fact]
    public void A_small_button_with_a_picture_wears_it_in_every_state_the_page_puts_it_in()
    {
        string rules = Ask(
            "theRulesTheIconsWear(" + TheIconsOf + "{ sound: { picture: 'design/5.png', pictureLit: 'design/6.png', pictureOff: 'design/7.png', size: 40 },"
            + " close: { picture: 'design/8.png' }, check: { left: 5, top: 5 } } } }, false)).replace(/\\n/g, ' | ')");

        // Every state by name, because each has a rule of the page's own that
        // would paint over the picture: the cross goes red under the pointer.
        Assert.Contains(
            "#mute, #mute:hover, #mute[data-keys], #mute.off, #mute.busy, #mute.dead { background: url(\"design/5.png\") no-repeat center center;"
            + " background-size: 100% 100%; border: 0 none; box-shadow: none; text-indent: -999px; overflow: hidden; width: 40px; height: 40px; }",
            rules,
            StringComparison.Ordinal);
        Assert.Contains("#shut, #shut:hover, #shut[data-keys], #shut.off, #shut.busy, #shut.dead { background: url(\"design/8.png\")", rules, StringComparison.Ordinal);
        Assert.Contains("width: 24px; height: 24px;", rules, StringComparison.Ordinal);

        const string Lit = "#mute:hover, #mute[data-keys] { background-image: url(\"design/6.png\"); }";
        const string Off = "#mute.off, #mute.off:hover, #mute.off[data-keys] { background-image: url(\"design/7.png\"); }";

        // Off after lit, so the pointer over a button that is off does not light it.
        Assert.Contains(Lit, rules, StringComparison.Ordinal);
        Assert.True(rules.IndexOf(Off, StringComparison.Ordinal) > rules.IndexOf(Lit, StringComparison.Ordinal));

        // No picture for off is the same picture, fainter. No lit one is no rule for it.
        Assert.Contains("#shut.off { opacity: 0.45; }", rules, StringComparison.Ordinal);
        Assert.DoesNotContain("#shut:hover, #shut[data-keys] { background-image", rules, StringComparison.Ordinal);

        // xniwo, 20 December 2026: "a button doesn't have a border if I
        // replace it with a custom image, run the menu and then highlight
        // it (eg for minimise or exit)". With no lit picture there was
        // nothing at all to show which button the keys were on. It gets a
        // ring over its picture, and one that is busy or dead does not,
        // as a small button without a picture does not.
        const string Ring = "#shut[data-keys], #shut:hover[data-keys], #shut.off[data-keys] { box-shadow: inset 0 0 0 2px; }";
        const string NoRing = "#shut.busy[data-keys], #shut.dead[data-keys] { box-shadow: none; }";
        Assert.Contains(Ring, rules, StringComparison.Ordinal);
        Assert.True(rules.IndexOf(NoRing, StringComparison.Ordinal) > rules.IndexOf(Ring, StringComparison.Ordinal));

        // And under the pointer the same ring, fainter: one wide where the
        // keys' is two. It comes before the keys' rule, so a button the
        // pointer is on and the keys are on wears the keys' ring, and a
        // busy or a dead one wears none.
        const string Fainter = "#shut:hover { box-shadow: inset 0 0 0 1px; }";
        const string NoFainter = "#shut.busy:hover, #shut.dead:hover { box-shadow: none; }";
        Assert.Contains(Fainter, rules, StringComparison.Ordinal);
        Assert.True(rules.IndexOf(Ring, StringComparison.Ordinal) > rules.IndexOf(Fainter, StringComparison.Ordinal));
        Assert.True(rules.IndexOf(NoFainter, StringComparison.Ordinal) > rules.IndexOf(Fainter, StringComparison.Ordinal));
        Assert.DoesNotContain("#mute:hover { box-shadow", rules, StringComparison.Ordinal);

        // One with a lit picture is shown by that picture, and has no ring.
        Assert.DoesNotContain("#mute[data-keys], #mute:hover[data-keys]", rules, StringComparison.Ordinal);

        // One that only moved wears nothing new.
        Assert.DoesNotContain("#sums", rules, StringComparison.Ordinal);

        Assert.Equal(string.Empty, Ask("theRulesTheIconsWear(null) + theRulesTheIconsWear(theDesignOf({ design: {} }, true))"));
    }

    // ------------------------- the heading and what sits under the list, apart

    [Fact]
    public void The_heading_and_what_sits_under_the_list_are_kept_on_the_stage()
    {
        Assert.Equal(
            "{left:680,top:0,width:80} {left:360,top:450,width:400,row:false}",
            Ask("(function () { var d = theDesignOf({ design: { heading: { left: 9999, top: -4, width: 10 }, actions: { left: 700, top: 9999, width: 9999, row: 1 } } }, true);"
                + " return shown(d.heading) + ' ' + shown(d.actions); }())"));

        Assert.Equal("null null", Ask("(function () { var d = theDesignOf({ design: { heading: 'top', actions: 4 } }, true); return shown(d.heading) + ' ' + shown(d.actions); }())"));
    }

    [Fact]
    public void What_sits_apart_is_placed_from_the_panels_corner_and_a_row_runs_along()
    {
        const string Apart = "theDesignOf({ design: { buttons: { gap: 6 }, heading: { left: 300, top: 40, width: 200 }, actions: { left: 20, top: 400, width: 120, row: ROW } } }, true)";

        string along = Ask("theRulesOfWhatSitsApart(" + Apart.Replace("ROW", "true", StringComparison.Ordinal) + ", { left: 500, top: 10 }).replace(/\\n/g, ' | ')");

        // They stay inside the panel in the page, so a screen that hides
        // takes its heading with it; where they are drawn is anywhere. The
        // heading is drawn from where it starts in the panel, 22 in and 28
        // down, and keeps its room there, so nothing under it moves.
        Assert.Contains("h1 { position: relative; left: -222px; top: 2px; width: 200px; }", along, StringComparison.Ordinal);
        Assert.DoesNotContain("margin: 0", along.Split(" | ")[0], StringComparison.Ordinal);
        Assert.Contains("#chooserBelow, #gameBelow { position: absolute; left: -480px; top: 390px; width: 760px; }", along, StringComparison.Ordinal);
        Assert.Contains("#chooserBelow .btn, #gameBelow .btn { float: left; width: 120px; margin-right: 6px; box-sizing: border-box; }", along, StringComparison.Ordinal);

        string down = Ask("theRulesOfWhatSitsApart(" + Apart.Replace("ROW", "false", StringComparison.Ordinal) + ", { left: 500, top: 10 }).replace(/\\n/g, ' | ')");

        Assert.Contains("#chooserBelow, #gameBelow { position: absolute; left: -480px; top: 390px; width: 120px; }", down, StringComparison.Ordinal);
        Assert.DoesNotContain("float", down, StringComparison.Ordinal);

        Assert.Equal(
            "true false false",
            Ask("theActionsSitApart({ actions: { left: 1 } }) + ' ' + theActionsSitApart({}) + ' ' + theActionsSitApart(null)"));
        Assert.Equal(string.Empty, Ask("theRulesOfWhatSitsApart(null, { left: 0, top: 0 }) + theRulesOfWhatSitsApart(theDesignOf({ design: {} }, true), { left: 0, top: 0 })"));
    }

    [Fact]
    public void The_page_asks_about_what_sits_apart_only_when_there_is_a_design()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        // A disc nobody arranged has no design.js: neither question may be asked there.
        Assert.Contains("!(DESIGNED && anIconSitsApart(DESIGN, CORNER_BUTTONS[i]))", page, StringComparison.Ordinal);
        Assert.Contains("if (DESIGNED && theActionsSitApart(DESIGN)) {\r\n        return theRoomOfTheButtonsIn(below, gap);", page, StringComparison.Ordinal);
    }

    // -------------------------------------------------- Exit, on its own

    [Fact]
    public void Exit_on_its_own_is_kept_on_the_stage()
    {
        Assert.Equal(
            "{left:700,top:450,width:60}",
            Ask("shown(theDesignOf({ design: { exit: { left: 9999, top: 9999, width: 5 } } }, true).exit)"));
        Assert.Equal(
            "{left:360,top:0,width:400}",
            Ask("shown(theDesignOf({ design: { exit: { left: 500, top: -9, width: 9999 } } }, true).exit)"));

        // Anything that is not a place is no place, and a design that says nothing has none.
        Assert.Equal("null null", Ask("shown(theDesignOf({ design: { exit: 'corner' } }, true).exit) + ' ' + shown(theDesignOf({ design: {} }, true).exit)"));
        Assert.Equal("true false false", Ask("theExitSitsApart({ exit: { left: 1 } }) + ' ' + theExitSitsApart({}) + ' ' + theExitSitsApart(null)"));
    }

    [Fact]
    public void Exit_is_placed_from_the_corner_of_what_holds_it()
    {
        // In the panel with the other three, that is the panel.
        Assert.Contains(
            "#chooserBelow #chooserExit, #gameBelow #gameExit { position: absolute; float: none; left: 100px; top: 420px; width: 110px; margin: 0; box-sizing: border-box; }",
            Ask("theRulesOfWhatSitsApart(theDesignOf({ design: { exit: { left: 600, top: 430, width: 110 } } }, true), { left: 500, top: 10 })"),
            StringComparison.Ordinal);

        // With the other three in a box of their own, it is that box: a
        // placed box is what its own buttons are measured from.
        string both = Ask(
            "theRulesOfWhatSitsApart(theDesignOf({ design: { exit: { left: 600, top: 430, width: 110 }, actions: { left: 20, top: 400, width: 120, row: true } } }, true),"
            + " { left: 500, top: 10 }).replace(/\\n/g, ' | ')");

        Assert.Contains("#gameBelow #gameExit { position: absolute; float: none; left: 580px; top: 30px; width: 110px;", both, StringComparison.Ordinal);

        // After the row's own rule, and with two names against its one and a
        // class, so a row does not make Exit one of its buttons again.
        Assert.True(
            both.IndexOf("#chooserBelow .btn, #gameBelow .btn { float: left;", StringComparison.Ordinal)
                < both.IndexOf("#chooserBelow #chooserExit", StringComparison.Ordinal));

        // Nothing is said of Exit when it was not moved.
        Assert.DoesNotContain(
            "Exit",
            Ask("theRulesOfWhatSitsApart(theDesignOf({ design: { actions: { left: 20, top: 400, width: 120 } } }, true), { left: 0, top: 0 })"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_and_the_arranging_know_Exit_may_have_left()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));

        // With Exit gone the gap it left is kept for it, and nothing else's
        // when nothing else is under the list; a disc nobody arranged is not
        // asked.
        Assert.Contains("if (DESIGNED && theExitSitsApart(DESIGN)) {", page, StringComparison.Ordinal);
        Assert.Contains("return (below.offsetHeight > 0 ? below.offsetHeight + gap : 0) + theRoomOfTheButtonsIn(theExitIn(below), gap);", page, StringComparison.Ordinal);

        // The box of the other three is not stretched to wherever Exit went.
        Assert.Contains("if (!(theDesign().exit && (all[at].id === \"chooserExit\" || all[at].id === \"gameExit\"))) {", editor, StringComparison.Ordinal);

        // Exit answers for itself only on its own or already chosen, and is
        // chosen alone the two ways a small button is.
        Assert.Contains("if ((theDesign().exit || edIsChosen(\"exit\")) && isIn(edExit(), x, y)) { return \"exit\"; }", editor, StringComparison.Ordinal);
        Assert.Contains("if (held.already && held.part === \"actions\" && isIn(edExit(), held.x, held.y)) {", editor, StringComparison.Ordinal);
        Assert.Matches(@"function edPressedTwice\(\) \{[^}]*edOneMoreIsHeld\(\)\) \{\s*return false;\s*\}[^}]*\} else if \(isIn\(edExit\(\), at\.x, at\.y\)\) \{\s*edChoose\(""exit""\);", editor);
    }

    [Fact]
    public async Task Where_Exit_was_put_goes_from_arranging_to_this_program_to_a_disc()
    {
        string saved = Ask("theDesignWritten(theDesignOf({ design: { exit: { left: 600, top: 430, width: 110 } } }, true)).replace(/\\s+/g, ' ')");
        MenuDesign expected = new(Exit: new DesignExit(600, 430, 110));

        // Tidied by the page, a design that arranges something says where
        // its message rests: under the buttons, as before the corner was
        // the rule. See theDesignOf.
        Assert.Equal(expected with { LineIn = MenuDesign.LineUnderTheButtons }, MenuDesign.Read(saved));
        Assert.Equal(expected, MenuDesign.Read(expected.Written()));
        Assert.NotEqual(expected, new MenuDesign(Exit: new DesignExit(600, 431, 110)));

        // Tidied here by the page's own numbers.
        Assert.Equal(new DesignExit(700, 450, 60), new MenuDesign(Exit: new DesignExit(9999, 9999, 5)).Tidied().Exit);
        Assert.Equal(new DesignExit(360, 0, 400), new MenuDesign(Exit: new DesignExit(500, -9, 9999)).Tidied().Exit);

        string disc = await ADiscWith(expected, noFrame: true);
        string page = File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta"));

        Assert.Contains("exit: {left: 600, top: 430, width: 110}", page, StringComparison.Ordinal);
        Assert.Contains("src=\"design.js\"", page, StringComparison.Ordinal);
    }

    // ------------------------------------------------ the list, in a box of its own

    [Fact]
    public void The_list_in_a_box_of_its_own_is_kept_on_the_stage_with_room_beside_it_for_its_bar()
    {
        // The owner, 7 December 2026: "can pick a game menu be resized?" It
        // could not. The list was as wide as the panel and as tall as what
        // the panel had left.
        const string TheListOf = "shown(theDesignOf({ design: { list: ";

        Assert.Equal("{left:100,top:60,width:240,height:300}", Ask(TheListOf + "{ left: 100, top: 60, width: 240, height: 300 } } }, true).list)"));

        // Never so far right that its scrollbar would stand off the menu:
        // 22 are kept clear beside it, as the panel keeps beside its buttons.
        Assert.Equal("{left:658,top:442,width:80,height:38}", Ask(TheListOf + "{ left: 9999, top: 9999, width: 5, height: 5 } } }, true).list)"));
        Assert.Equal("{left:0,top:0,width:738,height:480}", Ask(TheListOf + "{ left: -9, top: -9, width: 9999, height: 9999 } } }, true).list)"));
        Assert.Equal("{left:498,top:0,width:240,height:300}", Ask(TheListOf + "{ left: 520, top: 0, width: 240, height: 300 } } }, true).list)"));

        // A file that says where and not how big: a button's width as it
        // comes, and four games' worth.
        Assert.Equal("{left:10,top:20,width:196,height:200}", Ask(TheListOf + "{ left: 10, top: 20 } } }, true).list)"));

        Assert.Equal("null null", Ask(TheListOf + "'tall' } }, true).list) + ' ' + shown(theDesignOf({ design: {} }, true).list)"));
        Assert.Equal("true false false", Ask("theListSitsApart({ list: { left: 1 } }) + ' ' + theListSitsApart({}) + ' ' + theListSitsApart(null)"));
    }

    [Fact]
    public void The_list_is_placed_from_the_panels_corner_as_wide_as_its_box_on_both_screens()
    {
        // In the page it stays inside the panel, as the heading does, so a
        // screen that hides takes its own list with it. No taller than it
        // comes: its height is given to the list inside it, which scrolls.
        Assert.Equal(
            "#chooserOwn, #gameOwn { position: absolute; left: -400px; top: 50px; width: 240px; }",
            Ask("theRulesOfWhatSitsApart(theDesignOf({ design: { list: { left: 100, top: 60, width: 240, height: 300 } } }, true), { left: 500, top: 10 })"));

        Assert.DoesNotContain(
            "Own",
            Ask("theRulesOfWhatSitsApart(theDesignOf({ design: { heading: { left: 300, top: 40, width: 200 }, actions: { left: 20, top: 400, width: 120 } } }, true), { left: 0, top: 0 })"),
            StringComparison.Ordinal);
    }

    [Theory]
    // The box's height, less "Pick a game" over the list.
    [InlineData(300, 26, 274)]
    // Or less Install and Remove over a game's add-ons.
    [InlineData(300, 94, 206)]
    // Never less than one button and the gap under it, however short the box.
    [InlineData(74, 26, 48)]
    [InlineData(73, 26, 47)]
    [InlineData(38, 26, 47)]
    [InlineData(38, 94, 47)]
    public void The_room_of_a_list_in_a_box_of_its_own_is_the_box_less_what_stands_over_the_list(int high, int above, int room)
    {
        Assert.Equal(room.ToString(CultureInfo.InvariantCulture), Ask($"theRoomOfAListApart({high}, {above})"));
    }

    [Theory]
    // Two lines of fourteen, five under the last button: the gap of nine
    // less the four the line is drawn up into it.
    [InlineData(28, 9, 33)]
    [InlineData(14, 6, 16)]
    [InlineData(1, 9, 6)]
    // Saying nothing it has no height, and takes no gap either.
    [InlineData(0, 9, 0)]
    public void A_line_under_a_list_takes_its_height_and_the_gap_it_stands_in(int high, int gap, int room)
    {
        Assert.Equal(room.ToString(CultureInfo.InvariantCulture), Ask($"theRoomALineUnderAListTakes({high}, {gap})"));
    }

    [Theory]
    // In the panel with the buttons under it, the line is where the page has it.
    [InlineData("null", "gameBelow")]
    [InlineData("{ pictures: [] }", "gameBelow")]
    [InlineData("{ heading: { left: 1, top: 1, width: 100 }, exit: { left: 1, top: 1, width: 100 } }", "gameBelow")]
    // The list gone, or the buttons from under it: the line stays with the add-ons.
    [InlineData("{ list: { left: 1, top: 1, width: 100, height: 100 } }", "gameOwn")]
    [InlineData("{ actions: { left: 1, top: 1, width: 100, row: true } }", "gameOwn")]
    [InlineData("{ list: { left: 1, top: 1, width: 100, height: 100 }, actions: { left: 1, top: 1, width: 100, row: false } }", "gameOwn")]
    public void The_line_about_a_games_add_ons_stays_with_them(string design, string holds)
    {
        Assert.Equal(holds, Ask($"whatHoldsTheAddOnNote({design})"));
    }

    [Theory]
    // Sent in with the list it goes last, under the add-ons.
    [InlineData("gameBelow", "gameOwn", "gameOwn took addOnNote last")]
    // Sent back it goes first, over Manual, Extras, Back and Exit, where the page had it.
    [InlineData("gameOwn", "gameBelow", "gameBelow took addOnNote before first")]
    // Where it already is, it is left: every design put on asks, and a page
    // being arranged asks at every change.
    [InlineData("gameOwn", "gameOwn", "nothing moved")]
    [InlineData("gameBelow", "gameBelow", "nothing moved")]
    // A page with no such line, or nothing by that name to hold it, is left alone.
    [InlineData("nowhere", "gameOwn", "nothing moved")]
    [InlineData("gameBelow", "somewhere", "nothing moved")]
    public void The_line_is_put_last_with_the_list_or_first_among_the_buttons_and_left_where_it_is(string from, string into, string done)
    {
        // The page stood in for: two boxes that say what they were asked to
        // take, and the line in one of them, or in neither.
        string page =
            "(function () { var did = [], things = {};"
            + " function box(id) { return { id: id, firstChild: { id: 'first' },"
            + " appendChild: function (it) { did.push(id + ' took ' + it.id + ' last'); it.parentNode = this; },"
            + " insertBefore: function (it, before) { did.push(id + ' took ' + it.id + ' before ' + (before ? before.id : 'nothing')); it.parentNode = this; } }; }"
            + " things.gameOwn = box('gameOwn'); things.gameBelow = box('gameBelow');"
            + $" if (things['{from}']) {{ things.addOnNote = {{ id: 'addOnNote', parentNode: things['{from}'] }}; }}"
            + " document = { getElementById: function (id) { return things[id] || null; } };"
            + $" putTheAddOnNoteIn('{into}');"
            + " return did.length ? did.join('; ') : 'nothing moved'; }())";

        Assert.Equal(done, Ask(page));
    }

    [Theory]
    // Two lines of fourteen under three add-ons: the box runs on by the 33
    // the line takes, and the 33 are counted with the 47 Install takes over
    // the list, so the box is still said to show three.
    [InlineData(28, "{left:500,top:100,width:200,height:212} 80 3")]
    // One line: 19.
    [InlineData(14, "{left:500,top:100,width:200,height:198} 66 3")]
    // Saying nothing, as for a game that is installed, it takes nothing.
    [InlineData(0, "{left:500,top:100,width:200,height:179} 47 3")]
    // And a page with no such line is measured without one.
    [InlineData(-1, "{left:500,top:100,width:200,height:179} 47 3")]
    public void Arranging_measures_the_line_about_add_ons_with_the_list_it_stands_under(int line, string measured)
    {
        // A game's screen, the list in the panel: Install, then four
        // add-ons of which three show, so the fourth runs on under the
        // list's foot unseen.
        Assert.Equal(measured, AskOfAMenuStoodInFor("game", line, "{}", "return shown(edTheList()) + ' ' + edAboveTheList() + ' ' + edHowManyTheListShows();"));
    }

    [Fact]
    public void On_the_main_menu_the_line_about_add_ons_is_not_shown_and_the_list_is_measured_without_it()
    {
        // "Pick a game" is 26 tall over nine games of which four show: the
        // box ends at the foot of the fourth, 205 down from its top.
        Assert.Equal(
            "{left:500,top:100,width:200,height:205} 26 4",
            AskOfAMenuStoodInFor("chooser", 28, "{}", "return shown(edTheList()) + ' ' + edAboveTheList() + ' ' + edHowManyTheListShows();"));
    }

    [Fact]
    public void A_game_pressed_chooses_the_buttons_and_pressed_again_chooses_the_list()
    {
        // In the panel a press on a game is a press on the buttons, as it
        // always was, so the panel can still be taken hold of by them. A
        // list that answered first could never let the panel be moved by a
        // game, and one that never answered could not be had at all.
        Assert.Equal(
            "buttons then list",
            AskOfAMenuStoodInFor("chooser", 28, "{}", "var first; click(560, 150); first = arranging.part; click(560, 150); return first + ' then ' + arranging.part;"));
    }

    [Fact]
    public void Two_quick_presses_on_a_game_choose_the_list_and_on_the_bare_panel_choose_nothing()
    {
        // This engine gives no word of the second press going down, only
        // that there were two: see edPressedTwice.
        Assert.Equal(
            "list then nothing",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{}",
                "var first; point(560, 150); edPressedTwice(); first = arranging.part; arranging.part = '';"
                + " point(485, 470); edPressedTwice(); return first + ' then ' + (arranging.part || 'nothing');"));
    }

    [Fact]
    public void The_list_chosen_and_dragged_comes_out_of_the_panel_the_size_it_was()
    {
        // 300 to the left and 40 down, with Alt so nothing pulls it.
        Assert.Equal(
            "{left:200,top:140,width:200,height:205}",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{}",
                "click(560, 150); click(560, 150); drag(560, 150, 260, 190, { alt: true }); return theList();"));
    }

    [Fact]
    public void Dragged_to_the_right_edge_the_list_stops_clear_of_its_bar_and_what_is_said_is_where_it_stopped()
    {
        // 538 and not 560: the 22 its scrollbar stands in are kept. What is
        // said while it is held is the same box that is put in the design,
        // and the lines drawn are that box's: said of the box before it was
        // kept clear, the words were 22 out for as long as it was held.
        string went = AskOfAMenuStoodInFor(
            "chooser", 28, "{ list: { left: 500, top: 100, width: 200, height: 205 } }",
            "var words; arranging.part = 'list'; press(560, 150); move(900, 150); words = said(); letGo(); return theList() + ' | ' + words;");

        Assert.StartsWith("{left:538,top:100,width:200,height:205} | The list 538, 100 200 by 205, room for 4 games", went, StringComparison.Ordinal);
    }

    [Fact]
    public void Stretched_by_its_foot_the_list_ends_on_a_whole_game_and_with_Alt_exactly_where_it_was_put()
    {
        // 30 down from 205 is 235, nearer five games at 252 than four at
        // 205. With Alt every part is left exactly where it is put.
        Assert.Equal(
            "{left:500,top:100,width:200,height:252} {left:500,top:100,width:200,height:282}",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ list: { left: 500, top: 100, width: 200, height: 205 } }",
                "var first; arranging.part = 'list'; drag(600, 304, 600, 334, { handle: 's' }); first = theList();"
                + " drag(600, 351, 600, 381, { handle: 's', alt: true }); return first + ' ' + theList();"));
    }

    [Fact]
    public void A_button_made_another_width_has_a_games_screen_drawn_again()
    {
        // A game's screen cuts the names of its add-ons to the button's
        // width as it is drawn. A list made wider there went on showing
        // names cut for the narrow one until the screen was left and come
        // back to. How often the screen is drawn, after: coming to it, a
        // width set, a move, a stretch by the handle, a width set on the
        // main menu, coming back, and a move after that.
        Assert.Equal(
            "1 2 2 3 3 4 4",
            AskOfAMenuStoodInFor(
                "game", 28, "{ list: { left: 500, top: 100, width: 200, height: 212 } }",
                """
                var drawn = 0, was = [];

                wearTheDesign = function () {
                    DESIGN = theDesignOf(DISC, true);
                    DISC.look.buttonWidth = String(DESIGN && DESIGN.list ? DESIGN.list.width : 196);
                };
                showGame = function () { drawn++; show("game"); };
                wearTheDesign();

                // The checks draw every screen when they first look, to
                // measure it, and put back the one showing. That is not the
                // drawing counted here, so they have looked already.
                arranging.checked = { chooser: null, games: [] };

                edShow("game"); was.push(drawn);
                edDo(function (design) { design.list.width = 230; }); was.push(drawn);
                edDo(function (design) { design.list.top = 60; }); was.push(drawn);
                arranging.part = "list"; drag(730, 200, 700, 200, { handle: "e" }); was.push(drawn);
                edShow("chooser"); edDo(function (design) { design.list.width = 150; }); was.push(drawn);
                edShow("game"); was.push(drawn);
                edDo(function (design) { design.list.top = 80; }); was.push(drawn);

                return was.join(" ");
                """));
    }

    [Fact]
    public void Stretched_by_a_corner_the_list_does_not_keep_its_shape()
    {
        // 30 wider and 5 taller: 230 wide, and still four games. A picture
        // by its corner keeps its shape, and a list that did would have
        // grown a game for being made wider.
        Assert.Equal(
            "{left:500,top:100,width:230,height:205}",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ list: { left: 500, top: 100, width: 200, height: 205 } }",
                "arranging.part = 'list'; drag(700, 304, 730, 309, { handle: 'se', alt: false }); return theList();"));
    }

    /// <summary>
    /// The page's own wearTheDesign run on a page stood in for it: the four
    /// things it takes hold of and the three the line about add-ons moves
    /// between, each a thing that remembers what was done to it. What it
    /// places afterwards is left out. The line starts where the page has
    /// it, first among the buttons under the list.
    /// </summary>
    private const string APageToWearADesign = """
        var made = {};

        function thing(id) {
            return {
                id: id, style: {}, offsetWidth: 240, children: [], said: {}, parentNode: null, firstChild: null,
                getAttribute: function (name) { return this.said[name] === undefined ? null : this.said[name]; },
                setAttribute: function (name, value) { this.said[name] = value; },
                appendChild: function (child) { child.parentNode = this; child.put = "last"; },
                insertBefore: function (child) { child.parentNode = this; child.put = "first"; }
            };
        }

        document = {
            // Every part of the page but the lines, which are not in it until a design has some.
            getElementById: function (id) { if (id === "lines") { return null; } made[id] = made[id] || thing(id); return made[id]; },
            createElement: function () { return thing(""); }
        };
        placeTheCornerButtons = function () {};
        placeTheWindowsButtons = function () {};
        document.getElementById("addOnNote").parentNode = document.getElementById("gameBelow");

        // A design put on, and what came of it: how wide a button is taken
        // to be when a name is cut, and what holds the line about add-ons.
        function worn(design) {
            DISC.design = design;
            wearTheDesign();
            return DISC.look.buttonWidth + " " + made.addOnNote.parentNode.id + (made.addOnNote.put ? " " + made.addOnNote.put : "");
        }

        DISC = { onADisc: true, look: { buttonWidth: "196" }, design: null };
        """;

    [Theory]
    [InlineData("{ pictures: [] }", "196 gameBelow")]
    [InlineData("{ list: { left: 60, top: 100, width: 380, height: 252 }, pictures: [] }", "380 gameOwn last")]
    [InlineData("{ list: { left: 60, top: 100, width: 130, height: 252 }, pictures: [] }", "130 gameOwn last")]
    [InlineData("{ panel: { left: 60, top: 0, width: 420, height: 480 }, pictures: [] }", "376 gameBelow")]
    [InlineData("{ panel: { left: 60, top: 0, width: 420, height: 480 }, list: { left: 500, top: 100, width: 150, height: 252 }, pictures: [] }", "150 gameOwn last")]
    [InlineData("{ actions: { left: 60, top: 300, width: 200 }, pictures: [] }", "196 gameOwn last")]
    public void A_design_put_on_says_how_wide_a_name_may_be_and_puts_the_line_about_add_ons_with_them(string design, string expected)
    {
        // A list in a box of its own has buttons as wide as the box, and a
        // name on one is cut to that and not to the panel's. And the line
        // about add-ons goes in under them whenever the list or the buttons
        // under it have left the panel. Both were held only by a reading of
        // the source until 7 December 2026, and read is not run.
        File.WriteAllText(Path.Combine(_folder, "wears.js"), APageToWearADesign, new UTF8Encoding(false));

        Assert.Equal(expected, Ask("worn(" + design + ")", "wears.js"));
    }

    [Fact]
    public void A_design_taken_off_again_gives_a_name_the_panels_width_and_puts_the_line_back()
    {
        // While arranging a design is put on over and over. The list put
        // back in the panel leaves no trace: a name is cut to the panel's
        // button again, and the line is first among the buttons under the
        // list, where the page has it.
        File.WriteAllText(Path.Combine(_folder, "wears.js"), APageToWearADesign, new UTF8Encoding(false));

        Assert.Equal(
            "380 gameOwn last | 196 gameBelow first | 376 gameBelow first | 196 gameBelow first",
            Ask(
                "[worn({ list: { left: 60, top: 100, width: 380, height: 252 }, pictures: [] }), worn({ pictures: [] }),"
                    + " worn({ panel: { left: 60, top: 0, width: 420, height: 480 }, pictures: [] }), worn({ pictures: [] })].join(' | ')",
                "wears.js"));
    }

    /// <summary>The rules a part taken out of the panel brings its backing with, on one line.</summary>
    private const string TheBackingOf = "(function (given) { return theRulesOfABackingBroughtAlong(theDesignOf({ design: given }, true)).replace(/\\n$/, '').replace(/\\n/g, ' | '); }(";

    [Theory]
    // A plain button on the plain panel: what every menu nobody arranged shows.
    [InlineData("'#122026', 22, '#060E11', 58", "#0A1418 rgba(10, 20, 24, 0.67)")]
    // The one to press next, and one that cannot be pressed.
    [InlineData("'#103A3E', 55, '#060E11', 58", "#0D2C30 rgba(13, 44, 48, 0.81)")]
    [InlineData("'#0A1114', 18, '#060E11', 58", "#070F12 rgba(7, 15, 18, 0.66)")]
    // Nothing of the one on top: the one underneath, as it was.
    [InlineData("'#FF0000', 0, '#060E11', 58", "#060E11 rgba(6, 14, 17, 0.58)")]
    // All of the one on top: nothing comes through it.
    [InlineData("'#FF0000', 100, '#00FF00', 50", "#FF0000 #FF0000")]
    // Half of white on all of black: one solid grey, written once.
    [InlineData("'#FFFFFF', 50, '#000000', 100", "#808080 #808080")]
    // Nothing of either is no colour at all.
    [InlineData("'#FFFFFF', 0, '#000000', 0", "transparent transparent")]
    // A share under ten keeps its nought.
    [InlineData("'#FFFFFF', 5, '#000000', 0", "#FFFFFF rgba(255, 255, 255, 0.05)")]
    public void One_colour_over_another_is_the_one_colour_that_looks_the_same(string colours, string expected)
    {
        // A button out of the panel shows what it showed on it: its own
        // colour with the panel's coming through. The sum is the ordinary
        // one for one thing drawn over another.
        Assert.Equal(expected, Ask("(function () { var c = oneColourOverAnother(" + colours + "); return c.solid + ' ' + c.clear; }())"));
    }

    [Fact]
    public void A_list_taken_out_of_a_plain_panel_brings_a_plate_the_panels_colour()
    {
        // The owner had a real disc on 8 December 2026 whose first two games
        // stood over a lighthouse's beam with nothing behind them. The plate
        // is the background of what holds the list and a shadow spread
        // around it, so nothing moves: no padding, no place, no width.
        string rules = Ask(TheBackingOf + "{ list: { left: 60, top: 140, width: 260, height: 252 } }))");

        Assert.Equal(
            "#chooserOwn, #gameOwn { background: #060E11; background: rgba(6, 14, 17, 0.58); box-shadow: 0 -4px 0 22px rgba(6, 14, 17, 0.58); }"
                + " | #chooserOwn .hint { line-height: 12px; }",
            rules);
        Assert.DoesNotMatch(@"padding|left:|top:|width:|[^-]height:|margin", rules);
    }

    [Fact]
    public void The_plate_is_as_far_around_a_list_as_the_panel_is_around_its_buttons()
    {
        // A list's scrollbar stands in the room beside its buttons and ends
        // 22 past them, which is where the plate ends too.
        Assert.Equal("22 22 12", Ask("AROUND_A_LIST + ' ' + BESIDE_THE_BUTTONS + ' ' + AROUND_A_HEADING"));
    }

    [Fact]
    public void A_heading_taken_out_brings_a_plate_behind_its_words()
    {
        Assert.Equal(
            "h1 { background: #060E11; background: rgba(6, 14, 17, 0.58); box-shadow: 0 0 0 12px rgba(6, 14, 17, 0.58); }",
            Ask(TheBackingOf + "{ heading: { left: 60, top: 60, width: 260 } }))"));
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public void The_buttons_under_the_list_taken_out_show_what_they_showed_on_the_panel(string row)
    {
        // Each takes the colour itself, in a row or one under another, and
        // nothing is put behind what holds them: on a disc with no manual
        // and no extras whose Exit went somewhere else it holds nothing,
        // and a plate there would be a dark box about nothing.
        string rules = Ask(TheBackingOf + "{ actions: { left: 60, top: 420, width: 120, row: " + row + " } }))");

        Assert.Equal(
            "#chooserBelow .btn, #gameBelow .btn { background: #0A1418; background: rgba(10, 20, 24, 0.67); }"
                + " | #chooserBelow .btn.next, #gameBelow .btn.next { background: #0D2C30; background: rgba(13, 44, 48, 0.81); }"
                + " | #chooserBelow .btn.dead, #gameBelow .btn.dead { background: #070F12; background: rgba(7, 15, 18, 0.66); }",
            rules);
        Assert.DoesNotContain("box-shadow", rules, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"#chooserBelow,|#chooserBelow \{|#gameBelow \{", rules);
    }

    [Fact]
    public void Exit_taken_out_alone_is_the_only_button_that_takes_the_colour()
    {
        // The other three are still on the panel, with its backing.
        string rules = Ask(TheBackingOf + "{ exit: { left: 600, top: 420, width: 110 } }))");

        Assert.StartsWith("#chooserBelow #chooserExit, #gameBelow #gameExit { background: #0A1418; background: rgba(10, 20, 24, 0.67); }", rules, StringComparison.Ordinal);
        Assert.DoesNotContain("#chooserBelow .btn", rules, StringComparison.Ordinal);

        // With the other three out too, every one of them takes it, Exit among them.
        Assert.DoesNotContain(
            "#chooserExit",
            Ask(TheBackingOf + "{ exit: { left: 600, top: 420, width: 110 }, actions: { left: 60, top: 420, width: 120, row: true } }))"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Everything_taken_out_brings_its_backing_each_in_its_own_way()
    {
        string rules = Ask(TheBackingOf
            + "{ list: { left: 60, top: 150, width: 260, height: 205 }, heading: { left: 60, top: 60, width: 260 },"
            + " actions: { left: 60, top: 420, width: 120, row: true }, exit: { left: 600, top: 420, width: 110 } }))");

        Assert.Equal(6, rules.Split(" | ").Length);
        Assert.Contains("h1 {", rules, StringComparison.Ordinal);
        Assert.Contains("#chooserOwn, #gameOwn {", rules, StringComparison.Ordinal);
        Assert.Contains("#chooserBelow .btn.dead", rules, StringComparison.Ordinal);
    }

    [Theory]
    // The panel somebody coloured: the plate is that colour, let through as much.
    [InlineData("colour: '#5A1C1C', opacity: 80", "background: #5A1C1C; background: rgba(90, 28, 28, 0.80); box-shadow: 0 -4px 0 22px rgba(90, 28, 28, 0.80);")]
    // Solid: written once, and the shadow solid too.
    [InlineData("colour: '#5A1C1C', opacity: 100", "background: #5A1C1C; box-shadow: 0 -4px 0 22px #5A1C1C;")]
    // No colour given: the panel's own dark, let through as it was asked.
    [InlineData("opacity: 30", "background: #060E11; background: rgba(6, 14, 17, 0.30); box-shadow: 0 -4px 0 22px rgba(6, 14, 17, 0.30);")]
    public void The_plate_is_the_colour_of_the_panel_somebody_arranged(string panel, string expected)
    {
        Assert.StartsWith(
            "#chooserOwn, #gameOwn { " + expected + " }",
            Ask(TheBackingOf + "{ panel: { left: 480, top: 40, width: 250, height: 400, " + panel + " }, list: { left: 60, top: 140, width: 260, height: 252 } }))"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_button_somebody_coloured_shows_that_colour_over_the_panels()
    {
        // Yellow let through by twenty over a dark red let through by eighty.
        string rules = Ask(TheBackingOf
            + "{ panel: { left: 480, top: 40, width: 250, height: 400, colour: '#5A1C1C', opacity: 80 },"
            + " buttons: { colour: '#FFD76A', opacity: 20 }, actions: { left: 60, top: 420, width: 120 } }))");

        Assert.StartsWith("#chooserBelow .btn, #gameBelow .btn { background: #81492F; background: rgba(129, 73, 47, 0.84); }", rules, StringComparison.Ordinal);

        // The one to press next and one that cannot be pressed keep the page's own colours for them.
        Assert.Contains(".btn.next { background: #2D2E31; background: rgba(45, 46, 49, 0.91); }", rules, StringComparison.Ordinal);
    }

    /// <summary>The rules for a part taken out, with the panel where the page has it: at 520, 240 wide, the whole height.</summary>
    private const string TheBackingOnThePanelOf = "(function (given) { return theRulesOfABackingBroughtAlong(theDesignOf({ design: given }, true), { left: 520, top: 0, width: 240, height: 480 }).replace(/\\n$/, '').replace(/\\n/g, ' | '); }(";

    [Theory]
    // Each part, given a box of its own exactly where it stood in the panel.
    [InlineData("heading: { left: 542, top: 28, width: 196 }")]
    [InlineData("list: { left: 542, top: 70, width: 196, height: 346 }")]
    [InlineData("actions: { left: 542, top: 425, width: 196 }")]
    [InlineData("exit: { left: 542, top: 425, width: 196 }")]
    // And all four at once.
    [InlineData("heading: { left: 542, top: 28, width: 196 }, list: { left: 542, top: 70, width: 196, height: 346 }, actions: { left: 542, top: 380, width: 196 }, exit: { left: 542, top: 425, width: 196 }")]
    public void A_part_wholly_on_the_panel_brings_no_second_backing(string parts)
    {
        // The panel is drawn under it already. xniwo, 12 December 2026: the
        // parts he took out came out darker than they went in, and the list
        // a band longer than its buttons. On the test machine, every part
        // taken out where it stood took the panel beside the list from 89
        // light to 44 over a bright picture.
        Assert.Equal(string.Empty, Ask(TheBackingOnThePanelOf + "{ " + parts + " }))"));
    }

    [Theory]
    // Off the panel altogether, as every test above has it.
    [InlineData("heading: { left: 60, top: 60, width: 260 }", "h1 {")]
    [InlineData("list: { left: 60, top: 140, width: 260, height: 252 }", "#chooserOwn, #gameOwn {")]
    // Hanging over its edge by a pixel. The page keeps every part on the
    // stage, and this panel stands at its right and its foot, so the left.
    [InlineData("heading: { left: 519, top: 28, width: 196 }", "h1 {")]
    [InlineData("list: { left: 519, top: 70, width: 196, height: 346 }", "#chooserOwn, #gameOwn {")]
    [InlineData("actions: { left: 519, top: 425, width: 196 }", "#chooserBelow .btn, #gameBelow .btn {")]
    public void A_part_off_the_panel_still_brings_its_backing(string part, string starts)
    {
        Assert.StartsWith(starts, Ask(TheBackingOnThePanelOf + "{ " + part + " }))"), StringComparison.Ordinal);
    }

    [Fact]
    public void Exit_left_on_the_panel_when_the_others_went_shows_its_own_colour_again()
    {
        // The three under the list are off the panel and bring its colour
        // through theirs. Exit was put on the panel, and is the colour it is
        // on the panel: its own, with nothing mixed in, since the panel
        // under it already shows.
        string rules = Ask(TheBackingOnThePanelOf + "{ actions: { left: 60, top: 420, width: 120, row: true }, exit: { left: 542, top: 425, width: 196 } }))");

        Assert.StartsWith(
            "#chooserBelow .btn, #gameBelow .btn { background: #0A1418; background: rgba(10, 20, 24, 0.67); }"
                + " | #chooserBelow #chooserExit, #gameBelow #gameExit { background: #122026; background: rgba(18, 32, 38, 0.22); }",
            rules,
            StringComparison.Ordinal);

        // And Exit off the panel while the others stand on it: Exit alone.
        Assert.Equal(
            "#chooserBelow #chooserExit, #gameBelow #gameExit { background: #0A1418; background: rgba(10, 20, 24, 0.67); }",
            Ask(TheBackingOnThePanelOf + "{ actions: { left: 542, top: 380, width: 196 }, exit: { left: 60, top: 420, width: 110 } }))").Split(" | ")[0]);
    }

    [Fact]
    public void The_page_tells_the_backing_where_the_panel_is()
    {
        string design = File.ReadAllText(TheMenusFiles.AsBuilt("design.js"));

        Assert.Contains("theRulesOfABackingBroughtAlong(DESIGN, sits)", design, StringComparison.Ordinal);
    }

    [Theory]
    // Nothing arranged, and nothing taken out.
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{ panel: { left: 480, top: 40, width: 250, height: 400 }, buttons: { colour: '#FFD76A', opacity: 20 } }")]
    // Buttons that wear a picture: it is their backing, and somebody's whole look.
    [InlineData("{ buttons: { picture: 'button.png' }, list: { left: 60, top: 140, width: 260, height: 252 }, heading: { left: 60, top: 60, width: 260 }, actions: { left: 60, top: 420, width: 120 }, exit: { left: 600, top: 420, width: 110 } }")]
    // A panel made to show nothing: its colour let through by nought is no plate, which is how to have none.
    [InlineData("{ panel: { left: 480, top: 40, width: 250, height: 400, opacity: 0 }, list: { left: 60, top: 140, width: 260, height: 252 }, heading: { left: 60, top: 60, width: 260 }, actions: { left: 60, top: 420, width: 120 } }")]
    public void Nothing_is_brought_where_there_is_nothing_to_bring(string design)
    {
        Assert.Equal(string.Empty, Ask(TheBackingOf + design + "))"));
        Assert.Equal(string.Empty, Ask("theRulesOfABackingBroughtAlong(null)"));
    }

    [Fact]
    public void A_design_put_on_writes_the_backing_into_the_page_and_taken_off_leaves_none()
    {
        // The rules are only any use in the page's own sheet, and while
        // arranging a design is put on over and over: the list put back in
        // the panel takes its plate away with it.
        File.WriteAllText(Path.Combine(_folder, "wears.js"), APageToWearADesign, new UTF8Encoding(false));

        Assert.Equal(
            "true true | false false | true false | false false",
            Ask(
                "(function () { var sheet = {}, out = [], at, designs = ["
                    + " { list: { left: 60, top: 100, width: 260, height: 252 }, actions: { left: 60, top: 420, width: 120 }, pictures: [] },"
                    + " { pictures: [] },"
                    + " { list: { left: 60, top: 100, width: 260, height: 252 }, pictures: [] },"
                    + " { buttons: { picture: 'b.png' }, list: { left: 60, top: 100, width: 260, height: 252 }, actions: { left: 60, top: 420, width: 120 }, pictures: [] } ];"
                    + " document.getElementById('designRules').styleSheet = sheet;"
                    + " for (at = 0; at < designs.length; at++) { worn(designs[at]);"
                    + " out.push((sheet.cssText.indexOf('box-shadow: 0 -4px 0 22px') >= 0) + ' ' + (sheet.cssText.indexOf('#gameBelow .btn { background') >= 0)); }"
                    + " return out.join(' | '); }())",
                "wears.js"));
    }

    [Theory]
    [InlineData("left", "text-align: left; padding-left: 14px; padding-right: 0;")]
    [InlineData("center", "text-align: center; padding-left: 10px; padding-right: 10px;")]
    [InlineData("right", "text-align: right; padding-left: 10px; padding-right: 14px;")]
    public void Words_keep_off_both_ends_of_a_button_they_do_not_start_from(string align, string expected)
    {
        // Centred or set to the right with nothing kept clear, a name too
        // long for its button ran from one edge of it to the other, over
        // the worked ends of a button that wears a picture. Seen on the
        // stone design with long names, 8 December 2026. From the left they
        // start fourteen in, as they always did.
        Assert.Contains(
            expected,
            Ask("theRulesTheButtonsWear(theDesignOf({ design: { buttons: { align: '" + align + "' } } }, true))"),
            StringComparison.Ordinal);
        Assert.Contains(
            expected,
            Ask("theRulesTheButtonsWear(theDesignOf({ design: { buttons: { align: '" + align + "', picture: 'b.png' } } }, true))"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Stretched_by_a_corner_onto_another_part_the_list_is_said_to_line_up_with_it()
    {
        // A picture stretched by its corner keeps its shape, so it is pulled
        // onto nothing and nothing is said of lining up. The list keeps no
        // shape: its edge brought within reach of the panel's is pulled
        // onto it as any edge is, and the line is drawn and said. Taken for
        // a picture, it was pulled and said nothing of it.
        string went = AskOfAMenuStoodInFor(
            "chooser", 28, "{ list: { left: 500, top: 100, width: 200, height: 205 } }",
            "var words; arranging.part = 'list'; press(700, 304, { handle: 'se' }); move(728, 309, { handle: 'se' }); words = said(); letGo(); return theList() + ' | ' + words;");

        Assert.Equal("{left:500,top:100,width:230,height:205} | The list 500, 100 230 by 205, room for 4 games Lined up with the panel.", went);
    }

    [Fact]
    public void The_list_is_never_stretched_narrower_than_eighty_or_shorter_than_a_button()
    {
        Assert.Equal(
            "{left:500,top:100,width:80,height:205} {left:500,top:100,width:80,height:38}",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ list: { left: 500, top: 100, width: 200, height: 205 } }",
                "var first; arranging.part = 'list'; drag(700, 200, 100, 200, { handle: 'e', alt: true }); first = theList();"
                + " drag(540, 304, 540, 0, { handle: 's', alt: true }); return first + ' ' + theList();"));
    }

    [Fact]
    public void A_number_typed_for_the_list_is_taken_and_one_off_the_menu_is_put_back_on_it()
    {
        // 230 wide. Then 900 across, which is put back to 508, the 22 of
        // its bar kept clear. And letters for its top change nothing.
        Assert.Equal(
            "{left:500,top:100,width:230,height:205} {left:508,top:100,width:230,height:205} {left:508,top:100,width:230,height:205}",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ list: { left: 500, top: 100, width: 200, height: 205 } }",
                "var first, second; arranging.part = 'list';"
                + " typed('list.width', '230'); first = theList(); typed('list.left', '900'); second = theList();"
                + " typed('list.top', 'abc'); return first + ' ' + second + ' ' + theList();"));
    }

    [Fact]
    public void The_tools_give_the_list_a_box_of_its_own_and_put_it_back()
    {
        // The two buttons are found in the tools as they are drawn and
        // pressed, so what is proved is what each is wired to. "Back in
        // the panel" once took Exit back and left the list where it was,
        // in a fault planted to see whether anything noticed.
        Assert.Equal(
            "in the panel, pressed {left:500,top:100,width:200,height:205} on its own, pressed null in the panel",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{}",
                "var out = []; arranging.part = 'list'; edDrawTools(); out.push(theRowOfTheList() + ',');"
                + " out.push(pressTheButton('Its own box')); out.push(theList()); out.push(theRowOfTheList() + ',');"
                + " out.push(pressTheButton('Back in the panel')); out.push(theList()); out.push(theRowOfTheList()); return out.join(' ');"));
    }

    [Theory]
    // The main menu, a box 252 tall: "Pick a game" and five games.
    [InlineData("chooser", 252, "5 games", 299, 205)]
    // The same box on a game's screen holds Install, three add-ons, most
    // of a fourth, and the line about them. One more is four and one fewer
    // is two. Ended on the nearest whole button to 47 more, it showed five,
    // and to 47 fewer, three still.
    [InlineData("game", 252, "3 add-ons", 259, 165)]
    // A box that ends on a whole add-on.
    [InlineData("game", 212, "3 add-ons", 259, 165)]
    // One showing: the minus is not to be pressed, and pressed anyway it
    // still shows one.
    [InlineData("chooser", 64, "1 game", 111, 64)]
    public void The_tools_say_how_many_the_list_shows_on_this_screen_and_plus_and_minus_change_it_by_one(
        string screen, int high, string shows, int more, int fewer)
    {
        string design = "{ list: { left: 500, top: 100, width: 200, height: " + high.ToString(CultureInfo.InvariantCulture) + " } }";

        Assert.Equal(
            shows + ", then " + more.ToString(CultureInfo.InvariantCulture),
            AskOfAMenuStoodInFor(screen, 28, design, "arranging.part = 'list'; edDrawTools(); return whatTheToolsSayItShows() + ', then ' + (edListShows(1), DISC.design.list.height);"));

        Assert.Equal(
            fewer.ToString(CultureInfo.InvariantCulture),
            AskOfAMenuStoodInFor(screen, 28, design, "arranging.part = 'list'; edListShows(-1); return DISC.design.list.height;"));
    }

    [Fact]
    public void The_plus_and_minus_in_the_tools_are_wired_to_one_more_and_one_fewer()
    {
        Assert.Equal(
            "pressed 252 pressed 205",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ list: { left: 500, top: 100, width: 200, height: 205 } }",
                // Solid the games' buttons are is a row above, with the same two.
                "var out = []; edTheSharedRows = function () { return ''; }; arranging.part = 'list'; edDrawTools(); out.push(pressTheButton('+')); out.push(DISC.design.list.height);"
                + " out.push(pressTheButton('&#8211;')); out.push(DISC.design.list.height); return out.join(' ');"));
    }

    [Fact]
    public void What_is_said_of_the_list_counts_what_this_screen_holds_and_is_said_again_when_the_screen_changes()
    {
        // The one box, 252 tall: five games on the main menu, and on a
        // game's screen three add-ons under Install. The words under the
        // menu were left saying games on a game's screen until edShow said
        // them again: seen on the VM, 7 December 2026.
        Assert.Equal(
            "The list 500, 100 200 by 252, room for 5 games | pressed | The list 500, 100 200 by 252, room for 3 add-ons",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ list: { left: 500, top: 100, width: 200, height: 252 } }",
                "var out = []; edChoose('list'); out.push(whatIsSaidOfIt()); out.push(pressTheButton(\"A game's screen\")); out.push(whatIsSaidOfIt()); return out.join(' | ');"));
    }

    [Theory]
    // Six buttons of 38 with 9 under each, under 26 of "Pick a game": 299.
    [InlineData(300, 26, 38, 9, 6)]
    [InlineData(299, 26, 38, 9, 6)]
    // One pixel short of the sixth is five.
    [InlineData(298, 26, 38, 9, 5)]
    [InlineData(64, 26, 38, 9, 1)]
    // And one at least, as a list is never given less.
    [InlineData(10, 26, 38, 9, 1)]
    [InlineData(440, 26, 38, 9, 9)]
    // Taller buttons closer together, under Install.
    [InlineData(194, 50, 44, 6, 3)]
    public void How_many_buttons_a_lists_box_shows(int high, int above, int button, int gap, int many)
    {
        Assert.Equal(many.ToString(CultureInfo.InvariantCulture), Ask($"howManyAListShows({high}, {above}, {button}, {gap})"));
    }

    [Theory]
    [InlineData(1, "false", "game")]
    [InlineData(5, "false", "games")]
    [InlineData(1, "true", "add-on")]
    [InlineData(3, "true", "add-ons")]
    public void What_a_lists_box_is_said_to_show_is_named_by_the_screen_it_is_on(int many, string onAGamesScreen, string said)
    {
        Assert.Equal(said, Ask($"whatAListCounts({many}, {onAGamesScreen})"));
    }

    [Theory]
    // By its foot: the nearest whole button to where it was let go.
    [InlineData(60, 300, "s", 60, 299)]
    [InlineData(60, 322, "s", 60, 299)]
    [InlineData(60, 323, "s", 60, 346)]
    [InlineData(60, 280, "se", 60, 299)]
    // By its top the foot stays where it was, 380 down, and the top gives.
    [InlineData(60, 320, "n", 81, 299)]
    [InlineData(60, 320, "nw", 81, 299)]
    // By a side alone its height is left on a whole button too.
    [InlineData(60, 300, "e", 60, 299)]
    // One button at least.
    [InlineData(60, 10, "s", 60, 64)]
    // No taller than the menu: ten would be 487.
    [InlineData(0, 480, "s", 0, 440)]
    // And never off its foot or its top for being rounded up.
    [InlineData(440, 38, "s", 416, 64)]
    [InlineData(5, 40, "n", 0, 64)]
    public void A_lists_box_stretched_ends_on_the_nearest_whole_button(int top, int high, string handle, int newTop, int newHigh)
    {
        Assert.Equal(
            $"{{left:100,top:{newTop},width:240,height:{newHigh}}}",
            Ask($"shown(aListsBoxOfWholeButtons({{ left: 100, top: {top}, width: 240, height: {high} }}, '{handle}', 26, 38, 9))"));
    }

    [Fact]
    public void A_lists_box_ends_on_whole_buttons_of_the_height_and_gap_the_design_gave_them()
    {
        // 44 high and 6 apart, under one of them: three more is 50 + 150 - 6.
        Assert.Equal(
            "{left:100,top:60,width:240,height:194}",
            Ask("shown(aListsBoxOfWholeButtons({ left: 100, top: 60, width: 240, height: 200 }, 's', 50, 44, 6))"));
    }

    [Theory]
    // Moved too far right, it is put back where its bar still stands on the menu.
    [InlineData(600, 200, "", 538, 200)]
    [InlineData(538, 200, "", 538, 200)]
    [InlineData(539, 200, "", 538, 200)]
    // Stretched by its right edge, it is the edge that stops.
    [InlineData(600, 160, "e", 600, 138)]
    [InlineData(600, 160, "se", 600, 138)]
    [InlineData(600, 160, "ne", 600, 138)]
    // By its left edge the right one never moved, so the box is put back whole.
    [InlineData(600, 160, "w", 578, 160)]
    // Wider than there is room for at all.
    [InlineData(0, 760, "", 0, 738)]
    [InlineData(0, 760, "e", 0, 738)]
    public void A_lists_box_keeps_clear_of_where_its_bar_stands(int left, int wide, string handle, int newLeft, int newWide)
    {
        Assert.Equal(
            $"{{left:{newLeft},top:10,width:{newWide},height:100}}",
            Ask($"shown(aListsBoxClearOfItsBar({{ left: {left}, top: 10, width: {wide}, height: 100 }}, '{handle}'))"));
    }

    [Fact]
    public void The_list_is_moved_and_stretched_and_put_into_the_design_clear_of_its_bar()
    {
        Assert.Equal("true true", Ask("edMoves('list') + ' ' + edStretches('list')"));

        // Only the panel, the list, a picture, the bar and the message's
        // width have a size to stretch.
        Assert.Equal("true true false false false", Ask("edStretches('panel') + ' ' + edStretches('picture0') + ' ' + edStretches('heading') + ' ' + edStretches('actions') + ' ' + edStretches('exit')"));

        // Put: a box of four numbers, with nothing kept of where it was.
        Assert.Equal(
            "{left:538,top:10,width:200,height:120}",
            Ask("(function () { DISC = { design: { list: { left: 1, top: 2, width: 3, height: 4 } } }; edPut('list', { left: 700, top: 10, width: 200, height: 120, across: 5 }); return shown(DISC.design.list); }())"));
        Assert.Equal(
            "{left:40,top:10,width:200,height:120}",
            Ask("(function () { DISC = { design: {} }; edPut('list', { left: 40, top: 10, width: 200, height: 120 }); return shown(DISC.design.list); }())"));

        Assert.Equal("The list", Ask("edNameOf('list')"));
        Assert.Equal("the list", Ask("edInASentence('list')"));
    }

    [Fact]
    public void The_page_and_the_arranging_know_the_list_may_have_left()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));

        // The list and what stands over it are held together on both
        // screens, and what sits under a list is outside what holds it.
        // Between them, the empty box that keeps the list's room in the panel
        // when it has a box of its own.
        Assert.Matches(@"<div id=""chooserOwn"">\s*<p class=""hint"" id=""pickOne"">Pick a game</p>\s*<div id=""gameList""></div>\s*</div>\s*<!--[^>]*-->\s*<div id=""chooserRoom""></div>\s*<!--[^>]*-->\s*<div id=""chooserBelow"">", page);
        Assert.Matches(
            @"<div id=""gameOwn"">\s*<a class=""btn next""[^\n]*id=""doIt""[^\n]*\s*<a class=""btn"" id=""removeTheCopy""[^\n]*\s*<a class=""btn"" id=""stopTheCopy""[^\n]*\s*<!--[^>]*-->\s*<a class=""btn"" id=""stopTheRest""[^\n]*\s*<div id=""addOns""></div>\s*</div>\s*<div id=""gameRoom""></div>\s*<!--[^>]*-->\s*<div id=""gameBelow"">",
            page);

        // Its room is its box's, a disc nobody arranged is not asked, and
        // the foot of the panel lends nothing to a list that is not in it.
        Assert.Contains("var apart = DESIGNED && theListSitsApart(DESIGN);", page, StringComparison.Ordinal);
        Assert.Matches(@"if \(apart\) \{\s*if \(DESIGNED && !theActionsSitApart\(DESIGN\)\) \{\s*kept\.style\.height = theRoomAListLeft\(list, below, line, said, panel\) \+ ""px"";\s*\}\s*(//[^\n]*\s*)*room = theRoomOfAListApart\(DESIGNED \? theListsBoxOn\(DESIGN, listId !== ""gameList""\)\.height : 0, list\.offsetTop \+ line\);\s*real = room;\s*\}", page);
        Assert.Matches(@"lent = whatTheFootLends\([^\n]*\s*(//[^\n]*\s*)*if \(apart\) \{\s*lent = 0;\s*\}", page);

        // A name is cut to the list's own width once it has one.
        string design = File.ReadAllText(TheMenusFiles.AsBuilt("design.js"));
        Assert.Matches(@"if \(DESIGN && DESIGN\.list && DISC\.look\) \{\s*DISC\.look\.buttonWidth = String\(theListsBoxOn\(DESIGN, true\)\.width\);", design);

        // The line about a game's add-ons is put with them every time a
        // design is put on, last in what holds the list or first among the
        // buttons under it, and the list gives it room only where it stands
        // with the list.
        Assert.Contains("    putTheAddOnNoteIn(whatHoldsTheAddOnNote(DESIGN));", design, StringComparison.Ordinal);
        Assert.Matches(@"if \(id === ""gameOwn""\) \{\s*holds\.appendChild\(note\);\s*\} else \{\s*holds\.insertBefore\(note, holds\.firstChild\);\s*\}", design);
        Assert.Matches(@"if \(!note \|\| !holds \|\| note\.parentNode === holds\) \{\s*return;", design);
        Assert.Contains("    line = theRoomALineWithAListTakes(list);", page, StringComparison.Ordinal);
        Assert.Contains("real = panel - 28 - list.offsetTop - theRoomTakenUnderAList(below) - line - said;", page, StringComparison.Ordinal);
        Assert.Contains("room = chooserListRoom(panel, 28, list.offsetTop, theRoomTakenUnderAList(below) + line + said);", page, StringComparison.Ordinal);

        // And the arranging counts it: in the list's box in the panel, and
        // in what a box holds besides its buttons.
        Assert.Contains("return foot > box.top ? foot - box.top + edUnderTheList() : 0;", editor, StringComparison.Ordinal);
        Assert.Contains("return onTheMenu(list.getBoundingClientRect().top - holds.getBoundingClientRect().top, arranging.size) + edUnderTheList();", editor, StringComparison.Ordinal);
        Assert.Contains("return note ? theRoomALineUnderAListTakes(note.offsetHeight, theGapUnderAButton(DESIGN)) : 0;", editor, StringComparison.Ordinal);

        // The list answers for itself only on its own or already chosen,
        // and before the panel does. In the panel a press on one of its
        // buttons is still a press on the buttons, which moves the panel.
        const string Answers = "if ((theDesign().list || edIsChosen(\"list\")) && isIn(edTheList(), x, y)) { return \"list\"; }";
        Assert.Contains(Answers, editor, StringComparison.Ordinal);
        Assert.True(editor.IndexOf(Answers, StringComparison.Ordinal) < editor.IndexOf("if (isIn(edBoxOfPart(\"panel\"), x, y)) {", StringComparison.Ordinal));

        // And it is chosen from among the buttons the two ways Exit is from
        // among the other three.
        Assert.Matches(@"if \(held\.already && held\.part === ""buttons"" && isIn\(edTheList\(\), held\.x, held\.y\)\) \{\s*edChoose\(""list""\);", editor);
        Assert.Matches(@"function edPressedTwice\(\) \{[^}]*edOneMoreIsHeld\(\)\) \{\s*return false;\s*\}[^}]*\}[^}]*\} else if \(isIn\(edTheList\(\), at\.x, at\.y\)\) \{\s*edChoose\(""list""\);", editor);

        // Stretched, it is no smaller than a button, ends on a whole one
        // unless Alt is held, and keeps clear of its bar. Moved, it keeps
        // clear of it too. Only a picture keeps its shape by a corner.
        Assert.Contains("? aBoxStretched(held.box, held.handle, dx, dy, 80, 38, false, others && edBoxesOf(others), arranging.grid)", editor, StringComparison.Ordinal);
        Assert.Contains("others ? aListsBoxOfWholeButtons(box, held.handle, edAboveTheList(), edHowTallAButtonIs(), theGapUnderAButton(DESIGN)) : box,", editor, StringComparison.Ordinal);
        Assert.Matches(@": aBoxMoved\([^\n]*\s*if \(part === ""list""\) \{\s*box = aListsBoxClearOfItsBar\(box, """"\);", editor);
        Assert.Contains("at = part.indexOf(\"picture\") === 0 && !window.event.shiftKey;", editor, StringComparison.Ordinal);

        // In the tools: a row of its own, how many it shows, the way out of
        // the panel and the way back. Its four numbers are in the rows every
        // part has.
        Assert.Contains("html += edPartRow(\"list\", \"List\", design.list ? \"on its own\" : \"in the panel\");", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"&#8211;\", \"edListShows(-1)\", false, edHowManyTheListShows() <= 1)", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"Its own box\", \"edListOnItsOwn()\")", editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"Back in the panel\", \"edDo(function (d) { d.list = null; d.listOfAGame = null; })\")", editor, StringComparison.Ordinal);

        // What is said of it in hand counts its buttons.
        Assert.Contains("+ (part === \"list\" ? \", room for \" + edHowManyItWouldShow(at) : \"\")", editor, StringComparison.Ordinal);

        // Counted in what the screen showing holds, in hand and in the
        // tools, and said again when the other screen is shown.
        Assert.Contains("return many + \" \" + whatAListCounts(many, edTheListIsAGames());", editor, StringComparison.Ordinal);
        Assert.Contains("+ \" &nbsp;\" + whatAListCounts(edHowManyTheListShows(), edTheListIsAGames()) + \"</div>\";", editor, StringComparison.Ordinal);
        Assert.Matches(@"function edTheListIsAGames\(\) \{\s*return edWhatHoldsTheList\(\)\.id === ""gameOwn"";", editor);
        Assert.Matches(@"function edShow\(which\) \{[^}]*\}[^}]*\}\s*wearTheDesign\(\);\s*edDrawChosen\(\);\s*edDrawTools\(\);[^}]*edSay\(\);\s*\}", editor);
    }

    [Fact]
    public async Task Where_the_list_was_put_goes_from_arranging_to_this_program_to_a_disc()
    {
        string saved = Ask("theDesignWritten(theDesignOf({ design: { list: { left: 100, top: 60, width: 240, height: 300 } } }, true)).replace(/\\s+/g, ' ')");
        MenuDesign expected = new(List: new DesignList(100, 60, 240, 300));

        // Tidied by the page, a design that arranges something says where
        // its message rests: under the buttons, as before the corner was
        // the rule. See theDesignOf.
        Assert.Equal(expected with { LineIn = MenuDesign.LineUnderTheButtons }, MenuDesign.Read(saved));
        Assert.Equal(expected, MenuDesign.Read(expected.Written()));

        // A list alone is a design, and two that differ only in it differ.
        Assert.NotNull(expected.OrNothingWhenPlain());
        Assert.NotEqual(expected, new MenuDesign(List: new DesignList(100, 60, 240, 301)));
        Assert.NotEqual(expected, new MenuDesign());

        // Tidied here by the page's own numbers.
        Assert.Equal(new DesignList(658, 442, 80, 38), new MenuDesign(List: new DesignList(9999, 9999, 5, 5)).Tidied().List);
        Assert.Equal(new DesignList(0, 0, 738, 480), new MenuDesign(List: new DesignList(-9, -9, 9999, 9999)).Tidied().List);
        Assert.Equal(new DesignList(498, 0, 240, 300), new MenuDesign(List: new DesignList(520, 0, 240, 300)).Tidied().List);
        Assert.Equal(MenuDesign.BesideAList.ToString(CultureInfo.InvariantCulture), Ask("String(BESIDE_THE_BUTTONS)"));

        // And a file that gives no size is read as the page reads it.
        Assert.Equal(new DesignList(10, 20, 196, 200), MenuDesign.Read("{ \"format\": 1, \"list\": { \"left\": 10, \"top\": 20 } }")!.List);

        // What a disc carries keeps it, whatever else is renamed.
        Assert.Equal(new DesignList(100, 60, 240, 300), (expected with { Border = "C:/art/b.png" }).Naming(name => "design/1.png").List);

        string disc = await ADiscWith(expected, noFrame: true);
        string page = File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta"));

        Assert.Contains("list: {left: 100, top: 60, width: 240, height: 300}", page, StringComparison.Ordinal);
        Assert.Contains("src=\"design.js\"", page, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_quick_presses_on_a_small_button_choose_it_alone()
    {
        // This engine gives no word of a second press that follows the first
        // quickly, only that there were two. With nothing listening for that,
        // a row pressed twice in a hurry chose nothing: seen on the VM, where
        // the behaviour itself is proved. Here, only that somebody listens.
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));

        Assert.Contains("glass.ondblclick = edPressedTwice;", editor, StringComparison.Ordinal);
        Assert.Matches(@"function edPressedTwice\(\) \{[^}]*edIconAt\(at\.x, at\.y\);\s*if \(arranging\.preview \|\| edOneMoreIsHeld\(\)\) \{\s*return false;\s*\}\s*if \(icon\) \{\s*edChoose\(""icon\."" \+ icon\.name\);", editor);
    }

    [Fact]
    public void What_arranging_saves_of_the_small_parts_is_what_this_program_reads()
    {
        string saved = Ask(
            "theDesignWritten(theDesignOf({ design: { icons: { sound: { picture: 'C:/art/s.png', pictureLit: 'C:/art/sl.png', pictureOff: 'C:/art/so.png', size: 36, left: 100, top: 200 },"
            + " close: { picture: 'C:/art/x.png' }, open: { left: 5, top: 6 } },"
            + " heading: { left: 30, top: 40, width: 300 }, actions: { left: 50, top: 400, width: 130, row: true } } }, true)).replace(/\\s+/g, ' ')");

        MenuDesign expected = new(
            Icons: new DesignIcons(
                Sound: new DesignIcon("C:/art/s.png", "C:/art/sl.png", "C:/art/so.png", 36, new DesignPlace(100, 200)),
                Open: new DesignIcon(Place: new DesignPlace(5, 6)),
                Close: new DesignIcon("C:/art/x.png")),
            Heading: new DesignHeading(30, 40, 300),
            Actions: new DesignActions(50, 400, 130, true));

        // Tidied by the page, a design that arranges something says where
        // its message rests: under the buttons, as before the corner was
        // the rule. See theDesignOf.
        Assert.Equal(expected with { LineIn = MenuDesign.LineUnderTheButtons }, MenuDesign.Read(saved));

        // And what this program writes of them, it reads back the same.
        Assert.Equal(expected, MenuDesign.Read(expected.Written()));
    }

    [Fact]
    public void This_program_tidies_the_small_parts_by_the_pages_own_rules()
    {
        MenuDesign tidy = new MenuDesign(
            Icons: new DesignIcons(
                Sound: new DesignIcon(null, "lit.png", "off.png", 40),
                Check: new DesignIcon("c.png", Size: 500, Place: new DesignPlace(9999, -3)),
                Close: new DesignIcon(Place: new DesignPlace(9999, 9999))),
            Heading: new DesignHeading(9999, -4, 10),
            Actions: new DesignActions(700, 9999, 9999, true)).Tidied();

        Assert.Equal(
            new DesignIcons(
                Check: new DesignIcon("c.png", null, null, 64, new DesignPlace(696, 0)),
                Close: new DesignIcon(Place: new DesignPlace(736, 456))),
            tidy.Icons);
        Assert.Equal(new DesignHeading(680, 0, 80), tidy.Heading);
        Assert.Equal(new DesignActions(360, 450, 400, true), tidy.Actions);

        // A place is both numbers or it is none, as the page has it.
        Assert.Null(MenuDesign.Read("""{"icons": {"sound": {"picture": "a.png", "left": 5}}}""")!.Icons!.Sound!.Place);
        Assert.Equal(new DesignPlace(5, 6), MenuDesign.Read("""{"icons": {"sound": {"left": 5, "top": 6}}}""")!.Icons!.Sound!.Place);

        // Small buttons that say nothing are no design at all.
        Assert.Null(new MenuDesign(Icons: new DesignIcons(Sound: new DesignIcon(), Close: new DesignIcon(null, "lit.png"))).Tidied().OrNothingWhenPlain());
    }

    [Fact]
    public void What_the_small_buttons_wear_is_numbered_after_everything_else()
    {
        // So a design from before they wore anything numbers its files as it did.
        MenuDesign design = new(
            Border: "b.png",
            Pictures: [new DesignPicture("p.png", 0, 0, 10, 10)],
            Icons: new DesignIcons(Sound: new DesignIcon("s.png", "sl.png", "so.png"), Close: new DesignIcon("x.png")));

        Assert.Equal(["b.png", "p.png", "s.png", "sl.png", "so.png", "x.png"], design.Files);

        MenuDesign carried = design.AsADiscCarriesIt();

        Assert.Equal(new DesignIcon("design/3.png", "design/4.png", "design/5.png"), carried.Icons!.Sound);
        Assert.Equal(new DesignIcon("design/6.png"), carried.Icons.Close);
    }

    [Fact]
    public async Task A_disc_carries_what_its_small_buttons_wear_and_where_each_part_was_put()
    {
        string disc = await ADiscWith(
            new MenuDesign(
                Icons: new DesignIcons(
                    Sound: new DesignIcon(APicture("s.png", 1), APicture("sl.png", 2), APicture("so.png", 3), 36, new DesignPlace(100, 200)),
                    Close: new DesignIcon(APicture("x.png", 4))),
                Heading: new DesignHeading(30, 40, 300),
                Actions: new DesignActions(50, 400, 130, true)),
            noFrame: true);

        string menu = Path.Combine(disc, "AUTORUN");
        string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

        Assert.Equal(["1.png", "2.png", "3.png", "4.png"], Directory.GetFiles(Path.Combine(menu, "design")).Select(Path.GetFileName).Order());

        Assert.Contains(
            "icons: {sound: {picture: \"design/1.png\", pictureLit: \"design/2.png\", pictureOff: \"design/3.png\", size: 36, left: 100, top: 200}, "
            + "close: {picture: \"design/4.png\", pictureLit: \"\", pictureOff: \"\", size: 0}}",
            page,
            StringComparison.Ordinal);
        Assert.Contains("heading: {left: 30, top: 40, width: 300}", page, StringComparison.Ordinal);
        Assert.Contains("actions: {left: 50, top: 400, width: 130, row: true}", page, StringComparison.Ordinal);
        Assert.Contains("src=\"design.js\"", page, StringComparison.Ordinal);
        Assert.Equal(ThePixelsOf(Path.Combine(_folder, "x.png")), ThePixelsOf(Path.Combine(menu, "design", "4.png")));
    }

    // ------------------------------- a disc's pictures are written by this program

    private static readonly byte[] SomethingHidden = Encoding.ASCII.GetBytes("MZ-THIS-RODE-ALONG-AFTER-THE-PICTURE");

    [Fact]
    public async Task What_rode_along_after_a_pictures_end_does_not_reach_the_disc()
    {
        // A picture from somebody else's part, with something that is not
        // picture after its last byte. Every viewer shows it as the picture.
        string border = APicture("border.png", 11);
        File.WriteAllBytes(border, [.. File.ReadAllBytes(border), .. SomethingHidden]);
        int[] asGiven = ThePixelsOf(border);

        string disc = await ADiscWith(new MenuDesign(Border: border), noFrame: true);
        string onTheDisc = Path.Combine(disc, "AUTORUN", "design", "1.png");

        Assert.True(Holds(File.ReadAllBytes(border), SomethingHidden));
        Assert.False(Holds(File.ReadAllBytes(onTheDisc), SomethingHidden));
        Assert.Equal(asGiven, ThePixelsOf(onTheDisc));
    }

    [Fact]
    public async Task A_note_written_into_a_picture_does_not_reach_the_disc()
    {
        // A text chunk, which a PNG may carry any number of, put in before
        // the chunk that ends it. The length and the check are not right for
        // it to be read as text, only for it to be carried.
        string border = APicture("border.png", 11);
        byte[] given = File.ReadAllBytes(border);
        byte[] note = [0, 0, 0, (byte)(5 + SomethingHidden.Length), .. "tEXt"u8, .. "note\0"u8, .. SomethingHidden, 0, 0, 0, 0];

        File.WriteAllBytes(border, [.. given[..^12], .. note, .. given[^12..]]);

        string disc = await ADiscWith(new MenuDesign(Border: border), noFrame: true);
        string onTheDisc = Path.Combine(disc, "AUTORUN", "design", "1.png");

        Assert.True(File.Exists(onTheDisc));
        Assert.False(Holds(File.ReadAllBytes(onTheDisc), SomethingHidden));
    }

    [Fact]
    public async Task Pixels_that_are_half_clear_are_the_same_on_the_disc()
    {
        // A border's edge is made of them, and the window is cut by them.
        string border = APicture("border.png", 200);
        string disc = await ADiscWith(new MenuDesign(Border: border, Shaped: true), noFrame: true);

        using System.Drawing.Bitmap written = new(Path.Combine(disc, "AUTORUN", "design", "1.png"));

        Assert.Equal(System.Drawing.Color.FromArgb(0, 0, 0, 0).ToArgb() >>> 24, written.GetPixel(0, 0).ToArgb() >>> 24);
        Assert.Equal(System.Drawing.Color.FromArgb(128, 200, 100, 200).ToArgb(), written.GetPixel(1, 0).ToArgb());
        Assert.Equal(System.Drawing.Color.FromArgb(3, 255, 1, 77).ToArgb(), written.GetPixel(2, 0).ToArgb());
    }

    [Theory]
    [InlineData("not-a-picture.png")]
    [InlineData("not-a-picture.jpg")]
    public async Task A_file_that_is_no_picture_is_left_out_and_the_disc_is_still_made(string name)
    {
        // A program, or a page, with a picture's name.
        string fake = Path.Combine(_folder, name);
        File.WriteAllBytes(fake, [.. "MZ"u8, .. Enumerable.Repeat((byte)0x90, 300)]);

        string real = APicture("real.png", 5);
        string disc = await ADiscWith(
            new MenuDesign(Border: fake, Pictures: [new DesignPicture(real, 0, 0, 50, 50)]), noFrame: true);
        string design = Path.Combine(disc, "AUTORUN", "design");

        Assert.Equal(["2.png"], Directory.GetFiles(design).Select(Path.GetFileName));
        Assert.True(File.Exists(Path.Combine(disc, "AUTORUN", "menu.hta")));
    }

    [Fact]
    public async Task A_picture_many_times_the_menus_size_goes_on_made_to_fit()
    {
        string wide = APicture("wide.png", 5, HowBigAPictureMayBe.MostAPictureOfADesignMeasures + 1, 2);
        string asWideAsMayBe = APicture("as-wide-as-may-be.png", 5, HowBigAPictureMayBe.MostAPictureOfADesignMeasures, 2);

        string disc = await ADiscWith(
            new MenuDesign(Border: wide, Pictures: [new DesignPicture(asWideAsMayBe, 0, 0, 50, 50)]), noFrame: true);

        // Left out until 2.6.0. One that is just small enough is as it was.
        string design = Path.Combine(disc, "AUTORUN", "design");
        Assert.Equal(["1.png", "2.png"], Directory.GetFiles(design).Select(Path.GetFileName).Order(StringComparer.Ordinal));

        foreach (string each in new[] { "1.png", "2.png" })
        {
            using System.Drawing.Bitmap written = new(Path.Combine(design, each));
            Assert.Equal(HowBigAPictureMayBe.MostAPictureOfADesignMeasures, written.Width);
        }
    }

    [Theory]
    [InlineData("a.png", new byte[] { 0x89, 0x50, 0x4E, 0x47 })]
    [InlineData("a.jpg", new byte[] { 0xFF, 0xD8, 0xFF })]
    [InlineData("a.gif", new byte[] { 0x47, 0x49, 0x46, 0x38 })]
    [InlineData("a.bmp", new byte[] { 0x42, 0x4D })]
    public async Task A_picture_on_a_disc_is_the_kind_its_name_says(string name, byte[] beginsWith)
    {
        string disc = await ADiscWith(new MenuDesign(Border: APicture(name, 9)), noFrame: true);
        string written = Assert.Single(Directory.GetFiles(Path.Combine(disc, "AUTORUN", "design")));

        Assert.Equal(Path.GetExtension(name), Path.GetExtension(written));
        Assert.Equal(beginsWith, File.ReadAllBytes(written)[..beginsWith.Length]);
    }

    [Fact]
    public async Task A_picture_of_one_kind_under_anothers_name_is_written_as_what_its_name_says()
    {
        // A PNG called .jpg: what the disc carries is a JPEG, so the name
        // on the disc is never a lie about what is in the file.
        string png = APicture("really.png", 9);
        string called = Path.Combine(_folder, "called.jpg");
        File.Copy(png, called);

        string disc = await ADiscWith(new MenuDesign(Border: called), noFrame: true);

        Assert.Equal(new byte[] { 0xFF, 0xD8, 0xFF }, File.ReadAllBytes(Path.Combine(disc, "AUTORUN", "design", "1.jpg"))[..3]);
    }

    [Fact]
    public void A_preview_is_given_the_same_pictures_a_disc_would_be()
    {
        string border = APicture("border.png", 11);
        File.WriteAllBytes(border, [.. File.ReadAllBytes(border), .. SomethingHidden]);

        string menu = APreviewWith(new MenuDesign(Border: border), toArrange: false);

        // The preview is opened by the same engine a disc's menu is.
        Assert.Contains("design: {border: \"design/1.png\"", File.ReadAllText(Path.Combine(menu, "menu.hta")), StringComparison.Ordinal);
        Assert.False(Holds(File.ReadAllBytes(Path.Combine(menu, "design", "1.png")), SomethingHidden));
    }

    // ------------------------------------------- the page a preview is arranged in

    [Fact]
    public void A_preview_to_arrange_has_a_second_page_with_what_arranges()
    {
        string border = APicture("border.png", 11);
        string menu = APreviewWith(new MenuDesign(Border: border, Shaped: true), toArrange: true);

        string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));
        string arranged = File.ReadAllText(Path.Combine(menu, MenuWriter.ThePageThatArranges));

        // The menu itself is the menu a disc would have.
        Assert.Contains("design: {border: \"design/1.png\"", page, StringComparison.Ordinal);
        Assert.DoesNotContain("src=\"editor.js\"", page, StringComparison.Ordinal);
        Assert.Contains("caption=\"no\"", page, StringComparison.Ordinal);

        // The page it is arranged in is a tool's window: a frame to move and
        // close it by, the script that arranges, and every picture named
        // where it is on this machine, which is what the project keeps.
        Assert.Contains("<script language=\"JScript\" src=\"editor.js\"></script>", arranged, StringComparison.Ordinal);
        Assert.Contains("    arranging: true,", arranged, StringComparison.Ordinal);
        Assert.Contains("caption=\"yes\"", arranged, StringComparison.Ordinal);
        Assert.Contains("design: {border: " + JScript.Literal(border), arranged, StringComparison.Ordinal);
        Assert.DoesNotMatch(MenuWriter.PlaceholderPattern, arranged);

        Assert.Equal(MenuWriter.TheScriptThatArranges(), File.ReadAllText(Path.Combine(menu, "editor.js")));
        Assert.True(File.Exists(Path.Combine(menu, "shape.exe")));
    }

    [Fact]
    public void A_preview_to_arrange_can_be_shaped_before_any_design_asks()
    {
        // Somebody starts from the menu as it comes, chooses a border, asks
        // for its shape and presses Try it: what shapes has to be there already.
        string menu = APreviewWith(null, toArrange: true);

        Assert.True(File.Exists(Path.Combine(menu, "shape.exe")));
        Assert.Contains("    arranging: true,", File.ReadAllText(Path.Combine(menu, MenuWriter.ThePageThatArranges)), StringComparison.Ordinal);

        // And the menu that Try it opens has what draws a design, though the
        // project had none when the preview was written: it reads what was
        // arranged a moment ago from beside it.
        Assert.True(File.Exists(Path.Combine(menu, "design.js")));
        Assert.Contains("src=\"design.js\"", File.ReadAllText(Path.Combine(menu, "menu.hta")), StringComparison.Ordinal);
    }

    [Fact]
    public void An_ordinary_preview_has_no_second_page()
    {
        string menu = APreviewWith(null, toArrange: false);

        Assert.True(File.Exists(Path.Combine(menu, "menu.hta")));
        Assert.False(File.Exists(Path.Combine(menu, MenuWriter.ThePageThatArranges)));
        Assert.False(File.Exists(Path.Combine(menu, "editor.js")));
        Assert.False(File.Exists(Path.Combine(menu, "shape.exe")));
        Assert.False(File.Exists(Path.Combine(menu, "design.js")));
        Assert.DoesNotContain("src=\"design.js\"", File.ReadAllText(Path.Combine(menu, "menu.hta")), StringComparison.Ordinal);
    }

    [Fact]
    public void What_arranges_is_plain_ascii_like_the_menu_it_arranges()
    {
        // The same engine reads it, in whatever codepage the machine has.
        Assert.DoesNotContain(MenuWriter.TheScriptThatArranges(), character => character > 126);
        Assert.DoesNotContain(MenuWriter.TheScriptOfADesign(), character => character > 126);
    }

    // ------------------------------------- a background that moves, under a design

    // The owner, 6 December 2026: "what about animated backgrounds, is it
    // tested with this new menu builder?" It was not: every menu arranged
    // until then had a still picture behind it. That the stage then really
    // changes picture under a border, on a game's screen and after Esc, was
    // watched under the real mshta (the lab's job-moving.ps1 and
    // job-moving-game.ps1), not proved here.

    [Fact]
    public async Task A_disc_somebody_arranged_still_carries_a_background_that_moves()
    {
        string moving = AGifThatMoves();
        string border = APicture("border.png", 11), button = APicture("button.png", 22), logo = APicture("logo.jpg", 33);

        string disc = await ADiscWith(EverythingArranged(border, button, button, logo), noFrame: true, background: moving);
        string menu = Path.Combine(disc, "AUTORUN");
        string page = File.ReadAllText(Path.Combine(menu, "menu.hta")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Every picture of the background, and the still one to be drawn on at once.
        Assert.True(File.Exists(Path.Combine(menu, "background.png")));
        Assert.True(File.Exists(Path.Combine(menu, "background-001.jpg")));
        Assert.True(File.Exists(Path.Combine(menu, "background-002.jpg")));
        Assert.Contains("    backdropPictures: [\"background-001.jpg\", \"background-002.jpg\"],\n", page, StringComparison.Ordinal);
        Assert.Contains("    backdropTimes: [200, 300],\n", page, StringComparison.Ordinal);

        // And all of the design, beside them.
        Assert.True(File.Exists(Path.Combine(menu, "design", "1.png")));
        Assert.True(File.Exists(Path.Combine(menu, "design.js")));
        Assert.Contains("    design: {border: \"design/1.png\", shaped: true,", page, StringComparison.Ordinal);
        Assert.Contains("<script language=\"JScript\" src=\"design.js\"></script>", page, StringComparison.Ordinal);

        // No picture of the one is taken for a picture of the other.
        Assert.Equal(2, Directory.GetFiles(menu, "background-*.jpg").Length);
        Assert.DoesNotContain(Directory.GetFiles(Path.Combine(menu, "design")), file => Path.GetFileName(file).StartsWith("background", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_page_a_menu_is_arranged_in_moves_as_the_menu_will()
    {
        string moving = AGifThatMoves();
        string border = APicture("border.png", 11);
        string menu = APreviewWith(new MenuDesign(Border: border, Shaped: true), toArrange: true, background: moving);

        Assert.True(File.Exists(Path.Combine(menu, "background-002.jpg")));

        foreach (string name in new[] { "menu.hta", MenuWriter.ThePageThatArranges })
        {
            string page = File.ReadAllText(Path.Combine(menu, name)).Replace("\r\n", "\n", StringComparison.Ordinal);
            string start = page[page.IndexOf("function start()", StringComparison.Ordinal)..];

            Assert.Contains("    backdropPictures: [\"background-001.jpg\", \"background-002.jpg\"],\n", page, StringComparison.Ordinal);
            Assert.Contains("startTheBackground();", start[..start.IndexOf("\n}\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Nothing_of_a_design_changes_what_the_stage_wears()
    {
        // A background moves by the stage wearing one picture after another.
        // A design that dressed the stage as well, in a rule or by hand,
        // would cover the picture or stop it, on that disc only.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Single(
            TheLinesThatAreNotComments(page),
            line => line.Text.Contains("getElementById(\"stage\").style.background", StringComparison.Ordinal));

        foreach (string script in new[] { MenuWriter.TheScriptOfADesign(), MenuWriter.TheScriptThatArranges() })
        {
            Assert.DoesNotContain(
                TheLinesThatAreNotComments(script),
                line => System.Text.RegularExpressions.Regex.IsMatch(line.Text, @"#stage|stage""?\)?\.style\.(background|cssText)|backdrop"));
        }

        // And the rules a design writes into the page say nothing of it,
        // with every part of a design that writes any.
        string rules = Ask(
            "(function () { var d = theDesignOf({ design: { border: 'b.png', headingAlign: 'center',"
            + " panel: { left: 100, top: 50, width: 300, height: 200, colour: '#102030', opacity: 40 },"
            + " buttons: { height: 44, gap: 6, picture: 'p.png', pictureLit: 'l.png' },"
            + " icons: { sound: { picture: 's.png', pictureLit: 't.png', pictureOff: 'o.png', size: 32 } },"
            + " exit: { left: 600, top: 430, width: 110 }, actions: { left: 20, top: 400, width: 120, row: true } } }, true);"
            + " return theRulesTheButtonsWear(d) + theRulesTheIconsWear(d) + theRulesOfWhatSitsApart(d, { left: 500, top: 10 }); }()).replace(/\\n/g, ' | ')");

        Assert.Contains("p.png", rules, StringComparison.Ordinal);
        Assert.Contains("s.png", rules, StringComparison.Ordinal);
        Assert.Contains("#gameExit", rules, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"#stage|\bbody\b|\bhtml\b", rules);
    }

    // ------------------------------------------- a design is kept to its own file

    /// <summary>Every function design.js declares.</summary>
    private static string[] WhatADesignsScriptDeclares() =>
        [.. System.Text.RegularExpressions.Regex.Matches(MenuWriter.TheScriptOfADesign(), @"(?m)^function (\w+)\(").Select(found => found.Groups[1].Value)];

    private static IEnumerable<(int Line, string Text)> TheLinesThatAreNotComments(string script) =>
        script.Split('\n').Select((text, at) => (at, text.TrimEnd('\r'))).Where(line => !line.Item2.TrimStart().StartsWith("//", StringComparison.Ordinal));

    [Fact]
    public void The_menus_own_script_asks_a_design_for_one_thing_and_only_when_there_is_one()
    {
        // menu.js is on every disc, design.js only on a disc somebody
        // arranged. Anything else of design.js called from menu.js is a
        // script error on every disc nobody arranged, which is nearly all.
        string[] declared = WhatADesignsScriptDeclares();
        Assert.Contains("wearTheDesign", declared);

        var asked = TheLinesThatAreNotComments(MenuWriter.MenuScript())
            .Where(line => declared.Any(name => System.Text.RegularExpressions.Regex.IsMatch(line.Text, @"\b" + name + @"\(")))
            .ToList();

        (int at, string text) = Assert.Single(asked);
        Assert.Contains("whereADesignPutsACornerButton(", text, StringComparison.Ordinal);

        string[] lines = MenuWriter.MenuScript().Split('\n');
        Assert.Contains("if (design && design.corner)", lines[at - 1], StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_asks_a_design_for_nothing_unless_its_script_was_read()
    {
        // The same for the page. Each line of it that calls into design.js
        // says DESIGNED itself or stands just inside an if that does.
        string[] declared = WhatADesignsScriptDeclares();
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        string[] lines = page.Split('\n');

        var asked = TheLinesThatAreNotComments(page)
            .Where(line => declared.Any(name => System.Text.RegularExpressions.Regex.IsMatch(line.Text, @"\b" + name + @"\(")))
            .ToList();

        Assert.NotEmpty(asked);

        foreach ((int at, string text) in asked)
        {
            bool guarded = Enumerable.Range(Math.Max(0, at - 2), Math.Min(3, at + 1)).Any(near => lines[near].Contains("DESIGNED", StringComparison.Ordinal));

            Assert.True(guarded, $"line {at + 1} of the page calls into design.js with nothing saying DESIGNED: {text.Trim()}");
        }
    }

    [Fact]
    public void A_page_with_no_design_runs_without_the_designs_script()
    {
        // What the page works out before anything is drawn, run under cscript
        // with menu.js alone, as on a disc nobody arranged.
        string job = Path.Combine(_folder, "plain.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n"
                + "    var DISC = { look: {} }; var ARRANGING = false;\n"
                + "    var DESIGNED = typeof wearTheDesign === \"function\";\n"
                + "    var DESIGN = DESIGNED ? theDesignOf(DISC, true) : null;\n"
                + "    var SHAPED = DESIGNED && !ARRANGING && theWindowTakesTheBordersShape(DESIGN, DISC.look);\n"
                + "    var at = whereACornerButtonGoes(DISC.look, 0, 2, DESIGN);\n"
                + "    WScript.Echo(DESIGNED + \" \" + DESIGN + \" \" + SHAPED + \" \" + (typeof at.left));\n"
                + "  </script>\n</job>\n",
            new UTF8Encoding(false));

        ProcessStartInfo how = new() { FileName = "cscript.exe", WorkingDirectory = _folder, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(job);

        using Process? running = Process.Start(how);
        Assert.NotNull(running);

        string output = WaitingForAScript.WhatItSaid(running, 30_000);

        Assert.True(running.ExitCode == 0, output);
        Assert.Equal("false null false number", output.Trim());
    }

    // ------------------------------------------------------ the page's rules

    [Fact]
    public void The_page_tidies_a_design_again_and_takes_no_file_from_a_drive_on_a_disc()
    {
        string wild = @"{ design: { border: 'design/1.png', video: 'C:/x.mp4', shaped: true, "
            + @"panel: { left: -50, top: 900, width: 10, height: 9999, colour: 'red', opacity: 400 }, "
            + @"pictures: [{ file: 'C:/x.png', left: 1, top: 2, width: 3, height: 4 }, { file: 'design/2.png', left: 700, top: 2, width: 300, height: 40 }] } }";

        Assert.Equal("null", Ask("shown(theDesignOf({}, false))"));

        Assert.Equal(
            "{border:design/1.png,video:,shaped:true,panel:{left:0,top:0,width:150,height:480,colour:#060E11,opacity:100},"
            + "headingAlign:left,headingSize:0,words:null,buttons:null,corner:null,windowButtons:null,icons:null,heading:null,actions:null,exit:null,list:null,"
            + "pictures:[{left:610,top:2,width:300,height:40,file:design/2.png}],rounded:0,fade:false,opensAt:0,scanlines:0,bar:null,progress:null,lineIn:panel}",
            Ask("shown(theDesignOf(" + wild + ", false))"));

        // The same file is taken while arranging, where pictures are still
        // where somebody keeps them.
        Assert.Contains("file:C:/x.png", Ask("shown(theDesignOf(" + wild + ", true))"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_panel_sits_where_the_design_put_it_and_otherwise_where_it_always_did()
    {
        const string Look = "{ listOn: 'right', frame: 'none', buttonWidth: 196 }";

        Assert.Equal("{left:520,top:0,width:240,height:480}", Ask("shown(whereThePanelSits(null, " + Look + ", 240))"));
        Assert.Equal("{left:0,top:0,width:240,height:480}", Ask("shown(whereThePanelSits(null, { listOn: 'left' }, 240))"));

        Assert.Equal(
            "{left:100,top:50,width:300,height:200}",
            Ask("shown(whereThePanelSits({ panel: { left: 100, top: 50, width: 300, height: 200 } }, " + Look + ", 240))"));

        Assert.Equal("196 9 3", Ask("howWideAButtonIsIn(240) + ' ' + theGapUnderAButton(null) + ' ' + theGapUnderAButton({ buttons: { gap: 3 } })"));
    }

    [Fact]
    public void The_small_buttons_run_from_where_the_first_was_put()
    {
        Assert.Equal("{left:112,top:420}", Ask("shown(whereADesignPutsACornerButton({ corner: { left: 40, top: 420, column: false } }, 2, 3))"));
        Assert.Equal("{left:40,top:372}", Ask("shown(whereADesignPutsACornerButton({ corner: { left: 40, top: 300, column: true } }, 2, 3))"));
    }

    [Fact]
    public void Only_a_window_with_no_frame_and_a_border_takes_a_shape()
    {
        Assert.Equal(
            "true false false false",
            Ask("[theWindowTakesTheBordersShape({ border: 'b.png', shaped: true }, { frame: 'none' }), "
                + "theWindowTakesTheBordersShape({ border: 'b.png', shaped: true }, { frame: 'thin' }), "
                + "theWindowTakesTheBordersShape({ border: '', shaped: true }, { frame: 'none' }), "
                + "theWindowTakesTheBordersShape(null, { frame: 'none' })].join(' ')"));
    }

    // --------------------------------------------------- the rules of arranging

    [Fact]
    public void A_part_dragged_is_pulled_to_the_edges_and_the_middle_and_never_leaves_the_stage()
    {
        const string Box = "{ left: 100, top: 100, width: 240, height: 200 }";

        // 257 is three from the middle and 3 is three from the top: both pulled.
        Assert.Equal(
            "{left:260,top:0,width:240,height:200,across:380,down:0}",
            Ask("shown(aBoxMoved(" + Box + ", 157, -97, true))"));

        // With Alt held it goes exactly where it was put.
        Assert.Equal(
            "{left:257,top:3,width:240,height:200,across:null,down:null}",
            Ask("shown(aBoxMoved(" + Box + ", 157, -97, false))"));

        Assert.Equal(
            "{left:520,top:280,width:240,height:200,across:null,down:null}",
            Ask("shown(aBoxMoved(" + Box + ", 5000, 5000, true))"));
    }

    [Fact]
    public void A_part_stretched_keeps_its_far_edge_and_its_least_size()
    {
        const string Box = "{ left: 100, top: 100, width: 200, height: 100 }";

        // A picture by its corner keeps its shape.
        Assert.Equal("{left:100,top:100,width:220,height:110}", Ask("shown(aBoxStretched(" + Box + ", 'se', 50, 10, 8, 8, true))"));

        // The left edge pulled past the least width stops, and the right edge has not moved.
        Assert.Equal("150 300", Ask("(function () { var b = aBoxStretched(" + Box + ", 'w', 500, 0, 150, 8, false); return b.left + ' ' + (b.left + b.width); }())"));

        // The top edge pulled off the stage stops at the top.
        Assert.Equal("{left:100,top:0,width:200,height:200}", Ask("shown(aBoxStretched(" + Box + ", 'n', 0, -500, 8, 8, false))"));
    }

    // ------------------------------------------------ lining up with other parts

    /// <summary>A panel as a design draws one, for a part to be lined up with.</summary>
    private const string APanel = "{ left: 470, top: 60, width: 250, height: 380 }";

    /// <summary>Where a box of 120 by 40 at 100, 100 lands, and the lines that pulled it.</summary>
    private string Moved(int dx, int dy, string snapping, string others) =>
        Ask("(function () { var b = aBoxMoved({ left: 100, top: 100, width: 120, height: 40 }, " + dx + ", " + dy + ", " + snapping + ", " + others
            + "); return [b.left, b.top, b.across === null ? '-' : b.across, b.down === null ? '-' : b.down].join(' '); }())");

    /// <summary>Every line a box shares, one after another, as words.</summary>
    private string Lines(string box, string others, string sides = "undefined") =>
        Ask("(function () { var l = whatLinesUp(" + box + ", " + others + ", " + sides + "), out = [], i; for (i = 0; i < l.length; i++) { "
            + "out.push((l[i].across !== undefined ? 'across ' + l[i].across : 'down ' + l[i].down) + ' from ' + l[i].from + ' to ' + l[i].to "
            + "+ (l[i].stage ? ' stage' : '') + (l[i].parts.length ? ' parts ' + l[i].parts.join('+') : '')); } return out.join('; '); }())");

    [Fact]
    public void A_part_dragged_is_pulled_onto_the_edges_and_the_middle_of_another_part()
    {
        // The owner, 7 December 2026: "when people move parts around is there
        // a change color indication like it's aligned with something else".
        // There was a pull to the stage's own lines and none to any other
        // part's, so nothing could be lined up with the panel by hand.
        const string Panel = "[" + APanel + "]";

        // Its left edge four short of the panel's left edge.
        Assert.Equal("470 100 470 -", Moved(366, 0, "true", Panel));

        // Its right edge three short of the panel's left edge: side by side.
        Assert.Equal("350 100 470 -", Moved(247, 0, "true", Panel));

        // Its middle two short of the panel's middle, 595.
        Assert.Equal("535 100 595 -", Moved(433, 0, "true", Panel));

        // Its top three under the panel's top, and its foot four over the panel's foot.
        Assert.Equal("200 60 - 60", Moved(100, -37, "true", Panel));
        Assert.Equal("200 400 - 440", Moved(100, 296, "true", Panel));

        // The other way round: its left edge three past another part's right
        // edge, and its top three under that part's foot. Put against it.
        const string Small = "[{ left: 200, top: 300, width: 100, height: 50 }]";

        Assert.Equal("300 100 300 -", Moved(203, 0, "true", Small));
        Assert.Equal("100 350 - 350", Moved(0, 253, "true", Small));

        // A middle near somebody's edge is pulled nowhere: its middle is at
        // 468 and the panel's left edge at 470, and it stays.
        Assert.Equal("408 100 - -", Moved(308, 0, "true", Panel));

        // Seven away is too far.
        Assert.Equal("463 100 - -", Moved(363, 0, "true", Panel));

        // And so is six and a half, which a middle can be from a middle:
        // this part is 201 wide, its middle at 400 and a half. Five and a
        // half pulls.
        const string Odd = "[{ left: 300, top: 300, width: 201, height: 50 }]";

        Assert.Equal("334 100 - -", Moved(234, 0, "true", Odd));
        Assert.Equal("341 100 400.5 -", Moved(235, 0, "true", Odd));

        // With Alt held it goes exactly where it was put, whatever is near.
        Assert.Equal("466 100 - -", Moved(366, 0, "false", Panel));

        // And with nobody else there the stage's lines still pull, as before.
        Assert.Equal("320 100 380 -", Moved(223, 0, "true", "[]"));
        Assert.Equal("320 100 380 -", Moved(223, 0, "true", "undefined"));
    }

    [Fact]
    public void Of_two_lines_within_reach_the_nearer_pulls_and_the_stage_wins_a_tie()
    {
        // A part whose left edge is at 384, four from the middle of the stage.
        const string Near = "[{ left: 384, top: 300, width: 100, height: 100 }]";

        Assert.Equal("380 100 380 -", Moved(281, 0, "true", Near));   // one from the stage's, three from the part's
        Assert.Equal("384 100 384 -", Moved(283, 0, "true", Near));   // three from the stage's, one from the part's
        Assert.Equal("380 100 380 -", Moved(282, 0, "true", Near));   // two from each

        // A pull that would take it off the stage does not: the stage's edge is kept first.
        Assert.Equal("640 100 755 -", Moved(651, 0, "true", "[{ left: 755, top: 300, width: 5, height: 100 }]"));
    }

    [Fact]
    public void An_edge_being_stretched_is_pulled_onto_the_edges_of_other_parts_and_the_stage_s_middle()
    {
        const string Box = "{ left: 100, top: 100, width: 200, height: 100 }";

        // The right edge three short of the panel's left edge.
        Assert.Equal("{left:100,top:100,width:370,height:100}", Ask("shown(aBoxStretched(" + Box + ", 'e', 167, 0, 8, 8, false, [" + APanel + "]))"));

        // The left edge three past another part's right edge, and the right edge has not moved.
        Assert.Equal("{left:80,top:100,width:220,height:100}",
            Ask("shown(aBoxStretched(" + Box + ", 'w', -17, 0, 8, 8, false, [{ left: 20, top: 0, width: 60, height: 50 }]))"));

        // The foot three short of the middle of the stage, with nobody else there.
        Assert.Equal("{left:100,top:100,width:200,height:140}", Ask("shown(aBoxStretched(" + Box + ", 's', 0, 37, 8, 8, false, []))"));

        // Not told who else is there, which is Alt held: nothing pulls.
        Assert.Equal("{left:100,top:100,width:200,height:137}", Ask("shown(aBoxStretched(" + Box + ", 's', 0, 37, 8, 8, false))"));
        Assert.Equal("{left:100,top:100,width:367,height:100}", Ask("shown(aBoxStretched(" + Box + ", 'e', 167, 0, 8, 8, false, null))"));

        // Never onto somebody's middle: this one's is at 470.
        Assert.Equal("{left:100,top:100,width:367,height:100}",
            Ask("shown(aBoxStretched(" + Box + ", 'e', 167, 0, 8, 8, false, [{ left: 400, top: 0, width: 140, height: 50 }]))"));

        // A picture by its corner keeps its shape and is pulled to nothing:
        // a part's top three under its foot would have made it 226 by 113.
        const string Under = "[{ left: 0, top: 213, width: 50, height: 50 }]";
        Assert.Equal("{left:100,top:100,width:220,height:110}", Ask("shown(aBoxStretched(" + Box + ", 'se', 167, 10, 8, 8, true, " + Under + "))"));

        // With Shift it does not keep its shape, and the pull is back.
        Assert.Equal("{left:100,top:100,width:367,height:113}", Ask("shown(aBoxStretched(" + Box + ", 'se', 167, 10, 8, 8, false, " + Under + "))"));

        // By one side a picture never kept its shape, so the pull is there.
        Assert.Equal("{left:100,top:100,width:200,height:113}", Ask("shown(aBoxStretched(" + Box + ", 's', 0, 10, 8, 8, true, " + Under + "))"));
    }

    [Fact]
    public void What_a_box_is_lined_up_with_is_every_line_it_shares()
    {
        const string Panel = "[" + APanel + "]";

        // Left edge on the panel's left edge: one line, from the top of the
        // higher of the two to the foot of the lower.
        Assert.Equal("across 470 from 60 to 440 parts 0", Lines("{ left: 470, top: 100, width: 120, height: 40 }", Panel));

        // Exactly over another of its own size: its two edges and its middle, both ways.
        Assert.Equal(
            "across 100 from 100 to 200 parts 0; across 200 from 100 to 200 parts 0; across 300 from 100 to 200 parts 0; "
                + "down 100 from 100 to 300 parts 0; down 150 from 100 to 300 parts 0; down 200 from 100 to 300 parts 0",
            Lines("{ left: 100, top: 100, width: 200, height: 100 }", "[{ left: 100, top: 100, width: 200, height: 100 }]"));

        // The stage's own lines run from edge to edge.
        Assert.Equal("across 380 from 0 to 480 stage; down 0 from 0 to 760 stage", Lines("{ left: 260, top: 0, width: 240, height: 200 }", "[]"));
        Assert.Equal("across 380 from 0 to 480 stage; down 0 from 0 to 760 stage", Lines("{ left: 260, top: 0, width: 240, height: 200 }", "undefined"));

        // A line the stage and a part both have is one line.
        Assert.Equal("across 380 from 0 to 480 stage parts 0",
            Lines("{ left: 380, top: 100, width: 100, height: 50 }", "[{ left: 380, top: 300, width: 80, height: 40 }]"));

        // And one two parts have reaches both, and names both.
        Assert.Equal("across 470 from 60 to 470 parts 0+1",
            Lines("{ left: 470, top: 100, width: 120, height: 40 }", "[" + APanel + ", { left: 470, top: 450, width: 60, height: 20 }]"));

        // A part of no height at all, a heading with no words in it, has its
        // top and its foot on one line, and is named on that line once.
        Assert.Equal("down 50 from 100 to 380 parts 0",
            Lines("{ left: 100, top: 50, width: 100, height: 40 }", "[{ left: 300, top: 50, width: 80, height: 0 }]"));

        // Half a pixel is the same line: 121 wide, its middle is at 595 and a
        // half, and the panel's at 595. A whole pixel is not.
        Assert.Equal("across 595 from 60 to 440 parts 0", Lines("{ left: 535, top: 100, width: 121, height: 40 }", Panel));
        Assert.Equal("", Lines("{ left: 535, top: 100, width: 122, height: 40 }", Panel));

        // A middle on somebody's edge is no line, and nothing near is no line.
        Assert.Equal("", Lines("{ left: 410, top: 100, width: 120, height: 40 }", Panel));
        Assert.Equal("", Lines("{ left: 100, top: 100, width: 120, height: 40 }", Panel));
    }

    [Fact]
    public void A_box_being_stretched_is_asked_only_about_the_edges_being_pulled()
    {
        // Its right edge is on the panel's left edge and its left edge on
        // another part's. Stretched by the right, the left has not moved and
        // is not news.
        const string Others = "[" + APanel + ", { left: 100, top: 300, width: 50, height: 50 }]";
        const string Box = "{ left: 100, top: 100, width: 370, height: 100 }";

        // Moved, it is also halfway between the top of the window and the
        // part under it, 100 each way, and the two gaps are shown.
        Assert.Equal(
            "across 100 from 100 to 350 parts 1; across 470 from 60 to 440 parts 0; across 285 from 0 to 100; across 285 from 200 to 300 parts 1",
            Lines(Box, Others));
        Assert.Equal("across 470 from 60 to 440 parts 0", Lines(Box, Others, "theSidesAHandleMoves('e')"));
        Assert.Equal("across 100 from 100 to 350 parts 1", Lines(Box, Others, "theSidesAHandleMoves('w')"));
        Assert.Equal("", Lines(Box, Others, "theSidesAHandleMoves('n')"));

        Assert.Equal("{left:false,right:true,top:false,bottom:true}", Ask("shown(theSidesAHandleMoves('se'))"));
        Assert.Equal("{left:true,right:false,top:true,bottom:false}", Ask("shown(theSidesAHandleMoves('nw'))"));

        // A middle is never asked about when stretching: this box's is on the stage's.
        Assert.Equal("", Lines("{ left: 280, top: 100, width: 200, height: 100 }", "[]", "theSidesAHandleMoves('e')"));
        Assert.Equal("across 380 from 0 to 480 stage", Lines("{ left: 280, top: 100, width: 200, height: 100 }", "[]"));

        // Down the stage as well as across it: this one's middle is level
        // with the other part's, 120 down, and no edge of it is on anything.
        const string Level = "[{ left: 300, top: 90, width: 50, height: 60 }]";

        Assert.Equal("", Lines("{ left: 100, top: 100, width: 100, height: 40 }", Level, "theSidesAHandleMoves('s')"));
        Assert.Equal("", Lines("{ left: 100, top: 100, width: 100, height: 40 }", Level, "theSidesAHandleMoves('ne')"));
        // Moved, it is also halfway between the window's left edge and the
        // other part, 100 each way.
        Assert.Equal(
            "down 120 from 100 to 350 parts 0; down 120 from 0 to 100; down 120 from 200 to 300 parts 0",
            Lines("{ left: 100, top: 100, width: 100, height: 40 }", Level));
    }

    // ------------------------------------------- halfway between two things

    // Two parts side by side, 200 apart, and a third between them.
    private const string SideBySide = "[{ left: 100, top: 100, width: 100, height: 50 }, { left: 400, top: 100, width: 100, height: 50 }]";

    [Fact]
    public void A_part_halfway_between_two_side_by_side_is_shown_both_gaps()
    {
        // xniwo, discwright#98, 20 December 2026: "More alignment lines eg
        // vertical to show when centering between any two horizontal
        // objects, and horizontal alignment lines for when between vertical
        // objects."
        Assert.Equal(
            "down 120 from 200 to 250 parts 0; down 120 from 350 to 400 parts 1",
            Lines("{ left: 250, top: 105, width: 100, height: 30 }", SideBySide));
    }

    [Fact]
    public void A_part_halfway_between_one_above_and_one_below_is_shown_both_gaps()
    {
        Assert.Equal(
            "across 140 from 100 to 160 parts 0; across 140 from 200 to 260 parts 1",
            Lines("{ left: 110, top: 160, width: 60, height: 40 }",
                "[{ left: 100, top: 50, width: 100, height: 50 }, { left: 100, top: 260, width: 100, height: 50 }]"));
    }

    [Fact]
    public void Between_a_part_and_the_edge_of_the_window_counts_as_well()
    {
        // "This could also apply for an object and the edge of the screen."
        // The window is 760 across: 60 from the part, 60 from its edge.
        Assert.Equal(
            "down 120 from 500 to 560; down 120 from 700 to 760",
            Lines("{ left: 560, top: 105, width: 140, height: 30 }", "[{ left: 400, top: 100, width: 100, height: 50 }]").Replace(" parts 0", "", StringComparison.Ordinal));
        Assert.Equal(
            "down 120 from 500 to 560 parts 0; down 120 from 700 to 760",
            Lines("{ left: 560, top: 105, width: 140, height: 30 }", "[{ left: 400, top: 100, width: 100, height: 50 }]"));
    }

    [Theory]
    [InlineData(250, 400, "down 120 from 200 to 250 parts 0; down 120 from 350 to 400 parts 1")]
    [InlineData(251, 400, "")]
    [InlineData(249, 400, "")]
    [InlineData(250, 401, "down 120 from 200 to 250 parts 0; down 120 from 350 to 401 parts 1")]
    [InlineData(251, 401, "down 120 from 200 to 251 parts 0; down 120 from 351 to 401 parts 1")]
    [InlineData(252, 401, "")]
    public void Halfway_is_exact_and_between_two_pixels_either_of_them_is(int left, int second, string lines)
    {
        // With 201 between them, halfway is at 250 and a half, and a part
        // pulled there lands on a whole pixel, one gap a pixel wider.
        Assert.Equal(
            lines,
            Lines("{ left: " + left + ", top: 105, width: 100, height: 30 }",
                "[{ left: 100, top: 100, width: 100, height: 50 }, { left: " + second + ", top: 100, width: 100, height: 50 }]"));
    }

    [Fact]
    public void Only_what_is_beside_it_counts_not_what_is_above_or_below()
    {
        // The two are side by side with each other, but above the part.
        Assert.Equal("", Lines("{ left: 250, top: 300, width: 100, height: 30 }", SideBySide));
    }

    [Fact]
    public void The_nearest_on_each_side_is_the_one_measured()
    {
        // A third part nearer on the left: the gaps are 20 and 50, not halfway.
        Assert.Equal(
            "",
            Lines("{ left: 250, top: 105, width: 100, height: 30 }",
                "[{ left: 100, top: 100, width: 100, height: 50 }, { left: 400, top: 100, width: 100, height: 50 }, { left: 210, top: 110, width: 20, height: 10 }]"));
    }

    [Theory]
    [InlineData(-6, 250)]
    [InlineData(5, 250)]
    [InlineData(-7, 243)]
    [InlineData(8, 258)]
    public void A_part_dragged_near_halfway_is_pulled_there(int dx, int left)
    {
        // Moved from 250 by dx, then pulled within six, as the edges are.
        // The heights keep every edge and middle apart, so nothing else pulls.
        Assert.Equal(
            left.ToString(CultureInfo.InvariantCulture),
            Ask("String(aBoxMoved({ left: 250, top: 105, width: 100, height: 30 }, " + dx + ", 0, true, " + SideBySide + ", 0).left)"));
    }

    [Fact]
    public void An_edge_in_reach_pulls_before_halfway_does()
    {
        // Moved to 205 its left edge is five from the first part's right
        // edge, and halfway (250) is out of reach anyway; moved to 246 both
        // halfway and nothing else: halfway. A part edge at 248 wins over it.
        Assert.Equal("200", Ask("String(aBoxMoved({ left: 250, top: 105, width: 100, height: 30 }, -45, 0, true, " + SideBySide + ", 0).left)"));
        Assert.Equal(
            "248",
            Ask("String(aBoxMoved({ left: 250, top: 105, width: 100, height: 30 }, -4, 0, true, "
                + "[{ left: 100, top: 100, width: 100, height: 50 }, { left: 400, top: 100, width: 100, height: 50 }, { left: 248, top: 300, width: 10, height: 10 }], 0).left)"));
    }

    [Fact]
    public void Not_pulled_halfway_between_the_windows_own_edges_which_is_its_middle()
    {
        Assert.Equal(
            "{ start: 327, line: null }",
            Ask("(function (p) { return '{ start: ' + p.start + ', line: ' + p.line + ' }'; }(aSideCentredBetween(327, 100, 100, 30, 760, [], true)))"));
    }

    [Fact]
    public void The_words_under_the_menu_say_what_it_is_halfway_between()
    {
        Assert.Equal(
            "the middle of the space between the list and the edge of the window",
            Ask("edWhatItIsLinedUpWith(whatLinesUp({ left: 560, top: 105, width: 140, height: 30 }, [{ left: 400, top: 100, width: 100, height: 50 }]), "
                + "[{ name: 'list', box: { left: 400, top: 100, width: 100, height: 50 } }])"));
        Assert.Equal(
            "the middle of the space between the heading and the list",
            Ask("edWhatItIsLinedUpWith(whatLinesUp({ left: 250, top: 105, width: 100, height: 30 }, " + SideBySide + "), "
                + "[{ name: 'heading', box: {} }, { name: 'list', box: {} }])"));
    }

    /// <summary>The page's own drawing of what lines up, run against a page that is two things with a name each.</summary>
    private string Drawn(string lines, string others) =>
        Ask("(function () { var page = {}; document = { getElementById: function (id) { if (!page[id]) { page[id] = { innerHTML: 'as it was', className: 'as it was' }; } return page[id]; } }; "
            + "edDrawLines(" + lines + ", " + others + "); return (page.edGuides.innerHTML || 'nothing') + ' | ' + (page.edChosen.className || 'as it comes'); }())");

    [Fact]
    public void The_page_draws_each_line_shared_boxes_the_part_it_is_shared_with_and_turns_the_chosen_box_their_colour()
    {
        const string Others = "[{ name: 'panel', box: " + APanel + " }]";

        // The line, then a box round the panel, and the dashed box of the
        // part in hand told to take the lines' colour.
        Assert.Equal(
            "<div class=\"edLine\" style=\"left: 470px; top: 60px; width: 1px; height: 380px;\"></div>"
                + "<div class=\"edWith\" style=\"left: 470px; top: 60px; width: 250px; height: 380px;\"></div> | edLinedUp",
            Drawn("[{ across: 470, from: 60, to: 440, stage: false, parts: [0] }]", Others));

        // A part that shares two lines is boxed once.
        Assert.Equal(
            "<div class=\"edLine\" style=\"left: 470px; top: 60px; width: 1px; height: 380px;\"></div>"
                + "<div class=\"edWith\" style=\"left: 470px; top: 60px; width: 250px; height: 380px;\"></div>"
                + "<div class=\"edLine\" style=\"left: 470px; top: 60px; width: 250px; height: 1px;\"></div> | edLinedUp",
            Drawn("[{ across: 470, from: 60, to: 440, stage: false, parts: [0] }, { down: 60, from: 470, to: 720, stage: false, parts: [0] }]", Others));

        // The stage's far edges are drawn on its last pixel, and a middle between two pixels on the first of them.
        Assert.Equal(
            "<div class=\"edLine\" style=\"left: 759px; top: 0px; width: 1px; height: 480px;\"></div>"
                + "<div class=\"edLine\" style=\"left: 0px; top: 479px; width: 760px; height: 1px;\"></div>"
                + "<div class=\"edLine\" style=\"left: 595px; top: 0px; width: 1px; height: 40px;\"></div> | edLinedUp",
            Drawn("[{ across: 760, from: 0, to: 480, stage: true, parts: [] }, { down: 480, from: 0, to: 760, stage: true, parts: [] }, "
                + "{ across: 595.5, from: 0, to: 40, stage: false, parts: [] }]", "[]"));

        // Nothing shared takes it all away, and the chosen box is its own colour again.
        Assert.Equal("nothing | as it comes", Drawn("[]", "[]"));
        Assert.Equal("nothing | as it comes", Drawn("null", "null"));
        Assert.Equal("nothing | as it comes", Drawn("undefined", "undefined"));
    }

    [Fact]
    public void The_page_says_in_words_what_the_part_in_hand_is_lined_up_with()
    {
        const string Others = "[{ name: 'panel', box: " + APanel + " }, { name: 'heading', box: " + APanel + " }, { name: 'picture0', box: " + APanel + " }, "
            + "{ name: 'list', box: " + APanel + " }, { name: 'icon.sound', box: " + APanel + " }, { name: 'actions', box: " + APanel + " }, "
            + "{ name: 'exit', box: " + APanel + " }, { name: 'corner', box: " + APanel + " }, { name: 'windowButtons', box: " + APanel + " }]";

        // Parts first, each once however many lines it shares, then the stage.
        Assert.Equal(
            "the panel, the heading, the middle of the window",
            Ask("edWhatItIsLinedUpWith([{ across: 380, from: 0, to: 480, stage: true, parts: [0] }, { down: 60, from: 0, to: 9, stage: false, parts: [1, 0] }], " + Others + ")"));

        Assert.Equal(
            "a picture, the list, the small button Sound, the edge of the window",
            Ask("edWhatItIsLinedUpWith([{ across: 760, from: 0, to: 480, stage: true, parts: [2, 3] }, { down: 0, from: 0, to: 760, stage: true, parts: [4] }], " + Others + ")"));

        Assert.Equal(
            "the edge of the window, the middle of the window",
            Ask("edWhatItIsLinedUpWith([{ across: 0, from: 0, to: 480, stage: true, parts: [] }, { down: 240, from: 0, to: 760, stage: true, parts: [] }, "
                + "{ down: 480, from: 0, to: 760, stage: true, parts: [] }], [])"));

        // The buttons under the list are not named by what they say, which
        // is three names with commas between them.
        Assert.Equal(
            "the buttons under the list, Exit, the small buttons, Close and Minimise",
            Ask("edWhatItIsLinedUpWith([{ across: 100, from: 0, to: 9, stage: false, parts: [5, 6, 7, 8] }], " + Others + ")"));

        Assert.Equal("", Ask("edWhatItIsLinedUpWith([], [])"));
        Assert.Equal("", Ask("edWhatItIsLinedUpWith(null, null)"));
        Assert.Equal("", Ask("edWhatItIsLinedUpWith(undefined, undefined)"));
    }

    [Fact]
    public void Dragging_and_stretching_ask_who_else_is_there_unless_Alt_is_held_and_show_what_lines_up()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));
        string moving = editor[editor.IndexOf("function edMoved()", StringComparison.Ordinal)..editor.IndexOf("function edLetGo()", StringComparison.Ordinal)];

        Assert.Contains("others = window.event.altKey ? null : edWhatElseIsThere(part);", moving, StringComparison.Ordinal);
        Assert.Contains(": aBoxMoved(held.box, dx, dy, !!others, edBoxesOf(others), arranging.grid, part.indexOf(\"picture\") === 0);", moving, StringComparison.Ordinal);
        Assert.Contains("lines = others ? whatLinesUp(box, edBoxesOf(others)) : null;", moving, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, dy, 150, 120, false, others && edBoxesOf(others), arranging.grid)", moving, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, dy, 8, 8, at, others && edBoxesOf(others), arranging.grid, part.indexOf(\"picture\") === 0)", moving, StringComparison.Ordinal);

        // A picture by its corner, keeping its shape, was pulled to nothing and is shown nothing.
        Assert.Contains("lines = others && !(at && held.handle.length === 2) ? whatLinesUp(box, edBoxesOf(others), theSidesAHandleMoves(held.handle)) : null;", moving, StringComparison.Ordinal);

        Assert.Contains("edDrawLines(lines, others);", moving, StringComparison.Ordinal);
        Assert.Contains("edSay(box, lines, others);", moving, StringComparison.Ordinal);
    }

    [Fact]
    public void What_lined_up_is_taken_away_when_the_part_is_let_go_another_is_chosen_or_the_menu_changes()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));

        static string Of(string all, string from, string to) =>
            all[all.IndexOf(from, StringComparison.Ordinal)..all.IndexOf(to, StringComparison.Ordinal)];

        Assert.Contains("edDrawLines(null);", Of(editor, "function edLetGo()", "function edPut("), StringComparison.Ordinal);
        Assert.Contains("edDrawLines(null);", Of(editor, "function edChoose(", "function edDrawChosen("), StringComparison.Ordinal);
        Assert.Contains("edDrawLines(null);", Of(editor, "function edChanged(", "function edDo("), StringComparison.Ordinal);

        // The keys pull nothing, and show for a moment what the part lines up with now.
        string keys = Of(editor, "function edKey()", "function edAskForAPicture()");
        Assert.Contains("box = aBoxMoved(box, key === 37 ? -step : key === 39 ? step : 0, key === 38 ? -step : key === 40 ? step : 0, false, null, 0, part.indexOf(\"picture\") === 0);", keys, StringComparison.Ordinal);
        Assert.Contains("edShowWhatLinesUp(part);", keys, StringComparison.Ordinal);

        string shows = Of(editor, "function edShowWhatLinesUp(", "function edPoint()");
        Assert.Contains("whatLinesUp(box, edBoxesOf(others))", shows, StringComparison.Ordinal);
        Assert.Contains("if (!arranging.held) {", shows, StringComparison.Ordinal);
    }

    [Fact]
    public void A_panel_being_moved_is_not_lined_up_with_what_it_carries()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));
        string others = editor[editor.IndexOf("function edWhatElseIsThere(", StringComparison.Ordinal)..editor.IndexOf("function edBoxesOf(", StringComparison.Ordinal)];

        // The heading, the list and the buttons under it ride in the panel,
        // so they are where it left them every time. Given places of their
        // own they stay behind, and are there to line up with.
        Assert.Contains("mine = part === \"several\" ? edTheChosen() : [part], carried = isAmong(mine, \"panel\");", others, StringComparison.Ordinal);
        Assert.Contains("if (!carried || design.heading) { there(\"heading\", edTheHeadingAsPut()); }", others, StringComparison.Ordinal);
        Assert.Contains("if (!carried || design.list) { there(\"list\", edTheList()); }", others, StringComparison.Ordinal);
        Assert.Contains("if (!carried || design.actions) { there(\"actions\", edActions()); }", others, StringComparison.Ordinal);

        // Never the part itself, nor any of several chosen together.
        Assert.Contains("if (box && !isAmong(mine, name)) {", others, StringComparison.Ordinal);
    }

    [Fact]
    public void What_arranging_saves_is_what_this_program_reads()
    {
        // The one file both sides have to agree about: written by the page,
        // read by MenuDesign.Read.
        string saved = Ask(
            "theDesignWritten(theDesignOf({ design: { border: 'C:/art/border.png', shaped: true, "
            + "panel: { left: 262, top: 10, width: 240, height: 370, colour: '#102030', opacity: 40 }, headingAlign: 'center', "
            + "buttons: { height: 44, gap: 6, align: 'center', picture: 'C:/art/button.png', pictureLit: 'C:/art/lit.png', colour: '#122026', opacity: 22, edge: '' }, "
            + "corner: { left: 50, top: 420, column: true }, windowButtons: { left: 600, top: 30 }, "
            + "pictures: [{ file: 'C:/art/logo.png', left: 40, top: 68, width: 300, height: 84 }] } }, true)).replace(/\\s+/g, ' ')");

        MenuDesign? read = MenuDesign.Read(saved);

        Assert.Equal(
            new MenuDesign(
                "C:/art/border.png",
                true,
                new DesignPanel(262, 10, 240, 370, "#102030", 40),
                DesignAlign.Center,
                new DesignButtons(44, 6, DesignAlign.Center, "C:/art/button.png", "C:/art/lit.png", "#122026", 22, null),
                new DesignCorner(50, 420, true),
                new DesignPlace(600, 30),
                [new DesignPicture("C:/art/logo.png", 40, 68, 300, 84)],
                LineIn: MenuDesign.LineUnderTheButtons),
            read);

        // And a design of nothing saved is no design read.
        Assert.Null(MenuDesign.Read(Ask("theDesignWritten(theDesignOf({}, true))")));
    }

    // ------------------------------------------------------------ helpers

    private static MenuDesign EverythingArranged(string border, string button, string lit, string logo) => new(
        border,
        true,
        new DesignPanel(262, 10, 240, 370, "#102030", 40),
        DesignAlign.Center,
        new DesignButtons(44, 6, DesignAlign.Right, button, lit, "#122026", 22, null),
        new DesignCorner(50, 420, true),
        new DesignPlace(600, 30),
        [new DesignPicture(logo, 40, 68, 300, 84)]);

    /// <summary>A file standing for a picture: a design's pictures are copied, never read.</summary>
    /// <summary>
    /// A real picture, of the kind its name says, with a see-through pixel,
    /// a half-clear one and a solid one in it.
    /// </summary>
    private string APicture(string name, byte shade, int wide = 8, int high = 6)
    {
        string path = Path.Combine(_folder, name);

        using System.Drawing.Bitmap picture = new(wide, high, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

        for (int x = 0; x < wide; x++)
        {
            for (int y = 0; y < high; y++)
            {
                picture.SetPixel(x, y, System.Drawing.Color.FromArgb(255, shade, (x * 30) % 256, (y * 40) % 256));
            }
        }

        picture.SetPixel(0, 0, System.Drawing.Color.FromArgb(0, 0, 0, 0));
        picture.SetPixel(1, 0, System.Drawing.Color.FromArgb(128, 200, 100, shade));
        picture.SetPixel(2, 0, System.Drawing.Color.FromArgb(3, 255, 1, 77));

        picture.Save(path, Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => System.Drawing.Imaging.ImageFormat.Jpeg,
            ".gif" => System.Drawing.Imaging.ImageFormat.Gif,
            ".bmp" => System.Drawing.Imaging.ImageFormat.Bmp,
            _ => System.Drawing.Imaging.ImageFormat.Png
        });

        return path;
    }

    /// <summary>Every pixel of a picture, with how see-through it is, in order.</summary>
    private static int[] ThePixelsOf(string path)
    {
        using System.Drawing.Bitmap picture = new(path);
        int[] pixels = new int[picture.Width * picture.Height];

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                pixels[(y * picture.Width) + x] = picture.GetPixel(x, y).ToArgb();
            }
        }

        return pixels;
    }

    private static bool Holds(byte[] file, byte[] what) => file.AsSpan().IndexOf(what) >= 0;

    /// <summary>The two-picture GIF of <see cref="AMovingBackground"/>, as a file: 200 and 300 ms, for ever.</summary>
    private string AGifThatMoves()
    {
        string path = Path.Combine(_folder, "moving.gif");
        File.WriteAllBytes(path, Convert.FromBase64String(AMovingBackground.AGifThatMoves));
        return path;
    }

    private DiscProject AProjectWith(MenuDesign? design, bool noFrame, string? background = null)
    {
        string game = Path.Combine(_folder, "game");
        Directory.CreateDirectory(game);
        File.WriteAllBytes(Path.Combine(game, "setup_a_game.exe"), new byte[1000]);

        ListedFile installer = new("setup_a_game.exe", 1000);

        return new DiscProject(
            "A GAME",
            [new GameFolder(game, GameKind.GogInstaller, "A Game", "A Game", installer, [installer], [], null)],
            new DiscOptions(Look: new MenuLook(NoFrame: noFrame).OrNothingWhenPlain(), Design: design),
            Artwork: background is null
                ? null
                : new DiscArtwork(BackgroundPath: background, BackgroundMoves: new WindowsImages().MotionOf(background) is not null));
    }

    private async Task<string> ADiscWith(MenuDesign? design, bool noFrame, string? background = null)
    {
        DiscBuilder builder = new(
            new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher(),
            "2.0.7+test", () => DateTimeOffset.UnixEpoch);

        Outcome<BuiltDiscs> built = await builder.Build(
            AProjectWith(design, noFrame, background), new Medium("TEST", "a test disc", 700L * 1024 * 1024),
            Path.Combine(_folder, "discs"), null, CancellationToken.None);

        return Assert.Single(Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value.Discs).Folder;
    }

    /// <summary>A preview written where previews really go, and the folder its menu is in.</summary>
    private string APreviewWith(MenuDesign? design, bool toArrange, string? background = null)
    {
        string into = WhereAPreviewGoes.Under(Path.GetTempPath(), "ARRANGING " + Path.GetFileName(_folder), _folder, null);

        try
        {
            Outcome<IReadOnlyList<string>> went =
                new APreviewOfTheMenu(new WindowsStageWriter(), new WindowsImages()) { ToArrange = toArrange }
                    .Write(AProjectWith(design, noFrame: true, background), Media.Dvd5, _ => 1000, into);

            string menu = Path.GetDirectoryName(Assert.Single(Assert.IsType<Outcome<IReadOnlyList<string>>.Ok>(went).Value))!;
            string kept = Path.Combine(_folder, "preview-" + Guid.NewGuid().ToString("N")[..6]);

            Directory.CreateDirectory(kept);

            foreach (string file in Directory.GetFiles(menu, "*", SearchOption.AllDirectories))
            {
                string to = Path.Combine(kept, Path.GetRelativePath(menu, file));

                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(file, to);
            }

            return kept;
        }
        finally
        {
            try
            {
                Directory.Delete(into, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    /// <summary>
    /// What the arranging page does on a menu stood in for, with the page's
    /// rules and the rules of arranging as they are shipped. Until this,
    /// everything in editor.js that reads the page (the press, the drag, the
    /// tools, the words under the menu) was held by a reading of its source
    /// for a line of text, and read is not run: nineteen faults planted in
    /// those handlers on 7 December 2026 were caught by the reading and by
    /// nothing else.
    /// </summary>
    /// <param name="screen">"chooser" for the main menu, "game" for a game's own screen.</param>
    /// <param name="line">How tall the line about a game's add-ons is, or less than nothing for a page without one.</param>
    /// <param name="design">The design the disc came with, as the page is handed it.</param>
    /// <param name="then">What is done, as the body of a function that returns what to say of it.</param>
    // ------------------------------------------------------ a right click

    /// <summary>A right click on a part offers what is done to it most, and nothing it cannot do.</summary>
    [Theory]
    [InlineData("picture0", "Turn right, Turn left, Flip across, Flip down | On top of everything, Forward, Back (grey), Fill the menu | Solid, Brightness, Saturation, Blur | Another..., Take it off")]
    [InlineData("picture1", "Turn right, Turn left, Flip across, Flip down (lit) | On top of everything (lit), Forward (grey), Back, Fill the menu | Solid, Brightness, Saturation, Blur | Another..., Take it off")]
    [InlineData("background", "Brightness, Saturation, Blur | Another..., Take it off")]
    [InlineData("panel", "Solid | As shown")]
    [InlineData("list", "Its own box")]
    [InlineData("corner", "Back where they come")]
    [InlineData("exit", "")]
    [InlineData("icon.sound", "A picture for it... | Back with the others")]
    public void A_right_click_offers_what_a_part_can_have_done(string part, string expected) => Assert.Equal(
        expected,
        AskOfAMenuStoodInFor("chooser", 28, AMenuToClickOn,
            "node('edOffers', null, 0, 0, 0, 0); edChoose('" + part + "'); return offered(theOffersFor('" + part + "', theDesignOf(DISC, true), false));" + WhatIsOffered));

    /// <summary>Every part's tools drawn, and the names with no symbol before them: none, so a new tool is given one.</summary>
    [Fact]
    public void Every_name_in_the_tools_has_a_symbol_before_it() => Assert.Equal(
        "",
        AskOfAMenuStoodInFor("chooser", 28, AMenuToClickOn,
            "theNextShownButton = function () { return null; }; var parts = ['', 'background', 'border', 'panel', 'buttons', 'list', 'heading', 'actions', 'exit', 'line', 'bar', 'corner', 'windowButtons', 'icon.sound', 'picture0'], bad = [], seen = 0, p, found, all;"
                + " for (p = 0; p < parts.length; p++) { edChoose(parts[p]); all = /(<\\/svg>|<span class=\"edSign\"><\\/span>)<label>([^<]+)<\\/label>/g; while ((found = all.exec(theTools())) !== null) { seen++; if (found[1] !== '</svg>') { bad.push(parts[p] + ' ' + found[2]); } } }"
                + " return seen < 100 ? 'only ' + seen + ' names' : bad.join(', ');"));

    /// <summary>Everything offered calls something that is there: a name misspelt would be found by a person.</summary>
    [Fact]
    public void Everything_a_right_click_offers_can_be_done() => Assert.Equal(
        "",
        AskOfAMenuStoodInFor("chooser", 28, AMenuToClickOn,
            "var parts = ['background', 'border', 'panel', 'buttons', 'list', 'heading', 'actions', 'exit', 'line', 'bar', 'corner', 'windowButtons', 'icon.sound', 'picture0', 'picture1', 'several'], bad = [], p, g, e, all, its, called;"
                + " DISC.backgroundWhole = 'a.png'; for (p = 0; p < parts.length; p++) { all = theOffersFor(parts[p], theDesignOf(DISC, true), true); for (g = 0; g < all.length; g++) { for (e = 0; e < all[g].length; e++) { its = all[g][e];"
                + " if (edSign(its.sign).indexOf('<svg') !== 0) { bad.push(parts[p] + ' ' + its.words + ' has no symbol'); }"
                + " if (its.does) { called = /^(\\w+)\\(/.exec(its.does); if (!called || eval('typeof ' + called[1]) !== 'function') { bad.push(parts[p] + ' ' + its.words); } } } } } return bad.join(', ');"));

    /// <summary>Each choice pressed as it is written, and what the design says after.</summary>
    [Theory]
    [InlineData("picture0", "Turn right", "theDesign().pictures[0].turned", "90")]
    [InlineData("picture0", "Turn left", "theDesign().pictures[0].turned", "270")]
    [InlineData("picture0", "Flip across", "theDesign().pictures[0].flipAcross", "true")]
    [InlineData("picture0", "On top of everything", "theDesign().pictures[0].onTop", "true")]
    [InlineData("picture0", "Forward", "theDesign().pictures[1].file", "C:/a.png")]
    [InlineData("picture0", "Take it off", "theDesign().pictures.length", "1")]
    [InlineData("panel", "As shown", "theDesign().panel", "null")]
    [InlineData("corner", "Back where they come", "theDesign().corner", "null")]
    public void What_is_pressed_there_is_done_and_the_list_goes_away(string part, string words, string value, string expected) => Assert.Equal(
        expected + ", shut",
        AskOfAMenuStoodInFor("chooser", 28, AMenuToClickOn,
            "node('edOffers', null, 0, 0, 0, 0); edChoose('" + part + "'); arranging.offered = { at: { x: 5, y: 5 }, point: null }; edDrawTheOffers(); pressed('" + words + "'); return String(" + value + ") + ', ' + (arranging.offered ? 'open' : 'shut');" + WhatIsOffered));

    /// <summary>A number changed there leaves the list open for the next press, and says where it is now.</summary>
    [Fact]
    public void A_number_pressed_there_leaves_the_list_open() => Assert.Equal(
        "10, 20, open, +20%",
        AskOfAMenuStoodInFor("chooser", 28, AMenuToClickOn,
            "node('edOffers', null, 0, 0, 0, 0); var out = []; edChoose('picture0'); arranging.offered = { at: { x: 5, y: 5 }, point: null }; edDrawTheOffers(); plus('Brightness'); out.push(theDesign().pictures[0].light); plus('Brightness'); out.push(theDesign().pictures[0].light);"
                + " out.push(arranging.offered ? 'open' : 'shut'); out.push(/Brightness<\\/label>.*?<b>([^<]*)</.exec(things.edOffers.innerHTML)[1]); return out.join(', ');" + WhatIsOffered));

    /// <summary>Beside the pointer, and wholly in the window however near its edge the press was.</summary>
    [Theory]
    [InlineData(100, 50, "102 52")]
    [InlineData(1900, 1140, "1702 848")]
    public void The_list_is_wholly_in_the_window(int x, int y, string expected) => Assert.Equal(
        expected,
        AskOfAMenuStoodInFor("chooser", 28, AMenuToClickOn,
            "node('edOffers', null, 0, 0, 0, 0); arranging.desk = theDeskAt(1, 1920, 1152); arranging.desk.wide = 1920; arranging.desk.high = 1152; arranging.desk.tools = 1; things.edOffers.offsetHeight = 300; edChoose('picture0');"
                + " arranging.offered = { at: { x: " + x + ", y: " + y + " }, point: null }; edDrawTheOffers(); return parseInt(things.edOffers.style.left, 10) + ' ' + parseInt(things.edOffers.style.top, 10);"));

    /// <summary>Esc shuts it and leaves the part chosen, a press elsewhere shuts it, and one on it does not.</summary>
    [Fact]
    public void The_list_goes_away_by_Esc_and_by_a_press_elsewhere() => Assert.Equal(
        "shut picture0 | open | shut | shut",
        AskOfAMenuStoodInFor("chooser", 28, AMenuToClickOn,
            "node('edOffers', null, 0, 0, 0, 0); var out = []; function open() { arranging.offered = { at: { x: 5, y: 5 }, point: null }; edDrawTheOffers(); } function is() { return arranging.offered ? 'open' : 'shut'; } edChoose('picture0');"
                + " open(); window.event = { keyCode: 27, srcElement: null }; edKey(); out.push(is() + ' ' + arranging.part);"
                + " open(); edShutTheOffersIfElsewhere(things.edOffers, 0); out.push(is()); edShutTheOffersIfElsewhere(things.edOffers, 2); out.push(is());"
                + " open(); edShutTheOffersIfElsewhere(things.stage, 0); out.push(is()); return out.join(' | ');"));

    private const string AMenuToClickOn =
        "{ panel: { left: 300, top: 40, width: 300, height: 380, opacity: 60 }, corner: { left: 16, top: 16 }, icons: { sound: { left: 60, top: 16 } },"
        + " pictures: [{ file: 'C:/a.png', left: 40, top: 40, width: 60, height: 40 }, { file: 'C:/b.png', left: 140, top: 44, width: 60, height: 40, flipDown: true, onTop: true }] }";

    // Function declarations, so they stand after what is asked and are there before it.
    private const string WhatIsOffered =
        " function offered(all) { var g, e, out = [], one; for (g = 0; g < all.length; g++) { one = []; for (e = 0; e < all[g].length; e++) { one.push(all[g][e].words + (all[g][e].on ? ' (lit)' : '') + (all[g][e].off ? ' (grey)' : '')); } out.push(one.join(', ')); } return out.join(' | '); }"
        + " function pressed(words) { var rows = things.edOffers.innerHTML.split('<a class='), at; for (at = 1; at < rows.length; at++) { if (rows[at].indexOf('</svg>' + words + '</a>') > 0) { (new Function(/onclick=\"([^\"]*)\"/.exec(rows[at])[1]))(); return; } } throw new Error('not offered: ' + words); }"
        + " function plus(words) { var its = things.edOffers.innerHTML, all; its = its.substring(its.indexOf(words + '</label>')); its = its.substring(its.indexOf('<b>')); all = /onclick=\"([^\"]*)\"/.exec(its); (new Function(all[1]))(); }";

    private string AskOfAMenuStoodInFor(string screen, int line, string design, string then)
    {
        File.WriteAllText(
            Path.Combine(_folder, "standin.js"),
            AMenuStoodInFor
                .Replace("%LINE%", line.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("%DESIGN%", design, StringComparison.Ordinal)
                .Replace("%SCREEN%", screen, StringComparison.Ordinal)
                .Replace("%THEN%", then, StringComparison.Ordinal),
            new UTF8Encoding(false));

        return Ask("answer()", "standin.js");
    }

    /// <summary>
    /// A menu being arranged, as far as editor.js can tell: things with a
    /// name, a place and a size, that say what they hold. The stage is 10
    /// across and 20 down the window, so a place read off the window and
    /// not off the stage is out by that. Both screens are there and one
    /// shows, as in the page. What the page itself would do when the design
    /// changes (wearTheDesign, and the drawing of the chosen box, the lines
    /// and the cut-away) is left out: the design is what these tests read.
    /// </summary>
    private const string AMenuStoodInFor = """
        var things = {}, held = {}, isShowing = "", LINE = %LINE%;

        // Measured by wearTheDesign on the real page, before there are any tools.
        PANEL_AS_IT_COMES = { width: 268 };

        function node(id, parent, left, top, wide, high, screen, kind) {
            things[id] = {
                id: id, parentNode: parent, className: kind || "", screen: screen || "", wide: wide,
                offsetWidth: wide, offsetHeight: high, style: {}, innerHTML: "", value: "",
                getBoundingClientRect: function () { return { left: left, top: top, right: left + wide, bottom: top + high }; },
                getElementsByTagName: function (tag) { return held[id + " " + tag] || []; },
                setCapture: function () {}, releaseCapture: function () {}
            };

            return things[id];
        }

        function show(which) {
            var id;

            for (id in things) {
                if (things[id].screen) {
                    things[id].offsetWidth = things[id].screen === which ? things[id].wide : 0;
                }
            }

            if (things.addOnNote) {
                things.addOnNote.offsetHeight = which === "game" ? LINE : 0;
            }

            isShowing = which;
        }

        (function () {
            var panel, own, list, below, games = [], addOns = [], at;

            node("stage", null, 10, 20, 760, 480);
            node("edSays", null, 0, 0, 0, 0);
            node("edAlways", null, 0, 0, 0, 0);
            node("edZoom", null, 0, 0, 0, 0);
            node("edParts", null, 0, 0, 0, 0);
            node("edPartsHead", null, 0, 0, 0, 0);
            node("edToolsHead", null, 0, 0, 0, 0);
            node("edBehind", null, 0, 0, 0, 0);
            node("edScreen", null, 0, 0, 0, 0);
            node("edGrid", null, 0, 0, 0, 0);
            node("edTools", null, 0, 0, 0, 0);
            node("edGlass", null, 0, 0, 0, 0);
            panel = node("panel", null, 490, 40, 250, 460);

            // The main menu: the disc's name, "Pick a game" 26 tall over nine
            // games of which four show, and three buttons under them.
            node("discName", panel, 510, 70, 200, 30, "chooser");
            own = node("chooserOwn", panel, 510, 120, 200, 214, "chooser");
            list = node("gameList", own, 510, 146, 200, 179, "chooser");

            for (at = 0; at !== 9; at++) {
                games.push(node("game" + at, list, 510, 146 + at * 47, 200, 38, "chooser", "btn"));
            }

            held["chooserOwn a"] = games;
            below = node("chooserBelow", panel, 510, 334, 200, 132, "chooser");
            held["chooserBelow a"] = [
                node("chooserManual", below, 510, 334, 200, 38, "chooser", "btn"),
                node("chooserExtras", below, 510, 381, 200, 38, "chooser", "btn"),
                node("chooserExit", below, 510, 428, 200, 38, "chooser", "btn")];

            // A game's own screen: its name, Install, four add-ons of which
            // three show, the line about them, and two buttons.
            node("gameName", panel, 510, 70, 200, 30, "game");
            own = node("gameOwn", panel, 510, 120, 200, 179, "game");
            addOns.push(node("install", own, 510, 120, 200, 38, "game", "btn next"));
            list = node("addOns", own, 510, 167, 200, 132, "game");

            for (at = 0; at !== 4; at++) {
                addOns.push(node("addOn" + at, list, 510, 167 + at * 47, 200, 38, "game", "btn"));
            }

            held["gameOwn a"] = addOns;
            below = node("gameBelow", panel, 510, 304, 200, 150, "game");

            if (LINE >= 0) {
                node("addOnNote", below, 510, 304, 200, LINE, "game");
            }

            held["gameBelow a"] = [
                node("gameBack", below, 510, 345, 200, 38, "game", "btn"),
                node("gameExit", below, 510, 392, 200, 38, "game", "btn")];

            held["panel a"] = games.concat(addOns, held["chooserBelow a"], held["gameBelow a"]);
            held["panel h1"] = [things.discName, things.gameName];

            // The line the disc talks on, under them all and saying nothing.
            node("underAll", panel, 510, 452, 200, 50);
            node("stillWanted", panel, 510, 470, 200, 32);
            node("restoreBar", panel, 510, 452, 200, 4);
            node("restoreBarIn", panel, 510, 452, 0, 4);
            things.stillWanted.style.display = "none";
            things.stillWanted.innerText = "";
        }());

        // What the page has that editor.js leans on.
        document = { getElementById: function (id) { return things[id] || null; } };
        window = { event: null, setTimeout: function () { return 0; }, clearTimeout: function () {} };
        SET = null;
        CORNER_BUTTONS = ["mute", "sums", "discManual", "discExtras", "openDisc"];
        DISC = { games: [{}, {}], look: {}, design: %DESIGN% };
        showChooser = function () { show("chooser"); };
        showGame = function () { show("game"); };
        placeTheCornerButtons = function () {};
        fitThePanel = function () {};
        theScreenShowing = function () { return isShowing === "chooser" ? "chooserScreen" : "game 0"; };

        // The page's drawing left out, and nothing written to a disc. The
        // design put on is only read again, as wearTheDesign reads it first.
        wearTheDesign = function () { DESIGN = theDesignOf(DISC, true); };
        edDrawChosen = function () {};
        edDrawLines = function () {};
        edDrawTheOutside = function () {};
        edSave = function () {};

        // On a screen with room for both columns of tools, and all that the
        // strip and the two of them say.
        arranging.desk = theDeskAt(1, 1920, 1152);

        function theTools() {
            return things.edAlways.innerHTML + things.edParts.innerHTML + things.edTools.innerHTML;
        }

        // The pointer, in places on the stage.
        function point(x, y, how) {
            how = how || {};
            window.event = {
                clientX: x + 10, clientY: y + 20, button: 0, altKey: !!how.alt, shiftKey: !!how.shift, ctrlKey: !!how.ctrl,
                srcElement: how.handle ? { className: "edHandle", id: "edH" + how.handle } : null
            };
        }

        function press(x, y, how) { point(x, y, how); edPressed(); }
        function move(x, y, how) { point(x, y, how); edMoved(); }
        function letGo() { edLetGo(); }
        function click(x, y) { press(x, y); letGo(); }
        function drag(x, y, toX, toY, how) { press(x, y, how); move(toX, toY, how); letGo(); }

        // A number typed into one of the boxes in the tools.
        function typed(id, value) { things[id] = { value: value }; edTyped(id); }

        // What is said under the menu, as words.
        function said() {
            return things.edSays.innerHTML.replace(/<[^>]*>/g, "").replace(/&nbsp;/g, " ").replace(/ +/g, " ");
        }

        // The part of it that is about the part chosen, without the hints.
        function whatIsSaidOfIt() {
            return said().split(" Alt:")[0];
        }

        function theList() {
            return shown(DISC.design.list);
        }

        // What the row for the list says of it in the tools.
        function theRowOfTheList() {
            var found = /<span>([^<]*)<\/span>(?:<svg(?:(?!<\/svg>).)*<\/svg>)?List<\/a>/.exec(theTools());

            return found ? found[1] : "no row";
        }

        // How many the tools say the list shows, and of what.
        function whatTheToolsSayItShows() {
            var found = /<label>Shows<\/label>.*?<b>(\d+)<\/b>.*?&nbsp;([a-z-]+)<\/div>/.exec(theTools());

            return found ? found[1] + " " + found[2] : "nothing";
        }

        // A button of the tools found by its words and pressed: what it is
        // wired to is run, as the page runs it.
        function pressTheButton(words) {
            var html = theTools() + (things.edSays.innerHTML || ""), end = -1, start;

            // The first that does something: a grey one says the same words.
            do {
                end = html.indexOf("; return false;\">" + words + "</a>", end + 1);
                start = html.lastIndexOf("onclick=\"", end) + 9;
            } while (end !== -1 && start === end);

            if (end === -1) {
                return "no button says " + words;
            }

            eval(html.substring(start, end));
            return "pressed";
        }

        show("%SCREEN%");
        wearTheDesign();

        function answer() {
            %THEN%
        }
        """;

    [Theory]
    [InlineData(1920, 1080)]
    [InlineData(960, 608)]
    [InlineData(760, 1520)]
    [InlineData(380, 240)]
    [InlineData(3000, 900)]
    public void The_page_shows_exactly_the_part_a_disc_is_cropped_to(int wide, int tall)
    {
        // The page is given the whole picture at the size that covers the
        // menu; the disc is cropped from the picture as it was chosen.
        TheBackgroundWhole whole = TheBackgroundWhole.Of(wide, tall, 760, 480)!;

        // 11 December 2026: the page frames the whole picture live and the
        // disc is cropped when it is built. If the two sums ever differ, what
        // somebody framed is not what they burn.
        foreach (KeptPart kept in new[]
        {
            KeptPart.TheMiddle, new KeptPart(0, 0, 1), new KeptPart(1, 1, 1), new KeptPart(0.2, 0.8, 1.5),
            new KeptPart(1, 0, 4), new KeptPart(0.65, 0.35, 2.75),
        })
        {
            string[] seen = Ask(
                $"(function () {{ var at = whereTheBackgroundSits({{ width: {whole.Width}, height: {whole.Height} }}, {{ across: {N(kept.Across)}, down: {N(kept.Down)}, zoom: {N(kept.Zoom)} }}); var z = at.width / {wide};"
                + " return [-at.left / z, -at.top / z, STAGE_WIDE / z, STAGE_HIGH / z].join(' '); }())").Split(' ');

            Kept cropped = kept.In(wide, tall, 760, 480);
            double[] shown = seen.Select(n => double.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

            // To within a pixel of the picture: the whole is drawn at whole
            // pixels, so it can be a hair bigger than covering exactly.
            double pixel = (double)wide / whole.Width;

            Assert.InRange(shown[0], cropped.X - pixel, cropped.X + pixel);
            Assert.InRange(shown[1], cropped.Y - pixel, cropped.Y + pixel);
            Assert.InRange(shown[2], cropped.Width - pixel, cropped.Width + pixel);
            Assert.InRange(shown[3], cropped.Height - pixel, cropped.Height + pixel);
        }
    }

    [Theory]
    [InlineData(1.1, 200, 100)]
    [InlineData(1.1, 600, 400)]
    [InlineData(1 / 1.1, 380, 240)]
    [InlineData(1.5, 50, 450)]
    public void Ctrl_and_the_wheel_zoom_the_background_about_the_point_under_the_pointer(double by, int x, int y)
    {
        // The part of the picture under the pointer is still under it after,
        // which is what makes zooming feel like zooming into something.
        string moved = Ask(
            "(function () { var w = { width: 854, height: 480 }, k = aFraming(0.4, 0.5, 2), a = whereTheBackgroundSits(w, k);"
            + $" var u = ({x} - a.left) / a.width, v = ({y} - a.top) / a.height;"
            + $" var b = whereTheBackgroundSits(w, theBackgroundZoomedAt(w, k, {N(by)}, {x}, {y}));"
            + " return Math.round((u * b.width + b.left) * 1000) / 1000 + ' ' + Math.round((v * b.height + b.top) * 1000) / 1000; }())");

        Assert.Equal($"{x} {y}", moved);
    }

    private static string N(double number) => number.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void The_background_zooms_no_further_than_the_window_lets_it_and_is_never_dragged_off_the_menu()
    {
        Assert.Equal(
            "{across:0.5,down:0.5,zoom:4} {across:0.5,down:0.5,zoom:1}",
            Ask("shown(theBackgroundZoomedAt({ width: 854, height: 480 }, aFraming(0.5, 0.5, 3.9), 10, 380, 240)) + ' '"
                + " + shown(theBackgroundZoomedAt({ width: 854, height: 480 }, aFraming(0.5, 0.5, 1.1), 0.01, 380, 240))"));

        // Dragged far past an edge it stops at the edge; the way that has no
        // picture to spare stays in the middle.
        Assert.Equal(
            "{across:0,down:0.5,zoom:1} {across:1,down:0.5,zoom:1} {across:1,down:0,zoom:2}",
            Ask("shown(theBackgroundDragged({ width: 854, height: 480 }, aFraming(0.5, 0.5, 1), 5000, 300)) + ' '"
                + " + shown(theBackgroundDragged({ width: 854, height: 480 }, aFraming(0.5, 0.5, 1), -5000, -300)) + ' '"
                + " + shown(theBackgroundDragged({ width: 854, height: 480 }, aFraming(0.5, 0.5, 2), -5000, 5000))"));
    }

    [Fact]
    public void A_framing_written_by_hand_is_tidied_and_a_design_without_one_says_nothing_of_it()
    {
        Assert.Equal(
            "{across:0,down:1,zoom:4} {across:0.5,down:0.5,zoom:1} null",
            Ask("shown(theBackgroundKeptOf({ across: -2, down: 7, zoom: 99 })) + ' ' + shown(theBackgroundKeptOf({ across: 'left', zoom: 0 })) + ' ' + shown(theBackgroundKeptOf(3))"));

        Assert.Equal(
            "undefined {across:0.25,down:0.75,zoom:1.5}",
            Ask("typeof theDesignOf({ design: { panel: { left: 10 } } }).backgroundKept + ' '"
                + " + shown(theDesignOf({ design: { backgroundKept: { across: 0.25, down: 0.75, zoom: 1.5 } } }).backgroundKept)"));
    }

    [Fact]
    public void The_heading_takes_a_size_of_its_own_within_bounds_and_wears_it_as_a_rule()
    {
        // 11 December 2026, the owner: "can the size of the title be changed
        // in the arrange menu?" Nothing said is the look's size; anything
        // said is put inside the bounds the window's tidying keeps too.
        Assert.Equal(
            "0 0 10 64 28 0",
            Ask("[theHeadingSizeOf(undefined), theHeadingSizeOf(0), theHeadingSizeOf(3), theHeadingSizeOf(400), theHeadingSizeOf('27.6'), theHeadingSizeOf('big')].join(' ')"));

        Assert.Equal(
            "h1 { font-size: 40px; line-height: 45px; }",
            Ask("theRulesTheButtonsWear(theDesignOf({ design: { headingSize: 40 } }, true)).replace(/\\n/g, '')"));
        Assert.Equal(
            "h1 { font-size: 12px; line-height: 20px; }",
            Ask("theRulesTheButtonsWear(theDesignOf({ design: { headingSize: 12 } }, true)).replace(/\\n/g, '')"));

        // Without one the page's own rule is left alone, and nothing is written.
        Assert.Equal("", Ask("theRulesTheButtonsWear(theDesignOf({ design: { panel: { left: 10 } } }, true))"));
        Assert.Equal(
            "undefined 30",
            Ask("typeof whatAFileSays(theDesignWritten(theDesignOf({ design: { panel: { left: 10 } } }, true))).headingSize + ' '"
                + " + whatAFileSays(theDesignWritten(theDesignOf({ design: { headingSize: 30 } }, true))).headingSize"));
    }

    [Fact]
    public void A_notch_or_a_press_makes_the_heading_a_pixel_bigger_or_smaller_from_the_size_it_is_drawn_at()
    {
        // From the look's size the first time, so the first notch is a
        // pixel and not a jump to somewhere else; then from its own.
        string asked = Ask(
            "(function () { var out = [];"
            + " edDo = function (change) { change(DISC.design); DISC.design = theDesignOf(DISC, true); };"
            + " DISC = { theLooksHeadingSize: 17, design: theDesignOf({ design: {} }, true) };"
            + " out.push(edHeadingSize()); edSizeTheHeading(1); out.push(DISC.design.headingSize);"
            + " edSizeTheHeading(-3); out.push(DISC.design.headingSize);"
            + " edSizeTheHeading(-100); out.push(DISC.design.headingSize);"
            + " edSizeTheHeading(500); out.push(DISC.design.headingSize);"
            + " DISC = { design: null }; out.push(edHeadingSize());"
            + " return out.join(' '); }())");

        Assert.Equal("17 18 15 10 64 15", asked);
    }

    // xniwo, 20 December 2026: "It's possible to edit a title's font size
    // even if 'no heading on the main menu' is selected. The custom title
    // image/text is hidden, but font size can be changed." Seen on the test
    // machine: the size went from 15 to 21 with nothing on the main menu to
    // show for it, and a game's screen was headed at 21. The size is real,
    // so it stays; what was missing is being told where it shows.
    [Theory]
    [InlineData("{ headingHidden: true }", 3, "chooserScreen", "main")]
    [InlineData("{ headingHidden: true }", 3, "game 0", "")]
    [InlineData("{ headingHidden: true }", 1, "game 0", "all")]
    [InlineData("{ headingHidden: false }", 3, "chooserScreen", "")]
    [InlineData("{}", 1, "game 0", "")]
    [InlineData("null", 3, "chooserScreen", "")]
    public void The_page_knows_where_a_hidden_heading_is_not_drawn(string look, int games, string screen, string where)
    {
        Assert.Equal(where, Ask($"edWhereTheHeadingIsNotDrawn({look}, {games}, '{screen}')"));
    }

    [Fact]
    public void A_hidden_heading_s_row_and_tools_say_so_and_offer_the_screen_it_is_on()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // The row in the list of parts, before it is even chosen.
        Assert.Contains(
            "html += edPartRow(\"heading\", \"Heading\", edTheHeadingIsNotDrawn() !== \"\" ? \"hidden here\" : design.heading ? \"on its own\" : \"in the panel\");",
            editor,
            StringComparison.Ordinal);

        // Its tools: said first, above the size, with the way to where it shows.
        int said = editor.IndexOf("var html = edTheHeadingShownRow() + edTheHiddenHeadingSays();", StringComparison.Ordinal);
        int size = editor.IndexOf("edNumber(\"Letters\", \"headingSize\", edHeadingSize())", StringComparison.Ordinal);
        Assert.True(said > 0 && said < size);

        Assert.Equal(
            "<div class=\"edNote edNow\" style=\"color: #E8C36A\">The heading is not shown on the main menu, so nothing changed here shows on this screen."
            + " It is on each game's screen, at this size and in this place.</div>"
            + "<div class=\"edRow\"><a class=\"edB\" href=\"#\" onclick=\"edShow('game'); return false;\">Show a game's screen</a></div>",
            Ask("(function () { edB = function (words, does) { return '<a class=\"edB\" href=\"#\" onclick=\"' + does + '; return false;\">' + words + '</a>'; };"
                + " return edWhatAHiddenHeadingSays('main'); }())"));
        Assert.Equal(
            "<div class=\"edNote edNow\" style=\"color: #E8C36A\">The heading is not shown on the main menu, which is this disc's one screen:"
            + " nothing changed here shows until Shown is pressed above.</div>",
            Ask("edWhatAHiddenHeadingSays('all')"));
        Assert.Equal(string.Empty, Ask("edWhatAHiddenHeadingSays('')"));
    }

    // xniwo, 20 December 2026: "'Try it' in the editor can be clicked
    // multiple times and open several preview windows." Five presses were
    // five menus on the test machine, and they outlived the page: closed by
    // hand it left them open, each holding the folder the next page is
    // written to while it played its tune, which is his "is in use" box.
    [Fact]
    public void Try_it_shuts_the_menu_it_opened_before_and_the_page_shuts_the_last_as_it_closes()
    {
        string asked = Ask(
            "(function () { var log = [], opened = 0;"
            + " edBringWhatIsTriedForward = function () { };"
            + " edSave = function () { log.push('kept'); };"
            + " theDisc = function () { return 'X:'; }; onTheDisc = function (disc, file) { return disc + '/' + file; };"
            + " edAShell = function () { return { Exec: function (line) { var mine = ++opened; log.push('opened ' + mine + ' ' + line);"
            + "   return { Status: 0, Terminate: function () { log.push('shut ' + mine); this.Status = 1; } }; } }; };"
            + " edTryIt(); edTryIt();"
            // Closed by hand since: nothing is left to shut.
            + " arranging.tried.Status = 1; edTryIt();"
            // The page closing, and closing once more.
            + " edShutWhatWasTried(); edShutWhatWasTried();"
            + " return log.join(' | '); }())");

        Assert.Equal(
            "kept | opened 1 mshta.exe \"X:/AUTORUN/menu.hta\" | kept | shut 1 | opened 2 mshta.exe \"X:/AUTORUN/menu.hta\""
            + " | kept | opened 3 mshta.exe \"X:/AUTORUN/menu.hta\" | shut 3",
            asked);

        // A menu that will not be shut does not stop the next from opening.
        Assert.Equal(
            "opened | opened",
            Ask("(function () { var log = [];"
                + " edBringWhatIsTriedForward = function () { };"
                + " edSave = function () { }; theDisc = function () { return 'X:'; }; onTheDisc = function (disc, file) { return disc + '/' + file; };"
                + " edAShell = function () { return { Exec: function () { log.push('opened'); return { Status: 0, Terminate: function () { throw new Error('no'); } }; } }; };"
                + " edTryIt(); edTryIt(); return log.join(' | '); }())"));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // As the page closes, with what the menu's own page does then kept.
        Assert.Contains("window.onunload = function () {\n        edShutWhatWasTried();\n        theCopyGoesWithTheMenu();\n    };", editor, StringComparison.Ordinal);
    }

    // xniwo, 30 December 2026: "it doesn't always open on top of the editor".
    // Brought forward until the page has let go of the keys once, and never
    // again after: somebody who went back to the page meant to.
    [Theory]
    [InlineData("[true, true, false, true]", 0, 2)]
    [InlineData("[false]", 0, 0)]
    [InlineData("[true, true, true]", 1, 0)]
    [InlineData("[]", 0, 24)]
    public void The_menu_Try_it_opens_is_brought_in_front_of_the_page(string inFront, int status, int brought)
    {
        Assert.Equal(
            brought.ToString(System.Globalization.CultureInfo.InvariantCulture) + " 7",
            Ask("(function () { var told = 0, whom = 7, front = " + inFront + ", at = 0, waiting = [];"
                + " window = { setTimeout: function (then) { waiting.push(then); } };"
                + " document = { hasFocus: function () { return at < front.length ? front[at++] : true; } };"
                + " edAShell = function () { return { AppActivate: function (id) { told++; whom = id; return false; } }; };"
                + " arranging.tried = { Status: " + status + ", ProcessID: 7 }; edBringWhatIsTriedForward(arranging.tried, 0);"
                + " while (waiting.length > 0) { waiting.shift()(); } return told + ' ' + whom; }())"));
    }

    // Another Try it since then is brought forward by itself.
    [Fact]
    public void Only_the_menu_opened_last_is_brought_in_front()
    {
        Assert.Equal("true false false false false", Ask("[edIsStillUnderneath(true, true, true, 0), edIsStillUnderneath(false, true, true, 0), edIsStillUnderneath(true, false, true, 0), edIsStillUnderneath(true, true, false, 0), edIsStillUnderneath(true, true, true, 24)].join(' ')"));
    }

    // The other half of xniwo's report of 20 December 2026: "The artwork
    // option in the menu no longer does anything, but will be stuck on
    // 'artwork is opening'." DiscWright takes each note the page leaves it
    // within a second. One still there after three was never read: nobody
    // is behind the page, and it said "is opening" for ever.
    [Fact]
    public void An_ask_DiscWright_never_took_is_said_and_one_it_took_is_not()
    {
        string asked = Ask(
            "(function () { var out = [], there = true;"
            + " edTheAskIsStillThere = function (what) { out.push('looked for ' + what); return there; };"
            + " edTell = function (words, bad) { out.push((bad ? 'bad: ' : 'said: ') + words); };"
            + " edSayIfItWasNotTaken('artwork'); there = false; edSayIfItWasNotTaken('again');"
            + " return out.join(' | '); }())");

        Assert.Equal(
            "looked for artwork | bad: DiscWright did not answer, so it is not open any more. Nothing arranged here from now on is kept."
            + " Open DiscWright and press Arrange the menu there. | looked for again",
            asked);

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Looked for a little after every ask that was left.
        Assert.Contains("window.setTimeout(function () { edSayIfItWasNotTaken(what); }, 3000);", editor, StringComparison.Ordinal);
    }

    [Fact]
    public void Ctrl_and_the_wheel_keep_sizing_a_chosen_heading_after_it_slips_out_from_under_the_pointer()
    {
        // Seen on the VM: a heading on two lines made a pixel smaller fits on
        // one, the pointer is left below it, and the next notch went nowhere.
        // Chosen, it is the heading's whatever the pointer is over; and the
        // wheel without Ctrl is the tools' own scrolling, untouched.
        string asked = Ask(
            "(function () { var out = [];"
            + " edDo = function (change) { change(DISC.design); DISC.design = theDesignOf(DISC, true); };"
            + " edPoint = function () { return { x: 700, y: 460 }; }; edBoxOfPart = function () { return { left: 500, top: 20, width: 196, height: 24 }; };"
            + " DISC = { theLooksHeadingSize: 15, design: theDesignOf({ design: { headingSize: 20 } }, true) }; arranging.part = 'heading';"
            + " window = { event: { ctrlKey: true, wheelDelta: -240 } }; out.push(edWheel()); out.push(window.event.returnValue); out.push(DISC.design.headingSize);"
            + " window = { event: { ctrlKey: false, wheelDelta: -240 } }; out.push(edWheel()); out.push(DISC.design.headingSize);"
            + " return out.join(' '); }())");

        Assert.Equal("false false 18 true 18", asked);
    }

    [Fact]
    public void The_heading_s_size_goes_with_the_panel_into_a_part_and_back_out_of_one()
    {
        // A panel kept as a part is where the words of the menu are: its
        // heading's place, how it sits, and now how big it is.
        const string Panelled = "{ headingSize: 22, panel: { left: 10, top: 10, width: 200, height: 200, colour: '#102030', opacity: 80 } }";

        // Kept as a panel or in a template it goes along; kept as the
        // buttons it does not. Taken from a panel it comes back, and taking
        // the buttons leaves the size the menu already had.
        Assert.Equal(
            "22 22 undefined 22 30",
            Ask("(function () { var asPanel = whatAFileSays(aPartToKeep(" + Panelled + ", 'panel').text);"
                + " var asTemplate = whatAFileSays(aPartToKeep(" + Panelled + ", 'template').text);"
                + " var asButtons = whatAFileSays(aPartToKeep({ headingSize: 22, buttons: { colour: '#102030' } }, 'buttons').text);"
                + " return [asPanel.headingSize, asTemplate.headingSize, typeof asButtons.headingSize,"
                + " aDesignWithAPart({}, asPanel, 'C:/parts').design.headingSize,"
                + " aDesignWithAPart({ headingSize: 30 }, asButtons, 'C:/parts').design.headingSize].join(' '); }())"));
    }

    [Fact]
    public void A_button_says_the_words_chosen_for_it_and_what_the_menu_says_while_it_works_keeps_its_meaning()
    {
        // 11 December 2026: the owner double clicked a button to rename it.
        // Chosen words take the place of the menu's own, whole or at the
        // start, so a set's "Install disc 1 of 2" says "Begin disc 1 of 2".
        const string Words = "{ 'Install': 'Begin', 'Exit': 'Leave', 'Copy and play': 'Take it home' }";

        Assert.Equal(
            "Begin|Begin disc 1 of 2|Leave|Take it home disc 2 of 3|Installing...|Play|Back|Install",
            Ask("[inTheWordsChosen('Install', " + Words + "), inTheWordsChosen('Install disc 1 of 2', " + Words + "),"
                + " inTheWordsChosen('Exit', " + Words + "), inTheWordsChosen('Copy and play disc 2 of 3', " + Words + "),"
                + " inTheWordsChosen('Installing...', " + Words + "), inTheWordsChosen('Play', " + Words + "),"
                + " inTheWordsChosen('Back', null), inTheWordsChosen('Install', 'nonsense')].join('|')"));

        // And back: which of its own words a button says, in either words.
        Assert.Equal(
            "Install|Install|Exit|Copy and play|Copy and install|",
            Ask("[theOwnWordOf('Begin', " + Words + "), theOwnWordOf('Install disc 1 of 2', null), theOwnWordOf('Leave', " + Words + "),"
                + " theOwnWordOf('Take it home disc 2 of 3', " + Words + "), theOwnWordOf('Copy and install', null), theOwnWordOf('Starting...', null)].join('|')"));
    }

    [Fact]
    public void Words_for_the_buttons_are_tidied_as_the_window_tidies_them()
    {
        // Only the menu's own words, one line, no longer than a button
        // holds, and none that says what the button says anyway.
        Assert.Equal(
            "{Install:Begin,Exit:A very long word for leavi}",
            Ask("shown(theWordsOfTheButtons({ Install: '  Begin\\n', Exit: 'A very long word for leaving the menu', Back: 'Back', Manual: '   ', Stop: 'Halt', Play: 7 }))"));
        Assert.Equal("null null null", Ask("[shown(theWordsOfTheButtons(null)), shown(theWordsOfTheButtons({})), shown(theWordsOfTheButtons(['Begin']))].join(' ')"));
    }

    [Fact]
    public void A_rename_changes_one_button_or_the_heading_and_an_empty_box_is_the_menu_s_own_words_again()
    {
        string asked = Ask(
            "(function () { var d = { words: { Exit: 'Leave' } }, out = [];"
            + " theWordsRenamed(d, { what: 'a button', own: 'Install' }, 'Begin'); out.push(shown(d.words));"
            + " theWordsRenamed(d, { what: 'a button', own: 'Exit' }, '   '); out.push(shown(d.words));"
            + " theWordsRenamed(d, { what: 'a button', own: 'Install' }, 'Install'); out.push(shown(d.words));"
            + " theWordsRenamed(d, { what: 'the heading' }, '  The   Knight\\u00A0of Hallownest '); out.push(d.menuHeading);"
            + " theWordsRenamed(d, { what: 'the heading' }, ''); out.push('[' + d.menuHeading + ']');"
            + " return out.join(' | '); }())");

        Assert.Equal("{Install:Begin,Exit:Leave} | {Install:Begin} | null | The Knight of Hallownest | []", asked);
    }

    [Fact]
    public void The_words_go_with_the_buttons_into_a_part_and_the_heading_typed_goes_only_to_the_window()
    {
        const string Dressed = "{ words: { Install: 'Begin' }, menuHeading: 'Hallownest', buttons: { colour: '#102030' }, panel: { left: 10, top: 10, width: 200, height: 200 } }";

        Assert.Equal(
            "{Install:Begin} undefined undefined undefined Begin",
            Ask("(function () { var asButtons = whatAFileSays(aPartToKeep(" + Dressed + ", 'buttons').text);"
                + " var asPanel = whatAFileSays(aPartToKeep(" + Dressed + ", 'panel').text);"
                + " var asTemplate = whatAFileSays(aPartToKeep(" + Dressed + ", 'template').text);"
                + " return [shown(asButtons.words), typeof asPanel.words, typeof asButtons.menuHeading, typeof asTemplate.menuHeading,"
                + " aDesignWithAPart({}, asButtons, 'C:/parts').design.words.Install].join(' '); }())"));

        // Saved beside the page, both: the words with the design, the
        // heading for the window. Neither when nothing was said.
        Assert.Equal(
            "{Install:Begin} Hallownest | undefined undefined",
            Ask("(function () { var a = whatAFileSays(theDesignWritten(theDesignOf({ design: " + Dressed + " }, true)));"
                + " var b = whatAFileSays(theDesignWritten(theDesignOf({ design: { panel: { left: 10 } } }, true)));"
                + " return shown(a.words) + ' ' + a.menuHeading + ' | ' + typeof b.words + ' ' + typeof b.menuHeading; }())"));
    }

    [Fact]
    public void A_menu_cut_to_its_border_comes_on_once_every_picture_has_arrived_or_two_seconds_have_gone()
    {
        // Filmed on 11 December 2026 from a real DVD-R: the shaped menu sat
        // on the screen white for 0.4 seconds before its picture appeared.
        Assert.Equal(
            "false true false true true true",
            Ask("[theMenuMayComeOn(0, 0, 3), theMenuMayComeOn(100, 3, 3), theMenuMayComeOn(1999, 2, 3),"
                + " theMenuMayComeOn(2000, 2, 3), theMenuMayComeOn(0, 0, 0), theMenuMayComeOn(10, 4, 3)].join(' ')"));
    }

    [Fact]
    public void The_pictures_a_menu_waits_for_are_read_from_the_styles_that_show_them()
    {
        Assert.Equal(
            "AUTORUN/design/1.png|background.png|a b.png||",
            Ask("[theAddressInAStyle('url(\"AUTORUN/design/1.png\")'), theAddressInAStyle('url(background.png)'),"
                + " theAddressInAStyle(\"url( 'a b.png' )\"), theAddressInAStyle('none'), theAddressInAStyle(null)].join('|')"));
    }

    [Fact]
    public void A_shaped_menu_comes_on_to_the_screen_after_its_first_screen_is_chosen_and_not_when_its_shape_is_cut()
    {
        string template = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        string design = File.ReadAllText(TheMenusFiles.AsBuilt("design.js"));
        string start = template[template.IndexOf("function start() {", StringComparison.Ordinal)..];
        string shaping = design[design.IndexOf("function takeTheShapeOfTheBorder() {", StringComparison.Ordinal)..];
        shaping = shaping[..shaping.IndexOf("\n}", StringComparison.Ordinal)];

        Assert.True(start.IndexOf("comeOnTheScreenOnceDrawn();", StringComparison.Ordinal) > start.IndexOf("showGame(0);", StringComparison.Ordinal));
        Assert.DoesNotContain("putTheWindowInTheMiddle", shaping, StringComparison.Ordinal);
        Assert.Contains("WAITING_TO_BE_DRAWN = true;", shaping, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_presses_let_go_close_together_are_a_double_click_and_a_third_starts_the_next()
    {
        // The page counts its own: the glass holds the mouse from each press
        // to its letting go, which is no place to wait for the browser's.
        string asked = Ask(
            "(function () { var out = []; arranging.lastLetGo = null;"
            + " out.push(edIsTheSecondOfTwo(100, 100, 1000)); out.push(edIsTheSecondOfTwo(102, 99, 1300));"
            + " out.push(edIsTheSecondOfTwo(102, 99, 1400));"
            + " out.push(edIsTheSecondOfTwo(300, 300, 5000)); out.push(edIsTheSecondOfTwo(300, 300, 5600));"
            + " out.push(edIsTheSecondOfTwo(400, 400, 9000)); out.push(edIsTheSecondOfTwo(420, 400, 9100));"
            + " return out.join(' '); }())");

        // Close and quick; the third a first again; too slow; too far.
        Assert.Equal("false true false false false false false", asked);
    }

    [Fact]
    public void While_words_are_typed_the_line_under_the_menu_says_how_and_a_press_anywhere_keeps_them()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));
        string say = editor[editor.IndexOf("function edSay(box, lines, others) {", StringComparison.Ordinal)..];
        string pressed = editor[editor.IndexOf("function edPressed() {", StringComparison.Ordinal)..];

        // Seen on the VM: the second press chose the buttons and said so over
        // how to type, and a press on the menu left the box open.
        Assert.True(say.IndexOf("arranging.renaming.says", StringComparison.Ordinal) < say.IndexOf("edBoxOfPart(part)", StringComparison.Ordinal));
        Assert.True(pressed.IndexOf("edStopRenaming(true);", StringComparison.Ordinal) < pressed.IndexOf("edPartAt(at.x, at.y)", StringComparison.Ordinal));
    }

    [Fact]
    public void Every_word_the_big_button_says_goes_through_the_one_door_that_puts_chosen_words_on()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.DoesNotContain("getElementById(\"doIt\").innerText", page, StringComparison.Ordinal);
        Assert.Contains("button.setAttribute(\"data-own\", says);", page, StringComparison.Ordinal);

        // And the buttons that always say the same are the ones the page has.
        foreach (string id in new[] { "chooserManual", "chooserExtras", "chooserExit", "manual", "extras", "back", "gameExit" })
        {
            Assert.Contains("id=\"" + id + "\"", page, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// What the window greys out once a part is arranged really does nothing
    /// to the menu: see <see cref="WhatArrangingTookOver"/>. Each choice is
    /// turned both ways under the same design, and the menu is the same.
    /// </summary>
    [Theory]
    [InlineData("{ listOn: 'right', corner: 'top', frame: 'none' }")]
    [InlineData("{ listOn: 'left', corner: 'top', frame: 'none' }")]
    [InlineData("{ listOn: 'left', corner: 'bottom', frame: 'none' }")]
    [InlineData("{ listOn: 'right', corner: 'bottom' }")]
    public void What_the_window_greys_once_arranged_moves_nothing(string look)
    {
        const string Arranged = "theDesignOf({ design: { panel: { left: 262, top: 10, width: 240, height: 370 }, corner: { left: 300, top: 420 } } }, true)";

        // The panel, its place and width, under any side and any column.
        Assert.Equal(
            "262,10,240,370",
            Ask($"(function () {{ var s = whereThePanelSits({Arranged}, {look}, 320); return [s.left, s.top, s.width, s.height].join(','); }})()"));

        // The small buttons, and the window's own cross beside them.
        Assert.Equal(
            "300,420;336,420;372,420|6",
            Ask($"(function () {{ var d = {Arranged}, all = [], i, at; for (i = 0; i < 3; i++) {{ at = whereACornerButtonGoes({look}, i, 3, d); all.push(at.left + ',' + at.top); }} return all.join(';') + '|' + howFarDownTheWindowsButtonsSit({look}, d); }})()"));
    }

    [Fact]
    public void Without_a_design_the_side_still_moves_the_cross_beside_a_row()
    {
        // As it always was: the row in the top right beside the cross, the
        // two level at 20. Only a row a design put somewhere lets them be.
        Assert.Equal("20", Ask("String(howFarDownTheWindowsButtonsSit({ listOn: 'left', corner: 'top', frame: 'none' }, null))"));
        Assert.Equal("20", Ask("String(howFarDownTheWindowsButtonsSit({ listOn: 'left', corner: 'top', frame: 'none' }, theDesignOf({ design: { panel: { left: 262, top: 10, width: 240, height: 370 } } }, true)))"));
    }

    // ------------------------------------------------- the corners cut round
    // xniwo, discwright#98, 20 December 2026: "Rounded corner options for a
    // menu when there is no border frame added".

    [Theory]
    [InlineData("12", "12")]
    [InlineData("99", "40")]
    [InlineData("-3", "0")]
    [InlineData("'round'", "0")]
    [InlineData("undefined", "0")]
    public void The_page_takes_the_corners_from_none_to_forty(string given, string taken)
    {
        Assert.Equal(taken, Ask("String(theDesignOf({ design: { rounded: " + given + " } }, false).rounded)"));
    }

    [Theory]
    // No frame, asked: cut round.
    [InlineData("{ rounded: 12 }", "none", "true true round:12")]
    // A frame: Windows draws the window, and rounds it itself.
    [InlineData("{ rounded: 12 }", "normal", "false false")]
    // Never asked.
    [InlineData("{ panel: { left: 10, top: 10, width: 200, height: 300 } }", "none", "false false")]
    // Cut to the border instead, which gives it its corners.
    [InlineData("{ border: 'design/1.png', shaped: true, rounded: 12 }", "none", "false true X:\\AUTORUN\\design\\1.png")]
    // A border that does not shape the window: the corners are cut.
    [InlineData("{ border: 'design/1.png', rounded: 12 }", "none", "true true round:12")]
    public void The_window_is_cut_round_only_with_no_frame_and_no_border_shaping_it(string design, string frame, string said)
    {
        Assert.Equal(
            said,
            Ask("(function () { var d = theDesignOf({ design: " + design + " }, false), look = { frame: '" + frame + "' };"
                + " return theWindowHasRoundCorners(d, look) + ' ' + theWindowIsCut(d, look) + ' ' + (theWindowIsCut(d, look) ? whatTheWindowIsCutTo(d, look, 'X:\\\\') : ''); }())"));
    }

    [Fact]
    public void The_disc_waits_for_the_helper_whenever_the_window_is_cut_either_way()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Contains("var SHAPED = DESIGNED && !ARRANGING && theWindowIsCut(DESIGN, DISC.look);", page, StringComparison.Ordinal);
        Assert.Contains("whatTheWindowIsCutTo(DESIGN, DISC.look, theDisc())),", File.ReadAllText(TheMenusFiles.AsBuilt("design.js")), StringComparison.Ordinal);
    }

    [Fact]
    public void What_round_corners_cut_is_only_the_corners_the_same_in_all_four()
    {
        // A 20 by 10 window cut round by 4: two pixels at each corner's
        // tip, then one, then none, and nothing between the corners.
        string cut = Ask("whatRoundCornersCut(20, 10, 4).join('')");

        Assert.Equal(200, cut.Length);
        Assert.Equal("11000000000000000011", cut[..20]);
        Assert.Equal("10000000000000000001", cut[20..40]);
        Assert.Equal(new string('0', 120), cut[40..160]);
        Assert.Equal("10000000000000000001", cut[160..180]);
        Assert.Equal("11000000000000000011", cut[180..200]);
    }

    [Fact]
    public void Square_cuts_nothing_and_rounder_than_the_menu_is_half_of_it()
    {
        Assert.DoesNotContain("1", Ask("whatRoundCornersCut(20, 10, 0).join('')"), StringComparison.Ordinal);
        Assert.Equal(Ask("whatRoundCornersCut(20, 10, 5).join('')"), Ask("whatRoundCornersCut(20, 10, 40).join('')"));
    }

    [Fact]
    public void The_corners_are_kept_in_the_design_only_when_round_and_say_the_newer_format()
    {
        Assert.Equal("{format:3,rounded:12,lineIn:corner}", Ask("shown(whatAFileSays(theDesignWritten(theDesignOf({ design: { rounded: 12 } }, true))))"));

        string square = Ask("shown(whatAFileSays(theDesignWritten(theDesignOf({ design: { headingAlign: 'center' } }, true))))");

        Assert.StartsWith("{format:1,", square, StringComparison.Ordinal);
        Assert.DoesNotContain("rounded", square, StringComparison.Ordinal);
    }

    [Fact]
    public void The_borders_tools_offer_square_and_round_and_plus_and_minus_change_how_round()
    {
        Assert.Equal(
            "0 12 16 12 1 0",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ panel: { left: 10, top: 10, width: 200, height: 300 } }",
                "var out = []; DISC.look = { frame: 'none' }; arranging.part = 'border'; edDrawTools(); out.push(DISC.design.rounded || 0);"
                + " pressTheButton('Round'); out.push(DISC.design.rounded); pressTheButton('+'); out.push(DISC.design.rounded);"
                + " pressTheButton('&#8211;'); out.push(DISC.design.rounded);"
                + " for (var n = 0; n < 9 && DISC.design.rounded > 1; n++) { pressTheButton('&#8211;'); } out.push(DISC.design.rounded);"
                + " pressTheButton('Square'); out.push(DISC.design.rounded); return out.join(' ');"));
    }

    [Fact]
    public void Plus_stops_at_forty()
    {
        Assert.Equal(
            "40 no",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ rounded: 40 }",
                "DISC.look = { frame: 'none' }; arranging.part = 'border'; edDrawTools(); pressTheButton('+');"
                + " return DISC.design.rounded + ' ' + (theTools().indexOf('edB off\" href=\"#\" onclick=\"; return false;\">+</a>') === -1 ? 'yes' : 'no');"));
    }

    [Fact]
    public void How_round_is_a_label_short_enough_for_the_tools_column()
    {
        // "How round" was cut to "How rounc" on the VM.
        Assert.Contains(
            "<label>Size</label>",
            AskOfAMenuStoodInFor("chooser", 28, "{ rounded: 12 }", "DISC.look = { frame: 'none' }; arranging.part = 'border'; edDrawTools(); return theTools();"),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("none", "The hatched corners are cut away.")]
    [InlineData("normal", "Only a menu with no window frame has its corners cut.")]
    public void The_tools_say_whether_the_corners_will_be_cut(string frame, string says)
    {
        Assert.Contains(
            says,
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ rounded: 12 }",
                "DISC.look = { frame: '" + frame + "' }; arranging.part = 'border'; edDrawTools(); return theTools();"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_window_cut_to_its_border_offers_no_corners()
    {
        Assert.DoesNotContain(
            "<label>Corners</label>",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ border: 'C:\\\\b.png', shaped: true }",
                "DISC.look = { frame: 'none' }; arranging.part = 'border'; edDrawTools(); return theTools();"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void While_arranging_the_cut_corners_are_drawn_and_kept_for_the_checks()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string outside = editor[editor.IndexOf("function edDrawTheOutside()", StringComparison.Ordinal)..];

        outside = outside[..outside.IndexOf("\n}\n", StringComparison.Ordinal)];

        Assert.Contains("wants = design.shaped === true && design.border ? design.border : design.rounded > 0 ? \"round:\" + design.rounded : \"\";", outside, StringComparison.Ordinal);
        Assert.Contains("arranging.outside = whatRoundCornersCut(STAGE_WIDE, STAGE_HIGH, design.rounded);\n        edPaintTheOutside(canvas.getContext(\"2d\"), arranging.outside);", outside, StringComparison.Ordinal);
    }

    [Fact]
    public void The_corners_go_with_the_border_kept_as_a_part_and_come_back_with_it()
    {
        Assert.Equal(
            "{format:3,kind:border,border:stone.png,rounded:12}",
            Ask("shown(whatAFileSays(aPartToKeep({ border: 'C:\\\\art\\\\stone.png', rounded: 12 }, 'border').text))"));

        Assert.Equal(
            "12",
            Ask("String(aDesignWithAPart({}, whatAFileSays('{\"format\": 2, \"kind\": \"border\", \"border\": \"stone.png\", \"rounded\": 12}'), 'C:\\\\parts').design.rounded)"));
    }

    [Fact]
    public async Task A_disc_with_round_corners_carries_them_and_what_cuts_them()
    {
        string disc = await ADiscWith(new MenuDesign(Rounded: 16), noFrame: true);
        string menu = Path.Combine(disc, "AUTORUN");

        Assert.Contains("    design: {rounded: 16", File.ReadAllText(Path.Combine(menu, "menu.hta")), StringComparison.Ordinal);
        Assert.Equal(MenuWriter.WhatShapesTheWindow(), File.ReadAllBytes(Path.Combine(menu, "shape.exe")));
    }

    [Fact]
    public async Task A_disc_with_a_frame_is_not_given_what_cuts_corners()
    {
        string disc = await ADiscWith(new MenuDesign(Rounded: 16), noFrame: false);

        Assert.False(File.Exists(Path.Combine(disc, "AUTORUN", "shape.exe")));
    }

    [Fact]
    public void What_cuts_the_window_knows_how_to_cut_its_corners_round()
    {
        // In what a disc carries, not only in the source kept beside it.
        Assert.True(Holds(MenuWriter.WhatShapesTheWindow(), System.Text.Encoding.ASCII.GetBytes("CreateRoundRectRgn")));
        Assert.True(Holds(MenuWriter.WhatShapesTheWindow(), System.Text.Encoding.Unicode.GetBytes("round:")));
    }

    // ------------------------------------------- every field reaches the disc

    [Fact]
    public async Task Every_field_a_design_keeps_reaches_the_discs_page_as_the_page_reads_it()
    {
        // The disc's page is written field by field, by MenuWriter, and the
        // design's file by MenuDesign. #485 added three fields to the second
        // and not the first: the games' letters, the lit ring and its width
        // were kept, arranged, shown by Try it, and missing from every disc
        // and every preview. Every field here is unlike the one it comes as,
        // and what the page makes of the disc's design must be what it makes
        // of the design's own file.
        MenuDesign design = new(
            Panel: new DesignPanel(20, 30, 300, 400, "#223344", 70),
            HeadingAlign: DesignAlign.Center,
            Buttons: new DesignButtons(40, 5, DesignAlign.Right, null, null, "#112233", 50, "#445566", "#ff8800", "#00ff66", 3, true),
            Corner: new DesignCorner(12, 14, true),
            WindowButtons: new DesignPlace(600, 8),
            Icons: new DesignIcons(Sound: new DesignIcon(Size: 30, Place: new DesignPlace(40, 50))),
            Heading: new DesignHeading(30, 40, 280),
            Actions: new DesignActions(30, 380, 260, true),
            Exit: new DesignExit(30, 430, 200),
            List: new DesignList(30, 100, 250, 260),
            HeadingSize: 30,
            Words: new Dictionary<string, string> { [MenuDesign.WordsAMenuSays[0]] = "Go on" },
            Line: new DesignLine(330, 440, 300),
            ListOfAGame: new DesignList(40, 120, 240, 200),
            Bar: new DesignBar(290, 100, 260, 10, "#101010", "#808080", true),
            LineIn: MenuDesign.LineUnderTheButtons,
            Progress: new DesignProgress("#ff0000", "#00ff00", 8, true),
            Rounded: 16,
            Fade: true,
            OpensAt: 150,
            Scanlines: 35);

        await TheDiscAgreesWithTheFile(design);

        // And with a second set of places, which leaves the list's second
        // box out of it.
        string apart = await TheDiscAgreesWithTheFile(design with
        {
            OnAGame = new MenuDesign(
                Panel: new DesignPanel(400, 10, 310, 420, "#334455", 60),
                HeadingAlign: DesignAlign.Right,
                HeadingSize: 22,
                Heading: new DesignHeading(31, 41, 281),
                Actions: new DesignActions(31, 381, 261, true),
                Exit: new DesignExit(31, 431, 201),
                Line: new DesignLine(331, 441, 301),
                List: new DesignList(31, 101, 251, 261),
                Bar: new DesignBar(291, 101, 261, 11, "#111111", "#818181", true),
                Corner: new DesignCorner(13, 15, true),
                Icons: new DesignIcons(Check: new DesignIcon(Place: new DesignPlace(61, 62)))),
        });

        Assert.Contains("onAGame:{panel:{left:400,", apart, StringComparison.Ordinal);
    }

    private async Task<string> TheDiscAgreesWithTheFile(MenuDesign design)
    {
        string page = File.ReadAllText(Path.Combine(await ADiscWith(design, noFrame: true), "AUTORUN", "menu.hta"));
        string line = page.Split('\n').Single(each => each.StartsWith("    design: ", StringComparison.Ordinal)).Trim().TrimEnd(',');
        string onTheDisc = line["design: ".Length..];

        File.WriteAllText(Path.Combine(_folder, "kept.json"), design.Tidied().Written(), new UTF8Encoding(false));

        string kept = Ask("shown(theDesignOf({ design: eval('(' + (function () { var s = new ActiveXObject('ADODB.Stream'), t; s.Type = 2; s.Charset = 'utf-8'; s.Open(); s.LoadFromFile('kept.json'); t = s.ReadText(); s.Close(); return t; }()) + ')') }, false))");
        string written = Ask("shown(theDesignOf({ design: " + onTheDisc + " }, false))");

        Assert.Equal(kept, written);

        // And the three that were missing are there to be compared.
        Assert.Contains("words:#FF8800", written, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("lit:#00FF66", written, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("litWidth:3", written, StringComparison.Ordinal);
        Assert.Contains("pushed:true", written, StringComparison.Ordinal);
        Assert.Contains("fade:true", written, StringComparison.Ordinal);

        return written;
    }

    // ------------------------------------------ the screens faded, the buttons pushed
    // xniwo, discwright#98, 20 December 2026: "A visual selection effect for
    // when you go back and fourth between menu screens ... eg a simple fade",
    // and "a separate visual effect option even for buttons".

    [Theory]
    [InlineData("{ fade: true }", "true false")]
    [InlineData("{ fade: 'yes', buttons: { pushed: 1 } }", "false false")]
    [InlineData("{ buttons: { pushed: true } }", "false true")]
    public void The_page_takes_the_fade_and_the_push_only_when_they_are_said_as_true(string design, string taken)
    {
        Assert.Equal(taken, Ask("(function () { var d = theDesignOf({ design: " + design + " }, false); return d.fade + ' ' + (d.buttons ? d.buttons.pushed : false); }())"));
    }

    [Theory]
    [InlineData(0, 250, "0")]
    [InlineData(-5, 250, "0")]
    [InlineData(125, 250, "0.5")]
    [InlineData(249, 250, "0.996")]
    [InlineData(250, 250, "1")]
    [InlineData(400, 250, "1")]
    [InlineData(10, 0, "1")]
    public void A_fading_screen_is_seen_from_none_to_all_of_it(int since, int lasting, string seen)
    {
        Assert.Equal(seen, Ask($"String(howMuchOfAFadingScreenIsSeen({since}, {lasting}))"));
    }

    [Fact]
    public void A_fade_lasts_a_quarter_of_a_second_drawn_every_25_milliseconds()
    {
        Assert.Equal("250 25", Ask("A_SCREEN_FADES_FOR + ' ' + A_FADE_IS_DRAWN_EVERY"));
    }

    private const string AFadeStoodInFor =
        "(function () { var out = [], screens = { a: { style: {} }, b: { style: {} } }, ticks = 0, cleared = 0;"
        + " document = { getElementById: function (id) { return screens[id] || null; } };"
        + " window = { setInterval: function (f, every) { ticks++; return 100 + ticks; }, clearInterval: function () { cleared++; } };"
        + " %THEN% return out.join(' '); }())";

    [Theory]
    // Asked, on the disc: the screen starts unseen and is drawn every 25 ms.
    [InlineData("DESIGN = { fade: true }; ARRANGING = false; fadeTheScreenIn('a'); out.push(screens.a.style.opacity, fading.timer, ticks);", "0 101 1")]
    // Not asked: nothing.
    [InlineData("DESIGN = { fade: false }; ARRANGING = false; fadeTheScreenIn('a'); out.push('[' + screens.a.style.opacity + ']', fading.timer, ticks);", "[undefined] 0 0")]
    // While arranging, the screens change at once, as the arranging page has them.
    [InlineData("DESIGN = { fade: true }; ARRANGING = true; fadeTheScreenIn('a'); out.push('[' + screens.a.style.opacity + ']', ticks);", "[undefined] 0")]
    // A second fade before the first is over stops it and leaves its screen seen.
    [InlineData("DESIGN = { fade: true }; ARRANGING = false; fadeTheScreenIn('a'); fadeTheScreenIn('b'); out.push('[' + screens.a.style.opacity + ']', screens.b.style.opacity, cleared, fading.timer);", "[] 0 1 102")]
    public void A_screen_is_faded_in_only_on_a_disc_whose_design_asked(string then, string said)
    {
        Assert.Equal(said, Ask(AFadeStoodInFor.Replace("%THEN%", then, StringComparison.Ordinal)));
    }

    [Fact]
    public void Each_screen_fades_in_only_when_it_takes_the_others_place()
    {
        string template = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains(
            "    var cameFromAGame = document.getElementById(\"gameScreen\").style.display === \"block\";\n\n    document.getElementById(\"gameScreen\").style.display = \"none\";",
            template, StringComparison.Ordinal);
        Assert.Contains("    if (cameFromAGame && DESIGNED) {\n        fadeTheScreenIn(\"chooserScreen\");\n    }", template, StringComparison.Ordinal);
        Assert.Contains(
            "    var cameFromTheList = document.getElementById(\"chooserScreen\").style.display === \"block\";\n\n    document.getElementById(\"chooserScreen\").style.display = \"none\";",
            template, StringComparison.Ordinal);
        Assert.Contains("    if (cameFromTheList && DESIGNED) {\n        fadeTheScreenIn(\"gameScreen\");\n    }", template, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ buttons: { pushed: true } }", true)]
    [InlineData("{ buttons: { pushed: true, picture: 'design/1.png' } }", true)]
    [InlineData("{ buttons: { height: 40 } }", false)]
    public void Buttons_asked_to_are_pushed_in_while_pressed_whatever_they_wear_and_a_dead_one_is_not(string design, bool pushed)
    {
        string rules = Ask("theRulesTheButtonsWear(theDesignOf({ design: " + design + " }, false), '')");

        Assert.Equal(pushed, rules.Contains(".btn:active { -ms-transform: translate(1px, 2px); transform: translate(1px, 2px); }", StringComparison.Ordinal));
        Assert.Equal(pushed, rules.Contains(".btn.dead:active { -ms-transform: none; transform: none; }", StringComparison.Ordinal));
    }

    [Fact]
    public void Both_are_kept_in_the_design_only_when_asked_and_say_the_newer_format()
    {
        Assert.Equal("{format:3,fade:true,lineIn:corner}", Ask("shown(whatAFileSays(theDesignWritten(theDesignOf({ design: { fade: true } }, true))))"));
        Assert.StartsWith("{format:3,buttons:", Ask("shown(whatAFileSays(theDesignWritten(theDesignOf({ design: { buttons: { pushed: true } } }, true))))"), StringComparison.Ordinal);
        Assert.StartsWith("{format:1,buttons:", Ask("shown(whatAFileSays(theDesignWritten(theDesignOf({ design: { buttons: { height: 40 } } }, true))))"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_panels_tools_offer_at_once_and_fade()
    {
        Assert.Equal(
            "false true false",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ panel: { left: 10, top: 10, width: 200, height: 300 } }",
                "var out = []; arranging.part = 'panel'; edDrawTools(); out.push(DISC.design.fade === true);"
                + " pressTheButton('Fade'); out.push(DISC.design.fade); pressTheButton('At once'); out.push(DISC.design.fade); return out.join(' ');"));
    }

    [Fact]
    public void The_buttons_tools_offer_still_and_pushed_in()
    {
        Assert.Equal(
            "false true false",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ buttons: { height: 40 } }",
                "var out = []; arranging.part = 'buttons'; edDrawTools(); out.push(DISC.design.buttons.pushed === true);"
                + " pressTheButton('Pushed in'); out.push(DISC.design.buttons.pushed); pressTheButton('Still'); out.push(DISC.design.buttons.pushed); return out.join(' ');"));
    }

    [Fact]
    public void The_fade_goes_with_the_panel_kept_as_a_part_and_comes_back_with_it()
    {
        Assert.Equal(
            "{format:3,kind:panel,fade:true}",
            Ask("shown(whatAFileSays(aPartToKeep({ fade: true }, 'panel').text))"));

        Assert.Equal(
            "true",
            Ask("String(aDesignWithAPart({}, whatAFileSays('{\"format\": 2, \"kind\": \"panel\", \"fade\": true}'), 'C:\\\\parts').design.fade)"));
    }

    // ------------------------------------------------------ a picture on top
    // xniwo, discwright#98, 20 December 2026: "A way to keep the editor
    // 'added image' on top".

    [Theory]
    [InlineData("true", "true")]
    [InlineData("'yes'", "undefined")]
    [InlineData("false", "undefined")]
    public void The_page_takes_on_top_only_when_it_is_said_as_true(string said, string taken)
    {
        Assert.Equal(taken, Ask("String(theDesignOf({ design: { pictures: [{ file: 'design/1.png', left: 1, top: 2, width: 30, height: 40, onTop: " + said + " }] } }, false).pictures[0].onTop)"));
    }

    private const string TwoLayers =
        "function aLayer(name) { var l = { name: name, children: [], moved: 0 };"
        + " l.appendChild = function (c) { if (c.parentNode) { c.parentNode.removeChild(c); } l.children.push(c); c.parentNode = l; l.moved++; };"
        + " l.removeChild = function (c) { var i; for (i = 0; i < l.children.length; i++) { if (l.children[i] === c) { l.children.splice(i, 1); } } c.parentNode = null; };"
        + " return l; }\n"
        + "function ids(l) { var s = [], i; for (i = 0; i < l.children.length; i++) { s.push(l.children[i].id); } return s.join(','); }\n";

    [Fact]
    public void A_layer_keeps_the_pictures_the_design_still_has_by_their_place_and_lets_the_rest_go()
    {
        Assert.Equal(
            "picture0,picture1 | kept 0 1",
            Ask("(function () { " + TwoLayers.Replace("\n", " ", StringComparison.Ordinal)
                + " var l = aLayer('a'), drawn = []; l.appendChild({ id: 'picture0' }); l.appendChild({ id: 'picture2' }); l.appendChild({ id: 'picture1' });"
                + " DESIGN = { pictures: [{}, {}] }; keepThePicturesOf(l, drawn);"
                + " return ids(l) + ' | kept ' + drawn[0].id.replace('picture', '') + ' ' + drawn[1].id.replace('picture', ''); }())"));
    }

    [Fact]
    public void A_layer_is_put_back_in_the_designs_order_only_when_it_is_out_of_it()
    {
        Assert.Equal(
            "picture0,picture2 moved 2 | picture0,picture2 moved 0",
            Ask("(function () { " + TwoLayers.Replace("\n", " ", StringComparison.Ordinal)
                + " var l = aLayer('a'), m = aLayer('b'); l.appendChild({ id: 'picture2' }); l.appendChild({ id: 'picture0' }); l.moved = 0;"
                + " thePicturesInTheirOrder(l); m.appendChild({ id: 'picture0' }); m.appendChild({ id: 'picture2' }); m.moved = 0; thePicturesInTheirOrder(m);"
                + " return ids(l) + ' moved ' + l.moved + ' | ' + ids(m) + ' moved ' + m.moved; }())"));
    }

    private const string APageWithAPictureOnTop =
        "var over = { style: {} }, img = { parentNode: over, style: { visibility: 'visible' } }, under = { clicked: 0, click: function () { under.clicked++; } }, other = { parentNode: {} }, seen = [];"
        + " document = { getElementById: function (id) { return id === 'picturesOnTop' ? over : null; },"
        + " elementFromPoint: function (x, y) { seen.push((over.style.display === 'none' || (img.style.visibility !== 'visible' && over.style.visibility === 'hidden') ? 'gone' : 'there') + '@' + x + ',' + y); return under; } };";

    [Fact]
    public void The_pointer_goes_through_a_picture_on_top_to_what_is_under_it_and_nothing_else_changes()
    {
        Assert.Equal(
            "under | gone@40,50 | back again [] | another element is itself | nothing is nothing",
            Ask("(function () { " + APageWithAPictureOnTop
                + " var found = throughAPictureOnTop(img, 40, 50);"
                + " return (found === under ? 'under' : 'not') + ' | ' + seen.join(' ') + ' | back again [' + over.style.display + ']'"
                + " + ' | another element is ' + (throughAPictureOnTop(other, 1, 1) === other ? 'itself' : 'changed')"
                + " + ' | nothing is ' + (throughAPictureOnTop(null, 1, 1) === null ? 'nothing' : 'something'); }())"));
    }

    [Theory]
    [InlineData(false, "false clicked 1")]
    [InlineData(true, "true clicked 0")]
    public void A_press_on_a_picture_on_top_is_a_press_on_what_is_under_it_but_not_while_arranging(bool arranging, string said)
    {
        Assert.Equal(
            said,
            Ask("(function () { " + APageWithAPictureOnTop
                + " window = { event: { srcElement: img, clientX: 40, clientY: 50 } }; ARRANGING = " + (arranging ? "true" : "false") + ";"
                + " return aPressGoesThroughAPictureOnTop() + ' clicked ' + under.clicked; }())"));
    }

    [Fact]
    public void The_page_draws_pictures_on_top_in_a_layer_over_the_panel_and_under_the_arranging_pages_own()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("    <img id=\"border\" alt=\"\" />\n    <div id=\"picturesOnTop\" onclick=\"return !DESIGNED || aPressGoesThroughAPictureOnTop();\"></div>\n    <div id=\"panel\">", page, StringComparison.Ordinal);

        // Over the small buttons (5) and the list's bar (6), under the
        // arranging page's cut-away (40), grid (45) and glass (50). No size
        // of its own, so it catches nothing but its pictures.
        Assert.Contains("#picturesOnTop { position: absolute; left: 0; top: 0; width: 0; height: 0; overflow: visible; z-index: 20; }", page, StringComparison.Ordinal);
        Assert.Contains("(DESIGN.pictures[at].onTop === true ? heldOnTop : held).appendChild(picture);", File.ReadAllText(TheMenusFiles.AsBuilt("design.js")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, "picture0")]
    [InlineData(false, "list")]
    public void While_arranging_a_picture_on_top_answers_before_what_it_is_over(bool onTop, string part)
    {
        Assert.Equal(
            part,
            AskOfAMenuStoodInFor(
                "chooser", 28,
                "{ list: { left: 500, top: 100, width: 200, height: 200 }, pictures: [{ file: 'C:\\\\x.png', left: 520, top: 120, width: 60, height: 60, onTop: " + (onTop ? "true" : "false") + " }] }",
                "node('picture0', null, 530, 140, 60, 60); arranging.part = ''; return edPartAt(540, 140);"));
    }

    [Fact]
    public void A_pictures_tools_offer_behind_and_on_top_and_say_which()
    {
        Assert.Equal(
            "true yes | false no",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ pictures: [{ file: 'C:\\\\x.png', left: 20, top: 20, width: 60, height: 60 }] }",
                "var out = []; arranging.part = 'picture0'; edDrawTools(); pressTheButton('On top'); edDrawTools();"
                + " out.push(DISC.design.pictures[0].onTop + ' ' + (theTools().indexOf('drawn over everything') >= 0 ? 'yes' : 'no'));"
                + " pressTheButton('Behind'); edDrawTools(); out.push(DISC.design.pictures[0].onTop + ' ' + (theTools().indexOf('drawn over everything') >= 0 ? 'yes' : 'no'));"
                + " return out.join(' | ');"));
    }

    [Fact]
    public void A_picture_on_top_is_kept_in_the_design_and_says_the_newer_format()
    {
        string kept = Ask("shown(whatAFileSays(theDesignWritten(theDesignOf({ design: { pictures: [{ file: 'C:\\\\x.png', left: 20, top: 20, width: 60, height: 60, onTop: true }] } }, true))))");

        Assert.StartsWith("{format:3,pictures:[{", kept, StringComparison.Ordinal);
        Assert.Contains("onTop:true", kept, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_disc_carries_a_picture_on_top()
    {
        string picture = APicture("logo.png", 5);
        string disc = await ADiscWith(new MenuDesign(Pictures: [new DesignPicture(picture, 10, 20, 100, 50, OnTop: true)]), noFrame: false);

        Assert.Contains("file: \"design/1.png\", left: 10, top: 20, width: 100, height: 50, onTop: true", File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta")), StringComparison.Ordinal);
    }

    // ------------------------------------------- a picture kept to some screens
    // xniwo, discwright#98, 20 December 2026: "DW could have a different
    // background for the main menu and game menu."

    [Theory]
    [InlineData("'list'", "list")]
    [InlineData("'games'", "games")]
    [InlineData("'menu'", "undefined")]
    [InlineData("true", "undefined")]
    public void The_page_takes_a_screen_only_when_it_is_one_it_knows(string said, string taken)
    {
        Assert.Equal(taken, Ask("String(theDesignOf({ design: { pictures: [{ file: 'design/1.png', left: 1, top: 2, width: 30, height: 40, shownOn: " + said + " }] } }, false).pictures[0].shownOn)"));
    }

    [Theory]
    [InlineData("{ shownOn: 'list' }", "list yes | games no")]
    [InlineData("{ shownOn: 'games' }", "list no | games yes")]
    [InlineData("{}", "list yes | games yes")]
    [InlineData("{ shownOn: 'menu' }", "list yes | games yes")]
    public void A_picture_kept_to_a_screen_is_drawn_only_there_and_any_other_everywhere(string picture, string said)
    {
        Assert.Equal(said, Ask("'list ' + (aPictureIsOnTheScreen(" + picture + ", 'list') ? 'yes' : 'no') + ' | games ' + (aPictureIsOnTheScreen(" + picture + ", 'games') ? 'yes' : 'no')"));
    }

    [Fact]
    public void The_page_going_to_another_screen_draws_the_pictures_kept_to_it_and_puts_the_others_away()
    {
        Assert.Equal(
            "[none] [] [] | [] [none] [] | list",
            Ask("(function () { function anImg() { return { style: {}, worn: {}, getAttribute: function (n) { return this.worn[n] || null; }, setAttribute: function (n, v) { this.worn[n] = v; }, removeAttribute: function (n) { delete this[n]; } }; } var els = [anImg(), anImg(), anImg()], out = [];"
                + " document = { getElementById: function (id) { return els[Number(id.replace('picture', ''))] || null; } };"
                + " DESIGN = { pictures: [{ shownOn: 'list' }, { shownOn: 'games' }, {}] };"
                + " function seen() { return '[' + els[0].style.display + '] [' + els[1].style.display + '] [' + els[2].style.display + ']'; }"
                + " thePicturesAreOn('games'); out.push(seen()); thePicturesAreOn('list'); out.push(seen()); thePicturesAreOn('anything'); out.push(picturesAreOn);"
                + " return out.join(' | '); }())"));
    }

    [Fact]
    public void The_page_says_which_screen_it_went_to_and_draws_each_picture_for_it()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);
        int chooser = page.IndexOf("function showChooser()", StringComparison.Ordinal);
        int game = page.IndexOf("function showGame(index)", StringComparison.Ordinal);

        Assert.Contains("    if (DESIGNED) {\n        thePicturesAreOn(\"list\");\n    }", page[chooser..page.IndexOf("var rows", chooser, StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.Contains("    if (DESIGNED) {\n        thePicturesAreOn(\"games\", game);\n    }", page[game..page.IndexOf("if (DISC.games.length < 2)", game, StringComparison.Ordinal)], StringComparison.Ordinal);
        // Drawn for the screen showing as the design is put on, not only as
        // the screen changes: a picture changed while arranging stays kept.
        Assert.Contains("        showAPictureOrNot(picture, DESIGN.pictures[at]);\n\n        picture.style.left = ", File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("list", "list", "picture0")]
    [InlineData("games", "list", "")]
    [InlineData("games", "games", "picture0")]
    [InlineData("", "games", "picture0")]
    public void While_arranging_a_picture_is_found_only_on_a_screen_it_is_drawn_on(string keptTo, string on, string part)
    {
        Assert.Equal(
            part,
            AskOfAMenuStoodInFor(
                "chooser", 28,
                "{ list: { left: 500, top: 100, width: 200, height: 200 }, pictures: [{ file: 'C:\\\\x.png', left: 20, top: 120, width: 60, height: 60" + (keptTo == "" ? "" : ", shownOn: '" + keptTo + "'") + " }] }",
                "node('picture0', null, 20, 120, 60, 60); picturesAreOn = '" + on + "'; arranging.part = ''; return edPartAt(40, 140);"));
    }

    [Fact]
    public void A_pictures_tools_keep_it_to_a_screen_and_show_that_screen()
    {
        Assert.Equal(
            "games game 0 | list chooserScreen | undefined chooserScreen",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ pictures: [{ file: 'C:\\\\x.png', left: 20, top: 20, width: 60, height: 60 }] }",
                "var out = []; arranging.part = 'picture0'; edDrawTools(); pressTheButton('Games'); edDrawTools();"
                + " out.push(DISC.design.pictures[0].shownOn + ' ' + theScreenShowing());"
                + " pressTheButton('Main menu'); edDrawTools(); out.push(DISC.design.pictures[0].shownOn + ' ' + theScreenShowing());"
                + " pressTheButton('All'); edDrawTools(); out.push(DISC.design.pictures[0].shownOn + ' ' + theScreenShowing());"
                + " return out.join(' | ');"));
    }

    [Fact]
    public void A_disc_of_one_game_offers_no_screen_to_keep_a_picture_to()
    {
        Assert.Equal(
            "two games yes | one game no",
            AskOfAMenuStoodInFor(
                "game", 28, "{ pictures: [{ file: 'C:\\\\x.png', left: 20, top: 20, width: 60, height: 60 }] }",
                "var out = []; arranging.part = 'picture0'; edDrawTools(); out.push('two games ' + (theTools().indexOf('Shown on') >= 0 ? 'yes' : 'no'));"
                + " DISC.games = [{}]; edDrawTools(); out.push('one game ' + (theTools().indexOf('Shown on') >= 0 ? 'yes' : 'no'));"
                + " return out.join(' | ');"));
    }

    // The size of the menu, twice it, a screen's shape, one standing up, a
    // small one, and one so long that it is squeezed after all.
    [Theory]
    [InlineData(760, 480, "0,0,760,480")]
    [InlineData(1520, 960, "0,0,760,480")]
    [InlineData(1920, 1080, "-46,0,853,480")]
    [InlineData(900, 1200, "0,-266,760,1013")]
    [InlineData(20, 10, "-100,0,960,480")]
    [InlineData(8000, 500, "-760,0,2280,480")]
    public void Fill_the_menu_covers_the_menu_with_a_picture_in_its_own_shape(int wide, int high, string box)
    {
        Assert.Equal(
            box,
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ pictures: [{ file: 'C:\\\\x.png', left: 20, top: 30, width: 60, height: 40 }] }",
                "arranging.part = 'picture0'; Image = function () { this.width = " + wide + "; this.height = " + high + "; probe = this; }; edDrawTools(); pressTheButton('Fill the menu'); probe.onload(); var p = DISC.design.pictures[0];"
                + " return [p.left, p.top, p.width, p.height].join(',');"));
    }

    [Fact]
    public void A_picture_kept_to_a_screen_is_kept_in_the_design_and_says_the_newer_format()
    {
        string kept = Ask("shown(whatAFileSays(theDesignWritten(theDesignOf({ design: { pictures: [{ file: 'C:\\\\\\\\x.png', left: 0, top: 0, width: 760, height: 480, shownOn: 'games' }] } }, true))))");

        Assert.StartsWith("{format:3,pictures:[{", kept, StringComparison.Ordinal);
        Assert.Contains("shownOn:games", kept, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_disc_carries_a_picture_kept_to_the_games_screens()
    {
        string picture = APicture("second.png", 7);
        string disc = await ADiscWith(new MenuDesign(Pictures: [new DesignPicture(picture, 0, 0, 760, 480, ShownOn: "games")]), noFrame: false);

        Assert.Contains("file: \"design/1.png\", left: 0, top: 0, width: 760, height: 480, shownOn: \"games\"", File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta")), StringComparison.Ordinal);
    }

    // ------------------------------------------------- the two screens placed apart
    // xniwo, discwright#98, 20 December 2026: "Making the Main Menu and Game
    // menu positioning completely independent".

    private const string TwoPanels = "{ panel: { left: 500, top: 0, width: 250, height: 480 }, onAGame: { panel: { left: 20, top: 30, width: 200, height: 400 }, exit: { left: 9, top: 8, width: 90 } } }";

    [Fact]
    public void The_screen_in_sight_has_its_own_places_in_front_and_going_back_changes_nothing()
    {
        Assert.Equal(
            "false 500 none | true 20 9 | false | true 500 none | same true",
            Ask("(function () { var D = " + TwoPanels + ", was = shown(D), out = [], c;"
                + " function now() { return D.panel.left + ' ' + (D.exit ? D.exit.left : 'none'); }"
                + " c = putThePlacesInFront(D, false); out.push(c + ' ' + now()); c = putThePlacesInFront(D, true); out.push(c + ' ' + now());"
                + " out.push(String(putThePlacesInFront(D, true))); c = putThePlacesInFront(D, false); out.push(c + ' ' + now());"
                + " out.push('same ' + (shown(theDesignOf({ design: D }, true)) === shown(theDesignOf({ design: " + TwoPanels + " }, true)))); return out.join(' | '); }())"));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{ panel: { left: 500, top: 0, width: 250, height: 480 } }")]
    [InlineData("{ onAGame: 'yes', panel: { left: 500, top: 0, width: 250, height: 480 } }")]
    public void A_design_with_one_set_of_places_is_left_alone(string design)
    {
        Assert.Equal("false true", Ask("(function () { var D = " + design + ", was = shown(D); return putThePlacesInFront(D, true) + ' ' + (shown(D) === was); }())"));
    }

    [Fact]
    public void A_file_has_the_main_menus_places_in_front_whichever_screen_is_in_sight()
    {
        Assert.Equal(
            "true true 20",
            Ask("(function () { var D = theDesignOf({ design: " + TwoPanels + " }, true), first = theDesignWritten(D), second; putThePlacesInFront(D, true); second = theDesignWritten(D);"
                + " return (first === second) + ' ' + (first.indexOf('gameInFront') < 0) + ' ' + D.panel.left; }())"));
    }

    [Fact]
    public void Going_to_another_screen_draws_the_menu_again_only_when_its_places_are_others()
    {
        Assert.Equal(
            "1 20 | 1 | 2 500 | one set 0",
            Ask("(function () { var drew = 0, out = []; wearTheDesign = function () { drew++; }; DESIGN = null; DISC = { design: " + TwoPanels + " };"
                + " thePicturesAreOn('games'); out.push(drew + ' ' + DISC.design.panel.left); thePicturesAreOn('games'); out.push(String(drew));"
                + " thePicturesAreOn('list'); out.push(drew + ' ' + DISC.design.panel.left);"
                + " drew = 0; DISC = { design: { panel: { left: 1, top: 1, width: 200, height: 200 } } }; thePicturesAreOn('games'); out.push('one set ' + drew); return out.join(' | '); }())"));
    }

    [Fact]
    public void Placed_each_its_own_way_a_part_moved_on_one_screen_stays_on_the_other_and_undo_goes_back()
    {
        Assert.Equal(
            "apart 40 | game 300 | main 40 | game again 310 | undone 300 | main still 40 | together again none",
            AskOfAMenuStoodInFor(
                "chooser", 28, "{ panel: { left: 40, top: 0, width: 250, height: 480 }, pictures: [] }",
                "var out = []; function on(s) { show(s === 'games' ? 'game' : 'chooser'); thePicturesAreOn(s); } function at() { return theDesign().panel.left; }"
                + " edDrawTools(); pressTheButton('Each its own way'); out.push('apart ' + theDesign().onAGame.panel.left);"
                + " on('games'); edDo(function (d) { d.panel.left = 300; }); out.push('game ' + at()); on('list'); out.push('main ' + at()); on('games'); edDo(function (d) { d.panel.left = 310; }); out.push('game again ' + at());"
                + " edUndo(); out.push('undone ' + at()); on('list'); out.push('main still ' + at()); edUndo(); edUndo(); out.push('together again ' + (theDesign().onAGame ? 'still' : 'none')); return out.join(' | ');"));
    }

    [Theory]
    [InlineData("games", "300 undefined undefined")]
    [InlineData("list", "40 undefined undefined")]
    public void Put_together_again_the_screen_in_sight_is_the_one_kept(string on, string left)
    {
        Assert.Equal(
            left,
            AskOfAMenuStoodInFor(
                on == "games" ? "game" : "chooser", 28, "{ panel: { left: 40, top: 0, width: 250, height: 480 }, onAGame: { panel: { left: 300, top: 0, width: 250, height: 480 } }, pictures: [] }",
                "thePicturesAreOn('" + on + "'); edDrawTools(); pressTheButton('Together'); var d = theDesign(); return [d.panel.left, String(d.onAGame), String(d.gameInFront)].join(' ');"));
    }

    [Fact]
    public void The_games_list_that_was_somewhere_else_already_stays_there_when_the_screens_part()
    {
        Assert.Equal(
            "50 200 undefined",
            Ask("(function () { var D = { list: { left: 50, top: 60, width: 200, height: 100 }, listOfAGame: { left: 200, top: 60, width: 200, height: 100 } }; placeTheScreensApart(D, true);"
                + " return [D.list.left, D.onAGame.list.left, String(D.listOfAGame)].join(' '); }())"));
    }

    [Fact]
    public void A_number_typed_on_a_games_screen_is_that_screens_and_the_other_keeps_its_own()
    {
        // Typed, the whole design is tidied and put back, and must still
        // know which screen's places it has in front.
        Assert.Equal(
            "true 77 40 | 40 77",
            AskOfAMenuStoodInFor(
                "game", 28, "{ panel: { left: 40, top: 0, width: 250, height: 480 }, onAGame: { panel: { left: 300, top: 0, width: 250, height: 480 } }, pictures: [] }",
                "var d, out; thePicturesAreOn('games'); arranging.part = 'panel'; things['panel.left'] = { value: '77' }; edTyped('panel.left'); d = theDesign();"
                + " out = [String(d.gameInFront), d.panel.left, d.onAGame.panel.left].join(' '); show('chooser'); thePicturesAreOn('list'); d = theDesign(); return out + ' | ' + d.panel.left + ' ' + d.onAGame.panel.left;"));
    }

    [Theory]
    [InlineData("{}", "panel")]
    [InlineData("{ lineIn: 'corner' }", "corner")]
    [InlineData("{ lineIn: 'elsewhere' }", "panel")]
    public void Where_the_games_screens_line_rests_is_always_said(string places, string lineIn)
    {
        Assert.Equal(lineIn, Ask("theDesignOf({ design: { onAGame: " + places + " } }, true).onAGame.lineIn"));
    }

    [Fact]
    public void A_small_buttons_place_is_its_screens_and_its_picture_the_whole_menus()
    {
        // The window's own cross is the window's, wherever it was put.
        Assert.Equal(
            "main s.png 10 row 700 | game s.png row 55 700 | main s.png 10 row 700",
            Ask("(function () { var D = theDesignOf({ design: { icons: { sound: { picture: 's.png', left: 10, top: 11 }, close: { left: 700, top: 5 } }, onAGame: { icons: { check: { left: 55, top: 56 }, close: { left: 1, top: 1 } } } } }, true), out = [];"
                + " function now(w) { var i = D.icons; function at(n) { return i[n] && sitsApart(i[n]) ? i[n].left : 'row'; } out.push([w, i.sound.picture.replace(/^.*\\\\/, ''), at('sound'), at('check'), at('close')].join(' ')); }"
                + " now('main'); putThePlacesInFront(D, true); now('game'); putThePlacesInFront(D, false); now('main'); return out.join(' | '); }())"));
    }

    [Fact]
    public void A_line_the_page_put_in_its_corner_is_let_go_of_once_the_menu_is_arranged()
    {
        string wears = File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("if (DESIGN && under && under.className === \"inItsCorner\") {\n        under.className = \"\";\n        under.style.left = \"\";\n        under.style.top = \"\";\n        under.style.width = \"\";", wears, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_screens_begin_where_they_are_and_the_one_is_not_the_other()
    {
        // The same thing in both would move on both.
        Assert.Equal(
            "true false panel",
            Ask("(function () { var D = { panel: { left: 40, top: 5, width: 250, height: 300 } }; placeTheScreensApart(D, true);"
                + " return (D.onAGame.panel.left === D.panel.left && D.onAGame.panel.top === D.panel.top) + ' ' + (D.onAGame.panel === D.panel) + ' ' + D.onAGame.lineIn; }())"));
    }

    [Fact]
    public void A_disc_of_one_game_offers_no_screens_to_place_apart_and_the_list_offers_no_second_box()
    {
        Assert.Equal(
            "two true | one false | together true | apart false",
            AskOfAMenuStoodInFor(
                "game", 28, "{ list: { left: 50, top: 60, width: 200, height: 100 }, pictures: [] }",
                "var out = []; function offers(w) { return theTools().indexOf(w) >= 0; } arranging.part = 'list'; thePicturesAreOn('games');"
                + " edDrawTools(); out.push('two ' + offers('Each its own way')); DISC.games = [{}]; edDrawTools(); out.push('one ' + offers('Each its own way')); DISC.games = [{}, {}];"
                + " edDrawTools(); out.push('together ' + offers('Its own place here')); pressTheButton('Each its own way'); edDrawTools(); out.push('apart ' + offers('Its own place here')); return out.join(' | ');"));
    }

    /// <summary>Three pictures on a menu that is being arranged, the first two side by side, and what they come to.</summary>
    private string AskOfThreePictures(string then, string more = "") => AskOfAMenuStoodInFor(
        "chooser", 28,
        "{ pictures: [{ file: 'C:\\a.png', left: 40, top: 40, width: 60, height: 40 }, { file: 'C:\\b.png', left: 140, top: 44, width: 60, height: 40 }, { file: 'C:\\c.png', left: 300, top: 300, width: 60, height: 40 }]" + more + " }",
        "node('picture0', null, 50, 60, 60, 40); node('picture1', null, 150, 64, 60, 40); node('picture2', null, 310, 320, 60, 40); node('edEach', null, 0, 0, 0, 0); wearTheDesign();"
            + " function at() { var p = DISC.design.pictures, o = [], i; for (i = 0; i < p.length; i++) { o.push(p[i].left + ',' + p[i].top); } return o.join(' '); }"
            + " function chosen() { return edTheChosen().join('+') || 'none'; }"
            + " function key(code, how) { how = how || {}; window.event = { keyCode: code, ctrlKey: !!how.ctrl, shiftKey: !!how.shift, srcElement: null }; edKey(); }"
            + " var out = [], C = { ctrl: true }, S = { shift: true }, A = { alt: true }; " + then + " return out.join(' | ');");

    [Theory]
    [InlineData("C")]
    [InlineData("S")]
    public void Ctrl_or_Shift_and_a_click_chooses_one_more_and_again_takes_it_out(string held)
    {
        Assert.Equal(
            "picture0 | picture0+picture1 | picture0+picture1+picture2 | picture0+picture2 | picture2 | none",
            AskOfThreePictures(
                "function one(x, y) { press(x, y, " + held + "); letGo(); out.push(chosen()); }"
                    + " one(50, 50); one(150, 50); one(310, 310); one(150, 50); one(50, 50); one(310, 310);"));
    }

    [Fact]
    public void Several_are_dragged_together_by_any_of_them_and_one_undo_puts_them_all_back()
    {
        Assert.Equal(
            "70,60 170,64 300,300 | picture0+picture1 | undo 1 | 40,40 140,44 300,300 | 70,60 170,64 300,300",
            AskOfThreePictures(
                "press(50, 50); letGo(); press(150, 50, C); letGo(); press(150, 50); move(180, 70, A); letGo(); out.push(at()); out.push(chosen());"
                    + " out.push('undo ' + arranging.undo.length); edUndo(); out.push(at()); edRedo(); out.push(at());"));
    }

    [Fact]
    public void One_more_is_chosen_and_dragged_in_the_one_press()
    {
        Assert.Equal(
            "70,60 170,64 300,300",
            AskOfThreePictures("press(50, 50); letGo(); press(150, 50, C); move(180, 70, { ctrl: true, alt: true }); letGo(); out.push(at());"));
    }

    [Fact]
    public void A_drag_that_began_with_Ctrl_on_one_already_chosen_takes_none_out()
    {
        Assert.Equal(
            "70,60 170,64 300,300 | picture0+picture1",
            AskOfThreePictures(
                "press(50, 50); letGo(); press(150, 50, C); letGo(); press(150, 50, C); move(180, 70, { ctrl: true, alt: true }); letGo(); out.push(at()); out.push(chosen());"));
    }

    [Fact]
    public void Several_let_go_of_where_they_were_pressed_leaves_the_one_chosen_alone()
    {
        Assert.Equal(
            "picture1 | 40,40 140,44 300,300",
            AskOfThreePictures("press(50, 50); letGo(); press(150, 50, C); letGo(); press(150, 50); letGo(); out.push(chosen()); out.push(at());"));
    }

    [Fact]
    public void At_the_edge_of_the_menu_several_stop_together_and_keep_their_places_among_themselves()
    {
        // A picture may hang off by half: the first stops at 30 past the
        // left edge, and the second a hundred further along as it began.
        Assert.Equal(
            "-30,40 70,44 300,300",
            AskOfThreePictures("press(50, 50); letGo(); press(150, 50, C); letGo(); press(150, 50); move(-400, 50, A); letGo(); out.push(at());"));
    }

    [Fact]
    public void The_arrow_keys_move_several_together_and_Delete_takes_off_every_picture_chosen()
    {
        Assert.Equal(
            "41,40 141,44 300,300 | 41,50 141,54 300,300 | 141,54 | none | undo 3 | 41,50 141,54 300,300",
            AskOfThreePictures(
                "edChooseThese(['picture0', 'picture1']); key(39); out.push(at()); key(40, S); out.push(at());"
                    + " edChooseThese(['picture0', 'picture2']); key(46); out.push(at()); out.push(chosen()); out.push('undo ' + arranging.undo.length); edUndo(); out.push(at());"));
    }

    [Fact]
    public void Several_are_pulled_by_the_others_and_never_by_one_another()
    {
        // Their box let go three short of ending level with the third, it
        // is pulled level, and both go with it.
        // Nothing among what pulls them is one of them.
        Assert.Equal(
            "200,296 300,300 300,300 | no",
            AskOfThreePictures(
                "press(50, 50); letGo(); press(150, 50, C); letGo(); var o = edWhatElseIsThere('several'), i, mine = 'no'; for (i = 0; i !== o.length; i++) { if (o[i].name === 'picture0' || o[i].name === 'picture1') { mine = 'yes'; } }"
                    + " press(150, 50); move(310, 303); letGo(); out.push(at()); out.push(mine);"));
    }

    [Fact]
    public void A_box_drawn_from_an_empty_place_chooses_what_is_wholly_inside_it()
    {
        Assert.Equal(
            "picture0+picture1 | nothing said | none | picture2+picture0 | not moved 40,40 140,44 300,300 | nothing to undo 0",
            AskOfThreePictures(
                "press(10, 10); move(210, 100); letGo(); out.push(chosen()); out.push(arranging.note ? 'still says ' + arranging.note : 'nothing said');"
                    + " press(10, 10); move(80, 70); letGo(); out.push(chosen());"
                    + " press(310, 310); letGo(); press(210, 200, C); move(20, 20, C); letGo(); press(150, 50, C); letGo(); out.push(chosen());"
                    + " out.push('not moved ' + at()); out.push('nothing to undo ' + arranging.undo.length);"));
    }

    [Fact]
    public void While_a_box_is_drawn_each_part_it_takes_in_is_bordered()
    {
        Assert.Equal(
            "3 2 parts",
            AskOfThreePictures(
                "press(210, 100); move(10, 10); out.push((things.edEach.innerHTML.match(/class=\"edEach\"/g) || []).length + ' ' + said().substring(0, 7));"));
    }

    // Found on 29 December 2026 by a random walk over the website's menu
    // maker, which is this same page: with a part chosen that is not on the
    // screen, a box begun with Ctrl stopped at its first border.
    [Fact]
    public void A_box_begun_with_a_part_chosen_that_is_not_on_the_screen_is_drawn_and_takes_in_the_others()
    {
        Assert.Equal(
            "nothing there | 3 2 parts | picture0+picture1",
            AskOfThreePictures(
                "theNextShownButton = function () { return null; }; edChoose('bar'); out.push(edBoxOfPart('bar') ? 'there' : 'nothing there'); arranging.part = 'bar'; press(210, 100, C); move(10, 10, C);"
                    + " out.push((things.edEach.innerHTML.match(/class=\"edEach\"/g) || []).length + ' ' + said().substring(0, 7)); letGo(); out.push(chosen());"));
    }

    [Fact]
    public void Each_part_chosen_is_bordered_and_the_box_is_round_them_all()
    {
        Assert.Equal(
            "2 | 40,40 160 by 44",
            AskOfThreePictures("edChooseThese(['picture0', 'picture1']); out.push(edEachOf('several').length); var b = edBoxOfPart('several'); out.push(b.left + ',' + b.top + ' ' + b.width + ' by ' + b.height);"));
    }

    [Fact]
    public void Pressing_Ctrl_on_a_button_in_the_panel_chooses_the_panel_which_is_what_it_moves()
    {
        Assert.Equal(
            "picture0+panel | panel 460,20 heading none | 20,40 | picture0",
            AskOfThreePictures(
                "press(50, 50); letGo(); press(520, 130, C); letGo(); out.push(chosen()); press(50, 50); move(30, 50, A); letGo();"
                    + " out.push('panel ' + DISC.design.panel.left + ',' + DISC.design.panel.top + ' heading ' + (DISC.design.heading ? 'taken out' : 'none')); out.push(at().split(' ')[0]);"
                    + " press(520, 130, C); letGo(); out.push(chosen());"));
    }

    [Fact]
    public void The_panel_and_the_heading_in_it_chosen_together_leave_the_heading_in_it()
    {
        Assert.Equal(
            "460 none | 520 200",
            AskOfThreePictures(
                "edChooseThese(['panel', 'heading']); edPutEach(edEachToMove(), -20, 0); out.push(DISC.design.panel.left + ' ' + (DISC.design.heading ? 'taken out' : 'none'));"
                    + " edChooseThese(['heading', 'picture0']); edPutEach(edEachToMove(), 20, 0); out.push(DISC.design.heading.left + ' ' + DISC.design.heading.width);"));
    }

    [Theory]
    [InlineData("{ lineIn: 'panel' }", "panel heading list actions exit bar line", "panel")]
    [InlineData("{}", "panel exit", "panel")]
    [InlineData("{}", "heading list exit bar", "heading list exit")]
    [InlineData("{ heading: { left: 1, top: 1, width: 9 }, exit: { left: 1, top: 1, width: 9 } }", "panel heading list exit", "panel heading exit")]
    [InlineData("{ lineIn: 'corner' }", "panel line", "panel line")]
    [InlineData("{}", "corner icon.sound windowButtons icon.close", "corner windowButtons")]
    [InlineData("{ icons: { sound: { left: 5, top: 5 } } }", "corner icon.sound", "corner icon.sound")]
    public void A_part_carried_by_another_that_is_chosen_is_left_to_it(string design, string chosen, string moved)
    {
        Assert.Equal(moved, Ask("thoseNotCarried(theDesignOf({ design: " + design + " }, true), '" + chosen + "'.split(' '), false).join(' ')"));
    }

    [Theory]
    [InlineData("heading", 700, 10, 60, 40, 50, 0, "0 0")]
    [InlineData("heading", 690, 10, 60, 40, 50, -50, "10 -10")]
    [InlineData("picture0", 690, 10, 60, 40, 500, -500, "40 -30")]
    [InlineData("list", 600, 10, 100, 40, 500, 5, "38 5")]
    [InlineData("heading", -20, 10, 60, 40, -5, 0, "0 0")]
    public void How_far_several_go_is_as_far_as_the_first_to_be_stopped(string name, int left, int top, int wide, int high, int dx, int dy, string far)
    {
        string box = string.Create(CultureInfo.InvariantCulture, $"{{ name: '{name}', box: {{ left: {left}, top: {top}, width: {wide}, height: {high} }} }}");
        string free = "{ name: 'corner', box: { left: 300, top: 200, width: 20, height: 20 } }";

        Assert.Equal(far, Ask("(function () { var f = howFarTheyMayGo([" + free + ", " + box + "], " + dx + ", " + dy + "); return f.x + ' ' + f.y; }())"));
    }

    [Fact]
    public void A_row_in_the_tools_pressed_with_Ctrl_adds_its_part_and_every_part_chosen_is_lit()
    {
        Assert.Equal(
            "wired | heading | heading+list | lit 2 | heading+list, 2 parts chosen | border",
            AskOfThreePictures(
                "edDrawTools(); out.push(theTools().indexOf(\"edChooseTheRow('heading')\") >= 0 ? 'wired' : 'not wired'); function row(p, how) { point(0, 0, how); edChooseTheRow(p); } row('heading'); out.push(chosen()); row('list', C); out.push(chosen());"
                    + " out.push('lit ' + theTools().match(/class=\"edPart on\"/g).length); out.push(chosen() + ', ' + /<h3>(\\d parts chosen)/.exec(theTools())[1]); row('border', C); out.push(chosen());"));
    }

    [Fact]
    public void The_border_and_the_background_are_never_among_several()
    {
        Assert.Equal(
            "picture0 | picture1",
            AskOfThreePictures("edChoose('border'); press(50, 50, C); letGo(); out.push(chosen()); edChoose('background'); press(150, 50, C); letGo(); out.push(chosen());"));
    }

    [Fact]
    public void A_picture_no_longer_there_is_no_longer_among_those_chosen()
    {
        Assert.Equal(
            "picture0+picture1+heading | picture0+heading | picture0",
            AskOfThreePictures(
                "edChooseThese(['picture0', 'picture1', 'heading']); out.push(chosen()); DISC.design.pictures[1].shownOn = 'games'; wearTheDesign(); edOnlyThoseStillThere(); out.push(chosen());"
                    + " edChooseThese(['picture0', 'picture1']); edOnlyThoseStillThere(); out.push(chosen());"));
    }

    [Theory]
    [InlineData("heading", "true")]
    [InlineData("corner", "false")]
    public void Several_are_in_the_way_when_any_of_them_is(string on, string said)
    {
        Assert.Equal(said, AskOfThreePictures("edChooseThese(['picture0', 'heading']); out.push(edIsInTheWay({ on: [{ one: '" + on + "', other: 'list' }], off: [] }));"));
    }

    [Fact]
    public void The_message_is_shown_while_it_is_one_of_several()
    {
        Assert.Equal(
            "true | false",
            AskOfThreePictures("edChooseThese(['picture0', 'line']); out.push(edTheMessageIsShown()); edChooseThese(['picture0', 'heading']); out.push(edTheMessageIsShown());"));
    }

    [Fact]
    public void Two_quick_presses_with_Ctrl_held_choose_nothing_alone()
    {
        Assert.Equal(
            "picture0+heading | exit",
            AskOfThreePictures("edChooseThese(['picture0', 'heading']); point(520, 420, C); edPressedTwice(); out.push(chosen()); point(520, 420); edPressedTwice(); out.push(chosen());"));
    }

    [Fact]
    public void What_is_chosen_is_looked_at_again_before_it_is_drawn()
    {
        // The drawing is left out of the menu stood in for, so this reads it.
        string draws = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("    edOnlyThoseStillThere();\n    edShowTheLineWhileItIsChosen();\n    box = arranging.part ? edBoxOfPart(arranging.part) : null;", draws, StringComparison.Ordinal);
    }

    [Fact]
    public void The_button_that_takes_off_the_pictures_chosen_says_how_many()
    {
        Assert.Equal(
            "pressed | 140,44",
            AskOfThreePictures("edChooseThese(['picture0', 'heading', 'picture2']); out.push(pressTheButton('Take off the 2 pictures')); out.push(at());"));
    }

    // ------------------------------------------------ parts grouped

    [Theory]
    [InlineData("['panel heading', 'corner list']", "panel heading|corner list")]
    [InlineData("['panel heading panel', 'heading list corner']", "panel heading|list corner")]
    [InlineData("['panel nonsense', 'heading']", "undefined")]
    [InlineData("['picture0 picture2', 'picture1 panel']", "picture0 picture1")]
    [InlineData("['picture9 panel heading', 'picture picture-1 picture100']", "panel heading")]
    [InlineData("['icon.sound icon.nobody icon.close']", "icon.sound icon.close")]
    [InlineData("'panel heading'", "undefined")]
    [InlineData("[7, null, {}]", "undefined")]
    public void The_page_tidies_groups_as_the_app_does(string given, string kept)
    {
        Assert.Equal(
            kept,
            Ask("(function () { var g = theDesignOf({ design: { pictures: [{ file: 'a.png' }, { file: '' }, { file: 'c.png' }], groups: " + given + " } }, true).groups; return g ? g.join('|') : String(g); }())"));
    }

    [Theory]
    [InlineData("theGroupsWith([], ['a', 'b'])", "a b")]
    [InlineData("theGroupsWith(['a b c', 'd e'], ['c', 'd'])", "a b|c d")]
    [InlineData("theGroupsWithout(['a b c', 'd e'], ['a', 'd'])", "b c")]
    [InlineData("theGroupsWith(['a b'], ['a'])", "")]
    public void Parts_grouped_leave_the_group_they_were_in(string asked, string groups)
    {
        Assert.Equal(groups, Ask(asked + ".join('|')"));
    }

    [Theory]
    [InlineData("aPictureTakenOff(D, 0)", "b c d e: picture0 panel|picture2 picture3")]
    [InlineData("aPictureTakenOff(D, 1)", "a c d e: picture2 picture3")]
    [InlineData("aPictureTakenOff(D, 4)", "a b c d: picture1 panel")]
    [InlineData("aPictureMovedInTheOrder(D, 1, 2)", "a c b d e: picture2 panel|picture3 picture4")]
    [InlineData("aPictureMovedInTheOrder(D, 3, 1)", "a d b c e: picture2 panel|picture1 picture4")]
    public void A_picture_taken_off_or_drawn_in_another_order_leaves_each_group_its_own_pictures(string change, string comesTo)
    {
        Assert.Equal(
            comesTo,
            Ask("(function () { var D = { pictures: ['a', 'b', 'c', 'd', 'e'], groups: ['picture1 panel', 'picture3 picture4'] }; " + change + "; return D.pictures.join(' ') + ': ' + (D.groups || []).join('|'); }())"));
    }

    [Fact]
    public void Grouped_a_press_on_one_takes_hold_of_all_and_a_second_chooses_it_alone()
    {
        Assert.Equal(
            "picture0 picture1 | none | picture1+picture0 | 70,60 170,64 300,300 | picture1 | 70,60 190,64 300,300 | picture0+picture1",
            AskOfThreePictures(
                "edChooseThese(['picture0', 'picture1']); out.push(pressTheButton('Group') === 'pressed' ? DISC.design.groups.join('|') : 'no button'); press(400, 200); letGo(); out.push(chosen());"
                    + " press(150, 50); out.push(chosen()); move(180, 70, A); letGo(); out.push(at());"
                    + " press(180, 70); letGo(); out.push(chosen()); press(180, 70); move(200, 70, A); letGo(); out.push(at());"
                    + " press(80, 70); letGo(); out.push(chosen());"));
    }

    [Fact]
    public void With_Ctrl_a_group_is_added_and_taken_out_whole()
    {
        Assert.Equal(
            "picture2+picture0+picture1 | picture2 | picture2+heading",
            AskOfThreePictures(
                "press(310, 310); letGo(); press(50, 50, C); letGo(); out.push(chosen()); press(150, 50, C); letGo(); out.push(chosen()); point(0, 0, C); edChooseTheRow('heading'); out.push(chosen());",
                ", groups: ['picture0 picture1', 'heading corner']"));
    }

    [Fact]
    public void A_box_that_takes_in_one_of_a_group_takes_in_the_rest_of_it()
    {
        Assert.Equal(
            "picture0+picture2",
            AskOfThreePictures("press(10, 10); move(110, 100); letGo(); out.push(chosen());", ", groups: ['picture0 picture2']"));
    }

    [Fact]
    public void Only_what_is_on_the_screen_in_sight_is_chosen_with_its_group()
    {
        // One of the three is kept to the games' screens. The group is
        // whole all the same, and Group has nothing to do.
        Assert.Equal(
            "picture0+picture1 | picture0 picture1 picture2",
            AskOfThreePictures(
                "DISC.design.pictures[2].shownOn = 'games'; wearTheDesign(); press(50, 50); letGo(); out.push(chosen()); edGroupTheChosen(); out.push(DISC.design.groups.join('|'));",
                ", groups: ['picture0 picture1 picture2']"));
    }

    [Fact]
    public void The_keys_group_and_ungroup_and_undo_goes_back()
    {
        Assert.Equal(
            "picture0 heading | none | picture0+heading | picture0 heading | none",
            AskOfThreePictures(
                "function groups() { return (theDesign().groups || ['none']).join('|'); } edChooseThese(['picture0', 'heading']); key(71, C); out.push(groups()); key(71, { ctrl: true, shift: true }); out.push(groups()); out.push(chosen());"
                    + " edUndo(); out.push(groups()); edUndo(); out.push(groups());"));
    }

    [Fact]
    public void A_part_of_a_group_chosen_alone_says_so_and_can_leave_it()
    {
        Assert.Equal(
            "group 1 | Grouped with a.png, the heading. | pressed | picture0 heading | pressed | picture0+heading",
            AskOfThreePictures(
                "function says(w) { return theTools().indexOf(w) >= 0 ? w.replace(/<[^>]*>/g, '') : 'no ' + w; } point(0, 0); DISC.design.pictures[0].file = 'a.png'; edChooseTheRow('picture1'); out.push(says('<span>group 1</span>')); out.push(says('Grouped with a.png, the heading.'));"
                    + " out.push(pressTheButton('Take it out')); out.push(DISC.design.groups.join('|')); edChooseTheRow('picture0'); out.push(pressTheButton('Choose the group')); out.push(chosen());",
                ", groups: ['picture0 picture1 heading']"));
    }

    [Fact]
    public void Pictures_taken_off_from_the_tools_tell_the_groups()
    {
        Assert.Equal(
            "picture0 picture1 | picture1 picture0",
            AskOfThreePictures(
                "edTakeOffPicture(0); out.push(DISC.design.groups.join('|')); edReorderPicture(0, 1); out.push(DISC.design.groups.join('|'));",
                ", groups: ['picture1 picture2']"));
    }

    [Fact]
    public void Several_pictures_taken_off_at_once_tell_the_groups()
    {
        Assert.Equal(
            "picture0 heading",
            AskOfThreePictures("edChooseThese(['picture0', 'picture1']); key(46); out.push(DISC.design.groups.join('|'));", ", groups: ['picture2 heading', 'picture0 corner']"));
    }

    [Fact]
    public void Groups_are_written_down_and_go_with_a_template_and_no_other_part()
    {
        Assert.Equal(
            "1 picture0 heading | picture0 heading | none | stays panel corner",
            Ask("(function () { var D = { pictures: [{ file: 'a.png', left: 1, top: 1, width: 40, height: 40 }], panel: { left: 9, top: 0, width: 200, height: 400 }, groups: ['picture0 heading'] }, S = whatAFileSays(theDesignWritten(theDesignOf({ design: D }, true))), out = [S.format + ' ' + S.groups.join('|')];"
                + " out.push(aDesignWithAPart({}, whatAFileSays(aPartToKeep(D, 'template', 0).text), 'E:\\\\p').design.groups.join('|')); out.push(String(whatAFileSays(aPartToKeep(D, 'panel', 0).text).groups || 'none'));"
                + " out.push('stays ' + aDesignWithAPart({ groups: ['panel corner'] }, whatAFileSays(aPartToKeep(D, 'panel', 0).text), 'E:\\\\p').design.groups.join('|')); return out.join(' | '); }())"));
    }

    [Fact]
    public async Task A_disc_carries_no_groups_and_the_page_that_arranges_does()
    {
        MenuDesign design = new(Panel: new DesignPanel(20, 30, 300, 400), Groups: ["panel corner"]);

        string DesignOf(string page) => File.ReadAllText(page).Split('\n').SingleOrDefault(line => line.StartsWith("    design: ", StringComparison.Ordinal)) ?? "none";

        string onADisc = DesignOf(Path.Combine(await ADiscWith(design, noFrame: true), "AUTORUN", "menu.hta"));

        Assert.Contains("panel:", onADisc, StringComparison.Ordinal);
        Assert.DoesNotContain("groups", onADisc, StringComparison.Ordinal);
        Assert.Contains("groups: [\"panel corner\"]", DesignOf(Path.Combine(APreviewWith(design, toArrange: true), MenuWriter.ThePageThatArranges)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_menu_only_grouped_and_never_arranged_makes_the_disc_it_always_made()
    {
        string menu = Path.Combine(await ADiscWith(new MenuDesign(Groups: ["heading corner"], LineIn: MenuDesign.LineInItsCorner), noFrame: true), "AUTORUN");

        Assert.DoesNotContain("\n    design: ", File.ReadAllText(Path.Combine(menu, "menu.hta")), StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(menu, MenuWriter.TheScriptOfADesignIsCalled)));
    }

    /// <summary>What an expression comes to under cscript, with the page's rules and the rules of arranging.</summary>
    private string Ask(string expression, string? alsoReading = null)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + (alsoReading is null ? "" : "  <script language=\"JScript\" src=\"" + alsoReading + "\" />\n")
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
