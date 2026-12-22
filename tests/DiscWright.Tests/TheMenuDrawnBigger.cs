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
    private static readonly double[] Sizes = [1, 1.25, 1.5, 2];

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
    public void Four_sizes_the_menu_as_it_is_first()
    {
        Assert.Equal("[1,1.25,1.5,2]", Ask("shown(ED_SIZES)"));
    }

    [Fact]
    public void At_the_size_it_always_was_the_window_is_the_one_it_always_had()
    {
        // 1080 by 600 is what the page asks for while arranging, and where the
        // tools and the words under the menu always were.
        Assert.Equal(
            "{size:1,stageWide:760,stageHigh:480,toolsLeft:800,saysTop:512,wide:1080,high:600}",
            Ask("shown(theDeskAt(1))"));

        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Contains("var WINDOW_WIDE = ARRANGING ? 1080 : Math.round(760 * DRAWN_AT);", page, StringComparison.Ordinal);
        Assert.Contains("var WINDOW_HIGH = ARRANGING ? 600 : Math.round(480 * DRAWN_AT);", page, StringComparison.Ordinal);
        // The tools under the strip that holds Undo, Redo and Try it, which
        // together are as tall as the tools always were.
        Assert.Contains("#edAlways { position: absolute; left: 800px; top: 0; width: 280px; height: 44px;", Editor, StringComparison.Ordinal);
        Assert.Contains("#edTools { position: absolute; left: 800px; top: 44px; width: 280px; height: 556px;", Editor, StringComparison.Ordinal);
        Assert.Equal("44", Ask("String(TOOLS_ALWAYS_HIGH)"));
        Assert.Contains("#edSays { position: absolute; left: 20px; top: 512px; width: 760px;", Editor, StringComparison.Ordinal);
    }

    public static TheoryData<double> EverySize() => [.. Sizes];

    [Theory]
    [MemberData(nameof(EverySize))]
    public void At_every_size_the_menu_is_that_much_bigger_and_the_tools_and_words_make_room(double size)
    {
        int stageWide = (int)Math.Floor(760 * size + 0.5), stageHigh = (int)Math.Floor(480 * size + 0.5);
        string expected = string.Create(
            CultureInfo.InvariantCulture,
            $"{{size:{size},stageWide:{stageWide},stageHigh:{stageHigh},toolsLeft:{20 + stageWide + 20},saysTop:{20 + stageHigh + 12},wide:{20 + stageWide + 20 + 280},high:{20 + stageHigh + 12 + 88}}}");

        Assert.Equal(expected, Ask(string.Create(CultureInfo.InvariantCulture, $"shown(theDeskAt({size}))")));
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
    public void The_sizes_offered_are_those_whose_window_fits_with_its_frame_and_the_one_chosen_is_the_biggest(int roomWide, int roomHigh)
    {
        List<double> fit = [1];

        foreach (double size in Sizes.Skip(1))
        {
            int stageWide = (int)Math.Floor(760 * size + 0.5), stageHigh = (int)Math.Floor(480 * size + 0.5);

            if (20 + stageWide + 20 + 280 + 24 <= roomWide && 20 + stageHigh + 12 + 88 + 60 <= roomHigh)
            {
                fit.Add(size);
            }
        }

        string expected = "[" + string.Join(",", fit.Select(each => each.ToString(CultureInfo.InvariantCulture))) + "]";

        Assert.Equal(expected + "|" + fit[^1].ToString(CultureInfo.InvariantCulture), WhatEveryRoomGets.Value[(roomWide, roomHigh)]);
    }

    [Theory]
    [InlineData(1920, 1032, "[1,1.25,1.5]")]
    [InlineData(1920, 1152, "[1,1.25,1.5,2]")]
    [InlineData(1920, 1128, "[1,1.25,1.5]")]
    [InlineData(1280, 680, "[1]")]
    [InlineData(1536, 824, "[1,1.25]")]
    [InlineData(3840, 2112, "[1,1.25,1.5,2]")]
    [InlineData(0, 0, "[1]")]
    public void Real_screens_get_what_they_have_room_for(int roomWide, int roomHigh, string sizes)
    {
        // A 1920 by 1080 screen at 100%, the taskbar along the bottom; the
        // test machine's 1920 by 1200, at 100% and at 150%, where the taskbar
        // is taller and a window at twice the size went into it; 1280 by 720
        // and 1536 by 864, a 1920 by 1080 screen at 150% and 125%; a 4K
        // screen; and nothing at all.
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
        Assert.Equal("[1]", every[0]);
        Assert.Equal("[1,1.25,1.5,2]", every[^1]);

        foreach (string said in every)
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
            "        x: onTheMenu(window.event.clientX - stage.left, arranging.size),\n"
            + "        y: onTheMenu(window.event.clientY - stage.top, arranging.size)",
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

        Assert.Equal(4, reading.Length);

        foreach (int at in reading)
        {
            string line = lines[at];

            Assert.True(
                line.Contains("onTheMenu(", StringComparison.Ordinal)
                || line.Contains("stage = el(\"stage\").getBoundingClientRect();", StringComparison.Ordinal)
                || line.Contains("its = element.getBoundingClientRect();", StringComparison.Ordinal),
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
    public void The_tools_and_the_words_are_moved_to_where_that_size_puts_them()
    {
        string place = Between(Editor, "function edPlaceTheDesk(size) {", "\n}\n");

        Assert.Contains("tools.style.left = desk.toolsLeft + \"px\";", place, StringComparison.Ordinal);
        Assert.Contains("tools.style.height = (desk.high - TOOLS_ALWAYS_HIGH) + \"px\";", place, StringComparison.Ordinal);
        Assert.Contains("el(\"edAlways\").style.left = desk.toolsLeft + \"px\";", place, StringComparison.Ordinal);
        Assert.Contains("says.style.top = desk.saysTop + \"px\";", place, StringComparison.Ordinal);
        Assert.Contains("says.style.width = desk.stageWide + \"px\";", place, StringComparison.Ordinal);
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
        int fitted = place.IndexOf("fitTheWindow();", StringComparison.Ordinal);

        Assert.True(wide >= 0 && high >= 0 && asked > wide && asked > high && fitted > asked);
    }

    [Fact]
    public void Arranging_starts_at_the_biggest_size_there_is_room_for_before_anything_is_drawn()
    {
        string start = Between(Editor, "function startArranging() {", "\n}\n");

        int room = start.IndexOf("arranging.sizes = theSizesThatFit(screen.availWidth, screen.availHeight);", StringComparison.Ordinal);
        int placed = start.IndexOf("edPlaceTheDesk(kept.size || theSizeToArrangeAt(screen.availWidth, screen.availHeight));", StringComparison.Ordinal);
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
        Assert.Contains("kept = theDeskKeptIn(edReadTheDeskKept(), arranging.sizes);\n    arranging.messageShown = kept.message;", start, StringComparison.Ordinal);
        Assert.Contains("if (kept.grid > 0) {\n        arranging.gridAs = kept.as;\n        arranging.gridFaint = kept.faint;\n        edGrid(kept.grid);\n    }", start, StringComparison.Ordinal);
        Assert.True(start.IndexOf("kept = theDeskKeptIn(", StringComparison.Ordinal) > start.IndexOf("arranging.sizes = theSizesThatFit(", StringComparison.Ordinal));

        // In DiscWright's own folder for this person, never in the design.
        Assert.Contains("ExpandEnvironmentStrings(\"%LOCALAPPDATA%\") + \"\\\\DiscWright\\\\Arranging.txt\"", Editor, StringComparison.Ordinal);
        Assert.Contains("file.Write(theDeskAsWritten(arranging.size, arranging.grid, arranging.gridAs, arranging.gridFaint, arranging.messageShown));", keep, StringComparison.Ordinal);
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
        string ask = Between(Editor, "function edAskDiscWright(what) {", "\n}\n");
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
    public void The_tools_offer_the_sizes_only_when_there_is_more_than_one()
    {
        string tools = Between(Editor, "function edDrawTools() {", "    html += \"<h3>Its parts</h3>\";");

        Assert.Contains("sizes = arranging.sizes;", tools, StringComparison.Ordinal);
        Assert.Contains("if (sizes.length > 1) {", tools, StringComparison.Ordinal);
        Assert.Contains("html += \"<div class=\\\"edRow edSizes\\\"><label>Drawn at</label>\";", tools, StringComparison.Ordinal);
        Assert.Contains(
            "html += edB(aSizeInWords(sizes[at]), \"edResize(\" + sizes[at] + \")\", sizes[at] === arranging.size);",
            tools,
            StringComparison.Ordinal);

        // Not asked of the screen each time the tools are drawn: a page with
        // no screen draws them too, under the tests.
        Assert.DoesNotContain("screen.", tools, StringComparison.Ordinal);
    }

    [Fact]
    public void The_four_buttons_fit_on_one_line_of_the_tools()
    {
        Assert.Contains(".edSizes label { width: 52px; } .edSizes .edB { padding: 2px 6px; margin-right: 3px; }", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void The_disc_is_drawn_at_the_screens_size_never_at_the_size_it_was_arranged_at()
    {
        foreach (string file in new[] { "menu.js", "design.js", "menu.hta.template" })
        {
            string text = File.ReadAllText(TheMenusFiles.AsBuilt(file));

            // On a disc a picture somebody turned is turned, and the page is
            // drawn at the size the screen has room for (see
            // TheMenuDrawnForTheScreen): never at the size it was arranged at.
            Assert.Equal(
                file == "design.js" ? "picture.style.msTransform = howAPictureIsTurned(DESIGN.pictures[at]);"
                : file == "menu.hta.template" ? "stage.style.msTransformOrigin = \"0 0\";|stage.style.msTransform = DRAWN_AT === 1 ? \"\" : \"scale(\" + DRAWN_AT + \")\";"
                : string.Empty,
                string.Join("|", text.Split('\n').Where(line => line.Contains("msTransform", StringComparison.Ordinal)).Select(line => line.Trim())));
            Assert.Equal(file == "menu.hta.template" ? 1 : 0, text.Split("scale(").Length - 1);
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
    // At 150% on a screen of 1920 by 1152 the desk is 1460 by 840. Windows
    // left it 1277 by 774 inside, as on the test machine: put back at 150%.
    [InlineData(1277, 774, 1920, 1152, "1.5")]
    // The screen became too small for 150%: the biggest that fits.
    [InlineData(1277, 774, 1366, 728, "1")]
    // As it was asked for: nothing done.
    [InlineData(1460, 840, 1920, 1152, "not placed")]
    public void The_arranging_page_puts_its_desk_back_when_windows_changes_its_window(int insideWide, int insideHigh, int screenWide, int screenHigh, string placed)
    {
        Assert.Equal(
            placed,
            Ask("(function () { var said = 'not placed'; document = { documentElement: { clientWidth: " + insideWide + ", clientHeight: " + insideHigh + " } };"
                + " screen = { availWidth: " + screenWide + ", availHeight: " + screenHigh + " }; arranging.size = 1.5;"
                + " edPlaceTheDesk = function (s) { said = String(s); }; edDrawChosen = function () {}; edDrawTools = function () {};"
                + " edKeepTheDeskFillingItsWindow(); return said; }())"));
    }

    [Fact]
    public void The_arranging_page_looks_once_a_second()
    {
        Assert.Contains(
            "    edPlaceTheDesk(kept.size || theSizeToArrangeAt(screen.availWidth, screen.availHeight));\n    window.setInterval(edKeepTheDeskFillingItsWindow, 1000);\n",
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
