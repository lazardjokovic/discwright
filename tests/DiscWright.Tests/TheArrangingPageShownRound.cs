using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// The four steps that show the arranging page to somebody new, asked of the
/// page's own script.
/// </summary>
public sealed class TheArrangingPageShownRound : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dwround").FullName;

    public TheArrangingPageShownRound()
    {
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
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    // A column on each side, the strip along the top, the menu in the middle,
    // and a window that is all menu.
    [Theory]
    [InlineData("1600, top: 85, right: 1900, bottom: 1130", 340, 160, 1900, 1130, "1246 528")]
    [InlineData("0, top: 85, right: 280, bottom: 1130", 340, 160, 1900, 1130, "294 528")]
    [InlineData("10, top: 10, right: 330, bottom: 40", 340, 160, 1100, 700, "344 12")]
    [InlineData("0, top: 0, right: 1080, bottom: 40", 340, 160, 1100, 700, "370 54")]
    [InlineData("0, top: 600, right: 1080, bottom: 690", 340, 160, 1100, 700, "370 426")]
    [InlineData("100, top: 50, right: 1000, bottom: 660", 340, 160, 1100, 700, "380 270")]
    public void A_step_stands_beside_what_it_is_about(string lit, int wide, int high, int windowWide, int windowHigh, string at) =>
        Assert.Equal(at, Ask($"(function () {{ var s = whereAStepStands({{ left: {lit} }}, {wide}, {high}, {windowWide}, {windowHigh}); return s.left + ' ' + s.top; }}())"));

    // Every window from a small one to 4K, with what is lit anywhere in it.
    [Fact]
    public void No_step_is_ever_out_of_the_window_nor_on_what_it_is_about_where_there_is_room()
    {
        Assert.Equal(
            "0 out, 0 on it",
            Ask("(function () { var out = 0, on = 0, w, h, l, t, s, at; for (w = 700; w <= 3840; w += 314) { for (h = 500; h <= 2160; h += 166) { for (l = 0; l < w - 100; l += 97) { for (t = 0; t < h - 60; t += 83) {"
                + " at = { left: l, top: t, right: Math.min(w, l + 280), bottom: Math.min(h, t + 200) }; s = whereAStepStands(at, 340, 160, w, h);"
                + " if (s.left < 0 || s.top < 0 || s.left + 340 > w || s.top + 160 > h) { out++; }"
                + " if (s.left < at.right && s.left + 340 > at.left && s.top < at.bottom && s.top + 160 > at.top && (l >= 354 || w - at.right >= 354)) { on++; } } } } } return out + ' out, ' + on + ' on it'; }())"));
    }

    [Theory]
    [InlineData("100, top: 50, right: 300, bottom: 200")]
    [InlineData("-4, top: -4, right: 300, bottom: 900")]
    [InlineData("0, top: 0, right: 800, bottom: 600")]
    public void What_is_dark_and_what_is_lit_are_the_whole_window_and_never_over_each_other(string lit) =>
        Assert.Equal(
            "480000",
            Ask($"(function () {{ var at = {{ left: {lit} }}, all = theDarkRound(at, 800, 600), sum = 0, i; for (i = 0; i < 4; i++) {{ if (all[i].wide < 0 || all[i].high < 0) {{ return 'less than nothing'; }} sum += all[i].wide * all[i].high; }}"
                + " return sum + (Math.min(800, at.right) - Math.max(0, at.left)) * (Math.min(600, at.bottom) - Math.max(0, at.top)); }())"));

    [Fact]
    public void It_goes_on_and_back_and_is_over_after_the_last_and_leaves_nothing()
    {
        Assert.Equal(
            "1 of 4, 2 of 4, 1 of 4, 1 of 4, 4 of 4, gone 0, timers 0",
            Ask("(function () { var out = []; function say() { out.push(arranging.round ? /<span>([^<]*)</.exec(el('edRound').innerHTML)[1] : 'gone ' + there()); }"
                + " edShowMeRound(); say(); edAKeyOnTheWayRound(13); say(); edAKeyOnTheWayRound(37); say(); edAKeyOnTheWayRound(37); say(); edAKeyOnTheWayRound(39); edAKeyOnTheWayRound(39); edAKeyOnTheWayRound(13); say(); edAKeyOnTheWayRound(13); say();"
                + " return out.join(', ') + ', timers ' + timers; }())"));
    }

    [Fact]
    public void No_other_key_does_anything_and_none_is_taken_once_it_is_over() =>
        Assert.Equal(
            "true true 0 | true gone | false",
            Ask("(function () { edShowMeRound(); edShowMeRound(); var a = edAKeyOnTheWayRound(46) + ' ' + edAKeyOnTheWayRound(90) + ' ' + arranging.round.at; var b = edAKeyOnTheWayRound(27) + ' ' + (arranging.round ? 'there' : 'gone'); return a + ' | ' + b + ' | ' + edAKeyOnTheWayRound(46); }())"));

    [Fact]
    public void With_one_column_it_turns_to_the_one_a_step_is_about_and_back_at_the_end() =>
        Assert.Equal(
            "parts part parts parts parts",
            Ask("(function () { var out = []; arranging.desk.columns = 1; arranging.tab = 'parts'; edShowMeRound(); out.push(arranging.tab); edGoRoundTo(1); out.push(arranging.tab); edGoRoundTo(2); out.push(arranging.tab); edGoRoundTo(3); out.push(arranging.tab); edGoRoundTo(1); edShutTheWayRound(); out.push(arranging.tab); return out.join(' '); }())"));

    // "Preview on..." is lit in the last step, and takes the columns away.
    [Fact]
    public void Another_screen_looked_at_ends_it() =>
        Assert.Equal("gone 0 0", Ask("(function () { edShowMeRound(); edGoRoundTo(3); arranging.preview = { part: '' }; edPlaceTheStep(); return (arranging.round ? 'there ' : 'gone ') + there() + ' ' + timers; }())"));

    [Fact]
    public void A_box_and_a_list_that_a_step_has_lit_keep_their_own_keys() =>
        Assert.Equal(
            "true | list 27 false | 1 | false gone",
            Ask("(function () { var out = [], list = 0; edShowMeRound(); edGoRoundTo(1); edKeyOnTheFonts = function (key) { list = key; };"
                + " function press(key, tag) { window.event = { keyCode: key, srcElement: { tagName: tag } }; return edKey(); }"
                + " out.push(press(39, 'INPUT')); arranging.fonting = 0; var said = press(27, 'A'); out.push('list ' + list + ' ' + said); arranging.fonting = null; out.push(arranging.round.at); out.push(press(27, 'A') + (arranging.round ? ' there' : ' gone')); return out.join(' | '); }())"));

    [Fact]
    public void It_is_offered_only_among_what_the_question_mark_brings()
    {
        Assert.StartsWith("<div class=\"edNote edOfRound\">", Ask("edTheOfferOfTheWayRound()"), StringComparison.Ordinal);
        Assert.DoesNotContain("edNow", Ask("edTheOfferOfTheWayRound()"), StringComparison.Ordinal);
    }

    private const string APage = """
        var things = {}, timers = 0;
        window = { setInterval: function () { timers++; return 1; }, clearInterval: function () { timers--; } };
        function thing(id) {
            var it = { id: id, style: {}, offsetHeight: 160, innerHTML: "" };
            it.firstChild = it;
            it.getBoundingClientRect = function () { return { left: 10, top: 10, right: 300, bottom: 400 }; };
            return it;
        }
        document = { getElementById: function (id) { return things[id] || null; }, createElement: function () { return thing(""); },
            body: { appendChild: function (one) { things[one.id] = one; }, removeChild: function (one) { delete things[one.id]; } } };
        things = { stage: thing("stage"), edAlways: thing("edAlways"), edParts: thing("edParts"), edPartsHead: thing("edPartsHead"), edTools: thing("edTools"), edToolsHead: thing("edToolsHead") };
        function there() { return (things.edRound ? 1 : 0) + (things.edDark0 ? 1 : 0) + (things.edDark3 ? 1 : 0); }
        arranging.desk = { columns: 2, wide: 1900, high: 1130, tools: 1 };
        edDrawTools = function () {};
        """;

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n    " + APage + "\n    WScript.Echo(String(" + expression + "));\n  </script>\n</job>\n",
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
