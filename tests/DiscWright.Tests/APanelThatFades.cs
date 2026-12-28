using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// A panel that fades out to one side: what a design keeps of it, what draws
/// it, and that a panel nobody faded is as it was.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 28 December 2026, asked for it. That the menu's own
/// engine draws it was looked at on the test machine, not here.
/// </remarks>
public sealed class APanelThatFades : IDisposable
{
    private const string Box = "\"left\": 10, \"top\": 0, \"width\": 300, \"height\": 480";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwfades_" + Guid.NewGuid().ToString("N")[..8]);

    public APanelThatFades()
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

    // 2.4.0 reads 4 and would have opened such a look without it and without
    // a word. Checked on the page and in the app, which write files alike.
    [Theory]
    [InlineData("""{"panel": {"left": 1, "top": 1, "width": 300, "height": 300, "fadeTo": "left"}}""", 5)]
    [InlineData("""{"panel": {"left": 1, "top": 1, "width": 300, "height": 300, "fadeOver": 20}}""", 1)]
    [InlineData("""{"panel": {"left": 1, "top": 1, "width": 300, "height": 300, "fadeTo": "sideways"}}""", 1)]
    [InlineData("""{"onAGame": {"panel": {"left": 1, "top": 1, "width": 300, "height": 300, "fadeTo": "top"}}}""", 5)]
    public void An_app_that_would_leave_it_out_is_told_it_is_too_old(string design, int format)
    {
        Assert.Equal(format, MenuDesign.Read(design)?.TheFormatItNeeds ?? 1);
        Assert.Equal(format.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("theFormatADesignNeeds(" + design + ")"));
        Assert.Contains("\"format\": " + format, Ask("theDesignWritten(theDesignOf({ design: " + design + " }, true))"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\"fadeTo\": \"left\"", "left 50")]
    [InlineData("\"fadeTo\": \"right\", \"fadeOver\": 100", "right 100")]
    [InlineData("\"fadeTo\": \"top\", \"fadeOver\": 3", "top 10")]
    [InlineData("\"fadeTo\": \"bottom\", \"fadeOver\": 300", "bottom 100")]
    [InlineData("\"fadeTo\": \"middle\", \"fadeOver\": 30", " 50")]
    [InlineData("\"fadeOver\": 30", " 50")]
    public void It_is_read_and_written_the_same_by_the_app_and_by_the_page(string given, string expected)
    {
        string design = "{\"panel\": {" + Box + ", " + given + "}}";
        MenuDesign read = MenuDesign.Read(design)!;
        MenuDesign byThePage = MenuDesign.Read(Ask("theDesignWritten(theDesignOf({ design: " + design + " }, true))"))!;

        Assert.Equal(expected, read.Panel!.FadeTo + " " + read.Panel.FadeOver);
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.Equal(read.Panel, byThePage.Panel);
        Assert.Equal(expected[0] != ' ', read.Written().Contains("fade", StringComparison.Ordinal));
    }

    // Nothing at the side it fades to, all of its colour past how far it goes.
    [Theory]
    [InlineData("left", "x1='0' y1='0' x2='1' y2='0'")]
    [InlineData("right", "x1='1' y1='0' x2='0' y2='0'")]
    [InlineData("top", "x1='0' y1='0' x2='0' y2='1'")]
    [InlineData("bottom", "x1='0' y1='1' x2='0' y2='0'")]
    public void It_is_drawn_from_nothing_at_that_side(string side, string along)
    {
        string drawn = Ask("aPanelsFadeAsAPicture({ colour: '#204060', opacity: 60, fadeTo: '" + side + "', fadeOver: 40 })");

        Assert.Matches("^url\\(\"data:image/svg\\+xml,[A-Za-z0-9%._~!*-]+\"\\)$", drawn);

        string svg = Uri.UnescapeDataString(drawn);

        Assert.Contains(along, svg, StringComparison.Ordinal);
        Assert.Contains("<stop offset='0' stop-color='#204060' stop-opacity='0'/>", svg, StringComparison.Ordinal);
        Assert.Contains("<stop offset='0.2' stop-color='#204060' stop-opacity='0.3'/>", svg, StringComparison.Ordinal);
        Assert.Contains("<stop offset='0.4' stop-color='#204060' stop-opacity='0.6'/>", svg, StringComparison.Ordinal);
        Assert.Contains("preserveAspectRatio='none'", svg, StringComparison.Ordinal);
    }

    // An engine from before these pictures has the whole colour, and a panel
    // that does not fade is not drawn as a picture at all.
    [Theory]
    [InlineData(11, "left", true)]
    [InlineData(9, "left", true)]
    [InlineData(8, "left", false)]
    [InlineData(9, "", false)]
    public void Only_a_panel_that_fades_is_drawn_so_and_only_where_it_can_be(int engine, string side, bool asAPicture)
    {
        string worn = Ask(
            "(function () { var it = { style: {} }, p = { colour: '#204060', opacity: 60, fadeTo: '" + side + "', fadeOver: 40 }; wearAColour(it, p.colour, p.opacity, thePanelFades({ panel: p }) ? p : null); return it.style.background; }())",
            "var document = { documentMode: " + engine + " };");

        Assert.Equal(asAPicture, worn.Contains("svg", StringComparison.Ordinal));
        Assert.Equal(!asAPicture, worn == "rgba(32, 64, 96, 0.60)");
    }

    // The words of the disc's message may stand where the panel is gone.
    [Fact]
    public void The_message_has_a_backing_of_its_own_on_a_panel_that_fades()
    {
        const string Asked = "theRulesOfTheMessage(theDesignOf({ design: { lineIn: 'panel', panel: { left: 0, top: 0, width: 300, height: 480, colour: '#060E11', opacity: 90 FADE } } }, true), '#FFFFFF', null)";

        Assert.Contains("background: transparent", Ask(Asked.Replace("FADE", string.Empty, StringComparison.Ordinal)), StringComparison.Ordinal);
        Assert.DoesNotContain("background: transparent", Ask(Asked.Replace("FADE", ", fadeTo: 'left'", StringComparison.Ordinal)), StringComparison.Ordinal);
    }

    // Moved, it goes on fading; on the menu's other side, to the other side.
    [Fact]
    public void It_goes_on_fading_when_it_is_moved()
    {
        Assert.Equal(
            "99 left 30",
            Ask("(function () { var p; DISC = { design: { panel: { left: 1, top: 1, width: 300, height: 300, fadeTo: 'left', fadeOver: 30 } } }; edPut('panel', { left: 99, top: 1, width: 300, height: 300 }); p = theDesign().panel; return p.left + ' ' + p.fadeTo + ' ' + p.fadeOver; }())", "var DISC = {};"));
        Assert.Equal("right left top bottom undefined", Ask("[theSideAFadeGoesTo('left'), theSideAFadeGoesTo('right'), theSideAFadeGoesTo('top'), theSideAFadeGoesTo('bottom'), String(theSideAFadeGoesTo(undefined))].join(' ')"));
        Assert.Equal(
            "left",
            Ask("theMenuOnTheOtherSide({ pictures: [], panel: { left: 460, top: 0, width: 300, height: 480, colour: '#060E11', opacity: 58, fadeTo: 'right', fadeOver: 50 } }, { look: { listOn: 'right' }, panelWide: 240, small: 2, inFront: 2, behind: 2 }).panel.fadeTo"));
    }

    [Fact]
    public void It_goes_on_the_disc_and_only_when_chosen()
    {
        Assert.Contains("fadeTo:", OnTheDisc(new MenuDesign(Panel: new DesignPanel(1, 1, 300, 300, FadeTo: "left"))), StringComparison.Ordinal);
        Assert.DoesNotContain("fadeTo:", OnTheDisc(new MenuDesign(Panel: new DesignPanel(1, 1, 300, 300))), StringComparison.Ordinal);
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
