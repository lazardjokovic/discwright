using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// The disc's menu drawn bigger on a screen with room for it.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "I suspect the final menu and
/// previews may be very small on a 4K and to an extent even on 2K", and "A
/// larger menu eg equivalent of 125% on 2K and 150% on 4K". The size is
/// decided in <c>menu.js</c>, asked here of <c>cscript</c>; the page draws
/// it, and what it reads off the screen it turns back into the menu's own
/// pixels, which is what the rest of these prove.
/// </remarks>
public sealed class TheMenuDrawnForTheScreen : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwscreen_" + Guid.NewGuid().ToString("N")[..8]);

    public TheMenuDrawnForTheScreen()
    {
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Directory.CreateDirectory(_folder).FullName + @"\menu.js");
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

    private static string Page => File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

    [Theory]
    // What screen.availWidth and availHeight say, the taskbar taken off.
    // 1080 lines: the menu as it always was.
    [InlineData(1920, 1040, "1")]
    [InlineData(1920, 1032, "1")]
    [InlineData(1366, 728, "1")]
    // 1440 lines, "125% on 2K".
    [InlineData(2560, 1392, "1.25")]
    [InlineData(3440, 1392, "1.25")]
    // 2160 lines, "150% on 4K".
    [InlineData(3840, 2112, "1.5")]
    // A 4K screen Windows draws at 150% looks like 2560 by 1440 to the page,
    // and is not made bigger again on top of that.
    [InlineData(2560, 1400, "1.25")]
    // 2880 lines.
    [InlineData(5120, 2832, "2")]
    // Too small even for the menu: nothing smaller.
    [InlineData(800, 560, "1")]
    // A screen turned on its side runs out of width first.
    [InlineData(1440, 2512, "1")]
    public void The_menu_is_drawn_as_big_as_the_screen_has_room_for(int wide, int high, string size)
    {
        Assert.Equal(size, Ask($"String(howBigTheMenuIsDrawn({wide}, {high}, 760, 480))"));
    }

    [Fact]
    public void The_sizes_are_the_four_the_arranging_page_has()
    {
        Assert.Equal("1,1.25,1.5,2", Ask("A_MENU_IS_DRAWN_AT.join()"));
    }

    [Theory]
    [InlineData("150, 1.5", "100")]
    [InlineData("150, 1", "150")]
    [InlineData("150, 0", "150")]
    public void What_is_read_off_the_screen_is_turned_back_into_the_menus_own_pixels(string asked, string pixels)
    {
        Assert.Equal(pixels, Ask($"String(inTheMenusOwnPixels({asked}))"));
    }

    [Theory]
    // A list 200 wide with a bar of 17, drawn at 150%: 300 of buttons and
    // the bar from 300 to 325.5 on the screen.
    [InlineData(310, "1.5", "true")]
    [InlineData(290, "1.5", "false")]
    [InlineData(210, "1.5", "false")]
    // The same list drawn as it always was.
    [InlineData(210, "1", "true")]
    [InlineData(210, "undefined", "true")]
    public void A_press_on_a_lists_bar_is_found_however_big_the_menu_is_drawn(int across, string drawnAt, string onTheBar)
    {
        string right = drawnAt == "1.5" ? "325.5" : "217";

        Assert.Equal(
            onTheBar,
            Ask("String(aBarOfItsOwnIsUnder({ clientWidth: 200, clientLeft: 0, getBoundingClientRect: function () { return { left: 0, right: "
                + right + " }; } }, " + across + ", " + drawnAt + "))"));
    }

    [Fact]
    public void The_page_asks_the_screen_and_never_while_the_menu_is_arranged()
    {
        Assert.Contains(
            "var DRAWN_AT = ARRANGING ? 1 : howBigTheMenuIsDrawn(screen.availWidth, screen.availHeight, 760, 480);\n"
            + "var WINDOW_WIDE = ARRANGING ? 1080 : Math.round(760 * DRAWN_AT);\n"
            + "var WINDOW_HIGH = ARRANGING ? 600 : Math.round(480 * DRAWN_AT);\n",
            Page,
            StringComparison.Ordinal);

        // Bigger before the window is fitted round it.
        Assert.Contains("    drawTheMenuAtItsSize();\n    fitTheWindow();\n", Page, StringComparison.Ordinal);
        Assert.Contains(
            "    if (DRAWN_AT !== 1) {\n        stage.style.msTransformOrigin = \"0 0\";\n        stage.style.msTransform = \"scale(\" + DRAWN_AT + \")\";\n    }\n",
            Page,
            StringComparison.Ordinal);

        // The menu's own height is what it always was, for what is measured in it.
        Assert.Contains("var WINDOW_HIGH_OF_A_MENU = 480;", Page, StringComparison.Ordinal);
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n    WScript.Echo("
                + expression + ");\n  </script>\n</job>\n",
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
