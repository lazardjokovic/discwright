using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// The menu being arranged moved about the window by holding the right
/// button, and put back in the middle. xniwo, discwright#98, 28 December 2026.
/// </summary>
public sealed class TheMenuMovedAbout : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwabout_" + Guid.NewGuid().ToString("N")[..8]);

    public TheMenuMovedAbout()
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

    // The page has one place for a press, and the list of games had set its own
    // before this one took it: a press elsewhere no longer shut the list.
    [Theory]
    [InlineData("onmousedown", "edPressedAnywhere")]
    [InlineData("onmousemove", "edDragTheMenu")]
    [InlineData("onmouseup", "edLetTheMenuGo")]
    public void The_whole_pages_presses_are_answered_in_one_place(string what, string by)
    {
        string set = Assert.Single(System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")), @"document\." + what + @"\s*=\s*(\w+)").Select(found => found.Groups[1].Value));

        Assert.Equal(by, set);
    }

    [Fact]
    public void However_far_it_is_dragged_some_of_it_is_left_to_drag_back_by()
    {
        Assert.Equal(
            "all",
            Ask("(function () { var wrong = [], r = [[1280, 672], [1920, 1032], [3840, 2112]], at, x, y, d, least; for (at = 0; at < 3; at++) { for (x = -9000; x <= 9000; x += 450) { for (y = -9000; y <= 9000; y += 450) {"
                + " d = theDeskWithTheMenuMoved(theDeskAt(1, r[at][0], r[at][1]), { across: x, down: y }); least = 119 * d.tools;"
                + " if (d.stageLeft + d.stageWide < least || d.wide - d.stageLeft < least || d.stageTop + d.stageHigh - d.toolsTop < least || d.high - d.stageTop < least || d.saysTop > Math.max(theDeskAt(1, r[at][0], r[at][1]).saysTop, d.high - 80 * d.tools)) { wrong.push([r[at], x, y].join('/')); } } } }"
                + " return wrong.length ? wrong.slice(0, 5).join(' ') : 'all'; }())"));
    }

    [Theory]
    [InlineData(0, 0, "middle")]
    [InlineData(10, -10, "middle")]
    [InlineData(40, 0, "40,0")]
    [InlineData(0, -60, "0,-60")]
    public void It_goes_as_far_as_the_pointer_and_near_the_middle_is_the_middle(int across, int down, string goes)
    {
        Assert.Equal(goes, Ask($"(function () {{ var by = howFarTheMenuGoes({across}, {down}, theDeskAt(1, 1920, 1032)); return by ? by.across + ',' + by.down : 'middle'; }}())"));
    }

    [Theory]
    [InlineData("1.5 10 menu=-40,12", "-40,12")]
    [InlineData("1.5 10 parts=left,60 menu=5,-900", "5,-900")]
    [InlineData("1.5 10", "middle")]
    [InlineData("1.5 10 menu=", "middle")]
    [InlineData("1.5 10 menu=1.5,2", "middle")]
    [InlineData("1.5 10 menu=1234567,2", "middle")]
    public void Where_it_was_left_is_kept_with_the_grid_and_read_back(string text, string moved)
    {
        Assert.Equal(moved, Ask("(function () { var k = theDeskKeptIn('" + text + "', [1, 1.5]).menuMoved; return k ? k.across + ',' + k.down : 'middle'; }())"));
        Assert.Equal(
            moved == "middle" ? "1.5 10" : "1.5 10 menu=" + moved,
            Ask("theDeskAsWritten(1.5, 10, 'points', false, false, null, theDeskKeptIn('" + text + "', [1, 1.5]).menuMoved)"));
    }

    // The page itself, stood in for: presses, drags and letting go.
    private const string ThePage =
        "var things, clock = 0, window = {}, screen; things = { edGlass: { style: {}, setCapture: function () {}, releaseCapture: function () {} } }; el = function (id) { return things[id]; }; screen = { availWidth: 1920, availHeight: 1032 };"
        + " edPlaceTheDesk = edDrawTheZoom = edKeepTheDesk = function () {}; edResize = function (size) { arranging.size = size; };"
        + " function mouse(what, button, x, y) { window.event = { button: button, clientX: x, clientY: y }; what(); }"
        + " function drag(button, x, y) { mouse(edTakeTheMenu, button, 500, 500); mouse(edDragTheMenu, button, 500 + x, 500 + y); mouse(edLetTheMenuGo, button, 500 + x, 500 + y); }"
        + " function press() { drag(2, 0, 0); } function is() { return arranging.menuMoved ? arranging.menuMoved.across + ',' + arranging.menuMoved.down : 'middle'; }";

    [Theory]
    [InlineData("drag(2, 60, 30);", "60,30")]
    // From where it is, not from the middle again.
    [InlineData("drag(2, 60, 30); drag(2, 20, 20);", "80,50")]
    // The left button arranges, and a shaky press is a press.
    [InlineData("drag(1, 60, 30);", "middle")]
    [InlineData("drag(2, 2, 2);", "middle")]
    // Two quick presses put it back, one does not, nor a press after a drag.
    [InlineData("drag(2, 60, 30); press();", "60,30")]
    [InlineData("drag(2, 60, 30); press(); press();", "middle")]
    [InlineData("drag(2, 60, 30); edFitTheMenu();", "middle")]
    // Not with a part in hand, nor on another screen.
    [InlineData("arranging.held = {}; drag(2, 60, 30);", "middle")]
    [InlineData("arranging.preview = {}; drag(2, 60, 30);", "middle")]
    public void The_right_button_moves_it_and_two_presses_put_it_back(string done, string where)
    {
        Assert.Equal(where, Ask("(function () { " + done + " return is(); }())", ThePage));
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
