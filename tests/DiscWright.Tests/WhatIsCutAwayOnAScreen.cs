using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// What is cut away from a menu that takes its border's shape: striped while
/// it is arranged, and the desktop's colour when it is looked at on a screen.
/// </summary>
/// <remarks>
/// Until 25 December 2026 the stripes stood on the previewed screen too, a
/// dark box behind the crest of a border where the desktop is seen.
/// </remarks>
public sealed class WhatIsCutAwayOnAScreen : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwcutaway_" + Guid.NewGuid().ToString("N")[..8]);

    public WhatIsCutAwayOnAScreen()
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

    // A menu of 20 by 2 whose first row is cut away, and what its first line,
    // the gap after it and a pixel of the menu itself are painted.
    private const string AMenuWithARowCutAway =
        "var painted = null, times = 0, k, things = {}; STAGE_WIDE = 20; STAGE_HIGH = 2;"
        + " el = function (id) { things[id] = things[id] || { id: id, style: {}, getContext: function () { return { createImageData: function (w, h) { var d = [], i; for (i = 0; i < w * h * 4; i++) { d.push(0); } return { data: d }; }, putImageData: function (data) { painted = id === 'edOutside' ? data.data : 'ELSEWHERE'; times++; } }; } }; return things[id]; };"
        + " function at(n) { return painted.slice(n * 4, n * 4 + 4).join(' '); } function how() { return painted ? at(0) + ', ' + at(5) + ', ' + at(25) : 'not painted'; }"
        + " edDrawThePreview = edPlaceTheDesk = edDrawTheGrid = edChoose = function () {}; arranging.size = 1; arranging.part = 'border'; arranging.outside = []; for (k = 0; k < 40; k++) { arranging.outside.push(k < 20 ? 1 : 0); }";

    private const string Striped = "58 64 74 255, 35 39 46 255, 0 0 0 0";
    private const string TheDesktop = "59 85 104 255, 59 85 104 255, 0 0 0 0";

    [Fact]
    public void It_is_striped_while_it_is_arranged_and_the_desktop_on_a_screen()
    {
        Assert.Equal(
            Striped + " | " + TheDesktop + " | " + TheDesktop + " | " + Striped + " | painted 3 times",
            Ask(
                "(function () { var out = []; edPaintTheOutside(el('edOutside').getContext('2d'), arranging.outside); out.push(how());"
                    + " edPreviewOn(1, 1); out.push(how()); edPreviewOn(2, 1.5); out.push(how()); edStopThePreview(); out.push(how()); return out.join(' | ') + ' | painted ' + times + ' times'; }())",
                AMenuWithARowCutAway));
    }

    [Fact]
    public void A_border_read_while_it_is_on_a_screen_is_painted_for_the_screen()
    {
        // The border's file arrives when it arrives.
        Assert.Equal(TheDesktop, Ask("(function () { arranging.preview = { screen: 1 }; edPaintTheOutside(el('edOutside').getContext('2d'), arranging.outside); return how(); }())", AMenuWithARowCutAway));
    }

    [Fact]
    public void A_menu_with_nothing_cut_away_has_nothing_painted()
    {
        Assert.Equal("not painted", Ask("(function () { arranging.outside = null; edPreviewOn(1, 1); edStopThePreview(); return how(); }())", AMenuWithARowCutAway));
    }

    [Fact]
    public void The_screen_behind_it_is_of_the_same_colour()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));

        Assert.Contains("aBoxOfTheScreen(-sight.left, -sight.top, at.wide, at.high, \"rgb(\" + ED_THE_DESKTOP.join(\", \") + \")\")", page, StringComparison.Ordinal);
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
