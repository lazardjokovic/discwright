using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// A name too long for its button runs along it on the button the pointer or
/// the keys are on. The owner, 9 December 2026: "if game name is to long
/// maybe it should start moving on hover".
/// </summary>
/// <remarks>
/// The rules and the runner are in menu.js and run here under cscript,
/// against buttons that stand in for the page's: their names are seven
/// pixels a letter, and the clock and the timers are the test's own, so a
/// run can be stepped through to the pixel. Where the page hands the runner
/// its buttons is held by the template's text. That a real name runs in the
/// real menu under the real pointer, and goes back when the pointer leaves,
/// was driven on the test machine.
/// </remarks>
public sealed class ANameTooLongForItsButton : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwrun_" + Guid.NewGuid().ToString("N")[..8]);

    public ANameTooLongForItsButton()
    {
        Directory.CreateDirectory(_folder);
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));
        File.WriteAllText(Path.Combine(_folder, "stand.js"), StandIns, new UTF8Encoding(false));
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

    // A button 196 wide with a border of 1, and its words beginning 14 in:
    // boxed, a name shows 180 pixels, 25 letters and five, at seven pixels a
    // letter. Not boxed it is inline, and an inline span in the real page
    // has no width of its own to give, which is what the ruler says of it
    // here. Each name's style says how it was left: the button's dots, then
    // the box, its width, what it cuts, where it sits and how far it ran.
    private const string StandIns = """
        var clock = 0, timers = [], stopped = [];
        function every(does, ms) { timers.push({ does: does, ms: ms }); return timers.length; }
        function stopEvery(timer) { stopped.push(timer); }
        function now() { return clock; }
        function aName(id, text, attrs) {
            var w = { id: id, innerText: text, style: { display: "", width: "", overflow: "", verticalAlign: "", textIndent: "" }, attrs: attrs || {} };
            w.getAttribute = function (n) { return w.attrs.hasOwnProperty(n) ? w.attrs[n] : null; };
            w.setAttribute = function (n, v) { w.attrs[n] = String(v); };
            w.removeAttribute = function (n) { delete w.attrs[n]; };
            return w;
        }
        function aButton(words) {
            var b = { offsetWidth: 196, style: { textOverflow: "" }, words: words };
            b.getElementsByTagName = function (tag) { return tag === "span" && b.words ? [b.words] : []; };
            return b;
        }
        var measured = 0, measuredAs = [];
        function measure(w) {
            measured++;
            measuredAs.push(w.style.display + " " + w.style.width + " " + w.style.overflow);
            return w.style.display === "inline-block" && w.style.width === "100%" && w.style.overflow === "hidden"
                ? { wide: w.innerText.length * 7, room: 180 }
                : { wide: 0, room: 0 };
        }
        function aRunner() { return aNameRunner(every, stopEvery, now, measure); }
        function styles(b) {
            var s = b.words.style;
            return "[" + b.style.textOverflow + "|" + s.display + "|" + s.width + "|" + s.overflow + "|" + s.verticalAlign + "|" + s.textIndent + "]";
        }
        """;

    private const string Boxed = "|inline-block|100%|hidden|top|";

    private const string AsItWas = "[|||||]";

    private const string Long = "Lanternhold and the Winter of Seven Bells";

    // 41 letters, 287 pixels from 115: 107 past 295, and ten more after.
    private const int LongRuns = 117;

    // ------------------------------------------------------------ the pace

    [Fact]
    public void A_name_rests_a_moment_runs_at_a_reading_pace_rests_at_its_end_and_is_moved_on_smoothly()
    {
        Assert.Equal(
            "900 1500 40 40 10",
            Ask("A_NAME_RESTS_FIRST + ' ' + A_NAME_RESTS_AT_ITS_END + ' ' + A_NAME_RUNS_PIXELS_A_SECOND + ' ' + A_NAME_IS_MOVED_EVERY + ' ' + A_NAME_ENDS_CLEAR_BY"));
    }

    public static TheoryData<int, int> Moments()
    {
        TheoryData<int, int> rows = [];
        HashSet<(int, int)> already = [];

        foreach (int far in new[] { 1, 3, 13, 40, 117, 400 })
        {
            double running = far / 40.0 * 1000;
            double round = 900 + running + 1500;

            foreach (double ms in new[] { 0, 1, 899, 900, 901, 925, 1000, 1500, 900 + running - 1, 900 + running, 900 + running + 1, round - 1, round, round + 1, round + 900, round + 1000, 3 * round + 950 })
            {
                // Each moment once. A name one pixel long runs for 25 ms, so
                // the end of its run is the 925 already here, and a row given
                // twice is run once and counted twice.
                if (already.Add(((int)ms, far)))
                {
                    rows.Add((int)ms, far);
                }
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(Moments))]
    public void How_far_a_name_has_run_at_every_moment_of_a_round(int ms, int far)
    {
        // The same arithmetic, said plainly.
        double running = far / 40.0 * 1000;
        double round = 900 + running + 1500;
        double at = ms % round;
        double expected = at < 900 ? 0 : at < 900 + running ? Math.Floor((at - 900) / 1000 * 40 + 0.5) : far;

        Assert.Equal(expected.ToString(CultureInfo.InvariantCulture), Ask($"howFarANameHasRun({ms}, {far})"));
    }

    [Theory]
    [InlineData("0", "117")]
    [InlineData("-5", "117")]
    [InlineData("undefined", "117")]
    [InlineData("1000", "0")]
    [InlineData("1000", "-3")]
    [InlineData("1000", "undefined")]
    [InlineData("1000", "NaN")]
    public void Before_it_starts_or_with_nowhere_to_run_a_name_is_where_it_was(string ms, string far)
    {
        Assert.Equal("0", Ask($"howFarANameHasRun({ms}, {far})"));
    }

    [Fact]
    public void A_name_never_runs_backwards_within_a_round_nor_past_its_end()
    {
        string said = Ask(
            "(function () { var wrong = [], at, was = 0, is; for (at = 0; at < 5325; at += 7) { is = howFarANameHasRun(at, 117);"
            + " if (is < was || is > 117 || is < 0) { wrong.push(at + ':' + is); } was = is; } return 'wrong: ' + wrong.join(','); }())");

        Assert.Equal("wrong:", said);
    }

    // ------------------------------------------------------------ how far

    // The real button's: 194 inside, the words 14 in, and a name 256 wide.
    [Theory]
    [InlineData(194, 194, "0")]
    [InlineData(195, 194, "0")]
    [InlineData(196, 194, "0")]
    [InlineData(197, 194, "13")]
    [InlineData(196.5, 194, "13")]
    [InlineData(196.01, 194, "13")]
    [InlineData(270, 194, "86")]
    [InlineData(301, 194, "117")]
    [InlineData(100, 194, "0")]
    [InlineData(0, 194, "0")]
    [InlineData(900, 760, "150")]
    [InlineData(270, 206, "74")]
    public void A_name_runs_only_when_more_than_two_pixels_of_it_are_hidden_and_then_ten_past_its_end(double wide, double room, string far)
    {
        Assert.Equal(far, Ask(string.Create(CultureInfo.InvariantCulture, $"howFarANameMustRun({wide}, {room})")));
    }

    [Theory]
    [InlineData("undefined", "194")]
    [InlineData("270", "undefined")]
    [InlineData("NaN", "194")]
    [InlineData("0", "0")]
    public void Nothing_measured_is_a_name_that_does_not_run(string wide, string room)
    {
        Assert.Equal("0", Ask($"howFarANameMustRun({wide}, {room})"));
    }

    [Fact]
    public void Every_length_of_name_on_the_button_runs_exactly_when_it_does_not_fit()
    {
        // From one letter to eighty, seven pixels each, 14 in on a button
        // that shows 194.
        string said = Ask(
            "(function () { var out = [], n; for (n = 1; n <= 80; n++) { out.push(howFarANameMustRun(14 + n * 7, 194)); } return out.join(','); }())");

        IEnumerable<int> expected = Enumerable.Range(1, 80).Select(n => 14 + n * 7 - 194 > 2 ? 14 + n * 7 - 194 + 10 : 0);

        Assert.Equal(string.Join(",", expected), said);
    }

    // ------------------------------------------------------------ which words

    [Theory]
    [InlineData("gameRow0", true)]
    [InlineData("gameRow7", true)]
    [InlineData("gameRow12", true)]
    [InlineData("addOn0", true)]
    [InlineData("addOn31", true)]
    [InlineData("theUpdate", true)]
    [InlineData("gameRow", false)]
    [InlineData("addOn", false)]
    [InlineData("gameRowX", false)]
    [InlineData("xgameRow1", false)]
    [InlineData("gameRow1 ", false)]
    [InlineData("theUpdates", false)]
    [InlineData("doIt", false)]
    [InlineData("back", false)]
    [InlineData("exitBtn", false)]
    [InlineData("discName", false)]
    [InlineData("", false)]
    public void Only_a_games_name_an_add_ons_and_the_patches_may_run(string id, bool runs)
    {
        Assert.Equal(runs ? "true" : "false", Ask($"isANameThatMayRun('{id}')"));
        Assert.Equal("false", Ask("isANameThatMayRun(null) || isANameThatMayRun(undefined)"));
    }

    [Theory]
    [InlineData("'Story Pack 1'", "null", "null", "Story Pack 1")]
    [InlineData("'Emberfall Remastered...'", "'Emberfall Remastered...'", "'Emberfall Remastered Soundtrack 2.0.0.9 (31045)'", "Emberfall Remastered Soundtrack 2.0.0.9 (31045)")]
    [InlineData("'Installing\\u2026'", "'Emberfall Remastered...'", "'Emberfall Remastered Soundtrack 2.0.0.9 (31045)'", "Installing\\u2026")]
    [InlineData("'Emberfall Remastered...'", "null", "'Emberfall Remastered Soundtrack 2.0.0.9 (31045)'", "Emberfall Remastered...")]
    [InlineData("'Emberfall Remastered...'", "'Emberfall Remastered...'", "''", "Emberfall Remastered...")]
    public void The_whole_name_runs_only_while_the_button_still_shows_what_it_was_cut_to(string shows, string cut, string whole, string says)
    {
        Assert.Equal(says, Ask($"whatARunningNameSays({shows}, {cut}, {whole})"));
    }

    [Fact]
    public void A_name_cut_to_fit_remembers_its_whole_and_its_cut_and_one_shown_whole_remembers_neither()
    {
        Assert.Equal(
            "{Emberfall Remastered Soundtrack 2.0.0.9 (31045)|Emberfall Remastered...} {null|null} {null|null} {null|null} {null|null}",
            Ask("""
                (function () {
                    function said(w) { return '{' + w.getAttribute('data-whole') + '|' + w.getAttribute('data-cut') + '}'; }
                    var out = [], w = aName('addOn0', 'Emberfall Remastered...');
                    rememberTheWholeName(w, 'Emberfall Remastered Soundtrack 2.0.0.9 (31045)'); out.push(said(w));
                    w.innerText = 'Story Pack 1'; rememberTheWholeName(w, 'Story Pack 1'); out.push(said(w));
                    w = aName('addOn0', 'Installing\u2026', { 'data-whole': 'x', 'data-cut': 'y' }); rememberTheWholeName(w, null); out.push(said(w));
                    w = aName('addOn0', 'Story Pack 1', { 'data-whole': 'x', 'data-cut': 'y' }); rememberTheWholeName(w, ''); out.push(said(w));
                    w = aName('addOn0', 'Story Pack 1'); rememberTheWholeName(w, undefined); out.push(said(w));
                    rememberTheWholeName(null, 'anything');
                    return out.join(' ');
                }())
                """));
    }

    // ------------------------------------------------------------ the runner

    [Fact]
    public void A_long_name_starts_still_runs_to_its_end_rests_there_and_goes_round_again()
    {
        string said = Ask($$"""
            (function () {
                var b = aButton(aName('gameRow1', '{{Long}}')), run = aRunner(), out = [];
                run.start(b);
                out.push(timers.length + ' every ' + timers[0].ms + ' ' + styles(b));
                clock = 500; run.moveOn(); out.push(b.words.style.textIndent);
                clock = 900 + 1000; run.moveOn(); out.push(b.words.style.textIndent);
                clock = 900 + 2925; run.moveOn(); out.push(b.words.style.textIndent);
                clock = 900 + 2925 + 1499; run.moveOn(); out.push(b.words.style.textIndent);
                clock = 5325 + 100; run.moveOn(); out.push(b.words.style.textIndent);
                timers[0].does(); out.push(b.words.style.textIndent + ' ' + (run.running() === b));
                return out.join(' ; ');
            }())
            """);

        Assert.Equal($"1 every 40 [{Boxed}] ; 0px ; -40px ; -{LongRuns}px ; -{LongRuns}px ; 0px ; 0px true", said);
    }

    [Fact]
    public void A_name_is_measured_in_its_box_and_runs_there_leaving_its_button_as_it_was()
    {
        // In the button, a span says it is only as wide as what shows. In a
        // box of its own, as wide as the button's inside and cutting what it
        // does not show, it says all of it, and it runs inside that box:
        // its start goes out of sight where every name starts.
        string said = Ask($$"""
            (function () {
                var b = aButton(aName('gameRow1', '{{Long}}')), run = aRunner();
                run.start(b); clock = 2000; run.moveOn();
                return measuredAs.join(',') + ' ' + styles(b) + ' ' + (run.running() === b);
            }())
            """);

        Assert.Equal($"inline-block 100% hidden [{Boxed}-44px] true", said);
    }

    [Fact]
    public void Stopped_everything_is_put_back_and_the_timer_stopped()
    {
        string said = Ask($$"""
            (function () {
                var b = aButton(aName('gameRow1', '{{Long}}')), run = aRunner();
                run.start(b); clock = 2000; run.moveOn();
                var during = styles(b);
                run.stop();
                return during + ' ' + styles(b) + ' ' + stopped.join(',') + ' ' + run.running() + ' ' + b.words.innerText;
            }())
            """);

        Assert.Equal($"[{Boxed}-44px] {AsItWas} 1 null {Long}", said);
    }

    [Theory]
    [InlineData("Emberfall")]
    [InlineData("Harbour Tales")]
    [InlineData("Twenty five letters right")]
    [InlineData("Twenty six letters exactly")]
    public void A_name_that_fits_never_moves_and_nothing_is_set_going(string name)
    {
        string said = Ask($$"""
            (function () {
                var b = aButton(aName('gameRow0', '{{name}}')), run = aRunner();
                run.start(b);
                return timers.length + ' ' + styles(b) + ' ' + run.running() + ' ' + b.words.innerText;
            }())
            """);

        Assert.Equal($"0 {AsItWas} null {name}", said);
    }

    [Fact]
    public void An_add_on_cut_to_fit_runs_whole_and_is_cut_again_when_it_stops()
    {
        const string Whole = "Emberfall Remastered Soundtrack 2.0.0.9 (31045)";

        string said = Ask($$"""
            (function () {
                var w = aName('addOn1', 'Emberfall Remastered...'), b = aButton(w), run = aRunner(), out = [];
                rememberTheWholeName(w, '{{Whole}}');
                run.start(b); out.push(w.innerText + ' ' + styles(b) + ' ' + timers.length);
                run.stop(); out.push(w.innerText + ' ' + styles(b));
                return out.join(' ; ');
            }())
            """);

        Assert.Equal($"{Whole} [{Boxed}] 1 ; Emberfall Remastered... {AsItWas}", said);
    }

    [Fact]
    public void An_add_on_whose_whole_name_would_fit_after_all_is_put_straight_back()
    {
        string said = Ask("""
            (function () {
                var w = aName('addOn0', 'Story Pack...', { 'data-whole': 'Story Pack 12', 'data-cut': 'Story Pack...' }), b = aButton(w), run = aRunner();
                run.start(b);
                return w.innerText + ' ' + timers.length + ' ' + styles(b) + ' ' + run.running();
            }())
            """);

        Assert.Equal($"Story Pack... 0 {AsItWas} null", said);
    }

    [Fact]
    public void Words_written_over_a_running_name_stop_it_and_are_left_as_written()
    {
        // The screen drawn again while a name ran: what it wrote is kept.
        string said = Ask("""
            (function () {
                var w = aName('addOn1', 'Emberfall Remastered...', { 'data-whole': 'Emberfall Remastered Soundtrack 2.0.0.9 (31045)', 'data-cut': 'Emberfall Remastered...' });
                var b = aButton(w), run = aRunner();
                run.start(b); clock = 2000; run.moveOn();
                w.innerText = 'Installing\u2026';
                clock = 2040; run.moveOn();
                return w.innerText + ' ' + styles(b) + ' ' + run.running() + ' ' + stopped.join(',');
            }())
            """);

        Assert.Equal($"Installing\\u2026 {AsItWas} null 1", said);
    }

    [Fact]
    public void A_button_gone_from_the_screen_stops_its_name()
    {
        string said = Ask($$"""
            (function () {
                var b = aButton(aName('gameRow2', '{{Long}}')), run = aRunner();
                run.start(b); clock = 2000; run.moveOn();
                b.offsetWidth = 0;
                clock = 2040; run.moveOn();
                return styles(b) + ' ' + run.running() + ' ' + stopped.join(',');
            }())
            """);

        Assert.Equal($"{AsItWas} null 1", said);
    }

    [Fact]
    public void A_button_not_on_the_screen_is_not_started()
    {
        string said = Ask($$"""
            (function () {
                var b = aButton(aName('gameRow2', '{{Long}}')), run = aRunner();
                b.offsetWidth = 0;
                run.start(b);
                return timers.length + ' ' + styles(b) + ' ' + run.running();
            }())
            """);

        Assert.Equal($"0 {AsItWas} null", said);
    }

    [Fact]
    public void Started_again_on_the_same_button_it_goes_on_and_is_not_begun_twice()
    {
        string said = Ask($$"""
            (function () {
                var b = aButton(aName('gameRow1', '{{Long}}')), run = aRunner();
                run.start(b); clock = 2000; run.start(b); run.moveOn();
                return timers.length + ' ' + stopped.length + ' ' + b.words.style.textIndent;
            }())
            """);

        Assert.Equal("1 0 -44px", said);
    }

    [Fact]
    public void A_name_that_fits_is_measured_once_while_the_pointer_stays_on_its_button()
    {
        string said = Ask("""
            (function () {
                var b = aButton(aName('gameRow0', 'Emberfall')), c = aButton(aName('gameRow2', 'Tidewake')), run = aRunner(), out = [];
                run.start(b); run.start(b); run.start(b); out.push(measured);
                run.start(c); run.start(c); out.push(measured);
                run.start(b); out.push(measured);
                run.stop(); run.start(b); out.push(measured);
                b.words.innerText = 'Emberfall Gold'; run.start(b); out.push(measured);
                return out.join(' ') + ' ' + timers.length;
            }())
            """);

        Assert.Equal("1 2 3 4 5 0", said);
    }

    [Fact]
    public void An_add_on_whose_whole_would_fit_is_not_written_in_and_out_at_every_pixel()
    {
        string said = Ask("""
            (function () {
                var w = aName('addOn0', 'Story Pack...', { 'data-whole': 'Story Pack 12', 'data-cut': 'Story Pack...' }), b = aButton(w), run = aRunner(), i;
                for (i = 0; i < 50; i++) { run.start(b); }
                return measured + ' ' + w.innerText;
            }())
            """);

        Assert.Equal("1 Story Pack...", said);
    }

    [Fact]
    public void A_long_name_is_measured_once_and_runs_on_while_the_pointer_moves_on_its_button()
    {
        string said = Ask($$"""
            (function () {
                var b = aButton(aName('gameRow1', '{{Long}}')), run = aRunner(), i;
                run.start(b);
                for (i = 0; i < 50; i++) { clock += 40; run.start(b); run.moveOn(); }
                return measured + ' ' + timers.length + ' ' + b.words.style.textIndent;
            }())
            """);

        // 2000 milliseconds in: 1100 of running at 40 a second.
        Assert.Equal("1 1 -44px", said);
    }

    [Fact]
    public void Started_on_another_button_the_first_is_put_back_before_the_second_runs()
    {
        string said = Ask($$"""
            (function () {
                var a = aButton(aName('gameRow1', '{{Long}}')), b = aButton(aName('gameRow3', 'Harbour Tales: The Complete Anniversary Edition')), run = aRunner();
                run.start(a); clock = 2000; run.moveOn();
                run.start(b); clock = 4000; run.moveOn();
                return styles(a) + ' ' + styles(b) + ' ' + timers.length + ' ' + stopped.join(',') + ' ' + (run.running() === b);
            }())
            """);

        // The second began at 2000 and has run 1.1 seconds of 40 a second.
        Assert.Equal($"{AsItWas} [{Boxed}-44px] 2 1 true", said);
    }

    [Fact]
    public void Started_on_a_name_that_fits_the_one_running_still_goes_back()
    {
        string said = Ask($$"""
            (function () {
                var a = aButton(aName('gameRow1', '{{Long}}')), b = aButton(aName('gameRow0', 'Emberfall')), run = aRunner();
                run.start(a); clock = 2000; run.moveOn();
                run.start(b);
                return styles(a) + ' ' + run.running() + ' ' + stopped.join(',');
            }())
            """);

        Assert.Equal($"{AsItWas} null 1", said);
    }

    [Theory]
    [InlineData("aButton(aName('doIt', 'Copy and play disc 1 of 2 from this set of discs'))")]
    [InlineData("aButton(aName('discName', 'Lanternhold and the Winter of Seven Bells'))")]
    [InlineData("aButton(null)")]
    [InlineData("null")]
    [InlineData("{}")]
    public void Nothing_but_a_name_is_run(string button)
    {
        string said = Ask($$"""
            (function () {
                var run = aRunner();
                run.start({{button}});
                return timers.length + ' ' + run.running();
            }())
            """);

        Assert.Equal("0 null", said);
    }

    [Fact]
    public void Stopped_with_nothing_running_nothing_happens_and_moved_on_after_stopping_nothing_moves()
    {
        string said = Ask($$"""
            (function () {
                var b = aButton(aName('gameRow1', '{{Long}}')), run = aRunner();
                run.stop();
                run.start(b); run.stop(); run.stop();
                clock = 2000; timers[0].does(); run.moveOn();
                return stopped.join(',') + ' ' + styles(b);
            }())
            """);

        Assert.Equal($"1 {AsItWas}", said);
    }

    [Fact]
    public void Two_runners_do_not_share_what_they_run()
    {
        string said = Ask($$"""
            (function () {
                var a = aButton(aName('gameRow1', '{{Long}}')), b = aButton(aName('gameRow3', '{{Long}}')), one = aRunner(), two = aRunner();
                one.start(a); two.start(b); one.stop();
                return styles(a) + ' ' + styles(b) + ' ' + (two.running() === b);
            }())
            """);

        Assert.Equal($"{AsItWas} [{Boxed}] true", said);
    }

    // ------------------------------------------------------------ the page

    private static string Page => File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

    [Fact]
    public void The_page_runs_names_by_the_windows_own_timer_and_clock()
    {
        Assert.Contains(
            "var aNameRuns = aNameRunner(\n"
            + "    function (does, ms) { return window.setInterval(does, ms); },\n"
            + "    function (timer) { window.clearInterval(timer); },\n"
            + "    function () { return new Date().getTime(); },\n"
            + "    function (words) { return { wide: howWideThePageSays(words), room: words.clientWidth }; });",
            Page,
            StringComparison.Ordinal);
    }

    [Fact]
    public void A_name_runs_on_the_button_somebody_went_to_and_on_no_other()
    {
        string keys = Between(Page, "function theKeysGoTo(button, heard) {", "\n}\n");

        int stops = keys.IndexOf("aNameRuns.stop();", StringComparison.Ordinal);
        int moved = keys.IndexOf("keys.at = button;", StringComparison.Ordinal);
        int starts = keys.IndexOf("aNameRuns.start(button);", StringComparison.Ordinal);

        Assert.Contains("if (button !== keys.at || !heard) {\n        aNameRuns.stop();\n    }", keys, StringComparison.Ordinal);
        Assert.Contains("if (heard && button) {\n        aNameRuns.start(button);\n    }", keys, StringComparison.Ordinal);
        Assert.True(stops >= 0 && moved > stops && starts > moved);
    }

    [Fact]
    public void The_pointer_off_every_button_puts_the_name_back_and_leaves_the_keys_where_they_were()
    {
        string over = Between(Page, "function theMouseIsOver(element) {", "\n}\n");

        Assert.Contains(
            "if (!element || !element.tagName) {\n        aNameRuns.stop();\n        return;\n    }",
            over,
            StringComparison.Ordinal);
        Assert.DoesNotContain("theKeysGoTo(null", over, StringComparison.Ordinal);
    }

    [Fact]
    public void The_pointer_rings_the_button_it_is_on_and_takes_the_ring_off_when_it_leaves()
    {
        // Said first, before the keys follow and before the pointer is found
        // to be off every button, so leaving is told as well as arriving.
        string over = Between(Page, "function theMouseIsOver(element) {", "\n}\n");
        int told = over.IndexOf("thePointerIsOn(element && element.tagName ? element : null);", StringComparison.Ordinal);

        Assert.True(told >= 0, "The pointer's place is not told.");
        Assert.True(told < over.IndexOf("if (!element || !element.tagName) {", StringComparison.Ordinal));

        // Which one is menu.js's to say; the page only draws it.
        string on = Between(Page, "function thePointerIsOn(button) {", "\n}\n");

        Assert.Contains("var ringed = whichButtonIsRinged(keys.shown, keys.at, button);", on, StringComparison.Ordinal);
        Assert.Contains("if (keys.at && keys.at !== ringed) {\n        keys.at.removeAttribute(\"data-keys\");\n    }", on, StringComparison.Ordinal);
        Assert.Contains("if (ringed) {\n        ringed.setAttribute(\"data-keys\", \"here\");\n    }", on, StringComparison.Ordinal);
    }

    [Fact]
    public void Back_on_the_button_the_keys_never_left_its_name_runs_again()
    {
        // Seen on the test machine: on a long name, off onto the page and
        // back onto the same button, and the name stayed still, because the
        // keys had never moved and so nothing went anywhere.
        string over = Between(Page, "function theMouseIsOver(element) {", "\n}\n");

        Assert.Contains(
            "if (element !== keys.at) {\n        theKeysGoTo(element, true);\n    } else {\n        aNameRuns.start(element);\n    }",
            over,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Every_name_cut_to_fit_on_a_games_screen_remembers_its_whole()
    {
        string addOns = Between(Page, "function showAddOnsOf(game) {", "\n}\n");

        Assert.Contains(
            "rememberTheWholeName(document.getElementById(\"theUpdate\"), whatTheUpdateButtonSays(game.addOns || []));",
            addOns,
            StringComparison.Ordinal);
        Assert.Contains(
            "rememberTheWholeName(\n            document.getElementById(\"addOn\" + i),\n"
            + "            addOnRunning !== null && addOnRunning.game === game && addOnRunning.which === i ? null : says[i]);",
            addOns,
            StringComparison.Ordinal);

        // Each after its words are written, which is what it remembers.
        Assert.True(
            addOns.IndexOf("document.getElementById(\"theUpdate\").innerText =", StringComparison.Ordinal)
            < addOns.IndexOf("rememberTheWholeName(document.getElementById(\"theUpdate\")", StringComparison.Ordinal));
        Assert.True(
            addOns.IndexOf("document.getElementById(\"addOn\" + i).innerText =", StringComparison.Ordinal)
            < addOns.IndexOf("rememberTheWholeName(\n            document.getElementById(\"addOn\" + i)", StringComparison.Ordinal));
    }

    [Fact]
    public void A_game_on_the_list_is_written_whole_so_its_whole_is_what_runs()
    {
        // The button's dots cut it, not the words: there is nothing to remember.
        Assert.Contains("row.innerText = aGamesNameAsWritten(DISC.look, whatARowSays(listed[j], DISC.games));", Page, StringComparison.Ordinal);
        Assert.DoesNotContain("rememberTheWholeName(document.getElementById(\"gameRow\"", Page, StringComparison.Ordinal);
        Assert.DoesNotContain("rememberTheWholeName(row", Page, StringComparison.Ordinal);
        Assert.Contains("+ '); return false;\"><span id=\"gameRow' + listed[i].game + '\"></span></a>';", Page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_buttons_still_cut_with_their_dots_when_nothing_runs()
    {
        Assert.Contains("white-space: nowrap; text-overflow: ellipsis;", Page, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- helpers

    private static string Between(string text, string from, string to)
    {
        int start = text.IndexOf(from, StringComparison.Ordinal);

        Assert.True(start >= 0, $"No `{from}`.");

        int end = text.IndexOf(to, start + from.Length, StringComparison.Ordinal);

        Assert.True(end >= 0, $"No `{to}` after `{from}`.");

        return text[start..end];
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"stand.js\" />\n"
                + "  <script language=\"JScript\">\n    WScript.Echo(String(" + expression + ").replace(/[\\u0080-\\uffff]/g, function (c) { return '\\\\u' + ('000' + c.charCodeAt(0).toString(16)).slice(-4); }));\n  </script>\n</job>\n",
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
