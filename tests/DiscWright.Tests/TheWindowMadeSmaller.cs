using System.Diagnostics;
using System.Text;

using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The arranging page's window made another size by its edge, which filled
/// the screen and nothing else. xniwo, discwright#98, 28 December 2026.
/// </summary>
public sealed class TheWindowMadeSmaller : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwwindow_" + Guid.NewGuid().ToString("N")[..8]);

    public TheWindowMadeSmaller()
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
    }

    // Every window from the smallest to the whole of three screens.
    [Fact]
    public void Everything_is_inside_the_window_at_every_size_it_can_be_made()
    {
        Assert.Equal(
            "all",
            Ask("(function () { var wrong = [], many = 0, s = [[1366, 720], [1920, 1032], [3840, 2112]], at, w, h, r, sizes, of, d, foot;"
                + " for (at = 0; at < 3; at++) { for (w = 300; w <= s[at][0]; w += 97) { for (h = 200; h <= s[at][1]; h += 89) { r = theRoomThereIs({ wide: w, high: h }, s[at][0], s[at][1]); sizes = theSizesThatFit(r.wide, r.high, r.tools);"
                + " for (of = 0; of < sizes.length; of++) { many++; d = theDeskAt(sizes[of], r.wide, r.high, r.tools); foot = 80 * d.tools;"
                + " if (d.wide !== r.wide - 24 || d.high !== r.high - 60) { wrong.push([s[at], w, h, sizes[of]].join('/') + ' is ' + d.wide + 'x' + d.high); }"
                + " if (d.stageLeft < (d.columns === 2 ? 280 * d.tools : 0) || d.stageLeft + d.stageWide > d.toolsLeft || d.stageTop < d.toolsTop || d.stageTop + d.stageHigh + foot > d.high + 1) { wrong.push([s[at], w, h, sizes[of]].join('/') + ' menu out'); }"
                + " if (d.tools !== theDeskAt(1, s[at][0], s[at][1]).tools) { wrong.push('tools'); } } } } }"
                + " return wrong.length || many < 500 ? many + ': ' + wrong.slice(0, 5).join(' | ') : 'all'; }())"));
    }

    [Fact]
    public void Nobodys_hand_on_it_is_the_whole_screen_as_it_always_was()
    {
        Assert.Equal(
            "1920 1032 true",
            Ask("(function () { var r = theRoomThereIs(null, 1920, 1032), one = theDeskAt(1.5, r.wide, r.high, r.tools), was = theDeskAt(1.5, 1920, 1032), at, same = true; for (at in was) { same = same && one[at] === was[at]; } return r.wide + ' ' + r.high + ' ' + same; }())"));
    }

    [Theory]
    [InlineData("1.5 10 window=1200x700", "1200x700")]
    [InlineData("1.5 10 menu=5,5 window=1200x700", "1200x700")]
    // Bigger than this screen has room for: the whole screen.
    [InlineData("1.5 10 window=1912x1100", "whole")]
    [InlineData("1.5 10 window=1200", "whole")]
    [InlineData("1.5 10 window=12x7", "whole")]
    [InlineData("1.5 10", "whole")]
    public void It_is_kept_and_read_back_where_there_is_room(string text, string window)
    {
        Assert.Equal(window, Ask("(function () { var w = theWindowForThisScreen(theDeskKeptIn('" + text + "', []).windowMade, 1920, 1032); return w ? w.wide + 'x' + w.high : 'whole'; }())"));
    }

    [Fact]
    public void It_is_written_after_everything_else()
    {
        Assert.Equal("1 0 menu=5,-5 window=1200x700", Ask("theDeskAsWritten(1, 0, 'points', false, false, null, { across: 5, down: -5 }, { wide: 1200, high: 700 })"));
    }

    // The page stood in for: a screen, a window, and a clock.
    private const string ThePage =
        "var clock = 5000, kept = 0, screen = { availWidth: 1920, availHeight: 1032 }, inside = { clientWidth: 0, clientHeight: 0 }, document = { documentElement: inside }, asked = 0;"
        + " Date = function () { return { getTime: function () { return clock; } }; }; edKeepTheDesk = function () { kept++; }; edDrawChosen = edDrawTools = edSay = function () {};"
        + " edPlaceTheDesk = function (size) { var d = edTheDeskAt(size); arranging.size = size; arranging.desk = d; arranging.room = edTheRoom(); if (!arranging.asking) { asked++; inside.clientWidth = d.wide; inside.clientHeight = d.high; } };"
        + " edLookWhichSizesFit(); edPlaceTheDesk(arranging.fits); asked = 0;"
        + " function pulled(wide, high) { inside.clientWidth = wide; inside.clientHeight = high; edTheWindowWasResized(); } function wait(ms) { clock += ms; edKeepTheDeskFillingItsWindow(); }"
        + " function is() { return arranging.desk.wide + 'x' + arranging.desk.high + ' at ' + arranging.size; }";

    [Theory]
    // As big as fits, it goes on being as big as fits; the window is not argued with.
    [InlineData("pulled(1200, 700); wait(1000); out.push(is(), asked, kept);", "1200x700 at 1, 0, 1")]
    [InlineData("pulled(1200, 700); pulled(1896, 972); wait(1000); out.push(is(), asked, kept);", "1896x972 at 1.5, 0, 1")]
    // A size somebody chose stays while there is room for it.
    [InlineData("edPlaceTheDesk(1); pulled(1800, 900); out.push(is());", "1800x900 at 1")]
    // Smaller than it can be: drawn at the least, and put right once let go.
    [InlineData("pulled(400, 300); out.push(is(), asked); wait(1000); out.push(is(), asked);", "985x552 at 0.875, 0, 985x552 at 0.875, 1")]
    // Not kept while the edge is still moving.
    [InlineData("pulled(1200, 700); wait(400); out.push(kept);", "0")]
    // The screen changed: Windows did it, and the page fills the new one.
    [InlineData("pulled(1200, 700); screen.availWidth = 1366; screen.availHeight = 720; wait(400); out.push(is(), kept);", "1342x660 at 1, 0")]
    // Minimised is not a size.
    [InlineData("pulled(0, 0); out.push(is());", "1896x972 at 1.5")]
    public void A_hand_on_its_edge_lays_the_page_out_again(string done, string expected)
    {
        Assert.Equal(expected, Ask("(function () { var out = []; " + done + " return out.join(', '); }())", ThePage));
    }

    [Fact]
    public void Only_the_arranging_page_has_an_edge_to_take_hold_of()
    {
        MenuFacts facts = new("Game", "app", 1, 1, "Install", ["Install", "Exit"], false);

        string arranging = MenuWriter.MenuPage(facts with { Arranging = true });
        string menu = MenuWriter.MenuPage(facts);

        Assert.Contains("border=\"thick\"", arranging, StringComparison.Ordinal);
        Assert.Contains("maximizebutton=\"yes\"", arranging, StringComparison.Ordinal);
        Assert.Contains("border=\"thin\"", menu, StringComparison.Ordinal);
        Assert.Contains("maximizebutton=\"no\"", menu, StringComparison.Ordinal);
    }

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
