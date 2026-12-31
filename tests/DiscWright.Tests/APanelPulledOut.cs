using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// The tools' groups pulled out of their columns as panels, and stuck to one
/// another.
/// </summary>
/// <remarks>
/// A panel somebody can no longer take hold of is a set of tools lost until
/// all of it is put back. So most of these ask where the titles are: in every
/// size of window, with every way of sticking, open and folded.
/// </remarks>
public sealed class APanelPulledOut : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dwpanels").FullName;

    public APanelPulledOut()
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

    private static string Editor => File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

    // ------------------------------------------------- which group is which

    [Fact]
    public void Every_heading_the_tools_write_is_a_panel_and_only_what_is_chosen_changes_its_name()
    {
        Assert.Equal(
            "parts arranging checks menu own bar each group | chosen",
            Ask("(function () { var known = ['Its parts', 'While arranging', 'Before it goes on a disc', 'The whole menu', 'Only this part', 'The install bar', 'Each one', 'Group 2'], out = [], at, other = {},"
                + " chosen = ['Nothing chosen', 'Together', '3 parts chosen', 'The border', \"The list's bar\", \"The menu's panel\", 'The buttons', 'The heading', \"The disc's message\", 'Exit', 'Manual, Extras, Back', 'The list', 'The background', 'The small buttons', 'Close and minimise', 'A picture'], each = [];"
                + " for (at = 0; at < known.length; at++) { out.push(whichPanelIsIt(known[at])); } for (at = 0; at < chosen.length; at++) { if (!other[whichPanelIsIt(chosen[at])]) { other[whichPanelIsIt(chosen[at])] = true; each.push(whichPanelIsIt(chosen[at])); } }"
                + " return out.join(' ') + ' | ' + each.join(' '); }())"));

        // The headings written as they stand, each one of the names known, or one of what is chosen.
        foreach (string heading in System.Text.RegularExpressions.Regex.Matches(Editor, "\"<h3>([^\"<]+)</h3>").Select(found => found.Groups[1].Value))
        {
            Assert.True(heading is "Together" or "Nothing chosen" || Editor[..Editor.IndexOf("function whichPanelIsIt", StringComparison.Ordinal)].Contains(": \"" + heading + "\"", StringComparison.Ordinal), heading + " is no panel of its own");
        }
    }

    [Fact]
    public void With_none_out_a_column_holds_what_it_always_did()
    {
        const string Html = "'<div>first</div><h3>Its parts</h3><p>1</p><h3>The whole menu</h3><p>2</p>'";

        Assert.Equal("true", Ask("withoutThoseOut(" + Html + ", {}).rest === " + Html));
        Assert.Equal(
            "<div>first</div><h3>Its parts</h3><p>1</p> | The whole menu: <h3>The whole menu</h3><p>2</p>",
            Ask("(function () { var f = withoutThoseOut(" + Html + ", { menu: {}, own: {} }); return f.rest + ' | ' + f.panels.menu.name + ': ' + f.panels.menu.html + (f.panels.own ? 'MADE UP' : ''); }())"));
    }

    // ------------------------------------------------- where they are

    [Theory]
    // Under one: straight under it, as wide as it.
    [InlineData("s(a, b, 'under')", "a 100,100 b 100,300")]
    // Folded, what is under it comes up to its title.
    [InlineData("s(a, b, 'under'); p.out.a.folded = true", "a 100,100 b 100,126")]
    [InlineData("s(a, b, 'beside')", "a 100,100 b 380,100")]
    // Its own place counts for nothing while it is stuck.
    [InlineData("s(a, b, 'under'); p.out.b.left = 900; p.out.b.top = 700", "a 100,100 b 100,300")]
    [InlineData("s(b, a, 'under')", "a 700,600 b 700,500")]
    [InlineData("", "a 100,100 b 700,500")]
    public void What_is_stuck_to_one_goes_by_it(string first, string where)
    {
        Assert.Equal(where, Ask("(function () { two(); p.out.b = { left: 700, top: 500, folded: false }; high.b = 100; " + first + "; return at(['a', 'b']); }())", Desk));
    }

    [Theory]
    // Room for all of both, under the first of them.
    [InlineData(200, 300, 100, "200 300")]
    // Not enough: the tall one gives way first, and nothing leaves the window.
    [InlineData(200, 900, 100, "200 668")]
    [InlineData(900, 900, 44, "462 462")]
    // Put low, a tall one is brought up only as far as it takes to be used.
    [InlineData(100, 900, 800, "100 150")]
    public void Two_too_tall_for_the_window_give_way_to_each_other(int one, int other, int top, string highs)
    {
        Assert.Equal(highs, Ask("(function () { two(); high.a = " + one + "; high.b = " + other + "; p.out.a.top = " + top + "; s('a', 'b', 'under'); var w = whereThePanelsAre(p, high, d); return Math.round(w.a.high) + ' ' + Math.round(w.b.high); }())", Desk));
    }

    // Five sizes of window at every zoom, and three hundred ways nine of them
    // can be put, stuck and folded: each title is wholly in the window and
    // none is exactly under another's, and nothing hangs out of the foot.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Every_title_can_be_taken_hold_of_in_every_window(int from)
    {
        Assert.Equal(
            "all 300",
            Ask("(function () { var seed = " + from + " * 7919, wrong = [], many = 0, names = ['parts', 'arranging', 'checks', 'menu', 'chosen', 'own', 'bar', 'each', 'group'], rooms = [[944, 700], [1280, 672], [1366, 720], [1920, 1032], [3840, 2112]], at, of, w, t, x, y, a, b, desk, word;"
                + " function r(n) { seed = (seed * 1103515245 + 12345) % 2147483648; return Math.floor(seed / 65536) % n; }"
                + " for (at = 0; at < 300; at++) { p = noPanelsOut(); high = {}; desk = rooms[r(5)]; desk = theDeskAt(theSizesThatFit(desk[0], desk[1])[0], desk[0], desk[1]);"
                + " for (of = 0; of < names.length; of++) { if (r(10) < 8) { aPanelReadIn('out=' + names[of] + ',' + (r(3) ? r(4200) : 300) + ',' + (r(3) ? r(2300) : 90) + (r(3) ? '' : ',folded'), p); high[names[of]] = (60 + r(900)) * desk.tools; } }"
                + " for (of = 0; of < 12; of++) { aPanelReadIn('stuck=' + names[r(9)] + (r(3) ? ',under,' : ',beside,') + names[r(9)], p); }"
                + " w = whereThePanelsAre(p, high, desk); t = 26 * desk.tools; many++;"
                + " for (x = 0; x < p.order.length; x++) { a = w[p.order[x]]; if (!a || !(a.left >= -0.01) || a.left + 280 * desk.tools > desk.wide + 0.01 || a.top < desk.toolsTop - 0.01 || a.top + t > desk.high + 0.01 || a.top + a.high > desk.high + 0.01 || a.high < t - 0.01) { wrong.push(at + ' ' + p.order[x] + ' out'); }"
                + " for (y = 0; y < x; y++) { b = w[p.order[y]]; if (Math.abs(a.left - b.left) < 5 && Math.abs(a.top - b.top) < 5) { wrong.push(at + ' ' + p.order[x] + ' over ' + p.order[y]); } } } }"
                + " return wrong.length ? wrong.length + ': ' + wrong.slice(0, 5).join(', ') : 'all ' + many; }())", Desk));
    }

    [Fact]
    public void In_a_window_made_small_they_come_in_and_go_back_when_it_is_big_again()
    {
        Assert.Equal(
            "1500,800 then in then 1500,800",
            Ask("(function () { two(); p.out.a.left = 1500; p.out.a.top = 800; high.a = 100; function one(desk) { var w = whereThePanelsAre({ out: { a: p.out.a }, order: ['a'], stuck: [] }, high, desk).a; return w; }"
                + " var small = theDeskAt(0.8, 944, 700), w = one(d), out = w.left + ',' + w.top; w = one(small); out += w.left + 280 <= small.wide && w.top + 100 <= small.high ? ' then in' : ' then OUT'; w = one(d); return out + ' then ' + w.left + ',' + w.top; }())", Desk));
    }

    // ------------------------------------------------- what sticks

    [Theory]
    // b is dragged about a, which is 200 tall at 100,100.
    [InlineData(100, 305, "a under b 0,-5")]
    [InlineData(150, 290, "a under b -50,10")]
    [InlineData(100, 5, "b under a 0,-5")]
    [InlineData(390, 110, "a beside b -10,-10")]
    [InlineData(100, 330, "nothing")]
    [InlineData(170, 300, "nothing")]
    [InlineData(600, 100, "nothing")]
    // On its left there is no room for it.
    [InlineData(0, 100, "nothing")]
    public void Let_go_beside_or_under_another_it_sticks(int left, int top, string sticks)
    {
        Assert.Equal(sticks, Ask("(function () { two(); d.toolsTop = -99; p.out.b = { left: " + left + ", top: " + top + ", folded: false }; return stick(['b']); }())", Desk));
    }

    [Fact]
    public void A_side_that_has_one_takes_no_other()
    {
        Assert.Equal(
            "nothing | a beside c -6,40",
            Ask("(function () { two(); p.order.push('c'); high.c = 100; p.out.c = { left: 386, top: 60, folded: false }; s('a', 'b', 'beside'); var one = stick(['c']); p.stuck = []; return one + ' | ' + stick(['c']); }())", Desk));
    }

    [Fact]
    public void One_taken_from_between_two_leaves_them_together()
    {
        Assert.Equal(
            "a under c",
            Ask("(function () { var left = withOneTakenAway('b', [{ one: 'a', other: 'b', as: 'under' }, { one: 'b', other: 'c', as: 'under' }, { one: 'b', other: 'e', as: 'beside' }]), out = [], at; for (at = 0; at < left.length; at++) { out.push(left[at].one + ' ' + left[at].as + ' ' + left[at].other); } return out.join(', '); }())"));
    }

    // ------------------------------------------------- kept

    [Fact]
    public void They_are_kept_with_the_grid_and_come_back()
    {
        const string Words = "1.5 10 out=menu,300,420 out=own,900,90,folded out=checks,900,116 stuck=own,under,checks";

        Assert.Equal(
            Words + " | 1.5 10",
            Ask("(function () { var k = theDeskKeptIn('" + Words + "', [1, 1.5]); return '1.5 10' + thePanelsInWords(k.panels) + ' | ' + k.size + ' ' + k.grid; }())"));
        Assert.Equal("[]", Ask("'[' + thePanelsInWords(theDeskKeptIn('1.5 10 folded=parts help', [1.5]).panels) + ']'"));
    }

    // Opening the file empties it. So all that goes in is made first and is
    // written in one go, or something wrong with the panels would lose the
    // size, the grid and the columns that were kept before.
    [Fact]
    public void All_of_it_is_written_in_one_go_and_nothing_is_emptied_for_words_that_cannot_be_made()
    {
        const string AFile = "var did = []; edWhereTheDeskIsKept = function () { return 'x'; }; ActiveXObject = function () { return { GetParentFolderName: function () { return 'y'; }, FolderExists: function () { return true; }, CreateTextFile: function () { did.push('emptied'); return { Write: function (text) { did.push(text); }, Close: function () { did.push('closed'); } }; } }; };";

        Assert.Equal(
            "emptied/1.25 0 out=menu,300,420/closed",
            Ask("(function () { arranging.size = 1.25; aPanelReadIn('out=menu,300,420', arranging.panels); edKeepTheDesk(); return did.join('/'); }())", AFile));
        Assert.Equal(
            "left alone",
            Ask("(function () { thePanelsInWords = function () { throw new Error('no words'); }; edKeepTheDesk(); return did.join('/') || 'left alone'; }())", AFile));
    }

    [Theory]
    [InlineData("out=nobody,1,2")]
    [InlineData("out=menu,-5,2")]
    [InlineData("out=menu,1")]
    [InlineData("out=toString,1,2")]
    [InlineData("stuck=menu,under,own")]
    public void Anything_else_in_the_file_is_no_panel(string word)
    {
        Assert.Equal("0 0", Ask("(function () { var k = theDeskKeptIn('1 0 " + word + "', [1]).panels; return k.order.length + ' ' + k.stuck.length; }())"));
    }

    [Fact]
    public void Two_held_together_already_or_a_side_that_is_taken_is_not_read_again()
    {
        Assert.Equal(
            "1",
            Ask("theDeskKeptIn('1 0 out=menu,1,2 out=own,1,2 out=checks,1,2 stuck=menu,under,own stuck=own,under,menu stuck=menu,beside,own stuck=menu,under,checks stuck=menu,under,menu', [1]).panels.stuck.length"));
    }

    // ------------------------------------------------- on the page

    // The page with nothing but boxes: a title is pressed, dragged and let go
    // of by calling what the page calls.
    private const string APage = Desk + """
        var things = {}, kept = 0, held = null, screen = {}, window = { event: null }, HIGH = { parts: 400, checks: 100, menu: 300, own: 200 }, chosen = true;
        function box(id) { return { id: id, style: {}, className: '', innerHTML: '', scrollTop: 0, setCapture: function () { held = this; }, releaseCapture: function () { held = null; }, appendChild: function (n) { things[n.id] = n; } }; }
        document = { getElementById: function (id) { return things[id]; }, createElement: function () { return box(''); }, body: { appendChild: function (n) { things[n.id] = n; } } };
        (function () { var ids = ['edParts', 'edTools', 'edZoom', 'edAlways'], at; for (at = 0; at < ids.length; at++) { things[ids[at]] = box(ids[at]); } }());
        picturesAreOn = ''; ARRANGING = true; DISC = { games: [{}], look: {} };
        edKeepTheDesk = function () { kept++; }; edTheStrip = function () { return ''; }; edWhatThePageSays = function () { return ''; }; edDrawTheZoom = function () {};
        edThePartsTools = function () { return '<h3>Its parts</h3>1<h3>Before it goes on a disc</h3>2<h3>The whole menu</h3>3'; };
        edTheChosensTools = function () { return chosen ? '<h3>The heading</h3>4<h3>Only this part</h3>5' : '<h3>Nothing chosen</h3>'; };
        edFitTheMenu = function () { edPlaceTheColumns(); edDrawTools(); };
        edHowTallThePanelsAre = function () { var out = {}, at; for (at = 0; at < arranging.panels.order.length; at++) { out[arranging.panels.order[at]] = 26 + (HIGH[arranging.panels.order[at]] || 60); } return out; };
        arranging.desk = d; arranging.sizes = [1]; arranging.size = arranging.fits = 1;
        edMakeTheHeads(); edMakeTheGroupsToPull(); edPlaceTheColumns(); edDrawTools();
        function ev(x, y, tag, alt) { window.event = { clientX: x, clientY: y, button: 0, altKey: alt === true, srcElement: tag }; }
        function pull(column, name, x, y, alt) { var h = { tagName: 'H3', innerText: name, parentNode: { className: 'edGroup', getBoundingClientRect: function () { return { left: 6 }; } } }; ev(50, 500, h, alt); things[column].onmousedown(); go(50, 500, x, y, alt); }
        function go(fx, fy, x, y, alt) { var h = held; if (!h) { return; } ev((fx + x) / 2, (fy + y) / 2, {}, alt); h.onmousemove(); ev(x, y, {}, alt); h.onmousemove(); h.onmouseup(); }
        function drag(which, by, down, alt) { var w = arranging.panelsDrawn[which]; ev(w.left + 40, w.top + 10, { tagName: 'DIV' }, alt); things['edOutHead_' + which].onmousedown(); go(w.left + 40, w.top + 10, w.left + 40 + by, w.top + 10 + down, alt); }
        function seen() { var out = [], at, n, s; for (at in ED_PANELS) { n = things['edOut_' + at]; if (n && n.style.display !== 'none') { s = n.style; out.push(at + ' ' + parseInt(s.left, 10) + ',' + parseInt(s.top, 10) + (/folded/.test(n.className) ? ' folded' : '')); } } return out.join(' ') || 'none'; }
        """;

    [Fact]
    public void A_group_is_pulled_out_by_its_title_and_leaves_its_column()
    {
        Assert.Equal(
            "menu 450,287 | parts checks way back | 3 | kept 1 | let go",
            Ask("(function () { pull('edParts', 'The whole menu', 500, 300); var h = things.edParts.innerHTML; return seen() + ' | ' + (/Its parts/.test(h) ? 'parts ' : '') + (/Before it/.test(h) ? 'checks ' : '') + (/The whole menu/.test(h) ? 'STILL THERE ' : '') + (/Put all the panels back/.test(h) ? 'way back' : 'NO WAY BACK')"
                + " + ' | ' + /<\\/h3>(\\d)/.exec(things.edOutHolds_menu.innerHTML)[1] + ' | kept ' + kept + ' | ' + (held || arranging.pulling ? 'HELD' : 'let go'); }())", APage));
    }

    [Fact]
    public void A_press_on_it_or_beside_it_pulls_nothing_out()
    {
        Assert.Equal(
            "none none none 0 no way back",
            Ask("(function () { var out = []; pull('edParts', 'The whole menu', 52, 501); out.push(seen()); ev(50, 500, { tagName: 'A', parentNode: { className: 'edGroup' } }); things.edParts.onmousedown(); go(50, 500, 400, 400); out.push(seen());"
                + " window.event = { button: 2, clientX: 50, clientY: 500, srcElement: { tagName: 'H3', parentNode: { className: 'edGroup' } } }; things.edParts.onmousedown(); go(50, 500, 400, 400); out.push(seen()); return out.join(' ') + ' ' + kept + (/Put all/.test(things.edParts.innerHTML) ? ' WAY BACK' : ' no way back'); }())", APage));
    }

    [Fact]
    public void It_keeps_its_place_whatever_is_chosen_and_however_often_the_tools_are_drawn()
    {
        Assert.Equal(
            "own 700,200 5 | own 700,200 Nothing here for now. | own 700,200 5",
            Ask("(function () { var out = []; function say() { edDrawTools(); edDrawTools(); out.push(seen() + ' ' + things.edOutHolds_own.innerHTML.replace(/<h3>.*<\\/h3>/, '').replace(/<[^>]*>/g, '')); } pull('edTools', 'Only this part', 750, 213); say(); chosen = false; say(); chosen = true; say(); return out.join(' | '); }())", APage));
    }

    [Fact]
    public void Let_go_under_another_either_title_moves_both_and_folding_brings_it_up()
    {
        Assert.Equal(
            "checks 700,426 own 700,200 | checks 600,376 own 600,150 | checks 650,476 own 650,250 | checks 650,276 own 650,250 folded | checks 850,476 own 650,250",
            Ask("(function () { var out = []; pull('edTools', 'Only this part', 750, 213); pull('edParts', 'Before it goes on a disc', 770, 445); out.push(seen()); drag('own', -100, -50); out.push(seen()); drag('checks', 50, 100); out.push(seen());"
                + " edFoldAPanel('own'); out.push(seen()); edFoldAPanel('own'); drag('checks', 200, 0, true); out.push(seen()); return out.join(' | '); }())", APage));
    }

    [Fact]
    public void Two_presses_put_one_back_and_leave_the_others_where_they_are()
    {
        Assert.Equal(
            "checks 700,426 | back in its column | checks 700,426 again",
            Ask("(function () { var out = []; pull('edTools', 'Only this part', 750, 213); pull('edParts', 'Before it goes on a disc', 770, 445); ev(0, 0, { tagName: 'DIV' }); things.edOutHead_own.ondblclick(); out.push(seen()); out.push((/Only this part/.test(things.edTools.innerHTML) ? 'back in its column' : 'LOST'));"
                + " edDrawTools(); out.push(seen() + ' again'); return out.join(' | '); }())", APage));
    }

    [Theory]
    [InlineData("edPutThePanelsBack()")]
    [InlineData("edPutItAllBack()")]
    public void One_press_puts_every_one_back(string press)
    {
        Assert.Equal(
            "true none false as at first",
            Ask("(function () { var first = things.edParts.innerHTML + things.edTools.innerHTML; pull('edTools', 'Only this part', 750, 213); pull('edParts', 'The whole menu', 400, 300); var moved = edIsAnythingMoved(); " + press + "; return moved + ' ' + seen() + ' ' + edIsAnythingMoved() + (things.edParts.innerHTML + things.edTools.innerHTML === first ? ' as at first' : ' OTHERWISE'); }())", APage));
    }

    [Fact]
    public void With_one_column_those_of_both_tabs_are_in_sight()
    {
        Assert.Equal(
            "menu 450,287 own 900,187 | 3 5",
            Ask("(function () { arranging.desk.columns = 1; edPlaceTheColumns(); edDrawTools(); pull('edTools', 'The whole menu', 500, 300); edShowTheTab('part'); pull('edTools', 'Only this part', 950, 200); edShowTheTab('parts'); function holds(n) { return /<\\/h3>(\\d)/.exec(things['edOutHolds_' + n].innerHTML)[1]; } return seen() + ' | ' + holds('menu') + ' ' + holds('own'); }())", APage));
    }

    [Fact]
    public void While_another_screen_is_looked_at_none_is_there()
    {
        Assert.Equal(
            "none | menu 450,287",
            Ask("(function () { pull('edParts', 'The whole menu', 500, 300); arranging.preview = {}; edPlaceTheColumns(); var out = seen(); arranging.preview = null; edPlaceTheColumns(); return out + ' | ' + seen(); }())", APage));
    }

    [Fact]
    public void One_folded_is_over_every_one_that_is_open_and_the_one_touched_last_over_the_rest()
    {
        Assert.Equal(
            "menu under own, checks over both, all over the columns and under the lists",
            Ask("(function () { function z(n) { return Number(things['edOut_' + n].style.zIndex); } pull('edParts', 'Before it goes on a disc', 400, 700); edFoldAPanel('checks'); pull('edParts', 'The whole menu', 500, 300); pull('edTools', 'Only this part', 1200, 213);"
                + " return (z('menu') < z('own') ? 'menu under own' : 'NO') + ', ' + (z('checks') > z('own') ? 'checks over both' : 'NO') + ', ' + (z('menu') > 61 && z('checks') < 70 ? 'all over the columns and under the lists' : 'NO'); }())", APage));
    }

    // The five of "Fades to" have room only with their buttons as close as the
    // column has them. A rule of the panel's own that counted for more than
    // the closer one cut the last of them off. Seen on a real screen.
    [Fact]
    public void The_buttons_in_a_panel_are_as_close_as_in_their_column()
    {
        string[] inTheColumn = [.. System.Text.RegularExpressions.Regex.Matches(Editor, @"#edTools \.(ed\w+) \.edB[^{}]*\{([^}]*)\}").Select(found => found.Groups[1].Value + " " + found.Groups[2].Value.Trim())];
        string[] inAPanel = [.. System.Text.RegularExpressions.Regex.Matches(Editor, @"\.edOut\.ofWhatIsChosen \.(ed\w+) \.edB[^{}]*\{([^}]*)\}").Select(found => found.Groups[1].Value + " " + found.Groups[2].Value.Trim())];

        Assert.Equal(["edRow padding: 2px 7px; margin-right: 3px;", "edTight padding: 2px 4px; margin-right: 2px;"], inAPanel);
        Assert.Equal(inTheColumn, inAPanel);
        Assert.Contains(".edOut.ofWhatIsChosen .edTight .edB, .edOut.ofWhatIsChosen .edSizes .edB {", Editor, StringComparison.Ordinal);
        Assert.DoesNotContain(".edOut .edSizes", Editor, StringComparison.Ordinal);
    }

    // How somebody arranges and not how the menu looks: with the grid.
    [Fact]
    public void Nothing_of_them_is_in_the_design()
    {
        Assert.Equal("true", Ask("(function () { DISC.design = { pictures: [] }; var before = theDesignWritten(DISC.design); pull('edParts', 'The whole menu', 500, 300); return before === theDesignWritten(DISC.design); }())", APage));
        Assert.Contains("    arranging.panels = kept.panels;\n", Editor, StringComparison.Ordinal);
    }

    // ------------------------------------------------- helpers

    private const string Desk = """
        var document = null, d = theDeskAt(1.5, 1944, 1060, 1), p = noPanelsOut(), high = {}, a = 'a', b = 'b';
        d.toolsTop = 44; d.high = 968 + 0; d.wide = 1920;
        function two() { p = { out: { a: { left: 100, top: 100, folded: false }, b: { left: 700, top: 500, folded: false } }, order: ['a', 'b'], stuck: [] }; high = { a: 200, b: 100 }; }
        function s(one, other, as) { p.stuck.push({ one: one, other: other, as: as }); }
        function at(names) { var w = whereThePanelsAre(p, high, d), out = [], n; for (n = 0; n < names.length; n++) { out.push(names[n] + ' ' + w[names[n]].left + ',' + w[names[n]].top); } return out.join(' '); }
        function stick(those) { var it = whatAPanelSticksTo(those, whereThePanelsAre(p, high, d), p, d); return it ? it.one + ' ' + it.as + ' ' + it.other + ' ' + it.across + ',' + it.down : 'nothing'; }

        """;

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
