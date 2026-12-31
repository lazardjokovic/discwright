using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// A shadow under the menu's words and under its buttons, colours for the
/// games' buttons alone, and a list's bar with only its border: what draws
/// each, and where each is chosen.
/// </summary>
/// <remarks>
/// That a setting is kept everywhere is TheSettingsThatAreOneRow's. How it
/// looks in the menu's own engine was looked at, not tested here.
/// </remarks>
public sealed class ShadowsAndColoursOfTheirOwn : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwshade_" + Guid.NewGuid().ToString("N")[..8]);

    public ShadowsAndColoursOfTheirOwn()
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

    // Off as it comes: a menu made before has not one rule more.
    [Theory]
    [InlineData("theRulesOfTheWordsShadow({}, '#FFFFFF')")]
    [InlineData("theRulesOfTheWordsShadow({ wordShadow: 0 }, '#FFFFFF')")]
    [InlineData("theRulesOfTheWordsShadow(null, '#FFFFFF')")]
    [InlineData("theRulesOfTheButtonsShadow({ buttons: { shadow: 0 } }, '#FFFFFF')")]
    [InlineData("theRulesOfTheButtonsShadow({}, '#FFFFFF')")]
    [InlineData("theRulesOfTheButtonsShadow({ buttons: { shadow: 50, picture: 'C:/a.png' } }, '#FFFFFF')")]
    [InlineData("theRulesTheGamesButtonsWear({}, '#FFFFFF')")]
    [InlineData("theRulesTheGamesButtonsWear({ gamesButtons: {} }, '#FFFFFF')")]
    [InlineData("theRulesTheGamesButtonsWear({ buttons: { picture: 'C:/a.png' }, gamesButtons: { colour: '#102030', edge: '#405060' } }, '#FFFFFF')")]
    public void Nothing_is_drawn_that_nobody_asked_for(string rules) => Assert.Equal(string.Empty, Ask(rules));

    // The heading, what stands over the list, and every button, and the page
    // is told the words each shadow is of.
    [Fact]
    public void Words_are_drawn_twice_more_behind_themselves()
    {
        string rules = Ask("theRulesOfTheWordsShadow({ wordShadow: 100, headingAlign: 'left' }, '#FFFFFF')");

        foreach (string on in new[] { "h1", ".hint", ".btn" })
        {
            Assert.Contains(on + "[data-shade]:before { content: attr(data-shade); position: absolute; z-index: -1; top: 1px;", rules, StringComparison.Ordinal);
            Assert.Contains(on + "[data-shade]:after { content: attr(data-shade); position: absolute; z-index: -1; top: 2px;", rules, StringComparison.Ordinal);
            Assert.Contains(on + " { position: relative; z-index: 0; }", rules, StringComparison.Ordinal);
        }

        Assert.Contains("opacity: 0.85", rules, StringComparison.Ordinal);
        Assert.Contains("opacity: 0.43", Ask("theRulesOfTheWordsShadow({ wordShadow: 50, headingAlign: 'left' }, '#FFFFFF')"), StringComparison.Ordinal);
    }

    // As wide as what it is in, or a name on two lines breaks somewhere else
    // in its shadow: seen on the test machine. That is past the button's
    // edge, so the page asks how wide a name is without its shadow, or every
    // name that just fitted would be squeezed.
    [Fact]
    public void A_copy_is_as_wide_as_what_it_is_in_and_is_not_measured()
    {
        string rules = Ask("theRulesOfTheWordsShadow({ wordShadow: 100, headingAlign: 'left' }, '#FFFFFF')");
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).ReplaceLineEndings("\n");

        Assert.Equal(3, rules.Split("left: 1px; right: -1px; padding: inherit;").Length - 1);
        Assert.Equal(3, rules.Split("left: 2px; right: -2px; padding: inherit;").Length - 1);

        int from = page.IndexOf("function howWideThePageSays(box)", StringComparison.Ordinal);
        string measures = page[from..(page.IndexOf("\n}\n", from, StringComparison.Ordinal) + 3)];

        Assert.Equal(
            "100 100 Emberfall",
            Ask(
                "howWideThePageSays(box) + ' ' + howWideThePageSays({ scrollWidth: 100 }) + ' ' + box.shade",
                measures + " var box = { shade: 'Emberfall', scrollWidth: 102, getAttribute: function () { return this.shade; }, removeAttribute: function () { this.shade = null; this.scrollWidth = 100; }, setAttribute: function (n, v) { this.shade = v; this.scrollWidth = 102; } };"));

        // And nothing on the page asks in any other way.
        Assert.Equal(3, page.Split(".scrollWidth").Length);
    }

    // The copy never puts capitals on by itself: what it is told is already
    // as the words are shown.
    [Theory]
    [InlineData("uppercase", "", "EMBERFALL")]
    [InlineData("uppercase", "none", "Emberfall")]
    [InlineData("none", "uppercase", "EMBERFALL")]
    [InlineData("none", "", "Emberfall")]
    public void A_shadow_has_the_capitals_its_words_have(string box, string name, string shadow)
    {
        string inside = name.Length == 0 ? "[]" : "[{ currentStyle: { textTransform: '" + name + "' } }]";

        Assert.Equal(shadow, Ask("theWordsAsTheyAreShown({ innerText: 'Emberfall', currentStyle: { textTransform: '" + box + "' }, getElementsByTagName: function () { return " + inside + "; } })"));
        Assert.Equal(6, Ask("theRulesOfTheWordsShadow({ wordShadow: 100, headingAlign: 'left' }, '#FFFFFF')").Split("text-transform: none").Length - 1);
    }

    // Told by what aNameRunner does to a name while it runs.
    [Theory]
    [InlineData("inline-block", "true")]
    [InlineData("", "false")]
    public void A_name_that_runs_has_no_shadow_standing_still(string display, string runs)
    {
        Assert.Equal(runs, Ask("aNameIsRunningOn({ getElementsByTagName: function () { return [{ style: { display: '" + display + "' } }]; } })"));
        Assert.Equal("false", Ask("aNameIsRunningOn({ getElementsByTagName: function () { return []; } })"));
        Assert.Contains("words.style.display = boxed ? \"inline-block\" : \"\";", File.ReadAllText(TheMenusFiles.AsBuilt("menu.js")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("#FFFFFF", "", "#000000")]
    [InlineData("#101010", "", "#FFFFFF")]
    [InlineData("#FFFFFF", "#101010", "#FFFFFF")]
    [InlineData("", "", "#000000")]
    public void A_dark_letters_shadow_is_pale(string ink, string words, string shadow)
    {
        string rules = Ask("theRulesOfTheWordsShadow({ wordShadow: 100, headingAlign: 'left', buttons: { align: 'left', words: '" + words + "' } }, '" + ink + "')");
        string buttons = rules[rules.IndexOf(".btn[data-shade]:before", StringComparison.Ordinal)..];

        Assert.Contains("color: " + shadow, buttons[..buttons.IndexOf('}', StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    // It says where a thing sits, and whatever has a place of its own says so
    // after it. The other way round, a heading taken out of the panel fell
    // back into it.
    [Fact]
    public void The_shadow_comes_before_what_has_a_place_of_its_own()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("design.js"));
        int shadow = page.IndexOf("+ theRulesOfTheWordsShadow(DESIGN", StringComparison.Ordinal);

        Assert.True(shadow > 0 && shadow < page.LastIndexOf("theRulesOfWhatSitsApart(DESIGN, sits)", StringComparison.Ordinal));
        Assert.Contains("+ theRulesTheGamesButtonsWear(DESIGN, theHeadingsInk()) + theRulesOfTheButtonsShadow(DESIGN, theHeadingsInk())", page, StringComparison.Ordinal);
        Assert.Contains("    theWordsCastTheirShadows();\n", page.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("DESIGNED && typeof theWordsCastTheirShadows === \"function\"", File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")), StringComparison.Ordinal);
    }

    [Fact]
    public void A_buttons_shadow_keeps_the_ring_and_leaves_a_dead_one_flat()
    {
        string rules = Ask("theRulesOfTheButtonsShadow({ buttons: { shadow: 60, litWidth: 2, lit: '#FF8800' } }, '#FFFFFF')");

        Assert.Contains(".btn { box-shadow: 0 3px 4px -1px rgba(0, 0, 0, 0.6); }", rules, StringComparison.Ordinal);
        Assert.Contains(".btn[data-keys] { box-shadow: inset 0 0 0 2px #FF8800, 0 3px 4px -1px rgba(0, 0, 0, 0.6); }", rules, StringComparison.Ordinal);
        Assert.Contains(".btn.dead, .btn.dead[data-keys] { box-shadow: none; }", rules, StringComparison.Ordinal);
    }

    [Fact]
    public void The_games_buttons_wear_their_own_and_the_rest_theirs()
    {
        string rules = Ask("theRulesTheGamesButtonsWear({ buttons: { colour: '#111111', opacity: 40, lit: '' }, gamesButtons: { colour: '#102030', edge: '#405060', words: '#FFEE00' } }, '#ABCDEF')");

        Assert.StartsWith("#gameList .btn { ", rules, StringComparison.Ordinal);
        Assert.Contains("rgba(16, 32, 48, 0.40)", rules, StringComparison.Ordinal);
        Assert.Contains("border: 1px solid #405060; color: #FFEE00; ", rules, StringComparison.Ordinal);
        Assert.Contains("#gameList .btn[data-keys] { border-color: #ABCDEF; }", rules, StringComparison.Ordinal);
        Assert.Contains("#gameList .btn.dead, #gameList .btn.dead[data-keys] { color: #5E727A; border-color: #1A2429; ", rules, StringComparison.Ordinal);
        Assert.DoesNotContain("\n.btn", rules, StringComparison.Ordinal);

        // Only the letters, on buttons that wear a picture.
        string worn = Ask("theRulesTheGamesButtonsWear({ buttons: { picture: 'C:/a.png' }, gamesButtons: { colour: '#102030', words: '#FFEE00' } }, '#ABCDEF')");
        Assert.StartsWith("#gameList .btn { color: #FFEE00; }", worn, StringComparison.Ordinal);
        Assert.DoesNotContain("background", worn, StringComparison.Ordinal);
    }

    // 2.5.0 reads 5, and would draw the games as all the others.
    [Theory]
    [InlineData("""{"lineIn": "corner", "gamesButtons": {"words": "#FFEE00"}}""")]
    [InlineData("""{"lineIn": "corner", "gamesButtons": {"colour": "#102030", "opacity": 70, "edge": "#405060"}}""")]
    public void The_games_colours_are_kept_the_same_by_the_app_and_the_page(string design)
    {
        MenuDesign read = MenuDesign.Read(design)!;
        string page = Ask("theDesignWritten(theDesignOf({ design: " + design + " }, true))");

        Assert.NotNull(read.GamesButtons);
        Assert.Equal(6, read.TheFormatItNeeds);
        Assert.Equal("6", Ask("theFormatADesignNeeds(" + design + ")"));
        Assert.Equal(read.Tidied(), MenuDesign.Read(page)!.Tidied());
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.NotEqual(read, new MenuDesign(LineIn: MenuDesign.LineInItsCorner));
        Assert.NotNull(read.Tidied().OrNothingWhenPlain());
        Assert.Contains("gamesButtons: {", OnTheDisc(read.Tidied()), StringComparison.Ordinal);
    }

    // With the buttons they are among, and with a whole template.
    [Theory]
    [InlineData("template", true)]
    [InlineData("buttons", true)]
    [InlineData("panel", false)]
    [InlineData("icons", false)]
    public void A_file_of_the_buttons_keeps_the_games_colours(string kind, bool kept)
    {
        const string Has = "{ gamesButtons: { words: '#FFEE00' }, panel: { left: 1, top: 1, width: 300, height: 300 }, buttons: { height: 40, gap: 9 }, smallButtons: { colour: '#102030' } }";
        string file = "aPartToKeep(" + Has + ", '" + kind + "', 0).text";

        Assert.Equal(kept, Ask(file).Contains("gamesButtons", StringComparison.Ordinal));
        Assert.Equal(kept ? "#FFEE00" : "nothing", Ask("(aDesignWithAPart({}, whatAFileSays(" + file + "), 'C:/kept').design.gamesButtons || { words: 'nothing' }).words"));

        // And buttons whose games are as the rest put an end to the old ones.
        Assert.Equal(
            kept ? "nothing" : "#112233",
            Ask("(aDesignWithAPart({ gamesButtons: { words: '#112233' } }, whatAFileSays(aPartToKeep({ panel: { left: 1, top: 1, width: 300, height: 300 }, buttons: { height: 40, gap: 9 }, smallButtons: { colour: '#102030' } }, '" + kind + "', 0).text), 'C:/kept').design.gamesButtons || { words: 'nothing' }).words"));
    }

    // Not quite clear, or a press falls through it in this engine, and no
    // border, which would have made the slider run past its end.
    [Theory]
    [InlineData("true", 3)]
    [InlineData("false", 0)]
    public void A_bar_may_be_only_its_border(string hollow, int lines)
    {
        string rules = Ask("theRulesTheBarWears({ bar: { left: 1, top: 2, width: 12, height: 100, track: '#102030', face: '#405060', round: false, hollow: " + hollow + " } })");

        Assert.Equal(lines, rules.Split("background: rgba(255, 255, 255, 0.01); box-shadow: inset 0 0 0 1px #").Length - 1);
        Assert.Equal(lines == 0, rules.Contains("background: #405060", StringComparison.Ordinal));
        Assert.DoesNotContain("border:", rules, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("edTheButtonsOwn({ pictures: [] })", "buttons.shadow", "menu.wordShadow")]
    [InlineData("edTheHeadingsOwnShadow", "menu.wordShadow", "Words' shadow")]
    [InlineData("edTheBarsOwn({ bar: { hollow: true }, pictures: [] })", "Only its border", "hollow = false")]
    public void The_tools_offer_each(string tools, string first, string second)
    {
        string page = tools == "edTheHeadingsOwnShadow"
            ? Ask("edTheWordsShadowRow({ wordShadow: 40 })", Tools)
            : Ask(tools, Tools);

        Assert.Contains(first, page, StringComparison.Ordinal);
        Assert.Contains(second, page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_list_is_where_the_games_colours_are_chosen()
    {
        Assert.Equal("gamesButtons.colour gamesButtons.edge gamesButtons.words gamesButtons.opacity", Ask("(function (r) { return r.colours[0].id + ' ' + r.colours[1].id + ' ' + r.colours[2].id + ' ' + r.solid; })(theRowsAPartHas('list', { pictures: [] }))"));
        Assert.Equal("1 gamesButtons.words", Ask("(function (r) { return r.colours.length + ' ' + r.colours[0].id; })(theRowsAPartHas('list', { buttons: { picture: 'C:/a.png' }, pictures: [] }))"));
    }

    // What the tools ask of the page they are on.
    private const string Tools = "var DISC = { games: [], look: {}, design: {} }; var arranging = { part: 'buttons' }; var document = { getElementById: function () { return null; } }; theDesign = function () { return { pictures: [] }; };";

    private static string OnTheDisc(MenuDesign design) =>
        MenuWriter.MenuPage(new MenuFacts("Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true) with { Design = design });

    private string Ask(string expression, string first = "")
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n    " + first + "\n    WScript.Echo(String(" + expression + "));\n  </script>\n</job>\n",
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
