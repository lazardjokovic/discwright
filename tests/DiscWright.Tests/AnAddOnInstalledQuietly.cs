using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// An add-on installed from the disc's menu without GOG's window: which ones,
/// the command, how it is known to be installed, what is said, and that the
/// page starts it, holds the buttons and draws the bar.
/// </summary>
/// <remarks>
/// Asked for by the owner on 17 December 2026: an add-on is to install from
/// the menu the same way the game does. The figures are the ones measured on
/// the test machine the next day, with Metro Exodus's The Two Colonels and
/// Sam's Story: no folder told, the game's found by itself, no window, and
/// each registered beside the game with the number of a crash left behind.
/// The decisions are asked of <c>menu.js</c> by <c>cscript</c>; the page is
/// its own script against a page and a machine stood in for.
/// </remarks>
public sealed class AnAddOnInstalledQuietly : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwaddon_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _disc;

    public AnAddOnInstalledQuietly()
    {
        _disc = Path.Combine(_folder, "disc");
        Directory.CreateDirectory(Path.Combine(_disc, "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_disc, "Add-ons"));
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));

        File.WriteAllText(Path.Combine(_disc, "setup_metro.exe"), "an installer");
        File.WriteAllText(Path.Combine(_disc, "Add-ons", "setup_colonels.exe"), "an installer");
        File.WriteAllText(Path.Combine(_disc, "Add-ons", "setup_sam.exe"), "an installer");
        File.WriteAllText(Path.Combine(_disc, "Add-ons", "setup_sam-1.bin"), "part one");
        File.WriteAllText(Path.Combine(_disc, "Add-ons", "Soundtrack Installer.exe"), "an installer");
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

    // ------------------------------------------------------------ which ones

    [Theory]
    [InlineData("{ name: 'x', runs: 'Add-ons/setup_x.exe', quiet: 1 }", "true")]
    // Not one DiscWright said is GOG's: a patch, a soundtrack's own setup.
    [InlineData("{ name: 'x', runs: 'Add-ons/setup_x.exe' }", "false")]
    [InlineData("{ name: 'x', runs: 'Add-ons/setup_x.exe', quiet: 0 }", "false")]
    [InlineData("{ name: 'x', runs: '', quiet: 1 }", "false")]
    // Not a second time for one that broke while this menu was open.
    [InlineData("{ name: 'x', runs: 'Add-ons/setup_x.exe', quiet: 1, quietFailed: true }", "false")]
    [InlineData("null", "false")]
    public void Only_an_add_on_the_disc_says_is_GOGs_is_installed_quietly(string addOn, string quietly)
    {
        Assert.Equal(quietly, Ask($"String(anAddOnInstallsQuietly({addOn}))"));
    }

    [Fact]
    public void The_command_is_the_games_switches_and_no_folder_because_an_add_on_finds_its_game()
    {
        Assert.Equal(
            "\"D:\\Add-ons\\setup_colonels.exe\" /VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART",
            Ask("theQuietAddOnCommand('D:\\\\Add-ons\\\\setup_colonels.exe')"));
    }

    // --------------------------------------------- how it is known installed

    [Theory]
    // Something GOG registered that was not there before.
    [InlineData("{ '0:1407287452': '2026-12-18 01:23:00' }", "{ '0:1407287452': '2026-12-18 01:23:00', '0:2063590233': '2026-12-18 01:24:58' }", "true")]
    // The same thing with a later date: an add-on put on a second time.
    [InlineData("{ '0:2063590233': '2026-12-18 01:24:58' }", "{ '0:2063590233': '2026-12-18 02:40:11' }", "true")]
    // Nothing changed: it did not install, whatever number it left.
    [InlineData("{ '0:1407287452': '2026-12-18 01:23:00' }", "{ '0:1407287452': '2026-12-18 01:23:00' }", "false")]
    [InlineData("{}", "{}", "false")]
    // Something taken away meanwhile is not something installed.
    [InlineData("{ '0:1': 'a', '0:2': 'b' }", "{ '0:1': 'a' }", "false")]
    // Nothing could be asked before it started.
    [InlineData("null", "{ '0:2063590233': '2026-12-18 01:24:58' }", "true")]
    public void An_add_on_is_installed_when_GOG_registered_something_since_it_was_started(string before, string after, string registered)
    {
        Assert.Equal(registered, Ask($"String(gogHasRegisteredSomethingSince({before}, {after}))"));
    }

    [Theory]
    // The number of a crash, with everything in place: measured on both add-ons.
    [InlineData("true", -1073740771, 3709696800, "true|The Two Colonels is installed.")]
    [InlineData("true", 0, 3709696800, "true|The Two Colonels is installed.")]
    // Windows' question answered No, or the installer refused before it began.
    [InlineData("false", 5, 2000000, "false|The Two Colonels was not installed, because the installer was not allowed to start or was cancelled. Its button tries again.")]
    [InlineData("false", 1, 553729, "false|The Two Colonels was not installed, because the installer was not allowed to start or was cancelled. Its button tries again.")]
    // Broke part way: a part that cannot be read, a drive that filled.
    [InlineData("false", 5, 2000000000, "false|The Two Colonels was not installed. The installer stopped part way. Its button opens GOG's own installer, which says more.")]
    [InlineData("false", -1073740771, 3709696800, "false|The Two Colonels was not installed. The installer stopped part way. Its button opens GOG's own installer, which says more.")]
    public void What_is_said_when_it_is_over_is_what_the_registry_says_and_never_the_number(string registered, int code, long read, string left)
    {
        Assert.Equal(
            left,
            Ask($"(function (l) {{ return l.installed + '|' + l.says; }}(whatAQuietAddOnLeft('The Two Colonels', {registered}, {code}, {read})))"));
    }

    [Fact]
    public void What_GOG_has_registered_is_asked_of_this_machine_without_falling_over()
    {
        // Whatever machine this runs on, with GOG games or none: an answer
        // and not an error, each date a string.
        Assert.Equal(
            "ok",
            Ask("(function (r) { for (var id in r) { if (typeof r[id] !== 'string' || !/^[01]:/.test(id)) { return 'wrong: ' + id; } } return 'ok'; }(whatGogHasRegistered()))"));
    }

    // ---------------------------------------------------------------- the page

    private static MenuFacts ADisc() =>
        new(
            "Metro Exodus", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games:
            [
                new MenuGame(
                    "Metro Exodus", "setup_metro.exe", string.Empty,
                    Given:
                    [
                        new MenuAddOn("Metro Exodus - The Two Colonels", "Add-ons/setup_colonels.exe", null, new AQuietInstall(1_244_369_488, AQuietInstall.TheCurrentKindReads)),
                        new MenuAddOn("Metro Exodus - Sam's Story", "Add-ons/setup_sam.exe", ["Add-ons/setup_sam-1.bin", "Add-ons/setup_sam-2.bin"], new AQuietInstall(6_725_781_542, AQuietInstall.TheCurrentKindInPartsReads, Parts: 2)),
                        new MenuAddOn("Soundtrack", "Add-ons/Soundtrack Installer.exe"),
                    ]),
                new MenuGame("The Other", "setup_other.exe", string.Empty),
            ]);

    private const string AMachineStoodInFor =
        "function el(id) { return document.getElementById(id); }\n"
        + "var windows = [], jobs = [], installedNow = { 'Metro Exodus': true }, doing = { workers: 0, read: 0 }, over = false, code = 0, registered = { '0:1407287452': '2026-12-18 01:23:00' };\n"
        + "whereTheGameIs = function (name) { return installedNow[name] ? { exe: 'C:/G/g.exe', dir: 'C:/G' } : null; };\n"
        + "startIt = function (what) { windows.push(String(what).split(BACKSLASH).pop()); return ''; };\n"
        + "installerIsRunning = function () { return false; };\n"
        + "startAJob = function (command) { jobs.push(command); return { flag: 'none' }; };\n"
        + "jobIsDone = function () { return over; };\n"
        + "jobCode = function () { return code; };\n"
        + "whatAQuietInstallerIsDoing = function () { return doing; };\n"
        + "whatGogHasRegistered = function () { var copy = {}, id; for (id in registered) { copy[id] = registered[id]; } return copy; };\n"
        + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
        + "function buttonIs() { return el('doIt').innerText + (el('doIt').parentNode.className.indexOf('dead') >= 0 ? ' (dead)' : ''); }\n"
        + "function addOnsAre() { var h = el('addOns').innerHTML, dead = h.split('btn dead').length - 1, all = h.split('class=\"btn').length - 1; return dead + ' of ' + all + ' dead'; }\n"
        + "function addOnSays(n) { return el('addOn' + n).innerText.split(String.fromCharCode(8230)).join('...'); }\n"
        + "function barIs() { return el('restoreBar').style.display === 'block' ? el('restoreBarIn').style.width : 'no bar'; }\n"
        + "function lineIs() { return el('stillWanted').innerText; }\n"
        + "function now() { return buttonIs() + ' | ' + addOnsAre() + ' | ' + barIs() + ' | ' + lineIs(); }\n"
        + "function look(workers, read) { doing = { workers: workers, read: read }; tick(); return now(); }\n"
        + "function tail(text) { return String(text).split(DISCROOT).join('<disc>'); }\n";

    [Fact]
    public void Its_button_starts_it_saying_nothing_and_the_games_bar_shows_how_far_it_is()
    {
        string[] went = OnThePage(
            "showGame(0); out.push(now()); runTheAddOn(0);\n"
            + "out.push('windows ' + windows.length + ' | ' + tail(jobs[0]));\n"
            + "out.push(addOnSays(0) + ' | ' + now());\n"
            + "out.push(look(1, 2000000));\n"
            + "out.push(look(2, 1804335757));\n"

            // Another add-on's button, and the game's own, pressed meanwhile.
            + "runTheAddOn(1); runTheAddOn(2); doTheThing(); out.push('started ' + jobs.length + ' windows ' + windows.length + ' closed=' + closed);\n"
            + "out.push(look(2, 3709696800));\n"

            // Over, with the number of a crash and the add-on registered.
            + "registered['0:2063590233'] = '2026-12-18 01:24:58'; over = true; code = -1073740771; tick();\n"
            + "out.push(addOnSays(0) + ' | ' + now());\n"
            + "out.push('timers ' + window.timers.length + ' busy ' + restoring.busy + ' failed ' + DISC.games[0].addOns[0].quietFailed);\n");

        Assert.Equal(
            [
                "Play | 0 of 3 dead | no bar |",

                // No window of GOG's, and no folder told.
                "windows 0 | \"<disc>\\Add-ons\\setup_colonels.exe\" /VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART",
                "Installing... | Play (dead) | 3 of 3 dead | 0% | Starting. Windows checks the installer first, which can take a few minutes from a disc.",
                "Play (dead) | 3 of 3 dead | 0% | Windows asks whether the installer may make changes. Installing starts when you say Yes.",
                "Play (dead) | 3 of 3 dead | 47% | Installing The Two Colonels. 47%.",
                "started 1 windows 0 closed=false",
                "Play (dead) | 3 of 3 dead | 95% | Installing The Two Colonels. Nearly done.",
                "The Two Colonels | Play | 0 of 3 dead | no bar | The Two Colonels is installed.",
                "timers 0 busy false failed undefined",
            ],
            went);
    }

    [Fact]
    public void Nearly_done_once_said_is_not_taken_back_when_the_installer_reads_on()
    {
        // Seen on a real set on 18 December 2026: five seconds without
        // reading at 91%, "Nearly done", and then "92%" again.
        string[] went = OnThePage(
            "showGame(0); runTheAddOn(0);\n"
            + "out.push(look(2, 3464324654));\n"
            + "for (var n = 0; n < 6; n++) { look(2, 3464324654); }\n"
            + "out.push(now());\n"
            + "out.push(look(2, 3500000000));\n"
            + "out.push(look(2, 3550000000));\n");

        Assert.Equal(
            [
                "Play (dead) | 3 of 3 dead | 91% | Installing The Two Colonels. 91%.",
                "Play (dead) | 3 of 3 dead | 95% | Installing The Two Colonels. Nearly done.",
                "Play (dead) | 3 of 3 dead | 95% | Installing The Two Colonels. Nearly done.",
                "Play (dead) | 3 of 3 dead | 95% | Installing The Two Colonels. Nearly done.",
            ],
            went);
    }

    [Fact]
    public void An_add_on_pausing_with_a_good_deal_left_is_not_told_as_nearly_done()
    {
        // The game's own rule, seen on Metro Exodus on 20 December 2026: a
        // few seconds without reading are the end only with little left.
        // Here a slow disc, 10 MB a look, stops with eighty looks' worth to go.
        string[] went = OnThePage(
            "showGame(0); runTheAddOn(0);\n"
            + "function said() { return now().replace(/([0-9]%[.]) .*$/, '$1'); }\n"
            + "for (var n = 0; n < 291; n++) { look(2, n * 10000000); }\n"
            + "out.push(said());\n"
            + "for (n = 0; n < 6; n++) { look(2, 2900000000); }\n"
            + "out.push(said());\n"
            + "for (n = 0; n < 25; n++) { look(2, 2900000000); }\n"
            + "out.push(said());\n");

        Assert.Equal(
            [
                "Play (dead) | 3 of 3 dead | 76% | Installing The Two Colonels. 76%.",
                "Play (dead) | 3 of 3 dead | 76% | Installing The Two Colonels. 76%.",
                "Play (dead) | 3 of 3 dead | 95% | Installing The Two Colonels. Nearly done.",
            ],
            went);
    }

    [Fact]
    public void The_disc_taken_out_part_way_is_said_and_its_button_is_quiet_again()
    {
        string[] went = OnThePage(
            "var fso = new ActiveXObject('Scripting.FileSystemObject'), itself = DISCROOT + BACKSLASH + 'Add-ons' + BACKSLASH + 'setup_colonels.exe';\n"
            + "showGame(0); runTheAddOn(0); look(2, 2000000000);\n"
            + "fso.MoveFile(itself, itself + '.out'); over = true; code = 5; tick(); out.push(now());\n"
            + "fso.MoveFile(itself + '.out', itself); over = false; runTheAddOn(0);\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.length);\n");

        Assert.Equal(
            [
                "Play | 0 of 3 dead | no bar | The Two Colonels was not installed, because the disc was taken out. Put the disc back in, and its button tries again.",
                "started 2 windows 0",
            ],
            went);
    }

    [Fact]
    public void One_that_breaks_is_said_so_and_its_button_opens_GOGs_own_window_the_next_time()
    {
        string[] went = OnThePage(
            "showGame(0); runTheAddOn(0); look(2, 2000000000);\n"

            // Its programs gone and nothing counted any more, a look before
            // the menu hears it is over: what it had read is not forgotten,
            // or this would be said as one that never began.
            + "look(0, 0);\n"
            + "over = true; code = 5; tick();\n"
            + "out.push(now());\n"
            + "over = false; runTheAddOn(0);\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.join(','));\n");

        Assert.Equal(
            [
                "Play | 0 of 3 dead | no bar | The Two Colonels was not installed. The installer stopped part way. Its button opens GOG's own installer, which says more.",
                "started 1 windows setup_colonels.exe",
            ],
            went);
    }

    [Fact]
    public void One_whose_installer_is_already_running_is_said_so_and_nothing_is_started()
    {
        string[] went = OnThePage(
            "var asked = []; installerIsRunning = function (exe) { asked.push(exe); return true; };\n"
            + "showGame(0); runTheAddOn(0);\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.length + ' | ' + now());\n"
            + "out.push(alerts.join(' / ') + ' | asked of ' + asked.join());\n");

        Assert.Equal(
            [
                "started 0 windows 0 | Play | 0 of 3 dead | no bar |",
                "The Two Colonels is already being installed. Wait for that to finish, and press this again only if it is still wanted. | asked of setup_colonels.exe",
            ],
            went);
    }

    [Fact]
    public void One_with_a_part_missing_from_the_disc_is_said_so_and_nothing_is_started()
    {
        // Measured on a game: started like this, GOG's installer puts up a
        // box of its own asking for the part, and waits on it for ever.
        string[] went = OnThePage(
            "showGame(0); runTheAddOn(1);\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.length + ' | ' + now());\n"
            + "out.push(alerts.join(' / '));\n");

        Assert.Equal(
            [
                "started 0 windows 0 | Play | 0 of 3 dead | no bar |",
                "Sam's Story cannot be installed from this disc. Part 2 of 2 of its installer is not on it: setup_sam-2.bin",
            ],
            went);
    }

    [Fact]
    public void One_in_parts_that_are_all_there_is_started()
    {
        File.WriteAllText(Path.Combine(_disc, "Add-ons", "setup_sam-2.bin"), "part two");

        string[] went = OnThePage(
            "showGame(0); runTheAddOn(1);\n"
            + "out.push('alerts ' + alerts.length + ' | ' + tail(jobs[0]));\n"
            + "out.push(look(2, 10424961390));\n");

        Assert.Equal(
            [
                "alerts 0 | \"<disc>\\Add-ons\\setup_sam.exe\" /VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART",
                "Play (dead) | 3 of 3 dead | 47% | Installing Sam's Story. 47%.",
            ],
            went);
    }

    [Fact]
    public void Windows_question_answered_No_is_said_so_and_its_button_tries_again_the_same_way()
    {
        string[] went = OnThePage(
            "showGame(0); runTheAddOn(0); look(1, 2000000);\n"
            + "over = true; code = 5; tick();\n"
            + "out.push(now());\n"
            + "over = false; runTheAddOn(0);\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.length);\n");

        Assert.Equal(
            [
                "Play | 0 of 3 dead | no bar | The Two Colonels was not installed, because the installer was not allowed to start or was cancelled. Its button tries again.",
                "started 2 windows 0",
            ],
            went);
    }

    [Fact]
    public void Uninstall_stays_where_it_is_drawn_dead_while_an_add_on_installs_and_answers_again_after()
    {
        string[] went = OnThePage(
            "function uninstallIs() { return el('uninstallIt').style.display + ' [' + el('uninstallIt').className + ']'; }\n"
            + "showGame(0); out.push(uninstallIs()); runTheAddOn(0); out.push(uninstallIs());\n"

            // Pressed meanwhile: no page.
            + "uninstallIt(); out.push('asking ' + uninstalling.asking + ' ' + uninstallIs());\n"
            + "registered['0:2063590233'] = '2026-12-18 01:24:58'; over = true; tick(); out.push(uninstallIs());\n"

            // And the same for one that opens GOG's own window.
            + "runTheAddOn(2); out.push(addOnRunning !== null && windows.length + ' window, ' + uninstallIs());\n"
            + "for (var i = 0; i < 40 && addOnRunning !== null; i++) { tick(); }\n"
            + "out.push((addOnRunning === null) + ' ' + uninstallIs());\n");

        Assert.Equal(
            ["block [btn]", "block [btn dead]", "asking false block [btn dead]", "block [btn]", "1 window, block [btn dead]", "true block [btn]"],
            went);
    }

    [Fact]
    public void An_add_on_the_disc_does_not_say_is_GOGs_opens_its_own_window_as_it_always_did()
    {
        string[] went = OnThePage(
            "showGame(0); runTheAddOn(2);\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.join(',') + ' | ' + barIs() + ' | ' + lineIs());\n");

        Assert.Equal(
            ["started 0 windows Soundtrack Installer.exe | no bar | Installing Soundtrack. This menu waits for the installer and says when it is done."],
            went);
    }

    [Fact]
    public void An_add_on_is_not_started_on_a_game_that_is_running_and_the_menu_says_to_close_it()
    {
        string[] went = OnThePage(
            "var askedOf = [], runs = true;\n"
            + "aGameIsRunningFrom = function (folder) { askedOf.push(folder); return runs; };\n"
            + "showGame(0); runTheAddOn(0);\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.length + ' | asked of ' + askedOf.join() + ' | ' + alerts.join(' / ') + ' | ' + now());\n"

            // Closed, and pressed again: it starts, and nothing more is said.
            + "runs = false; alerts = []; runTheAddOn(0);\n"
            + "out.push('started ' + jobs.length + ' | alerts ' + alerts.length + ' | ' + buttonIs());\n");

        Assert.Equal(
            [
                "started 0 windows 0 | asked of C:/G | Metro Exodus is running. Close it, then press The Two Colonels again. | Play | 0 of 3 dead | no bar |",
                "started 1 | alerts 0 | Play (dead)",
            ],
            went);
    }

    [Fact]
    public void An_add_on_that_opens_its_own_window_is_not_asked_about_since_its_installer_says_so_itself()
    {
        string[] went = OnThePage(
            "var askedOf = [];\n"
            + "aGameIsRunningFrom = function (folder) { askedOf.push(folder); return true; };\n"
            + "showGame(0); runTheAddOn(2);\n"
            + "out.push('windows ' + windows.join(',') + ' | asked ' + askedOf.length + ' | alerts ' + alerts.length);\n");

        Assert.Equal(["windows Soundtrack Installer.exe | asked 0 | alerts 0"], went);
    }

    [Fact]
    public void Before_its_game_is_installed_an_add_on_starts_nothing()
    {
        string[] went = OnThePage(
            "installedNow = {}; showGame(0); runTheAddOn(0);\n"
            + "out.push('started ' + jobs.length + ' windows ' + windows.length + ' | ' + now());\n");

        Assert.Equal(["started 0 windows 0 | Install | 3 of 3 dead | no bar |"], went);
    }

    private string[] OnThePage(string test)
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(ADisc()),
            new Uri(Path.Combine(_disc, "AUTORUN", "menu.hta")).AbsoluteUri,
            "var DISCROOT = " + ThePageOnADiscOfASet.AsJScript(_disc) + ";\n"
                + AMachineStoodInFor + test + "WScript.Echo(out.join('\\n'));\n");

        return went.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n    WScript.Echo("
                + expression + ");\n  </script>\n</job>\n",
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
