using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

using DiscWright.Menu;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// Any part of a menu kept as a file of its own and used in another menu, and
/// what stands between such a file and the machine it is opened on.
/// </summary>
/// <remarks>
/// <para>
/// The owner, 6 December 2026: "people should be able to search / upload all
/// parts of the menu not just the full templates", and "if people are going
/// to be uploading zips we should really start thinking about security in
/// general".
/// </para>
/// <para>
/// A part's file is text somebody else wrote. These run the page's own rules
/// under cscript, as the rest of the menu's are run, against files written to
/// do harm: to run as a script, to name a file outside their own folder, to
/// put a part off the stage, to be too big to finish reading.
/// </para>
/// </remarks>
public sealed class APartOfAMenuAsAFile : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwpart_" + Guid.NewGuid().ToString("N")[..8]);

    public APartOfAMenuAsAFile()
    {
        Directory.CreateDirectory(_folder);

        foreach (string script in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(Repository.File("src", "DiscWright.Menu", script), Path.Combine(_folder, script));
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

    // ------------------------------------------------ a file is read, never run

    [Fact]
    public void A_file_is_read_into_numbers_words_lists_and_things_with_names()
    {
        Assert.Equal(
            "{a:[1,-2.5,true,false,null,xA|],b:{c:#FFFFFF}}",
            Ask("""shown(whatAFileSays(' {"a": [1, -2.5, true, false, null, "x\\u0041|"],\r\n "b": {"c": "#FFFFFF"}} '))"""));
    }

    [Theory]
    [InlineData("""WScript.Echo(1)""")]
    [InlineData("""{a: 1}""")]
    [InlineData("""{"a": 1,}""")]
    [InlineData("""[1 2]""")]
    [InlineData("""{"a": function () { return 1; }}""")]
    [InlineData("""new ActiveXObject("WScript.Shell")""")]
    [InlineData("""{"a": 1} x""")]
    [InlineData("""{"a": (1)}""")]
    [InlineData("""{"a": 0x10}""")]
    [InlineData("""{"a": 1 + 1}""")]
    [InlineData("{\"a\": \"unfinished")]
    [InlineData("""{"a": 'single'}""")]
    [InlineData("// a comment\n{}")]
    [InlineData("")]
    public void Anything_that_is_not_plain_data_is_no_file_at_all(string file)
    {
        File.WriteAllText(Path.Combine(_folder, "given.txt"), file, new UTF8Encoding(false));

        Assert.Equal("null", Ask(TheFileGiven + "shown(whatAFileSays(given()))"));
    }

    [Fact]
    public void A_file_written_to_run_is_not_run()
    {
        // What reading a file by running it would do: this one leaves a file
        // behind to say it ran. The quick way to read a design in this
        // engine is eval, and that is exactly what a part from a stranger
        // must never meet.
        string ran = Path.Combine(_folder, "ran.txt");

        File.WriteAllText(
            Path.Combine(_folder, "given.txt"),
            "(function () { new ActiveXObject('Scripting.FileSystemObject').CreateTextFile('ran.txt', true).Close(); return { border: 'x.png' }; }())",
            new UTF8Encoding(false));

        Assert.Equal("null", Ask(TheFileGiven + "shown(whatAFileSays(given()))"));
        Assert.Equal(
            "That file is not a part of a menu or a template.",
            Ask(TheFileGiven + "aDesignWithAPart({}, whatAFileSays(given()), 'C:\\\\parts').refused"));
        Assert.False(File.Exists(ran));
    }

    [Fact]
    public void Nothing_that_reads_a_design_runs_one()
    {
        // No eval and nothing else that turns text into a running script,
        // in either file that ever holds a design somebody else may have written.
        foreach (string script in new[] { MenuWriter.TheScriptOfADesign(), MenuWriter.TheScriptThatArranges() })
        {
            string code = string.Join('\n', script.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));

            Assert.DoesNotMatch(new Regex(@"\beval\s*\(|new\s+Function\b|\bexecScript\b|setTimeout\s*\(\s*""|setInterval\s*\(\s*"""), code);
        }
    }

    [Fact]
    public void A_file_does_not_get_to_replace_what_every_thing_has()
    {
        Assert.Equal(
            "{kept:1}",
            Ask("""shown(whatAFileSays('{"toString": 1, "constructor": 2, "hasOwnProperty": 3, "__proto__": 4, "a b": 5, "kept": 1}'))"""));
    }

    [Theory]
    [InlineData("MOST_A_DESIGNS_FILE_HOLDS + 1", "null")]
    [InlineData("1000", "ok")]
    public void A_file_too_long_to_be_a_design_is_not_read(string length, string comes)
    {
        Assert.Equal(
            comes,
            Ask("(function () { var s = '\"'; while (s.length < " + length + " - 1) { s += 'aaaaaaaaaa'.substring(0, Math.min(10, " + length + " - 1 - s.length)); } s += '\"'; return whatAFileSays(s) === null ? 'null' : 'ok'; }())"));
    }

    [Fact]
    public void A_file_nested_without_end_or_with_a_thousand_of_something_is_not_read()
    {
        Assert.Equal("ok", Ask("whatAFileSays('[[[[[[[[1]]]]]]]]') === null ? 'null' : 'ok'"));
        Assert.Equal("null", Ask("whatAFileSays('[[[[[[[[[1]]]]]]]]]') === null ? 'null' : 'ok'"));
        Assert.Equal("ok null", Ask("(function () { var a = [], b; while (a.length < 100) { a.push(1); } b = a.concat([1]); return (whatAFileSays('[' + a.join(',') + ']') === null ? 'null' : 'ok') + ' ' + (whatAFileSays('[' + b.join(',') + ']') === null ? 'null' : 'ok'); }())"));
    }

    // ---------------------------------------------------- a part kept as a file

    private const string ADesign =
        "var D = { border: 'C:\\\\art\\\\stone.png', shaped: true, panel: { left: 10, top: 20, width: 200, height: 300 }, headingAlign: 'center',"
        + " buttons: { picture: 'C:\\\\art\\\\b.png', pictureLit: 'D:\\\\other\\\\b.png' }, corner: { left: 5, top: 6 }, windowButtons: { left: 600, top: 9 },"
        + " pictures: [{ file: 'C:\\\\x\\\\logo.png', left: 1, top: 2, width: 30, height: 40 }, { file: 'C:\\\\x\\\\leaf.png', left: 3, top: 4, width: 50, height: 60 }] };\n";

    [Theory]
    [InlineData("border", "{format:1,kind:border,border:stone.png,shaped:true}", "stone.png")]
    [InlineData("panel", "{format:1,kind:panel,panel:{left:10,top:20,width:200,height:300,colour:#060E11,opacity:58},headingAlign:center}", "")]
    [InlineData("buttons", "{format:1,kind:buttons,buttons:{height:38,gap:9,align:left,picture:b.png,pictureLit:b-2.png,colour:#122026,opacity:22,edge:#27353B}}", "b.png,b-2.png")]
    [InlineData("small-buttons", "{format:1,kind:small-buttons,corner:{left:5,top:6,column:false}}", "")]
    public void A_part_is_kept_with_its_own_lines_and_nothing_of_the_other_parts(string kind, string says, string pictures)
    {
        Assert.Equal(
            says + " [" + pictures + "]",
            Ask(ADesign + "var P = aPartToKeep(D, '" + kind + "');\n", "shown(whatAFileSays(P.text)) + ' [' + names(P.files) + ']'"));
    }

    [Fact]
    public void One_picture_is_kept_as_a_part_and_it_is_the_one_asked_for()
    {
        Assert.Equal(
            "{format:1,kind:picture,pictures:[{file:leaf.png,left:3,top:4,width:50,height:60}]} leaf.png",
            Ask(ADesign + "var P = aPartToKeep(D, 'picture', 1);\n", "shown(whatAFileSays(P.text)) + ' ' + names(P.files)"));
    }

    [Fact]
    public void A_whole_template_keeps_every_part_and_every_picture_by_its_name_alone()
    {
        string kept = Ask(ADesign + "var P = aPartToKeep(D, 'template');\n", "P.text.replace(/\\s+/g, ' ') + ' | ' + names(P.files)");

        Assert.StartsWith("{ \"format\": 1, \"kind\": \"template\", \"border\": \"stone.png\", \"shaped\": true, \"panel\": {", kept, StringComparison.Ordinal);
        Assert.Contains("\"windowButtons\": { \"left\": 600, \"top\": 9 }", kept, StringComparison.Ordinal);
        Assert.EndsWith(" | stone.png,b.png,b-2.png,logo.png,leaf.png", kept, StringComparison.Ordinal);

        // Nothing of where the pictures were on somebody's machine.
        Assert.DoesNotContain("C:", kept, StringComparison.Ordinal);
        Assert.DoesNotContain("art", kept.Replace("\"shaped\"", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void Two_pictures_with_one_name_are_kept_under_two_and_the_same_picture_twice_under_one()
    {
        Assert.Equal(
            "C:\\a\\b.png>b.png,D:\\z\\B.PNG>B-2.PNG",
            Ask(
                "var P = aPartToKeep({ buttons: { picture: 'C:\\\\a\\\\b.png', pictureLit: 'D:\\\\z\\\\B.PNG' }, pictures: [{ file: 'C:\\\\a\\\\b.png', left: 0, top: 0, width: 9, height: 9 }] }, 'template');\n",
                "(function () { var out = [], at; for (at = 0; at < P.files.length; at++) { out.push(P.files[at].from + '>' + P.files[at].as); } return out.join(','); }())"));
    }

    [Theory]
    [InlineData("border")]
    [InlineData("panel")]
    [InlineData("buttons")]
    [InlineData("small-buttons")]
    [InlineData("picture")]
    [InlineData("template")]
    public void A_part_that_is_as_the_menu_comes_is_nothing_to_keep(string kind)
    {
        Assert.Equal("null", Ask("shown(aPartToKeep({}, '" + kind + "', 0))"));
    }

    // ---------------------------------------------------- a part used in a menu

    private const string AMenu =
        "var M = { border: 'C:\\\\mine\\\\old.png', panel: { left: 400, top: 40, width: 300, height: 400 }, buttons: { height: 30 }, corner: { left: 1, top: 2 },"
        + " pictures: [{ file: 'C:\\\\mine\\\\mine.png', left: 0, top: 0, width: 10, height: 10 }] };\n";

    [Fact]
    public void A_border_from_a_file_changes_the_border_and_nothing_else()
    {
        Assert.Equal(
            "E:\\parts\\stone\\stone.png true | 400,40 30 1,2 C:\\mine\\mine.png | border | E:\\parts\\stone\\stone.png",
            Ask(
                AMenu + "var G = aDesignWithAPart(M, whatAFileSays('{\"format\": 1, \"kind\": \"border\", \"border\": \"stone.png\", \"shaped\": true}'), 'E:\\\\parts\\\\stone');\n",
                "G.design.border + ' ' + G.design.shaped + ' | ' + G.design.panel.left + ',' + G.design.panel.top + ' ' + G.design.buttons.height + ' ' + G.design.corner.left + ',' + G.design.corner.top + ' ' + G.design.pictures[0].file + ' | ' + G.kind + ' | ' + G.files.join(',')"));
    }

    [Fact]
    public void A_file_takes_only_what_its_kind_is_about_whatever_else_is_in_it()
    {
        // A border's file with a panel, buttons and pictures slipped in.
        Assert.Equal(
            "E:\\p\\new.png | 400,40 300x400 | 30 | 1",
            Ask(
                AMenu + "var G = aDesignWithAPart(M, whatAFileSays('{\"kind\": \"border\", \"border\": \"new.png\", \"panel\": {\"left\": 0, \"top\": 0, \"width\": 760, \"height\": 480}, \"buttons\": {\"height\": 64}, \"pictures\": [{\"file\": \"x.png\", \"left\": 0, \"top\": 0, \"width\": 9, \"height\": 9}]}'), 'E:\\\\p');\n",
                "G.design.border + ' | ' + G.design.panel.left + ',' + G.design.panel.top + ' ' + G.design.panel.width + 'x' + G.design.panel.height + ' | ' + G.design.buttons.height + ' | ' + G.design.pictures.length"));
    }

    [Fact]
    public void The_menu_handed_in_is_not_changed_by_looking()
    {
        Assert.Equal(
            "C:\\mine\\old.png 1",
            Ask(
                AMenu + "aDesignWithAPart(M, whatAFileSays('{\"kind\": \"template\", \"border\": \"t.png\"}'), 'E:\\\\p');\n",
                "M.border + ' ' + M.pictures.length"));
    }

    [Fact]
    public void A_picture_from_a_file_is_added_to_the_ones_there_are()
    {
        Assert.Equal(
            "2 C:\\mine\\mine.png E:\\p\\leaf.png 3,4 50x60",
            Ask(
                AMenu + "var G = aDesignWithAPart(M, whatAFileSays('{\"kind\": \"picture\", \"pictures\": [{\"file\": \"leaf.png\", \"left\": 3, \"top\": 4, \"width\": 50, \"height\": 60}]}'), 'E:\\\\p');\n",
                "G.design.pictures.length + ' ' + G.design.pictures[0].file + ' ' + G.design.pictures[1].file + ' ' + G.design.pictures[1].left + ',' + G.design.pictures[1].top + ' ' + G.design.pictures[1].width + 'x' + G.design.pictures[1].height"));
    }

    [Fact]
    public void A_twenty_first_picture_is_refused_and_said()
    {
        Assert.Equal(
            "This menu has twenty pictures already, which is as many as one holds.",
            Ask(
                "var M = { pictures: [] }; while (M.pictures.length < 20) { M.pictures.push({ file: 'C:\\\\m\\\\p.png', left: 0, top: 0, width: 9, height: 9 }); }\n"
                    + "var G = aDesignWithAPart(M, whatAFileSays('{\"kind\": \"picture\", \"pictures\": [{\"file\": \"leaf.png\", \"left\": 3, \"top\": 4, \"width\": 50, \"height\": 60}]}'), 'E:\\\\p');\n",
                "G.refused"));
    }

    [Fact]
    public void A_template_is_the_whole_menu_and_what_it_leaves_out_is_as_the_menu_comes()
    {
        // And a file that says no kind is a template: every design file
        // before parts was one.
        Assert.Equal(
            "E:\\t\\t.png null null null 0 template",
            Ask(
                AMenu + "var G = aDesignWithAPart(M, whatAFileSays('{\"format\": 1, \"border\": \"t.png\"}'), 'E:\\\\t');\n",
                "G.design.border + ' ' + shown(G.design.panel) + ' ' + shown(G.design.buttons) + ' ' + shown(G.design.corner) + ' ' + G.design.pictures.length + ' ' + G.kind"));
    }

    [Theory]
    [InlineData("..\\evil.png")]
    [InlineData("..\\..\\Windows\\evil.png")]
    [InlineData("C:\\Windows\\evil.png")]
    [InlineData("\\\\server\\share\\evil.png")]
    [InlineData("sub/evil.png")]
    [InlineData("sub\\evil.png")]
    [InlineData("file:///C:/evil.png")]
    [InlineData("http://example.invalid/evil.png")]
    [InlineData("evil.exe")]
    [InlineData("evil.png.exe")]
    [InlineData("evil.hta")]
    [InlineData("evil..png")]
    [InlineData("evil.png:stream")]
    [InlineData("evil\"x.png")]
    [InlineData("evil'x.png")]
    [InlineData("evil<x>.png")]
    [InlineData("")]
    public void A_part_names_a_picture_beside_itself_or_no_picture(string name)
    {
        // The border, a button's picture and a placed picture: each the
        // only thing its file holds, so each file comes to nothing.
        string said = System.Text.Json.JsonSerializer.Serialize(name);

        Assert.Equal(
            "That file says it is a part of a menu, but the part is not in it.",
            AskOfAFile("{\"kind\": \"border\", \"border\": " + said + "}", "aDesignWithAPart({}, whatAFileSays(given()), 'E:\\\\p').refused"));

        Assert.Equal(
            "That file says it is a part of a menu, but the part is not in it.",
            AskOfAFile(
                "{\"kind\": \"picture\", \"pictures\": [{\"file\": " + said + ", \"left\": 0, \"top\": 0, \"width\": 9, \"height\": 9}]}",
                "aDesignWithAPart({}, whatAFileSays(given()), 'E:\\\\p').refused"));

        Assert.Equal(
            "[] []",
            AskOfAFile(
                "{\"kind\": \"buttons\", \"buttons\": {\"picture\": " + said + ", \"pictureLit\": " + said + "}}",
                "(function () { var g = aDesignWithAPart({}, whatAFileSays(given()), 'E:\\\\p'); return '[' + g.design.buttons.picture + '] [' + g.design.buttons.pictureLit + ']'; }())"));
    }

    [Theory]
    [InlineData("stone.png")]
    [InlineData("Stone Border (2).PNG")]
    [InlineData("b.jpeg")]
    public void And_a_picture_named_by_its_name_alone_is_taken_from_beside_the_file(string name)
    {
        // The other half of the test above: it refuses for the name, not for everything.
        Assert.Equal(
            @"E:\p\" + name,
            AskOfAFile("{\"kind\": \"border\", \"border\": " + System.Text.Json.JsonSerializer.Serialize(name) + "}", "aDesignWithAPart({}, whatAFileSays(given()), 'E:\\\\p').design.border"));
    }

    [Fact]
    public void A_part_from_a_file_is_kept_on_the_stage_like_any_design()
    {
        Assert.Equal(
            "0,0 760x480 #060E11 100 | 64 30 left #122026 | 730,450",
            Ask(
                "var G = aDesignWithAPart({}, whatAFileSays('{\"panel\": {\"left\": -500, \"top\": 99999, \"width\": 1e9, \"height\": 4000, \"colour\": \"red; background: url(x)\", \"opacity\": 900},"
                    + " \"buttons\": {\"height\": 5000, \"gap\": 77, \"align\": \"sideways\", \"colour\": \"expression(alert(1))\"}, \"corner\": {\"left\": 9999, \"top\": 9999}}'), 'E:\\\\p');\n",
                "G.design.panel.left + ',' + G.design.panel.top + ' ' + G.design.panel.width + 'x' + G.design.panel.height + ' ' + G.design.panel.colour + ' ' + G.design.panel.opacity + ' | ' + G.design.buttons.height + ' ' + G.design.buttons.gap + ' ' + G.design.buttons.align + ' ' + G.design.buttons.colour + ' | ' + G.design.corner.left + ',' + G.design.corner.top"));
    }

    [Theory]
    [InlineData("""{"format": 2, "border": "t.png"}""", "That was made by a newer DiscWright than this one.")]
    [InlineData("""{"format": "soon", "border": "t.png"}""", "That was made by a newer DiscWright than this one.")]
    [InlineData("""[1, 2]""", "That file is not a part of a menu or a template.")]
    [InlineData("""12""", "That file is not a part of a menu or a template.")]
    [InlineData("""{"format": 1}""", "That template arranges nothing.")]
    [InlineData("""{"kind": "buttons", "border": "t.png"}""", "That file says it is a part of a menu, but the part is not in it.")]
    public void A_file_that_cannot_be_used_says_why(string file, string why)
    {
        File.WriteAllText(Path.Combine(_folder, "given.txt"), file, new UTF8Encoding(false));

        Assert.Equal(why, Ask(TheFileGiven + "aDesignWithAPart({}, whatAFileSays(given()), 'E:\\\\p').refused"));
    }

    [Theory]
    [InlineData("123", "123")]
    [InlineData(" 40 ", "40")]
    [InlineData("-50", "-50")]
    [InlineData("12.5", "12.5")]
    [InlineData("abc", "77")]
    [InlineData("", "77")]
    [InlineData("   ", "77")]
    [InlineData("12px", "77")]
    [InlineData("1e9", "77")]
    [InlineData("0x10", "77")]
    [InlineData("Infinity", "77")]
    [InlineData("12345678", "77")]
    public void What_is_typed_into_a_box_for_a_number_is_a_number_or_changes_nothing(string typed, string comesTo)
    {
        // Letters typed into "top" threw the panel to the top of the menu:
        // seen on the VM, with the pointer and the keyboard.
        Assert.Equal(comesTo, Ask($"String(aNumberTyped('{typed}', 77))"));
    }

    [Fact]
    public void What_was_kept_comes_back_as_it_was_from_wherever_it_is_put()
    {
        // Kept from one machine's folders and used from another's.
        string cameBack = Ask(
            ADesign + "var P = aPartToKeep(D, 'template');\nvar G = aDesignWithAPart({}, whatAFileSays(P.text), 'E:\\\\shared\\\\stone');\n",
            "theDesignWritten(G.design).replace(/\\s+/g, ' ')");

        string asItWas = Ask(
            ADesign,
            "theDesignWritten(theDesignOf({ design: D }, true)).replace(/\\s+/g, ' ')");

        Assert.Equal(
            asItWas
                .Replace(@"C:\\art\\", @"E:\\shared\\stone\\", StringComparison.Ordinal)
                .Replace(@"D:\\other\\b.png", @"E:\\shared\\stone\\b-2.png", StringComparison.Ordinal)
                .Replace(@"C:\\x\\", @"E:\\shared\\stone\\", StringComparison.Ordinal),
            cameBack);
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>A file's text handed to the page's rules without passing through a script's quotes.</summary>
    private const string TheFileGiven =
        "function given() { var s = new ActiveXObject('ADODB.Stream'), t; s.Type = 2; s.Charset = 'utf-8'; s.Open(); s.LoadFromFile('given.txt'); t = s.ReadText(); s.Close(); return t; }\n";

    private string Ask(string expression) => Ask(string.Empty, expression);

    /// <summary>What an expression comes to when given() is this file's text.</summary>
    private string AskOfAFile(string file, string expression)
    {
        File.WriteAllText(Path.Combine(_folder, "given.txt"), file, new UTF8Encoding(false));

        return Ask(TheFileGiven, expression);
    }

    /// <summary>What an expression comes to under cscript, after some lines of setting up.</summary>
    private string Ask(string before, string expression)
    {
        // An expression that begins with a function's declaration is setting up too.
        if (before.Length == 0 && expression.StartsWith(TheFileGiven, StringComparison.Ordinal))
        {
            before = TheFileGiven;
            expression = expression[TheFileGiven.Length..];
        }

        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\" src=\"asked.js\" />\n</job>\n",
            new UTF8Encoding(false));

        // In a file of its own, so that nothing in it has to get past a job's markup.
        File.WriteAllText(
            Path.Combine(_folder, "asked.js"),
            "function shown(o) { var k, out = []; if (o === null) { return \"null\"; } if (o === undefined) { return \"undefined\"; } if (typeof o !== \"object\") { return String(o); }\n"
                + "  if (o instanceof Array) { for (k = 0; k < o.length; k++) { out.push(shown(o[k])); } return \"[\" + out.join(\",\") + \"]\"; }\n"
                + "  for (k in o) { out.push(k + \":\" + shown(o[k])); } return \"{\" + out.join(\",\") + \"}\"; }\n"
                + "function names(files) { var out = [], at; for (at = 0; at < files.length; at++) { out.push(files[at].as); } return out.join(\",\"); }\n"
                + before
                + "WScript.Echo(" + expression + ");\n",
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
