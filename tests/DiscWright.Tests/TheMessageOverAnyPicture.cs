using System.Diagnostics;
using System.Text;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// What the disc says while it installs and checks, readable over any
/// picture: the letters it is written in and the soft patch behind them.
/// </summary>
/// <remarks>
/// It was a grey made for a dark picture. The owner chose light letters with
/// something soft and dark behind them on 28 December 2026.
/// </remarks>
public sealed class TheMessageOverAnyPicture : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwsays_" + Guid.NewGuid().ToString("N")[..8]);

    public TheMessageOverAnyPicture()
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

    // A browser says a colour its own way, and the message took it for none:
    // light letters over a pale menu, in the menu maker on the website.
    [Theory]
    [InlineData("'rgb(27, 40, 56)'", "#1B2838")]
    [InlineData("'rgba(0, 9, 255, 0.5)'", "#0009FF")]
    [InlineData("'#1b2838'", "#1b2838")]
    [InlineData("'white'", "white")]
    [InlineData("undefined", "")]
    public void The_headings_colour_is_read_however_the_page_says_it(string said, string expected)
    {
        Assert.Equal("[" + expected + "]", Ask("(function () { this.document = { getElementById: function () { return { currentStyle: { color: " + said + " } }; } }; return '[' + theHeadingsInk() + ']'; }())"));
    }

    private const string Wears = "(function (panel, ink, on) { var w = whatTheMessageWears(panel ? { panel: panel } : {}, ink, on); return w.ink + ' ' + w.colour + ' ' + w.share; }";

    [Theory]
    // The panel as it comes, at 58 in a hundred: not enough over white, so a patch.
    [InlineData("null", "'#dfe9ee'", "true", "#DFE9EE #060E11 66")]
    [InlineData("null", "'#dfe9ee'", "false", "#DFE9EE #060E11 66")]
    // One that hides the picture enough: nothing added on it, and the same patch off it.
    [InlineData("{ colour: '#060E11', opacity: 90 }", "'#dfe9ee'", "true", "#DFE9EE #060E11 0")]
    [InlineData("{ colour: '#060E11', opacity: 90 }", "'#dfe9ee'", "false", "#DFE9EE #060E11 66")]
    // A pale panel with dark letters stays pale and dark.
    [InlineData("{ colour: '#D6DDE4', opacity: 94 }", "'#1f2a33'", "true", "#1F2A33 #D6DDE4 0")]
    [InlineData("{ colour: '#D6DDE4', opacity: 40 }", "'#1f2a33'", "true", "#1F2A33 #D6DDE4 66")]
    // Letters lost on their own panel, or no panel at all, go light on the dark.
    [InlineData("{ colour: '#D6DDE4', opacity: 94 }", "'#dfe9ee'", "true", "#DFE9EE #060E11 66")]
    [InlineData("{ colour: '#D6DDE4', opacity: 0 }", "'#1f2a33'", "true", "#DFE9EE #060E11 66")]
    // Letters that need more behind them get it, and no more than that.
    [InlineData("null", "'#9AA0A6'", "true", "#9AA0A6 #060E11 84")]
    // No colour could be read off the page: light, as it comes.
    [InlineData("null", "''", "true", "#DFE9EE #060E11 66")]
    public void It_wears_the_menus_letters_and_only_as_much_behind_them_as_they_need(string panel, string ink, string onThePanel, string wears) =>
        Assert.Equal(wears, Ask($"{Wears}({panel}, {ink}, {onThePanel}))"));

    [Fact]
    public void Whatever_the_panel_and_the_letters_it_can_be_read_over_black_and_over_white()
    {
        // Every one of eight panels at seven strengths with nine colours of
        // letters, on the panel and off it. One that cannot be read is named.
        Assert.Equal(
            "1008 none",
            Ask("""
                (function () {
                    var colours = ['#060E11', '#000000', '#FFFFFF', '#D6DDE4', '#808080', '#7A1010', '#0A3D91', '#F5C85A'], letters = colours.concat(['#DFE9EE']);
                    var lets = [0, 10, 35, 58, 75, 90, 100], a, b, c, on, w, share, count = 0, lost = [];
                    for (a = 0; a < colours.length; a++) { for (b = 0; b < lets.length; b++) { for (c = 0; c < letters.length; c++) { for (on = 0; on < 2; on++) {
                        w = whatTheMessageWears({ panel: { colour: colours[a], opacity: lets[b] } }, letters[c], on === 1);
                        count++;
                        if (!canBeReadThrough(w.ink, w.colour, w.share === 0 ? lets[b] : w.share)) { lost.push(colours[a] + ' ' + lets[b] + ' ' + letters[c]); }
                    } } } }
                    return count + ' ' + (lost.join(', ') || 'none');
                }())
                """));
    }

    [Fact]
    public void The_patch_moves_no_word_and_has_room_for_its_soft_edge()
    {
        const string Patch = "#stillWanted { color: #DFE9EE; background: #060E11; background: rgba(6, 14, 17, 0.66); box-shadow: 0 0 6px 5px rgba(6, 14, 17, 0.66); }";

        // With a place of its own: room all round, taken back by the margin.
        Assert.Equal(
            "#underAll { margin: -8px; padding: 8px; }|" + Patch + "|",
            Ask(Rules("line: { left: 10, top: 300, width: 300 }")));

        // Under the buttons: none above or below, which the list would pay for.
        Assert.Equal(Patch + "|", Ask(Rules("fade: true")));

        // Where it is not needed it goes, over what the page itself says.
        Assert.Equal(
            "#stillWanted { color: #DFE9EE; background: transparent; box-shadow: none; }|",
            Ask(Rules("panel: { left: 500, top: 0, width: 240, height: 480, colour: '#060E11', opacity: 90 }")));

        // A menu nobody arranged is the page's own business.
        Assert.Equal("", Ask("theRulesOfTheMessage(null, '#dfe9ee', null)"));

        static string Rules(string design) =>
            "theRulesOfTheMessage(theDesignOf({ design: { " + design + " } }, true), '#dfe9ee', { left: 500, top: 0, width: 240, height: 480 }).replace(/\\n/g, '|')";
    }

    [Fact]
    public void It_is_said_last_so_nothing_else_the_design_says_of_the_message_wins() =>
        Assert.Contains(
            "+ theRulesTheInstallBarWears(DESIGN) + theRulesOfTheMessage(DESIGN, theHeadingsInk(), sits);",
            File.ReadAllText(TheMenusFiles.AsBuilt("design.js")),
            StringComparison.Ordinal);

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n    WScript.Echo(String(" + expression + "));\n  </script>\n</job>\n",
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
