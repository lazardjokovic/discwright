using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DiscWright.Tests;

/// <summary>
/// The menu drawn bigger while it is arranged. xniwo, discwright#98, 8
/// December 2026: "being able to slightly enlarge or even maximise the editor
/// window (whatever looks best) for the accurate positioning of objects".
/// </summary>
/// <remarks>
/// The rules run under cscript and are held against the same arithmetic done
/// here, over every size and a grid of screens. What reads a box or the
/// pointer off the screen is held by its text, since nothing here has a
/// screen. That a part dragged on a menu drawn at twice its size moves by
/// the menu's own pixels was driven in the real mshta on the test machine.
/// </remarks>
public sealed partial class TheMenuDrawnBigger : IDisposable
{
    private static readonly double[] Sizes = [1, 1.25, 1.5, 2, 2.5, 3, 4];

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwbigger_" + Guid.NewGuid().ToString("N")[..8]);

    public TheMenuDrawnBigger()
    {
        Directory.CreateDirectory(_folder);

        foreach (string each in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(TheMenusFiles.AsBuilt(each), Path.Combine(_folder, each));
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

    private static string Editor => File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

    // ------------------------------------------------------------ the sizes

    [Fact]
    public void Seven_sizes_the_menu_as_it_is_first()
    {
        Assert.Equal("[1,1.25,1.5,2,2.5,3,4]", Ask("shown(ED_SIZES)"));
    }

    public static TheoryData<double> EverySize() => [0.8, 0.875, .. Sizes];

    // Where everything goes, worked out here from the measures: a column of
    // tools is 280 wide, the strip 44 high and the words 80, all of them
    // bigger by the rule a menu is; 20 beside the menu and 8 above it at the
    // least; and a window's frame is up to 24 by 60.
    private static (int Columns, double Tools, double Wide, double High, double Left, double Top, double ToolsLeft) Desk(double size, int roomWide, int roomHigh)
    {
        double tools = new[] { 2, 1.5, 1.25, 1 }.First(each => each == 1 || (760 * each <= roomWide * 0.6 && 480 * each <= roomHigh * 0.45));
        double stageWide = Math.Floor(760 * size + 0.5), stageHigh = Math.Floor(480 * size + 0.5);
        double column = 280 * tools, strip = 44 * tools, says = 80 * tools;
        double wide = Math.Max(20 + stageWide + 20 + column, roomWide - 24), high = Math.Max(strip + 8 + stageHigh + says, roomHigh - 60);
        int columns = wide >= 20 + stageWide + 20 + column + column ? 2 : 1;
        double from = columns == 2 ? column : 0;

        return (columns, tools, wide, high, from + Math.Floor((wide - column - from - stageWide) / 2),
            strip + Math.Max(8, Math.Floor((high - strip - stageHigh - says) / 2)), wide - column);
    }

    [Theory]
    [MemberData(nameof(EverySize))]
    public void At_every_size_on_every_screen_the_menu_is_between_the_columns_and_nothing_is_on_anything(double size)
    {
        // Rooms a page can be told it has, the taskbar taken off: 1366 by 768,
        // 1280 by 720, 1536 by 864, screens of 1080, 1200, 1440 and 2160 lines,
        // and one far wider than it is high.
        (int Wide, int High)[] rooms = [(1366, 728), (1280, 672), (1536, 824), (1920, 1032), (1920, 1152), (2560, 1392), (3440, 1392), (3840, 2112), (640, 440)];
        string[] said = Ask("(function () { var r = [" + string.Join(",", rooms.Select(r => $"[{r.Wide},{r.High}]")) + "], out = [], at, d; for (at = 0; at < r.length; at++) { d = theDeskAt("
            + size.ToString(CultureInfo.InvariantCulture)
            + ", r[at][0], r[at][1]); out.push([d.columns, d.tools, d.wide, d.high, d.stageLeft, d.stageTop, d.toolsLeft, d.toolsTop, d.stageWide, d.stageHigh, d.saysTop].join(',')); } return out.join(';'); }())").Split(';');

        for (int at = 0; at < rooms.Length; at++)
        {
            double[] d = [.. said[at].Split(',').Select(each => double.Parse(each, CultureInfo.InvariantCulture))];
            (int columns, double tools, double wide, double high, double left, double top, double toolsLeft) = Desk(size, rooms[at].Wide, rooms[at].High);

            Assert.Equal([columns, tools, wide, high, left, top, toolsLeft], d[..7]);

            // The menu clear of the columns, under the strip, and the words
            // under it inside the window.
            Assert.True(d[4] >= (columns == 2 ? 280 * tools : 0) + 20, $"{rooms[at]}: the menu is on the parts.");
            Assert.True(d[4] + d[8] + 20 <= d[6], $"{rooms[at]}: the menu is on the tools.");
            Assert.Equal(44 * tools, d[7]);
            Assert.True(d[5] >= d[7] + 8, $"{rooms[at]}: the menu is under the strip.");
            Assert.Equal(d[5] + d[9] + 12, d[10]);
            Assert.True(d[10] + 68 * tools <= d[3], $"{rooms[at]}: the words run off the window.");
        }
    }

    [Theory]
    // The room of a real screen; the size it opens at; how many columns; how
    // big the tools are drawn.
    [InlineData(1366, 728, "1 1 1")]
    [InlineData(1280, 672, "1 1 1")]
    [InlineData(1440, 852, "1 2 1")]
    [InlineData(1536, 824, "1 2 1")]
    [InlineData(1920, 1032, "1.5 2 1")]
    [InlineData(1920, 1152, "1.5 2 1")]
    [InlineData(2560, 1392, "2 2 1.25")]
    [InlineData(3840, 2112, "3 2 1.5")]
    [InlineData(0, 0, "1 1 1")]
    public void It_opens_at_the_biggest_size_that_leaves_room_for_two_columns(int roomWide, int roomHigh, string expected)
    {
        Assert.Equal(expected, Ask($"(function () {{ var s = theSizeToArrangeAt({roomWide}, {roomHigh}), d = theDeskAt(s, {roomWide}, {roomHigh}); return [s, d.columns, d.tools].join(' '); }}())"));
    }

    [Fact]
    public void A_bigger_size_chosen_folds_the_tools_into_one_column_and_the_window_stays()
    {
        Assert.Equal(
            "2 1896 1092, 1 1896 1092",
            Ask("(function () { var a = theDeskAt(1.5, 1920, 1152), b = theDeskAt(2, 1920, 1152); return [a.columns, a.wide, a.high].join(' ') + ', ' + [b.columns, b.wide, b.high].join(' '); }())"));
    }

    [Theory]
    // The screen, Windows' scaling and whether the menu has a frame; how big
    // the menu is drawn there, how many of the screen's pixels it is, and
    // whether the whole of it is on the screen.
    [InlineData("1920, 1080, 1, true", "1, 760 by 480, fits")]
    [InlineData("2560, 1440, 1, true", "1.25, 950 by 600, fits")]
    [InlineData("3840, 2160, 1, true", "1.5, 1140 by 720, fits")]
    // It opens as big as Windows draws everything else.
    [InlineData("1920, 1200, 1.25, true", "1.25, 950 by 600, fits")]
    [InlineData("1920, 1200, 1.5, true", "1.5, 1140 by 720, fits")]
    [InlineData("3840, 2160, 2, true", "2, 1520 by 960, fits")]
    [InlineData("3840, 2160, 1.5, true", "1.5, 1140 by 720, fits")]
    [InlineData("2560, 1400, 1, true", "1.25, 950 by 600, fits")]
    [InlineData("2560, 1400, 1.5, true", "1.5, 1140 by 720, fits")]
    [InlineData("1366, 768, 1, true", "1, 760 by 480, fits")]
    [InlineData("1366, 768, 1.5, true", "1.25, 950 by 600, fits")]
    // The taskbar and the title bar are what does not fit: 480, 72 and 46.5.
    [InlineData("1024, 599, 1.5, true", "1, 760 by 480, fits")]
    [InlineData("1024, 598, 1.5, true", "1, 760 by 480, does not fit")]
    [InlineData("1024, 598, 1.5, false", "1, 760 by 480, fits")]
    // Tall enough and not wide enough: a screen stood on its side.
    [InlineData("720, 1280, 1, true", "1, 760 by 480, does not fit")]
    public void On_another_screen_the_menu_is_as_big_as_it_would_be_there(string screen, string expected)
    {
        Assert.Equal(expected, Ask("(function () { var m = theMenuOnAScreen(" + screen + ", 1400, 800); return m.drawn + ', ' + m.pixelsWide + ' by ' + m.pixelsHigh + ', ' + (m.fits ? 'fits' : 'does not fit'); }())"));
    }

    [Fact]
    public void The_menus_size_on_another_screen_is_the_one_a_disc_works_out_there()
    {
        // The disc asks with what Windows leaves of the screen, which is less
        // the taskbar: see the head of the page.
        Assert.Contains("howBigItOpensWhenTold(DESIGN ? DESIGN.opensAt : 0, screen.availWidth, screen.availHeight, howMuchWindowsScales(screen.deviceXDPI), 760, 480)", File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")), StringComparison.Ordinal);
        Assert.Equal(
            "same",
            Ask("(function () { var s, z, w, k; for (s = 0; s < ED_SCREENS.length; s++) { for (z = 0; z < ED_SCALINGS.length; z++) { w = ED_SCREENS[s]; k = ED_SCALINGS[z];"
                + " if (theMenuOnAScreen(w.wide, w.high, k, true, 1000, 500).drawn !== howBigTheMenuOpens(w.wide, w.high - 48 * k, k, 760, 480)) { return aScreenInWords(w) + ' at ' + k; } } } return 'same'; }())"));

        // And told how big to open, the same as the disc told it.
        Assert.Equal(
            "same 112",
            Ask("(function () { var s, z, t, w, k, many = 0; for (s = 0; s < ED_SCREENS.length; s++) { for (z = 0; z < ED_SCALINGS.length; z++) { for (t = 0; t < SIZES_A_MENU_IS_GIVEN.length; t++) { w = ED_SCREENS[s]; k = ED_SCALINGS[z]; many++;"
                + " if (theMenuOnAScreen(w.wide, w.high, k, true, 1000, 500, false, SIZES_A_MENU_IS_GIVEN[t]).drawn !== howBigItOpensWhenTold(SIZES_A_MENU_IS_GIVEN[t], w.wide, w.high - 48 * k, k, 760, 480)) { return aScreenInWords(w) + ' at ' + k; } } } } return 'same ' + many; }())"));
    }

    [Fact]
    public void Every_screen_is_drawn_whole_in_the_room_there_is_with_the_menu_in_the_middle_of_it()
    {
        string[] said = Ask("(function () { var out = [], s, z, m; for (s = 0; s < ED_SCREENS.length; s++) { for (z = 0; z < ED_SCALINGS.length; z++) { m = theMenuOnAScreen(ED_SCREENS[s].wide, ED_SCREENS[s].high, ED_SCALINGS[z], true, 1200, 640);"
            + " out.push([m.wide, m.high, m.taskbar, m.bar, m.menuLeft, m.menuTop, 760 * m.size, 480 * m.size, m.fits ? 1 : 0, m.showsWide, m.showsHigh].join(',')); } } return out.join(';'); }())").Split(';');

        Assert.Equal(16, said.Length);

        foreach (string each in said)
        {
            double[] m = [.. each.Split(',').Select(one => double.Parse(one, CultureInfo.InvariantCulture))];

            // The shape such a screen has, and as big as the room lets it,
            // one way or the other.
            Assert.InRange(m[0] / m[1], 1.77, 1.79);
            Assert.True(m[0] <= 1200 && m[1] <= 640 && (m[0] == 1200 || m[1] == 640), each);

            if (m[8] == 1)
            {
                Assert.InRange(Math.Abs((m[4] * 2) + m[6] - m[0]), 0, 2);
                Assert.InRange(Math.Abs(m[5] - m[3] - (m[1] - m[2] - m[5] - m[7])), 0, 3);
                Assert.Equal((760d, 480d), (m[9], m[10]));
            }
            else
            {
                // Cut off where the screen or its taskbar would cut it.
                double scale = m[6] / 760;

                Assert.InRange(m[4] + (m[9] * scale), 0, m[0] + 2);
                Assert.InRange(m[5] + (m[10] * scale), 0, m[1] - m[2] + 2);
                Assert.True(m[9] < 760 || m[10] < 480, each);
            }
        }
    }

    // Drawn whole, all of the screen is in sight, and the menu as much of it
    // as is on that screen.
    // At its real size a pixel is a pixel, what is in sight is no bigger than
    // the room, the menu is in the middle of it as far as the screen goes,
    // and it is cut off just where the sight of it ends.
    [Theory]
    [InlineData(1302, 516)]
    [InlineData(1480, 640)]
    [InlineData(1856, 828)]
    [InlineData(2496, 1157)]
    [InlineData(3776, 1846)]
    public void At_its_real_size_a_screen_is_seen_through_the_room_there_is(int roomWide, int roomHigh)
    {
        string room = roomWide + ", " + roomHigh;
        string[] said = Ask("(function () { var out = [], s, z, f, m, w, i, c; for (s = 0; s < ED_SCREENS.length; s++) { for (z = 0; z < ED_SCALINGS.length; z++) { for (f = 0; f < 2; f++) {"
            + " m = theMenuOnAScreen(ED_SCREENS[s].wide, ED_SCREENS[s].high, ED_SCALINGS[z], f === 1, " + room + "); w = whatIsInSight(m, " + room + ");"
            + " if (!w.wholeScreen || w.left || w.top || w.wide !== m.wide || w.high !== m.high || w.cut.left || w.cut.top || w.cut.right !== m.showsWide || w.cut.bottom !== m.showsHigh) { return 'not whole: ' + s + ' ' + z; }"
            + " m = theMenuOnAScreen(ED_SCREENS[s].wide, ED_SCREENS[s].high, ED_SCALINGS[z], f === 1, " + room + ", true); i = whatIsInSight(m, " + room + "); c = i.cut;"
            + " out.push([m.small, m.wide, m.high, i.left, i.top, i.wide, i.high, m.menuLeft, m.menuTop - m.bar, m.showsWide * m.size, m.showsHigh * m.size + m.bar, c.left, c.top, c.right, c.bottom, m.size, m.showsWide, m.showsHigh, i.wholeMenu ? 1 : 0, i.wholeScreen ? 1 : 0, m.bar].join(',')); } } } return out.join(';'); }())").Split(';');

        Assert.Equal(32, said.Length);

        foreach (string each in said)
        {
            double[] m = [.. each.Split(',').Select(one => double.Parse(one, CultureInfo.InvariantCulture))];
            (double wide, double high, double left, double top, double seesWide, double seesHigh) = (m[1], m[2], m[3], m[4], m[5], m[6]);
            (double menuLeft, double menuTop, double menuWide, double menuHigh) = (m[7], m[8], m[9], m[10]);

            Assert.Equal(1, m[0]);
            Assert.Equal((Math.Min(wide, roomWide), Math.Min(high, roomHigh)), (seesWide, seesHigh));
            Assert.InRange(left, 0, wide - seesWide);
            Assert.InRange(top, 0, high - seesHigh);
            Assert.Equal(seesWide == wide && seesHigh == high, m[19] == 1);

            // In the middle, unless the screen ends first.
            Assert.True(left == 0 || left == wide - seesWide || Math.Abs(menuLeft + (menuWide / 2) - left - (seesWide / 2)) <= 1, each);
            Assert.True(top == 0 || top == high - seesHigh || Math.Abs(menuTop + (menuHigh / 2) - top - (seesHigh / 2)) <= 1, each);

            // With room for all of it, all of it is there.
            if (menuWide <= seesWide && menuHigh <= seesHigh)
            {
                Assert.Equal((0d, 0d, m[16], m[17], 1d), (m[11], m[12], m[13], m[14], m[18]));
            }

            // Where it is cut is where the sight ends, to a pixel of the menu.
            double size = m[15], stageTop = menuTop + m[20];
            Assert.InRange((m[11] * size) + menuLeft, Math.Max(left, menuLeft) - size, Math.Max(left, menuLeft) + size);
            Assert.InRange((m[12] * size) + stageTop, Math.Max(top, stageTop) - size, Math.Max(top, stageTop) + size);
            Assert.InRange((m[13] * size) + menuLeft, Math.Min(left + seesWide, menuLeft + menuWide) - size, Math.Min(left + seesWide, menuLeft + menuWide) + size);
            Assert.InRange((m[14] * size) + stageTop, Math.Min(top + seesHigh, menuTop + menuHigh) - size, Math.Min(top + seesHigh, menuTop + menuHigh) + size);
        }
    }

    // xniwo measured the menu in the picture they were shown, 774 by 489 for
    // the 950 by 600 that was said, and asked which was right.
    [Theory]
    [InlineData("2560, 1440, 1.25, true, 2086, 1173", " Shown here at 81% of its real size, so that the whole screen is in sight.")]
    [InlineData("1366, 768, 1, true, 3776, 1846", " Shown here at 240% of its real size.")]
    [InlineData("1920, 1080, 1, true, 1920, 1080", " This is its real size.")]
    [InlineData("1920, 1080, 1, true, 1919, 1080, true", " This is its real size, with only the middle of the screen in sight.")]
    [InlineData("1366, 768, 1, true, 3776, 1846, true", " This is its real size.")]
    [InlineData("2560, 1440, 1.25, true, 1856, 828, true", " This is its real size, with only the middle of the screen in sight.")]
    [InlineData("3840, 2160, 2, true, 1856, 828, true", " This is its real size, with as much of the menu in sight as there is room for.")]
    public void How_much_smaller_it_is_drawn_here_is_said(string screen, string expected)
    {
        string[] of = screen.Split(", ");

        Assert.Equal(
            expected.Trim(),
            Ask("(function () { var m = theMenuOnAScreen(" + screen + "), said = whatIsSaidOfAScreen({ wide: " + of[0] + ", high: " + of[1] + " }, " + of[2] + ", m, whatIsInSight(m, " + of[4] + ", " + of[5] + "));"
                + " return said.substring(said.indexOf('pixels.') + 7); }())"));
    }

    [Fact]
    public void What_is_said_of_a_screen_too_small_says_so()
    {
        Assert.Equal(
            "<b>640 by 480 at 100%</b> &nbsp; The menu is drawn at 100% and is 760 by 480 of the screen's pixels. <span style=\"color: #FF8A7A\">This screen is too small for the whole menu.</span>",
            Ask(SaidOf("640, 480", "1")));

        // Bigger than the screen has room for: the menu goes as far as it can.
        Assert.Equal(
            "<b>1920 by 1080 at 200%</b> &nbsp; The menu is drawn at 150% and is 1140 by 720 of the screen's pixels. Other programs are drawn at 200% there, so it looks small beside them.",
            Ask(SaidOf("1920, 1080", "2")));
        Assert.Equal(
            "<b>3840 by 2160 at 150%</b> &nbsp; The menu is drawn at 150% and is 1140 by 720 of the screen's pixels.",
            Ask(SaidOf("3840, 2160", "1.5")));
        Assert.Equal(
            "<b>3840 by 2160 at 100%</b> &nbsp; The menu is drawn at 150% and is 1140 by 720 of the screen's pixels.",
            Ask(SaidOf("3840, 2160", "1")));

        // Without how it is drawn here, which every one of them has after it.
        static string SaidOf(string screen, string scaling) =>
            "(function () { var m = theMenuOnAScreen(" + screen + ", " + scaling + ", true, 1000, 500), said = whatIsSaidOfAScreen({ wide: " + screen.Replace(", ", ", high: ", StringComparison.Ordinal) + " }, " + scaling
                + ", m, whatIsInSight(m, 1000, 500)); return said.substring(0, said.indexOf(' Shown here at')); }())";
    }

    [Theory]
    [InlineData("1", "1")]
    [InlineData("2", "1")]
    [InlineData("2.5", "0.8")]
    [InlineData("4", "0.5")]
    public void A_handle_grows_with_the_menu_up_to_twice_and_no_further(string size, string drawn)
    {
        Assert.Equal(drawn, Ask($"String(howBigAHandleIsDrawn({size}))"));
    }

    [Theory]
    [MemberData(nameof(EverySize))]
    public void Every_size_has_a_button_in_words(double size)
    {
        Assert.Equal(
            string.Create(CultureInfo.InvariantCulture, $"{(int)Math.Round(size * 100)}%"),
            Ask(string.Create(CultureInfo.InvariantCulture, $"aSizeInWords({size})")));
    }

    // ------------------------------------------------------------ the room

    // The rooms of real screens at 100%, 125% and 150%, and every step either
    // side of where one more size fits.
    private static readonly int[] RoomsWide = [800, 1024, 1096, 1280, 1293, 1294, 1366, 1440, 1483, 1484, 1536, 1600, 1680, 1720, 1856, 1863, 1864, 1920, 2048, 2560, 3840];
    private static readonly int[] RoomsHigh = [600, 640, 680, 720, 728, 760, 768, 779, 780, 864, 899, 900, 940, 1000, 1032, 1040, 1080, 1120, 1128, 1139, 1140, 1152, 1392, 2112];

    public static TheoryData<int, int> Screens()
    {
        TheoryData<int, int> rows = [];

        foreach (int w in RoomsWide)
        {
            foreach (int h in RoomsHigh)
            {
                rows.Add(w, h);
            }
        }

        return rows;
    }

    // Every room asked in one run of cscript, and each case still held
    // against its own answer. A run each made these 504 cases two minutes of
    // a suite that otherwise takes half a minute.
    private static readonly Lazy<Dictionary<(int Wide, int High), string>> WhatEveryRoomGets = new(() =>
    {
        string[] said = AskOnce(
            "(function () { var wide = [" + string.Join(",", RoomsWide) + "], high = [" + string.Join(",", RoomsHigh) + "], out = [], a, b;"
                + " for (a = 0; a < wide.length; a++) { for (b = 0; b < high.length; b++) {"
                + " out.push(shown(theSizesThatFit(wide[a], high[b])) + '|' + theSizeToArrangeAt(wide[a], high[b])); } }"
                + " return out.join(';'); }())").Split(';');
        Dictionary<(int Wide, int High), string> answers = [];
        int at = 0;

        foreach (int w in RoomsWide)
        {
            foreach (int h in RoomsHigh)
            {
                answers[(w, h)] = said[at++];
            }
        }

        Assert.Equal(said.Length, at);

        return answers;
    });

    [Theory]
    [MemberData(nameof(Screens))]
    public void The_sizes_offered_are_those_whose_window_fits_and_the_one_chosen_is_the_biggest_with_two_columns(int roomWide, int roomHigh)
    {
        bool Fits(double size)
        {
            var desk = Desk(size, roomWide, roomHigh);

            return desk.Wide + 24 <= roomWide && desk.High + 60 <= roomHigh;
        }

        double[] fit = [.. Sizes.Where(Fits)];
        fit = fit.Length > 0 ? fit : [Fits(0.875) ? 0.875 : Fits(0.8) ? 0.8 : 1];
        double opens = fit.LastOrDefault(size => Desk(size, roomWide, roomHigh).Columns == 2, fit[^1]);
        string expected = "[" + string.Join(",", fit.Select(each => each.ToString(CultureInfo.InvariantCulture))) + "]";

        Assert.Equal(expected + "|" + opens.ToString(CultureInfo.InvariantCulture), WhatEveryRoomGets.Value[(roomWide, roomHigh)]);
    }

    [Theory]
    [InlineData(1920, 1032, "[1,1.25,1.5]")]
    [InlineData(1920, 1152, "[1,1.25,1.5,2]")]
    [InlineData(1920, 1128, "[1,1.25,1.5]")]
    [InlineData(1280, 680, "[1]")]

    // 1024 by 768 and 1024 by 600, and 1280 by 720 with the taller taskbar
    // of 125%. The second is too low for the menu at any size, so it stays.
    [InlineData(1024, 728, "[0.875]")]
    [InlineData(1024, 560, "[1]")]
    [InlineData(1280, 660, "[0.875]")]
    [InlineData(1536, 824, "[1,1.25]")]
    [InlineData(3840, 2112, "[1,1.25,1.5,2,2.5,3]")]
    [InlineData(2560, 1392, "[1,1.25,1.5,2]")]
    [InlineData(0, 0, "[1]")]
    public void Real_screens_get_what_they_have_room_for(int roomWide, int roomHigh, string sizes)
    {
        // A 1920 by 1080 screen at 100%, the taskbar along the bottom; the
        // test machine's 1920 by 1200, at 100% and at 150%, where the taskbar
        // is taller and a window at twice the size went into it; 1280 by 720
        // and 1536 by 864; a 4K
        // screen, and one of 1440 lines; and nothing at all.
        Assert.Equal(sizes, Ask($"shown(theSizesThatFit({roomWide}, {roomHigh}))"));
    }

    [Fact]
    public void The_frame_allowed_for_is_the_biggest_measured_at_any_scaling()
    {
        // 16 by 39 at 100%, 18 by 47 at 125%, 22 by 56 at 150%.
        Assert.Equal("24 60", Ask("ED_FRAME_WIDE + ' ' + ED_FRAME_HIGH"));
        Assert.Contains("16 by 39 at 100% scaling", Editor, StringComparison.Ordinal);
        Assert.Contains("22 by 56 at 150%", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void The_sizes_that_fit_are_always_the_first_ones_with_none_skipped()
    {
        // Forty screens, from smaller than the menu to bigger than any, asked
        // in one run.
        string[] every = Ask("(function () { var out = [], at; for (at = 0; at < 40; at++) { out.push(shown(theSizesThatFit(700 + at * 60, 500 + at * 40))); } return out.join(';'); }())")
            .Split(';');

        Assert.Equal(40, every.Length);
        // The first is too small even for the smaller one. Those between it and
        // the first with room for the menu as it is get the smaller one, alone.
        Assert.Equal("[1]", every[0]);
        Assert.Contains("[0.875]", every);
        Assert.Equal("[1,1.25,1.5,2,2.5,3]", every[^1]);

        foreach (string said in every.Where(each => each is not "[0.875]" and not "[0.8]"))
        {
            string[] got = said.Trim('[', ']').Split(',');

            Assert.Equal(Sizes.Take(got.Length).Select(each => each.ToString(CultureInfo.InvariantCulture)), got);
        }
    }

    // ------------------------------------------------------------ the pixels

    private static readonly double[] Fars = [0, 0.4, 0.5, 1, 1.25, 2, 9.5, 10, 37.5, 99, 100, 101, 237.75, 380, 759, 760, 1520, -1, -10, -37.5];

    public static TheoryData<double, double> Distances()
    {
        TheoryData<double, double> rows = [];

        foreach (double size in Sizes)
        {
            foreach (double far in Fars)
            {
                rows.Add(far, size);
            }
        }

        return rows;
    }

    // Every distance at every size asked in one run, as the rooms are.
    private static readonly Lazy<Dictionary<(double Far, double Size), string>> WhatEveryDistanceIs = new(() =>
    {
        string Listed(double[] each) => string.Join(",", each.Select(one => one.ToString(CultureInfo.InvariantCulture)));

        string[] said = AskOnce(
            "(function () { var sizes = [" + Listed(Sizes) + "], fars = [" + Listed(Fars) + "], out = [], s, f;"
                + " for (s = 0; s < sizes.length; s++) { for (f = 0; f < fars.length; f++) { out.push(String(onTheMenu(fars[f], sizes[s]))); } }"
                + " return out.join(';'); }())").Split(';');
        Dictionary<(double Far, double Size), string> answers = [];
        int at = 0;

        foreach (double size in Sizes)
        {
            foreach (double far in Fars)
            {
                answers[(far, size)] = said[at++];
            }
        }

        Assert.Equal(said.Length, at);

        return answers;
    });

    [Theory]
    [MemberData(nameof(Distances))]
    public void A_distance_on_the_screen_is_that_divided_by_the_size_on_the_menu_to_the_nearest_pixel(double far, double size)
    {
        // JScript rounds a half up, towards more.
        double expected = Math.Floor(far / size + 0.5);

        Assert.Equal(expected.ToString(CultureInfo.InvariantCulture), WhatEveryDistanceIs.Value[(far, size)]);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("undefined")]
    [InlineData("null")]
    [InlineData("NaN")]
    public void A_size_that_is_no_size_leaves_the_distance_as_it_was(string size)
    {
        Assert.Equal("38", Ask($"onTheMenu(37.6, {size})"));
    }

    [Theory]
    [MemberData(nameof(EverySize))]
    public void The_menu_drawn_bigger_is_read_back_to_its_own_pixels_whole(double size)
    {
        // Every whole pixel of the stage, drawn at the size and read back.
        string said = Ask(string.Create(
            CultureInfo.InvariantCulture,
            $"(function () {{ var wrong = [], at; for (at = 0; at <= 760; at++) {{ if (onTheMenu(at * {size}, {size}) !== at) {{ wrong.push(at); }} }} return 'wrong: ' + wrong.join(','); }}())"));

        Assert.Equal("wrong:", said);
    }

    // ------------------------------------------------------------ the page

    [Fact]
    public void Everything_read_off_the_screen_is_turned_back_into_the_menus_pixels()
    {
        string editor = Editor;

        Assert.Contains(
            "        left: onTheMenu(its.left - stage.left, arranging.size),\n"
            + "        top: onTheMenu(its.top - stage.top, arranging.size),\n"
            + "        width: onTheMenu(its.right - its.left, arranging.size),\n"
            + "        height: onTheMenu(its.bottom - its.top, arranging.size)",
            editor,
            StringComparison.Ordinal);
        Assert.Contains(
            "        x: onTheMenu(at.x - stage.left, arranging.size),\n"
            + "        y: onTheMenu(at.y - stage.top, arranging.size)",
            editor,
            StringComparison.Ordinal);
        Assert.Contains(
            "return onTheMenu(list.getBoundingClientRect().top - holds.getBoundingClientRect().top, arranging.size) + edUnderTheList();",
            editor,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_else_in_the_editor_reads_a_box_or_the_pointer_off_the_screen()
    {
        // A fourth place that did, without turning it back, would be wrong by
        // the size whenever the menu was drawn bigger.
        string[] lines = Editor.Split('\n');
        int[] reading = [.. lines.Select((line, at) => (line, at)).Where(each => GetsABox().IsMatch(each.line)).Select(each => each.at)];

        Assert.Equal(14, reading.Length);

        foreach (int at in reading)
        {
            string line = lines[at];

            Assert.True(
                line.Contains("onTheMenu(", StringComparison.Ordinal)
                || line.Contains("stage = el(\"stage\").getBoundingClientRect();", StringComparison.Ordinal)
                || line.Contains("its = element.getBoundingClientRect();", StringComparison.Ordinal)
                // How far along a slider the pointer is, both of them the screen's.
                || line.Contains("box = held.slider.getBoundingClientRect();", StringComparison.Ordinal)
                // Where a button of the strip or the tools is, neither of them on the menu: the list it opens goes under it, in the screen's pixels.
                // Where the other column is, for one to be pulled to it.
                || line.Contains("at = el(\"edWhichFont\").getElementsByTagName(\"a\")[0].getBoundingClientRect();", StringComparison.Ordinal)
                || line.Contains("other.head.getBoundingClientRect();", StringComparison.Ordinal)
                || line.Contains("other.box.getBoundingClientRect();", StringComparison.Ordinal)
                // What a step of the way round has lit, and it is drawn in the screen's pixels itself.
                || line.Contains("return el(\"stage\").getBoundingClientRect();", StringComparison.Ordinal)
                || line.Contains("return el(\"edAlways\").firstChild.getBoundingClientRect();", StringComparison.Ordinal)
                || line.Contains("head = column.head.getBoundingClientRect();", StringComparison.Ordinal)
                || line.Contains("head : column.box.getBoundingClientRect();", StringComparison.Ordinal)
                // Where a group of the tools is as it is pulled out of its column.
                || line.Contains("box = on.parentNode.getBoundingClientRect();", StringComparison.Ordinal)
                || line.Contains("at = edTheButtonOfTheGames().getBoundingClientRect();", StringComparison.Ordinal),
                $"line {at + 1} reads a box off the screen: {line.Trim()}");
        }

        Assert.Equal(1, lines.Count(line => line.Contains("window.event.clientX", StringComparison.Ordinal)));
        Assert.Equal(1, lines.Count(line => line.Contains("window.event.clientY", StringComparison.Ordinal)));
        Assert.DoesNotContain("offsetX", Editor, StringComparison.Ordinal);
        Assert.DoesNotContain("screenX", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void The_menu_is_drawn_bigger_by_a_transform_from_its_corner_and_not_laid_out_again()
    {
        string place = Between(Editor, "function edPlaceTheDesk(size) {", "\n}\n");

        Assert.Contains("stage.style.msTransformOrigin = \"0 0\";", place, StringComparison.Ordinal);
        Assert.Contains("stage.style.msTransform = size === 1 ? \"\" : \"scale(\" + size + \")\";", place, StringComparison.Ordinal);
        Assert.Contains("arranging.size = size;", place, StringComparison.Ordinal);
        Assert.DoesNotContain("style.zoom", Editor, StringComparison.Ordinal);
        Assert.DoesNotContain("zoom:", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void The_columns_the_strip_and_the_words_are_put_where_that_size_puts_them()
    {
        string place = Between(Editor, "function edPlaceTheDesk(size) {", "\n}\n");

        Assert.Contains("stage.style.left = desk.stageLeft + \"px\";\n    stage.style.top = desk.stageTop + \"px\";", place, StringComparison.Ordinal);
        Assert.Contains("edPutATool(el(\"edAlways\"), 0, 0, desk.wide, ED_STRIP_HIGH * desk.tools, desk.tools);", place, StringComparison.Ordinal);
        Assert.Contains("    edPlaceTheColumns();\n", place, StringComparison.Ordinal);
        Assert.Contains("edPutATool(el(\"edZoom\"), desk.toolsLeft, desk.high - zoom, ED_TOOLS_WIDE * desk.tools, zoom, desk.tools);", Between(Editor, "function edPlaceTheZoom() {", "\n}\n"), StringComparison.Ordinal);
        Assert.Contains("    edPlaceTheZoom();\n", place, StringComparison.Ordinal);
        Assert.Contains("edPutATool(says, desk.stageLeft, desk.saysTop, desk.stageWide, 0, desk.tools);", place, StringComparison.Ordinal);
        Assert.Contains("edDrawTheHandlesAt(howBigAHandleIsDrawn(size));", place, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("50, 60, 420, 300, 1.5", "50px 60px 280px 200px scale(1.5)")]
    [InlineData("50, 60, 280, 200, 1", "50px 60px 280px 200px")]
    [InlineData("50, 60, 350, 0, 1.25", "50px 60px 280px auto scale(1.25)")]
    public void A_column_drawn_bigger_is_laid_out_in_its_own_pixels(string put, string expected)
    {
        Assert.Equal(expected, Ask("(function () { var t = { style: {} }; edPutATool(t, " + put + "); return [t.style.left, t.style.top, t.style.width, t.style.height, t.style.msTransform].join(' '); }())"));
    }

    [Fact]
    public void The_menu_is_told_from_the_desk_it_is_on()
    {
        // The sheet behind the menu has the colour the page had, as it showed
        // through a menu with none of its own.
        Assert.Equal("#0C1316 #23272E", Ask("(function () { var s = { style: {} }, p = { style: {}, currentStyle: { backgroundColor: '#0C1316' } };"
            + " edTellTheDeskFromTheMenu(s, p); return s.style.backgroundColor + ' ' + p.style.backgroundColor; }())"));

        // The page's colour is read before the desk is given its own.
        Assert.Contains("    tools.id = \"edBehind\";\n    document.body.appendChild(tools);\n    edTellTheDeskFromTheMenu(tools, document.body);\n", Editor, StringComparison.Ordinal);

        // And it is where the menu is, as big as it is drawn, and under it.
        Assert.Contains("    edPutATool(el(\"edBehind\"), desk.stageLeft, desk.stageTop, desk.stageWide, desk.stageHigh, 1);\n", Between(Editor, "function edPlaceTheDesk(size) {", "\n}\n"), StringComparison.Ordinal);
        Assert.Contains("#edBehind { position: absolute; z-index: -1; }", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void Another_size_leaves_a_window_that_is_right_where_somebody_moved_it()
    {
        // The window fills the screen at every size, and fitting it again
        // puts it back in the middle.
        string place = Between(Editor, "function edPlaceTheDesk(size) {", "\n}\n");
        int asked = place.IndexOf("if (arranging.asking || !theWindowWasMadeAnotherSize(inside.clientWidth, inside.clientHeight, desk.wide, desk.high)) {\n        return;", StringComparison.Ordinal);

        Assert.True(asked > 0 && asked < place.IndexOf("window.resizeTo(", StringComparison.Ordinal));
    }

    [Fact]
    public void The_window_is_asked_for_the_inside_first_and_then_fitted_as_the_page_fits_it()
    {
        // fitTheWindow adds what the frame takes to the window as it is, so
        // a window not first asked for the inside alone came out the
        // difference between two sizes too big.
        string place = Between(Editor, "function edPlaceTheDesk(size) {", "\n}\n");

        int wide = place.IndexOf("WINDOW_WIDE = desk.wide;", StringComparison.Ordinal);
        int high = place.IndexOf("WINDOW_HIGH = desk.high;", StringComparison.Ordinal);
        int asked = place.IndexOf("window.resizeTo(desk.wide, desk.high);", StringComparison.Ordinal);
        int fitted = place.IndexOf("fitTheWindow(stays);", StringComparison.Ordinal);

        Assert.True(wide >= 0 && high >= 0 && asked > wide && asked > high && fitted > asked);
    }

    [Fact]
    public void Arranging_starts_at_the_biggest_size_there_is_room_for_before_anything_is_drawn()
    {
        string start = Between(Editor, "function startArranging() {", "\n}\n");

        int room = start.IndexOf("edLookWhichSizesFit();", StringComparison.Ordinal);
        int placed = start.IndexOf("edPlaceTheDesk(kept.size || arranging.fits);", StringComparison.Ordinal);
        int worn = start.IndexOf("wearTheDesign();", StringComparison.Ordinal);
        int tools = start.IndexOf("document.body.appendChild(tools);", StringComparison.Ordinal);
        int says = start.IndexOf("document.body.appendChild(says);", StringComparison.Ordinal);

        Assert.True(room >= 0 && placed > room && worn > placed && placed > tools && placed > says);
    }

    [Theory]
    // What was written, at a size that still fits, and the grid.
    [InlineData("'1.25 10', [1, 1.25, 1.5, 2]", "1.25 10")]
    [InlineData("'1 0', [1, 1.25, 1.5, 2]", "1 0")]
    [InlineData("'  2   10 \\r\\n', [1, 1.25, 1.5, 2]", "2 10")]
    // A size this screen has no room for: the biggest that fits, as always.
    [InlineData("'2 10', [1, 1.25]", "0 10")]
    // Nothing kept, or nothing that makes sense.
    [InlineData("'', [1, 2]", "0 0")]
    [InlineData("null, [1, 2]", "0 0")]
    [InlineData("'big small', [1, 2]", "0 0")]
    [InlineData("'1 -10', [1, 2]", "1 0")]
    [InlineData("'1 2.5', [1, 2]", "1 0")]
    [InlineData("'1 500', [1, 2]", "1 0")]
    public void The_size_and_the_grid_kept_come_back_when_they_still_make_sense(string asked, string expected)
    {
        // xniwo, 12 December 2026: the zoom was not remembered. Neither was
        // the grid. Both are kept for this person now, outside the design.
        Assert.Equal(expected, Ask("(function () { var k = theDeskKeptIn(" + asked + "); return k.size + ' ' + k.grid; }())"));
    }

    [Theory]
    // A file every page before squares wrote: points, as they always were.
    [InlineData("'1.5 10'", "points strong")]
    [InlineData("'1.5 10 squares'", "squares strong")]
    [InlineData("'1.5 10 faint'", "points faint")]
    [InlineData("'1.5 10 squares faint'", "squares faint")]
    [InlineData("'1.5 10 faint squares'", "squares faint")]
    [InlineData("'1.5 10 lines bold'", "points strong")]
    public void How_the_grid_was_drawn_comes_back_with_it(string asked, string expected)
    {
        // xniwo, discwright#98, 20 December 2026: a square grid as well, and
        // one that can be made fainter. Kept like the grid itself.
        Assert.Equal(expected, Ask("(function () { var k = theDeskKeptIn(" + asked + ", [1, 1.5]); return k.as + ' ' + (k.faint ? 'faint' : 'strong'); }())"));
    }

    [Fact]
    public void How_the_grid_is_drawn_is_written_only_when_it_is_not_as_it_comes()
    {
        Assert.Equal(
            "1.5 10|1.5 10 squares|1.5 10 faint|1.5 10 squares faint|1 0",
            Ask("theDeskAsWritten(1.5, 10, 'points', false) + '|' + theDeskAsWritten(1.5, 10, 'squares', false) + '|' + theDeskAsWritten(1.5, 10, 'points', true)"
                + " + '|' + theDeskAsWritten(1.5, 10, 'squares', true) + '|' + theDeskAsWritten(1, 0)"));
    }

    [Theory]
    [InlineData("'1.5 10'", "while chosen")]
    [InlineData("'1.5 10 message'", "always")]
    [InlineData("'1 0 squares faint message'", "always")]
    [InlineData("'1.5 10 messages'", "while chosen")]
    public void Whether_the_message_is_kept_showing_comes_back_with_the_grid(string asked, string expected)
    {
        // xniwo, discwright#98, 20 December 2026: the message shown or
        // hidden by choice, "instead of disappearing when you click away".
        Assert.Equal(expected, Ask("(function () { var k = theDeskKeptIn(" + asked + ", [1, 1.5]); return k.message ? 'always' : 'while chosen'; }())"));
    }

    [Fact]
    public void The_message_kept_showing_is_written_only_when_it_is()
    {
        Assert.Equal(
            "1.5 10|1.5 10 message|1 0 squares faint message",
            Ask("theDeskAsWritten(1.5, 10, 'points', false, false) + '|' + theDeskAsWritten(1.5, 10, 'points', false, true)"
                + " + '|' + theDeskAsWritten(1, 0, 'squares', true, true)"));
    }

    [Fact]
    public void The_size_and_the_grid_are_written_as_they_are_read()
    {
        Assert.Equal("1.5 10|1 0|1.5 10", Ask("theDeskAsWritten(1.5, 10) + '|' + theDeskAsWritten(1, 0) + '|' + (function () { var k = theDeskKeptIn(theDeskAsWritten(1.5, 10), [1, 1.5]); return k.size + ' ' + k.grid; }())"));
    }

    [Fact]
    public void The_size_and_the_grid_are_kept_whenever_either_changes_and_read_as_the_page_opens()
    {
        string resize = Between(Editor, "function edResize(size) {", "\n}\n");
        string start = Between(Editor, "function startArranging() {", "\n}\n");
        string keep = Between(Editor, "function edKeepTheDesk() {", "\n}\n");

        Assert.EndsWith("edKeepTheDesk();", resize, StringComparison.Ordinal);
        Assert.Contains("kept = theDeskKeptIn(kept, arranging.sizes);\n    arranging.messageShown = kept.message;", start, StringComparison.Ordinal);
        Assert.Contains("if (kept.grid > 0) {\n        arranging.gridAs = kept.as;\n        arranging.gridFaint = kept.faint;\n        edGrid(kept.grid);\n    }", start, StringComparison.Ordinal);
        Assert.True(start.IndexOf("kept = theDeskKeptIn(kept, arranging.sizes)", StringComparison.Ordinal) > start.IndexOf("arranging.sizes = theSizesThatFit(", StringComparison.Ordinal));

        // In DiscWright's own folder for this person, never in the design.
        Assert.Contains("ExpandEnvironmentStrings(\"%LOCALAPPDATA%\") + \"\\\\DiscWright\\\\Arranging.txt\"", Editor, StringComparison.Ordinal);
        Assert.Contains("words = theDeskAsWritten(arranging.preview ? arranging.preview.size : arranging.size, arranging.grid, arranging.gridAs, arranging.gridFaint, arranging.messageShown, arranging.columnsAt, arranging.menuMoved, arranging.windowMade, arranging.columnsFolded, arranging.helped) + thePanelsInWords(arranging.panels);\n        file = files.CreateTextFile(where, true);\n        file.Write(words);\n", keep, StringComparison.Ordinal);
    }

    // ------------------------------------------------ where the page was

    [Theory]
    // A note an hour old at most, on this screen: there.
    [InlineData("'300 120 1000000', 1000500", "300 120")]
    [InlineData("' 0 0 1000000\\r\\n', 1000000", "0 0")]
    [InlineData("'300 120 1000000', 4600000", "300 120")]
    // Older than an hour, or from a clock ahead of this one.
    [InlineData("'300 120 1000000', 4600001", "none")]
    [InlineData("'300 120 1000001', 1000000", "none")]
    // Off this screen, or with too little of it left on to take hold of.
    [InlineData("'-40 120 1000000', 1000500", "none")]
    [InlineData("'300 -8 1000000', 1000500", "none")]
    [InlineData("'1720 120 1000000', 1000500", "1720 120")]
    [InlineData("'1721 120 1000000', 1000500", "none")]
    [InlineData("'300 1100 1000000', 1000500", "300 1100")]
    [InlineData("'300 1101 1000000', 1000500", "none")]
    // On another screen, which DiscWright has seen is there. Any other word is not its.
    [InlineData("'-1802 285 1000000 seen', 1000500", "-1802 285")]
    [InlineData("'2038 71 1000000 seen', 1000500", "2038 71")]
    [InlineData("'300 -900 1000000 seen', 1000500", "300 -900")]
    [InlineData("'-1802 285 1000000', 1000500", "none")]
    [InlineData("'-1802 285 1000000 Seen', 1000500", "none")]
    [InlineData("'-1802 285 1000000 seen seen', 1000500", "none")]
    [InlineData("'-1802 285 1000000 seen', 4600001", "none")]
    // Not a note.
    [InlineData("'', 1000500", "none")]
    [InlineData("null, 1000500", "none")]
    [InlineData("'300 120', 1000500", "none")]
    [InlineData("'300 120 1000000 7', 1000500", "none")]
    [InlineData("'30.5 120 1000000', 1000500", "none")]
    [InlineData("'left top now', 1000500", "none")]
    public void A_page_goes_where_the_note_says_only_when_the_note_makes_sense(string asked, string expected)
    {
        // 13 December 2026: a page DiscWright wrote again opened in the
        // middle of the screen, whatever corner the one before it was in.
        Assert.Equal(
            expected,
            Ask("(function () { var to = whereThePageGoes(" + asked + ", 1920, 1200); return to ? to.left + ' ' + to.top : 'none'; }())"));
    }

    [Fact]
    public void Where_a_page_is_is_written_as_it_is_read()
    {
        Assert.Equal("301 120 1000000", Ask("whereThePageIsAsWritten(300.6, 119.5, 1000000)"));
        Assert.Equal(
            "412 233",
            Ask("(function () { var to = whereThePageGoes(whereThePageIsAsWritten(412, 233, 5000), 6000, 1920, 1200); return to.left + ' ' + to.top; }())"));
    }

    [Theory]
    // The frame put the inside 8 right and 31 down of where it was asked for.
    [InlineData("{ left: 300, top: 120 }, { left: 308, top: 151 }", "292 89")]
    // A window with no frame comes out where it was asked for.
    [InlineData("{ left: 300, top: 120 }, { left: 300, top: 120 }", "300 120")]
    public void A_window_with_a_frame_is_moved_again_by_as_much_as_the_frame_put_it_out(string asked, string expected)
    {
        Assert.Equal(expected, Ask("(function () { var to = whereToMoveAWindowWithAFrame(" + asked + "); return to.left + ' ' + to.top; }())"));
    }

    [Fact]
    public void A_page_that_asks_says_where_it_is_and_the_next_page_goes_there_once()
    {
        string ask = Between(Editor, "function edAskDiscWright(what, says) {", "\n}\n");
        string start = Between(Editor, "function startArranging() {", "\n}\n");
        string keep = Between(Editor, "function edKeepWhereThePageIs() {", "\n}\n");
        string go = Between(Editor, "function edGoWhereThePageWas() {", "\n}\n");

        // Only once DiscWright has been asked, and before it is brought forward.
        Assert.Contains("edKeepWhereThePageIs();\n    edBringDiscWrightForward();", ask, StringComparison.Ordinal);
        Assert.True(ask.IndexOf("edKeepWhereThePageIs();", StringComparison.Ordinal) > ask.IndexOf("return false;", StringComparison.Ordinal));
        Assert.Contains("file.Write(whereThePageIsAsWritten(window.screenLeft, window.screenTop, new Date().getTime()));", keep, StringComparison.Ordinal);

        // Last, after the desk is placed, which puts the window in the middle.
        Assert.EndsWith("edGoWhereThePageWas();", start, StringComparison.Ordinal);

        // Thrown away before it is acted on, so it places one page.
        Assert.True(go.IndexOf("files.DeleteFile(where);", StringComparison.Ordinal) < go.IndexOf("window.moveTo(", StringComparison.Ordinal));
        Assert.Contains("to = whereThePageGoes(text, new Date().getTime(), screen.availWidth, screen.availHeight);", go, StringComparison.Ordinal);
        Assert.Contains("again = whereToMoveAWindowWithAFrame(to, { left: window.screenLeft, top: window.screenTop });", go, StringComparison.Ordinal);

        // Beside the note of the size, in DiscWright's own folder for this person.
        Assert.Contains("desk.replace(/Arranging\\.txt$/, \"ArrangingAt.txt\")", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void Another_size_chosen_draws_the_part_chosen_again_where_it_now_is()
    {
        string resize = Between(Editor, "function edResize(size) {", "\n}\n");

        Assert.Contains("edPlaceTheDesk(size);", resize, StringComparison.Ordinal);
        Assert.Contains("edChoose(arranging.part);", resize, StringComparison.Ordinal);
        Assert.Contains("edDrawTheOutside();", resize, StringComparison.Ordinal);
        Assert.True(resize.IndexOf("edPlaceTheDesk(size);", StringComparison.Ordinal) < resize.IndexOf("edChoose(arranging.part);", StringComparison.Ordinal));
    }

    [Fact]
    public void The_size_is_kept_with_the_arranging_and_begins_as_the_menu_is()
    {
        string state = Between(Editor, "var arranging = {", "};");

        Assert.Contains("size: 1,", state, StringComparison.Ordinal);
        Assert.Contains("sizes: [1]", state, StringComparison.Ordinal);
    }

    [Fact]
    public void The_sizes_are_looked_up_when_the_page_opens_and_when_the_screen_changes_and_not_each_time_the_tools_are_drawn()
    {
        // And when somebody made the window another size.
        Assert.Equal(4, Editor.Split("edLookWhichSizesFit()").Length - 1);
        Assert.DoesNotContain("screen.", Between(Editor, "function edTheZoom() {", "\n}\n"), StringComparison.Ordinal);
        Assert.Equal(
            "1,1.25,1.5 fits 1.5",
            Ask("(function () { screen = { availWidth: 1920, availHeight: 1032 }; edLookWhichSizesFit(); return arranging.sizes.join(',') + ' fits ' + arranging.fits; }())"));
    }

    [Fact]
    public void The_disc_is_drawn_at_the_screens_size_never_at_the_size_it_was_arranged_at()
    {
        foreach (string file in new[] { "menu.js", "design.js", "menu.hta.template" })
        {
            string text = File.ReadAllText(TheMenusFiles.AsBuilt(file));

            // On a disc a picture somebody turned is turned, the background too
            // while it is arranged, the lines across
            // the pictures are drawn small again by as much, and the page is
            // drawn at the size the screen has room for (see
            // TheMenuDrawnForTheScreen): never at the size it was arranged at.
            Assert.Equal(
                file == "design.js" ? "picture.style.msTransform = howAPictureIsTurned(DESIGN.pictures[at]);|lines.firstChild.style.msTransformOrigin = \"0 0\";|drawn.msTransform = size === 1 ? \"\" : \"scale(\" + 1 / size + \")\";"
                : file == "menu.hta.template" ? "stage.style.msTransformOrigin = \"0 0\";|stage.style.msTransform = DRAWN_AT === 1 ? \"\" : \"scale(\" + DRAWN_AT + \")\";|own.msTransform = own.transform = \"rotate(\" + at.turned + \"deg)\";"
                : string.Empty,
                string.Join("|", text.Split('\n').Where(line => line.Contains("msTransform", StringComparison.Ordinal)).Select(line => line.Trim())));
            Assert.Equal(file == "menu.js" ? 0 : 1, text.Split("scale(").Length - 1);
            Assert.DoesNotContain("arranging.size", text, StringComparison.Ordinal);
            Assert.DoesNotContain("theDeskAt", text, StringComparison.Ordinal);
        }

        // And nothing of it is written down with the design. The heading's
        // own size is the heading's, not the page's, and is the one size a
        // design keeps.
        Assert.DoesNotContain(
            "size",
            Between(Editor, "function theDesignWritten(design) {", "\n}\n").Replace("headingSize", string.Empty, StringComparison.Ordinal),
            StringComparison.OrdinalIgnoreCase);
    }

    // ---------------------------------------------------------------- helpers

    [GeneratedRegex(@"getBoundingClientRect\(\)")]
    private static partial Regex GetsABox();

    private static string Between(string text, string from, string to)
    {
        int start = text.IndexOf(from, StringComparison.Ordinal);

        Assert.True(start >= 0, $"No `{from}`.");

        int end = text.IndexOf(to, start + from.Length, StringComparison.Ordinal);

        Assert.True(end >= 0, $"No `{to}` after `{from}`.");

        return text[start..end];
    }

    // An answer from a folder of its own, for what is asked once for every
    // case of a theory.
    [Theory]
    // On a screen of 1920 by 1152 the desk is 1896 by 1092. Windows left it
    // 1277 by 774 inside, as on the test machine: put back at 150%.
    [InlineData(1277, 774, 1920, 1152, "1.5")]
    // The screen became too small for 150%: the biggest that fits.
    [InlineData(1277, 774, 1366, 728, "1")]
    // As it was asked for: nothing done.
    [InlineData(1896, 1092, 1920, 1152, "not placed")]
    // The window as it was and the screen bigger or smaller round it: the
    // window fills the screen it is on now.
    [InlineData(1896, 1092, 2560, 1392, "1.5")]
    [InlineData(1896, 1092, 1366, 728, "1")]
    // Minimised, with nothing inside: left until it is back.
    [InlineData(0, 0, 1366, 728, "not placed")]
    public void The_arranging_page_puts_its_desk_back_when_windows_changes_its_window(int insideWide, int insideHigh, int screenWide, int screenHigh, string placed)
    {
        Assert.Equal(
            placed,
            Ask("(function () { var said = 'not placed'; document = { documentElement: { clientWidth: " + insideWide + ", clientHeight: " + insideHigh + " } };"
                + " screen = { availWidth: 1920, availHeight: 1152 }; arranging.size = 1.5; arranging.desk = theDeskAt(1.5, 1920, 1152); arranging.room = edTheRoom();"
                + " screen = { availWidth: " + screenWide + ", availHeight: " + screenHigh + " };"
                + " edPlaceTheDesk = function (s) { said = String(s); }; edDrawChosen = function () {}; edDrawTools = function () {};"
                + " edKeepTheDeskFillingItsWindow(); return said; }())"));
    }

    [Theory]
    // Windows' scaling changed, or another screen, while another screen is
    // looked at: that is drawn again in the room there is now, and what is
    // gone back to is a size that fits it.
    [InlineData(2560, 1392, "placed at 1.5, drawn again, back to 1.5")]
    [InlineData(1366, 728, "placed at 1, drawn again, back to 1")]
    public void Another_screen_looked_at_is_drawn_again_when_the_room_changes(int screenWide, int screenHigh, string expected)
    {
        Assert.Equal(
            expected,
            Ask("(function () { var said = ''; document = { documentElement: { clientWidth: 1896, clientHeight: 1092 } };"
                + " screen = { availWidth: 1920, availHeight: 1152 }; arranging.size = 0.88; arranging.desk = theDeskAt(1.5, 1920, 1152); arranging.room = edTheRoom();"
                + " arranging.preview = { size: 1.5, part: '', screen: 1, scaling: 1 }; screen = { availWidth: " + screenWide + ", availHeight: " + screenHigh + " };"
                + " edPlaceTheDesk = function (s) { said += 'placed at ' + s; }; edDrawThePreview = function () { said += ', drawn again'; }; edDrawChosen = edDrawTools = function () { said += ', ARRANGED'; };"
                + " edKeepTheDeskFillingItsWindow(); return said + ', back to ' + arranging.preview.size; }())"));
    }

    [Fact]
    public void The_arranging_page_looks_once_a_second()
    {
        Assert.Contains(
            "    edPlaceTheDesk(kept.size || arranging.fits);\n    window.onresize = edTheWindowWasResized;\n    window.setInterval(edKeepTheDeskFillingItsWindow, 1000);\n    edLookWhetherTheDiscMovedOn();\n",
            Editor,
            StringComparison.Ordinal);
    }

    private static string AskOnce(string expression)
    {
        using TheMenuDrawnBigger once = new();

        return once.Ask(expression);
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n"
                + "    function shown(o) { var k, out = []; if (o === null) { return \"null\"; } if (typeof o !== \"object\") { return String(o); }\n"
                + "      if (o instanceof Array) { for (k = 0; k < o.length; k++) { out.push(shown(o[k])); } return \"[\" + out.join(\",\") + \"]\"; }\n"
                + "      for (k in o) { out.push(k + \":\" + shown(o[k])); } return \"{\" + out.join(\",\") + \"}\"; }\n"
                + "    WScript.Echo(" + expression + ");\n  </script>\n</job>\n",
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
