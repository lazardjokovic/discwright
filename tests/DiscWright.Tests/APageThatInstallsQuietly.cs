using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The menu's page installing a game without GOG's window, start to finish:
/// what a press on Install shows, what it starts, what the bar and the line
/// say while it runs, and what is left when it is over.
/// </summary>
/// <remarks>
/// The page's own script, as <see cref="MenuWriter"/> writes it for a disc,
/// run by <c>cscript</c> against a page stood in for. Nothing is installed:
/// the job that would run the installer is stood in for too, and the test
/// says what Windows would report of it at each look. What it decides is
/// tested by itself in <see cref="AGameInstalledQuietly"/>; this is that the
/// page asks, starts and draws what was decided, in the right order.
/// </remarks>
public sealed class APageThatInstallsQuietly : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwquietpage_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _disc;

    public APageThatInstallsQuietly()
    {
        _disc = Path.Combine(_folder, "disc");
        Directory.CreateDirectory(Path.Combine(_disc, "AUTORUN"));

        // The page looks for the installer before it starts it.
        File.WriteAllText(Path.Combine(_disc, "setup_hollow_knight.exe"), "an installer");
        File.WriteAllText(Path.Combine(_disc, "setup_other.exe"), "an installer");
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

    private static MenuFacts ADisc(AQuietInstall? quietly, AQuietInstall? theOther = null) =>
        new(
            "Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games:
            [
                new MenuGame("Hollow Knight", "setup_hollow_knight.exe", string.Empty, Quietly: quietly),
                new MenuGame("The Other", "setup_other.exe", string.Empty, Quietly: theOther),
            ]);

    private static readonly AQuietInstall HollowKnight = new(1241513984, AQuietInstall.TheCurrentKindReads);

    /// <summary>
    /// The machine stood in for: a drive with room, the folder GOG keeps, a
    /// job that is never really started, and what Windows says of it.
    /// </summary>
    private const string AMachineStoodInFor =
        "function el(id) { return document.getElementById(id); }\n"
        + "var windows = [], jobs = [], installedNow = {}, doing = { workers: 0, read: 0 }, over = false, code = 0, picks = [], free = 128849018880, kept = ['E:' + BACKSLASH + 'Games'], driveKind = 2;\n"
        + "whereTheGameIs = function (name) { return installedNow[name] ? { exe: 'C:/G/g.exe', dir: 'C:/G' } : null; };\n"
        + "startIt = function (what) { windows.push(String(what).split(BACKSLASH).pop()); return ''; };\n"
        + "installerIsRunning = function () { return false; };\n"
        + "startAJob = function (command) { jobs.push(command); return { flag: 'none' }; };\n"
        + "jobIsDone = function () { return over; };\n"
        + "jobCode = function () { return code; };\n"
        + "whatAQuietInstallerIsDoing = function () { return doing; };\n"
        + "theFoldersGogKeeps = function () { return kept; };\n"
        + "whatTheDriveOfAFolderIs = function (folder) { return { drive: String(folder).substring(0, 2), exists: true, kind: driveKind, ready: true, free: free }; };\n"
        + "pickAFolder = function () { return picks.length ? picks.shift() : null; };\n"
        + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
        + "function screenIs() { return el('whereScreen').style.display === 'block' ? 'asking' : 'game'; }\n"
        + "function buttonIs() { return el('doIt').innerText.split(String.fromCharCode(8230)).join('...') + (el('doIt').parentNode.className.indexOf('dead') >= 0 ? ' (dead)' : ''); }\n"
        + "function barIs() { return el('restoreBar').style.display === 'block' ? el('restoreBarIn').style.width + (el('restoreBarIn').style.filter ? ' dim' : '') : 'no bar'; }\n"
        + "function lineIs() { return el('stillWanted').innerText; }\n"
        + "function now() { return buttonIs() + ' | ' + barIs() + ' | ' + lineIs(); }\n"
        + "function look(workers, read) { doing = { workers: workers, read: read }; tick(); return now(); }\n"
        + "function tail(text) { return String(text).split(DISCROOT).join('<disc>'); }\n";

    // ------------------------------------------------------------ the press

    [Fact]
    public void Install_asks_where_the_game_goes_and_starts_nothing_yet()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "showGame(0); doTheThing();\n"
            + "out.push(screenIs());\n"
            + "out.push(el('whereName').innerText + '|' + el('whereHeadline').innerText + '|' + el('whereGo').innerText);\n"
            + "out.push(el('whereSays').innerText);\n"
            + "out.push(el('whereNote').innerText);\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.length);\n");

        Assert.Equal(
            [
                "asking",
                "Hollow Knight|Install|Install",

                // Where this person's other GOG games are, and a folder of the game's own name in it.
                "It goes in E:\\Games\\Hollow Knight.",
                "Installing accepts the game's licence, EULA.txt in its folder.",
                "started 0 windows 0",
            ],
            went);
    }

    [Fact]
    public void A_game_in_parts_is_asked_about_when_every_part_is_on_the_disc()
    {
        File.WriteAllText(Path.Combine(_disc, "setup_hollow_knight-1.bin"), "part one");
        File.WriteAllText(Path.Combine(_disc, "setup_hollow_knight-2.bin"), "part two");

        string[] went = OnThePage(
            ADisc(HollowKnight with { Parts = 2 }),
            "showGame(0); doTheThing();\n"
            + "out.push(screenIs() + ' alerts=' + alerts.length);\n"
            + "quietGo(); out.push('started ' + jobs.length + ' alerts=' + alerts.length);\n");

        Assert.Equal(["asking alerts=0", "started 1 alerts=0"], went);
    }

    [Fact]
    public void A_game_with_a_part_missing_from_the_disc_is_said_so_and_nothing_is_asked_or_started()
    {
        // Measured: started like this, GOG's installer opens a box of its
        // own asking where part 2 is, and waits on it for ever.
        File.WriteAllText(Path.Combine(_disc, "setup_hollow_knight-1.bin"), "part one");

        string[] went = OnThePage(
            ADisc(HollowKnight with { Parts = 2 }),
            "showGame(0); doTheThing();\n"
            + "out.push(screenIs());\n"
            + "out.push(alerts.join(' / '));\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.length);\n"
            + "out.push(now());\n");

        Assert.Equal(
            [
                "game",
                "Hollow Knight cannot be installed from this disc. Part 2 of 2 of its installer is not on it: setup_hollow_knight-2.bin",
                "started 0 windows 0",
                "Install | no bar |",
            ],
            went);
    }

    [Fact]
    public void A_game_whose_installer_is_already_running_is_said_so_and_nothing_is_asked_or_started()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "var asked = []; installerIsRunning = function (exe) { asked.push(exe); return true; };\n"
            + "showGame(0); doTheThing();\n"
            + "out.push(screenIs());\n"
            + "out.push(alerts.join(' / '));\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.length + ' asked of ' + asked.join());\n"

            // It has gone: Install is what it was.
            + "installerIsRunning = function () { return false; }; doTheThing(); out.push(screenIs() + ' alerts=' + alerts.length);\n");

        Assert.Equal(
            [
                "game",
                "Hollow Knight is already being installed. Wait for that to finish, and press this again only if it is still wanted.",
                "started 0 windows 0 asked of setup_hollow_knight.exe",
                "asking alerts=1",
            ],
            went);
    }

    [Fact]
    public void One_started_elsewhere_while_the_page_was_asking_is_caught_before_the_installer_starts()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "showGame(0); doTheThing(); out.push(screenIs());\n"
            + "installerIsRunning = function () { return true; };\n"
            + "quietGo();\n"
            + "out.push(alerts.join(' / '));\n"
            + "out.push('started ' + jobs.length);\n");

        Assert.Equal(
            [
                "asking",
                "Hollow Knight is already being installed. Wait for that to finish, and press this again only if it is still wanted.",
                "started 0",
            ],
            went);
    }

    [Fact]
    public void A_part_gone_while_the_page_was_asking_is_caught_before_the_installer_starts()
    {
        // The disc changed, or taken out, with the page up.
        File.WriteAllText(Path.Combine(_disc, "setup_hollow_knight-1.bin"), "part one");

        string[] went = OnThePage(
            ADisc(HollowKnight with { Parts = 1 }),
            "showGame(0); doTheThing(); out.push(screenIs());\n"
            + "new ActiveXObject('Scripting.FileSystemObject').DeleteFile(DISCROOT + BACKSLASH + 'setup_hollow_knight-1.bin');\n"
            + "quietGo();\n"
            + "out.push(alerts.join(' / '));\n"
            + "out.push('started ' + jobs.length);\n");

        Assert.Equal(
            [
                "asking",
                "Hollow Knight cannot be installed from this disc. Part 1 of 1 of its installer is not on it: setup_hollow_knight-1.bin",
                "started 0",
            ],
            went);
    }

    [Fact]
    public void A_game_the_disc_does_not_say_is_GOGs_opens_its_installer_as_it_always_did()
    {
        string[] went = OnThePage(
            ADisc(quietly: null),
            "showGame(0); doTheThing(); tick();\n"
            + "out.push(screenIs() + ' | started ' + jobs.length + ' | windows ' + windows.join(','));\n");

        Assert.Equal(["game | started 0 | windows setup_hollow_knight.exe"], went);
    }

    [Fact]
    public void Cancel_starts_nothing_and_the_next_press_asks_again()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "showGame(0); doTheThing(); whereCancel();\n"
            + "out.push(screenIs() + ' | started ' + jobs.length + ' | ' + buttonIs());\n"
            + "doTheThing(); out.push(screenIs());\n");

        Assert.Equal(["game | started 0 | Install", "asking"], went);
    }

    // ----------------------------------------------------- where it goes

    [Fact]
    public void Change_folder_puts_the_game_in_a_folder_of_its_own_inside_what_was_picked()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight, HollowKnight),
            "showGame(0); doTheThing();\n"
            + "picks.push('F:' + BACKSLASH + 'Play'); whereChange(); out.push(el('whereSays').innerText);\n"

            // Closing the picker changes nothing.
            + "whereChange(); out.push(el('whereSays').innerText);\n"

            // Somebody who picks the game's own folder means that folder.
            + "picks.push('G:' + BACKSLASH + 'Mine' + BACKSLASH + 'Hollow Knight'); whereChange(); out.push(el('whereSays').innerText);\n"

            // And the next game on the disc starts from what was picked.
            + "whereCancel(); showGame(1); doTheThing(); out.push(el('whereSays').innerText);\n");

        Assert.Equal(
            [
                "It goes in F:\\Play\\Hollow Knight.",
                "It goes in F:\\Play\\Hollow Knight.",
                "It goes in G:\\Mine\\Hollow Knight.",
                "It goes in G:\\Mine\\The Other.",
            ],
            went);
    }

    [Fact]
    public void A_drive_without_room_holds_Install_until_another_is_picked()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "free = 536870912; showGame(0); doTheThing();\n"
            + "out.push(el('whereSays').innerText + ' | ' + el('whereGo').className);\n"
            + "whereGo(); out.push(screenIs() + ' | started ' + jobs.length);\n"
            + "free = 128849018880; picks.push('F:' + BACKSLASH + 'Play'); whereChange();\n"
            + "out.push(el('whereGo').className); whereGo(); out.push(screenIs() + ' | started ' + jobs.length);\n");

        Assert.Equal(
            [
                "It goes in E:\\Games\\Hollow Knight. That drive has 512 MB free and the installer alone is 1.2 GB. Change folder picks another place. | btn next dead",
                "asking | started 0",
                "btn next",
                "game | started 1",
            ],
            went);
    }

    // ------------------------------------------------------ while it runs

    [Fact]
    public void Install_on_the_page_runs_the_installer_saying_nothing_and_shows_how_far_it_is()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "showGame(0); doTheThing(); whereGo();\n"
            + "out.push(screenIs() + ' | windows ' + windows.length);\n"
            + "out.push(tail(jobs[0]));\n"
            + "out.push(now());\n"

            // Windows reads the installer off the disc, then asks, then it works.
            + "out.push(look(0, 0));\n"
            + "out.push(look(1, 2000000));\n"
            + "out.push(look(2, 1241513984));\n"
            + "out.push(look(2, 2483027968));\n"

            // Never backwards, though one of its two programs has ended and
            // the one left has read next to nothing: that is not Windows
            // asking its question a second time.
            + "out.push(look(1, 2000000));\n"
            + "out.push(look(2, 3700000000));\n");

        Assert.Equal(
            [
                "game | windows 0",
                "\"<disc>\\setup_hollow_knight.exe\" /VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART /DIR=\"E:\\Games\\Hollow Knight\"",
                "Installing... (dead) | 0% | Starting. Windows checks the installer first, which can take a few minutes from a disc.",
                "Installing... (dead) | 0% | Starting. Windows checks the installer first, which can take a few minutes from a disc.",
                "Installing... (dead) | 0% | Windows asks whether the installer may make changes. Installing starts when you say Yes.",
                "Installing... (dead) | 32% | Installing Hollow Knight. 32%.",
                "Installing... (dead) | 65% | Installing Hollow Knight. 65%.",
                "Installing... (dead) | 65% | Installing Hollow Knight. 65%.",
                "Installing... (dead) | 95% | Installing Hollow Knight. Nearly done.",
            ],
            went);
    }

    [Fact]
    public void Nearly_done_stays_nearly_done_while_the_installer_does_its_last_steps()
    {
        // Seen through a real menu: the reading over at 91%, "Nearly done",
        // then 40 bytes more, and the bar went back and the line said
        // "About 79 minutes left" until the game was there.
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "showGame(0); doTheThing(); whereGo();\n"
            + "for (var i = 0; i < 30; i++) { look(2, i * 115000000); }\n"
            + "out.push(now());\n"
            + "for (i = 0; i < 6; i++) { look(2, 3335000000); }\n"
            + "out.push(now());\n"
            + "out.push(look(2, 3335000040));\n"
            + "out.push(look(2, 3335000040));\n"

            // And seen on a real set the same night: the installer had only
            // paused, and read on. What was said is not taken back.
            + "out.push(look(2, 3400000000));\n"
            + "out.push(look(2, 3450000000));\n");

        Assert.Equal(
            [
                "Installing... (dead) | 87% | Installing Hollow Knight. 87%. Less than a minute left.",
                "Installing... (dead) | 95% | Installing Hollow Knight. Nearly done.",
                "Installing... (dead) | 95% | Installing Hollow Knight. Nearly done.",
                "Installing... (dead) | 95% | Installing Hollow Knight. Nearly done.",
                "Installing... (dead) | 95% | Installing Hollow Knight. Nearly done.",
                "Installing... (dead) | 95% | Installing Hollow Knight. Nearly done.",
            ],
            went);
    }

    [Fact]
    public void A_big_games_installer_pausing_in_the_middle_is_not_told_as_nearly_done()
    {
        // Seen through a real menu on 20 December 2026, Metro Exodus, 64 GB
        // of installer, twice: a few seconds without reading at 77%, and the
        // line said "Nearly done" for the eight minutes the rest took.
        string[] went = OnThePage(
            ADisc(new AQuietInstall(64_000_000_000, AQuietInstall.TheCurrentKindReads)),
            "showGame(0); doTheThing(); whereGo();\n"
            + "function said() { return now().replace(/([0-9]%[.]) .*$/, '$1'); }\n"
            + "for (var i = 0; i < 1900; i++) { look(2, i * 80000000); }\n"
            + "out.push(said());\n"
            + "for (i = 0; i < 6; i++) { look(2, 151920000000); }\n"
            + "out.push(said());\n"
            + "look(2, 154000000000);\n"
            + "out.push(said());\n"

            // Standing still for a good while is the end, whatever the disc
            // thought was left.
            + "for (i = 0; i < 25; i++) { look(2, 154000000000); }\n"
            + "out.push(said());\n");

        Assert.Equal(
            [
                "Installing... (dead) | 77% | Installing Hollow Knight. 77%.",
                "Installing... (dead) | 77% | Installing Hollow Knight. 77%.",
                "Installing... (dead) | 78% | Installing Hollow Knight. 78%.",
                "Installing... (dead) | 95% | Installing Hollow Knight. Nearly done.",
            ],
            went);
    }

    [Fact]
    public void An_installer_of_a_kind_nobody_measured_gets_a_bar_that_claims_no_figure()
    {
        string[] went = OnThePage(
            ADisc(new AQuietInstall(1241513984, 0)),
            "showGame(0); doTheThing(); whereGo();\n"
            + "out.push(look(2, 900000000));\n");

        Assert.Equal(["Installing... (dead) | 100% dim | Installing Hollow Knight."], went);
    }

    [Fact]
    public void Nothing_else_starts_and_the_menu_stays_while_a_game_installs()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight, HollowKnight),
            "showGame(0); doTheThing(); whereGo(); look(2, 1241513984);\n"

            // The same button again, and another game's.
            + "doTheThing(); showGame(1); doTheThing();\n"
            + "out.push('started ' + jobs.length + ' | ' + screenIs());\n"
            + "showGame(0); doExit();\n"
            + "out.push('closed ' + closed + ' | ' + lineIs());\n");

        Assert.Equal(
            [
                "started 1 | game",
                "closed false | Hollow Knight is still installing. The menu stays until it is done.",
            ],
            went);
    }

    // ------------------------------------------------------ when it is over

    [Fact]
    public void Installed_is_what_the_registry_says_whatever_number_the_installer_left()
    {
        // GOG's current installers leave a crash's number after every quiet
        // install, with the game whole.
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "showGame(0); doTheThing(); whereGo(); look(2, 3700000000);\n"
            + "installedNow['Hollow Knight'] = true; over = true; code = -1073740771; tick();\n"
            + "out.push(now());\n"
            + "out.push('more looks ' + window.timers.length);\n"
            + "doExit(); out.push('closed ' + closed);\n");

        Assert.Equal(
            [
                "Play | no bar | Hollow Knight is installed in E:\\Games\\Hollow Knight. Play starts it.",
                "more looks 0",

                // What the stood-in window writes down when it is closed.
                "close",
                "closed true",
            ],
            went);
    }

    [Fact]
    public void No_to_Windows_question_says_so_and_Install_asks_the_quiet_way_again()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "showGame(0); doTheThing(); whereGo(); look(1, 0);\n"
            + "over = true; code = 2; tick();\n"
            + "out.push(now());\n"
            + "over = false; doTheThing(); tick(); out.push(screenIs() + ' | windows ' + windows.length);\n");

        Assert.Equal(
            [
                "Install | no bar | Hollow Knight was not installed, because the installer was not allowed to start or was cancelled. Install tries again.",
                "asking | windows 0",
            ],
            went);
    }

    [Fact]
    public void An_install_that_broke_sends_the_next_press_to_GOGs_own_window()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight),
            "showGame(0); doTheThing(); whereGo(); look(2, 500000000);\n"
            + "over = true; code = 3; tick();\n"
            + "out.push(now());\n"
            + "over = false; doTheThing(); tick(); out.push(screenIs() + ' | started ' + jobs.length + ' | windows ' + windows.join(','));\n");

        Assert.Equal(
            [
                "Install | no bar | Hollow Knight was not installed. The installer stopped part way. Install opens GOG's own installer, which says more.",
                "game | started 1 | windows setup_hollow_knight.exe",
            ],
            went);
    }

    /// <summary>The folder of games stood in a real place, and an installer that copies half a game into it.</summary>
    private const string AnInstallerThatCopies =
        "var fso = new ActiveXObject('Scripting.FileSystemObject');\n"
        + "kept = [DISCROOT + BACKSLASH + 'games']; var goes = kept[0] + BACKSLASH + 'Hollow Knight';\n"
        + "function copies(name) { if (!fso.FolderExists(kept[0])) { fso.CreateFolder(kept[0]); } if (!fso.FolderExists(goes)) { fso.CreateFolder(goes); } fso.CreateTextFile(goes + BACKSLASH + name).Close(); }\n"
        + "function holds() { var list = [], each; if (!fso.FolderExists(goes)) { return 'gone'; } for (each = new Enumerator(fso.GetFolder(goes).Files); !each.atEnd(); each.moveNext()) { list.push(each.item().Name); } return list.join(',') || 'empty'; }\n";

    [Fact]
    public void The_disc_taken_out_part_way_is_said_and_Install_is_quiet_again_once_it_is_back()
    {
        string[] went = OnThePage(
            ADisc(HollowKnight),
            AnInstallerThatCopies
            + "var onTheDisc1 = DISCROOT + BACKSLASH + 'setup_hollow_knight.exe';\n"
            + "showGame(0); doTheThing(); whereGo(); look(2, 500000000);\n"
            + "copies('half.pak'); fso.MoveFile(onTheDisc1, onTheDisc1 + '.out');\n"
            + "over = true; code = 5; tick();\n"
            + "out.push(tail(now()) + ' | its folder ' + holds());\n"
            + "fso.MoveFile(onTheDisc1 + '.out', onTheDisc1); over = false; doTheThing(); whereGo();\n"
            + "out.push('windows ' + windows.length + ' | failed ' + DISC.games[0].quietFailed + ' | started ' + jobs.length);\n");

        Assert.Equal(
            [
                "Install | no bar | Hollow Knight was not installed, because the disc was taken out. What had been copied was removed. Put the disc back in, and Install tries again. | its folder gone",
                "windows 0 | failed undefined | started 2",
            ],
            went);
    }

    [Fact]
    public void An_install_that_broke_part_way_has_what_it_copied_removed_and_says_so()
    {
        // Measured: a damaged part left 7 GB, no uninstaller and the same
        // number as somebody saying No.
        string[] went = OnThePage(
            ADisc(HollowKnight),
            AnInstallerThatCopies
            + "showGame(0); doTheThing(); whereGo(); look(2, 500000000);\n"
            + "copies('half.pak'); fso.GetFile(goes + BACKSLASH + 'half.pak').Attributes = 1;\n"
            + "over = true; code = 5; tick();\n"
            + "out.push(tail(now()));\n"
            + "out.push('its folder ' + holds() + ', the folder of games there ' + fso.FolderExists(kept[0]));\n"
            + "over = false; doTheThing(); tick(); out.push(screenIs() + ' | windows ' + windows.join(','));\n");

        Assert.Equal(
            [
                "Install | no bar | Hollow Knight was not installed. The installer stopped part way, and what it had copied was removed. Install opens GOG's own installer, which says more.",
                "its folder gone, the folder of games there true",
                "game | windows setup_hollow_knight.exe",
            ],
            went);
    }

    [Theory]
    // GOG's uninstaller, whatever its number, is written at the very end.
    [InlineData("unins000.exe")]
    [InlineData("UNINS001.EXE")]
    public void A_game_that_is_whole_and_only_was_not_recognised_is_never_removed(string uninstaller)
    {
        // The registry's name for it matched nothing, or Windows did not answer.
        string[] went = OnThePage(
            ADisc(HollowKnight),
            AnInstallerThatCopies
            + "showGame(0); doTheThing(); whereGo(); look(2, 500000000);\n"
            + "copies('game.exe'); copies('" + uninstaller + "');\n"
            + "over = true; code = 5; tick();\n"
            + "out.push(tail(now()));\n"
            + "out.push('its folder ' + holds().toLowerCase());\n");

        Assert.Equal(
            [
                "Install | no bar | Hollow Knight is in <disc>\\games\\Hollow Knight, but the menu cannot find it among the games on this PC. Start it from that folder.",
                "its folder game.exe," + uninstaller.ToLowerInvariant(),
            ],
            went);
    }

    [Fact]
    public void A_folder_that_was_there_before_the_install_is_never_removed()
    {
        // An older install, or a folder somebody keeps saves in.
        string[] went = OnThePage(
            ADisc(HollowKnight),
            AnInstallerThatCopies
            + "copies('save.dat');\n"
            + "showGame(0); doTheThing(); whereGo(); look(2, 500000000);\n"
            + "copies('half.pak');\n"
            + "over = true; code = 5; tick();\n"
            + "out.push(tail(now()));\n"
            + "out.push('its folder ' + holds());\n");

        Assert.Equal(
            [
                "Install | no bar | Hollow Knight was not installed. The installer stopped part way, and what it had copied is still in <disc>\\games\\Hollow Knight. Install opens GOG's own installer, which says more.",
                "its folder half.pak,save.dat",
            ],
            went);
    }

    [Fact]
    public void No_to_Windows_question_removes_nothing_even_from_a_folder_that_appeared_meanwhile()
    {
        // The same number a break leaves. Nothing was read, so nothing in
        // that folder is this install's.
        string[] went = OnThePage(
            ADisc(HollowKnight),
            AnInstallerThatCopies
            + "showGame(0); doTheThing(); whereGo(); look(1, 600000);\n"
            + "copies('somebody elses.txt');\n"
            + "over = true; code = 5; tick();\n"
            + "out.push(tail(now()));\n"
            + "out.push('its folder ' + holds());\n"
            + "over = false; doTheThing(); tick(); out.push(screenIs() + ' | windows ' + windows.length);\n");

        Assert.Equal(
            [
                "Install | no bar | Hollow Knight was not installed, because the installer was not allowed to start or was cancelled. Install tries again.",
                "its folder somebody elses.txt",
                "asking | windows 0",
            ],
            went);
    }

    [Fact]
    public void The_figures_reach_the_page_only_for_a_game_that_installs_quietly()
    {
        string page = MenuWriter.MenuPage(ADisc(new AQuietInstall(1241513984, 290, 5261334938)));

        Assert.Contains("quiet: 1, reads: 290, bytes: 1241513984, needs: 5261334938}", page, StringComparison.Ordinal);

        // The other game's line is as it always was, to the letter.
        Assert.Equal(
            MenuWriter.MenuPage(ADisc(quietly: null)),
            page.Replace(", quiet: 1, reads: 290, bytes: 1241513984, needs: 5261334938}", "}", StringComparison.Ordinal));

        // What the game takes is left out when nobody knows it.
        Assert.Contains("quiet: 1, reads: 290, bytes: 1241513984}", MenuWriter.MenuPage(ADisc(HollowKnight)), StringComparison.Ordinal);

        // And how many parts, only for an installer that has them.
        Assert.Contains(
            "quiet: 1, reads: 310, bytes: 8360420845, parts: 2}",
            MenuWriter.MenuPage(ADisc(new AQuietInstall(8360420845, 310, Parts: 2))),
            StringComparison.Ordinal);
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
