using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace DiscWright.Tests;

/// <summary>
/// The arranging tools in groups, each part's choices in a box with its
/// heading on its edge. xniwo, discwright#98, 8 December 2026: "Using simple
/// borders around text for a group of functions".
/// </summary>
/// <remarks>
/// The rule that makes the groups runs under cscript. What the tools write
/// and how a group is drawn are held by their text, since nothing here has a
/// screen. That every heading is in a box of its own and every row sits where
/// it sat before was measured in the real mshta on the test machine, for
/// every part chosen.
/// </remarks>
public sealed partial class TheToolsInGroups : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwgroups_" + Guid.NewGuid().ToString("N")[..8]);

    public TheToolsInGroups()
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

    private const string Open = "<div class=\"edGroup\">";

    // ------------------------------------------------------------ the rule

    [Theory]
    [InlineData("")]
    [InlineData("<h2>Arrange the menu</h2>")]
    [InlineData("<h2>Arrange the menu</h2><div class=\"edNote\">Take hold of a part.</div>")]
    [InlineData("<div class=\"edRow\"><a class=\"edB\" href=\"#\">Undo</a></div>")]
    public void Without_a_heading_nothing_is_put_in_a_group(string given)
    {
        Assert.Equal(given, Grouped(given));
    }

    [Fact]
    public void Each_heading_and_what_follows_it_up_to_the_next_is_one_group_and_what_comes_first_is_outside()
    {
        Assert.Equal(
            "<h2>A</h2><div>n</div>"
                + Open + "<h3>One</h3><div>1</div><div>2</div></div>"
                + Open + "<h3>Two</h3><div>3</div></div>",
            Grouped("<h2>A</h2><div>n</div><h3>One</h3><div>1</div><div>2</div><h3>Two</h3><div>3</div>"));
    }

    [Fact]
    public void A_heading_first_leaves_nothing_outside_and_one_last_is_a_group_of_its_own()
    {
        Assert.Equal(Open + "<h3>One</h3><div>1</div></div>", Grouped("<h3>One</h3><div>1</div>"));
        Assert.Equal("<div>0</div>" + Open + "<h3>Last</h3></div>", Grouped("<div>0</div><h3>Last</h3>"));
        Assert.Equal(Open + "<h3>A</h3></div>" + Open + "<h3>B</h3></div>", Grouped("<h3>A</h3><h3>B</h3>"));
    }

    [Fact]
    public void A_heading_is_found_only_as_the_tools_write_one()
    {
        // A heading's own words, and a file's name with its brackets turned
        // into words as edFileName writes it, open no group.
        string given = "<h3>Pictures &lt;h3&gt;</h3><div class=\"edFile\">a&lt;h3&gt;b.png</div><div>h3</div>";

        Assert.Equal(Open + given + "</div>", Grouped(given));
    }

    public static TheoryData<int> HowManyHeadings() => [0, 1, 2, 3, 4, 5, 6, 9];

    [Theory]
    [MemberData(nameof(HowManyHeadings))]
    public void Every_heading_is_in_a_group_of_its_own_every_group_is_closed_and_nothing_is_lost(int headings)
    {
        StringBuilder given = new("<h2>Arrange the menu</h2><div class=\"edNote\">first</div>");

        for (int at = 0; at < headings; at++)
        {
            given.Append(CultureInfo.InvariantCulture, $"<h3>Part {at}</h3>");

            for (int row = 0; row <= at % 3; row++)
            {
                given.Append(CultureInfo.InvariantCulture, $"<div class=\"edRow\"><a class=\"edB\" href=\"#\">{at}.{row}</a></div>");
            }
        }

        string grouped = Grouped(given.ToString());

        Assert.Equal(headings, Count(grouped, Open));
        Assert.Equal(headings, Count(grouped, Open + "<h3>"));
        Assert.Equal(Count(grouped, "<div"), Count(grouped, "</div>"));
        Assert.Equal(given.ToString(), Ungrouped(grouped, headings));
    }

    // ------------------------------------------------- what the tools write

    [Fact]
    public void The_tools_are_written_in_their_groups()
    {
        string tools = Between(Editor, "function edDrawTools()", "\n}\n");

        Assert.Contains("el(\"edParts\").innerHTML = says + edTheOfferOfTheWayRound() + inGroups(edTheRestOf(edThePartsTools())) + edThePanelsWayBack();\n        el(\"edTools\").innerHTML = inGroups(edTheRestOf(edTheChosensTools()));", tools, StringComparison.Ordinal);
        Assert.Contains("+ says + edTheOfferOfTheWayRound()\n        + inGroups(edTheRestOf(arranging.tab === \"parts\" ? edThePartsTools() : edTheChosensTools()))", tools, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_heading_the_tools_write_begins_what_it_is_added_by_and_closes_there()
    {
        // inGroups splits at the heading, so a heading written in the middle
        // of something else would cut that thing in two. Every one is the
        // start of what is added, and its words close in the same line.
        // The two that split at headings already written write none themselves.
        string code = Editor.Replace(Between(Editor, "function inGroups(", "\n}\n"), "", StringComparison.Ordinal)
            .Replace(Between(Editor, "function withoutThoseOut(", "\n}\n"), "", StringComparison.Ordinal);
        int headings = Count(code, "<h3>");
        MatchCollection begun = BegunByAHeading().Matches(code);

        Assert.True(headings >= 8, $"Only {headings} headings were found, which is fewer than the tools write.");
        Assert.Equal(headings, begun.Count);
    }

    [Fact]
    public void The_tick_for_small_buttons_a_disc_lacks_says_so_plainly()
    {
        // xniwo, discwright#98, 20 December 2026: "Show the ones this disc has
        // not" could say what it shows. Not "missing", which reads as a fault.
        Assert.Contains("edB(\"Show the unused ones\", \"edShowTheOthers(\" + !on + \")\", on)", Editor, StringComparison.Ordinal);
        Assert.Contains("tick Show the unused ones, under The small buttons", Editor, StringComparison.Ordinal);
        Assert.DoesNotContain("Show the ones this disc has not", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void No_heading_is_written_without_words()
    {
        Assert.DoesNotContain("<h3>&nbsp;</h3>", Editor, StringComparison.Ordinal);
        Assert.DoesNotContain("<h3></h3>", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void The_menus_parts_come_first_then_the_checks_and_last_the_whole_menu()
    {
        string parts = Between(Editor, "function edThePartsTools()", "\n}\n");

        AssertInOrder(parts, "html += \"<h3>Its parts</h3>\";", "edAddPicture()", "html += edWhatTheStripLeaves();", "html += edChecks();",
            "html += \"<h3>The whole menu</h3>\";", "edUseAFile()", "edKeepAsAFile('template')", "edOpenTheArtwork()", "edStartAgain()");

        // How the menu is looked at is in the strip, which never scrolls.
        AssertInOrder(Between(Editor, "function edUndoRedoAndTryIt()", "\n}\n"), "edUndo()", "edRedo()", "edTryIt()");
        AssertInOrder(Between(Editor, "function edTheStrip()", "\n}\n"), "edTheScreens()", "edHowTheScreensArePlaced()", "edTheGridsTools()", "edTheMessagesTools()", "edUndoRedoAndTryIt()");
        Assert.Equal(1, Count(Editor, "<h3>While arranging</h3>"));
        Assert.Equal(1, Count(Editor, "<h3>The whole menu</h3>"));
    }

    [Fact]
    public void A_part_nobody_has_touched_is_as_shown()
    {
        // xniwo, 12 December 2026: "as it comes" and "as they come" beside a
        // part read as something still on its way. Nothing the page shows
        // says either any more, and the four parts that are neither in the
        // panel nor out of it say "as shown".
        string tools = Between(Editor, "function edEachPartListed(", "\n}\n");

        Assert.DoesNotContain("\"as it comes\"", Editor, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"as they come\"", Editor, StringComparison.OrdinalIgnoreCase);

        // The buttons that put a part back said it too, and were missed the
        // first time: seen on the test machine on 14 December 2026, on the
        // small buttons' tools. Each is lit while its part is untouched, so
        // it says what the part's row says then.
        Assert.Contains("edB(\"As shown\", \"edDo(function (d) { d.panel = null; })\", false, !design.panel)", Editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"As shown\", \"edDo(function (d) { d.buttons = null; })\", false, !design.buttons)", Editor, StringComparison.Ordinal);
        // The small buttons' own colours go back with their place: lit while they
        // are coloured, it would say "As shown" of something that is not.
        Assert.Contains("edB(\"As shown\", \"edDo(function (d) { d.corner = null; d.smallButtons = null; })\", false, !design.corner && !design.smallButtons)", Editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"As shown\", \"edDo(function (d) { d.windowButtons = null; })\", false, !design.windowButtons)", Editor, StringComparison.Ordinal);
        Assert.Contains("edB(\"As shown\", \"edIconAsItComes('\" + name + \"')\"", Editor, StringComparison.Ordinal);

        Assert.Contains("edPartRow(\"panel\", \"Panel\", design.panel ? \"\" : \"as shown\");", tools, StringComparison.Ordinal);
        Assert.Contains("edPartRow(\"buttons\", \"Buttons\", design.buttons ? \"\" : \"as shown\");", tools, StringComparison.Ordinal);
        // Given colours of their own they have been touched, wherever they stand.
        Assert.Contains("edPartRow(\"corner\", \"Small buttons\", design.corner || design.smallButtons ? \"\" : \"as shown\");", tools, StringComparison.Ordinal);
        Assert.Contains("edPartRow(\"windowButtons\", \"Close and minimise\", design.windowButtons ? \"\" : \"as shown\");", tools, StringComparison.Ordinal);
    }

    // -------------------------------------------------- how a group is drawn

    [Fact]
    public void Everything_in_a_group_sits_exactly_where_it_sat_before()
    {
        string css = Editor;
        Match group = TheGroup().Match(css);
        Match rows = TheRowsInAGroup().Match(css);
        Match parts = ThePartsInAGroup().Match(css);
        Match fileOf = TheFileInAGroup().Match(css);

        Assert.True(group.Success && rows.Success && parts.Success && fileOf.Success, "A group's rules are not all there.");

        int right = Number(group, 2), left = Number(group, 3), edge = Number(group, 4);

        // What a row came in by before, from each side, which is still the
        // rule outside a group.
        Match row = Regex.Match(css, @"""\.edRow \{ margin: \d+px (\d+)px;");
        Match note = Regex.Match(css, @"""\.edNote \{ margin: \d+px (\d+)px;");
        Match part = Regex.Match(css, @"""\.edPart \{ display: block; padding: \d+px (\d+)px;");
        Match file = Regex.Match(css, @"""\.edFileOf \{ margin: -?\d+px (\d+)px \d+px (\d+)px;");

        Assert.Equal(14, Number(row, 1));
        Assert.Equal(14, Number(note, 1));
        Assert.Equal(14, Number(part, 1));

        Assert.Equal(Number(row, 1), left + edge + Number(rows, 1));
        Assert.Equal(Number(row, 1), right + edge + Number(rows, 2));
        Assert.Equal(Number(note, 1), left + edge + Number(rows, 1));
        Assert.Equal(Number(part, 1), left + edge + Number(parts, 1));
        Assert.Equal(Number(part, 1), right + edge + Number(parts, 2));
        Assert.Equal(Number(file, 2), left + edge + Number(fileOf, 1));
        Assert.Equal(Number(file, 1), right + edge + Number(rows, 2));
    }

    [Fact]
    public void A_heading_sits_on_its_boxs_edge_on_the_tools_own_colour_with_room_above_it()
    {
        Match heading = TheHeading().Match(Editor);
        Match group = TheGroup().Match(Editor);
        Match tools = Regex.Match(Editor, @"""#edTools, #edParts \{ position: absolute;[^""]*background: (#[0-9A-F]{6});");

        Assert.True(heading.Success && group.Success && tools.Success, "The heading's rule is not there as written.");

        int up = Number(heading, 1), high = Number(heading, 3), edge = Number(group, 4), above = Number(group, 1);

        // Its middle on the edge: half its height up, and the edge's own.
        Assert.Equal(-(high / 2 + edge), up);

        // On the colour behind the tools, so the edge does not run through
        // its words.
        Assert.Equal(tools.Groups[1].Value, heading.Groups[2].Value);

        // And clear of whatever is above the box.
        Assert.True(above > -up + 4, $"A box {above} below the last leaves {above + up} above a heading raised {-up}.");
    }

    [Fact]
    public void A_heading_is_as_wide_as_its_words_and_still_a_block_of_its_own()
    {
        Match heading = TheHeading().Match(Editor);

        Assert.True(heading.Success);
        Assert.Contains("display: table;", heading.Value, StringComparison.Ordinal);
        Assert.DoesNotContain("border-top", heading.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void The_box_of_the_parts_stands_out_and_no_other_does()
    {
        // xniwo, discwright#98, 28 December 2026: the parts are what a menu is
        // arranged by, and their box looked like every other.
        Assert.Equal("<div class=\"edGroup edOfParts\"><h3>Its parts</h3><div>1</div></div>" + Open + "<h3>The whole menu</h3><div>Its parts</div></div>",
            Grouped("<h3>Its parts</h3><div>1</div><h3>The whole menu</h3><div>Its parts</div>"));
        Assert.Equal(1, Count(Editor, "\"<h3>Its parts</h3>\""));

        // A part chosen is the bright yellow, and the bar is not, so neither
        // is taken for the other. Written after what every box has, or that
        // would win.
        string chosen = Regex.Match(Editor, @"\.edOfParts \.edPart\.on \{ background: (#[0-9A-F]{6});").Groups[1].Value;
        string bar = Regex.Match(Editor, @"\.edOfParts h3 \{ display: block;[^}]*background: (#[0-9A-F]{6});").Groups[1].Value;

        Assert.Equal("#FFD24A", chosen);
        Assert.Equal("#C8A951", bar);
        AssertInOrder(Editor, ".edGroup h3 {", ".edOfParts h3 {");
        AssertInOrder(Editor, ".edGroup {", ".edOfParts {");
    }

    [Fact]
    public void Nothing_about_groups_is_written_into_the_menu_or_its_design()
    {
        foreach (string each in new[] { "menu.js", "design.js", "menu.hta.template" })
        {
            string text = File.ReadAllText(TheMenusFiles.AsBuilt(each));

            Assert.DoesNotContain("edGroup", text, StringComparison.Ordinal);
            Assert.DoesNotContain("inGroups", text, StringComparison.Ordinal);
        }
    }

    // -------------------------------------------------------------- helpers

    [GeneratedRegex(@"html \+?= ""<h3>[^\n]*?</h3>""[;,]")]
    private static partial Regex BegunByAHeading();

    // Its top, right and left margins, and its edge.
    [GeneratedRegex(@"""\.edGroup \{ margin: (\d+)px (\d+)px \d+px (\d+)px; padding: [^;]*; border: (\d+)px solid #[0-9A-F]{6};[^""]*""")]
    private static partial Regex TheGroup();

    [GeneratedRegex(@"""\.edGroup \.edRow, \.edGroup \.edNote \{ margin-left: (\d+)px; margin-right: (\d+)px; \}""")]
    private static partial Regex TheRowsInAGroup();

    [GeneratedRegex(@"""\.edGroup \.edPart \{ padding-left: (\d+)px; padding-right: (\d+)px; \}""")]
    private static partial Regex ThePartsInAGroup();

    [GeneratedRegex(@"""\.edGroup \.edFileOf \{ margin-left: (\d+)px; \}""")]
    private static partial Regex TheFileInAGroup();

    [GeneratedRegex(@"""\.edGroup h3 \{ display: table; position: relative; top: (-?\d+)px;[^""]*background: (#[0-9A-F]{6});""\s*\+ "" font-size: 12px; line-height: (\d+)px;[^""]*\}""")]
    private static partial Regex TheHeading();

    private static int Number(Match match, int group) => int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);

    private static int Count(string text, string what)
    {
        int found = 0, at = 0;

        while ((at = text.IndexOf(what, at, StringComparison.Ordinal)) >= 0)
        {
            found++;
            at += what.Length;
        }

        return found;
    }

    // What was given, from what inGroups made of it: every group's opening
    // and the closing that ends it taken out again.
    private static string Ungrouped(string grouped, int headings)
    {
        string text = grouped;

        for (int at = 0; at < headings; at++)
        {
            int open = text.IndexOf(Open, StringComparison.Ordinal);
            int next = text.IndexOf(Open, open + Open.Length, StringComparison.Ordinal);
            int close = (next < 0 ? text.Length : next) - "</div>".Length;

            Assert.Equal("</div>", text.Substring(close, "</div>".Length));
            text = text[..open] + text[(open + Open.Length)..close] + text[(close + "</div>".Length)..];
        }

        return text;
    }

    private static void AssertInOrder(string text, params string[] each)
    {
        int last = -1;

        foreach (string one in each)
        {
            int at = text.IndexOf(one, StringComparison.Ordinal);

            Assert.True(at > last, $"`{one}` is not where it belongs, after what comes before it.");
            last = at;
        }
    }

    private static string Between(string text, string from, string to)
    {
        int start = text.IndexOf(from, StringComparison.Ordinal);

        Assert.True(start >= 0, $"No `{from}`.");

        int end = text.IndexOf(to, start + from.Length, StringComparison.Ordinal);

        Assert.True(end >= 0, $"No `{to}` after `{from}`.");

        return text[start..end];
    }

    private string Grouped(string html) => Ask("inGroups(" + Js(html) + ")");

    private static string Js(string text) => "\"" + text.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";

    // It stands on one line after the colour's box and Any..., and "As the
    // look" and "As heading" ran a pixel out of the tools in a browser with
    // wider letters. These were measured there, so a new one is too.
    [Fact]
    public void What_leaving_a_colour_out_is_called_is_short_enough_for_its_line()
    {
        string said = Ask(
            "(function () { var parts = ['panel', 'buttons', 'list', 'heading', 'actions', 'exit', 'line', 'bar', 'corner'], out = [], at, each, rows;"
                + " for (at = 0; at < parts.length; at++) { rows = theRowsAPartHas(parts[at], { buttons: {}, gamesButtons: {}, smallButtons: {}, line: {}, bar: {}, progress: {} }).colours;"
                + " for (each = 0; each < rows.length; each++) { if (rows[each].without) { out.push(rows[each].without); } } } return out.join('|'); }())");

        Assert.Contains("As shown", said, StringComparison.Ordinal);
        Assert.All(said.Split('|'), words => Assert.True(words is "As shown" or "As buttons" or "No line", words + " has not been measured"));
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        // The answer is written to a file rather than echoed, so what a
        // console makes of the characters in it does not come into it.
        string answer = Path.Combine(_folder, "answer.txt");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n"
                + "    var out = new ActiveXObject(\"Scripting.FileSystemObject\").CreateTextFile(\"answer.txt\", true, true);\n"
                + "    out.Write(String(" + expression + "));\n    out.Close();\n  </script>\n</job>\n",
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

        return File.ReadAllText(answer, Encoding.Unicode);
    }
}
