using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// An install paused and carried on. The owner, on 18 December 2026: "pause /
/// resume install". While the discs of a set are read, Pause is under the
/// bar. Pressed, the bar is left standing where it was, the button says
/// Resume, and Resume asks nothing again.
/// </summary>
/// <remarks>
/// <para>
/// The decisions are asked of <c>menu.js</c> by itself. The page is the real
/// one over two real folders standing for discs, with a real copy made by
/// the same hidden jobs a disc's menu starts, held in the middle of a file
/// so the pause lands where a person's would.
/// </para>
/// <para>
/// Nothing here pauses GOG's installer, and nothing in the menu does: see
/// "An install paused, and carried on" in <c>menu.js</c> for what was
/// measured and why.
/// </para>
/// </remarks>
public sealed class AnInstallPaused : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwpause_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _disc1;

    private readonly string _disc2;

    public AnInstallPaused()
    {
        _disc1 = Path.Combine(_folder, "disc1");
        _disc2 = Path.Combine(_folder, "disc2");
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Directory.CreateDirectory(_folder).FullName + @"\menu.js");

        Directory.CreateDirectory(Path.Combine(_disc1, "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_disc2, "AUTORUN"));
        File.WriteAllText(Path.Combine(_disc1, "game.exe"), "the game");
        File.WriteAllText(Path.Combine(_disc1, "a.pak"), "AAAAAAAAAAAA");
        File.WriteAllText(Path.Combine(_disc1, "b.pak"), "BBBBBBBBBBBBBBBBBBBB");
        File.WriteAllText(Path.Combine(_disc2, "c.pak"), "CCCCCCCCCC");

        SetEntry[] entries =
        [
            new(1, "game.exe", "a0", 8),
            new(1, "a.pak", "a1", 12),
            new(1, "b.pak", "b2", 20),
            new(2, "c.pak", "c3", 10),
        ];

        foreach ((string disc, int number) in new[] { (_disc1, 1), (_disc2, 2) })
        {
            File.WriteAllText(Path.Combine(disc, "AUTORUN", "menu.hta"), "<hta/>");
            File.WriteAllText(
                Path.Combine(disc, SetManifest.FileName),
                SetManifest.For("BIG GAME", entries, number, 2, "CD-R 700 MB", DateTimeOffset.UtcNow, []));
        }
    }

    public void Dispose()
    {
        try
        {
            foreach (FileInfo file in new DirectoryInfo(_folder).EnumerateFiles("*", SearchOption.AllDirectories))
            {
                file.Attributes = FileAttributes.Normal;
            }

            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    // ------------------------------------------------------------- decisions

    [Theory]
    [InlineData("true, true, true, false, false", "true")]
    // Never at work as one thing, or at work for another game.
    [InlineData("false, true, true, false, false", "false")]
    [InlineData("true, false, true, false, false", "false")]
    // Not stopped by hand: a refusal, or a disc that would not copy.
    [InlineData("true, true, false, false, false", "false")]
    // At work again.
    [InlineData("true, true, true, true, false", "false")]
    // Installed in the meantime, some other way: it is a game with Play.
    [InlineData("true, true, true, false, true", "false")]
    public void A_set_is_paused_when_its_own_install_was_stopped_by_hand_and_waits(string asked, string paused)
    {
        Assert.Equal(paused, Ask($"String(aSetIsPausedAsOne({asked}))"));
    }

    [Fact]
    public void The_small_button_says_Pause_for_an_install_and_Stop_for_a_copy_that_is_only_a_copy()
    {
        Assert.Equal("Pause", Ask("whatStoppingACopyIsCalled(true, false)"));
        Assert.Equal("Stop", Ask("whatStoppingACopyIsCalled(false, false)"));
        Assert.Equal("Stop", Ask("whatStoppingACopyIsCalled(false, true)"));

        // From the press until the copy has ended: "Pausing" and an ellipsis.
        Assert.Equal(
            "Pausing|8|8230",
            Ask("(function (says) { return says.substring(0, 7) + '|' + says.length + '|' + says.charCodeAt(7); }(whatStoppingACopyIsCalled(true, true)))"));
    }

    [Theory]
    // A disc is read: there, and live.
    [InlineData("true, true, false", "shown live")]
    [InlineData("true, false, false", "shown live")]
    // From the press until the copy has ended: there, greyed.
    [InlineData("true, true, true", "shown greyed")]
    // A set installed as one thing between its discs, or while its installer runs: in its place, greyed.
    [InlineData("false, true, false", "shown greyed")]
    // Paused: in its place still, greyed, with Resume above it. Seen on this
    // PC on 20 December 2026: it went, Exit moved up into its place, and a
    // second press where Pause had been would have closed the menu.
    [InlineData("false, false, false, true", "shown greyed")]
    // Nothing at work.
    [InlineData("false, false, false", "not shown")]
    [InlineData("false, false, false, false", "not shown")]
    public void The_small_button_keeps_its_place_for_as_long_as_a_set_installs_as_one(string asked, string stands)
    {
        Assert.Equal(
            stands,
            Ask($"(function (s) {{ return s.shown ? 'shown ' + (s.live ? 'live' : 'greyed') : 'not shown'; }}(howTheSmallButtonStands({asked})))"));
    }

    [Fact]
    public void Between_discs_the_small_button_stays_where_it_was_so_Exit_never_moves_under_the_pointer()
    {
        string[] went = OnThePage(
            "var GOES = TEMP + BACKSLASH + 'home' + BACKSLASH + 'Games' + BACKSLASH + 'Big Game';\n"
            + "out.push('before: ' + small());\n"
            + "held = '2 of 3';\n"
            + "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.copying === held; });\n"
            + "out.push('a disc is read: ' + small());\n"
            + "held = '';\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "out.push('the next disc is waited for: ' + small() + ' | ' + now());\n"

            // Pressed where there is nothing to pause, it does nothing.
            + "stopTheCopy(); out.push('pressed then: ' + small() + ' | stopping ' + restoring.stopping + ' | busy ' + restoring.busy);\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return written.length > 0; });\n"
            + "out.push('over: ' + small() + ' | ' + dots(el('doIt').innerText));\n");

        Same(
            [
                "before: not shown",
                "a disc is read: Pause",
                "the next disc is waited for: Pause (dead) | Installing... (dead) | Put disc 2 in. Installing carries on by itself once it is there.",
                "pressed then: Pause (dead) | stopping false | busy true",
                "over: not shown | Play",
            ],
            went);
    }

    [Fact]
    public void The_line_says_where_it_was_paused_and_what_Resume_does()
    {
        Assert.Equal("Paused at 35%. Resume carries on from there.", Ask("whatAPausedSetSays(35)"));
        Assert.Equal("Paused. Resume carries on from there.", Ask("whatAPausedSetSays(0)"));
        Assert.Equal("Resume", Ask("A_PAUSED_SET_SAYS_ON_ITS_BUTTON"));
    }

    // ---------------------------------------------------------------- the page

    private static MenuFacts ADisc(string runs = "") =>
        new(
            "Big Game", "DiscWright.Test", 1, 2, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games: [new MenuGame("Big Game", runs, string.Empty, Plays: runs.Length == 0 ? "game.exe" : string.Empty)]);

    private string AMachineStoodInFor() =>
        "function el(id) { return document.getElementById(id); }\n"
        + "var written = [], started = [], there = null;\n"

        // What is written down is kept here and never put on the machine,
        // and where a game would go by itself is this test's own folder.
        + "writeAFolderGameDown = function (w) { written.push(tail(w.path)); there = { exe: w.exe, dir: w.path }; return true; };\n"
        + "whereTheGameIs = function () { return there; };\n"
        + "whereTheLastFolderGameWent = function () { return ''; };\n"
        + "thePersonsOwnFolder = function () { return TEMP + BACKSLASH + 'home'; };\n"
        + "theFoldersGogKeeps = function () { return []; };\n"
        + "startIt = function (what) { started.push(tail(what)); return ''; };\n"
        + "openTheFolder = function () { return ''; };\n"
        + "pickAFolder = function () { return null; };\n"
        + "otherPlacesToLook = function () { return []; };\n"
        + "ejectTheDisc = function () { return false; };\n"
        + "function tail(text) { return String(text).split(TEMP).join('<temp>'); }\n"
        + "function dots(text) { return String(text).split(String.fromCharCode(8230)).join('...'); }\n"
        + "function page() { return el('whereScreen').style.display === 'block' ? 'the page that asks where' : 'no page'; }\n"
        + "function now() { return dots(el('doIt').innerText) + (el('doIt').parentNode.className.indexOf('dead') >= 0 ? ' (dead)' : '') + ' | ' + tail(el('stillWanted').innerText); }\n"
        + "function small() { var b = el('stopTheCopy'); return b.style.display === 'block' ? dots(b.innerText) + (String(b.className || '').indexOf('dead') >= 0 ? ' (dead)' : '') : 'not shown'; }\n"
        + "function bar() { return el('restoreBar').style.display === 'block' ? el('restoreBarIn').style.width : 'no bar'; }\n"
        + "function inTheFolder(name) { return new ActiveXObject('Scripting.FileSystemObject').FileExists(GOES + BACKSLASH + name); }\n"
        + "function discTwoGoesIn() { document.URL = " + ThePageOnADiscOfASet.AsJScript(new Uri(Path.Combine(_disc2, "AUTORUN", "menu.hta")).AbsoluteUri) + "; WHERE = null; }\n"

        // A copy held in the middle of one file, as a big file is for
        // minutes on a real disc: its job is never said to be done while
        // that file is the one being read.
        + "var held = '', reallyDone = jobIsDone;\n"
        + "jobIsDone = function (job) { return held && restoring.copying === held ? false : reallyDone(job); };\n"
        + "SET = loadTheSet();\n"

        // Never where the set would put a copy unasked on the machine this
        // runs on: everything a test copies stays in its own folder.
        + "theShare().dir = TEMP + BACKSLASH + 'Proposed' + BACKSLASH + 'Big Game installer';\n"
        + "showTheSet(gameAt(DISC.games, 0));\n";

    [Fact]
    public void Pause_leaves_the_bar_standing_and_Resume_carries_on_without_asking_again()
    {
        string[] went = OnThePage(
            "var GOES = TEMP + BACKSLASH + 'home' + BACKSLASH + 'Games' + BACKSLASH + 'Big Game';\n"
            + "held = '2 of 3';\n"
            + "doTheThing(); out.push(page());\n"
            + "whereGo();\n"
            + "pump(function () { return restoring.copying === held; });\n"
            + "out.push(now().split(/ [0-9]+%/).join(' N%') + ' | small button: ' + small());\n"

            // Pause, and pressed again before the copy has ended.
            + "stopTheCopy(); out.push('pressed: ' + small());\n"
            + "stopTheCopy(); out.push('pressed again: ' + small() + ' | stopping ' + restoring.stopping);\n"
            + "pump(function () { return restoring.stopped; });\n"
            + "var at = asOne.percent;\n"
            + "out.push(now().split(' at ' + at + '%').join(' at where it was') + ' | small button: ' + small() + ' | busy ' + restoring.busy);\n"

            // Pressed where Pause was, while paused: nothing, and the menu is still there.
            + "stopTheCopy(); out.push('pressed while paused: ' + small() + ' | ' + dots(el('doIt').innerText) + ' | stopping ' + restoring.stopping);\n"
            + "out.push('the bar stands where it was: ' + (bar() === at + '%') + ', past the first file and short of the end: ' + (at >= 24 && at < 100));\n"
            + "out.push('copied before the pause: ' + inTheFolder('a.pak') + ' | the file it was in the middle of: ' + inTheFolder('b.pak') + ' | the one after it: ' + inTheFolder('game.exe'));\n"

            // The screen drawn again, as it is when somebody comes back to it.
            + "showGame(0); out.push(now().split(' at ' + at + '%').join(' at where it was') + ' | bar there ' + (bar() === at + '%'));\n"

            // Resume: nothing is asked again, and the bar never goes back.
            + "held = '';\n"
            + "doTheThing(); out.push(page() + ' | ' + dots(el('doIt').innerText) + ' | never back ' + (asOne.percent >= at));\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "out.push(now() + ' | bar ' + bar() + ' | never back ' + (asOne.percent >= at));\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return written.length > 0; });\n"
            + "out.push(now() + ' | small button: ' + small() + ' | alerts ' + alerts.length);\n");

        Same(
            [
                "the page that asks where",
                "Installing... (dead) | Installing Big Game. N%. | small button: Pause",
                "pressed: Pausing... (dead)",
                "pressed again: Pausing... (dead) | stopping true",
                "Resume | Paused at where it was. Resume carries on from there. | small button: Pause (dead) | busy false",
                "pressed while paused: Pause (dead) | Resume | stopping false",
                "the bar stands where it was: true, past the first file and short of the end: true",
                "copied before the pause: true | the file it was in the middle of: false | the one after it: false",
                "Resume | Paused at where it was. Resume carries on from there. | bar there true",
                "no page | Installing... | never back true",
                // Forty of fifty bytes are off disc 1. What was copied before
                // the pause is counted once.
                "Installing... (dead) | Put disc 2 in. Installing carries on by itself once it is there. | bar 80% | never back true",
                "Play | Big Game is installed in <temp>\\home\\Games\\Big Game. Play starts it. | small button: not shown | alerts 0",
            ],
            went);

        string game = Path.Combine(_folder, "home", "Games", "Big Game");

        // And what it left is the whole game, the file read twice included.
        Assert.Equal("the game", File.ReadAllText(Path.Combine(game, "game.exe")));
        Assert.Equal("AAAAAAAAAAAA", File.ReadAllText(Path.Combine(game, "a.pak")));
        Assert.Equal("BBBBBBBBBBBBBBBBBBBB", File.ReadAllText(Path.Combine(game, "b.pak")));
        Assert.Equal("CCCCCCCCCC", File.ReadAllText(Path.Combine(game, "c.pak")));
    }

    [Fact]
    public void Pause_pressed_as_the_last_file_of_a_disc_ends_is_a_pause()
    {
        string[] went = OnThePage(
            // Pressed in the moment between the last file and what comes after it.
            "var reallyWritable = makeItWritable; makeItWritable = function (files, path) { if (/game[.]exe$/.test(path)) { stopTheCopy(); } return reallyWritable(files, path); };\n"
            + "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.stopped || restoring.wanting > 0; });\n"
            + "out.push(now().replace(/[0-9]+%/, 'N%') + ' | small button: ' + small() + ' | busy ' + restoring.busy + ' stopping ' + restoring.stopping);\n"
            + "makeItWritable = reallyWritable; doTheThing();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "out.push(now());\n");

        Same(
            [
                "Resume | Paused at N%. Resume carries on from there. | small button: Pause (dead) | busy false stopping false",
                "Installing... (dead) | Put disc 2 in. Installing carries on by itself once it is there.",
            ],
            went);
    }

    [Fact]
    public void A_game_uninstalled_and_installed_again_is_asked_where_it_goes()
    {
        string[] went = OnThePage(
            "forgetAFolderGame = function () { return true; }; aCopyIsStillThere = function () { return false; };\n"
            + "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return written.length > 0; });\n"
            + "out.push(now().split(' | ')[0]);\n"
            + "uninstalling.game = gameAt(DISC.games, 0); uninstalling.how = { kind: 'folder', folder: there.dir, key: 'k' };\n"
            + "new ActiveXObject('Scripting.FileSystemObject').DeleteFolder(there.dir, true); there = null; theUninstallIsOver(null);\n"
            + "out.push(now()); doTheThing(); out.push(page());\n"
            + "whereGo(); out.push('one bar and one word: ' + aSetIsBusyAsOne() + ' ' + dots(el('doIt').innerText));\n"
            + "pump(function () { return restoring.wanting > 0; });\n");

        Same(["Play", "Install | Big Game is uninstalled.", "the page that asks where", "one bar and one word: true Installing..."], went);
    }

    [Fact]
    public void A_paused_game_that_was_installed_some_other_way_in_the_meantime_is_a_game_with_Play()
    {
        string[] went = OnThePage(
            "var GOES = TEMP + BACKSLASH + 'home' + BACKSLASH + 'Games' + BACKSLASH + 'Big Game';\n"
            + "held = '2 of 3';\n"
            + "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.copying === held; });\n"
            + "stopTheCopy();\n"
            + "pump(function () { return restoring.stopped; });\n"
            + "out.push(dots(el('doIt').innerText));\n"
            + "there = { exe: GOES + BACKSLASH + 'game.exe', dir: GOES };\n"
            + "showGame(0); out.push(now() + ' | bar ' + bar());\n");

        Same(["Resume", "Play |  | bar no bar"], went);
    }

    [Fact]
    public void The_folder_a_set_is_copied_into_can_be_seen_when_it_is_paused_and_when_it_carries_on()
    {
        // As the top folder of a stick is marked, and robocopy carries over.
        foreach (string disc in new[] { _disc1, _disc2 })
        {
            new DirectoryInfo(disc).Attributes |= FileAttributes.Hidden | FileAttributes.System;
        }

        string[] went = OnThePage(
            "var GOES = TEMP + BACKSLASH + 'home' + BACKSLASH + 'Games' + BACKSLASH + 'Big Game';\n"
            + "function seen() { return (new ActiveXObject('Scripting.FileSystemObject').GetFolder(GOES).Attributes & 6) === 0; }\n"
            + "held = '2 of 3';\n"
            + "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.copying === held; });\n"
            + "stopTheCopy(); pump(function () { return restoring.stopped; });\n"
            + "out.push('paused: ' + seen());\n"
            + "held = ''; doTheThing(); pump(function () { return restoring.wanting > 0; });\n"
            + "out.push('disc 1 done: ' + seen());\n");

        Same(["paused: true", "disc 1 done: true"], went);
    }

    [Fact]
    public void A_copy_that_is_only_a_copy_still_says_Stop_and_Stopped_and_Install()
    {
        // A game whose installer opens its own window is copied and then
        // installed, as it always was, and its small button says what it
        // always said.
        string[] went = OnThePage(
            "held = '2 of 3';\n"
            + "doTheThing(); if (page() !== 'no page') { whereGo(); }\n"
            + "pump(function () { return restoring.copying === held; });\n"
            + "out.push('small button: ' + small());\n"
            + "stopTheCopy(); out.push('pressed: ' + small());\n"
            + "pump(function () { return restoring.stopped; });\n"
            + "out.push(now().split('. ')[0] + ' | small button: ' + small() + ' | bar ' + bar());\n",
            runs: "game.exe");

        Same(
            [
                "small button: Stop",
                "pressed: Stop (dead)",
                "Install | Stopped | small button: not shown | bar no bar",
            ],
            went);
    }

    private static void Same(string[] expected, string[] went) =>
        Assert.True(expected.SequenceEqual(went), "went:\n" + string.Join("\n", went));

    private string[] OnThePage(string test, string runs = "")
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(ADisc(runs)),
            new Uri(Path.Combine(_disc1, "AUTORUN", "menu.hta")).AbsoluteUri,
            "var TEMP = " + ThePageOnADiscOfASet.AsJScript(_folder) + ";\n"
                + AMachineStoodInFor() + test + "WScript.Echo(out.join('\\n'));\n");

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
