using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// "Install all" at the end of a disc's list of games: when it is there, what
/// its one page asks, that each game goes on the machine the way its own
/// buttons put it there, and what is said when they are done.
/// </summary>
/// <remarks>
/// The page's own script, as a disc has it, run by <c>cscript</c> against a
/// page stood in for, as in <see cref="APageThatInstallsQuietly"/>. No
/// installer is run: the jobs are stood in for and the test says how each
/// ended.
/// </remarks>
public sealed class EveryGameInstalledInOneGo : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwallofthem_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _disc;

    public EveryGameInstalledInOneGo()
    {
        _disc = Path.Combine(_folder, "disc");
        Directory.CreateDirectory(Path.Combine(_disc, "AUTORUN"));

        foreach (string installer in (string[])["setup_one.exe", "setup_two.exe", "Three Setup.exe"])
        {
            File.WriteAllText(Path.Combine(_disc, installer), "an installer");
        }

        Directory.CreateDirectory(Path.Combine(_disc, "Four"));
        File.WriteAllText(Path.Combine(_disc, "Four", "four.exe"), "a game");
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

    private static AQuietInstall Quietly(long needs) => new(1000000, AQuietInstall.TheCurrentKindReads) { InstalledBytes = needs };

    private static MenuFacts ADisc(params MenuGame[] games) =>
        new("Four Games", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true, Games: [.. games]);

    private static readonly MenuGame One = new("One", "setup_one.exe", string.Empty, Quietly: Quietly(2147483648));
    private static readonly MenuGame Two = new("Two", "setup_two.exe", string.Empty, Quietly: Quietly(1073741824));
    private static readonly MenuGame Three = new("Three", "Three Setup.exe", string.Empty);

    /// <summary>
    /// A machine where every installer does its work at the next look: what a
    /// job does is asked of the test, by the game's number in it.
    /// </summary>
    private const string AMachineStoodInFor =
        "function el(id) { return document.getElementById(id); }\n"
        + "var windows = [], jobs = [], there = {}, code = 0, picks = [], free = 128849018880, works = {};\n"
        + "whereTheGameIs = function (name) { return there[name] ? { exe: 'C:/G/g.exe', dir: 'C:/G' } : null; };\n"
        + "startAJob = function (command) { var name = String(command).match(/setup_(\\w+)/)[1]; jobs.push(name); return { name: name }; };\n"
        + "jobIsDone = function (job) { var ends = works[job.name]; if (ends === 'waits') { return false; } if (ends !== 'fails') { there[job.name === 'one' ? 'One' : 'Two'] = true; } return true; };\n"
        + "jobCode = function (job) { return works[job.name] === 'fails' ? 2 : 0; };\n"
        + "startIt = function (what) { windows.push(String(what).split(BACKSLASH).pop()); there.Three = works.three !== 'fails'; return ''; };\n"
        + "installerIsRunning = function () { return false; };\n"
        + "whatAQuietInstallerIsDoing = function () { return { workers: 2, read: 100000 }; };\n"
        + "theFoldersGogKeeps = function () { return ['E:' + BACKSLASH + 'Games']; };\n"
        + "whatTheDriveOfAFolderIs = function (folder) { return { drive: String(folder).substring(0, 2), exists: true, kind: 2, ready: true, free: free }; };\n"
        + "pickAFolder = function () { return picks.length ? picks.shift() : null; };\n"
        + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
        + "function ticks(most) { for (var n = 0; n < most && allOfThem.on; n++) { tick(); } }\n"
        + "function onScreen() { return el('whereScreen').style.display === 'block' ? 'asking' : el('chooserScreen').style.display === 'block' ? 'list' : 'game ' + DISC.games[showing].name; }\n"
        + "function theRow() { return el('gameList').innerHTML.indexOf('installAll()') >= 0 ? el('installAll').innerText : 'no row'; }\n"
        + "function lineIs() { return el('stillWanted').style.display === 'none' ? '' : el('stillWanted').innerText; }\n"
        + "function stopIs() { return el('stopTheRest').style.display === 'block' ? el('stopTheRest').className : 'none'; }\n";

    // ---------------------------------------------------------------- the row

    [Fact]
    public void The_list_ends_in_it_while_more_than_one_game_is_not_on_the_machine()
    {
        string[] went = OnThePage(
            ADisc(One, Two, Three),
            "showChooser(); out.push(theRow());\n"
            + "there.One = true; showChooser(); out.push(theRow());\n"

            // One left has its own Install, and none left has nothing to install.
            + "there.Two = true; showChooser(); out.push(theRow());\n"
            + "there.Three = true; showChooser(); out.push(theRow());\n"

            // In the words chosen for Install.
            + "there = {}; DESIGN = { words: { Install: 'Begin' } }; showChooser(); out.push(theRow() + ' ' + el('installAll').style.textTransform);\n");

        Assert.Equal(["Install all", "Install all", "no row", "no row", "Begin all none"], went);
    }

    [Fact]
    public void In_a_preview_it_is_shown_and_starts_nothing()
    {
        string[] went = OnThePage(
            ADisc(One, Two),
            "thisIsAPreview(); showChooser(); out.push(theRow()); installAll(); out.push(onScreen() + ' ' + jobs.length + ' ' + alerts.join());\n");

        Assert.Equal(["Install all", "list 0 This is a preview of the menu. Nothing starts from here, because the disc has not been made yet."], went);
    }

    // --------------------------------------------------------------- the page

    [Fact]
    public void One_page_asks_for_all_of_them_and_Cancel_goes_back_to_the_list()
    {
        string[] went = OnThePage(
            ADisc(One, Two, Three),
            "showChooser(); installAll(); out.push(onScreen() + '|' + el('whereHeadline').innerText + '|' + el('whereGo').innerText + '|' + el('whereNote').innerText);\n"
            + "out.push(el('whereSays').innerText);\n"
            + "picks.push('F:' + BACKSLASH + 'Play' + BACKSLASH); whereChange(); out.push(el('whereSays').innerText);\n"
            + "whereCancel(); out.push(onScreen() + ' ' + jobs.length + ' ' + windows.length);\n");

        Assert.Equal(
            [
                "asking|Install all|Install all|Windows asks before each one. Installing accepts each game's licence.",
                "3 games: One, Two and Three. They go in E:\\Games, each in a folder of its own. One opens its own installer.",
                "3 games: One, Two and Three. They go in F:\\Play, each in a folder of its own. One opens its own installer.",
                "list 0 0",
            ],
            went);
    }

    [Fact]
    public void A_drive_without_room_for_all_of_them_holds_the_button()
    {
        string[] went = OnThePage(
            ADisc(One, Two),
            "installAll(); out.push(el('whereSays').innerText);\n"
            + "whereCancel(); free = 2684354560; installAll(); out.push(el('whereSays').innerText + ' ' + el('whereGo').className);\n"
            + "whereGo(); out.push(onScreen() + ' ' + jobs.length);\n");

        Assert.Equal(
            [
                "2 games: One and Two. They go in E:\\Games, each in a folder of its own. They need 3 GB, and that drive has 120 GB free.",
                "2 games: One and Two. They go in E:\\Games, each in a folder of its own. The drive of E:\\Games has 2.5 GB free and they need 3 GB. Change folder picks another place. btn next dead",
                "asking 0",
            ],
            went);
    }

    // ------------------------------------------------------------ one by one

    [Fact]
    public void Each_is_installed_in_its_turn_and_the_list_says_so_at_the_end()
    {
        string[] went = OnThePage(
            ADisc(One, Two, Three),
            "showChooser(); works.one = 'waits'; installAll(); whereGo();\n"
            + "out.push(onScreen() + ' ' + jobs.join());\n"

            // Asked where it goes, and answered without anybody pressing.
            + "tick(); out.push(onScreen() + ' ' + jobs.join() + ' | ' + lineIs() + ' | ' + stopIs() + ' | back ' + el('back').className);\n"
            + "tick(); tick(); out.push(jobs.join() + ' | ' + lineIs());\n"
            + "works.one = ''; ticks(20);\n"
            + "out.push(jobs.join() + ' ' + windows.join() + ' ' + closed + ' ' + alerts.length);\n"
            + "out.push(onScreen() + ' | ' + lineIs() + ' | ' + theRow() + ' | ' + stopIs() + ' | back ' + el('back').className);\n");

        Assert.Equal(
            [
                "asking ",
                "game One one | 1 of 3. Starting. Windows checks the installer first, which can take a few minutes from a disc. | btn | back btn dead",
                "one | 1 of 3. Installing One. 3%.",
                "one,two Three Setup.exe false 0",
                "list | All 3 games are installed. | no row | none | back btn",
            ],
            [.. went.Select(line => line == "asking" ? "asking " : line)]);
    }

    [Fact]
    public void What_is_on_the_machine_is_not_installed_again_even_when_one_before_it_brought_it()
    {
        string[] went = OnThePage(
            ADisc(One, Two, Three),
            "there.Two = true; installAll(); out.push(el('whereSays').innerText); whereGo(); ticks(20); out.push(jobs.join() + ' ' + windows.join() + ' ' + lineIs());\n"

            // Three comes with One: its button says Play by then, which closes the menu.
            + "there = {}; jobs = []; windows = []; showChooser(); installAll(); whereGo();\n"
            + "var before = jobIsDone; jobIsDone = function (job) { there.Three = true; return before(job); };\n"
            + "ticks(20); out.push(jobs.join() + ' [' + windows.join() + '] ' + closed + ' ' + lineIs());\n");

        Assert.Equal(
            [
                "2 games: One and Three. One more is installed already. They go in E:\\Games, each in a folder of its own. One opens its own installer.",
                "one Three Setup.exe All 2 games are installed.",
                "one,two [] false All 3 games are installed.",
            ],
            went);
    }

    [Fact]
    public void One_that_will_not_install_holds_up_no_other_and_is_said_at_the_end()
    {
        string[] went = OnThePage(
            ADisc(One, Two, Three),
            "works.one = 'fails'; installAll(); whereGo(); ticks(20); out.push(jobs.join() + ' ' + windows.join() + ' ' + alerts.length); out.push(lineIs()); out.push(theRow());\n"

            // What would have been a box to press OK on is kept for the end too.
            + "there = {}; jobs = []; works = {}; new ActiveXObject('Scripting.FileSystemObject').DeleteFile(DISCROOT + BACKSLASH + 'setup_two.exe');\n"
            + "showChooser(); installAll(); whereGo(); ticks(20); out.push(jobs.join() + ' ' + alerts.length); out.push(lineIs().split(DISCROOT).join('<disc>'));\n");

        Assert.Equal(
            [
                "one,two Three Setup.exe 0",
                "2 games were installed. One was not installed, because the installer was not allowed to start or was cancelled. Install tries again.",
                "no row",
                "one 0",
                "2 games were installed. That file is not where the menu expected it: <disc>\\setup_two.exe",
            ],
            went);
    }

    [Fact]
    public void One_there_is_no_room_for_by_its_turn_is_passed_over()
    {
        string[] went = OnThePage(
            ADisc(One, Two),
            "installAll(); whereGo(); tick(); free = 536870912; ticks(20); out.push(jobs.join()); out.push(lineIs());\n");

        Assert.Equal(
            [
                "one",
                "1 game was installed. Two was not installed. It goes in E:\\Games\\Two. That drive has 512 MB free and the game needs 1 GB. Change folder picks another place.",
            ],
            went);
    }

    // ----------------------------------------------------------- ending early

    [Fact]
    public void Stopped_after_the_one_at_work_the_rest_are_left_for_another_time()
    {
        string[] went = OnThePage(
            ADisc(One, Two, Three),
            "works.one = 'waits'; installAll(); whereGo(); tick(); tick(); stopAfterThisOne(); out.push(stopIs());\n"

            // Nothing a person presses meanwhile starts another or leaves this one.
            + "goBack(); doTheThing(); installAll(); out.push(onScreen() + ' ' + jobs.join());\n"
            + "works.one = ''; ticks(20); out.push(jobs.join() + ' [' + windows.join() + '] ' + onScreen() + ' ' + lineIs());\n"
            + "out.push(theRow());\n"

            // And the last one has nothing after it to stop.
            + "installAll(); whereGo(); works.two = 'waits'; tick(); out.push('two ' + stopIs()); works.two = ''; tick(); tick(); tick(); out.push(DISC.games[showing].name + ' ' + stopIs());\n");

        Assert.Equal(
            [
                "btn dead",
                "game One one",
                "one [] list Stopped. 1 game was installed. 2 games are still to install.",
                "Install all",
                "two btn",
                "Three none",
            ],
            went);
    }

    [Fact]
    public void A_press_between_two_games_does_not_play_the_one_just_installed()
    {
        string[] went = OnThePage(
            ADisc(One, Two),
            "installAll(); whereGo(); tick();\n"
            + "while (restoring.busy) { quietlyOnly(); }\n"
            + "function quietlyOnly() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { if (due[i] === lookAtAllOfThem) { window.timers.push(due[i]); } else { due[i](); } } }\n"
            + "out.push(el('doIt').innerText); doTheThing(); out.push(closed + ' [' + windows.join() + ']');\n"
            + "ticks(20); out.push(lineIs()); showGame(0); doTheThing(); out.push('after ' + windows.join());\n");

        Assert.Equal(["Play", "false []", "All 2 games are installed.", "close", "after g.exe"], [.. went.Select(line => line.Replace("C:/G/", string.Empty, StringComparison.Ordinal))]);
    }

    // ------------------------------------------------------------ what decides

    [Theory]
    // On a disc that stands alone, the list's order.
    [InlineData("[0,1,2,3]", "null", 1, "0,1,2,3")]
    // On a set, what the disc in the drive has a part of, then disc by disc.
    [InlineData("[0,1,2,3]", "[[1,2],[2,3],[3],[1]]", 1, "0,3,1,2")]
    [InlineData("[0,1,2,3]", "[[1,2],[2,3],[3],[1]]", 3, "1,2,0,3")]
    [InlineData("[0,1,2]", "[[2],[2],[1]]", 5, "2,0,1")]
    public void The_order_is_the_lists_and_on_a_set_the_one_that_changes_discs_least(string left, string discs, int discIn, string order)
    {
        string[] went = OnThePage(
            ADisc(One, Two),
            $"var discs = {discs}; out.push(theOrderTheyAreInstalledIn({left}, discs ? function (i) {{ return discs[i]; }} : null, {discIn}).join());\n");

        Assert.Equal([order], went);
    }

    [Theory]
    [InlineData("['A','B']", "A and B")]
    [InlineData("['A','B','C','D','E']", "A, B, C, D and E")]
    [InlineData("['A','B','C','D','E','F']", "A, B, C, D and 2 more")]
    public void Names_are_said_until_there_are_too_many(string names, string said) =>
        Assert.Equal([said], OnThePage(ADisc(One, Two), $"out.push(namesInWords({names}));\n"));

    [Theory]
    [InlineData("[], 3, true", "Stopped. No game was installed. 3 games are still to install.")]
    [InlineData("[y, y], 3, true", "Stopped. 2 games were installed. 1 game is still to install.")]
    [InlineData("[y, y], 2, true", "All 2 games are installed.")]
    [InlineData("[n, n, n], 3, false", "No game was installed. Bad luck. Bad luck. 1 more was not installed.")]
    [InlineData("[y, n, n, n, n], 5, false", "1 game was installed. Bad luck. Bad luck. 2 more were not installed.")]
    [InlineData("[{ name: 'Q', installed: false, says: '' }, y], 2, false", "1 game was installed. Q was not installed.")]
    public void What_they_came_to_is_said_in_a_few_sentences(string ended, string said) =>
        Assert.Equal([said], OnThePage(
            ADisc(One, Two),
            $"var y = {{ name: 'Y', installed: true, says: 'Y is installed.' }}, n = {{ name: 'N', installed: false, says: 'Bad luck.' }}; out.push(whatInstallingAllLeft({ended}));\n"));

    [Fact]
    public void Two_kinds_of_game_go_in_two_places_until_a_folder_is_picked()
    {
        string[] went = OnThePage(
            ADisc(One, new MenuGame("Four", string.Empty, "Four", Plays: "four.exe")),
            "whereTheLastFolderGameWent = function () { return ''; }; thePersonsOwnFolder = function () { return 'C:' + BACKSLASH + 'Me'; };\n"
            + "installAll(); out.push(el('whereSays').innerText);\n"
            + "picks.push('D:' + BACKSLASH + 'All'); whereChange(); out.push(el('whereSays').innerText);\n"
            + "out.push(tail(whereAGameGoes(whereFolderGamesGo(quietly.picked, '', null, ''), 'Four')));\n"
            + "function tail(t) { return t; }\n");

        Assert.Equal(
            [
                "2 games: One and Four. They go in E:\\Games and C:\\Me\\Games, each in a folder of its own.",
                "2 games: One and Four. They go in D:\\All, each in a folder of its own.",
                "D:\\All\\Four",
            ],
            went);
    }

    [Fact]
    public void One_that_goes_in_quietly_is_not_taken_for_the_one_cancelled_before_it()
    {
        // The menu goes on looking for a game whose installer closed, for ten
        // minutes. The next game was the only new thing on the machine, and
        // was written down as being the one that was cancelled.
        string[] went = OnThePage(
            ADisc(Three, One),
            "works.three = 'fails'; var listed = [], wrote = []; whatWindowsLists = function () { return listed; }; theShortcutsThereAre = function () { return []; };\n"
            + "lookForWhereItWent = function (match) { return listed.length ? { name: listed[0].name } : null; };\n"
            + "writeAnotherShopsGameDown = function (match, went) { wrote.push(match + ' is ' + went.name); return true; };\n"
            + "installAll(); whereGo(); ticks(200); listed = [{ id: 'new', name: 'One' }]; for (var n = 0; n < 5; n++) { tick(); }\n"
            + "out.push(jobs.join() + ' ' + windows.join() + ' [' + wrote.join() + ']');\n");

        Assert.Equal(["one Three Setup.exe []"], went);
    }

    [Fact]
    public void On_a_set_one_whole_on_a_disc_is_said_to_go_where_it_goes()
    {
        MenuGame another = One with { Name = "Another", Quietly = Quietly(1073741824) with { FromAnotherShop = true } };

        string[] went = OnThePage(
            ADisc(another, Two),
            "SET = { discIn: 1, of: 2, shares: [] }; var discs = [1]; theShare = function (at) { return { discs: at === 0 ? discs : [1], rows: [], joins: [] }; };\n"
            + "installAll(); out.push(el('whereSays').innerText); allCancel = null;\n"
            + "discs = [1, 2]; showWhereAllOfThemGo(); out.push(el('whereSays').innerText);\n");

        Assert.DoesNotContain("its own installer", went[0], StringComparison.Ordinal);
        Assert.Contains("One opens its own installer.", went[1], StringComparison.Ordinal);
    }

    [Fact]
    public void On_a_set_one_begun_earlier_goes_where_the_page_says_now()
    {
        string[] went = OnThePage(
            ADisc(One, Two),
            "var shares = [{ discs: [1, 2], rows: [], joins: [], asked: true, goes: 'C:' }, { discs: [1], rows: [], joins: [], asked: true }];\n"
            + "SET = { discIn: 1, of: 2, shares: shares }; theShare = function (at) { return shares[at]; }; theNextOfThem = function () { out.push(shares[0].asked + ' ' + shares[1].asked); };\n"
            + "installAll(); allOfThem.order = [0]; allGo();\n");

        // The one that is not to be installed keeps its answer.
        Assert.Equal(["false true"], went);
    }

    private string[] OnThePage(MenuFacts disc, string test)
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(disc),
            new Uri(Path.Combine(_disc, "AUTORUN", "menu.hta")).AbsoluteUri,
            "var DISCROOT = " + ThePageOnADiscOfASet.AsJScript(_disc) + ";\n"
                + AMachineStoodInFor + test + "WScript.Echo(out.join('\\n'));\n");

        return went.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }
}
