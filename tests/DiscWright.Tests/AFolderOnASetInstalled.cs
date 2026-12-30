using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// A folder of game files spread over several discs, installed like a game:
/// asked once where it goes, copied straight there, and written down so the
/// button says Play.
/// </summary>
/// <remarks>
/// It was the last place the menu talked about an installer that was not
/// there: "Its installer is copied off them and put back together", a
/// button saying "Copy and install", a folder named "... installer", and
/// nothing written down. The owner, on 17 December 2026: just the bar and
/// what somebody needs to set. The decisions are asked of <c>menu.js</c> by
/// <c>cscript</c>. The page is its own script against two folders stood in
/// for discs, copied by the menu's real engine into the test's own folder,
/// with what is written down kept by the test and never put on the machine.
/// </remarks>
public sealed class AFolderOnASetInstalled : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwsetf_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _disc1;

    private readonly string _disc2;

    public AFolderOnASetInstalled()
    {
        _disc1 = Path.Combine(_folder, "disc1");
        _disc2 = Path.Combine(_folder, "disc2");
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Directory.CreateDirectory(_folder).FullName + @"\menu.js");

        Directory.CreateDirectory(Path.Combine(_disc1, "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_disc2, "AUTORUN"));
        File.WriteAllText(Path.Combine(_disc1, "game.exe"), "the game");
        File.WriteAllText(Path.Combine(_disc1, "data.pak.dwpart01"), "ABC");
        File.WriteAllText(Path.Combine(_disc2, "data.pak.dwpart02"), "DEFG");

        // Read-only, as everything on a CD is.
        File.SetAttributes(Path.Combine(_disc1, "game.exe"), FileAttributes.ReadOnly);

        SetEntry[] entries =
        [
            new(1, "game.exe", "a0", 8),
            new(1, "data.pak.dwpart01", "a1", 3),
            new(2, "data.pak.dwpart02", "c3", 4),
        ];
        SetJoin[] joins = [new("data.pak", "e5", 7, ["data.pak.dwpart01", "data.pak.dwpart02"])];

        foreach ((string disc, int number) in new[] { (_disc1, 1), (_disc2, 2) })
        {
            File.WriteAllText(Path.Combine(disc, "AUTORUN", "menu.hta"), "<hta/>");
            File.WriteAllText(
                Path.Combine(disc, SetManifest.FileName),
                SetManifest.For("BIG GAME", entries, number, 2, "CD-R 700 MB", DateTimeOffset.UtcNow, joins));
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
    [InlineData("{ name: 'x', runs: '' }", "false", "true")]
    [InlineData("{ name: 'x' }", "false", "true")]
    // A game with an installer is not one, and neither is anything while an add-on is fetched.
    [InlineData("{ name: 'x', runs: 'setup.exe' }", "false", "false")]
    [InlineData("{ name: 'x', runs: '' }", "true", "false")]
    public void A_game_on_a_set_with_nothing_to_install_it_is_a_folder_of_files(string game, string fetching, string isOne)
    {
        Assert.Equal(isOne, Ask($"String(aSetsGameIsAFolderOfFiles({game}, {fetching}))"));
    }

    [Theory]
    [InlineData("'Bright Falls', 'C:\\\\Users\\\\dw\\\\Games\\\\Bright Falls', 9878424781, 107374182400, '', { ok: 0, total: 453 }, 3, null",
        "Install|Bright Falls comes on 3 discs. It goes in C:\\Users\\dw\\Games\\Bright Falls. It needs 9.2 GB, and that drive has 100 GB free.|Install||false")]
    // A set several games share says which discs this one is on.
    [InlineData("'Bright Falls', 'C:\\\\Users\\\\dw\\\\Games\\\\Bright Falls', 9878424781, -1, '', { ok: 0, total: 453 }, 3, [2, 3]",
        "Install|Bright Falls is on discs 2 and 3 of this set. It goes in C:\\Users\\dw\\Games\\Bright Falls. It needs 9.2 GB.|Install||false")]
    // Part of it copied on another day, and all of it.
    [InlineData("'Bright Falls', 'C:\\\\Users\\\\dw\\\\Games\\\\Bright Falls', 4294967296, 107374182400, '', { ok: 200, total: 453 }, 3, null",
        "Install|Part of it is already copied off the discs. It goes in C:\\Users\\dw\\Games\\Bright Falls. It needs 4 GB, and that drive has 100 GB free.|Install||false")]
    [InlineData("'Bright Falls', 'C:\\\\Users\\\\dw\\\\Games\\\\Bright Falls', 0, 107374182400, '', { ok: 453, total: 453, complete: true }, 3, null",
        "Install|It is already copied off the discs. It is in C:\\Users\\dw\\Games\\Bright Falls.|Install||false")]
    // No room, and a drive a game cannot go on: said, and the button is dead.
    [InlineData("'Bright Falls', 'C:\\\\Users\\\\dw\\\\Games\\\\Bright Falls', 9878424781, 1073741824, '', { ok: 0, total: 453 }, 3, null",
        "Install|Bright Falls comes on 3 discs. It goes in C:\\Users\\dw\\Games\\Bright Falls. That drive has 1 GB free and the game needs 9.2 GB. Change folder picks another place.|Install||true")]
    [InlineData("'Bright Falls', 'E:\\\\Games\\\\Bright Falls', 9878424781, -1, 'There is no drive E: on this PC.', { ok: 0, total: 453 }, 3, null",
        "Install|Bright Falls comes on 3 discs. It goes in E:\\Games\\Bright Falls. There is no drive E: on this PC. Change folder picks another place.|Install||true")]
    public void The_page_asks_where_the_game_goes_in_the_words_every_installs_page_uses(string asked, string page)
    {
        Assert.Equal(
            page,
            Ask($"(function (p) {{ return p.headline + '|' + p.says + '|' + p.go + '|' + p.note + '|' + p.short; }}(aSetsFolderPageSays({asked})))"));
    }

    [Fact]
    public void The_page_says_nothing_of_an_installer_which_this_game_has_not_got()
    {
        string says = Ask("aSetsFolderPageSays('Bright Falls', 'C:\\\\Games\\\\Bright Falls', 9878424781, 107374182400, '', { ok: 0, total: 453 }, 3, null).says");

        Assert.DoesNotContain("installer", says, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("put back together", says, StringComparison.OrdinalIgnoreCase);
    }

    // ---------------------------------------------------------------- the page

    private static MenuFacts ADisc(string plays = "game.exe") =>
        new(
            "Big Game", "DiscWright.Test", 1, 2, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games: [new MenuGame("Big Game", string.Empty, string.Empty, Plays: plays)]);

    private string AMachineStoodInFor() =>
        "function el(id) { return document.getElementById(id); }\n"
        + "var written = [], started = [], opened = [], pickerSaid = [], picks = [], there = null;\n"

        // What is written down is kept here and never put on the machine,
        // and where a game would go by itself is this test's own folder.
        + "writeAFolderGameDown = function (w) { written.push(tail(w.path) + ' | ' + w.gameName + ' | ' + (w.exe ? tail(w.exe) : 'nothing starts it')); there = { exe: w.exe, dir: w.path }; return true; };\n"
        + "whereTheGameIs = function () { return there; };\n"
        + "whereTheLastFolderGameWent = function () { return ''; };\n"
        + "thePersonsOwnFolder = function () { return TEMP + BACKSLASH + 'home'; };\n"
        + "startIt = function (what) { started.push(tail(what)); return ''; };\n"
        + "openTheFolder = function (where) { opened.push(tail(where)); return ''; };\n"
        + "pickAFolder = function (title) { pickerSaid.push(title); return picks.length ? picks.shift() : null; };\n"
        + "otherPlacesToLook = function () { return []; };\n"
        + "ejectTheDisc = function () { return false; };\n"
        + "function tail(text) { return String(text).split(TEMP).join('<temp>'); }\n"
        + "function pageIs() { return el('whereScreen').style.display === 'block' ? tail(el('whereHeadline').innerText + ' | ' + el('whereSays').innerText.replace(/that drive has [0-9.]+ [MG]B free/, 'that drive has room') + ' | ' + el('whereGo').innerText + ' | note=' + el('whereNote').innerText) : 'no page'; }\n"
        + "function now() { return el('doIt').innerText.split(String.fromCharCode(8230)).join('...') + (el('doIt').parentNode.className.indexOf('dead') >= 0 ? ' (dead)' : '') + ' | ' + tail(el('stillWanted').innerText); }\n"
        + "function discTwoGoesIn() { document.URL = " + ThePageOnADiscOfASet.AsJScript(new Uri(Path.Combine(_disc2, "AUTORUN", "menu.hta")).AbsoluteUri) + "; WHERE = null; }\n"
        + "SET = loadTheSet();\n"

        // Never where the set would put a copy unasked on the machine this
        // runs on: everything a test copies stays in its own folder.
        + "theShare().dir = TEMP + BACKSLASH + 'Proposed' + BACKSLASH + 'Big Game installer';\n"
        + "showTheSet(gameAt(DISC.games, 0));\n";

    [Fact]
    public void One_press_asks_where_it_goes_copies_both_discs_there_and_the_button_says_Play()
    {
        string[] went = OnThePage(
            "out.push(now());\n"
            + "doTheThing(); out.push(pageIs());\n"
            + "whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "out.push(now() + ' | asking ' + gatheringAFolder.asking + ' | bar ' + el('restoreBar').style.display + ' ' + el('restoreBarIn').style.width);\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return written.length > 0; });\n"
            + "out.push(written.join(' + '));\n"
            + "out.push(now() + ' | started ' + started.length + ' opened ' + opened.length + ' closed ' + closed + ' busy ' + restoring.busy + ' remove ' + (el('removeTheCopy').style.display || 'never shown'));\n"

            // Play, pressed, starts it from where it went.
            + "doTheThing(); out.push(started.join(' + ') + ' | alerts ' + alerts.length);\n");

        Same(
            [
                "Install | It comes on 2 discs. Install asks for each in turn.",
                "Install | Big Game comes on 2 discs. It goes in <temp>\\home\\Games\\Big Game. It needs 22 bytes, and that drive has room. | Install | note=",
                // With no installer to run afterwards the discs are the whole of the bar.
                "Installing... (dead) | Put disc 2 in. Installing carries on by itself once it is there. | asking false | bar block 73%",
                "<temp>\\home\\Games\\Big Game | Big Game | <temp>\\home\\Games\\Big Game\\game.exe",

                // Nothing is started behind anybody's back, the menu stays,
                // and the copy is the game: it is never offered for removal.
                "Play | Big Game is installed in <temp>\\home\\Games\\Big Game. Play starts it. | started 0 opened 0 closed false busy false remove never shown",
                // And the menu gets out of the game's way, as it does on any disc.
                "close",
                "<temp>\\home\\Games\\Big Game\\game.exe | alerts 0",
            ],
            went);

        string game = Path.Combine(_folder, "home", "Games", "Big Game");

        Assert.Equal("ABCDEFG", File.ReadAllText(Path.Combine(game, "data.pak")));
        Assert.Equal("the game", File.ReadAllText(Path.Combine(game, "game.exe")));

        // A game copied so that it can save can save.
        Assert.False(File.GetAttributes(Path.Combine(game, "game.exe")).HasFlag(FileAttributes.ReadOnly));
        Assert.False(Directory.Exists(Path.Combine(_folder, "Proposed")), "nothing goes where an installer's copy was proposed");
    }

    [Fact]
    public void A_disc_taken_out_while_it_is_read_is_asked_for_again_and_the_copy_carries_on()
    {
        string[] went = OnThePage(
            "var files = new ActiveXObject('Scripting.FileSystemObject'), disc2 = " + ThePageOnADiscOfASet.AsJScript(_disc2) + ", copies = 0, copyForReal = copyTheSetDisc;\n"

            // Gone from the drive just as its files begin to copy.
            + "copyTheSetDisc = function (work) { copies++; if (copies === 2) { files.MoveFolder(disc2, disc2 + ' out'); } copyForReal(work); };\n"
            + "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return copies === 2 && (restoring.wanting > 0 || alerts.length > 0); });\n"
            + "out.push(now() + ' | alerts ' + alerts.length + ' | asked for disc ' + restoring.wanting);\n"
            + "files.MoveFolder(disc2 + ' out', disc2);\n"
            + "pump(function () { return written.length > 0; });\n"
            + "out.push(now() + ' | alerts ' + alerts.length + ' | copies ' + copies);\n");

        Same(
            [
                "Installing... (dead) | Put disc 2 in. Installing carries on by itself once it is there. | alerts 0 | asked for disc 2",
                "Play | Big Game is installed in <temp>\\home\\Games\\Big Game. Play starts it. | alerts 0 | copies 3",
            ],
            went);

        Assert.Equal("ABCDEFG", File.ReadAllText(Path.Combine(_folder, "home", "Games", "Big Game", "data.pak")));
    }

    [Fact]
    public void A_disc_still_in_the_drive_with_a_file_that_will_not_copy_is_said_to_be_scratched()
    {
        File.Delete(Directory.GetFiles(_disc2, "*.dwpart02", SearchOption.AllDirectories).Single());

        string[] went = OnThePage(
            "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return alerts.length > 0; });\n"
            + "out.push(tail(alerts.join(' + ')).replace(/\\s+/g, ' '));\n"
            + "out.push(now() + ' | busy ' + restoring.busy);\n");

        Same(
            [
                "1 of the files on this disc would not copy. It may be scratched. Press Install to try again, or copy them in Explorer into <temp>\\home\\Games\\Big Game.",
                "Install | Part of it has been read off the discs already. Install carries on from there. | busy false",
            ],
            went);
    }

    [Fact]
    public void With_nothing_picked_to_start_it_the_button_says_Open()
    {
        string[] went = OnThePage(
            "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return written.length > 0; });\n"
            + "out.push(written.join(' + '));\n"
            + "out.push(now() + ' | started ' + started.length + ' opened ' + opened.length);\n"
            + "doTheThing(); out.push('pressed: opened ' + opened.join(' + ') + ' | started ' + started.length);\n",
            plays: string.Empty);

        Same(
            [
                "<temp>\\home\\Games\\Big Game | Big Game | nothing starts it",
                "Open | Big Game is installed in <temp>\\home\\Games\\Big Game. Open shows its folder. | started 0 opened 0",
                "pressed: opened <temp>\\home\\Games\\Big Game | started 0",
            ],
            went);
    }

    [Fact]
    public void Change_folder_moves_where_the_discs_are_copied_and_Cancel_copies_nothing()
    {
        string other = Path.Combine(_folder, "Elsewhere");
        Directory.CreateDirectory(other);

        string[] went = OnThePage(
            "doTheThing();\n"

            // The picker closed changes nothing.
            + "whereChange(); out.push(pageIs());\n"
            + "picks.push(" + ThePageOnADiscOfASet.AsJScript(other) + "); whereChange(); out.push(pageIs());\n"
            + "out.push(pickerSaid[0]);\n"
            + "out.push(tail(theShare().dir));\n"
            + "whereCancel(); out.push(pageIs() + ' | ' + now() + ' | timers ' + window.timers.length + ' | asking ' + gatheringAFolder.asking);\n"

            // The next press asks again, and the folder picked is still the answer.
            + "doTheThing(); out.push(pageIs());\n");

        Same(
            [
                "Install | Big Game comes on 2 discs. It goes in <temp>\\home\\Games\\Big Game. It needs 22 bytes, and that drive has room. | Install | note=",
                "Install | Big Game comes on 2 discs. It goes in <temp>\\Elsewhere\\Big Game. It needs 22 bytes, and that drive has room. | Install | note=",
                "Where should Big Game go? A folder named Big Game is made inside the one you pick.",
                "<temp>\\Elsewhere\\Big Game",
                "no page | Install | It comes on 2 discs. Install asks for each in turn. | timers 0 | asking false",
                "Install | Big Game comes on 2 discs. It goes in <temp>\\Elsewhere\\Big Game. It needs 22 bytes, and that drive has room. | Install | note=",
            ],
            went);

        Assert.False(Directory.Exists(Path.Combine(other, "Big Game")), "nothing is made before Install is pressed");
    }

    [Fact]
    public void What_an_older_menu_copied_into_its_installer_folder_stays_there_and_is_the_game()
    {
        // Disc 1 copied by an older menu, into the folder that one proposed.
        string before = Path.Combine(_folder, "Proposed", "Big Game installer");
        Directory.CreateDirectory(before);
        File.WriteAllText(Path.Combine(before, "game.exe"), "the game");
        File.WriteAllText(Path.Combine(before, "data.pak.dwpart01"), "ABC");

        string[] went = OnThePage(
            "doTheThing(); out.push(pageIs());\n"
            + "whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return written.length > 0; });\n"
            + "out.push(written.join(' + '));\n");

        Same(
            [
                // Said where it really is, and no disc is copied a second time.
                "Install | Part of it is already copied off the discs. It goes in <temp>\\Proposed\\Big Game installer. It needs 12 bytes, and that drive has room. | Install | note=",
                "<temp>\\Proposed\\Big Game installer | Big Game | <temp>\\Proposed\\Big Game installer\\game.exe",
            ],
            went);

        Assert.False(Directory.Exists(Path.Combine(_folder, "home")), "nothing is copied to a second place");
    }

    private static void Same(string[] expected, string[] went) =>
        Assert.True(expected.SequenceEqual(went), "went:\n" + string.Join("\n", went));

    private string[] OnThePage(string test, string plays = "game.exe")
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(ADisc(plays)),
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
