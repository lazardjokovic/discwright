using System.Diagnostics;
using System.Globalization;
using System.Text;

using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// How big a menu is when somebody chose: the size it is told to open at while
/// it is arranged, and the keys that change it on a finished disc.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 25 December 2026: "It may be more user friendly to
/// just allow someone creating a menu in this same Preview On window to be
/// able to zoom in or out to set their preferred default resolution for their
/// menu", and "Perhaps even a hotkey on a finished menu could be used to scale
/// in or out on any monitor from the default background size of 760x480 up to
/// the maximum suitable for the system running".
/// </remarks>
public sealed class AMenusSizeChosen : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwsized_" + Guid.NewGuid().ToString("N")[..8]);

    public AMenusSizeChosen()
    {
        Directory.CreateDirectory(_folder);
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));
        File.WriteAllText(Path.Combine(_folder, "page.js"), ByHand, new UTF8Encoding(false));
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

    // The page's own part for this, as built, with what is round it stood in for.
    private static string ByHand
    {
        get
        {
            int from = Page.IndexOf("function aKeyChangedTheSize(e) {", StringComparison.Ordinal);
            int last = Page.IndexOf("function cutTheWindowAgain() {", StringComparison.Ordinal);
            int keeping = Page.IndexOf("function keepTheMenuFillingItsWindow() {", StringComparison.Ordinal);

            return Page[from..(Page.IndexOf("\n}\n", last, StringComparison.Ordinal) + 3)] + Page[keeping..(Page.IndexOf("\n}\n", keeping, StringComparison.Ordinal) + 3)];
        }
    }

    // ------------------------------------------------- the size it opens at

    [Theory]
    // Told, and there is room: that, whatever the screen would have chosen.
    [InlineData("150, 1920, 1032, 1", "1.5")]
    [InlineData("200, 2560, 1392, 1", "2")]
    [InlineData("400, 3840, 2112, 1", "4")]
    // Smaller than the screen would have chosen, too: that is what it is for.
    [InlineData("100, 3840, 2112, 1", "1")]
    [InlineData("100, 1920, 1008, 1.5", "1")]
    [InlineData("125, 3840, 2064, 2", "1.25")]
    // No room for all of it: the biggest under it that there is room for.
    [InlineData("400, 1920, 1032, 1", "2")]
    [InlineData("200, 1366, 720, 1", "1.25")]
    [InlineData("300, 1024, 552, 1", "1")]
    // To the pixel: 960 and the frame's 40, and across 1520 and 16.
    [InlineData("200, 1536, 1000, 1", "2")]
    [InlineData("200, 1535, 1000, 1", "1.5")]
    [InlineData("200, 1536, 999, 1", "1.5")]
    // Too small even for the menu: nothing smaller.
    [InlineData("200, 640, 432, 1", "1")]
    // Not told, or told something that is no size: by the screen, as ever.
    [InlineData("0, 3840, 2112, 1", "1.5")]
    [InlineData("undefined, 1920, 1008, 1.5", "1.5")]
    [InlineData("175, 3840, 2112, 1", "1.5")]
    [InlineData("-100, 3840, 2112, 1", "1.5")]
    [InlineData("'200', 3840, 2112, 1", "1.5")]
    [InlineData("100000, 3840, 2112, 1", "1.5")]
    public void It_opens_as_big_as_it_was_told_where_there_is_room(string toldAndRoom, string size)
    {
        Assert.Equal(size, Ask($"howBigItOpensWhenTold({toldAndRoom}, 760, 480)"));
    }

    [Fact]
    public void On_every_screen_and_told_every_size_it_is_the_biggest_that_fits_and_no_bigger_than_told()
    {
        string[] said = Ask("(function () { var out = [], w = [[1024, 768], [1280, 720], [1366, 768], [1440, 900], [1600, 900], [1920, 1080], [1920, 1200], [2560, 1440], [3440, 1440], [3840, 2160], [5120, 2880], [1080, 1920]], z = [1, 1.25, 1.5, 1.75, 2, 2.5, 3], a, b, c;"
            + " for (a = 0; a < w.length; a++) { for (b = 0; b < z.length; b++) { for (c = 0; c < SIZES_A_MENU_IS_GIVEN.length; c++) {"
            + " out.push([w[a][0], w[a][1] - 48 * z[b], z[b], SIZES_A_MENU_IS_GIVEN[c], howBigItOpensWhenTold(SIZES_A_MENU_IS_GIVEN[c], w[a][0], w[a][1] - 48 * z[b], z[b], 760, 480)].join(',')); } } } return out.join(';'); }())").Split(';');

        Assert.Equal(12 * 7 * 7, said.Length);

        foreach (string each in said)
        {
            double[] m = [.. each.Split(',').Select(one => double.Parse(one, CultureInfo.InvariantCulture))];
            (double wide, double high, double scaling, double told, double size) = (m[0], m[1], m[2], m[3] / 100, m[4]);

            Assert.Contains((int)(size * 100), MenuDesign.SizesItOpensAt);
            Assert.True(size <= told, each);
            Assert.True(size == 1 || Fits(size), each);
            Assert.DoesNotContain(MenuDesign.SizesItOpensAt, bigger => bigger > size * 100 && bigger <= told * 100 && Fits(bigger / 100d));

            bool Fits(double at) => (760 * at) + (16 * scaling) <= wide && (480 * at) + (40 * scaling) <= high;
        }
    }

    [Fact]
    public void The_app_and_the_page_have_the_same_sizes()
    {
        Assert.Equal(string.Join(',', MenuDesign.SizesItOpensAt), Ask("SIZES_A_MENU_IS_GIVEN.join()"));
    }

    [Fact]
    public void The_page_asks_its_design_before_the_window_is_sized()
    {
        int design = Page.IndexOf("var DESIGN = DESIGNED ? ", StringComparison.Ordinal);
        int size = Page.IndexOf("var DRAWN_AT = ARRANGING ? 1 : howBigItOpensHere();\n", StringComparison.Ordinal);
        int sized = Page.IndexOf("window.resizeTo(WINDOW_WIDE, WINDOW_HIGH);", StringComparison.Ordinal);

        Assert.True(design > 0 && size > design && sized > size);
        Assert.Contains(
            "return howBigItOpensWhenTold(DESIGN ? DESIGN.opensAt : 0, screen.availWidth, screen.availHeight, howMuchWindowsScales(screen.deviceXDPI), 760, 480);",
            Page,
            StringComparison.Ordinal);
    }

    // ------------------------------------------------- kept in the project

    [Fact]
    public void The_size_is_read_and_written_again_as_it_was_and_only_when_it_was_chosen()
    {
        MenuDesign read = MenuDesign.Read("""{"format": 1, "opensAt": 150}""")!;

        Assert.Equal(150, read.OpensAt);
        Assert.Contains("\"opensAt\": 150", read.Written(), StringComparison.Ordinal);
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.NotEqual(new MenuDesign(), read);
        Assert.NotNull(read.OrNothingWhenPlain());
        Assert.DoesNotContain("opensAt", new MenuDesign(Fade: true).Written(), StringComparison.Ordinal);

        // An older menu opens it by the screen, and draws nothing wrong.
        Assert.Equal(1, read.TheFormatItNeeds);
    }

    [Theory]
    [InlineData("175")]
    [InlineData("-100")]
    [InlineData("100000")]
    [InlineData("1.5")]
    [InlineData("\"150\"")]
    [InlineData("true")]
    [InlineData("null")]
    [InlineData("{}")]
    public void What_is_no_size_is_by_the_screen(string given)
    {
        Assert.Equal(0, MenuDesign.Read("""{"format": 1, "fade": true, "opensAt": """ + given + "}")!.OpensAt);
    }

    // ------------------------------------------------- the keys

    [Theory]
    [InlineData(187, "bigger")]
    [InlineData(107, "bigger")]
    [InlineData(189, "smaller")]
    [InlineData(109, "smaller")]
    [InlineData(48, "back")]
    [InlineData(96, "back")]
    // An arrow, Enter, Esc and a letter are whatever they were.
    [InlineData(38, "")]
    [InlineData(13, "")]
    [InlineData(27, "")]
    [InlineData(90, "")]
    public void Ctrl_with_plus_minus_and_nought_and_no_other_key(int key, string does)
    {
        Assert.Equal($"[{does}] [] [] []", Ask($"'[' + whatAKeyDoesToTheSize({key}, true, false) + '] [' + whatAKeyDoesToTheSize({key}, false, false) + '] [' + whatAKeyDoesToTheSize({key}, true, true) + '] [' + whatAKeyDoesToTheSize({key}, false, true) + ']'"));
    }

    [Theory]
    // Up through what the screen has room for, and no further.
    [InlineData("1920, 1032, 1", "1", "1.25 1.5 2 2", "1.5 1.25 1 1")]
    [InlineData("1366, 720, 1", "1", "1.25 1.25 1.25 1.25", "1 1 1 1")]
    [InlineData("3840, 2112, 1", "1.5", "2 2.5 3 4", "3 2.5 2 1.5")]
    // Where Windows left it between two, the next one either way.
    [InlineData("1920, 1032, 1", "1.37", "1.5 2 2 2", "1.5 1.25 1 1")]
    // Too small a screen for any: it stays.
    [InlineData("700, 400, 1", "1", "1 1 1 1", "1 1 1 1")]
    // Bigger than there is room for any more, after the screen changed: down.
    [InlineData("1366, 720, 1", "2", "2 2 2 2", "1.5 1.25 1 1")]
    public void Each_press_is_a_size_more_or_less(string room, string from, string up, string down)
    {
        Assert.Equal(
            up + " | " + down,
            Ask("(function () { var size = " + from + ", out = [], back = [], at; for (at = 0; at < 4; at++) { size = theNextSizeOfTheMenu(size, true, " + room + ", 760, 480); out.push(size); }"
                + " for (at = 0; at < 4; at++) { size = theNextSizeOfTheMenu(size, false, " + room + ", 760, 480); back.push(size); } return out.join(' ') + ' | ' + back.join(' '); }())"));
    }

    [Theory]
    // About its middle, 960 before and after.
    [InlineData("572, 776, 966, 1920", "477")]
    [InlineData("477, 966, 776, 1920", "572")]
    // Against an edge it stays on the screen.
    [InlineData("0, 776, 966, 1920", "0")]
    [InlineData("1144, 776, 966, 1920", "954")]
    // Bigger than the screen: its top left is in sight.
    [InlineData("100, 776, 2000, 1366", "0")]
    // On a screen to the left or the right of the first, only its middle is kept.
    [InlineData("-1500, 776, 966, 1920", "-1595")]
    [InlineData("2500, 776, 966, 1920", "2405")]
    public void The_window_grows_about_its_middle_and_stays_on_its_screen(string from, string to)
    {
        Assert.Equal(to, Ask($"whereAGrownWindowGoes({from})"));
    }

    // ------------------------------------------------- the page's own part

    // A window of 776 by 519 round 760 by 480, in the middle of 1920 by 1032.
    private const string AWindow =
        "var said = []; var ARRANGING = false, DESIGNED = true, DESIGN = {}, DISC = { look: {} }, DRAWN_AT = 1, WINDOW_WIDE = 760, WINDOW_HIGH = 480, WAITING_TO_BE_DRAWN = false, cuts = false, cutWell = true;"
        + " var screen = { availWidth: 1920, availHeight: 1032, deviceXDPI: 96 }, document = { documentElement: { clientWidth: 760, clientHeight: 480 } };"
        + " var window = { screenX: 572, screenY: 256, outerWidth: 776, outerHeight: 519,"
        + " resizeTo: function (w, h) { said.push('sized ' + w + ' by ' + h); document.documentElement.clientWidth = w - this.outerWidth + document.documentElement.clientWidth; document.documentElement.clientHeight = h - this.outerHeight + document.documentElement.clientHeight; this.outerWidth = w; this.outerHeight = h; },"
        + " moveTo: function (x, y) { said.push('at ' + x + ', ' + y); this.screenX = x; this.screenY = y; } };"
        + " function howBigItOpensHere() { return 1; } function drawTheMenuAtItsSize() { said.push('drawn at ' + DRAWN_AT); } function theWindowIsCut() { return cuts; } function cutTheWindowToItsShape() { said.push('cut'); return cutWell; }"
        + " function key(code, ctrl) { return aKeyChangedTheSize({ keyCode: code, ctrlKey: ctrl !== false, altKey: false }); }";

    [Fact]
    public void A_press_grows_the_menu_and_its_window_and_nought_puts_both_back()
    {
        Assert.Equal(
            "sized 966 by 639, at 477, 196, drawn at 1.25, inside 950 by 600 | sized 1156 by 759, at 382, 136, drawn at 1.5, inside 1140 by 720 | sized 776 by 519, at 572, 256, drawn at 1, inside 760 by 480 | nothing",
            Ask("(function () { var out = []; function go(code) { said = []; key(code); if (said.length) { said.push('inside ' + WINDOW_WIDE + ' by ' + WINDOW_HIGH); } out.push(said.join(', ') || 'nothing'); }"
                + " go(187); go(107); go(48); go(48); return out.join(' | '); }())", AWindow));
    }

    // The engine zooms the page by the same keys, so they are kept from it
    // even when there is no size to go to. Any other key goes on as it was.
    [Theory]
    [InlineData("key(187)", "true, 1.25")]
    [InlineData("key(189)", "true, 1")]
    [InlineData("key(48)", "true, 1")]
    [InlineData("key(187, false)", "false, 1")]
    [InlineData("key(38)", "false, 1")]
    [InlineData("theWheelChangedTheSize({ ctrlKey: true, wheelDelta: 120 })", "true, 1.25")]
    [InlineData("theWheelChangedTheSize({ ctrlKey: true, wheelDelta: -120 })", "true, 1")]
    [InlineData("theWheelChangedTheSize({ ctrlKey: false, wheelDelta: 120 })", "false, 1")]
    [InlineData("theWheelChangedTheSize(null)", "false, 1")]
    // While it is arranged both are the arranging page's.
    [InlineData("(ARRANGING = true, key(187))", "false, 1")]
    [InlineData("(ARRANGING = true, theWheelChangedTheSize({ ctrlKey: true, wheelDelta: 120 }))", "false, 1")]
    // Off the screen, waiting for its shape: heard, and nothing done.
    [InlineData("(WAITING_TO_BE_DRAWN = true, key(187))", "true, 1")]
    public void Only_these_are_taken_and_every_one_of_them_is(string press, string expected)
    {
        Assert.Equal(expected, Ask("(function () { var heard = " + press + "; return heard + ', ' + DRAWN_AT; }())", AWindow));
    }

    [Theory]
    [InlineData("cuts = true", "drawn at 1.25, cut")]
    // The helper could not cut it bigger: back, rather than a corner of it.
    [InlineData("cuts = true; cutWell = false", "drawn at 1.25, cut, sized 776 by 519, at 572, 256, drawn at 1, cut")]
    [InlineData("cuts = false; cutWell = false", "drawn at 1.25")]
    // No design on this disc, and nothing to ask of one.
    [InlineData("DESIGNED = false; theWindowIsCut = null", "drawn at 1.25")]
    public void A_window_with_a_shape_is_cut_again(string how, string expected)
    {
        Assert.Equal("sized 966 by 639, at 477, 196, " + expected, Ask("(function () { " + how + "; key(187); return said.join(', '); }())", AWindow));
    }

    // Windows made it another size, the scaling changed under it: 1449 by 959
    // round 1425 by 900 on the test machine. Cut once, and not every second.
    [Theory]
    [InlineData("cuts = true", 1425, 900, "drawn at 1.875, cut")]
    [InlineData("cuts = true", 514, 325, "drawn at 0.676, cut")]
    [InlineData("cuts = true; cutWell = false", 1425, 900, "drawn at 1.875, cut")]
    [InlineData("cuts = false", 1425, 900, "drawn at 1.875")]
    [InlineData("DESIGNED = false; theWindowIsCut = null", 1425, 900, "drawn at 1.875")]
    [InlineData("cuts = true", 760, 480, "")]
    [InlineData("cuts = true; WAITING_TO_BE_DRAWN = true", 1425, 900, "")]
    public void And_when_Windows_made_it_another_size(string how, int insideWide, int insideHigh, string expected)
    {
        Assert.Equal(
            expected,
            Ask("(function () { " + how + "; drawTheMenuAtItsSize = function () { said.push('drawn at ' + Math.round(DRAWN_AT * 1000) / 1000); }; document.documentElement = { clientWidth: " + insideWide + ", clientHeight: " + insideHigh + " };"
                + " keepTheMenuFillingItsWindow(); keepTheMenuFillingItsWindow(); return said.join(', '); }())", AWindow));
    }

    [Fact]
    public void An_engine_that_will_not_size_the_window_leaves_the_menu_as_it_was()
    {
        Assert.Equal("true, 1, 760", Ask("(function () { window.resizeTo = function () { throw new Error('no'); }; return key(187) + ', ' + DRAWN_AT + ', ' + WINDOW_WIDE; }())", AWindow));
    }

    // Both before anything else hears them, and neither while the list or the
    // buttons do.
    [Fact]
    public void The_keys_and_the_wheel_ask_first_whether_it_was_the_size()
    {
        Assert.Contains("return !aKeyWouldLoadThePageAgain(window.event.keyCode) && !aKeyChangedTheSize(window.event) && !aKeyWasPressed(window.event.keyCode, window.event.repeat);", Page, StringComparison.Ordinal);
        Assert.Contains("return !theWheelChangedTheSize(window.event) && !theWheelTurnedAList(window.event);", Page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_helper_that_cuts_the_window_is_asked_whether_it_did_and_the_title_is_put_back()
    {
        string design = File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal);
        int from = design.IndexOf("function cutTheWindowToItsShape() {", StringComparison.Ordinal);
        string cutting = design[from..(design.IndexOf("\n}\n", from, StringComparison.Ordinal) + 3)];

        Assert.Equal(
            "true false false, TWO GAMES, asked by DiscWright",
            Ask("(function () { var out = [], how = 0, asked = ''; document = { title: 'TWO GAMES' }; DESIGN = {}; DISC = { look: {} }; onTheDisc = theDisc = whatTheWindowIsCutTo = function () { return ''; };"
                + " theLineThatShapesTheWindow = function (helper, title) { asked = title.split(' ')[0]; return title; }; ActiveXObject = function () { this.Run = function (line, look, wait) { if (how === 9 || look !== 0 || wait !== true || document.title !== line) { throw new Error('no'); } return how; }; };"
                + " " + cutting.Replace("function cutTheWindowToItsShape()", "cutTheWindowToItsShape = function ()", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal)
                + "; out.push(cutTheWindowToItsShape()); how = 2; out.push(cutTheWindowToItsShape()); how = 9; out.push(cutTheWindowToItsShape()); return out.join(' ') + ', ' + document.title + ', asked by ' + asked; }())"));
    }

    private string Ask(string expression, string first = "")
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n" + first + "\n  </script>\n  <script language=\"JScript\" src=\"page.js\" />\n"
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
