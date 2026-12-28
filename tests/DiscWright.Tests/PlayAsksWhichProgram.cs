using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Play, on a game whose download is two: which of its programs, asked. What
/// GOG's own file says is read off a real folder, and nothing is started.
/// </summary>
public sealed class PlayAsksWhichProgram : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwprograms_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _game;

    public PlayAsksWhichProgram()
    {
        _game = Path.Combine(_folder, "Castle");
        Directory.CreateDirectory(Path.Combine(_folder, "disc", "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_game, "Extreme"));

        foreach (string program in (string[])["Castle.exe", "Setup.exe", @"Extreme\Castle Extreme.exe"])
        {
            File.WriteAllText(Path.Combine(_game, program), "a program");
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

    private const string TheGame = """{"category": "game", "isPrimary": true, "name": "Castle", "path": "Castle.exe", "type": "FileTask"}""";

    private const string TheOther = """{"category": "game", "name": "Castle Extrême", "path": "Extreme\\Castle Extreme.exe", "arguments": "-hd \"1\"", "type": "FileTask"}""";

    private const string WhatIsNotAGame =
        """{"category": "tool", "name": "Settings", "path": "Setup.exe", "type": "FileTask"}, {"category": "document", "name": "Manual", "path": "Castle.exe", "type": "FileTask"}, {"category": "document", "link": "http://example.com", "name": "Support", "type": "URLTask"}""";

    private void GogSays(string tasks, string number = "1207659061", string game = "1207659061") =>
        File.WriteAllText(
            Path.Combine(_game, $"goggame-{number}.info"),
            $$"""{"buildId": "1", "clientId": "2", "gameId": "{{number}}", "language": "English", "languages": ["en-US"], "name": "Castle", "playTasks": [{{tasks}}], "rootGameId": "{{game}}", "version": 1}""");

    private const string AMachineStoodInFor =
        "function el(id) { return document.getElementById(id); }\n"
        + "var started = [];\n"
        + "startIt = function (what, from, args) { started.push(String(what).substring(HERE.length) + ' | ' + String(from).substring(HERE.length) + ' | ' + (args || '')); return el.wrong || null; };\n"
        + "whereTheGameIs = function () { return el.where; };\n"
        + "function onScreen() { return el('whereScreen').style.display === 'block' ? 'asking' : 'game'; }\n"
        + "function rows() { var said = [], at; for (at = choosing.from; at < choosing.from + choosing.many; at++) { said.push(el('program' + at).innerText); } return said.join(' / '); }\n";

    [Fact]
    public void Two_games_in_one_download_are_asked_about_and_the_one_pressed_starts()
    {
        GogSays(TheOther + ", " + WhatIsNotAGame + ", " + TheGame);

        string[] went = OnThePage(
            "doTheThing(); out.push(onScreen() + ': ' + el('whereHeadline').innerText + '. ' + el('whereSays').innerText + ' ' + rows());\n"
            + "out.push([el('whereGo').style.display, el('whereChange').style.display, el('whichOnes').style.display].join());\n"
            + "out.push(String(started.length));\n"
            + "playThisProgram(1); out.push(started.join());\n");

        Assert.Equal(
            [
                // The one GOG starts first, though its file names it last.
                "asking: Play. Castle has 2 programs. Which one? Castle / Castle Extrême",
                "none,none,block",
                "0",

                // As after any Play: the menu has no further part in it.
                "close",
                """\Extreme\Castle Extreme.exe | \Extreme | -hd "1" """.TrimEnd(),
            ],
            went);
    }

    [Fact]
    public void The_one_that_always_started_is_started_as_it_always_was()
    {
        GogSays(TheGame + ", " + TheOther);

        // GOG's registry says more than its file does: the folder and what
        // is passed to it.
        string[] went = OnThePage("doTheThing(); playThisProgram(0); out.push(started.join()); out.push(onScreen());\n");

        Assert.Equal(["close", @"\Castle.exe |  | -registry", "game"], went);
    }

    [Fact]
    public void Cancel_starts_nothing_and_leaves_the_page_as_it_was()
    {
        GogSays(TheGame + ", " + TheOther);

        string[] went = OnThePage(
            "doTheThing(); whereCancel(); out.push([onScreen(), started.length, choosing.asking, el('whereGo').style.display + el('whereChange').style.display, el('whichOnes').style.display].join());\n"

            // A press that arrives late does nothing.
            + "playThisProgram(0); out.push(String(started.length));\n"
            + "doTheThing(); out.push(onScreen() + ' ' + rows());\n");

        Assert.Equal(["game,0,false,,none", "0", "asking Castle / Castle Extrême"], went);
    }

    [Fact]
    public void The_question_survives_a_check_of_the_disc_that_ends_while_it_is_up()
    {
        GogSays(TheGame + ", " + TheOther);

        string[] went = OnThePage("doTheThing(); el('whereHeadline').innerText = 'another page'; whatIsAskedIsDrawnAgain(); out.push(el('whereHeadline').innerText + ' ' + rows() + ' ' + el('whereGo').style.display);\n");

        Assert.Equal(["Play Castle / Castle Extrême none"], went);
    }

    [Fact]
    public void One_that_will_not_start_is_said_and_the_menu_stays()
    {
        GogSays(TheGame + ", " + TheOther);

        string[] went = OnThePage("el.wrong = 'That would not start.'; doTheThing(); playThisProgram(1); out.push(onScreen() + ' ' + alerts.join());\n");

        Assert.Equal(["game That would not start."], went);
    }

    public static TheoryData<string, string> NothingToAsk => new()
    {
        { "one game, its settings and its papers", TheGame + ", " + WhatIsNotAGame },
        { "the same program twice", TheGame + ", " + TheGame.Replace("\"isPrimary\": true, ", string.Empty, StringComparison.Ordinal) },
        { "one that GOG hides", TheGame + ", " + TheOther.Replace("{\"category\"", "{\"isHidden\": true, \"category\"", StringComparison.Ordinal) },
        { "one that is not there", TheGame + ", " + TheOther.Replace("Castle Extreme.exe", "Gone.exe", StringComparison.Ordinal) },
        { "one above the folder", TheGame + ", " + TheOther.Replace("Extreme\\\\Castle", "..\\\\Castle\\\\Extreme\\\\Castle", StringComparison.Ordinal) },
        { "one on another drive", TheGame + ", " + TheOther.Replace("Extreme\\\\Castle Extreme.exe", "C:\\\\Windows\\\\notepad.exe", StringComparison.Ordinal) },
        { "one started above the folder", TheGame + ", " + TheOther.Replace("{\"category\"", "{\"workingDir\": \"..\", \"category\"", StringComparison.Ordinal) },
        { "one with no name", TheGame + ", " + TheOther.Replace("Castle Extrême", string.Empty, StringComparison.Ordinal) },
        { "nothing at all", string.Empty },
        { "a file that is broken", "{{{" },
    };

    [Theory]
    [MemberData(nameof(NothingToAsk))]
    public void With_one_thing_to_start_Play_starts_it_and_asks_nothing(string because, string tasks)
    {
        GogSays(tasks);

        string[] went = OnThePage("doTheThing(); out.push(onScreen() + ' ' + started.join());\n");

        Assert.True(went.SequenceEqual(["close", @"game \Castle.exe |  | -registry"]), because + ": " + string.Join(" / ", went));
    }

    // What GOG's own files say, as they were on 28 December 2026.
    [Theory]
    [InlineData(
        "Stronghold Crusader Extreme HD",
        """{"category": "game", "compatibilityFlags": "WIN7RTM", "isPrimary": true, "languages": ["*"], "name": "Stronghold Crusader Extreme HD", "path": "Stronghold_Crusader_Extreme.EXE", "type": "FileTask"}, {"category": "document", "languages": ["en-US"], "link": "http://www.gog.com/support/stronghold_crusader", "name": "Support", "type": "URLTask"}, {"compatibilityFlags": "WIN7RTM", "icon": "goggame-1207658713.ico", "languages": ["*"], "name": "Stronghold Crusader HD", "path": "Stronghold Crusader.exe", "type": "FileTask"}""",
        "Stronghold Crusader Extreme HD, Stronghold Crusader HD")]
    [InlineData(
        "Return to Castle Wolfenstein",
        """{"isPrimary" : true, "type" : "FileTask", "path" : "WolfSP.exe", "workingDir" : ""}""",
        "Return to Castle Wolfenstein")]
    [InlineData(
        "The Witcher",
        """{"category": "launcher", "isPrimary": true, "name": "The Witcher", "path": "launcher.exe", "type": "FileTask"}, {"category": "game", "isHidden": true, "name": "The Witcher", "path": "System\\witcher.exe", "type": "FileTask"}, {"category": "document", "name": "Manual", "path": "Manual.pdf", "type": "FileTask"}, {"name": "The Witcher [Safe Mode]", "path": "System//witcher.exe", "arguments": "-dontForceMinReqs", "type": "FileTask"}""",
        "The Witcher")]
    [InlineData(
        "The Elder Scrolls: Arena",
        """{"arguments": "-conf \"..\\dosbox_arena.conf\" -noconsole", "category": "game", "isPrimary": true, "name": "The Elder Scrolls: Arena", "path": "DOSBOX\\dosbox.exe", "type": "FileTask", "workingDir": "DOSBOX"}, {"arguments": "1435828982", "category": "tool", "name": "Graphic Mode Setup", "path": "DOSBOX\\GOGDOSConfig.exe", "type": "FileTask", "workingDir": "DOSBOX"}""",
        "The Elder Scrolls: Arena")]
    [InlineData("With no kinds", """{"name": "Game settings", "path": "conf.exe", "type": "FileTask"}, {"name": "Manual", "path": "manual.pdf", "type": "FileTask"}, {"name": "Its other half", "path": "half.exe", "type": "FileTask"}, {"path": "nameless.exe", "type": "FileTask"}, {"name": "The map", "path": "map.jpg", "type": "FileTask"}, {"name": "Fast", "path": "fast.exe", "type": "FileTask"}, {"name": "Fast in a window", "path": "Fast.exe", "arguments": "-w", "type": "FileTask"}""", "Its other half")]
    public void The_games_are_told_from_the_rest_in_GOGs_own_files(string game, string tasks, string games)
    {
        File.WriteAllText(Path.Combine(_folder, "said.info"), $$"""{"gameId": "1", "name": "{{game}}", "playTasks": [{{tasks}}]}""");

        Assert.Equal(
            [games],
            OnThePage(
                "var said = theProgramsItNames(whatAFileSays(readUtf8(" + ThePageOnADiscOfASet.AsJScript(Path.Combine(_folder, "said.info")) + "))), names = [];\n"
                + "for (var n = 0; n < said.length; n++) { names.push(said[n].name); } out.push(names.join(', '));\n"));
    }

    // Asked of the rule itself: such a program is not there either, which hid
    // that nothing had looked at its path.
    [Theory]
    [InlineData("Castle.exe", "true")]
    [InlineData("System//castle..old.exe", "true")]
    [InlineData("C:/Windows/notepad.exe", "false")]
    [InlineData("Castle.exe:hidden", "false")]
    [InlineData("/Windows/notepad.exe", "false")]
    [InlineData("//server/share/a.exe", "false")]
    [InlineData("Extreme/../../a.exe", "false")]
    [InlineData("..", "false")]
    [InlineData("", "false")]
    public void Only_a_path_inside_the_games_folder_is_one(string path, string inside)
    {
        Assert.Equal([inside], OnThePage($"out.push(String(isInsideItsFolder('{path}')));\n"));
    }

    [Fact]
    public void An_add_ons_file_beside_the_games_names_no_other_game()
    {
        GogSays(TheGame);
        GogSays(TheOther, number: "1207659999");

        Assert.Equal(["close", "game 1"], OnThePage("doTheThing(); out.push(onScreen() + ' ' + started.length);\n"));

        // And a second game that is its own, in the same folder, is one.
        GogSays(TheOther, number: "1207659999", game: "1207659999");

        Assert.Equal(["asking 0"], OnThePage("doTheThing(); out.push(onScreen() + ' ' + started.length);\n"));
    }

    [Fact]
    public void A_game_with_no_such_file_and_a_folder_the_menu_copied_are_played_as_before()
    {
        Assert.Equal(["close", "game 1"], OnThePage("doTheThing(); out.push(onScreen() + ' ' + started.length);\n"));

        // Its program was picked by whoever made the disc.
        GogSays(TheGame + ", " + TheOther);

        Assert.Equal(["close", "game 1"], OnThePage("el.where.ofFiles = true; doTheThing(); out.push(onScreen() + ' ' + started.length);\n"));
    }

    // Cut with three dots, the two buttons of the first real game said the
    // same: test machine, 28 December 2026.
    [Theory]
    [InlineData(36, "16 11 2")]
    [InlineData(60, "16 11 14")]
    [InlineData(28, "14 11 0")]
    [InlineData(24, "12 9 0")]
    [InlineData(23, "no")]
    public void A_long_name_takes_two_lines_on_a_button_high_enough_for_them(int high, string how)
    {
        Assert.Equal(
            [how],
            OnThePage($"var how = theTwoLinesOfAButton({high}); out.push(how ? how.line + ' ' + how.size + ' ' + how.above : 'no');\n"));
    }

    [Fact]
    public void Only_a_name_that_does_not_fit_is_put_on_two_lines()
    {
        string[] went = OnThePage(
            "function box() { return { style: {}, clientWidth: 190, clientHeight: 36 }; }\n"
            + "var wide = 191; howWideItsWordsWantToBe = function () { return wide; };\n"
            + "var one = box(); onTwoLinesWhenItDoesNotFit(one); out.push([one.style.whiteSpace, one.style.lineHeight, one.style.fontSize, one.style.paddingTop].join());\n"
            + "wide = 190; one = box(); onTwoLinesWhenItDoesNotFit(one); out.push(String(one.style.whiteSpace));\n");

        Assert.Equal(["normal,16px,11px,2px", "undefined"], went);
    }

    [Fact]
    public void In_a_preview_nothing_is_asked()
    {
        GogSays(TheGame + ", " + TheOther);

        Assert.Equal("game", OnThePage("thisIsAPreview(); doTheThing(); out.push(onScreen());\n")[^1]);
    }

    [Fact]
    public void Two_of_one_name_say_their_files_and_a_file_that_names_hundreds_is_cut_short()
    {
        GogSays(TheGame + ", " + TheOther.Replace("Castle Extrême", "castle", StringComparison.Ordinal));

        Assert.Equal(
            ["Castle (Castle.exe) / castle (Castle Extreme.exe)"],
            OnThePage("doTheThing(); out.push(rows());\n"));

        GogSays(string.Join(", ", Enumerable.Range(1, 30).Select(n =>
            TheGame.Replace("\"Castle\"", $"\"Part {n}\"", StringComparison.Ordinal).Replace("\"type\"", $"\"arguments\": \"{n}\", \"type\"", StringComparison.Ordinal).Replace("\"isPrimary\": true, ", string.Empty, StringComparison.Ordinal))));

        Assert.Equal(
            [string.Join(" / ", Enumerable.Range(1, 20).Select(n => $"Part {n}"))],
            OnThePage("doTheThing(); out.push(rows());\n"));
    }

    // Seven pushed Cancel off the page in every look. Each row is 47 high on
    // this page and the rest of it 200, so 466 holds four rows and Cancel.
    [Theory]
    [InlineData(4, "One / Two / Three / Four", "One / Two / Three / Four")]
    [InlineData(5, "One / Two / Three + More", "Four / Five + More", "One / Two / Three + More")]
    [InlineData(7, "One / Two / Three + More", "Four / Five / Six + More", "Seven + More", "One / Two / Three + More")]
    public void As_many_are_shown_as_leave_Cancel_on_the_page_and_More_has_the_rest(int programs, params string[] pages)
    {
        string[] names = ["One", "Two", "Three", "Four", "Five", "Six", "Seven"];
        GogSays(string.Join(", ", names.Take(programs).Select(name =>
            TheGame.Replace("\"Castle\"", $"\"{name}\"", StringComparison.Ordinal).Replace("\"type\"", $"\"arguments\": \"{name}\", \"type\"", StringComparison.Ordinal).Replace("\"isPrimary\": true, ", string.Empty, StringComparison.Ordinal))));

        string[] went = OnThePage(
            "var draws = drawSoManyPrograms, more = false; drawSoManyPrograms = function (many) { draws(many); more = many < choosing.programs.length; el('whereScreen').offsetHeight = 200 + 47 * (many + (more ? 1 : 0) + 1); };\n"
            + "el('whereScreen').offsetTop = 28; el('panel').offsetTop = 0; el('panel').offsetHeight = 480;\n"
            + "doTheThing(); out.push(rows() + (more ? ' + More' : ''));\n"
            + string.Concat(Enumerable.Repeat("moreProgramsOfIt(); out.push(rows() + (more ? ' + More' : ''));\n", pages.Length - 1)));

        Assert.Equal(pages, went);
    }

    [Fact]
    public void A_program_on_the_second_page_is_the_one_that_starts_and_the_next_Play_begins_at_the_first()
    {
        GogSays(TheGame + ", " + TheOther);

        string[] went = OnThePage(
            "howManyProgramsAreShown = function () { return 1; }; doTheThing(); moreProgramsOfIt(); out.push(rows());\n"
            + "whereCancel(); doTheThing(); out.push(rows()); moreProgramsOfIt(); playThisProgram(1); out.push(started.join());\n");

        Assert.Equal(["Castle Extrême", "Castle", "close", """\Extreme\Castle Extreme.exe | \Extreme | -hd "1" """.TrimEnd()], went);
    }

    [Fact]
    public void A_programs_name_too_long_for_its_button_runs_like_a_games()
    {
        Assert.Equal(["true false"], OnThePage("out.push(isANameThatMayRun('program0') + ' ' + isANameThatMayRun('programs'));\n"));
    }

    private string[] OnThePage(string test)
    {
        MenuFacts facts = new(
            "Castle", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games: [new MenuGame("Castle", "setup.exe", string.Empty)]);

        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(facts),
            new Uri(Path.Combine(_folder, "disc", "AUTORUN", "menu.hta")).AbsoluteUri,
            "var DISCROOT = " + ThePageOnADiscOfASet.AsJScript(Path.Combine(_folder, "disc")) + ";\n"
                + "var HERE = " + ThePageOnADiscOfASet.AsJScript(_game) + ";\n" + AMachineStoodInFor
                + "el.where = { exe: HERE + BACKSLASH + 'Castle.exe', dir: HERE, from: HERE, args: '-registry' };\nshowGame(0);\n"
                + test + "WScript.Echo(out.join('\\n'));\n");

        return went.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }
}
