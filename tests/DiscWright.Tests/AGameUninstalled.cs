using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Uninstalling a game from the disc's menu: the small button on a game that
/// is on the machine, the page that says what goes, and what is run.
/// </summary>
/// <remarks>
/// The owner, on 18 December 2026: the menu installs a game, so it takes it
/// off again. The decisions are asked of <c>menu.js</c> by <c>cscript</c>.
/// The page is its own script: a folder of game files is really installed
/// into this test's own folder and really removed from it, with what is
/// written down kept in a registry key of this test's own. GOG's uninstaller
/// is stood in for, since running a real one takes a real game.
/// </remarks>
public sealed class AGameUninstalled : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwuninstall_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _key = "DiscWright-Test-" + Guid.NewGuid().ToString("N")[..8];

    private readonly string _disc;

    private readonly string _hdd;

    public AGameUninstalled()
    {
        _disc = Path.Combine(_folder, "disc");
        _hdd = Path.Combine(_folder, "hdd");
        Directory.CreateDirectory(Path.Combine(_disc, "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_disc, "Loose", "data"));
        Directory.CreateDirectory(_hdd);
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));

        File.WriteAllBytes(Path.Combine(_disc, "Loose", "game.exe"), new byte[300]);
        File.WriteAllBytes(Path.Combine(_disc, "Loose", "data", "things.pak"), new byte[600]);
        File.WriteAllText(Path.Combine(_disc, "setup_third.exe"), "an installer");
    }

    public void Dispose()
    {
        Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + _key, throwOnMissingSubKey: false);

        try
        {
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
    [InlineData("'Play', false", "true")]
    [InlineData("'Open', false", "true")]
    // Not on the machine, or run straight off the disc: nothing to take off.
    [InlineData("'Install', false", "false")]
    [InlineData("'Play from disc', false", "false")]
    // And never while something is at work.
    [InlineData("'Play', true", "false")]
    [InlineData("'Installing', false", "false")]
    public void Uninstall_is_offered_for_a_game_that_is_on_the_machine_and_idle(string asked, string offered)
    {
        Assert.Equal(offered, Ask($"String(uninstallIsOffered({asked}))"));
    }

    // Seen on the test machine: while an update ran, Play and Update were
    // drawn dead and Uninstall beside them looked alive, and did nothing.
    [Theory]
    [InlineData("'Play', true", "true")]
    [InlineData("'Open', true", "true")]
    [InlineData("'Play', false", "false")]
    [InlineData("'Open', false", "false")]
    [InlineData("'Install', true", "false")]
    [InlineData("'Play from disc', true", "false")]
    [InlineData("'Uninstalling', true", "false")]
    [InlineData("'Play', 1", "true")]
    [InlineData("'Play', undefined", "false")]
    public void Uninstall_is_held_in_its_place_on_a_game_that_is_there_while_something_is_at_work(string asked, string held)
    {
        Assert.Equal(held, Ask($"String(uninstallIsHeld({asked}))"));
    }

    private const string There = "function (p) { return p.indexOf('gone') < 0; }";

    [Theory]
    // GOG's, by its own uninstaller.
    [InlineData("[{ name: 'Metro Exodus', path: 'D:\\\\G\\\\Metro Exodus\\\\', uninstaller: 'D:\\\\G\\\\Metro Exodus\\\\unins000.exe', dependsOn: '' }], []",
        "gog|Metro Exodus|D:\\G\\Metro Exodus|D:\\G\\Metro Exodus\\unins000.exe")]
    // Never an add-on in the game's place, though its name begins with the game's and it is listed first.
    [InlineData("[{ name: 'Metro Exodus - Sam\\'s Story', path: 'D:\\\\G\\\\Metro Exodus', uninstaller: 'D:\\\\G\\\\Metro Exodus\\\\unins002.exe', dependsOn: '1407287452' },"
        + " { name: 'Metro Exodus', path: 'D:\\\\G\\\\Metro Exodus', uninstaller: 'D:\\\\G\\\\Metro Exodus\\\\unins000.exe', dependsOn: null }], []",
        "gog|Metro Exodus|D:\\G\\Metro Exodus|D:\\G\\Metro Exodus\\unins000.exe")]
    [InlineData("[{ name: 'Metro Exodus - Sam\\'s Story', path: 'D:\\\\G\\\\Metro Exodus', uninstaller: 'D:\\\\G\\\\Metro Exodus\\\\unins002.exe', dependsOn: '1407287452' }], []",
        "nothing")]
    // Whatever it is called: something that depends on another game is not the game.
    [InlineData("[{ name: 'Metro Exodus', path: 'D:\\\\G\\\\Metro Exodus', uninstaller: 'D:\\\\G\\\\Metro Exodus\\\\unins001.exe', dependsOn: '1407287452' }], []", "nothing")]
    // One whose uninstaller is not there has nothing to run.
    [InlineData("[{ name: 'Metro Exodus', path: 'D:\\\\G\\\\Metro Exodus', uninstaller: 'D:\\\\gone\\\\unins000.exe', dependsOn: '' }], []", "nothing")]
    [InlineData("[{ name: 'Metro Exodus', path: 'D:\\\\G\\\\Metro Exodus', uninstaller: null, dependsOn: '' }], []", "nothing")]
    // A folder of files the menu wrote down, by its folder.
    [InlineData("[], [{ name: 'Metro Exodus', path: 'D:\\\\Games\\\\Metro Exodus', key: 'Software\\\\DiscWright\\\\Games\\\\Metro Exodus' }]",
        "folder|Metro Exodus|D:\\Games\\Metro Exodus|Software\\DiscWright\\Games\\Metro Exodus")]
    // GOG's first when both are there, as it is for playing.
    [InlineData("[{ name: 'Metro Exodus', path: 'D:\\\\G\\\\Metro Exodus', uninstaller: 'D:\\\\G\\\\Metro Exodus\\\\unins000.exe', dependsOn: '' }],"
        + " [{ name: 'Metro Exodus', path: 'D:\\\\Games\\\\Metro Exodus', key: 'k' }]",
        "gog|Metro Exodus|D:\\G\\Metro Exodus|D:\\G\\Metro Exodus\\unins000.exe")]
    // Unless the folder's name is the surer one: the copy that is played is the one that goes.
    [InlineData("[{ name: 'Metro Exodus Gold Edition', path: 'D:\\\\G\\\\Metro Gold', uninstaller: 'D:\\\\G\\\\Metro Exodus\\\\unins000.exe', dependsOn: '' }],"
        + " [{ name: 'Metro Exodus', path: 'D:\\\\Games\\\\Metro Exodus', key: 'k' }]",
        "folder|Metro Exodus|D:\\Games\\Metro Exodus|k")]
    // One written down with no folder is nothing to remove.
    [InlineData("[], [{ name: 'Metro Exodus', path: '', key: 'k' }]", "nothing")]
    [InlineData("[], []", "nothing")]
    public void The_copy_that_is_uninstalled_is_the_game_itself(string copies, string which)
    {
        Assert.Equal(
            which,
            Ask($"(function (h) {{ return h ? h.kind + '|' + h.name + '|' + h.folder + '|' + (h.uninstaller || h.key) : 'nothing'; }}(whichCopyIsUninstalled({copies}, 'Metro Exodus', {There})))"));
    }

    /// <summary>
    /// The other game beside a remaster is never the one that goes, GOG's, a
    /// folder of files or one from another shop.
    /// </summary>
    [Theory]
    [InlineData("Darksiders", "Darksiders Warmastered Edition")]
    [InlineData("Darksiders Warmastered Edition", "Darksiders")]
    [InlineData("DOOM 3", "DOOM 3 - BFG Edition")]
    [InlineData("DOOM 3: BFG Edition", "DOOM 3")]
    public void Uninstalling_a_remaster_never_takes_the_old_game_away(string installed, string onTheDisc)
    {
        string copy = $"{{ name: '{installed}', path: 'D:\\\\G\\\\It', uninstaller: 'D:\\\\G\\\\It\\\\unins000.exe', dependsOn: '', key: 'k', id: 'i' }}";

        foreach (string copies in (string[])[$"[{copy}], [], '{onTheDisc}', {There}, []", $"[], [{copy}], '{onTheDisc}', {There}, []", $"[], [], '{onTheDisc}', {There}, [{copy}]"])
        {
            Assert.Equal("nothing", Ask($"(function (h) {{ return h ? h.kind + ' ' + h.name : 'nothing'; }}(whichCopyIsUninstalled({copies})))"));
        }
    }

    private const string Kept = "'C:\\\\Users\\\\dw', 'C:\\\\Windows', ['C:\\\\Program Files', 'C:\\\\Program Files (x86)', 'C:\\\\ProgramData']";

    [Theory]
    [InlineData("C:\\\\Users\\\\dw\\\\Games\\\\Bright Falls", "")]
    [InlineData("D:\\\\Bright Falls", "")]
    [InlineData("C:\\\\Program Files\\\\Bright Falls", "")]
    // Never a drive, and never something that is not a folder on one.
    [InlineData("D:\\\\", "That is not a folder the menu removes.")]
    [InlineData("D:", "That is not a folder the menu removes.")]
    [InlineData("", "That is not a folder the menu removes.")]
    [InlineData("\\\\\\\\server\\\\share\\\\Bright Falls", "That is not a folder the menu removes.")]
    [InlineData("Games\\\\Bright Falls", "That is not a folder the menu removes.")]
    // Never the person's own folder, Windows', or where programs are, nor anything they sit inside.
    [InlineData("C:\\\\Users\\\\dw", "Other things are kept in that folder, so the menu does not remove it.")]
    [InlineData("C:\\\\users\\\\DW\\\\", "Other things are kept in that folder, so the menu does not remove it.")]
    [InlineData("C:\\\\Users", "Other things are kept in that folder, so the menu does not remove it.")]
    [InlineData("C:\\\\Windows", "Other things are kept in that folder, so the menu does not remove it.")]
    [InlineData("C:\\\\Program Files (x86)", "Other things are kept in that folder, so the menu does not remove it.")]
    [InlineData("C:\\\\ProgramData", "Other things are kept in that folder, so the menu does not remove it.")]
    public void A_folder_that_holds_other_things_is_never_removed(string folder, string why)
    {
        Assert.Equal(why, Ask($"whyAFolderGameCannotBeRemoved('{folder}', {Kept})"));
    }

    [Theory]
    [InlineData("'Hollow Knight', { kind: 'gog', folder: 'D:\\\\G\\\\Hollow Knight' }, ''",
        "Uninstall|Press Uninstall to remove Hollow Knight from D:\\G\\Hollow Knight. Its uninstaller may ask whether to keep your saved games.|Uninstall||false")]
    [InlineData("'Bright Falls', { kind: 'folder', folder: 'D:\\\\Games\\\\Bright Falls' }, ''",
        "Uninstall|Press Uninstall to remove Bright Falls from D:\\Games\\Bright Falls. Everything in that folder goes, saved games kept there too.|Uninstall||false")]
    // A folder the menu will not remove: said, and the button is dead.
    [InlineData("'Bright Falls', { kind: 'folder', folder: 'C:\\\\Users\\\\dw' }, 'Other things are kept in that folder, so the menu does not remove it.'",
        "Uninstall|Bright Falls is in C:\\Users\\dw. Other things are kept in that folder, so the menu does not remove it.|Uninstall||true")]
    // Nothing found to do it with.
    [InlineData("'Bright Falls', null, ''",
        "Uninstall|Nothing was found on this PC to uninstall Bright Falls with. Apps, in Windows' Settings, can remove it.|Uninstall||true")]
    [InlineData("'Bright Falls', null, '', true",
        "Uninstall|Nothing was found on this PC to uninstall Bright Falls with. Apps, in Windows' Settings, can remove it.|Uninstall||true")]
    // The game is running: said, the button is dead, and nothing else is.
    [InlineData("'Hollow Knight', { kind: 'gog', folder: 'D:\\\\G\\\\Hollow Knight' }, '', true",
        "Uninstall|Hollow Knight is running. Close it, then press Uninstall again.|Uninstall||true")]
    [InlineData("'Bright Falls', { kind: 'folder', folder: 'D:\\\\Games\\\\Bright Falls' }, '', true",
        "Uninstall|Bright Falls is running. Close it, then press Uninstall again.|Uninstall||true")]
    [InlineData("'Hollow Knight', { kind: 'gog', folder: 'D:\\\\G\\\\Hollow Knight' }, '', false",
        "Uninstall|Press Uninstall to remove Hollow Knight from D:\\G\\Hollow Knight. Its uninstaller may ask whether to keep your saved games.|Uninstall||false")]
    public void The_page_says_what_goes_and_from_where(string asked, string page)
    {
        Assert.Equal(
            page,
            Ask($"(function (p) {{ return p.headline + '|' + p.says + '|' + p.go + '|' + p.note + '|' + p.short; }}(anUninstallPageSays({asked})))"));
    }

    [Theory]
    // GOG's own uninstaller, asked to show nothing but its one question.
    [InlineData("{ kind: 'gog', uninstaller: 'D:\\\\G\\\\Hollow Knight\\\\unins000.exe' }", "\"D:\\G\\Hollow Knight\\unins000.exe\" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART")]
    // A folder is taken under another name first, which Windows refuses while anything in it is open.
    [InlineData("{ kind: 'folder', folder: 'D:\\\\Games\\\\Bright Falls' }", "(if exist \"D:\\Games\\Bright Falls.dwremoving\" rd /s /q \"D:\\Games\\Bright Falls.dwremoving\") & ren \"D:\\Games\\Bright Falls\" \"Bright Falls.dwremoving\" && rd /s /q \"D:\\Games\\Bright Falls.dwremoving\"")]
    // Off a set several share, the folder named for the game is round its numbered one.
    [InlineData("{ kind: 'folder', folder: 'D:\\\\Games\\\\Bright Falls\\\\01 - Bright Falls' }", "(if exist \"D:\\Games\\Bright Falls\\01 - Bright Falls.dwremoving\" rd /s /q \"D:\\Games\\Bright Falls\\01 - Bright Falls.dwremoving\") & ren \"D:\\Games\\Bright Falls\\01 - Bright Falls\" \"01 - Bright Falls.dwremoving\" && rd /s /q \"D:\\Games\\Bright Falls\\01 - Bright Falls.dwremoving\" && rd \"D:\\Games\\Bright Falls\"")]
    public void What_is_run_is_the_games_own_uninstaller_or_the_folders_removal(string how, string command)
    {
        Assert.Equal(command, Ask($"theUninstallCommand({how})"));
    }

    [Theory]
    [InlineData("'Hollow Knight', { kind: 'gog' }, false", "true|Hollow Knight is uninstalled.")]
    [InlineData("'Bright Falls', { kind: 'folder', folder: 'D:\\\\Games\\\\Bright Falls' }, false", "true|Bright Falls is uninstalled.")]
    [InlineData("'Hollow Knight', { kind: 'gog' }, true",
        "false|Hollow Knight was not uninstalled, because its uninstaller was not allowed to start or was cancelled. Uninstall tries again.")]
    [InlineData("'Bright Falls', { kind: 'folder', folder: 'D:\\\\Games\\\\Bright Falls' }, true",
        "false|Bright Falls was not removed completely. Something in D:\\Games\\Bright Falls is in use: close the game and press Uninstall again.")]
    public void What_it_left_is_judged_by_what_is_still_on_the_machine(string asked, string left)
    {
        Assert.Equal(left, Ask($"(function (l) {{ return l.uninstalled + '|' + l.says; }}(whatAnUninstallLeft({asked})))"));
    }

    [Theory]
    // Nothing left, nobody looked, or a folder that could not be read: as it always said.
    [InlineData("{ files: 0, bytes: 0 }", "Hollow Knight is uninstalled.")]
    [InlineData("null", "Hollow Knight is uninstalled.")]
    [InlineData("undefined", "Hollow Knight is uninstalled.")]
    // What GOG's uninstaller left, counted and sized.
    [InlineData("{ files: 20, bytes: 10485760 }", "Hollow Knight is uninstalled. 20 files (10 MB) are left in D:\\G\\Hollow Knight.")]
    [InlineData("{ files: 1, bytes: 2048 }", "Hollow Knight is uninstalled. 1 file (2 KB) is left in D:\\G\\Hollow Knight.")]
    // Too small to give a size for.
    [InlineData("{ files: 2, bytes: 0 }", "Hollow Knight is uninstalled. 2 files are left in D:\\G\\Hollow Knight.")]
    [InlineData("{ files: 159, bytes: 117440512 }", "Hollow Knight is uninstalled. 159 files (112 MB) are left in D:\\G\\Hollow Knight.")]
    public void What_GOGs_uninstaller_left_in_the_folder_is_said_in_one_short_sentence(string left, string says)
    {
        Assert.Equal(
            says,
            Ask($"whatAnUninstallLeft('Hollow Knight', {{ kind: 'gog', folder: 'D:\\\\G\\\\Hollow Knight' }}, false, {left}).says"));
    }

    [Fact]
    public void What_is_left_is_not_said_of_a_folder_of_files_or_of_an_uninstall_that_did_not_happen()
    {
        // A folder of files is removed whole or not at all, and says so itself.
        Assert.Equal(
            "Bright Falls is uninstalled.",
            Ask("whatAnUninstallLeft('Bright Falls', { kind: 'folder', folder: 'D:\\\\B' }, false, { files: 3, bytes: 9 }).says"));
        Assert.Equal(
            "Hollow Knight was not uninstalled, because its uninstaller was not allowed to start or was cancelled. Uninstall tries again.",
            Ask("whatAnUninstallLeft('Hollow Knight', { kind: 'gog', folder: 'D:\\\\G' }, true, { files: 3, bytes: 9 }).says"));
    }

    [Theory]
    [InlineData("unins000.exe", true)]
    [InlineData("UNINS001.DAT", true)]
    [InlineData("unins000.msg", true)]
    [InlineData("unins000.ini", true)]
    [InlineData("uninstall notes.txt", false)]
    [InlineData("unins000.exe.bak", false)]
    [InlineData("game.exe", false)]
    public void The_uninstallers_own_files_are_told_from_what_it_left(string name, bool its)
    {
        Assert.Equal(its ? "true" : "false", Ask($"String(isAnUninstallersOwn('{name}'))"));
    }

    [Theory]
    // The game's own program, and one in a folder under it.
    [InlineData("['C:\\\\Windows\\\\explorer.exe', 'D:\\\\G\\\\Hollow Knight\\\\Hollow Knight.exe']", "D:\\\\G\\\\Hollow Knight", "true")]
    [InlineData("['D:\\\\G\\\\Hollow Knight\\\\DOSBOX\\\\dosbox.exe']", "D:\\\\G\\\\Hollow Knight", "true")]
    // Windows does not mind how a path is cased or whether the folder ends in a slash.
    [InlineData("['d:\\\\g\\\\HOLLOW KNIGHT\\\\hollow knight.exe']", "D:\\\\G\\\\Hollow Knight\\\\", "true")]
    // A folder that only begins the same is another game.
    [InlineData("['D:\\\\G\\\\Hollow Knight 2\\\\game.exe']", "D:\\\\G\\\\Hollow Knight", "false")]
    [InlineData("['C:\\\\Windows\\\\explorer.exe']", "D:\\\\G\\\\Hollow Knight", "false")]
    // The folder's name further along a path is some other folder.
    [InlineData("['Z:\\\\mirror\\\\D:\\\\G\\\\Hollow Knight\\\\game.exe']", "D:\\\\G\\\\Hollow Knight", "false")]
    [InlineData("[]", "D:\\\\G\\\\Hollow Knight", "false")]
    // A program whose path Windows would not give, and one that is the folder's own name.
    [InlineData("[null, '', 'D:\\\\G\\\\Hollow Knight']", "D:\\\\G\\\\Hollow Knight", "false")]
    // Never a drive alone, nor nothing: everything would be the game.
    [InlineData("['D:\\\\G\\\\Hollow Knight\\\\Hollow Knight.exe']", "D:\\\\", "false")]
    [InlineData("['D:\\\\G\\\\Hollow Knight\\\\Hollow Knight.exe']", "D:", "false")]
    [InlineData("['D:\\\\G\\\\Hollow Knight\\\\Hollow Knight.exe']", "", "false")]
    public void A_game_is_running_when_a_program_runs_out_of_its_folder(string programs, string folder, string running)
    {
        Assert.Equal(running, Ask($"String(somethingRunsOutOf({programs}, '{folder}'))"));
    }

    [Fact]
    public void A_program_really_running_out_of_a_folder_is_seen_and_is_not_once_it_has_ended()
    {
        // Asked of Windows itself: a stand-in would only prove the stand-in.
        string game = Path.Combine(_folder, "A Game");
        string beside = Path.Combine(_folder, "A Game Too");
        Directory.CreateDirectory(Path.Combine(game, "bin"));
        Directory.CreateDirectory(beside);
        string program = Path.Combine(game, "bin", "game.exe");
        File.Copy(Path.Combine(Environment.SystemDirectory, "cmd.exe"), program);

        string asked = $"aGameIsRunningFrom({ThePageOnADiscOfASet.AsJScript(game)}) + '|' + aGameIsRunningFrom({ThePageOnADiscOfASet.AsJScript(beside)})";

        using Process running = Process.Start(new ProcessStartInfo(program, "/c ping -n 120 127.0.0.1 >nul")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
        })!;

        try
        {
            Assert.Equal("true|false", Ask(asked));
        }
        finally
        {
            running.Kill(entireProcessTree: true);
            running.WaitForExit();
        }

        Assert.Equal("false|false", Ask(asked));
    }

    [Theory]
    // The first look at a folder with something in it: looked at again.
    [InlineData("null", "{ files: 2, bytes: 1300000 }", 1, "false")]
    // Seen on Metro Exodus: two files, and one a moment later.
    [InlineData("{ files: 2, bytes: 1300000 }", "{ files: 1, bytes: 1253424 }", 2, "false")]
    [InlineData("{ files: 1, bytes: 1253424 }", "{ files: 1, bytes: 1253424 }", 3, "true")]
    // Standing still with a file of the uninstaller's own there yet: it is not done.
    [InlineData("{ files: 164, bytes: 900, own: 1 }", "{ files: 164, bytes: 900, own: 1 }", 3, "false")]
    [InlineData("{ files: 164, bytes: 900, own: 1 }", "{ files: 164, bytes: 900, own: 0 }", 3, "true")]
    // One that never goes is not waited for either.
    [InlineData("{ files: 164, bytes: 900, own: 1 }", "{ files: 164, bytes: 900, own: 1 }", 5, "true")]
    // As many files and not as many bytes is still changing.
    [InlineData("{ files: 1, bytes: 1253424 }", "{ files: 1, bytes: 900 }", 2, "false")]
    // It is not waited for without end: the fifth look is said whatever it holds.
    [InlineData("{ files: 9, bytes: 900 }", "{ files: 8, bytes: 800 }", 4, "false")]
    [InlineData("{ files: 9, bytes: 900 }", "{ files: 8, bytes: 800 }", 5, "true")]
    // And as many bytes in fewer files.
    [InlineData("{ files: 2, bytes: 900 }", "{ files: 1, bytes: 900 }", 2, "false")]
    // Nothing left, or a folder that cannot be read: nothing to wait for.
    [InlineData("null", "{ files: 0, bytes: 0 }", 1, "true")]
    [InlineData("null", "null", 1, "true")]
    public void What_was_left_is_counted_once_the_folder_holds_what_it_held_a_look_ago(
        string before, string now, int looks, string settled)
    {
        Assert.Equal(settled, Ask($"String(whatWasLeftBehindHasSettled({before}, {now}, {looks}))"));
    }

    [Fact]
    public void While_it_goes_the_line_says_that_the_question_about_saved_games_is_coming()
    {
        Assert.Equal(
            "Uninstalling Hollow Knight. Its uninstaller may ask whether to keep your saved games.",
            Ask("whatAnUninstallSays('Hollow Knight', { kind: 'gog' })"));
        Assert.Equal("Uninstalling Bright Falls.", Ask("whatAnUninstallSays('Bright Falls', { kind: 'folder' })"));
    }

    // ---------------------------------------------------------------- the page

    // Names nothing on the machine that runs the suite is installed as.
    private const string Loose = "Loose Of This Test";

    private static MenuFacts ADisc() =>
        new(
            "Loose", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games:
            [
                new MenuGame(Loose, string.Empty, "Loose", Plays: "game.exe"),
                new MenuGame("Third Of This Test", "setup_third.exe", string.Empty),
            ]);

    private string AMachine =>
        "function el(id) { return document.getElementById(id); }\n"
        + "var HDD = " + ThePageOnADiscOfASet.AsJScript(_hdd) + ";\n"
        + "WHERE_FOLDER_GAMES_ARE_WRITTEN = 'Software' + BACKSLASH + '" + _key + "' + BACKSLASH + 'Games';\n"
        + "function tag(p) { return String(p).split(HDD).join('<HDD>'); }\n"
        + "thePersonsOwnFolder = function () { return HDD + BACKSLASH + 'home'; };\n"
        + "theFoldersGogKeeps = function () { return []; };\n"

        // Never Windows' own folder picker in the middle of the suite.
        + "pickAFolder = function () { return null; };\n"
        + "installerIsRunning = function () { return false; };\n"

        // Never this PC's own list of programs in the middle of the suite.
        + "var runningFrom = null, askedOf = [];\n"
        + "aGameIsRunningFrom = function (folder) { askedOf.push(folder); return folder === runningFrom; };\n"
        + "function buttonIs() { return el('doIt').innerText.split(String.fromCharCode(8230)).join('...') + (el('doIt').parentNode.className.indexOf('dead') >= 0 ? ' (dead)' : ''); }\n"
        + "function now() { return buttonIs() + ' | ' + tag(el('stillWanted').innerText) + ' | uninstall ' + el('uninstallIt').style.display; }\n"
        + "function pageIs() { return el('whereScreen').style.display === 'block' ? tag(el('whereHeadline').innerText + ' | ' + el('whereSays').innerText + ' | ' + el('whereGo').innerText + (el('whereGo').className.indexOf('dead') >= 0 ? ' (dead)' : '') + ' | change ' + (el('whereChange').style.display || 'shown')) : 'no page, change ' + (el('whereChange').style.display || 'shown'); }\n"
        + "function there(dir) { return new ActiveXObject('Scripting.FileSystemObject').FolderExists(dir); }\n"
        + "function installTheLooseOne() { showGame(0); doTheThing(); whereGo(); pump(function () { return !putting.running; }); }\n"
        + "var GAME = HDD + BACKSLASH + 'home' + BACKSLASH + 'Games' + BACKSLASH + '" + Loose + "';\n";

    [Fact]
    public void A_folder_of_game_files_is_removed_with_its_folder_and_the_button_says_Install_again()
    {
        string[] went = OnThePage(
            "showGame(0); out.push(now());\n"
            + "installTheLooseOne(); out.push(now() + ' | folder ' + there(GAME));\n"
            + "uninstallIt(); out.push(pageIs());\n"
            + "whereGo(); out.push(now() + ' | page ' + pageIs());\n"

            // Another press while it goes starts nothing and asks nothing.
            + "uninstallIt(); doTheThing(); out.push('pressed again: ' + pageIs());\n"
            + "pump(function () { return !uninstalling.running; });\n"
            + "out.push(now() + ' | folder ' + there(GAME) + ' | busy ' + restoring.busy + ' timers ' + window.timers.length);\n"

            // And forgotten: the menu opened another day says Install too.
            + "out.push('written down still: ' + (whereTheGameIs('" + Loose + "') !== null));\n");

        Same(
            [
                "Install |  | uninstall none",
                "Play | " + Loose + " is installed in <HDD>\\home\\Games\\" + Loose + ". Play starts it. | uninstall block | folder true",
                "Uninstall | Press Uninstall to remove " + Loose + " from <HDD>\\home\\Games\\" + Loose + ". Everything in that folder goes, saved games kept there too. | Uninstall | change none",
                "Uninstalling... (dead) | Uninstalling " + Loose + ". | uninstall none | page no page, change shown",
                "pressed again: no page, change shown",
                "Install | " + Loose + " is uninstalled. | uninstall none | folder false | busy false timers 0",
                "written down still: false",
            ],
            went);

        Assert.False(Directory.Exists(Path.Combine(_hdd, "home", "Games", Loose)));

        // Forgotten in the registry itself, and not only unfindable because its folder is gone.
        using Microsoft.Win32.RegistryKey? games = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\" + _key + @"\Games");
        Assert.Empty(games?.GetSubKeyNames() ?? []);

        // Nothing beside it was touched.
        Assert.True(Directory.Exists(Path.Combine(_hdd, "home", "Games")));
    }

    /// <summary>
    /// Windows marks the top folder of every stick hidden and system, and robocopy puts that on the
    /// folder it copies into. Found on a real stick, 1 January 2027: a game installed from one was in
    /// a folder Explorer does not show, and Uninstall said it was in use.
    /// </summary>
    [Fact]
    public void A_game_installed_off_a_stick_is_in_a_folder_that_can_be_seen()
    {
        new DirectoryInfo(Path.Combine(_disc, "Loose")).Attributes |= FileAttributes.Hidden | FileAttributes.System;

        OnThePage("installTheLooseOne();\n");

        DirectoryInfo game = new(Path.Combine(_hdd, "home", "Games", Loose));
        Assert.True(File.Exists(Path.Combine(game.FullName, "game.exe")));
        Assert.Equal((FileAttributes)0, game.Attributes & (FileAttributes.Hidden | FileAttributes.System));
    }

    [Fact]
    public void A_game_an_older_menu_left_in_a_hidden_folder_can_be_uninstalled()
    {
        string[] went = OnThePage(
            "installTheLooseOne();\n"
            + "new ActiveXObject('Scripting.FileSystemObject').GetFolder(GAME).Attributes = 6;\n"
            + "uninstallIt(); whereGo(); pump(function () { return !uninstalling.running; });\n"
            + "out.push(now() + ' | folder ' + there(GAME));\n");

        Same(["Install | " + Loose + " is uninstalled. | uninstall none | folder false"], went);
    }

    /// <summary>A check of the disc that goes on until the test says it is over.</summary>
    private const string ACheckThatWaits =
        "readUtf8 = function () { return ''; }; sumsFrom = function () { return [1]; }; sumsTrouble = function () { return ''; };\n"
        + "var checkIsOver = null; checkTheDisc = function (disc, sums, say, done) { checkIsOver = function () { done('Every one of them is what was burned.'); }; };\n";

    [Fact]
    public void A_check_of_the_disc_that_ends_leaves_the_Uninstall_page_the_Uninstall_page()
    {
        string[] went = OnThePage(
            ACheckThatWaits
            + "installTheLooseOne();\n"
            + "checkThisDisc(); uninstallIt(); out.push('while it checks: ' + pageIs());\n"

            // Held while the disc is read, so a press does nothing.
            + "whereGo(); out.push('pressed: ' + (uninstalling.running ? 'UNINSTALLING' : 'nothing') + ' | folder ' + there(GAME));\n"
            + "checkIsOver(); out.push('when it is over: ' + pageIs());\n"
            + "whereCancel(); out.push(now() + ' | folder ' + there(GAME));\n");

        const string Page = "Uninstall | Press Uninstall to remove " + Loose + " from <HDD>\\home\\Games\\" + Loose + ". Everything in that folder goes, saved games kept there too. | Uninstall";

        Same(
            [
                "while it checks: " + Page + " (dead) | change none",
                "pressed: nothing | folder true",
                "when it is over: " + Page + " | change none",
                "Play | Every one of them is what was burned. | uninstall block | folder true",
            ],
            went);
    }

    [Fact]
    public void A_check_that_ends_under_an_install_page_gives_its_button_back()
    {
        string[] went = OnThePage(
            ACheckThatWaits
            + "showGame(0); doTheThing(); checkThisDisc(); out.push(pageIs().split(' | ')[0] + ' ' + el('whereGo').className);\n"
            + "checkIsOver(); out.push(pageIs().split(' | ')[0] + ' ' + el('whereGo').className);\n"
            + "whereGo(); out.push('installing ' + putting.running);\n"

            // And none is begun under an install, which reads the same disc.
            + "checkIsOver = null; checkThisDisc(); out.push('a check under it: ' + (checkIsOver ? 'BEGUN' : 'none'));\n"
            + "pump(function () { return !putting.running; }); out.push(buttonIs());\n");

        Same(["Install btn next dead", "Install btn next", "installing true", "a check under it: none", "Play"], went);
    }

    [Fact]
    public void Nothing_of_a_games_own_is_run_off_a_disc_that_is_being_checked_or_installed_from()
    {
        string[] went = OnThePage(
            "showGame(0);\n"
            + "function runs() { return whereTheyRunFrom([], 'Two Colonels', null) === null ? 'nothing' : 'off the disc'; }\n"
            + "out.push(runs()); checking = true; out.push(runs()); checking = false;\n"
            + "restoring.busy = true; out.push(runs()); restoring.busy = false; out.push(runs());\n");

        Same(["off the disc", "nothing", "nothing", "off the disc"], went);
    }

    [Fact]
    public void What_an_earlier_go_could_not_remove_does_not_stand_in_the_way_of_the_next()
    {
        string[] went = OnThePage(
            "installTheLooseOne();\n"
            + "var fso = new ActiveXObject('Scripting.FileSystemObject');\n"
            + "fso.CreateFolder(GAME + '.dwremoving'); fso.CreateTextFile(GAME + '.dwremoving' + BACKSLASH + 'left.dll').Close();\n"
            + "uninstallIt(); whereGo(); pump(function () { return !uninstalling.running; });\n"
            + "out.push(now() + ' | folder ' + there(GAME) + ', the one before ' + there(GAME + '.dwremoving'));\n"

            // And when some of it stays, that is said.
            + "installTheLooseOne(); aFolderIsThere = function () { return true; };\n"
            + "uninstallIt(); whereGo(); pump(function () { return !uninstalling.running; });\n"
            + "out.push(tag(el('stillWanted').innerText));\n");

        Same(
            [
                "Install | " + Loose + " is uninstalled. | uninstall none | folder false, the one before false",
                Loose + " is uninstalled. Some of its files would not go. They are in <HDD>\\home\\Games\\" + Loose + ".dwremoving.",
            ],
            went);
    }

    [Fact]
    public void The_folder_round_a_numbered_one_goes_with_it_unless_it_holds_something_else()
    {
        string[] went = OnThePage(
            "var fso = new ActiveXObject('Scripting.FileSystemObject');\n"
            + "function removed(name, also) { var outer = HDD + BACKSLASH + name, inner = outer + BACKSLASH + '01 - ' + name, job;\n"
            + "  fso.CreateFolder(outer); fso.CreateFolder(inner); fso.CreateTextFile(inner + BACKSLASH + 'game.exe').Close();\n"
            + "  if (also) { fso.CreateTextFile(outer + BACKSLASH + also).Close(); }\n"
            + "  job = startAJob(theUninstallCommand({ kind: 'folder', folder: inner })); for (var i = 0; !jobIsDone(job) && i < 200; i++) { WScript.Sleep(50); }\n"
            + "  return 'the game ' + there(inner) + ', the folder round it ' + there(outer); }\n"
            + "out.push(removed('Alone', '')); out.push(removed('With a mod', 'mod.zip'));\n");

        Same(["the game false, the folder round it false", "the game false, the folder round it true"], went);
    }

    [Fact]
    public void Exit_waits_for_a_folder_of_files_an_add_on_an_update_and_an_uninstall()
    {
        string[] went = OnThePage(
            "function leaves() { closed = false; doExit(); return closed + ' | ' + el('stillWanted').innerText; }\n"
            + "showGame(0); doTheThing(); whereGo(); out.push(leaves());\n"
            + "pump(function () { return !putting.running; });\n"
            + "addOnQuietly.running = true; addOnQuietly.name = 'Two Colonels'; out.push(leaves()); addOnQuietly.running = false;\n"
            + "updateQuietly.running = true; updateQuietly.name = 'Hollow Knight'; out.push(leaves()); updateQuietly.running = false;\n"
            + "uninstallIt(); whereGo(); out.push(leaves());\n"
            + "pump(function () { return !uninstalling.running; });\n"
            + "out.push(leaves().split(' | ')[0]);\n");

        Same(
            [
                "false | " + Loose + " is still installing. The menu stays until it is done.",
                "false | Two Colonels is still installing. The menu stays until it is done.",
                "false | Hollow Knight is still being updated. The menu stays until it is done.",
                "false | " + Loose + " is still being uninstalled. The menu stays until it is done.",
                "true",
            ],
            went.Where(line => line != "close").ToArray());
    }

    [Fact]
    public void Cancel_touches_nothing_and_gives_the_page_back_as_it_was()
    {
        string[] went = OnThePage(
            "installTheLooseOne();\n"
            + "uninstallIt(); whereCancel();\n"
            + "out.push(now() + ' | page ' + pageIs() + ' | folder ' + there(GAME) + ' | asking ' + uninstalling.asking);\n"
);

        Same(
            [
                "Play | " + Loose + " is installed in <HDD>\\home\\Games\\" + Loose + ". Play starts it. | uninstall block | page no page, change shown | folder true | asking false",
            ],
            went);
    }

    [Fact]
    public void Uninstall_is_drawn_closer_where_its_word_is_wider_than_its_button_and_only_while_it_shows()
    {
        // Seen on the test machine on 22 December 2026: Exit and Uninstall in
        // a row, each 95 wide, and Uninstall read "UNINSTA...".
        string[] went = OnThePage(
            "var b = el('uninstallIt'), asked = 0;\n"
            + "b.clientWidth = 93; b.scrollWidth = 130;\n"
            + "fitTheWordsOf = (function (fits) { return function (box, wide) { if (box !== b) { return fits(box, wide); } asked++; return fits(box, function (it) { return it.style.letterSpacing === '' ? 130 : 90; }); }; }(fitTheWordsOf));\n"
            + "theUninstallButtonFollows('Install'); out.push('hidden: ' + b.style.display + ', measured ' + asked);\n"
            + "installTheLooseOne();\n"
            + "out.push('shown: ' + b.style.display + ', measured ' + (asked > 0) + ', closer ' + !!b.style.letterSpacing);\n");

        Same(["hidden: none, measured 0", "shown: block, measured true, closer true"], went);
    }

    [Fact]
    public void A_folder_with_something_in_use_stays_written_down_and_Uninstall_tries_again()
    {
        string[] went = OnThePage(
            "installTheLooseOne();\n"

            // The game is running: one of its files is open.
            + "var held = new ActiveXObject('Scripting.FileSystemObject').OpenTextFile(GAME + BACKSLASH + 'data' + BACKSLASH + 'things.pak');\n"
            + "uninstallIt(); whereGo(); pump(function () { return !uninstalling.running; });\n"
            + "out.push('written down: ' + keysUnder(wmiFor('default').Get('StdRegProv'), UNDER_THE_PERSONS_OWN_KEY, WHERE_FOLDER_GAMES_ARE_WRITTEN).length);\n"
            + "out.push(now() + ' | folder ' + there(GAME) + ' | its program ' + new ActiveXObject('Scripting.FileSystemObject').FileExists(GAME + BACKSLASH + 'game.exe'));\n"
            + "held.Close();\n"
            + "uninstallIt(); whereGo(); pump(function () { return !uninstalling.running; });\n"
            + "out.push(now() + ' | folder ' + there(GAME));\n");

        Same(
            [
                // Still written down, since it is still there.
                "written down: 1",

                // Nothing of it was touched: it still plays, and Uninstall is still there.
                "Play | " + Loose + " was not removed completely. Something in <HDD>\\home\\Games\\" + Loose + " is in use: close the game and press Uninstall again. | uninstall block | folder true | its program true",
                "Install | " + Loose + " is uninstalled. | uninstall none | folder false",
            ],
            went);
    }

    [Fact]
    public void A_folder_the_menu_will_not_remove_is_said_and_nothing_is_run()
    {
        string[] went = OnThePage(
            "installTheLooseOne();\n"
            + "var jobs = []; startAJob = function (command) { jobs.push(command); return {}; };\n"
            + "whyThisFolderGameStays = function () { return 'Other things are kept in that folder, so the menu does not remove it.'; };\n"
            + "uninstallIt(); out.push(pageIs());\n"
            + "whereGo(); out.push(pageIs() + ' | jobs ' + jobs.length + ' | running ' + uninstalling.running + ' | folder ' + there(GAME));\n"
            + "whereCancel();\n");

        Same(
            [
                "Uninstall | " + Loose + " is in <HDD>\\home\\Games\\" + Loose + ". Other things are kept in that folder, so the menu does not remove it. | Uninstall (dead) | change none",
                "Uninstall | " + Loose + " is in <HDD>\\home\\Games\\" + Loose + ". Other things are kept in that folder, so the menu does not remove it. | Uninstall (dead) | change none | jobs 0 | running false | folder true",
            ],
            went);
    }

    // GOG's uninstaller and its registry, stood in for.
    private const string AGogGame =
        "var jobs = [], over = false, gone = false;\n"
        + "var HOW = { kind: 'gog', name: 'Third Of This Test', folder: 'D:' + BACKSLASH + 'G' + BACKSLASH + 'Third', uninstaller: 'D:' + BACKSLASH + 'G' + BACKSLASH + 'Third' + BACKSLASH + 'unins000.exe' };\n"
        + "whereTheGameIs = function (name) { return !gone && name.indexOf('Third') === 0 ? { exe: 'D:/G/Third/third.exe', dir: 'D:/G/Third' } : null; };\n"
        + "whatThereIsToUninstall = function (name) { return !gone && name.indexOf('Third') === 0 ? HOW : null; };\n"
        + "startAJob = function (command) { jobs.push(command); return {}; };\n"
        + "jobIsDone = function () { return over; }; jobCode = function () { return 0; };\n";

    [Fact]
    public void What_GOGs_uninstaller_leaves_in_the_folder_is_counted_and_said_when_it_is_over()
    {
        // As GOG's uninstaller leaves a folder: something of the game's, a
        // folder under it, and its own two files, which go a moment later.
        string third = Path.Combine(_hdd, "G", "Third");
        Directory.CreateDirectory(Path.Combine(third, "DOSBOX"));
        File.WriteAllBytes(Path.Combine(third, "NAMES.DAT"), new byte[300]);
        File.WriteAllBytes(Path.Combine(third, "DOSBOX", "dosbox.exe"), new byte[2 * 1024 * 1024]);
        File.WriteAllBytes(Path.Combine(third, "DOSBOX", "unins000.exe"), new byte[100]);
        File.WriteAllBytes(Path.Combine(third, "unins000.exe"), new byte[5000]);
        File.WriteAllBytes(Path.Combine(third, "unins000.dat"), new byte[5000]);

        string[] went = OnThePage(
            AGogGame
            + "HOW.folder = HDD + BACKSLASH + 'G' + BACKSLASH + 'Third';\n"
            + "showGame(1); uninstallIt(); whereGo();\n"

            // Not at the first look: an uninstaller that has gone is still
            // clearing up. Seen on Metro Exodus, 20 December 2026: "2 files
            // are left" was said, and one was there two seconds later.
            + "gone = true; over = true; tick();\n"
            + "out.push(now() + ' | timers ' + window.timers.length);\n"
            + "new ActiveXObject('Scripting.FileSystemObject').DeleteFile(HOW.folder + BACKSLASH + 'NAMES.DAT');\n"
            + "tick();\n"
            + "out.push(now() + ' | timers ' + window.timers.length);\n"

            // The same on two looks running, and its own two gone: that is what is left.
            + "new ActiveXObject('Scripting.FileSystemObject').DeleteFile(HOW.folder + BACKSLASH + 'unins000.*');\n"
            + "tick();\n"
            + "out.push(now() + ' | timers ' + window.timers.length);\n"

            // Installed and uninstalled again from the same menu: the look
            // the last uninstall ended on is not this one's first.
            + "gone = false; over = false; showGame(1); uninstallIt(); whereGo(); gone = true; over = true; tick();\n"
            + "out.push(now() + ' | timers ' + window.timers.length);\n"
            + "tick();\n"
            + "out.push(now() + ' | timers ' + window.timers.length);\n"

            // And with the folder gone whole, as Dead Space's was: nothing more is said.
            + "new ActiveXObject('Scripting.FileSystemObject').DeleteFolder(HOW.folder, true);\n"
            + "gone = false; over = false; showGame(1); uninstallIt(); whereGo(); gone = true; over = true; tick();\n"
            + "out.push(now());\n");

        Same(
            [
                "Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
                "Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
                "Install | Third Of This Test is uninstalled. 2 files (2 MB) are left in <HDD>\\G\\Third. | uninstall none | timers 0",
                "Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
                "Install | Third Of This Test is uninstalled. 2 files (2 MB) are left in <HDD>\\G\\Third. | uninstall none | timers 0",
                "Install | Third Of This Test is uninstalled. | uninstall none",
            ],
            went);
    }

    // Martian Dreams, as watched on the test machine: the uninstaller's
    // program goes, nothing moves for two seconds, and the rest goes at once
    // with its own .ini.
    [Fact]
    public void An_uninstaller_that_stands_still_before_its_last_files_is_waited_for()
    {
        string third = Path.Combine(_hdd, "G", "Third");
        Directory.CreateDirectory(third);

        foreach (string each in new[] { "unins000.ini", "EULA.txt", "SAVED.DAT" })
        {
            File.WriteAllBytes(Path.Combine(third, each), new byte[2048]);
        }

        string[] went = OnThePage(
            AGogGame
            + "HOW.folder = HDD + BACKSLASH + 'G' + BACKSLASH + 'Third';\n"
            + "function gone1(name) { new ActiveXObject('Scripting.FileSystemObject').DeleteFile(HOW.folder + BACKSLASH + name); }\n"
            + "showGame(1); uninstallIt(); whereGo();\n"
            + "gone = true; over = true; tick(); tick(); tick();\n"
            + "out.push(now() + ' | timers ' + window.timers.length);\n"
            + "gone1('unins000.ini'); gone1('EULA.txt'); tick(); tick();\n"
            + "out.push(now() + ' | timers ' + window.timers.length);\n");

        Same(
            [
                "Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
                "Install | Third Of This Test is uninstalled. 1 file (2 KB) is left in <HDD>\\G\\Third. | uninstall none | timers 0",
            ],
            went);
    }

    [Fact]
    public void A_folder_that_never_settles_is_said_as_it_stands_at_the_fifth_look()
    {
        string third = Path.Combine(_hdd, "G", "Third");
        Directory.CreateDirectory(third);

        foreach (int n in Enumerable.Range(1, 9))
        {
            File.WriteAllBytes(Path.Combine(third, $"LEFT{n}.DAT"), new byte[2048]);
        }

        // One file fewer at every look, for as long as anybody looks.
        string[] went = OnThePage(
            AGogGame
            + "HOW.folder = HDD + BACKSLASH + 'G' + BACKSLASH + 'Third';\n"
            + "showGame(1); uninstallIt(); whereGo();\n"
            + "gone = true; over = true;\n"
            + "for (var n = 1; n < 9 && (n === 1 || window.timers.length > 0); n++) {\n"
            + "    tick();\n"
            + "    out.push(n + ': ' + now() + ' | timers ' + window.timers.length);\n"
            + "    new ActiveXObject('Scripting.FileSystemObject').DeleteFile(HOW.folder + BACKSLASH + 'LEFT' + n + '.DAT');\n"
            + "}\n"

            // The next uninstall from the same menu counts its looks from one.
            + "gone = false; over = false; showGame(1); uninstallIt(); whereGo(); gone = true; over = true; tick();\n"
            + "out.push('again: ' + now() + ' | timers ' + window.timers.length);\n");

        Same(
            [
                "1: Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
                "2: Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
                "3: Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
                "4: Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
                "5: Install | Third Of This Test is uninstalled. 5 files (10 KB) are left in <HDD>\\G\\Third. | uninstall none | timers 0",
                "again: Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
            ],
            went);
    }

    [Fact]
    public void Neither_the_update_nor_an_add_on_can_be_pressed_while_the_game_is_uninstalled()
    {
        const string Buttons =
            "function theButtons() { var h = String(el('addOns').innerHTML), m = h.match(/class=\"?btn( dead)?/g) || []; return m.length + ' buttons, ' + (h.match(/btn dead/g) || []).length + ' dead'; }\n";

        string[] went = OnThePage(
            AGogGame
            + "gameAt(DISC.games, 1).addOns = [{ name: 'Update 1.1', runs: 'patch_third_1.0_to_1.1.exe', patch: true }, { name: 'Map', runs: 'setup_map.exe' }];\n"
            + Buttons
            + "var started = []; startTheCommand = function (line) { started.push(line); return ''; }; startIt = startTheCommand; whereTheyRunFrom = function () { return theDisc(); };\n"
            + "showGame(1); out.push(theButtons());\n"
            + "uninstallIt(); whereGo(); out.push(theButtons());\n"
            + "runTheUpdate(); runTheAddOn(0); out.push('started ' + started.length + ', jobs ' + jobs.length + ', add-on running ' + (addOnRunning !== null));\n"

            // Not uninstalled after all: they can be pressed again.
            + "over = true; tick(); out.push(theButtons());\n"
            + "runTheUpdate(); runTheAddOn(0); out.push('started ' + (started.length > 0));\n");

        Same(
            [
                "2 buttons, 0 dead",
                "2 buttons, 2 dead",
                "started 0, jobs 1, add-on running false",
                "2 buttons, 0 dead",
                "started true",
            ],
            went);
    }

    [Fact]
    public void A_game_GOGs_installer_installed_is_taken_off_by_GOGs_own_uninstaller()
    {
        string[] went = OnThePage(
            AGogGame
            + "showGame(1); out.push(now());\n"
            + "uninstallIt(); out.push(pageIs());\n"
            + "whereGo(); out.push(jobs.join(' + '));\n"
            + "out.push(now());\n"

            // Still going: the person is answering its question.
            + "tick(); tick(); out.push(now() + ' | timers ' + window.timers.length);\n"
            + "gone = true; over = true; tick();\n"
            + "out.push(now() + ' | timers ' + window.timers.length + ' busy ' + restoring.busy);\n");

        Same(
            [
                "Play |  | uninstall block",
                "Uninstall | Press Uninstall to remove Third Of This Test from D:\\G\\Third. Its uninstaller may ask whether to keep your saved games. | Uninstall | change none",
                "\"D:\\G\\Third\\unins000.exe\" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART",
                "Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none",
                "Uninstalling... (dead) | Uninstalling Third Of This Test. Its uninstaller may ask whether to keep your saved games. | uninstall none | timers 1",
                "Install | Third Of This Test is uninstalled. | uninstall none | timers 0 busy false",
            ],
            went);
    }

    [Fact]
    public void Windows_question_answered_No_leaves_the_game_and_Uninstall_to_try_again()
    {
        string[] went = OnThePage(
            AGogGame
            + "showGame(1); uninstallIt(); whereGo();\n"
            + "over = true; tick();\n"
            + "out.push(now() + ' | busy ' + restoring.busy);\n"
            + "uninstallIt(); out.push(pageIs()); whereGo(); out.push('started ' + jobs.length);\n");

        Same(
            [
                "Play | Third Of This Test was not uninstalled, because its uninstaller was not allowed to start or was cancelled. Uninstall tries again. | uninstall block | busy false",
                "Uninstall | Press Uninstall to remove Third Of This Test from D:\\G\\Third. Its uninstaller may ask whether to keep your saved games. | Uninstall | change none",
                "started 2",
            ],
            went);
    }

    [Fact]
    public void A_game_that_is_running_is_said_so_on_the_page_and_nothing_is_run()
    {
        // Seen through a real menu on 20 December 2026: GOG's uninstaller
        // waited two minutes on a running game and removed nothing.
        string[] went = OnThePage(
            AGogGame
            + "runningFrom = HOW.folder;\n"
            + "showGame(1); uninstallIt(); out.push(pageIs());\n"
            + "whereGo(); out.push('jobs ' + jobs.length + ' running ' + uninstalling.running + ' | asked of ' + askedOf.join(', '));\n"

            // Closed, and Uninstall pressed again: the page as it always was.
            + "uninstallCancel(); runningFrom = null;\n"
            + "uninstallIt(); out.push(pageIs()); whereGo(); out.push('jobs ' + jobs.length);\n");

        Same(
            [
                "Uninstall | Third Of This Test is running. Close it, then press Uninstall again. | Uninstall (dead) | change none",
                "jobs 0 running false | asked of D:\\G\\Third",
                "Uninstall | Press Uninstall to remove Third Of This Test from D:\\G\\Third. Its uninstaller may ask whether to keep your saved games. | Uninstall | change none",
                "jobs 1",
            ],
            went);
    }

    [Fact]
    public void A_game_that_was_not_uninstalled_has_nothing_counted_and_is_said_at_once()
    {
        // The folder is as full as it ever was: nothing in it is "left".
        string third = Path.Combine(_hdd, "G", "Third");
        Directory.CreateDirectory(third);
        File.WriteAllBytes(Path.Combine(third, "third.exe"), new byte[4096]);

        string[] went = OnThePage(
            AGogGame
            + "HOW.folder = HDD + BACKSLASH + 'G' + BACKSLASH + 'Third';\n"
            + "showGame(1); uninstallIt(); whereGo();\n"
            + "over = true; tick();\n"
            + "out.push(now() + ' | timers ' + window.timers.length);\n");

        Same(
            [
                "Play | Third Of This Test was not uninstalled, because its uninstaller was not allowed to start or was cancelled. Uninstall tries again. | uninstall block | timers 0",
            ],
            went);
    }

    [Fact]
    public void With_nothing_found_to_uninstall_it_with_the_page_says_so_and_nothing_is_run()
    {
        string[] went = OnThePage(
            AGogGame
            + "whatThereIsToUninstall = function () { return null; };\n"
            + "showGame(1); uninstallIt(); out.push(pageIs());\n"
            + "whereGo(); out.push('jobs ' + jobs.length + ' running ' + uninstalling.running);\n");

        Same(
            [
                "Uninstall | Nothing was found on this PC to uninstall Third Of This Test with. Apps, in Windows' Settings, can remove it. | Uninstall (dead) | change none",
                "jobs 0 running false",
            ],
            went);
    }

    [Fact]
    public void A_preview_uninstalls_nothing()
    {
        string[] went = OnThePage(
            AGogGame
            + "thisIsADisc = false;\n"
            + "showGame(1); uninstallIt();\n"
            + "out.push(pageIs() + ' | alerts ' + alerts.length + ' | jobs ' + jobs.length);\n");

        Same(["no page, change shown | alerts 1 | jobs 0"], went);
    }

    private static void Same(string[] expected, string[] went) =>
        Assert.True(expected.SequenceEqual(went), "went:\n" + string.Join("\n", went));

    private string[] OnThePage(string test)
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(ADisc()),
            new Uri(Path.Combine(_disc, "AUTORUN", "menu.hta")).AbsoluteUri,
            "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
                + AMachine + test + "WScript.Echo(out.join('\\n'));\n");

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
