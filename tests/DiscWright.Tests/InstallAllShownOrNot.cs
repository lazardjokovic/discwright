using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Install all taken off the end of the list of games: what a design keeps of
/// it, what draws it, and where it is chosen.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 30 December 2026, looked for a way to have it off. That the menu's own engine
/// draws it so was looked at on the test machine, not here.
/// </remarks>
public sealed class InstallAllShownOrNot : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwall_" + Guid.NewGuid().ToString("N")[..8]);

    public InstallAllShownOrNot()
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

    // 2.5.0 reads 5 and would have drawn the button somebody took away, without
    // a word. The app and the page write files alike.
    [Theory]
    [InlineData("""{"lineIn": "corner", "noInstallAll": true}""", true, 6)]
    [InlineData("""{"lineIn": "corner", "noInstallAll": false, "fade": true}""", false, 3)]
    [InlineData("""{"lineIn": "corner", "noInstallAll": "yes", "fade": true}""", false, 3)]
    [InlineData("""{"lineIn": "corner", "noInstallAll": true, "smallButtons": {"colour": "#102030"}}""", true, 6)]
    [InlineData("""{"lineIn": "corner", "smallButtons": {"colour": "#102030"}}""", false, 5)]
    public void It_is_read_and_written_the_same_by_the_app_and_by_the_page(string design, bool only, int format)
    {
        MenuDesign read = MenuDesign.Read(design)!;
        string written = Ask("theDesignWritten(theDesignOf({ design: " + design + " }, true))");

        Assert.Equal(only, read.NoInstallAll);
        Assert.Equal(format, read.TheFormatItNeeds);
        Assert.Equal(format.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("theFormatADesignNeeds(" + design + ")"));
        Assert.Contains("\"format\": " + format, written, StringComparison.Ordinal);
        Assert.Equal(read, MenuDesign.Read(written));
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.Equal(only, written.Contains("noInstallAll", StringComparison.Ordinal));
        Assert.Equal(only, read.Written().Contains("noInstallAll", StringComparison.Ordinal));
    }

    // Two designs that differ in it alone are not one design, or taking the
    // button away would leave nothing to save.
    [Fact]
    public void Taking_it_away_is_a_change()
    {
        Assert.NotEqual(new MenuDesign(), new MenuDesign(NoInstallAll: true));
        Assert.NotNull(new MenuDesign(NoInstallAll: true).Tidied().OrNothingWhenPlain());
    }

    [Theory]
    [InlineData("{ noInstallAll: true }", true)]
    [InlineData("{ noInstallAll: false }", false)]
    [InlineData("{}", false)]
    [InlineData("null", false)]
    public void The_list_ends_without_it_when_asked(string design, bool gone)
    {
        Assert.Equal(gone ? "#installAllRow { display: none; }" : string.Empty, Ask("theRulesOfNoInstallAll(" + design + ")"));
    }

    // The rule is of no use unless the page is given it with the others.
    [Fact]
    public void The_page_wears_it_with_the_rest_of_the_design()
    {
        Assert.Contains(
            "+ theRulesOfNoInstallAll(DESIGN)",
            File.ReadAllText(TheMenusFiles.AsBuilt("design.js")),
            StringComparison.Ordinal);
        Assert.Contains("id=\"installAllRow\"", File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")), StringComparison.Ordinal);
    }

    [Fact]
    public void It_goes_on_the_disc_and_only_when_chosen()
    {
        Assert.Contains("noInstallAll: true", OnTheDisc(new MenuDesign(NoInstallAll: true)), StringComparison.Ordinal);
        Assert.DoesNotContain("noInstallAll:", OnTheDisc(new MenuDesign(Fade: true)), StringComparison.Ordinal);
    }

    // Kept with the panel, which holds where the list is, and with a whole
    // template; the buttons' own file and the rest have nothing to say of it.
    [Theory]
    [InlineData("template", true)]
    [InlineData("panel", true)]
    [InlineData("buttons", false)]
    [InlineData("icons", false)]
    public void A_file_of_the_part_that_holds_the_list_keeps_it(string kind, bool kept)
    {
        const string Has = "{ noInstallAll: true, panel: { left: 1, top: 1, width: 300, height: 300 }, buttons: { height: 40, gap: 9 }, smallButtons: { colour: '#102030' } }";
        string kindly = "aPartToKeep(" + Has + ", '" + kind + "', 0).text";

        Assert.Equal(kept, Ask(kindly).Contains("noInstallAll", StringComparison.Ordinal));

        // And back on a menu that had it the other way.
        Assert.Equal(kept ? "true" : "undefined", Ask("aDesignWithAPart({}, whatAFileSays(" + kindly + "), 'C:/kept').design.noInstallAll"));
        Assert.Equal(
            kept ? "false" : "true",
            Ask("aDesignWithAPart({ noInstallAll: true }, whatAFileSays(aPartToKeep({ panel: { left: 1, top: 1, width: 300, height: 300 }, buttons: { height: 40, gap: 9 }, smallButtons: { colour: '#102030' } }, '" + kind + "', 0).text), 'C:/kept').design.noInstallAll"));
    }

    // The row under The list: which is on now, and what is said about it. A
    // disc of one game never has the button.
    [Theory]
    [InlineData("{}", 2, "Shown", "a button that installs every game")]
    [InlineData("{ noInstallAll: true }", 2, "Not shown", "ends with its last game")]
    [InlineData("{ noInstallAll: true }", 1, "", "")]
    public void The_tools_show_which_it_is(string design, int games, string on, string says)
    {
        string tools = Ask("edInstallAllsRow(" + design + ")", "var DISC = { games: new Array(" + games + ") };");

        if (games == 1)
        {
            Assert.Equal(string.Empty, tools);
            return;
        }

        Assert.Contains(says, tools, StringComparison.Ordinal);
        Assert.Contains("d.noInstallAll = true;", tools, StringComparison.Ordinal);
        Assert.Contains("d.noInstallAll = false;", tools, StringComparison.Ordinal);
        Assert.Matches("class=\"edB on\"[^<]*>" + on + "<", tools);
        Assert.Contains("+ edInstallAllsRow(design) +", File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")), StringComparison.Ordinal);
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
