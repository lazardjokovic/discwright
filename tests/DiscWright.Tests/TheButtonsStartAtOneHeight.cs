using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// The first button of every screen at the same height, whether a heading
/// takes one line or three, and never at the price of a button.
/// </summary>
/// <remarks>
/// ShaMana999, discussion 352, 30 December 2026: a heading of two lines pushed
/// the buttons down and one of a single line let them up again. That the
/// menu's own engine draws them level was measured on the test machine.
/// </remarks>
public sealed class TheButtonsStartAtOneHeight : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwlevel_" + Guid.NewGuid().ToString("N")[..8]);

    public TheButtonsStartAtOneHeight()
    {
        Directory.CreateDirectory(_folder);
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));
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

    [Theory]
    [InlineData("20, [46, 20, 60]", 40)]
    [InlineData("60, [46, 20, 60]", 0)]
    [InlineData("20, []", 0)]
    public void A_screen_goes_as_low_as_the_lowest(string asked, int lower)
    {
        Assert.Equal([$"{lower}"], Ask($"howMuchLowerTheButtonsGo({asked})"));
    }

    [Theory]
    [InlineData("0, 300, 100, 47, 0", "false")]
    // All of it still shows.
    [InlineData("40, 300, 260, 47, 0", "true")]
    // It showed whole, and would have had to scroll.
    [InlineData("40, 300, 261, 47, 0", "false")]
    [InlineData("40, 300, 300, 47, 0", "false")]
    // It scrolls anyway, and three buttons are left to see.
    [InlineData("40, 181, 400, 47, 0", "true")]
    [InlineData("40, 180, 400, 47, 0", "false")]
    // With room kept for a button that may come, whole stays whole all the same.
    [InlineData("20, 208, 141, 47, 47", "true")]
    // It would have fitted, and not once Uninstall came.
    [InlineData("20, 208, 180, 47, 47", "false")]
    [InlineData("20, 208, 200, 47, 47", "false")]
    [InlineData("20, 208, 209, 47, 47", "true")]
    [InlineData("20, 207, 209, 47, 47", "false")]
    public void But_never_at_the_price_of_a_button(string asked, string may)
    {
        Assert.Equal([may], Ask($"theButtonsMayGoLower({asked})"));
    }

    // A letter is ten wide on a heading of two hundred, a line twenty tall.
    // "Pick a game" takes 26.
    private const string AMenu =
        """
        var ARRANGING = false, DESIGNED = false, DESIGN = {}, showing = 0, versionsShown = "", things = {}, measured = 0;
        var DISC = { look: null, game: "Games", games: [{ name: "Ash" }, { name: "A name that takes all of three lines on its heading" }, { name: "Two lines long, this one is" }] };
        function thing(id) { var it = { id: id, style: {}, innerText: "", said: {}, clientWidth: 200, offsetTop: 100, scrollHeight: 0, offsetHeight: 0,
            setAttribute: function (n, v) { this.said[n] = v; }, getAttribute: function (n) { return this.said[n] === undefined ? null : this.said[n]; } }; things[id] = it; return it; }
        var document = { getElementById: function (id) { return things[id]; }, createElement: function () { return { offsetHeight: 12, currentStyle: { marginBottom: "14px" } }; } };
        function howTallItIsDrawn(it) { measured++; return Math.ceil(it.innerText.length / 20) * 20; }
        function theGapUnderAButtonHere() { return 9; }
        function theListSitsApart(design) { return !!design && !!design.list; }
        function theScreensArePlacedApart(design) { return !!design && !!design.onAGame; }
        var ids = ["discName", "gameName", "gameList", "addOns", "uninstallIt"], i;
        for (i = 0; i < ids.length; i++) { thing(ids[i]); things[ids[i]].parentNode = { appendChild: function () { }, removeChild: function () { } }; things[ids[i]].currentStyle = { marginBottom: "22px" }; }
        function shown(which, holds, taken) {
            var main = which === "main", heading = things[main ? "discName" : "gameName"], list = things[main ? "gameList" : "addOns"];
            if (!main) { showing = which; }
            list.scrollHeight = holds;
            keepAHeadingShort(heading, main ? DISC.game : DISC.games[which].name, howTallItIsDrawn);
            standTheButtonsLevel(list, 480, taken);
            return heading.style.marginBottom || "as it was";
        }
        """;

    [Fact]
    public void The_list_of_versions_counts_with_the_words_of_the_button_it_is_behind()
    {
        // Three lines and "Pick a version" under them are the lowest, 86.
        const string Versions = "\nvar words = DISC.games[1].name; DISC.games = [{ name: 'Ash (a)', under: words }, { name: 'Ash (b)', under: words }, { name: 'Oak' }];";

        Assert.Equal(["62px", "88px"], Ask("[shown('main', 141, 47), shown(0, 0, 94)].join('\\n')", AMenu + Versions));
    }

    [Fact]
    public void Every_screen_makes_up_what_its_own_heading_does_not_take()
    {
        // Three lines are the lowest, 60. The main menu has 20 and "Pick a game", 46.
        Assert.Equal(["36px", "62px", "as it was", "42px"], Ask("[shown('main', 141, 47), shown(0, 0, 94), shown(1, 0, 94), shown(2, 0, 94)].join('\\n')", AMenu));
    }

    [Fact]
    public void What_a_heading_says_is_left_as_it_was_and_each_is_measured_once()
    {
        Assert.Equal(
            ["Ash", "0"],
            Ask("(shown(0, 0, 94), measured = 0, whereEachScreensButtonsStart(things.gameName, false), [things.gameName.innerText, measured].join('\\n'))", AMenu));
    }

    [Theory]
    // No heading was asked for: nothing is left holding its place, on the main menu or because of it.
    [InlineData("DISC.look = { headingHidden: true }; things.discName.style.display = 'none';", "as it was", "62px")]
    // A list in a box of its own does not move with a heading.
    [InlineData("DESIGNED = true; DESIGN = { list: {} };", "as it was", "as it was")]
    // Screens arranged apart: the games' among themselves.
    [InlineData("DESIGNED = true; DESIGN = { onAGame: {} };", "as it was", "62px")]
    // Arranging began, and nothing is designed yet: a menu like any other.
    [InlineData("DESIGNED = true; DESIGN = null;", "36px", "62px")]
    // The game in sight laid out on its own.
    [InlineData("DESIGNED = true; DESIGN = { ofGames: [{ game: DISC.games[0].name }], oneGameInFront: DISC.games[0].name };", "as it was", "as it was")]
    [InlineData("DISC.games = [DISC.games[0]];", "as it was", "as it was")]
    public void A_screen_that_is_not_to_be_moved_is_not(string first, string main, string game)
    {
        Assert.Equal([main, game], Ask("[shown('main', 141, 47), shown(0, 0, 94)].join('\\n')", AMenu + "\n" + first));
    }

    // Install must not jump up under the pointer when Uninstall comes under
    // it, nor go down when something goes away. The next screen is asked again.
    [Fact]
    public void A_screen_that_is_showing_stays_as_it_was_decided()
    {
        Assert.Equal(
            ["62px", "62px", "as it was", "62px", "as it was", "as it was", "62px"],
            Ask(
                "[shown(0, 0, 94), shown(0, 0, 300), shown(0, 0, 330), shown(0, 0, 94), shown(2, 200, 144), shown(2, 0, 94), shown(0, 0, 94)].join('\\n')", AMenu));
    }

    // While it is arranged every change is looked at afresh.
    [Fact]
    public void While_it_is_arranged_it_is_asked_every_time()
    {
        Assert.Equal(["as it was", "42px"], Ask("[shown(2, 200, 144), shown(2, 0, 94)].join('\\n')", AMenu + "\nARRANGING = true;"));
    }

    [Fact]
    public void The_page_does_it_before_it_measures_the_list()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        int level = page.IndexOf("standTheButtonsLevel(list, panel, theRoomTakenUnderAList(below) + line + said);", StringComparison.Ordinal);

        Assert.True(level > page.IndexOf("standTheBarOf(list, false);", StringComparison.Ordinal));
        Assert.True(level > 0 && level < page.IndexOf("real = panel - 28 - list.offsetTop", StringComparison.Ordinal));
    }

    private string[] Ask(string expression, string first = "")
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        string ours = page[page.IndexOf("var LEVEL = {", StringComparison.Ordinal)..page.IndexOf("function start()", StringComparison.Ordinal)];
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n" + first + "\n" + ours
                + "\nWScript.Echo(String(" + expression + "));\n</script>\n</job>\n",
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

        return output.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }
}
