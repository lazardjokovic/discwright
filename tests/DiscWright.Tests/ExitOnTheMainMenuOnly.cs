using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Exit taken off the games' screens, where Back is: what a design keeps of
/// it, what draws it, and that a disc of one game never loses its Exit.
/// </summary>
/// <remarks>
/// ShaMana999, discussion 352, 30 December 2026: "having the exit there
/// instead of the back, felt a bit redundant". That the menu's own engine
/// draws it so was looked at on the test machine, not here.
/// </remarks>
public sealed class ExitOnTheMainMenuOnly : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwexit_" + Guid.NewGuid().ToString("N")[..8]);

    public ExitOnTheMainMenuOnly()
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

    // 2.5.0 reads 5 and would have drawn the Exit somebody took away, without
    // a word. The app and the page write files alike.
    [Theory]
    [InlineData("""{"lineIn": "corner", "exitOnMainOnly": true}""", true, 6)]
    [InlineData("""{"lineIn": "corner", "exitOnMainOnly": false, "fade": true}""", false, 3)]
    [InlineData("""{"lineIn": "corner", "exitOnMainOnly": "yes", "fade": true}""", false, 3)]
    [InlineData("""{"lineIn": "corner", "exitOnMainOnly": true, "smallButtons": {"colour": "#102030"}}""", true, 6)]
    [InlineData("""{"lineIn": "corner", "smallButtons": {"colour": "#102030"}}""", false, 5)]
    public void It_is_read_and_written_the_same_by_the_app_and_by_the_page(string design, bool only, int format)
    {
        MenuDesign read = MenuDesign.Read(design)!;
        string written = Ask("theDesignWritten(theDesignOf({ design: " + design + " }, true))");

        Assert.Equal(only, read.ExitOnMainOnly);
        Assert.Equal(format, read.TheFormatItNeeds);
        Assert.Equal(format.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("theFormatADesignNeeds(" + design + ")"));
        Assert.Contains("\"format\": " + format, written, StringComparison.Ordinal);
        Assert.Equal(read, MenuDesign.Read(written));
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.Equal(only, written.Contains("exitOnMainOnly", StringComparison.Ordinal));
        Assert.Equal(only, read.Written().Contains("exitOnMainOnly", StringComparison.Ordinal));
    }

    // Two designs that differ in it alone are not one design, or taking Exit
    // away would leave nothing to save.
    [Fact]
    public void Taking_it_away_is_a_change()
    {
        Assert.NotEqual(new MenuDesign(), new MenuDesign(ExitOnMainOnly: true));
        Assert.NotNull(new MenuDesign(ExitOnMainOnly: true).Tidied().OrNothingWhenPlain());
    }

    // The one screen of a disc of one game has no Back, so its Exit stays.
    [Theory]
    [InlineData("{ exitOnMainOnly: true }", 2, true)]
    [InlineData("{ exitOnMainOnly: true }", 40, true)]
    [InlineData("{ exitOnMainOnly: true }", 1, false)]
    [InlineData("{ exitOnMainOnly: true }", 0, false)]
    [InlineData("{ exitOnMainOnly: false }", 2, false)]
    [InlineData("{}", 2, false)]
    [InlineData("null", 2, false)]
    public void Only_a_games_screen_with_a_Back_is_without_it(string design, int games, bool gone)
    {
        string rules = Ask("theRulesOfExitOnMainOnly(" + design + ", " + games + ")");

        Assert.Equal(gone ? "#gameBelow #gameExit { display: none; }" : string.Empty, rules);
    }

    // The rule is of no use unless the page is given it with the others.
    [Fact]
    public void The_page_wears_it_with_the_rest_of_the_design()
    {
        Assert.Contains(
            "+ theRulesOfExitOnMainOnly(DESIGN, DISC.games ? DISC.games.length : 1)",
            File.ReadAllText(TheMenusFiles.AsBuilt("design.js")),
            StringComparison.Ordinal);
        Assert.Contains("id=\"gameExit\"", File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")), StringComparison.Ordinal);
    }

    [Fact]
    public void It_goes_on_the_disc_and_only_when_chosen()
    {
        Assert.Contains("exitOnMainOnly: true", OnTheDisc(new MenuDesign(ExitOnMainOnly: true)), StringComparison.Ordinal);
        Assert.DoesNotContain("exitOnMainOnly:", OnTheDisc(new MenuDesign(Fade: true)), StringComparison.Ordinal);
    }

    // Kept with the panel, which holds where Exit is, and with a whole
    // template; the buttons' own file and the rest have nothing to say of it.
    [Theory]
    [InlineData("template", true)]
    [InlineData("panel", true)]
    [InlineData("buttons", false)]
    [InlineData("icons", false)]
    public void A_file_of_the_part_that_holds_Exit_keeps_it(string kind, bool kept)
    {
        const string Has = "{ exitOnMainOnly: true, panel: { left: 1, top: 1, width: 300, height: 300 }, buttons: { height: 40, gap: 9 }, smallButtons: { colour: '#102030' } }";
        string kindly = "aPartToKeep(" + Has + ", '" + kind + "', 0).text";

        Assert.Equal(kept, Ask(kindly).Contains("exitOnMainOnly", StringComparison.Ordinal));

        // And back on a menu that had it the other way.
        Assert.Equal(kept ? "true" : "undefined", Ask("aDesignWithAPart({}, whatAFileSays(" + kindly + "), 'C:/kept').design.exitOnMainOnly"));
        Assert.Equal(
            kept ? "false" : "true",
            Ask("aDesignWithAPart({ exitOnMainOnly: true }, whatAFileSays(aPartToKeep({ panel: { left: 1, top: 1, width: 300, height: 300 }, buttons: { height: 40, gap: 9 }, smallButtons: { colour: '#102030' } }, '" + kind + "', 0).text), 'C:/kept').design.exitOnMainOnly"));
    }

    // The rows under Exit: which is on now, and what is said about it.
    [Theory]
    [InlineData("{}", "Shown", "every game's screen, beside Back")]
    [InlineData("{ exitOnMainOnly: true }", "Not shown", "a disc of one game, which has no Back, keeps its Exit")]
    public void The_tools_show_which_it_is(string design, string on, string says)
    {
        string tools = Ask("edExitsOwn(" + design + ")");

        Assert.Contains(says, tools, StringComparison.Ordinal);
        Assert.Contains("d.exitOnMainOnly = true;", tools, StringComparison.Ordinal);
        Assert.Contains("d.exitOnMainOnly = false;", tools, StringComparison.Ordinal);
        Assert.Matches("class=\"edB on\"[^<]*>" + on + "<", tools);
    }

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
