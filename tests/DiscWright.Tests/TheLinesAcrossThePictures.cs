using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;

using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// The dark lines across the pictures of a menu, as on an old screen: how far
/// apart they are, what draws them, what they are over, and how strong.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 25 December 2026: "A scanline option could then be
/// used for the menu background and images (affects all menus, perhaps not
/// for text, or button / vector elements, see how it looks) to make up for
/// image quality. A slider option for scanline strength could work with
/// larger menus." That the real engine draws them all alike was measured on
/// the test machine, not here: a column of pixels at 100, 125, 150 and 200%.
/// </remarks>
public sealed class TheLinesAcrossThePictures : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwlines_" + Guid.NewGuid().ToString("N")[..8]);

    public TheLinesAcrossThePictures()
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

    // ------------------------------------------------- kept in the design

    [Fact]
    public void How_strong_they_are_is_read_and_written_again_as_it_was_and_only_when_there_are_any()
    {
        MenuDesign read = MenuDesign.Read("""{"format": 4, "scanlines": 35}""")!;

        Assert.Equal(35, read.Scanlines);
        Assert.Contains("\"scanlines\": 35", read.Written(), StringComparison.Ordinal);
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.NotEqual(new MenuDesign(), read);
        Assert.NotNull(read.OrNothingWhenPlain());
        Assert.DoesNotContain("scanlines", new MenuDesign(Fade: true).Written(), StringComparison.Ordinal);
    }

    // 2.3.0 reads 3 and would have opened such a look without its lines and
    // without a word.
    [Theory]
    [InlineData("{ scanlines: 1 }", 4)]
    [InlineData("{ scanlines: 1, fade: true }", 4)]
    [InlineData("{ scanlines: 0 }", 1)]
    [InlineData("{ scanlines: 0, fade: true }", 3)]
    [InlineData("{ opensAt: 200 }", 1)]
    public void An_app_that_would_leave_them_out_is_told_it_is_too_old(string design, int format)
    {
        Assert.Equal(format.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("theFormatADesignNeeds(" + design + ")"));
        Assert.Equal(format, MenuDesign.Read(design.Replace("{ ", "{\"", StringComparison.Ordinal).Replace(":", "\":", StringComparison.Ordinal).Replace(", ", ", \"", StringComparison.Ordinal))?.TheFormatItNeeds ?? 1);
    }

    [Theory]
    [InlineData("-5", 0)]
    [InlineData("0", 0)]
    [InlineData("1", 1)]
    [InlineData("100", 100)]
    [InlineData("101", 100)]
    [InlineData("\"none\"", 0)]
    [InlineData("null", 0)]
    public void Whatever_a_file_says_it_is_from_none_to_all(string given, int strong)
    {
        Assert.Equal(strong, MenuDesign.Read("""{"format": 4, "fade": true, "scanlines": """ + given + "}")!.Scanlines);
        Assert.Equal(strong.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("theDesignOf({ design: { fade: true, scanlines: " + given + " } }, false).scanlines"));
    }

    // They are the whole menu's: a template has them, a panel does not.
    [Theory]
    [InlineData("template", "30 30")]
    [InlineData("panel", "nothing 10")]
    public void A_whole_menu_kept_as_a_file_takes_them_along(string kind, string expected)
    {
        Assert.Equal(
            expected,
            Ask("(function () { var kept, took; kept = whatAFileSays(aPartToKeep({ scanlines: 30, panel: { left: 1, top: 2, width: 300, height: 200 } }, '" + kind + "', 0).text);"
                + " took = aDesignWithAPart({ scanlines: 10 }, kept, 'C:/kept').design; return (kept.scanlines || 'nothing') + ' ' + (took.scanlines || 'nothing'); }())"));

        Assert.Equal("20", Ask("aDesignWithAPart({}, whatAFileSays(aPartToKeep({ scanlines: 20 }, 'template', 0).text), 'C:/kept').design.scanlines"));
    }

    // ------------------------------------------------- how they are drawn

    [Theory]
    [InlineData("0.4", 2)]
    [InlineData("1", 2)]
    [InlineData("1.24", 2)]
    [InlineData("1.25", 3)]
    [InlineData("1.5", 3)]
    [InlineData("1.886", 4)]
    [InlineData("2", 4)]
    [InlineData("2.5", 5)]
    [InlineData("3", 6)]
    [InlineData("4", 8)]
    [InlineData("9", 8)]
    public void They_are_two_of_the_menus_own_pixels_apart_and_a_whole_number_of_the_screens(string size, int apart)
    {
        Assert.Equal(apart.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("howFarApartTheLinesAre(" + size + ")"));
    }

    [Fact]
    public void Every_picture_of_a_line_is_black_soft_at_its_edges_and_covers_half()
    {
        string[] pictures = Ask("A_LINE_AND_A_GAP.join(' ')").Split(' ');

        Assert.Equal(7, pictures.Length);

        for (int at = 0; at < pictures.Length; at++)
        {
            int apart = at + 2;
            (int wide, int high, byte[] rows) = ReadThePicture(Convert.FromBase64String(pictures[at]));

            Assert.Equal(0, high % apart);

            double covered = 0;

            for (int y = 0; y < high; y++)
            {
                double dark = 255 * (1 - Math.Cos(2 * Math.PI * (y % apart) / apart)) / 2;

                for (int x = 0; x < wide; x++)
                {
                    Assert.Equal(0, rows[(((y * wide) + x) * 2)]);
                    Assert.InRange(rows[(((y * wide) + x) * 2) + 1], dark - 1, dark + 1);
                }

                covered += rows[(y * wide * 2) + 1];
            }

            Assert.InRange(covered / high / 255, 0.499, 0.501);
        }
    }

    // A picture of grey and see-through, eight bits each and no filters,
    // which is all these are: grey, see-through, grey, see-through.
    private static (int Wide, int High, byte[] Rows) ReadThePicture(byte[] file)
    {
        int wide = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(16)), high = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(20));

        Assert.Equal<byte>([8, 4, 0, 0, 0], file[24..29]);

        int length = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(33));

        Assert.Equal("IDAT", Encoding.ASCII.GetString(file, 37, 4));

        using MemoryStream packed = new(file, 41, length);
        using ZLibStream unpacking = new(packed, CompressionMode.Decompress);
        using MemoryStream all = new();

        unpacking.CopyTo(all);

        byte[] each = all.ToArray();
        byte[] rows = new byte[wide * high * 2];

        Assert.Equal(((wide * 2) + 1) * high, each.Length);

        for (int y = 0; y < high; y++)
        {
            Assert.Equal(0, each[y * ((wide * 2) + 1)]);
            each.AsSpan((y * ((wide * 2) + 1)) + 1, wide * 2).CopyTo(rows.AsSpan(y * wide * 2));
        }

        return (wide, high, rows);
    }

    // A stage of three things, and the lines put among them.
    private const string AStage =
        "var held = ['pictures', 'border', 'picturesOnTop', 'panel'], made = null, within = null, DESIGNED = true; DISC = { look: {} }; DESIGN = null;"
        + " document = { createElement: function () { var one = { id: '', style: {}, appendChild: function (what) { this.firstChild = within = what; } }; made = made || one; return one; }, getElementById: function (id) {"
        + " if (id === 'lines') { return made && made.id === 'lines' ? made : null; } if (id === 'stage') { return { insertBefore: function (what, before) { var at; for (at = 0; at < held.length; at++) { if (held[at] === before.id) { held.splice(at, 0, what.id); return; } } } }; } return { id: id }; } };"
        + " function how() { var s = made && made.style, box = s, k; if (!s) { return 'none made'; } if (s.display !== 'block') { return s.display; } s = within ? within.style : s; if (!within || box.width !== '760px' || box.height !== '480px' || box.overflow !== 'hidden' || box.msTransform || s.msTransformOrigin !== '0 0') { return 'NOT CUT TO THE MENU'; } for (k = 0; k < A_LINE_AND_A_GAP.length; k++) { if (s.backgroundImage === 'url(data:image/png;base64,' + A_LINE_AND_A_GAP[k] + ')') { return s.width + ' by ' + s.height + ' at ' + box.opacity + ', ' + (s.msTransform || 'as it is') + ', ' + (k + 2) + ' apart'; } } return 'NO PICTURE'; }";

    [Fact]
    public void They_go_over_the_pictures_and_the_border_and_under_the_panel_and_what_is_on_top()
    {
        Assert.Equal(
            "none made | 760px by 480px at 0.4, as it is, 2 apart | pictures border lines picturesOnTop panel | none",
            Ask("(function () { var out = []; drawTheLines(); out.push(how()); DESIGN = { scanlines: 40 }; drawTheLines(); drawTheLines(); out.push(how()); out.push(held.join(' ')); DESIGN = { scanlines: 0 }; drawTheLines(); out.push(how()); return out.join(' | '); }())", AStage));
    }

    // Drawn small again by as much as the stage is drawn big, in a box as big
    // as the menu that cuts them off: this engine reckons how far a page can
    // slide by how big they are before that, and the arranging page could be
    // dragged 192 pixels aside, seen on the test machine, 25 December 2026.
    [Theory]
    [InlineData("1.25", "950px by 600px at 0.4, scale(0.8), 3 apart")]
    [InlineData("1.5", "1140px by 720px at 0.4, scale(0.6666666666666666), 3 apart")]
    [InlineData("2", "1520px by 960px at 0.4, scale(0.5), 4 apart")]
    [InlineData("0.6", "456px by 288px at 0.4, scale(1.6666666666666667), 2 apart")]
    [InlineData("1.886", "1434px by 906px at 0.4, scale(0.5302226935312831), 4 apart")]
    public void They_are_drawn_in_the_screens_pixels_whatever_size_the_menu_is(string size, string expected)
    {
        Assert.Equal(expected, Ask("(function () { DESIGN = { scanlines: 40 }; drawTheLines(); theLinesFollow(" + size + "); return how(); }())", AStage));

        // And they go on being, when the design changes at that size.
        Assert.Equal(expected.Replace("0.4,", "0.9,", StringComparison.Ordinal), Ask("(function () { theLinesFollow(" + size + "); DESIGN = { scanlines: 90 }; drawTheLines(); return how(); }())", AStage));
    }

    [Fact]
    public void Whatever_sizes_the_stage_tells_them()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string design = File.ReadAllText(TheMenusFiles.AsBuilt("design.js")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Only where design.js came: a disc nobody arranged has none of this.
        Assert.Contains("    if (DESIGNED) {\n        theLinesFollow(DRAWN_AT);\n    }\n", page, StringComparison.Ordinal);
        Assert.Contains("    theBarIsThere();\n    theWordsCastTheirShadows();\n    drawTheLines();\n", design, StringComparison.Ordinal);

        // Every line of the arranging page that draws the stage at a size has
        // it on the next.
        string[] lines = editor.Split('\n');
        int[] sized = [.. Enumerable.Range(0, lines.Length).Where(at => lines[at].Contains("stage.style.msTransform = ", StringComparison.Ordinal))];

        Assert.Equal(2, sized.Length);
        Assert.All(sized, at => Assert.StartsWith("theLinesFollow(", lines[at + 1].Trim(), StringComparison.Ordinal));
    }

    // ------------------------------------------------- the slider

    [Theory]
    [InlineData("0, 200", 0)]
    [InlineData("-40, 200", 0)]
    [InlineData("200, 200", 100)]
    [InlineData("950, 200", 100)]
    [InlineData("100, 200", 50)]
    [InlineData("104, 200", 50)]
    [InlineData("105, 200", 55)]
    [InlineData("5, 0", 0)]
    public void A_slider_says_where_it_is_pressed_a_step_at_a_time(string acrossAndWide, int says)
    {
        Assert.Equal(says.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("whereOnASlider(" + acrossAndWide + ", 100, 5)"));
    }

    [Fact]
    public void Dragging_it_draws_the_lines_as_it_goes_and_is_one_step_to_undo()
    {
        Assert.Equal(
            "held, 25%, drawn 25 25% 25% | 60% drawn 60 | let go, 60 and 1 to undo | nothing more, 1 to undo | back to none",
            Ask("(function () { var out = [], drew = 0, holds = 0, parts = {}, s = { childNodes: [{ style: {} }, { style: {} }, { style: {} }], setCapture: function () { holds++; }, releaseCapture: function () { holds--; edLetTheSliderGo(); }, getBoundingClientRect: function () { return { left: 100, right: 300 }; } };"
                + " DISC = { games: [{}], look: {} }; DESIGN = theDesignOf({ design: {} }, true); arranging.drawnInTheLook = edTheLookDrawn(); arranging.part = 'background'; el = function (id) { parts[id] = parts[id] || { style: {} }; return parts[id]; }; drawTheLines = function () { drew = DESIGN.scanlines; };"
                + " wearTheDesign = edDrawChosen = edDrawTools = edDrawTheOutside = edSave = edSay = edDrawLines = edDrawAGamesScreen = function () {}; edHowWideAButtonIs = function () { return arranging.cutFor; };"
                + " function at(x) { window = { event: { clientX: x } }; } at(150); edTakeTheSlider(s); out.push((holds ? 'held, ' : 'NOT HELD, ') + parts.edLinesSay.innerHTML + ', drawn ' + drew + ' ' + s.childNodes[1].style.width + ' ' + s.childNodes[2].style.left);"
                + " at(180); edDragTheSlider(); at(220); edDragTheSlider(); out.push(parts.edLinesSay.innerHTML + ' drawn ' + drew); edLetTheSliderGo(); out.push((holds ? 'STILL HELD' : 'let go') + ', ' + theDesign().scanlines + ' and ' + arranging.undo.length + ' to undo');"
                + " at(300); edDragTheSlider(); edLetTheSliderGo(); out.push((theDesign().scanlines === 60 ? 'nothing more' : 'MOVED') + ', ' + arranging.undo.length + ' to undo'); edUndo(); out.push('back to ' + (theDesign().scanlines || 'none')); return out.join(' | '); }())",
                "var document = {}, window = {}, screen = {}, picturesAreOn = '', ARRANGING = true, DISC = {};"));
    }

    [Theory]
    [InlineData(0, "none: minus grey, plus, reset grey, 0%")]
    [InlineData(5, "5%: minus, plus, reset, 5%")]
    [InlineData(100, "100%: minus, plus grey, reset, 100%")]
    public void Its_row_says_how_strong_and_goes_no_further_than_it_may(int strong, string expected)
    {
        foreach (string whole in new[] { "null", "{ width: 900, height: 600, across: 0.5, down: 0.5, zoom: 1, softPast: 1 }" })
        {
            Assert.Equal(
                expected,
                Ask("(function () { var html, row; function grey(words) { return row.indexOf('edB off\" href=\"#\" onclick=\"; return false;\">' + words + '<') >= 0 ? ' grey' : ''; } DISC = { games: [{}], look: {}, backgroundWhole: " + whole + ", design: { scanlines: " + strong + " } }; arranging.part = 'background';"
                    + " html = edBackgroundTools(); row = html.substring(html.indexOf('<label>Scanlines</label>')); row = row.substring(0, row.indexOf('edNote'));"
                    + " return /id=\"edLinesSay\">([^<]*)</.exec(row)[1] + ': minus' + grey('&#8211;') + ', plus' + grey('+') + ', reset' + grey('Reset') + ', ' + /edKnob\" style=\"left: (\\d+%)/.exec(row)[1]; }())",
                    "var document = {}, window = {}, screen = {}, picturesAreOn = '', ARRANGING = true, DISC = {}; function el() { return { currentStyle: {}, style: {} }; }"));
        }
    }

    [Fact]
    public void The_minus_the_plus_and_the_reset_change_it()
    {
        Assert.Equal(
            "5 10 5 0 0 | 100 100 | 0",
            Ask("(function () { var out = []; DISC = { games: [{}], look: {} }; arranging.part = 'background'; edDo = function (change) { change(theDesign()); };"
                + " function step(by) { edStep('background.scanlines', by); out.push(theDesign().scanlines); } step(5); step(5); step(-5); step(-5); step(-5); out.push('|'); DISC.design.scanlines = 98; step(5); step(5); out.push('|'); edReset('background.scanlines'); out.push(theDesign().scanlines); return out.join(' '); }())",
                "var document = {}, window = {}, screen = {}, picturesAreOn = '', ARRANGING = true, DISC = {};"));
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
