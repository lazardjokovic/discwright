using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// A game spread over several discs installed without GOG's window: asked
/// once where the game goes, the discs copied as a set always was, and the
/// installer then run saying nothing into the folder that was asked about.
/// </summary>
/// <remarks>
/// The owner, on 17 December 2026: just the bar and what somebody needs to
/// set, "no confusing text, copy and install etc". A set asked where its
/// installer went under a button saying "Copy and install", and GOG's own
/// window then asked where the game went. The decisions are asked of
/// <c>menu.js</c> by <c>cscript</c>. The page is its own script against two
/// folders stood in for discs, copied by the menu's real engine, with only
/// the installer itself and the machine's answers stood in for.
/// </remarks>
public sealed class ASetInstalledQuietly : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwsetq_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _disc1;

    private readonly string _disc2;

    private readonly string _games;

    public ASetInstalledQuietly()
    {
        _disc1 = Path.Combine(_folder, "disc1");
        _disc2 = Path.Combine(_folder, "disc2");
        _games = Path.Combine(_folder, "Games");
        Directory.CreateDirectory(_games);
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));

        Directory.CreateDirectory(Path.Combine(_disc1, "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_disc2, "AUTORUN"));
        File.WriteAllText(Path.Combine(_disc1, "setup_big.exe"), "the installer");
        File.WriteAllText(Path.Combine(_disc1, "setup_big-1.bin.dwpart01"), "ABC");
        File.WriteAllText(Path.Combine(_disc2, "setup_big-1.bin.dwpart02"), "DEFG");

        SetEntry[] entries =
        [
            new(1, "setup_big.exe", "a0", 13),
            new(1, "setup_big-1.bin.dwpart01", "a1", 3),
            new(2, "setup_big-1.bin.dwpart02", "c3", 4),
        ];
        SetJoin[] joins = [new("setup_big-1.bin", "e5", 7, ["setup_big-1.bin.dwpart01", "setup_big-1.bin.dwpart02"])];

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
    [InlineData("{ runs: 'setup.exe', quiet: 1 }", "false", "true")]
    // GOG's own window for a game the disc does not say is quiet, and after one that broke.
    [InlineData("{ runs: 'setup.exe' }", "false", "false")]
    [InlineData("{ runs: 'setup.exe', quiet: 1, quietFailed: true }", "false", "false")]
    // An add-on being fetched off the discs has a page of its own.
    [InlineData("{ runs: 'setup.exe', quiet: 1 }", "true", "false")]
    public void A_game_on_a_set_is_installed_quietly_when_the_disc_says_it_can_be(string game, string fetching, string quietly)
    {
        Assert.Equal(quietly, Ask($"String(aSetsGameInstallsQuietly({game}, {fetching}))"));
    }

    [Theory]
    [InlineData(@"D:\\Games\\Metro Exodus", "Metro Exodus", @"D:\Games\Metro Exodus installer")]
    [InlineData(@"D:\\Games\\Metro Exodus\\", "Metro Exodus", @"D:\Games\Metro Exodus installer")]
    // Straight on a drive: beside it there, and never a path with no drive.
    [InlineData(@"E:\\Metro Exodus", "Metro Exodus", @"E:\Metro Exodus installer")]
    public void Its_installer_is_put_back_together_beside_where_the_game_goes(string gameFolder, string name, string copy)
    {
        Assert.Equal(copy, Ask($"whereASetsCopyGoesBeside('{gameFolder}', '{name}')"));
    }

    [Theory]
    // Nothing copied anywhere: beside the game.
    [InlineData(0, 0, "beside")]
    // Some of it where it was going before, and none beside: it stays, and no disc is copied twice.
    [InlineData(0, 3, "before")]
    // Some beside the game: there, whatever is elsewhere.
    [InlineData(2, 0, "beside")]
    [InlineData(2, 3, "beside")]
    public void What_is_already_copied_off_a_disc_is_not_copied_again_for_the_sake_of_where_it_sits(int beside, int before, string stays)
    {
        Assert.Equal(stays, Ask($"whereASetsCopyStays('beside', 'before', {beside}, {before})"));
    }

    [Theory]
    // Nothing copied: how it comes, where it goes, what it takes while it installs.
    [InlineData("'Metro Exodus', 'D:\\\\Games\\\\Metro Exodus', 73014444032, 80530636800, true, 214748364800, '', { ok: 0, total: 19 }, 3, null",
        "Install|Metro Exodus comes on 3 discs. It goes in D:\\Games\\Metro Exodus. It needs 143 GB while it installs, and that drive has 200 GB free.|Install|Installing accepts the game's licence, EULA.txt in its folder.|false")]
    // The disc does not know what the game takes installed: the least it can be, said as that.
    [InlineData("'Metro Exodus', 'D:\\\\Games\\\\Metro Exodus', 73014444032, 68719476736, false, 214748364800, '', { ok: 0, total: 19 }, 3, null",
        "Install|Metro Exodus comes on 3 discs. It goes in D:\\Games\\Metro Exodus. It needs at least 132 GB while it installs, and that drive has 200 GB free.|Install|Installing accepts the game's licence, EULA.txt in its folder.|false")]
    // A set several games share says which discs this one is on.
    [InlineData("'Metro Exodus', 'D:\\\\Games\\\\Metro Exodus', 1073741824, 1073741824, true, -1, '', { ok: 0, total: 19 }, 3, [2, 3]",
        "Install|Metro Exodus is on discs 2 and 3 of this set. It goes in D:\\Games\\Metro Exodus. It needs 2 GB while it installs.|Install|Installing accepts the game's licence, EULA.txt in its folder.|false")]
    // Part of it copied on another day, and all of it.
    [InlineData("'Metro Exodus', 'D:\\\\Games\\\\Metro Exodus', 1073741824, 1073741824, true, 214748364800, '', { ok: 4, total: 19 }, 3, null",
        "Install|Part of it is already copied off the discs. It goes in D:\\Games\\Metro Exodus. It needs 2 GB while it installs, and that drive has 200 GB free.|Install|Installing accepts the game's licence, EULA.txt in its folder.|false")]
    [InlineData("'Metro Exodus', 'D:\\\\Games\\\\Metro Exodus', 0, 1073741824, true, 214748364800, '', { ok: 19, total: 19, complete: true }, 3, null",
        "Install|It is already copied off the discs. It goes in D:\\Games\\Metro Exodus. It needs 1 GB while it installs, and that drive has 200 GB free.|Install|Installing accepts the game's licence, EULA.txt in its folder.|false")]
    // No room: said with both figures, and the button is dead.
    [InlineData("'Metro Exodus', 'D:\\\\Games\\\\Metro Exodus', 73014444032, 80530636800, true, 107374182400, '', { ok: 0, total: 19 }, 3, null",
        "Install|Metro Exodus comes on 3 discs. It goes in D:\\Games\\Metro Exodus. That drive has 100 GB free and it needs 143 GB while it installs. Change folder picks another place.|Install||true")]
    // A drive a game cannot go on.
    [InlineData("'Metro Exodus', 'E:\\\\Games\\\\Metro Exodus', 73014444032, 80530636800, true, -1, 'There is no drive E: on this PC.', { ok: 0, total: 19 }, 3, null",
        "Install|Metro Exodus comes on 3 discs. It goes in E:\\Games\\Metro Exodus. There is no drive E: on this PC. Change folder picks another place.|Install||true")]
    public void The_page_asks_one_thing_where_the_game_goes(string asked, string page)
    {
        Assert.Equal(
            page,
            Ask($"(function (p) {{ return p.headline + '|' + p.says + '|' + p.go + '|' + p.note + '|' + p.short; }}(aQuietSetsPageSays({asked})))"));
    }

    [Fact]
    public void The_page_says_nothing_of_copying_or_of_an_installer()
    {
        string says = Ask("aQuietSetsPageSays('Metro Exodus', 'D:\\\\Games\\\\Metro Exodus', 73014444032, 80530636800, true, 214748364800, '', { ok: 0, total: 19 }, 3, null).says");

        Assert.DoesNotContain("installer", says, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("copied", says, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("put back together", says, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    // All the set needs while it works, less what is whole already.
    [InlineData("[{ bytes: 600 }, { bytes: 400 }], [{ bytes: 300 }], { ok: 0, total: 2, bytes: 1000 }", "1300")]
    [InlineData("[{ bytes: 600 }, { bytes: 400 }], [{ bytes: 300 }], { ok: 1, total: 2, bytes: 1000 }", "800")]
    [InlineData("[{ bytes: 600 }, { bytes: 400 }], [], { ok: 2, total: 2, bytes: 1000, complete: true }", "0")]
    // Never a part of a byte, which is what the page would then say.
    [InlineData("[{ bytes: 3 }, { bytes: 4 }, { bytes: 13 }], [{ bytes: 7 }], { ok: 2, total: 3, bytes: 20 }", "14")]
    public void What_is_still_to_copy_is_counted_for_the_room(string set, string bytes)
    {
        Assert.Equal(bytes, Ask($"String(whatASetStillCopies({set}))"));
    }

    [Theory]
    [InlineData(@"D:\\Games\\X", @"d:\\Games\\X installer", "true")]
    [InlineData(@"D:\\Games\\X", @"E:\\X installer", "false")]
    public void Two_folders_are_on_one_drive_by_their_letter(string one, string other, string same)
    {
        Assert.Equal(same, Ask($"String(onOneDrive('{one}', '{other}'))"));
    }

    // ---------------------------------------------------------------- the page

    private static MenuFacts ADisc(bool quietly = true) =>
        new(
            "Big Game", "DiscWright.Test", 1, 2, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games:
            [
                new MenuGame(
                    "Big Game", "setup_big.exe", string.Empty,
                    Quietly: quietly ? new AQuietInstall(20, AQuietInstall.TheCurrentKindInPartsReads, Parts: 1) : null),
            ]);

    // The installer and the machine's answers stood in for. The discs are
    // copied by the menu's own engine: only a command that is the quiet
    // installer's is kept from running.
    private string AMachineStoodInFor() =>
        "function el(id) { return document.getElementById(id); }\n"
        + "var quietJobs = [], windows = [], installedNow = false, doing = { workers: 0, read: 0 }, over = false, code = 0, pickerSaid = [], picks = [];\n"
        + "var reallyStart = startAJob, reallyDone = jobIsDone, reallyCode = jobCode;\n"
        + "startAJob = function (command) { if (String(command).indexOf('/VERYSILENT') < 0) { return reallyStart(command); } quietJobs.push(command); return { quiet: true }; };\n"
        + "jobIsDone = function (job) { return job && job.quiet ? over : reallyDone(job); };\n"
        + "jobCode = function (job) { return job && job.quiet ? code : reallyCode(job); };\n"
        + "whereTheGameIs = function () { return installedNow ? { exe: 'C:/G/g.exe', dir: 'C:/G' } : null; };\n"
        + "startIt = function (what) { windows.push(String(what).split(BACKSLASH).pop()); return ''; };\n"
        + "installerIsRunning = function () { return false; };\n"
        + "whatAQuietInstallerIsDoing = function () { return doing; };\n"
        + "theFoldersGogKeeps = function () { return []; };\n"
        + "pickAFolder = function (title) { pickerSaid.push(title); return picks.length ? picks.shift() : null; };\n"
        + "otherPlacesToLook = function () { return []; };\n"
        + "ejectTheDisc = function () { return false; };\n"
        + "quietly.picked = " + ThePageOnADiscOfASet.AsJScript(_games) + ";\n"
        + "function tail(text) { return String(text).split(TEMP).join('<temp>'); }\n"
        + "function pageIs() { return el('whereScreen').style.display === 'block' ? tail(el('whereHeadline').innerText + ' | ' + el('whereSays').innerText.replace(/that drive has [0-9.]+ [MG]B free/, 'that drive has room') + ' | ' + el('whereGo').innerText + ' | ' + el('whereNote').innerText) : 'no page'; }\n"
        + "function now() { return el('doIt').innerText.split(String.fromCharCode(8230)).join('...') + (el('doIt').parentNode.className.indexOf('dead') >= 0 ? ' (dead)' : '') + ' | ' + tail(el('stillWanted').innerText); }\n"
        + "function discTwoGoesIn() { document.URL = " + ThePageOnADiscOfASet.AsJScript(new Uri(Path.Combine(_disc2, "AUTORUN", "menu.hta")).AbsoluteUri) + "; WHERE = null; }\n"
        + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
        + "SET = loadTheSet();\n"

        // Where the set would put its installer back together unasked is a
        // folder on the drive with the most room, on whatever machine this
        // runs on. Never there: everything a test copies stays in its own
        // folder.
        + "theShare().dir = TEMP + BACKSLASH + 'Proposed' + BACKSLASH + 'Big Game installer';\n"
        + "showTheSet(gameAt(DISC.games, 0));\n";

    [Fact]
    public void While_a_disc_is_copied_the_line_says_how_long_that_disc_has_left_and_a_new_disc_begins_again()
    {
        string[] went = OnThePage(
            "aSetGoesAsOne(gameAt(DISC.games, 0), true); asOne.looks = [{ at: 1, read: 5 }];\n"
            + "aSetsDiscBeginsAsOne(); out.push('looks kept from the disc before: ' + asOne.looks.length);\n"

            // Half a minute of a disc that gives 1000 bytes a second and brings 200000.
            + "(function () { var at = (new Date()).getTime() - 30000, s; for (s = 0; s < 30; s++) { asOne.looks.push({ at: at + s * 1000, read: s * 1000 }); } }());\n"
            + "restoring.copying = 'big.bin'; restoring.wanting = 0; restoring.done = 10000; restoring.read = 20000; restoring.bytes = 190000; restoring.all = 200000;\n"
            + "out.push(theSetsLineAsOne().replace(/[0-9]+%/, 'N%') + ' | looks ' + asOne.looks.length);\n"

            // Windows would not say how much was read: that look is not one.
            + "asOne.looks = []; restoring.read = undefined;\n"
            + "out.push(theSetsLineAsOne().replace(/[0-9]+%/, 'N%') + ' | looks ' + asOne.looks.length);\n");

        Same(
            [
                "looks kept from the disc before: 0",
                "Installing Big Game. N%. About 3 minutes left on this disc. | looks 31",
                "Installing Big Game. N%. | looks 0",
            ],
            went);
    }

    private const string TheSmallButton =
        "function small() { var b = el('stopTheCopy'); return b.style.display === 'block' ? b.innerText + (String(b.className || '').indexOf('dead') >= 0 ? ' (dead)' : '') : 'gone'; }\n";

    // Filmed on 23 December 2026: between the last disc and the installer the button said Install
    // again for a tenth of a second, and Pause went, so that Exit took its place under the pointer.
    [Fact]
    public void From_the_last_disc_to_the_end_of_the_install_the_buttons_stay_where_they_are()
    {
        string[] went = OnThePage(
            TheSmallButton
            + "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "out.push('waiting: ' + small());\n"

            // What is on the screen while the installer is looked at, which is when Windows paints.
            + "var really = whyItCannotStartQuietly; whyItCannotStartQuietly = function () { out.push('looked at: ' + now() + ' | ' + small() + ' | ' + el('restoreBar').style.display); return really(); };\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return quietJobs.length > 0; });\n"
            + "out.push('started: ' + now() + ' | ' + small());\n"
            + "doing = { workers: 2, read: 31 }; tick(); out.push('installing: ' + now() + ' | ' + small());\n"
            + "installedNow = true; over = true; code = 0; tick();\n"
            + "out.push('over: ' + now() + ' | ' + small());\n");

        Same(
            [
                "waiting: Pause (dead)",
                "looked at: Installing... (dead) | Installing Big Game. 60%. | Pause (dead) | block",
                "started: Installing... (dead) | Installing Big Game. 60%. | Pause (dead)",
                "installing: Installing... (dead) | Installing Big Game. 78%. | Pause (dead)",
                "over: Play | Big Game is installed in <temp>\\Games\\Big Game. Play starts it. | gone",
            ],
            went);
    }

    [Fact]
    public void An_installer_that_may_not_start_after_the_last_disc_leaves_Install_to_press_again()
    {
        string[] went = OnThePage(
            TheSmallButton
            + "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "whyItCannotStartQuietly = function () { return 'It is running already.'; };\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return alerts.length > 0 && !restoring.busy; });\n"
            + "out.push(now() + ' | ' + small() + ' | started ' + quietJobs.length + ' | said ' + alerts.join('/') + ' | bar ' + el('restoreBar').style.display + ' | installing ' + restoring.installing);\n");

        Same(["Install | Every disc has been read. Install finishes it. | gone | started 0 | said It is running already. | bar none | installing false"], went);
    }

    [Fact]
    public void One_press_asks_where_the_game_goes_copies_both_discs_and_installs_with_no_window()
    {
        string[] went = OnThePage(
            "out.push(now());\n"
            + "doTheThing(); out.push(pageIs());\n"
            + "whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "out.push(now() + ' | asking ' + settling.asking + ' | bar ' + el('restoreBar').style.display + ' ' + el('restoreBarIn').style.width);\n"

            // Only the game it was begun for is drawn this way: another game's set, at work
            // on a disc several games share, keeps its own line and bar.
            + "(function () { var mine = asOne.game; asOne.game = { name: 'Another' }; out.push('as one for another game: ' + aSetIsBusyAsOne() + ', for this one: ' + (asOne.game = mine, aSetIsBusyAsOne())); }());\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return quietJobs.length > 0; });\n"
            + "out.push('windows ' + windows.length + ' | ' + tail(quietJobs[0]));\n"
            + "out.push(now() + ' | bar ' + el('restoreBar').style.display);\n"

            // Another press while it installs starts nothing.
            + "doTheThing(); out.push('started ' + quietJobs.length + ' page ' + pageIs());\n"
            + "doing = { workers: 2, read: 31 }; tick(); out.push(now() + ' | ' + el('restoreBarIn').style.width);\n"
            + "(function () { var part = new ActiveXObject('Scripting.FileSystemObject').OpenTextFile(theShare().dir + BACKSLASH + 'setup_big-1.bin'); out.push('put together: ' + part.ReadAll()); part.Close(); }());\n"
            + "installedNow = true; over = true; code = -1073740771; tick();\n"
            + "out.push(now() + ' | bar ' + el('restoreBar').style.display);\n"
            + "out.push('remove: ' + (el('removeTheCopy').style.display || 'never shown') + ' | timers ' + window.timers.length + ' alerts ' + alerts.length + ' | as one ' + asOne.on);\n");

        Same(
            [
                "Install | It comes on 2 discs. Install asks for each in turn.",

                // One question, and nothing of an installer or of copying.
                "Install | Big Game comes on 2 discs. It goes in <temp>\\Games\\Big Game. It needs at least 47 bytes while it installs, and that drive has room. | Install | Installing accepts the game's licence, EULA.txt in its folder.",
                // The page is done with: another game's page on this set is its own again.
                // One word on the button from the press to the end, and the bar stays
                // where the first disc left it while the second is waited for.
                "Installing... (dead) | Put disc 2 in. Installing carries on by itself once it is there. | asking false | bar block 48%",

                // Every file there: the installer is run from beside the game, saying nothing, into the folder asked about.
                "as one for another game: false, for this one: true",
                "windows 0 | \"<temp>\\Games\\Big Game installer\\setup_big.exe\" /VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART /DIR=\"<temp>\\Games\\Big Game\"",

                // The discs were six tenths of the one bar, and the installing is the rest of it:
                // the figure goes on from where it was and does not start again.
                "Installing... (dead) | Installing Big Game. 60%. | bar block",
                "started 1 page no page",
                "Installing... (dead) | Installing Big Game. 78%. | 78%",
                "put together: ABCDEFG",
                "Play | Big Game is installed in <temp>\\Games\\Big Game. Play starts it. | bar none",

                // And what was copied off the discs is gone by itself: it was the means.
                // And it is over: whatever this set does next is not drawn as this install.
                "remove: never shown | timers 0 alerts 0 | as one false",
            ],
            went);

        Assert.False(Directory.Exists(Path.Combine(_games, "Big Game installer")), "the installer's copy is removed once the game is installed");
    }

    [Fact]
    public void Beside_a_game_kept_where_the_menu_may_not_write_the_copy_goes_where_it_always_did()
    {
        string[] went = OnThePage(
            "var asked = []; aFolderCanBeMadeAt = function (files, path) { asked.push(tail(path)); return false; };\n"
            + "doTheThing(); out.push(tail(theShare().goes) + ' | ' + tail(theShare().dir) + ' | asked of ' + asked.join(','));\n");

        Same(["<temp>\\Games\\Big Game | <temp>\\Proposed\\Big Game installer | asked of <temp>\\Games\\Big Game installer"], went);
    }

    [Fact]
    public void Whether_a_folder_can_be_made_is_tried_and_leaves_nothing_behind()
    {
        string[] went = OnThePage(
            "var fso = new ActiveXObject('Scripting.FileSystemObject');\n"
            + "function holds() { return fso.GetFolder(TEMP).SubFolders.Count; } var before = holds();\n"
            + "out.push(aFolderCanBeMadeAt(fso, TEMP + BACKSLASH + 'not' + BACKSLASH + 'yet' + BACKSLASH + 'there') + ' ' + aFolderCanBeMadeAt(fso, TEMP) + ' | left ' + (holds() - before));\n"

            // A drive that is not there, and one that will not have it.
            + "out.push(String(aFolderCanBeMadeAt(fso, '')));\n"
            + "out.push(String(aFolderCanBeMadeAt({ FolderExists: function () { return true; }, BuildPath: function (a, b) { return a + b; }, GetTempName: function () { return 'x'; }, CreateFolder: function () { throw new Error('Permission denied'); } }, 'C:/Program Files')));\n");

        Same(["true true | left 0", "false", "false"], went);
    }

    [Theory]
    [InlineData("makeTheWholePath = function () { throw new Error('Permission denied'); };", "That folder could not be made")]
    [InlineData("setBytesNeeded = function () { return 1e16; };", "There is not enough room")]
    public void After_a_folder_that_will_not_do_the_next_press_asks_where_again(string wrong, string says)
    {
        string[] went = OnThePage(
            "doTheThing();\n" + wrong + "\n"
            + "whereGo(); out.push((alerts.length === 1 && alerts[0].indexOf('" + says + "') === 0) + ' | busy ' + restoring.busy + ' | ' + pageIs());\n"
            + "doTheThing(); out.push('pressed again: ' + pageIs().split(' | ')[0] + ' | alerts ' + alerts.length);\n");

        Same(["true | busy false | no page", "pressed again: Install | alerts 1"], went);
    }

    [Fact]
    public void A_copy_that_will_not_be_removed_is_offered_on_its_button_as_it_always_was()
    {
        string[] went = OnThePage(
            "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return quietJobs.length > 0; });\n"

            // Something has a file of the copy open, as a virus scanner might.
            + "var held = new ActiveXObject('Scripting.FileSystemObject').OpenTextFile(theShare().dir + BACKSLASH + 'setup_big-1.bin');\n"
            + "installedNow = true; over = true; code = -1073740771; tick();\n"
            + "out.push(now());\n"
            + "out.push('remove: ' + el('removeTheCopy').style.display + ' ' + el('removeTheCopy').innerText + ' | alerts ' + alerts.length);\n"
            + "held.Close();\n");

        Same(
            [
                "Play | Big Game is installed in <temp>\\Games\\Big Game. Play starts it.",
                "remove: block Remove the copy, 20 bytes | alerts 0",
            ],
            went);
    }

    [Fact]
    public void Change_folder_moves_the_game_and_its_installer_together_and_Cancel_copies_nothing()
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
            + "whereCancel(); out.push(pageIs() + ' | ' + now() + ' | timers ' + window.timers.length + ' | asking ' + settling.asking);\n"

            // The next press asks again, and the folder picked is still the answer.
            + "doTheThing(); out.push(pageIs());\n");

        Same(
            [
                "Install | Big Game comes on 2 discs. It goes in <temp>\\Games\\Big Game. It needs at least 47 bytes while it installs, and that drive has room. | Install | Installing accepts the game's licence, EULA.txt in its folder.",
                "Install | Big Game comes on 2 discs. It goes in <temp>\\Elsewhere\\Big Game. It needs at least 47 bytes while it installs, and that drive has room. | Install | Installing accepts the game's licence, EULA.txt in its folder.",
                "Where should Big Game go? A folder named Big Game is made inside the one you pick.",
                "<temp>\\Elsewhere\\Big Game installer",
                "no page | Install | It comes on 2 discs. Install asks for each in turn. | timers 0 | asking false",
                "Install | Big Game comes on 2 discs. It goes in <temp>\\Elsewhere\\Big Game. It needs at least 47 bytes while it installs, and that drive has room. | Install | Installing accepts the game's licence, EULA.txt in its folder.",
            ],
            went);

        Assert.False(Directory.Exists(Path.Combine(other, "Big Game installer")), "nothing is made before Install is pressed");
    }

    [Fact]
    public void What_was_copied_on_another_day_stays_where_it_is_and_the_game_still_goes_where_it_is_asked()
    {
        // Disc 1 copied by an older menu, into the folder that one proposed.
        string before = Path.Combine(_folder, "Before", "Big Game installer");
        Directory.CreateDirectory(before);
        File.WriteAllText(Path.Combine(before, "setup_big.exe"), "the installer");
        File.WriteAllText(Path.Combine(before, "setup_big-1.bin.dwpart01"), "ABC");

        string[] went = OnThePage(
            "theShare().dir = " + ThePageOnADiscOfASet.AsJScript(before) + ";\n"
            + "doTheThing(); out.push(pageIs());\n"
            + "out.push(tail(theShare().dir));\n");

        Same(
            [
                "Install | Part of it is already copied off the discs. It goes in <temp>\\Games\\Big Game. It needs at least 34 bytes while it installs, and that drive has room. | Install | Installing accepts the game's licence, EULA.txt in its folder.",
                "<temp>\\Before\\Big Game installer",
            ],
            went);
    }

    [Fact]
    public void After_one_that_breaks_Install_opens_the_installers_own_window_from_the_copy()
    {
        string[] went = OnThePage(
            "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return quietJobs.length > 0; });\n"
            + "doing = { workers: 2, read: 5000000 }; tick();\n"
            + "over = true; code = 5; tick();\n"
            + "out.push(now());\n"
            + "over = false; doTheThing(); drain();\n"
            + "out.push('page ' + pageIs() + ' | quiet ' + quietJobs.length + ' | windows ' + windows.join(','));\n");

        Same(
            [
                "Install | Big Game was not installed. The installer stopped part way. Install opens GOG's own installer, which says more.",
                "page no page | quiet 1 | windows setup_big.exe",
            ],
            went);
    }

    [Fact]
    public void Windows_question_answered_No_leaves_Install_to_try_again_without_asking_or_copying_again()
    {
        string[] went = OnThePage(
            "doTheThing(); whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "discTwoGoesIn();\n"
            + "pump(function () { return quietJobs.length > 0; });\n"
            + "doing = { workers: 1, read: 2000000 }; tick();\n"
            + "over = true; code = 5; tick();\n"
            + "out.push(now());\n"
            + "over = false; doTheThing(); tick();\n"
            + "out.push('page ' + pageIs() + ' | quiet ' + quietJobs.length + ' | windows ' + windows.length);\n");

        Same(
            [
                "Install | Big Game was not installed, because the installer was not allowed to start or was cancelled. Install tries again.",
                "page no page | quiet 2 | windows 0",
            ],
            went);
    }

    [Fact]
    public void A_game_the_disc_does_not_say_is_quiet_keeps_the_page_and_the_window_it_always_had()
    {
        string[] went = OnThePage(
            "doTheThing(); out.push(el('whereHeadline').innerText + ' | ' + el('whereGo').innerText + ' | ' + el('whereNote').innerText);\n"
            + "whereGo();\n"
            + "pump(function () { return restoring.wanting > 0; });\n"
            + "discTwoGoesIn(); drain();\n"
            + "out.push('quiet ' + quietJobs.length + ' | windows ' + windows.join(','));\n",
            quietly: false);

        Same(
            [
                "Where the installer goes | Copy and install | Afterwards, Big Game's own installer asks where to install the game.",
                "quiet 0 | windows setup_big.exe",
            ],
            went);
    }

    private static void Same(string[] expected, string[] went) =>
        Assert.True(expected.SequenceEqual(went), "went:\n" + string.Join("\n", went));

    private string[] OnThePage(string test, bool quietly = true)
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(ADisc(quietly)),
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
