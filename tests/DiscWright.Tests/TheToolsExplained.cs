using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace DiscWright.Tests;

/// <summary>
/// The grey words that explain the tools of the arranging page, brought by a
/// question mark on the columns' titles and gone without it.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 30 December 2026: "a question mark symbol in a panel
/// which enables help on screen, can help minimise text within the larger
/// panels". That it looks right was seen on the test machine.
/// </remarks>
public sealed class TheToolsExplained : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwhelp_" + Guid.NewGuid().ToString("N")[..8]);

    public TheToolsExplained()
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

    private const string APage =
        "var things = {}, kept = 0, sized = [], document = { getElementById: function (id) { return things[id]; } }, window = { event: null }, screen = {}, picturesAreOn = '', ARRANGING = true, DISC = { games: [{}], look: {} };"
        + " (function () { var ids = ['edParts', 'edTools', 'edZoom'], at; for (at = 0; at < ids.length; at++) { things[ids[at]] = { style: {}, className: '', innerHTML: '' }; }"
        + " document.createElement = function () { return { style: {}, className: '', setCapture: function () {}, releaseCapture: function () {} }; }; document.body = { appendChild: function (n) { things[n.id] = n; } }; edMakeTheHeads(); }());"
        + " edKeepTheDesk = function () { kept++; }; edResize = function (size) { sized.push(size); arranging.size = size; edPlaceTheColumns(); edTheZoomIsThereOrNot(); }; arranging.size = 1; arranging.fits = 1; arranging.sizes = [1]; arranging.desk = theDeskAt(1, 1920, 1032);"
        + " function press(id, which) { window.event = { srcElement: { tagName: 'A' } }; if (things[id].ondblclick) { things[id].ondblclick(); } eval(new RegExp('onclick=\"(' + which + '[^;]*);').exec(things[id].innerHTML)[1]); }"
        + " function is() { function one(id) { return things[id + 'Head'].style.display + (/folded/.test(things[id + 'Head'].className) ? ' folded' : '') + ' ' + things[id].style.display; } return one('edParts') + ', ' + one('edTools') + ', zoom ' + (things.edZoom.style.display || 'none') + ', kept ' + kept; }";

    [Fact]
    public void One_question_mark_explains_both_columns_until_it_is_pressed_again_and_is_kept()
    {
        Assert.Equal(
            "- - off, kept 0 | helped helped on, kept 1 | - - off, kept 2",
            Ask("(function () { var out = []; function now() { out.push((things.edParts.className.replace(/^ /, '') || '-') + ' ' + (things.edTools.className.replace(/^ /, '') || '-') + ' ' + (/edHelp on/.test(things.edToolsHead.innerHTML) ? 'on' : 'off') + ', kept ' + kept); } edPlaceTheColumns(); now(); press('edToolsHead', 'edHelp'); now(); press('edPartsHead', 'edHelp'); now(); return out.join(' | '); }())", APage));
    }

    [Fact]
    public void A_column_folded_to_its_title_has_none_and_one_moved_away_has_all_three_signs()
    {
        Assert.Equal(
            "Put back ? - | Put back +",
            Ask("(function () { function signs() { return things.edToolsHead.innerHTML.replace(/<span[^>]*><\\/span>|What is chosen/g, '').replace('&#8211;', '-').replace(/<\\/a>/g, ' ').replace(/<[^>]*>/g, '').replace(/ $/, ''); } arranging.columnsAt.tools = { beside: '', left: 700, top: 350 }; edPlaceTheColumns(); var open = signs(); edFoldAColumn('tools'); return open + ' | ' + signs(); }())", APage));
    }

    [Fact]
    public void Whether_it_is_on_is_a_word_in_the_file_and_a_file_without_it_is_off()
    {
        Assert.Equal(
            "1.5 10 folded=parts help true true | 1.5 10 false | false",
            Ask("(function () { var on = theDeskAsWritten(1.5, 10, 'points', false, false, null, null, null, { parts: true, tools: false }, true), off = theDeskAsWritten(1.5, 10, 'points', false, false, null, null, null, { parts: false, tools: false }, false), back = theDeskKeptIn(on, [1.5]); return on + ' ' + back.helped + ' ' + back.folded.parts + ' | ' + off + ' ' + theDeskKeptIn(off, [1.5]).helped + ' | ' + theDeskKeptIn('1.5 10 helper', [1.5]).helped; }())"));
    }

    /// <summary>
    /// What is hidden may only explain. Anything about this disc or this
    /// menu that is not as somebody would think is said without being asked.
    /// </summary>
    [Fact]
    public void What_has_to_be_known_now_is_never_hidden()
    {
        string editor = File.ReadAllText(Path.Combine(_folder, "editor.js")).ReplaceLineEndings("\n");

        // One in a colour is always news.
        Assert.DoesNotContain("<div class=\\\"edNote\\\" style", editor, StringComparison.Ordinal);

        foreach (string words in new[] { "Take hold of a part", "This disc has no small", "Not on this disc, so", "Not on this disc. ", "Grouped with ", "The disc has changed", "The heading is not shown on the main menu", "Not shown on this disc" })
        {
            foreach (Match found in Regex.Matches(editor, "class=\\\\\"([^\"]*)\\\\\"[^<>]*>" + Regex.Escape(words)))
            {
                Assert.Equal("edNote edNow", found.Groups[1].Value);
            }

            Assert.Matches("edNote edNow\\\\\"[^<>]*>" + Regex.Escape(words), editor);
        }

        // Hidden in the two columns and nowhere else: the list of games opened from the strip explains itself.
        Assert.Contains("\"#edTools .edNote, #edParts .edNote { display: none; }\"", editor, StringComparison.Ordinal);
        Assert.Contains(".edNote.edNow, .edNote.edCheck, .edNote.edFile { display: block !important; }", editor, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("shaped: true, border: 'b.png'", "Window", "edNow")]
    [InlineData("shaped: true, border: 'b.png'", "None", "")]
    [InlineData("rounded: 12, border: 'b.png'", "Window", "edNow")]
    [InlineData("rounded: 12, border: 'b.png'", "None", "")]
    [InlineData("border: 'b.png'", "Window", "")]
    public void A_shape_a_window_with_a_frame_cannot_take_is_said_without_asking(string design, string frame, string said)
    {
        Assert.Equal(said, Ask("(function () { DISC = { look: {}, games: [{}], design: { pictures: [], " + design + " } }; theWindowHasNoFrame = function () { return " + (frame == "None" ? "true" : "false") + "; }; edTheFramesRow = edKeepRow = function () { return ''; }; return /edNow/.test(edTheBordersOwn(DISC.design)) ? 'edNow' : ''; }())"));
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
