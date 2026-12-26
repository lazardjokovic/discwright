using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

using DiscWright.Core;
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
            File.Copy(TheMenusFiles.AsBuilt(script), Path.Combine(_folder, script));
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
    public void Every_word_of_a_menu_can_be_renamed_and_the_file_keeps_it()
    {
        // "Copy and play" has spaces in it, and the file dropped what it was renamed to.
        string words = string.Join(", ", MenuDesign.WordsAMenuSays.Select((own, at) => $"'{own}': 'Word {at}'"));
        string all = string.Join(",", MenuDesign.WordsAMenuSays.Select((own, at) => $"{own}=Word {at}"));
        string said = " return (function (w) { var out = [], i; for (i = 0; i < WORDS_A_MENU_SAYS.length; i++) { out.push(WORDS_A_MENU_SAYS[i] + '=' + w[WORDS_A_MENU_SAYS[i]]); } return out.join(','); }";

        Assert.Equal(all, Ask("(function () { var d = theDesignOf({ design: { words: { " + words + " } } }, true);"
            + said + "(whatAFileSays(theDesignWritten(d)).words)); }())"));

        foreach (string kind in (string[])["template", "buttons"])
        {
            Assert.Equal(all, Ask("(function () { var d = theDesignOf({ design: { words: { " + words + " } } }, true);"
                + said + "(aDesignWithAPart({}, whatAFileSays(aPartToKeep(d, '" + kind + "', 0).text), 'C:/kept').design.words)); }())"));
        }
    }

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
            Ask("""shown(whatAFileSays('{"toString": 1, "constructor": 2, "hasOwnProperty": 3, "__proto__": 4, "a-b": 5, " a": 6, "a  b": 7, "a ": 8, "kept": 1}'))"""));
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
    [InlineData("""{"format": 5, "border": "t.png"}""", "That was made by a newer DiscWright than this one.")]
    [InlineData("""{"format": 4.5, "border": "t.png"}""", "That was made by a newer DiscWright than this one.")]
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

    // ------------------------------------------- icons, the heading and the rest

    private const string ADesignWithSmallParts =
        "var I = { corner: { left: 5, top: 6 }, panel: { left: 10, top: 20, width: 200, height: 300 }, heading: { left: 30, top: 40, width: 300 },"
        + " actions: { left: 50, top: 400, width: 130, row: true }, icons: { sound: { picture: 'C:\\\\art\\\\s.png', pictureLit: 'C:\\\\art\\\\lit\\\\s.png',"
        + " pictureOff: 'C:\\\\art\\\\off.png', size: 36, left: 100, top: 200 }, close: { picture: 'C:\\\\art\\\\x.png' }, open: { left: 7, top: 8 } } };\n";

    [Theory]
    [InlineData(
        "icons",
        "{format:1,kind:icons,icons:{sound:{picture:s.png,pictureLit:s-2.png,pictureOff:off.png,size:36},close:{picture:x.png,pictureLit:,pictureOff:,size:0}}}",
        "s.png,s-2.png,off.png,x.png")]
    [InlineData(
        "small-buttons",
        "{format:1,kind:small-buttons,corner:{left:5,top:6,column:false},icons:{sound:{left:100,top:200},open:{left:7,top:8}}}",
        "")]
    [InlineData(
        "panel",
        "{format:1,kind:panel,panel:{left:10,top:20,width:200,height:300,colour:#060E11,opacity:58},heading:{left:30,top:40,width:300},actions:{left:50,top:400,width:130,row:true}}",
        "")]
    public void A_set_of_icons_is_what_they_wear_and_where_they_sit_goes_with_the_row(string kind, string says, string pictures)
    {
        // Somebody's icons, used in another menu, must not move a button of it.
        Assert.Equal(
            says + " [" + pictures + "]",
            Ask(ADesignWithSmallParts + "var P = aPartToKeep(I, '" + kind + "');\n", "shown(whatAFileSays(P.text)) + ' [' + names(P.files) + ']'"));
    }

    [Fact]
    public void A_template_keeps_what_each_small_button_wears_and_where_it_sits()
    {
        Assert.Contains(
            "icons:{sound:{picture:s.png,pictureLit:s-2.png,pictureOff:off.png,size:36,left:100,top:200},open:{left:7,top:8},close:{picture:x.png,pictureLit:,pictureOff:,size:0}}",
            Ask(ADesignWithSmallParts + "var P = aPartToKeep(I, 'template');\n", "shown(whatAFileSays(P.text))"),
            StringComparison.Ordinal);
    }

    private const string AMenuWithSmallParts =
        "var M = { corner: { left: 1, top: 2 }, heading: { left: 1, top: 1, width: 100 },"
        + " icons: { sound: { picture: 'C:\\\\mine\\\\old.png', left: 300, top: 300 }, check: { left: 9, top: 9 } } };"
        + " var G = aDesignWithAPart(M, whatAFileSays(given()), 'E:\\\\p');";

    [Fact]
    public void A_set_of_icons_dresses_the_buttons_and_moves_none_of_them()
    {
        Assert.Equal(
            @"{sound:{picture:E:\p\s.png,pictureLit:E:\p\sl.png,pictureOff:,size:40,left:300,top:300},"
            + @"check:{picture:,pictureLit:,pictureOff:,size:0,left:9,top:9},close:{picture:E:\p\x.png,pictureLit:,pictureOff:,size:0}}"
            + @" {left:1,top:2,column:false} E:\p\s.png,E:\p\sl.png,E:\p\x.png",
            AskOfAFile(
                """{"kind": "icons", "icons": {"sound": {"picture": "s.png", "pictureLit": "sl.png", "size": 40, "left": 1, "top": 1}, "close": {"picture": "x.png"}, "open": {"left": 5, "top": 5}}, "corner": {"left": 700, "top": 400}}""",
                "(function () { " + AMenuWithSmallParts + " return shown(G.design.icons) + ' ' + shown(G.design.corner) + ' ' + G.files.join(','); }())"));
    }

    [Fact]
    public void The_small_buttons_file_puts_each_where_it_says_and_dresses_none()
    {
        // The one it does not name goes back in the row wearing what it wore,
        // and one that then says nothing is gone. The window's own two are
        // not the row's to place, and no picture is taken from this kind.
        Assert.Equal(
            @"{sound:{picture:C:\mine\old.png,pictureLit:,pictureOff:,size:0},open:{picture:,pictureLit:,pictureOff:,size:0,left:5,top:6}}"
            + " {left:40,top:50,column:true} []",
            AskOfAFile(
                """{"kind": "small-buttons", "corner": {"left": 40, "top": 50, "column": true}, "icons": {"open": {"left": 5, "top": 6, "picture": "evil.png"}, "close": {"left": 1, "top": 1}}}""",
                "(function () { " + AMenuWithSmallParts + " return shown(G.design.icons) + ' ' + shown(G.design.corner) + ' [' + G.files.join(',') + ']'; }())"));
    }

    [Fact]
    public void A_panels_file_brings_where_the_heading_and_the_rest_sit_and_no_other_kind_does()
    {
        Assert.Equal(
            "{left:30,top:40,width:300} {left:50,top:400,width:130,row:true}",
            AskOfAFile(
                """{"kind": "panel", "panel": {"left": 10, "top": 20, "width": 200, "height": 300}, "heading": {"left": 30, "top": 40, "width": 300}, "actions": {"left": 50, "top": 400, "width": 130, "row": true}}""",
                "(function () { " + AMenuWithSmallParts + " return shown(G.design.heading) + ' ' + shown(G.design.actions); }())"));

        // A panel that kept its heading inside puts this menu's back inside.
        Assert.Equal(
            "null null",
            AskOfAFile(
                """{"kind": "panel", "panel": {"left": 10, "top": 20, "width": 200, "height": 300}}""",
                "(function () { " + AMenuWithSmallParts + " return shown(G.design.heading) + ' ' + shown(G.design.actions); }())"));

        Assert.Equal(
            "{left:1,top:1,width:100} null",
            AskOfAFile(
                """{"kind": "border", "border": "b.png", "heading": {"left": 30, "top": 40, "width": 300}, "actions": {"left": 50, "top": 400, "width": 130}, "icons": {"sound": {"picture": "s.png", "left": 1, "top": 1}}}""",
                "(function () { " + AMenuWithSmallParts + " return shown(G.design.heading) + ' ' + shown(G.design.actions) + (G.design.icons.sound.picture.indexOf('mine') > 0 ? '' : ' DRESSED'); }())"));
    }

    [Fact]
    public void Where_Exit_sits_goes_with_the_panel_and_with_no_other_kind()
    {
        const string AMenuWithExitMoved = "var M = { exit: { left: 5, top: 5, width: 90 } }; var G = aDesignWithAPart(M, whatAFileSays(given()), 'E:\\\\p');";

        Assert.Equal(
            "{left:600,top:430,width:110}",
            AskOfAFile(
                """{"kind": "panel", "panel": {"left": 10, "top": 20, "width": 200, "height": 300}, "exit": {"left": 600, "top": 430, "width": 110}}""",
                "(function () { " + AMenuWithExitMoved + " return shown(G.design.exit); }())"));

        // A panel whose Exit stayed with the others puts this menu's back with them.
        Assert.Equal(
            "null",
            AskOfAFile(
                """{"kind": "panel", "panel": {"left": 10, "top": 20, "width": 200, "height": 300}}""",
                "(function () { " + AMenuWithExitMoved + " return shown(G.design.exit); }())"));

        // A border that says where Exit goes is not listened to.
        Assert.Equal(
            "{left:5,top:5,width:90}",
            AskOfAFile(
                """{"kind": "border", "border": "b.png", "exit": {"left": 600, "top": 430, "width": 110}}""",
                "(function () { " + AMenuWithExitMoved + " return shown(G.design.exit); }())"));

        // Kept: with the panel and with a whole template, and with nothing else.
        const string Moved = "var I = { panel: { left: 10, top: 20, width: 200, height: 300 }, corner: { left: 5, top: 6 }, exit: { left: 600, top: 430, width: 110 } };\n";

        Assert.Contains("exit:{left:600,top:430,width:110}", Ask(Moved + "var P = aPartToKeep(I, 'panel');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);
        Assert.Contains("exit:{left:600,top:430,width:110}", Ask(Moved + "var P = aPartToKeep(I, 'template');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);
        Assert.DoesNotContain("exit", Ask(Moved + "var P = aPartToKeep(I, 'small-buttons');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_install_bar_goes_with_the_panel_and_a_whole_template_and_with_no_other_kind()
    {
        // It sits over the message, and the message goes with the panel.
        const string Coloured = "var I = { panel: { left: 10, top: 20, width: 200, height: 300 }, buttons: { colour: '#102030' }, progress: { fill: '#7a5a2e', track: '#e8d9b0', height: 8, round: true } };\n";
        const string Said = "progress:{fill:#7A5A2E,track:#E8D9B0,height:8,round:true}";

        Assert.Contains(Said, Ask(Coloured + "var P = aPartToKeep(I, 'panel');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);
        Assert.Contains(Said, Ask(Coloured + "var P = aPartToKeep(I, 'template');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);
        Assert.DoesNotContain("progress", Ask(Coloured + "var P = aPartToKeep(I, 'buttons');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);

        // The bar alone, with nothing else arranged, is still something to keep.
        Assert.Contains(Said, Ask("var P = aPartToKeep({ progress: { fill: '#7a5a2e', track: '#e8d9b0', height: 8, round: true } }, 'template');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);

        // Taken from a panel's file and from a template, and a template of the bar alone is one.
        const string AMenuWithABar = "var M = { progress: { fill: '#111111' } }; var G = aDesignWithAPart(M, whatAFileSays(given()), 'E:\\\\p');";

        Assert.Equal(
            "{fill:#7A5A2E,track:#1A2429,height:4,round:false}",
            AskOfAFile(
                """{"kind": "panel", "panel": {"left": 10, "top": 20, "width": 200, "height": 300}, "progress": {"fill": "#7a5a2e"}}""",
                "(function () { " + AMenuWithABar + " return shown(G.design.progress); }())"));
        Assert.Equal(
            "{fill:#00BEC8,track:#E8D9B0,height:10,round:false}",
            AskOfAFile(
                """{"kind": "template", "progress": {"track": "#e8d9b0", "height": 10}}""",
                "(function () { " + AMenuWithABar + " return String(G.refused) + shown(G.design.progress); }())").Replace("undefined", string.Empty, StringComparison.Ordinal));

        // A panel that says nothing of the bar puts this menu's back as it comes.
        Assert.Equal(
            "null",
            AskOfAFile(
                """{"kind": "panel", "panel": {"left": 10, "top": 20, "width": 200, "height": 300}}""",
                "(function () { " + AMenuWithABar + " return shown(G.design.progress); }())"));

        // The buttons' file that says a bar is not listened to: this menu keeps its own.
        Assert.Equal(
            "{fill:#111111,track:#1A2429,height:4,round:false}",
            AskOfAFile(
                """{"kind": "buttons", "buttons": {"colour": "#102030"}, "progress": {"fill": "#7a5a2e"}}""",
                "(function () { " + AMenuWithABar + " return shown(G.design.progress); }())"));
    }

    [Fact]
    public void Where_the_list_sits_goes_with_the_panel_and_with_no_other_kind()
    {
        const string AMenuWithTheListMoved = "var M = { list: { left: 5, top: 5, width: 90, height: 100 } }; var G = aDesignWithAPart(M, whatAFileSays(given()), 'E:\\\\p');";

        Assert.Equal(
            "{left:300,top:80,width:220,height:250}",
            AskOfAFile(
                """{"kind": "panel", "panel": {"left": 10, "top": 20, "width": 200, "height": 300}, "list": {"left": 300, "top": 80, "width": 220, "height": 250}}""",
                "(function () { " + AMenuWithTheListMoved + " return shown(G.design.list); }())"));

        // A panel whose list stayed inside puts this menu's back inside.
        Assert.Equal(
            "null",
            AskOfAFile(
                """{"kind": "panel", "panel": {"left": 10, "top": 20, "width": 200, "height": 300}}""",
                "(function () { " + AMenuWithTheListMoved + " return shown(G.design.list); }())"));

        // A border that says where the list goes is not listened to.
        Assert.Equal(
            "{left:5,top:5,width:90,height:100}",
            AskOfAFile(
                """{"kind": "border", "border": "b.png", "list": {"left": 300, "top": 80, "width": 220, "height": 250}}""",
                "(function () { " + AMenuWithTheListMoved + " return shown(G.design.list); }())"));

        // A template of nothing but where the list is arranges something.
        Assert.Equal(
            "{left:300,top:80,width:220,height:250}",
            AskOfAFile(
                """{"kind": "template", "list": {"left": 300, "top": 80, "width": 220, "height": 250}}""",
                "(function () { " + AMenuWithTheListMoved + " return G.refused || shown(G.design.list); }())"));

        // Kept: with the panel and with a whole template, and with nothing else.
        const string Moved = "var I = { panel: { left: 10, top: 20, width: 200, height: 300 }, corner: { left: 5, top: 6 }, list: { left: 300, top: 80, width: 220, height: 250 } };\n";

        Assert.Contains("list:{left:300,top:80,width:220,height:250}", Ask(Moved + "var P = aPartToKeep(I, 'panel');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);
        Assert.Contains("list:{left:300,top:80,width:220,height:250}", Ask(Moved + "var P = aPartToKeep(I, 'template');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);
        Assert.DoesNotContain("list", Ask(Moved + "var P = aPartToKeep(I, 'small-buttons');\n", "shown(whatAFileSays(P.text))"), StringComparison.Ordinal);

        // A list alone, with no panel arranged, is still something to keep with the panel.
        Assert.Contains(
            "list:{left:300,top:80,width:220,height:250}",
            Ask("var I = { list: { left: 300, top: 80, width: 220, height: 250 } };\nvar P = aPartToKeep(I, 'panel');\n", "P ? shown(whatAFileSays(P.text)) : 'nothing kept'"),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"kind": "icons", "icons": {"sound": {"picture": "..\\x.png"}}}""")]
    [InlineData("""{"kind": "icons", "icons": {"sound": {"picture": "C:\\Windows\\x.png"}}}""")]
    [InlineData("""{"kind": "icons", "icons": {"sound": {"picture": "x.hta"}}}""")]
    [InlineData("""{"kind": "icons", "icons": {"rocket": {"picture": "x.png"}}}""")]
    [InlineData("""{"kind": "icons", "icons": {"sound": {"pictureLit": "x.png", "left": 1, "top": 1}}}""")]
    [InlineData("""{"kind": "icons", "icons": "all"}""")]
    public void A_set_of_icons_that_names_no_picture_beside_itself_is_refused(string file)
    {
        Assert.Equal(
            "That file says it is a part of a menu, but the part is not in it.",
            AskOfAFile(file, "aDesignWithAPart({}, whatAFileSays(given()), 'E:\\\\p').refused"));
    }

    [Fact]
    public void An_icons_other_faces_are_looked_for_beside_the_file_too()
    {
        Assert.Equal(
            @"{picture:E:\p\x.png,pictureLit:,pictureOff:,size:0}",
            AskOfAFile(
                """{"kind": "icons", "icons": {"sound": {"picture": "x.png", "pictureLit": "..\\lit.png", "pictureOff": "\\\\server\\share\\off.png"}}}""",
                "shown(aDesignWithAPart({}, whatAFileSays(given()), 'E:\\\\p').design.icons.sound)"));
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

    // -------------------------------------------- a file says when it is newer

    [Theory]
    [InlineData("{}", "1")]
    [InlineData("null", "1")]
    [InlineData("{ panel: { left: 10, top: 10, width: 200, height: 300 }, list: { left: 20, top: 90, width: 180, height: 200 } }", "1")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 100, top: 100, width: 60, height: 40 }] }", "1")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 100, top: 100, width: 60, height: 40, opacity: 100, turned: 0, flipAcross: false, flipDown: false }] }", "1")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 0, top: 0, width: 760, height: 480 }] }", "1")]
    [InlineData("{ bar: { left: 700, top: 96, height: 300 } }", "2")]
    [InlineData("{ line: { left: 20, top: 420, width: 300 } }", "2")]
    [InlineData("{ listOfAGame: { left: 20, top: 90, width: 180, height: 100 } }", "2")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 100, top: 100, width: 60, height: 40, opacity: 60 }] }", "2")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 100, top: 100, width: 60, height: 40, turned: 90 }] }", "2")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 100, top: 100, width: 60, height: 40, flipAcross: true }] }", "2")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 100, top: 100, width: 60, height: 40, flipDown: true }] }", "2")]
    [InlineData("{ pictures: [{ file: 'a.png', left: -1, top: 100, width: 60, height: 40 }] }", "2")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 100, top: -1, width: 60, height: 40 }] }", "2")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 701, top: 100, width: 60, height: 40 }] }", "2")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 100, top: 441, width: 60, height: 40 }] }", "2")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 100, top: 100, width: 60, height: 40 }, { file: 'b.png', left: 1, top: 1, width: 9, height: 9, turned: 15 }] }", "2")]
    [InlineData("{ rounded: 12 }", "3")]
    [InlineData("{ onAGame: { lineIn: 'corner' } }", "3")]
    [InlineData("{ fade: true }", "3")]
    [InlineData("{ progress: { fill: '#112233', track: '#000000', height: 6 } }", "1")]
    [InlineData("{ buttons: { height: 38, words: '', lit: '', litWidth: 1, pushed: false } }", "1")]
    [InlineData("{ buttons: { words: '#FFB000' } }", "3")]
    [InlineData("{ buttons: { lit: '#FF3060' } }", "3")]
    [InlineData("{ buttons: { litWidth: 3 } }", "3")]
    [InlineData("{ buttons: { pushed: true } }", "3")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 1, top: 1, width: 60, height: 40, turned: 5 }, { file: 'a.png', left: 1, top: 1, width: 60, height: 40, onTop: true }] }", "3")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 1, top: 1, width: 60, height: 40, shownOn: 'list' }] }", "3")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 1, top: 1, width: 60, height: 40, shownOn: 'game', game: 'Harbour' }] }", "4")]
    [InlineData("{ pictures: [{ file: 'a.png', left: 1, top: 1, width: 60, height: 40, shownOn: 'game' }] }", "1")]
    [InlineData("{ bar: { left: 700, top: 96, height: 300 }, pictures: [{ file: 'a.png', left: 1, top: 1, width: 60, height: 40, shownOn: 'games' }] }", "3")]
    public void A_design_needs_a_newer_format_only_for_what_an_older_app_did_not_know(string design, string format)
    {
        // The same rule as MenuDesign.TheFormatItNeeds, case for case.
        Assert.Equal(format, Ask("String(theFormatADesignNeeds(" + design + "))"));
    }

    [Theory]
    [InlineData("{ panel: { left: 10, top: 10, width: 200, height: 300 } }", "template", "1")]
    [InlineData("{ panel: { left: 10, top: 10, width: 200, height: 300 }, bar: { left: 700, top: 96, height: 300, width: 12 } }", "template", "2")]
    [InlineData("{ panel: { left: 10, top: 10, width: 200, height: 300 }, bar: { left: 700, top: 96, height: 300, width: 12 } }", "panel", "2")]
    [InlineData("{ panel: { left: 10, top: 10, width: 200, height: 300 }, line: { left: 20, top: 420, width: 300 } }", "panel", "2")]
    [InlineData("{ panel: { left: 10, top: 10, width: 200, height: 300 }, bar: { left: 700, top: 96, height: 300, width: 12 }, border: 'C:\\\\art\\\\b.png' }", "border", "1")]
    [InlineData("{ pictures: [{ file: 'C:\\\\art\\\\a.png', left: 100, top: 100, width: 60, height: 40, turned: 90 }] }", "picture", "2")]
    [InlineData("{ pictures: [{ file: 'C:\\\\art\\\\a.png', left: 100, top: 100, width: 60, height: 40 }] }", "picture", "1")]
    public void A_part_kept_as_a_file_says_2_only_when_that_part_needs_it(string design, string kind, string format)
    {
        // A border kept out of a menu with a moved bar is still a file 2.1.0
        // opens: the bar is not in it.
        Assert.Equal(format, Ask("String(whatAFileSays(aPartToKeep(" + design + ", '" + kind + "', 0).text).format)"));
    }

    [Fact]
    public void The_design_the_page_saves_says_which_it_needs()
    {
        Assert.Equal("1", Ask("String(whatAFileSays(theDesignWritten({ panel: { left: 10, top: 10, width: 200, height: 300 } })).format)"));
        Assert.Equal("2", Ask("String(whatAFileSays(theDesignWritten({ bar: { left: 700, top: 96, height: 300, width: 12 } })).format)"));
    }

    [Fact]
    public void A_file_that_says_2_is_used_with_what_it_holds()
    {
        Assert.Equal(
            "undefined 700,96",
            AskOfAFile(
                """{"format": 2, "kind": "panel", "panel": {"left": 10, "top": 10, "width": 200, "height": 300}, "bar": {"left": 700, "top": 96, "height": 300, "width": 12}}""",
                "(function () { var G = aDesignWithAPart({}, whatAFileSays(given()), 'E:\\\\p'); return String(G.refused) + ' ' + (G.design && G.design.bar ? G.design.bar.left + ',' + G.design.bar.top : 'no bar'); }())"));
    }

    [Theory]
    [InlineData("template")]
    [InlineData("buttons")]
    public void The_buttons_letters_ring_and_push_go_out_to_a_file_and_come_back(string kind)
    {
        // Kept in the design and on the disc, and left out of every file a
        // part or a template was kept in, both ways.
        Assert.Equal(
            "3 #FFB000 #FF3060 3 true",
            Ask("(function () { var K = aPartToKeep({ buttons: { height: 40, words: '#FFB000', lit: '#FF3060', litWidth: 3, pushed: true } }, '" + kind + "', 0), S = whatAFileSays(K.text), B = aDesignWithAPart({}, S, 'E:\\\\p').design.buttons;"
                + " return [S.format, B.words, B.lit, B.litWidth, B.pushed].join(' '); }())"));
    }

    [Theory]
    [InlineData("template", "undefined")]
    [InlineData("panel", "undefined")]
    [InlineData("template", "true")]
    public void The_two_screens_places_go_out_to_a_file_and_come_back_the_main_menus_first(string kind, string gameInFront)
    {
        // Kept while a game's screen is in sight or not, a file has the main
        // menu's in front. Here 500 is the main menu's and 20 the games'.
        string front = gameInFront == "true" ? "20" : "500", waits = gameInFront == "true" ? "500" : "20";

        Assert.Equal(
            "file 500 20 undefined | back 500 20 undefined",
            Ask("(function () { var D = { panel: { left: " + front + ", top: 0, width: 200, height: 400 }, onAGame: { panel: { left: " + waits + ", top: 0, width: 200, height: 400 } }, gameInFront: " + gameInFront + " };"
                + " var S = whatAFileSays(aPartToKeep(D, '" + kind + "', 0).text), B = aDesignWithAPart({}, S, 'E:\\\\p').design;"
                + " return 'file ' + [S.panel.left, S.onAGame.panel.left, String(S.gameInFront)].join(' ') + ' | back ' + [B.panel.left, B.onAGame.panel.left, String(B.gameInFront)].join(' '); }())"));
    }

    [Fact]
    public void A_panel_kept_from_a_menu_with_one_set_of_places_puts_the_two_screens_together()
    {
        Assert.Equal(
            "40 undefined",
            Ask("(function () { var S = whatAFileSays(aPartToKeep({ panel: { left: 40, top: 0, width: 200, height: 400 } }, 'panel', 0).text);"
                + " var B = aDesignWithAPart({ panel: { left: 20, top: 0, width: 200, height: 400 }, onAGame: { panel: { left: 500, top: 0, width: 200, height: 400 } }, gameInFront: true }, S, 'E:\\\\p').design;"
                + " return B.panel.left + ' ' + String(B.onAGame); }())"));
    }

    [Theory]
    [InlineData("panel", "file undefined undefined | 7,8 3,4 on 70 | 1,2 5,6")]
    [InlineData("template", "file 50 30 | 50,60 30,40 on 70 | none none")]
    public void A_panels_file_leaves_the_small_buttons_and_a_template_brings_them(string kind, string said)
    {
        Assert.Equal(
            said,
            Ask("(function () { function P(l) { return { left: l, top: 0, width: 200, height: 400 }; } function c(d) { return d.corner ? d.corner.left + ',' + d.corner.top : 'none'; } function i(d) { return d.icons && d.icons.sound ? d.icons.sound.left + ',' + d.icons.sound.top : 'none'; }"
                + " var K = { panel: P(500), onAGame: { panel: P(70), corner: { left: 50, top: 60 }, icons: { sound: { left: 30, top: 40 } } } };"
                + " var N = { panel: P(20), corner: { left: 1, top: 2 }, icons: { sound: { left: 5, top: 6 } }, onAGame: { panel: P(9), corner: { left: 7, top: 8 }, icons: { sound: { left: 3, top: 4 } } } };"
                + " var S = whatAFileSays(aPartToKeep(K, '" + kind + "', 0).text), B = aDesignWithAPart(N, S, 'E:\\\\p').design;"
                + " return 'file ' + (S.onAGame.corner ? S.onAGame.corner.left : 'undefined') + ' ' + (S.onAGame.icons ? S.onAGame.icons.sound.left : 'undefined') + ' | ' + c(B.onAGame) + ' ' + i(B.onAGame) + ' on ' + B.onAGame.panel.left + ' | ' + c(B) + ' ' + i(B); }())"));
    }

    [Fact]
    public void A_file_of_where_the_small_buttons_sit_puts_them_there_on_both_screens()
    {
        Assert.Equal(
            "90 80 90 80",
            Ask("(function () { var S = whatAFileSays(aPartToKeep({ corner: { left: 90, top: 10 }, icons: { sound: { left: 80, top: 9 } } }, 'small-buttons', 0).text);"
                + " var B = aDesignWithAPart({ corner: { left: 1, top: 2 }, onAGame: { corner: { left: 7, top: 8 } } }, S, 'E:\\\\p').design;"
                + " return [B.corner.left, B.icons.sound.left, B.onAGame.corner.left, B.onAGame.icons.sound.left].join(' '); }())"));
    }

    [Fact]
    public void Another_part_leaves_both_screens_places_as_they_were()
    {
        Assert.Equal(
            "500 20 undefined",
            Ask("(function () { var S = whatAFileSays(aPartToKeep({ buttons: { height: 50 } }, 'buttons', 0).text);"
                + " var B = aDesignWithAPart({ panel: { left: 20, top: 0, width: 200, height: 400 }, onAGame: { panel: { left: 500, top: 0, width: 200, height: 400 } }, gameInFront: true }, S, 'E:\\\\p').design;"
                + " return [B.panel.left, B.onAGame.panel.left, String(B.gameInFront)].join(' '); }())"));
    }

    [Fact]
    public void Buttons_that_never_said_any_of_it_are_kept_as_they_always_were()
    {
        Assert.Equal(
            "1 undefined undefined undefined undefined",
            Ask("(function () { var S = whatAFileSays(aPartToKeep({ buttons: { height: 40 } }, 'buttons', 0).text), B = S.buttons; return [S.format, String(B.words), String(B.lit), String(B.litWidth), String(B.pushed)].join(' '); }())"));
    }

    [Theory]
    [InlineData("\"fade\": true")]
    [InlineData("\"bar\": {\"left\": 700, \"top\": 96, \"height\": 300}")]
    public void A_template_that_holds_only_one_thing_still_arranges_something(string holds)
    {
        Assert.Equal(
            "undefined",
            AskOfAFile("{\"format\": 3, \"kind\": \"template\", " + holds + "}", "String(aDesignWithAPart({}, whatAFileSays(given()), 'E:\\\\p').refused)"));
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
