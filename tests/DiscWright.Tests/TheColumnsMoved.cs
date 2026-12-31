using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// The two columns of tools beside the menu being arranged: at the edges of
/// the window until one is dragged by its title, then where it was put.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 25 December 2026: "being able to float the columns
/// completely and move them wherever you want within the editor, as being
/// able to have them closer to the image would help to avoid having to look
/// so far left and right".
/// </remarks>
public sealed class TheColumnsMoved : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwcolumns_" + Guid.NewGuid().ToString("N")[..8]);

    public TheColumnsMoved()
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

    // Screens as Windows gives them to a page, less the taskbar, from the
    // smallest laptop to a 4K one at 100% scaling.
    private const string Screens = "[[1280, 672], [1366, 720], [1920, 1032], [2048, 1104], [2560, 1392], [3440, 1392], [3840, 2112]]";

    // Every desk there is: each of those screens at every size it has room for.
    private const string EveryDesk =
        "function eachDesk(does) { var r = " + Screens + ", at, sizes, of; for (at = 0; at < r.length; at++) { sizes = theSizesThatFit(r[at][0], r[at][1]); for (of = 0; of < sizes.length; of++) { does(theDeskAt(sizes[of], r[at][0], r[at][1]), r[at].join('x') + ' at ' + sizes[of]); } } }"
        + " function wide(d) { return ED_TOOLS_WIDE * d.tools; }";

    // ------------------------------------------------- the rules

    [Fact]
    public void One_that_was_never_moved_is_at_its_own_edge_as_tall_as_there_is_room_for()
    {
        Assert.Equal(
            "all",
            Ask("(function () { var wrong = [], many = 0; eachDesk(function (d, name) { var p = whereAColumnIs('parts', null, d, 40), t = whereAColumnIs('tools', null, d, 40); many++;"
                + " if (p.left !== 0 || p.top !== d.toolsTop || p.high !== d.high - d.toolsTop || p.moved) { wrong.push(name + ' parts'); }"
                + " if (t.left !== d.wide - wide(d) || t.top !== d.toolsTop || t.high !== d.high - d.toolsTop - 40 || t.moved) { wrong.push(name + ' tools'); } });"
                + " return wrong.length || many < 15 ? many + ': ' + wrong.join(', ') : 'all'; }())", EveryDesk));
    }

    // Dropped on every point of a net over and past the window, on every desk.
    [Theory]
    [InlineData("parts")]
    [InlineData("tools")]
    public void Wherever_it_is_dropped_it_is_there_or_at_the_edge_it_was_near_and_all_of_it_can_be_reached(string which)
    {
        Assert.Equal(
            "all",
            Ask("(function () { var wrong = [], many = 0; eachDesk(function (d, name) { var x, y, place, is, near = 14 * d.tools + 0.5, home = '" + which + "' === 'parts' ? 0 : d.wide - wide(d), inX, inY;"
                + " for (x = -200; x <= d.wide + 200; x += 37) { for (y = -100; y <= d.high + 100; y += 41) { many++; place = whereAColumnGoes('" + which + "', x, y, d); is = whereAColumnIs('" + which + "', place, d, 40);"
                + " inX = Math.max(0, Math.min(x, d.wide - wide(d))); inY = Math.max(d.toolsTop, Math.min(y, d.high - 150 * d.tools - (is.left + wide(d) > d.toolsLeft ? 40 : 0)));"
                + " if (Math.abs(is.left - inX) > near || Math.abs(is.top - inY) > near) { wrong.push(name + ' ' + x + ',' + y + ' went to ' + is.left + ',' + is.top); }"
                + " if (is.left < 0 || is.left + wide(d) > d.wide + 0.01 || is.top < d.toolsTop || is.high < 149 * d.tools || is.top + is.high > d.high - (is.left + wide(d) > d.toolsLeft ? 40 : 0) + 0.01) { wrong.push(name + ' ' + x + ',' + y + ' out of the window'); }"
                + " if ((place === null) !== (Math.abs(inX - home) <= near - 0.5 && inY - d.toolsTop <= near - 0.5)) { wrong.push(name + ' ' + x + ',' + y + (place ? ' not home' : ' home')); }"
                + " if (place && !place.beside && (place.left !== Math.round(place.left) || place.top !== Math.round(place.top))) { wrong.push('half a pixel'); } } } });"
                + " return wrong.length || many < 20000 ? many + ': ' + wrong.slice(0, 5).join(' | ') : 'all'; }())", EveryDesk));
    }

    [Fact]
    public void One_up_against_the_menu_is_there_at_every_size_and_never_on_it()
    {
        Assert.Equal(
            "all",
            Ask("(function () { var wrong = [], many = 0; eachDesk(function (d, name) { var side, is, place, off = 14, on; for (side in { left: 1, right: 1 }) {"
                + " is = whereAColumnIs('tools', { beside: side, left: 0, top: 500 }, d, 40); on = side === 'left' ? d.stageLeft - off - wide(d) : d.stageLeft + d.stageWide + off;"
                + " if (d.columns === 2 || side === 'right') { many++; if (is.left !== on || is.left < 0 || is.left + wide(d) > d.wide) { wrong.push(name + ' ' + side + ' at ' + is.left); }"
                + " place = whereAColumnGoes('tools', on + 9 * d.tools, d.stageTop - 9 * d.tools, d);"
                + " if (place && (place.beside !== side || place.top !== Math.round(d.stageTop) && place.top !== Math.round(d.toolsTop))) { wrong.push(name + ' let go near the ' + side + ' is ' + place.beside + place.left + ',' + place.top); } }"
                + " else if (is.left < 0) { wrong.push(name + ' off the window'); } } });"
                + " return wrong.length || many < 25 ? many + ': ' + wrong.slice(0, 5).join(' | ') : 'all'; }())", EveryDesk));
    }

    // The other column standing in the middle of the biggest desk, 300 tall.
    private const string BesideAnother =
        EveryDesk + " function dropped(which, dx, dy) { var d = theDeskAt(1, 3840, 2112), w = wide(d), o = { left: 1500, top: 700, high: 300 }, p = whereAColumnGoes(which, o.left + dx * w, o.top + dy, d, o); return p.beside + (p.left - o.left) / w + ',' + (p.top - o.top); }";

    [Theory]
    // Beside it, either side, level with its top; over it in one line; under it.
    [InlineData("-1.01, 9", "-1,0")]
    [InlineData("0.99, -9", "1,0")]
    [InlineData("0.02, 291", "0,300")]
    // Not near: where it was let go.
    [InlineData("0.5, 100", "0.5,100")]
    // Its foot pulls only what is under it.
    [InlineData("1, 291", "1,291")]
    public void One_near_the_other_goes_up_against_it(string dropped, string goes)
    {
        Assert.Equal(goes + " " + goes, Ask($"dropped('parts', {dropped}) + ' ' + dropped('tools', {dropped})", BesideAnother));
    }

    [Fact]
    public void One_near_the_far_edge_is_at_it_in_a_window_of_any_size()
    {
        Assert.Equal(
            "all",
            Ask("(function () { var wrong = [], one = theDeskAt(1, 1920, 1032), parts = whereAColumnGoes('parts', one.toolsLeft - 9, 300, one), tools = whereAColumnGoes('tools', 9, 300, one);"
                + " eachDesk(function (d, name) { if (whereAColumnIs('parts', parts, d, 40).left !== d.toolsLeft) { wrong.push(name + ' parts'); } if (whereAColumnIs('tools', tools, d, 40).left !== 0) { wrong.push(name + ' tools'); } });"
                + " return thePlaceIn('parts=' + parts.left + ',300', 'parts').left === parts.left && !wrong.length ? 'all' : wrong.join(', ') || 'not kept'; }())", EveryDesk));
    }

    // ------------------------------------------------- kept for next time

    [Theory]
    [InlineData("null, null", "1.5 10")]
    [InlineData("{ beside: 'left', left: 0, top: 108 }, null", "1.5 10 parts=left,108")]
    [InlineData("{ beside: '', left: 300, top: 44 }, { beside: 'right', left: 0, top: 60 }", "1.5 10 parts=300,44 tools=right,60")]
    [InlineData("null, { beside: '', left: 0, top: 0 }", "1.5 10 tools=0,0")]
    public void Where_they_were_put_is_kept_with_the_grid_and_read_back(string places, string written)
    {
        Assert.Equal(
            written + " | the same",
            Ask("(function () { var both = [" + places + "], text = theDeskAsWritten(1.5, 10, 'points', false, false, { parts: both[0], tools: both[1] }), back = theDeskKeptIn(text, [1, 1.5]).columnsAt;"
                + " function said(p) { return p ? p.beside + '/' + p.left + '/' + p.top : 'home'; }"
                + " return text + ' | ' + (said(back.parts) === said(both[0]) && said(back.tools) === said(both[1]) ? 'the same' : 'NOT ' + said(back.parts) + ' ' + said(back.tools)); }())"));
    }

    [Theory]
    [InlineData("1.5 10")]
    [InlineData("1.5 10 squares message")]
    [InlineData("1.5 10 parts=")]
    [InlineData("1.5 10 parts=middle,20")]
    [InlineData("1.5 10 parts=-5,20 tools=5,-20")]
    [InlineData("1.5 10 parts=1234567,20 tools=1.5,2")]
    [InlineData("1.5 10 aparts=20,20 tools=20,20px")]
    public void Anything_else_in_the_file_is_a_column_at_its_edge(string text)
    {
        Assert.Equal("home home 1.5 10", Ask("(function () { var k = theDeskKeptIn('" + text + "', [1, 1.5]); return (k.columnsAt.parts ? 'MOVED' : 'home') + ' ' + (k.columnsAt.tools ? 'MOVED' : 'home') + ' ' + k.size + ' ' + k.grid; }())"));
    }

    // One from a big screen, on a small one: in its window all the same.
    [Fact]
    public void One_put_on_a_bigger_screen_is_still_in_the_window_of_a_smaller()
    {
        Assert.Equal(
            "all",
            Ask("(function () { var wrong = []; eachDesk(function (d, name) { var is = whereAColumnIs('tools', { beside: '', left: 3300, top: 1900 }, d, 40); if (is.left + wide(d) > d.wide || is.high < 150 * d.tools - 0.01) { wrong.push(name); }"
                // Nor over the strip along the top, whose height goes with the size.
                + " if (whereAColumnIs('tools', { beside: '', left: 300, top: 3 }, d, 40).top !== d.toolsTop) { wrong.push(name + ' over the strip'); } }); return wrong.length ? wrong.join(', ') : 'all'; }())", EveryDesk));
    }

    // ------------------------------------------------- on the page

    // The four boxes there are, and a pointer.
    private const string APage =
        "var things = {}, held = 0, kept = 0, document = { getElementById: function (id) { return things[id]; } }, window = { event: null }, screen = {}, picturesAreOn = '', ARRANGING = true, DISC = { games: [{}], look: {} };"
        + " function aRect() { var top = parseFloat(this.style.top); return { left: parseFloat(this.style.left), top: top, bottom: top + 300 }; }"
        + " (function () { var ids = ['edParts', 'edTools', 'edZoom'], at; for (at = 0; at < ids.length; at++) { things[ids[at]] = { style: {}, className: '', getBoundingClientRect: aRect }; }"
        + " document.createElement = function () { return { style: {}, className: '', getBoundingClientRect: aRect, setCapture: function () { held++; }, releaseCapture: function () { held--; this.onlosecapture(); } }; }; document.body = { appendChild: function (n) { things[n.id] = n; } }; edMakeTheHeads(); }());"
        + " edKeepTheDesk = function () { kept++; }; arranging.sizes = [1, 1.5]; arranging.desk = theDeskAt(1.5, 1920, 1032);"
        + " function to(does, x, y, on) { window.event = { clientX: x, clientY: y, srcElement: { tagName: on || 'DIV' } }; if (things.edToolsHead[does]) { things.edToolsHead[does](); } }"
        + " function where(id) { var h = things[id + 'Head'], b = things[id]; return (h.style.display === 'block' && b.style.display === 'block' ? '' : h.style.display === 'none' && b.style.display === 'none' ? 'away ' : 'HALF ') + h.style.left + ' ' + h.style.top + (parseFloat(b.style.top) === parseFloat(h.style.top) + 26 * arranging.desk.tools && b.style.left === h.style.left ? '' : ' APART') + (b.style.height === 'auto' ? ' as tall as it is' : ' to the foot') + (/Put back/.test(h.innerHTML) ? ' Put back' : ''); }";

    [Fact]
    public void Two_presses_on_its_title_put_it_back_and_two_more_where_it_was()
    {
        Assert.Equal(
            "1100px, 1616px, 1100px, 1616px, 1100px | never moved: 1616px",
            Ask("(function () { var out = [], never; edPlaceTheColumns(); to('ondblclick', 0, 0); never = things.edTools.style.left; to('onmousedown', 1700, 50); to('onmousemove', 1184, 300); to('onmouseup', 1184, 300); out.push(things.edTools.style.left);"
                + " for (var at = 0; at < 4; at++) { to('ondblclick', 0, 0); out.push(things.edTools.style.left); } return out.join(', ') + ' | never moved: ' + never; }())", APage));
    }

    [Fact]
    public void A_column_is_dragged_by_its_title_and_kept_where_it_is_let_go()
    {
        Assert.Equal(
            "1616px 44px to the foot | 1616px 44px to the foot, held 1 | 1100px 294px as tall as it is Put back, kept 0 | 1532px 108px as tall as it is Put back | held 0, kept 1 | still 1532px 108px as tall as it is Put back, kept 1",
            Ask("(function () { var out = []; edPlaceTheColumns(); out.push(where('edTools')); to('onmousedown', 1700, 50); to('onmousemove', 1703, 47); out.push(where('edTools') + ', held ' + held);"
                + " to('onmousemove', 1184, 300); out.push(where('edTools') + ', kept ' + kept); to('onmousemove', 1620, 120); out.push(where('edTools')); to('onmouseup', 1620, 120); out.push('held ' + held + ', kept ' + kept);"
                + " to('onmousemove', 900, 400); to('onmouseup', 900, 400); out.push('still ' + where('edTools') + ', kept ' + kept); return out.join(' | '); }())", APage));
    }

    [Fact]
    public void A_press_that_goes_nowhere_moves_nothing_and_pressing_it_twice_puts_it_back()
    {
        Assert.Equal(
            "kept 0 home | moved | home 1616px 44px to the foot, kept 2 | not taken by its button",
            Ask("(function () { var out = []; edPlaceTheColumns(); to('onmousedown', 1700, 50); to('onmouseup', 1700, 50); out.push('kept ' + kept + (arranging.columnsAt.tools ? ' MOVED' : ' home'));"
                + " to('onmousedown', 1700, 50); to('onmousemove', 800, 400); to('onmouseup', 800, 400); out.push(arranging.columnsAt.tools ? 'moved' : 'NOT MOVED'); to('ondblclick', 800, 400);"
                + " out.push((arranging.columnsAt.tools ? 'NOT ' : '') + 'home ' + where('edTools') + ', kept ' + kept); to('onmousedown', 1700, 50, 'A'); out.push(held || arranging.column ? 'TAKEN' : 'not taken by its button'); return out.join(' | '); }())", APage));
    }

    // A hand is never quite still when it presses, and once a column is on
    // its way it follows all the way back to where it was.
    [Fact]
    public void A_twitch_is_no_drag_and_one_dragged_away_and_back_follows_to_the_last_pixel()
    {
        Assert.Equal(
            "700px 350px | twitched 700px 350px | away 760px 350px | back 701px 350px, kept 1",
            Ask("(function () { var out = []; function at() { var h = things.edToolsHead; return h.style.left + ' ' + h.style.top; } arranging.columnsAt.tools = { beside: '', left: 700, top: 350 }; edPlaceTheColumns(); out.push(at());"
                + " to('onmousedown', 800, 360); to('onmousemove', 803, 357); out.push('twitched ' + at()); to('onmousemove', 860, 360); out.push('away ' + at()); to('onmousemove', 801, 360); to('onmouseup', 801, 360); out.push('back ' + at() + ', kept ' + kept); return out.join(' | '); }())", APage));
    }

    [Fact]
    public void Put_back_is_a_button_on_a_column_that_was_moved_and_puts_back_that_one()
    {
        Assert.Equal(
            "edPutTheColumnBack('parts') edPutTheColumnBack('tools') | home, there | home, home",
            Ask("(function () { var out = [], does = []; arranging.columnsAt = { parts: { beside: 'left', left: 0, top: 108 }, tools: { beside: 'right', left: 0, top: 108 } }; edPlaceTheColumns();"
                + " does.push(/onclick=\"(edPut[^;]*);/.exec(things.edPartsHead.innerHTML)[1], /onclick=\"(edPut[^;]*);/.exec(things.edToolsHead.innerHTML)[1]); out.push(does.join(' '));"
                + " function both() { return (arranging.columnsAt.parts ? 'there' : 'home') + ', ' + (arranging.columnsAt.tools ? 'there' : 'home'); } eval(does[0]); out.push(both()); eval(does[1]); out.push(both()); return out.join(' | '); }())", APage));
    }

    [Fact]
    public void Both_are_away_while_a_screen_is_looked_at_and_with_room_for_one_the_parts_are()
    {
        Assert.Equal(
            "0px 44px to the foot, 1616px 44px to the foot | away 0px 44px to the foot, away 1616px 44px to the foot | away 0px 44px to the foot, 1062px 44px to the foot Tools",
            Ask("(function () { var out = []; function both() { return where('edParts') + ', ' + where('edTools'); } edPlaceTheColumns(); out.push(both()); arranging.preview = {}; edPlaceTheColumns(); out.push(both()); arranging.preview = null;"
                + " arranging.sizes = [1]; arranging.desk = theDeskAt(1, 1366, 720); edPlaceTheColumns(); out.push(both() + (/>Tools<a /.test(things.edToolsHead.innerHTML) ? ' Tools' : ' CALLED ' + things.edToolsHead.innerHTML)); return out.join(' | '); }())", APage));
    }

    [Fact]
    public void The_one_dragged_last_is_over_the_other_and_both_are_over_the_zoom()
    {
        Assert.Equal(
            "61 62 | 62 61",
            Ask("(function () { var out = []; function on(id) { var h = things[id + 'Head'].style.zIndex, b = things[id].style.zIndex; return h === b ? h : 'APART'; } edPlaceTheColumns(); to('onmousedown', 1700, 50); to('onmousemove', 800, 400); to('onmouseup', 800, 400); out.push(on('edParts') + ' ' + on('edTools'));"
                + " edBringTheColumnForward('parts'); out.push(on('edParts') + ' ' + on('edTools')); return out.join(' | '); }())", APage));

        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));

        Assert.Contains("#edTools.moved, #edParts.moved { z-index: 61;", editor, StringComparison.Ordinal);
        Assert.Contains(".edHead.moved { z-index: 61;", editor, StringComparison.Ordinal);
    }

    // Seen on the test machine: a picture not checked as the page opened
    // stopped it with a script error, and nothing could be arranged.
    [Fact]
    public void Something_told_before_there_are_columns_waits_for_them()
    {
        Assert.Equal(
            "kept | drawn, at the top",
            Ask("(function () { var out = [], drawn = 0, tools = things.edTools; edDrawTools = function () { drawn++; if (!things.edTools) { throw new Error('nothing to draw in'); } }; delete things.edTools; edTell('Not shown', true); out.push(arranging.told === 'Not shown' && arranging.toldBad && !drawn ? 'kept' : 'NOT KEPT');"
                + " things.edTools = tools; things.edParts.scrollTop = 90; edTell('Not shown', true); out.push((drawn === 1 ? 'drawn' : 'NOT DRAWN') + (things.edParts.scrollTop === 0 ? ', at the top' : ', DOWN')); return out.join(' | '); }())", APage));
    }

    [Fact]
    public void They_are_placed_with_the_desk_and_with_a_screen_looked_at()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("    edPlaceTheColumns();\n    edPlaceTheZoom();", editor, StringComparison.Ordinal);
        Assert.Contains("    edPlaceTheColumns();\n    edPutATool(el(\"edSays\"), left,", editor, StringComparison.Ordinal);
        // Their titles are made before anything is placed.
        string starts = editor[editor.IndexOf("function startArranging() {", StringComparison.Ordinal)..];
        Assert.InRange(starts.IndexOf("    edMakeTheHeads();\n", StringComparison.Ordinal), 0, starts.IndexOf("    edPlaceTheDesk(", StringComparison.Ordinal));
        Assert.Contains("    arranging.columnsAt = kept.columnsAt;\n    arranging.columnsFolded = kept.folded;\n    arranging.menuMoved = kept.menuMoved;\n    arranging.helped = kept.helped;\n    edPlaceTheDesk(", editor, StringComparison.Ordinal);
        Assert.Contains("arranging.gridFaint, arranging.messageShown, arranging.columnsAt, arranging.menuMoved, arranging.windowMade, arranging.columnsFolded, arranging.helped) + thePanelsInWords(arranging.panels);", editor, StringComparison.Ordinal);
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
