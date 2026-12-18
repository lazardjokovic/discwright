using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The menu's page installing a game that is a folder of files, start to
/// finish: what a press on Install shows, what is copied, what the bar and
/// the line say, what is left when it is over, and that the button says Play
/// after because where it went was written down.
/// </summary>
/// <remarks>
/// The page's own script, as <see cref="MenuWriter"/> writes it for a disc,
/// run by <c>cscript</c> against a page stood in for. The copying is real,
/// from a folder that stands for the disc into one that stands for the
/// person's own, and so are the writing down and the finding again, in a key
/// of this test's own in the registry of whoever runs the suite. What it
/// decides is tested by itself in <see cref="AFolderOfFilesInstalled"/>; this
/// is that the page asks, copies, writes and draws what was decided.
/// </remarks>
public sealed class APageThatInstallsAFolder : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwfolderpage_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _key = "DiscWright-Test-" + Guid.NewGuid().ToString("N")[..8];

    private readonly string _disc;

    private readonly string _hdd;

    public APageThatInstallsAFolder()
    {
        _disc = Path.Combine(_folder, "disc");
        _hdd = Path.Combine(_folder, "hdd");
        Directory.CreateDirectory(Path.Combine(_disc, "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_disc, "Loose", "data"));
        Directory.CreateDirectory(Path.Combine(_disc, "Other"));
        Directory.CreateDirectory(Path.Combine(_disc, "Nothing"));
        Directory.CreateDirectory(_hdd);

        File.WriteAllBytes(Path.Combine(_disc, "Loose", "game.exe"), new byte[300]);
        File.WriteAllBytes(Path.Combine(_disc, "Loose", "data", "things.pak"), new byte[600]);
        File.WriteAllBytes(Path.Combine(_disc, "Other", "other.exe"), new byte[200]);
        File.WriteAllText(Path.Combine(_disc, "setup_third.exe"), "an installer");

        // As a disc has them: read-only, every one.
        foreach (string file in Directory.GetFiles(_disc, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.ReadOnly);
        }
    }

    public void Dispose()
    {
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + _key, throwOnMissingSubKey: false);

        try
        {
            foreach (string file in Directory.GetFiles(_folder, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    // Names nothing on the machine that runs the suite is installed as.
    private const string Loose = "Loose Of This Test";

    private const string Other = "Other Of This Test";

    private static MenuFacts ADisc(string plays = "game.exe") =>
        new(
            "Loose", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games:
            [
                new MenuGame(Loose, string.Empty, "Loose", Plays: plays),
                new MenuGame(Other, string.Empty, "Other", Plays: "other.exe"),
                new MenuGame("Nothing Of This Test", string.Empty, "Nothing", Plays: "nothing.exe"),
                new MenuGame("Third Of This Test", "setup_third.exe", string.Empty, Quietly: new AQuietInstall(1241513984, AQuietInstall.TheCurrentKindReads)),
            ]);

    /// <summary>
    /// The machine, stood in for only where it has to be: the person's own
    /// folder, Windows' folder picker, and what would start a game or open a
    /// folder. The drive, the copying and the registry are the real ones.
    /// </summary>
    private string AMachine =>
        "function el(id) { return document.getElementById(id); }\n"
        + "var HDD = " + ThePageOnADiscOfASet.AsJScript(_hdd) + ";\n"
        + "WHERE_FOLDER_GAMES_ARE_WRITTEN = 'Software' + BACKSLASH + '" + _key + "' + BACKSLASH + 'Games';\n"
        + "var picks = [], opened = [], started = [], jobs = [];\n"
        + "function tag(p) { return String(p).split(HDD).join('<HDD>').split(DISCROOT).join('<disc>'); }\n"
        + "thePersonsOwnFolder = function () { return HDD + BACKSLASH + 'home'; };\n"
        + "theFoldersGogKeeps = function () { return [HDD + BACKSLASH + 'GOG Games']; };\n"
        + "pickAFolder = function () { return picks.length ? picks.shift() : null; };\n"
        + "openTheFolder = function (where) { opened.push(tag(where)); return null; };\n"
        + "startIt = function (what, from) { started.push(tag(what) + ' in ' + tag(from)); return null; };\n"
        + "installerIsRunning = function () { return false; };\n"
        + "function screenIs() { return el('whereScreen').style.display === 'block' ? 'asking' : 'game'; }\n"
        + "function buttonIs() { return el('doIt').innerText.split(String.fromCharCode(8230)).join('...') + (el('doIt').parentNode.className.indexOf('dead') >= 0 ? ' (dead)' : ''); }\n"
        + "function barIs() { return el('restoreBar').style.display === 'block' ? el('restoreBarIn').style.width : 'no bar'; }\n"
        + "function lineIs() { return tag(el('stillWanted').innerText); }\n"
        + "function now() { return buttonIs() + ' | ' + barIs() + ' | ' + lineIs(); }\n"
        + "function pageSays() { return tag(el('whereSays').innerText).replace(/that drive has .* free/, 'that drive has ROOM free'); }\n"
        + "function under(dir) { var f = new ActiveXObject('Scripting.FileSystemObject'), found = [];\n"
        + "    if (!f.FolderExists(dir)) { return '(not there)'; }\n"
        + "    function walk(d) { var e = new Enumerator(f.GetFolder(d).Files); for (; !e.atEnd(); e.moveNext()) { found.push(String(e.item().Path) + ((e.item().Attributes & 1) ? ' READ-ONLY' : '')); }\n"
        + "        var s = new Enumerator(f.GetFolder(d).SubFolders); for (; !s.atEnd(); s.moveNext()) { walk(String(s.item().Path)); } }\n"
        + "    walk(dir); for (var i = 0; i < found.length; i++) { found[i] = found[i].substring(dir.length + 1).split(BACKSLASH).join('/'); } found.sort(); return found.join(', ') || '(empty)'; }\n"
        + "function installed() { pump(function () { return !putting.running; }); }\n";

    // ------------------------------------------------------------ the press

    [Fact]
    public void Install_asks_where_the_game_goes_on_the_install_page_and_copies_nothing_yet()
    {
        string[] went = OnThePage(
            ADisc(),
            "showGame(0); out.push(buttonIs()); doTheThing();\n"
            + "out.push(screenIs());\n"
            + "out.push(el('whereName').innerText + '|' + el('whereHeadline').innerText + '|' + el('whereGo').innerText + '|' + el('whereGo').className);\n"
            + "out.push(pageSays());\n"
            + "out.push('note [' + el('whereNote').innerText + ']');\n"
            + "out.push(under(HDD));\n");

        Assert.Equal(
            [
                // Install, and not "Copy and play".
                "Install",
                "asking",
                Loose + "|Install|Install|btn next",

                // In the person's own Games, and how much it takes, counted off the disc.
                "It goes in <HDD>\\home\\Games\\" + Loose + ". It needs 900 bytes, and that drive has ROOM free.",

                // No licence was stepped over: there is no installer.
                "note []",
                "(empty)",
            ],
            went);
    }

    [Fact]
    public void Install_on_the_page_copies_the_game_shows_the_bar_and_says_Play_when_it_is_there()
    {
        string[] went = OnThePage(
            ADisc(),
            "showGame(0); doTheThing(); whereGo();\n"
            + "out.push(screenIs() + ' | ' + now());\n"
            + "installed();\n"
            + "out.push(now());\n"
            + "out.push(under(HDD + BACKSLASH + 'home'));\n"
            + "out.push('alerts=' + alerts.length + ' started=' + started.length + ' opened=' + opened.length + ' closed=' + closed);\n"

            // Found again by what was written down, and Play plays it.
            + "var where = whereTheGameIs('" + Loose + "'); out.push(where ? tag(where.exe) : 'not found');\n"
            + "doTheThing(); out.push('started: ' + started.join(' + ') + ' closed=' + closed);\n");

        Assert.Equal(
            [
                "game | Installing... (dead) | 0% | Installing " + Loose + ". 0%.",
                "Play | no bar | " + Loose + " is installed in <HDD>\\home\\Games\\" + Loose + ". Play starts it.",

                // Whole, and able to be written to: a game that cannot save was the reason for all of it.
                "Games/" + Loose + "/data/things.pak, Games/" + Loose + "/game.exe",

                // Nothing started by itself, and no box was put up.
                "alerts=0 started=0 opened=0 closed=false",
                "<HDD>\\home\\Games\\" + Loose + "\\game.exe",
                "close",
                "started: <HDD>\\home\\Games\\" + Loose + "\\game.exe in <HDD>\\home\\Games\\" + Loose + " closed=true",
            ],
            went);
    }

    [Fact]
    public void The_disc_put_in_again_says_Play_and_another_game_follows_where_the_last_one_went()
    {
        string[] went = OnThePage(
            ADisc(),
            "picks.push(HDD + BACKSLASH + 'Picked');\n"
            + "showGame(0); doTheThing(); whereChange(); out.push(pageSays()); whereGo(); installed();\n"

            // As a menu opened afresh: nothing picked on this page.
            + "quietly.picked = ''; showGame(0); out.push(buttonIs());\n"
            + "showGame(1); out.push(buttonIs()); doTheThing(); out.push(pageSays());\n");

        Assert.Equal(
            [
                "It goes in <HDD>\\Picked\\" + Loose + ". It needs 900 bytes, and that drive has ROOM free.",
                "Play",
                "Install",
                "It goes in <HDD>\\Picked\\" + Other + ". It needs 200 bytes, and that drive has ROOM free.",
            ],
            went);
    }

    // -------------------------------------------------------- change, cancel

    [Fact]
    public void Change_folder_is_followed_by_the_next_game_of_either_kind_and_Cancel_copies_nothing()
    {
        string[] went = OnThePage(
            ADisc(),
            "picks.push(HDD + BACKSLASH + 'Picked'); picks.push(null);\n"
            + "showGame(0); doTheThing(); whereChange(); out.push(pageSays());\n"

            // The picker closed without picking changes nothing.
            + "whereChange(); out.push(pageSays());\n"
            + "whereCancel(); out.push(screenIs() + ' | ' + now() + ' | ' + under(HDD));\n"

            // Another folder of files, and a game with an installer of GOG's.
            + "showGame(1); doTheThing(); out.push(pageSays()); whereCancel();\n"
            + "showGame(3); doTheThing(); out.push(pageSays()); whereCancel();\n"

            // And the press after a Cancel asks again.
            + "showGame(0); doTheThing(); out.push(screenIs());\n");

        Assert.Equal(
            [
                "It goes in <HDD>\\Picked\\" + Loose + ". It needs 900 bytes, and that drive has ROOM free.",
                "It goes in <HDD>\\Picked\\" + Loose + ". It needs 900 bytes, and that drive has ROOM free.",
                "game | Install | no bar |  | (empty)",
                "It goes in <HDD>\\Picked\\" + Other + ". It needs 200 bytes, and that drive has ROOM free.",
                "It goes in <HDD>\\Picked\\Third Of This Test.",
                "asking",
            ],
            went);
    }

    // ------------------------------------------------------------- the ends

    [Fact]
    public void With_nothing_picked_to_start_it_the_button_says_Open_and_opens_its_folder()
    {
        string[] went = OnThePage(
            ADisc(plays: string.Empty),
            "showGame(0); out.push(buttonIs()); doTheThing(); whereGo(); installed();\n"
            + "out.push(now());\n"
            + "doTheThing(); out.push('opened: ' + opened.join(' + ') + ' started=' + started.length + ' closed=' + closed);\n");

        Assert.Equal(
            [
                "Install",
                "Open | no bar | " + Loose + " is installed in <HDD>\\home\\Games\\" + Loose + ". Open shows its folder.",
                "opened: <HDD>\\home\\Games\\" + Loose + " started=0 closed=false",
            ],
            went);
    }

    [Fact]
    public void A_copy_that_is_not_whole_is_not_installed_and_what_was_copied_is_removed()
    {
        string[] went = OnThePage(
            ADisc(),

            // One file arrives and the copying says two would not.
            "copyAGameOff = function (work) {\n"
            + "    work.files.CopyFile(work.from + BACKSLASH + 'game.exe', work.destination + BACKSLASH + 'game.exe');\n"
            + "    work.after(2, 0);\n"
            + "};\n"
            + "showGame(0); doTheThing(); whereGo(); installed();\n"
            + "out.push(now());\n"
            + "out.push(under(HDD + BACKSLASH + 'home' + BACKSLASH + 'Games'));\n"
            + "out.push(String(whereTheGameIs('" + Loose + "')));\n");

        Assert.Equal(
            [
                "Install | no bar | " + Loose + " was not installed. 2 of its files would not copy off the disc. What had been copied was removed. Install tries again.",
                "(empty)",
                "null",
            ],
            went);
    }

    [Fact]
    public void A_file_that_did_not_arrive_is_named_and_a_folder_that_was_there_before_is_left()
    {
        string there = Path.Combine(_hdd, "home", "Games", Loose);

        Directory.CreateDirectory(there);
        File.WriteAllText(Path.Combine(there, "a save of mine.sav"), "kept");

        string[] went = OnThePage(
            ADisc(),

            // The copying says it went well, and a file is not there.
            "copyAGameOff = function (work) {\n"
            + "    work.files.CopyFile(work.from + BACKSLASH + 'game.exe', work.destination + BACKSLASH + 'game.exe');\n"
            + "    work.after(0, 0);\n"
            + "};\n"
            + "showGame(0); doTheThing(); whereGo(); installed();\n"
            + "out.push(now());\n"
            + "out.push(under(HDD + BACKSLASH + 'home' + BACKSLASH + 'Games'));\n"
            + "out.push(String(whereTheGameIs('" + Loose + "')));\n");

        Assert.Equal(
            [
                "Install | no bar | " + Loose + " was not installed. Some of it did not arrive from the disc, starting with data\\things.pak."
                    + " What was copied is still in <HDD>\\home\\Games\\" + Loose + ". Install tries again.",
                Loose + "/a save of mine.sav, " + Loose + "/game.exe READ-ONLY",
                "null",
            ],
            went);
    }

    [Fact]
    public void A_game_whose_files_are_not_on_the_disc_is_said_so_and_nothing_is_asked()
    {
        string[] went = OnThePage(
            ADisc(),
            "showGame(2); doTheThing();\n"
            + "out.push(screenIs() + ' | ' + alerts.join(' / '));\n");

        Assert.Equal(["game | Nothing Of This Test cannot be installed from this disc. None of its files are on it."], went);
    }

    [Fact]
    public void When_Windows_will_not_let_it_be_written_down_that_is_said_and_the_folder_is_shown()
    {
        string[] went = OnThePage(
            ADisc(),
            "writeAFolderGameDown = function () { return false; };\n"
            + "showGame(0); doTheThing(); whereGo(); installed();\n"
            + "out.push(now());\n"
            + "out.push('opened: ' + opened.join(' + '));\n");

        Assert.Equal(
            [
                "Install | no bar | " + Loose + " is in <HDD>\\home\\Games\\" + Loose + ". Windows would not let the menu write down where, so it is started from that folder.",
                "opened: <HDD>\\home\\Games\\" + Loose,
            ],
            went);
    }

    [Fact]
    public void While_it_installs_no_other_game_can_be_started_and_the_bar_never_goes_back()
    {
        string[] went = OnThePage(
            ADisc(),

            // The copying held still, so the page can be looked at part way.
            "var theWork = null; copyAGameOff = function (work) { theWork = work; };\n"
            + "showGame(0); doTheThing(); whereGo();\n"
            + "theWork.say({ copying: '1 of 2', done: 0, all: 900, read: 450, bytes: 600, startedAt: 1, rate: 100 }); tick(); out.push(now());\n"
            + "theWork.say({ copying: '2 of 2', done: 300, all: 900, read: 0, bytes: 600, startedAt: 1, rate: 100 }); tick(); out.push(now());\n"
            + "theWork.say({ copying: '2 of 2', done: 300, all: 900, read: 500, bytes: 600, startedAt: 1, rate: 100 }); tick(); out.push(now());\n"

            // Another game's button, pressed while this one installs.
            + "showGame(1); doTheThing(); out.push(screenIs() + ' busy=' + restoring.busy);\n");

        Assert.Equal(
            [
                "Installing... (dead) | 50% | Installing " + Loose + ". 50%.",
                "Installing... (dead) | 50% | Installing " + Loose + ". 50%.",
                "Installing... (dead) | 88% | Installing " + Loose + ". 88%.",
                "game busy=true",
            ],
            went);
    }

    private string[] OnThePage(MenuFacts disc, string test)
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(disc),
            new Uri(Path.Combine(_disc, "AUTORUN", "menu.hta")).AbsoluteUri,
            "var DISCROOT = " + ThePageOnADiscOfASet.AsJScript(_disc) + ";\n"
                + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
                + AMachine + test + "WScript.Echo(out.join('\\n'));\n");

        return went.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }
}
