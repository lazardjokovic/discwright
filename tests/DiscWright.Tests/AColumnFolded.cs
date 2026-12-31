using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// A column of the arranging page folded to its title, all of them by one key,
/// and the one button that puts the whole editor back as it comes.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 30 December 2026. That it looks right was seen on
/// the test machine, not here.
/// </remarks>
public sealed class AColumnFolded : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwfold_" + Guid.NewGuid().ToString("N")[..8]);

    public AColumnFolded()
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

    // ------------------------------------------------- the rules

    [Theory]
    [InlineData("false, false", "")]
    [InlineData("true, false", " folded=parts")]
    [InlineData("false, true", " folded=tools")]
    [InlineData("true, true", " folded=parts+tools")]
    public void What_is_folded_is_kept_with_the_grid_and_read_back(string both, string written)
    {
        Assert.Equal(
            "1.5 10" + written + " | " + both.Replace(" ", string.Empty, StringComparison.Ordinal),
            Ask("(function () { var f = [" + both + "], text = theDeskAsWritten(1.5, 10, 'points', false, false, null, null, null, { parts: f[0], tools: f[1] }), back = theDeskKeptIn(text, [1, 1.5]).folded; return text + ' | ' + back.parts + ',' + back.tools; }())"));
    }

    [Theory]
    [InlineData("1.5 10")]
    [InlineData("1.5 10 folded=")]
    [InlineData("1.5 10 folded=menu")]
    [InlineData("1.5 10 folded=tools+parts")]
    [InlineData("1.5 10 unfolded=parts")]
    public void Anything_else_in_the_file_is_a_column_that_is_open(string text)
    {
        Assert.Equal("false false 1.5 10", Ask("(function () { var k = theDeskKeptIn('" + text + "', [1, 1.5]); return [k.folded.parts, k.folded.tools, k.size, k.grid].join(' '); }())"));
    }

    // Any one open is folded with the rest, and only with none open do they
    // open. With one column the other keeps what it was.
    [Theory]
    [InlineData("false, false", 2, "true,true")]
    [InlineData("true, false", 2, "true,true")]
    [InlineData("false, true", 2, "true,true")]
    [InlineData("true, true", 2, "false,false")]
    [InlineData("false, false", 1, "false,true")]
    [InlineData("true, false", 1, "true,true")]
    [InlineData("true, true", 1, "true,false")]
    public void One_press_folds_them_all_or_opens_them_all(string both, int columns, string made)
    {
        Assert.Equal(made, Ask("(function () { var f = [" + both + "], to = allFoldedOrOpen({ parts: f[0], tools: f[1] }, " + columns + "); return to.parts + ',' + to.tools; }())"));
    }

    // A title needs no room for tools under it, so it goes down to the foot;
    // opened there, the column is drawn far enough up to be used.
    [Fact]
    public void One_folded_goes_down_to_the_foot_and_is_drawn_higher_once_it_is_open()
    {
        Assert.Equal(
            "all",
            Ask("(function () { var wrong = [], many = 0, r = [[1280, 672], [1366, 720], [1920, 1032], [2560, 1392], [3840, 2112]], at, sizes, of; for (at = 0; at < r.length; at++) { sizes = theSizesThatFit(r[at][0], r[at][1]); for (of = 0; of < sizes.length; of++) { look(theDeskAt(sizes[of], r[at][0], r[at][1]), r[at].join('x') + ' at ' + sizes[of]); } }"
                + " function look(d, name) { var title = 26 * d.tools, place = whereAColumnGoes('tools', d.wide / 2, d.high + 50, d, null, true), folded = whereAColumnIs('tools', place, d, 40, true), open = whereAColumnIs('tools', place, d, 40, false), foot = folded.left + ED_TOOLS_WIDE * d.tools > d.toolsLeft ? 40 : 0; many++;"
                + " if (Math.abs(folded.top + title - (d.high - foot)) > 1 || folded.high !== title) { wrong.push(name + ' folded ' + folded.top + ' of ' + d.high); }"
                + " if (open.high < 150 * d.tools - 1 || open.top + open.high > d.high - foot + 0.01) { wrong.push(name + ' open'); }"
                + " if (whereAColumnIs('parts', null, d, 40, true).high !== title || whereAColumnIs('parts', null, d, 40, true).top !== d.toolsTop) { wrong.push(name + ' at its edge'); } }"
                + " return wrong.length || many < 12 ? many + ': ' + wrong.join(', ') : 'all'; }())"));
    }

    // ------------------------------------------------- on the page

    private const string APage =
        "var things = {}, kept = 0, sized = [], document = { getElementById: function (id) { return things[id]; } }, window = { event: null }, screen = {}, picturesAreOn = '', ARRANGING = true, DISC = { games: [{}], look: {} };"
        + " (function () { var ids = ['edParts', 'edTools', 'edZoom'], at; for (at = 0; at < ids.length; at++) { things[ids[at]] = { style: {}, className: '', innerHTML: '' }; }"
        + " document.createElement = function () { return { style: {}, className: '', setCapture: function () {}, releaseCapture: function () {} }; }; document.body = { appendChild: function (n) { things[n.id] = n; } }; edMakeTheHeads(); }());"
        + " edKeepTheDesk = function () { kept++; }; edResize = function (size) { sized.push(size); arranging.size = size; edPlaceTheColumns(); edTheZoomIsThereOrNot(); }; arranging.size = 1; arranging.fits = 1; arranging.sizes = [1]; arranging.desk = theDeskAt(1, 1920, 1032);"
        + " function press(id, which) { window.event = { srcElement: { tagName: 'A' } }; if (things[id].ondblclick) { things[id].ondblclick(); } eval(new RegExp('onclick=\"(' + which + '[^;]*);').exec(things[id].innerHTML)[1]); }"
        + " function is() { function one(id) { return things[id + 'Head'].style.display + (/folded/.test(things[id + 'Head'].className) ? ' folded' : '') + ' ' + things[id].style.display; } return one('edParts') + ', ' + one('edTools') + ', zoom ' + (things.edZoom.style.display || 'none') + ', kept ' + kept; }";

    [Fact]
    public void The_sign_on_a_title_folds_that_column_and_opens_it_again()
    {
        Assert.Equal(
            "block block, block block, zoom none, kept 0 | block folded none, block block, zoom block, kept 1 | block block, block block, zoom none, kept 2 | - +",
            Ask("(function () { var out = [], signs = []; function sign() { signs.push(/([^>]*)<\\/a>$/.exec(things.edPartsHead.innerHTML)[1].replace('&#8211;', '-')); } edPlaceTheColumns(); out.push(is()); sign(); press('edPartsHead', 'edFold'); out.push(is()); sign(); press('edPartsHead', 'edFold'); out.push(is()); return out.join(' | ') + ' | ' + signs.join(' '); }())", APage));
    }

    // Both signs on a moved one, and pressed quickly twice it is not put back
    // by the title under it.
    [Fact]
    public void Folding_one_that_was_moved_leaves_it_where_it_is()
    {
        Assert.Equal(
            "folded moved, 700px 350px, open 700px 350px",
            Ask("(function () { var h = things.edToolsHead; arranging.columnsAt.tools = { beside: '', left: 700, top: 350 }; edPlaceTheColumns(); press('edToolsHead', 'edFold'); return 'folded ' + (arranging.columnsAt.tools ? 'moved' : 'PUT BACK') + ', ' + h.style.left + ' ' + h.style.top + (press('edToolsHead', 'edFold'), ', open ' + h.style.left + ' ' + h.style.top); }())", APage));
    }

    [Fact]
    public void C_folds_them_all_and_opens_them_all()
    {
        Assert.Equal(
            "the columns | block folded none, block folded none, zoom block, kept 1 | block block, block block, zoom none, kept 2",
            Ask("(function () { var out = [whatAKeyIsFor(67, false, false, false)]; arranging.part = ''; edPlaceTheColumns(); edDidWhatAKeyIsFor(67, false, false, false); out.push(is()); edDidWhatAKeyIsFor(67, false, false, false); out.push(is()); return out.join(' | '); }())", APage));
        Assert.Equal("[]", Ask("'[' + whatAKeyIsFor(67, true, false, false) + ']'"));
        Assert.Contains("<b>C</b>", Ask("edTheKeysSaid()"), StringComparison.Ordinal);
    }

    // Everything at once: what was moved, folded and zoomed. A double click
    // on a title still takes that column where it was.
    [Fact]
    public void One_press_puts_it_all_back()
    {
        Assert.Equal(
            "there | home home open open middle, 1, kept or sized 1.5 | off | where it was 700",
            Ask("(function () { var out = [], at; arranging.sizes = [1, 1.5]; arranging.fits = 1.5; arranging.columnsAt = { parts: { beside: 'left', left: 0, top: 90 }, tools: { beside: '', left: 700, top: 350 } }; arranging.columnsFolded = { parts: true, tools: true }; arranging.menuMoved = { across: 5, down: 5 };"
                + " edPlaceTheColumns(); edDrawTheZoom(); out.push(/ off\"[^>]*><span[^>]*>All back/.test(things.edZoom.innerHTML) ? 'GREY' : 'there'); press('edZoom', 'edPutItAllBack');"
                + " at = arranging; out.push([at.columnsAt.parts ? 'MOVED' : 'home', at.columnsAt.tools ? 'MOVED' : 'home', at.columnsFolded.parts ? 'FOLDED' : 'open', at.columnsFolded.tools ? 'FOLDED' : 'open', at.menuMoved ? 'MOVED' : 'middle'].join(' ') + ', ' + sized.length + ', kept or sized ' + sized[0]);"
                + " out.push(/ off\"[^>]*><span[^>]*>All back/.test(things.edZoom.innerHTML) ? 'off' : 'STILL THERE'); edPutTheColumnBackOrOut('tools'); out.push('where it was ' + arranging.columnsAt.tools.left); return out.join(' | '); }())", APage));
    }

    // Read as the page opens, before anything is placed, and handed on when
    // the file is written.
    [Fact]
    public void The_page_opens_with_them_as_they_were_left()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("    arranging.columnsFolded = kept.folded;\n", editor, StringComparison.Ordinal);
        Assert.Contains("arranging.windowMade, arranging.columnsFolded, arranging.helped) + thePanelsInWords(arranging.panels);", editor, StringComparison.Ordinal);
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
