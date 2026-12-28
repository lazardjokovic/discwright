using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The menu after another shop's installer: which of what is new is the game,
/// where it went and what starts it, that Play is there the next time the
/// disc is put in, and that its own uninstaller takes it away.
/// </summary>
/// <remarks>
/// No shop but GOG writes down where the menu reads. The first half asks
/// <c>menu.js</c> itself; the second runs the page's own script by
/// <c>cscript</c>, with Windows' list and the shortcuts stood in for and the
/// writing down real, in a key of this test's own.
/// </remarks>
public sealed class AnotherShopsInstallerOnTheMenu : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwanother_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _key = "DiscWright-Test-" + Guid.NewGuid().ToString("N")[..8];

    private readonly string _disc;

    private readonly string _hdd;

    public AnotherShopsInstallerOnTheMenu()
    {
        _disc = Path.Combine(_folder, "disc");
        _hdd = Path.Combine(_folder, "hdd");
        Directory.CreateDirectory(Path.Combine(_disc, "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_hdd, "Road"));
        File.WriteAllText(Path.Combine(_disc, "setup.exe"), "an installer");
        File.WriteAllText(Path.Combine(_hdd, "Road", "road.exe"), "the game");
        File.WriteAllText(Path.Combine(_hdd, "Road", "uninst.exe"), "its uninstaller");
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));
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
    }

    // ------------------------------------------------- which of them is the game

    private const string Before = "{ old: true, road: true }";

    [Theory]
    // New, and called the game's name.
    [InlineData("[{ id: 'old', name: 'Something' }, { id: 'new', name: 'Lantern Road' }, { id: 'more', name: 'Lantern Road Editor' }]", "new")]
    // New, and an edition of it.
    [InlineData("[{ id: 'new', name: 'Lantern Road Gold Edition' }, { id: 'x', name: 'A Launcher' }]", "new")]
    // The only new one, whatever it is called.
    [InlineData("[{ id: 'old', name: 'Something' }, { id: 'new', name: 'LR 1.2' }]", "new")]
    // And what came with it is not it.
    [InlineData("[{ id: 'vc', name: 'Microsoft Visual C++ 2015 Redistributable (x64)' }, { id: 'new', name: 'LR 1.2' }]", "new")]
    [InlineData("[{ id: 'vc', name: 'Microsoft Visual C++ 2015 Redistributable (x64)' }]", "none")]
    // Two new ones and neither called like it: not known.
    [InlineData("[{ id: 'a', name: 'LR 1.2' }, { id: 'b', name: 'A Launcher' }]", "none")]
    // Installed over itself, by its own name and nothing less.
    [InlineData("[{ id: 'road', name: 'Lantern Road' }]", "road")]
    [InlineData("[{ id: 'road', name: 'Lantern Road Gold Edition' }]", "none")]
    [InlineData("[{ id: 'road', name: 'Lantern Road 2' }]", "none")]
    // A new one comes before one that was there.
    [InlineData("[{ id: 'road', name: 'Lantern Road' }, { id: 'new', name: 'Lantern Road Gold Edition' }]", "new")]
    // The version an installer ends the name with is no part of it.
    [InlineData("[{ id: 'new', name: 'Lantern Road version 1.2' }, { id: 'x', name: 'A Launcher' }]", "new")]
    [InlineData("[{ id: 'road', name: 'Lantern Road 1.2.3 (64-bit)' }]", "road")]
    [InlineData("[{ id: 'road', name: 'Lantern Road v2.0b' }]", "road")]
    [InlineData("[{ id: 'road', name: 'Lantern Road 2 version 1.2' }]", "none")]
    // An entry with no name is not shown by Windows either.
    [InlineData("[{ id: 'new', name: null }]", "none")]
    [InlineData("[]", "none")]
    public void The_game_is_what_is_new_and_called_like_it(string now, string which)
    {
        Assert.Equal(which, Ask($"(function (it) {{ return it ? it.id : 'none'; }}(whichOfTheListIsTheGame('Lantern Road', {Before}, {now})))"));
    }

    // An .msi for one person keeps its pictures in that person's folder and not
    // in Windows' own, and looks as much like a program there.
    [Theory]
    [InlineData(@"C:\\Windows\\Installer\\{8DE6D5AE-9225-4897-99C9-5DAB4784EA2B}\\Icon.exe", "nothing")]
    [InlineData(@"C:\\Users\\dw\\AppData\\Roaming\\Microsoft\\Installer\\{8DE6D5AE-9225-4897-99C9-5DAB4784EA2B}\\Icon.exe", "nothing")]
    [InlineData(@"C:\\Games\\Microsoft\\Installer\\road.exe", @"C:\Games\Microsoft\Installer\road.exe")]
    public void A_picture_of_an_icon_is_never_the_game(string target, string exe)
    {
        Assert.Equal(
            exe,
            Ask("(function (it) { return it ? it.exe : 'nothing'; }(whereAnotherShopsGameWent('Lantern Road', { before: {}, listed: [], theRest: function (e) { return e; }, shortcuts: [{ id: 'new', name: 'Lantern Road', target: '"
                + target + "' }], hadShortcuts: {}, windows: 'C:\\\\Windows' }, function () { return true; }, function () { return []; })))"));
    }

    // Tried with a real one on the test machine, 28 December 2026: with one
    // piece in the part, Windows leaves the piece out of the shortcut.
    [Theory]
    [InlineData("'{PIECE}'", "C:/Game/road.exe of {PIECE}")]
    [InlineData("''", "C:/Game/road.exe of {ONLY}")]
    [InlineData("undefined", "C:/Game/road.exe of {ONLY}")]
    public void What_an_msis_shortcut_starts_is_asked_of_windows(string piece, string starts)
    {
        Assert.Equal(
            starts,
            Ask("(function () { ActiveXObject = function () { function row(a) { return { StringData: function (n) { return a[n - 1]; } }; } return { ShortcutTarget: function () { return row(['{P}', 'All', " + piece + "]); },"
                + " ProductInfo: function (p, what) { return p + what; }, ComponentPath: function (p, c) { return p === '{P}' ? 'C:/Game/road.exe of ' + c : 'WRONG PRODUCT'; },"
                + " OpenDatabase: function (path, how) { if (path !== '{P}LocalPackage' || how !== 0) { throw new Error('not the package, to be read'); } return { OpenView: function (sql) { return { Execute: function () {}, Fetch: function () { return / = 'All'$/.test(sql) ? row(['{ONLY}']) : null; } }; } }; } }; };"
                + " return whatAnMsisShortcutStarts('x.lnk'); }())"));
    }

    [Theory]
    [InlineData(@"{ folder: 'C:\\Games\\Road\\' }", @"C:\Games\Road")]
    [InlineData(@"{ folder: '""C:\\Games\\Road""' }", @"C:\Games\Road")]
    // Nothing said outright: where its uninstaller is, then where its icon is.
    [InlineData(@"{ folder: '', uninstaller: '""C:\\Games\\Road\\uninst.exe"" /x' }", @"C:\Games\Road")]
    [InlineData(@"{ folder: null, uninstaller: 'C:\\Program Files\\Lantern Road\\uninst.exe' }", @"C:\Program Files\Lantern Road")]
    [InlineData(@"{ folder: null, uninstaller: 'MsiExec.exe /I{1}', icon: 'C:\\Games\\Road\\road.exe,0' }", @"C:\Games\Road")]
    // Never one of Windows' own, and never a drive.
    [InlineData(@"{ folder: null, uninstaller: 'MsiExec.exe /I{1}', icon: 'C:\\Windows\\Installer\\{1}\\icon.exe' }", "")]
    [InlineData(@"{ folder: null, uninstaller: 'MsiExec.exe /I{1}', icon: 'C:\\Users\\dw\\AppData\\Roaming\\Microsoft\\Installer\\{8DE6D5AE-9225-4897-99C9-5DAB4784EA2B}\\icon.exe' }", "")]
    [InlineData(@"{ folder: 'D:\\' }", "")]
    [InlineData("{ }", "")]
    public void The_folder_is_the_one_said_or_the_uninstallers_or_the_icons(string entry, string folder)
    {
        Assert.Equal("[" + folder + "]", Ask($"'[' + theFolderItIsIn({entry}, 'C:\\\\Windows') + ']'"));
    }

    [Theory]
    [InlineData("road.exe", "false")]
    [InlineData("Reinstalled Dreams.exe", "false")]
    [InlineData("unins000.exe", "true")]
    [InlineData("Uninstall.exe", "true")]
    [InlineData("setup.exe", "true")]
    [InlineData("UnityCrashHandler64.exe", "true")]
    [InlineData("vcredist_x86.exe", "true")]
    [InlineData("read me.pdf", "true")]
    public void Some_programs_are_never_the_game(string name, string never)
    {
        Assert.Equal(never, Ask($"String(isNeverTheGameItself('C:\\\\Games\\\\Road\\\\{name}'))"));
    }

    // World of Padman 1.7.0's entry, 26 December 2026, under another name: Play opened its uninstaller.
    private const string Odd = @"{ id: 'new', name: 'LANTERN ROAD 1.7.0', icon: 'C:\\G\\Road\\unroad.exe', uninstaller: 'C:\\G\\Road\\unroad.exe' }";

    private const string Entry = @"{ id: 'new', name: 'Lantern Road', folder: 'C:\\G\\Road', icon: 'C:\\G\\Road\\icon.exe,0', uninstaller: '' }";

    [Theory]
    // The shortcut's program, with what the shortcut gives it.
    [InlineData(Entry, @"[{ id: 's', name: 'Lantern Road', target: 'C:\\G\\Road\\bin\\road.exe', args: '-x', from: 'C:\\G\\Road\\data' }]", "['road.exe']", @"C:\G\Road|C:\G\Road\bin\road.exe|-x|C:\G\Road\data")]
    // Several: the one called by the game's name.
    [InlineData(Entry, @"[{ id: 'e', name: 'Editor', target: 'C:\\G\\Road\\edit.exe' }, { id: 's', name: 'Lantern Road', target: 'C:\\G\\Road\\road.exe' }]", "[]", @"C:\G\Road|C:\G\Road\road.exe||")]
    // Not the uninstaller's shortcut, and not one to a program elsewhere.
    [InlineData(Entry, @"[{ id: 'u', name: 'Uninstall Lantern Road', target: 'C:\\G\\Road\\unins000.exe' }, { id: 'o', name: 'Lantern Road', target: 'C:\\Other\\road.exe' }]", "[]", @"C:\G\Road|C:\G\Road\icon.exe||")]
    // No shortcut and no icon: the one program there, or the one called like it.
    [InlineData(@"{ id: 'new', name: 'Lantern Road', folder: 'C:\\G\\Road' }", "[]", "['unins000.exe', 'game.exe', 'notes.txt']", @"C:\G\Road|C:\G\Road\game.exe||")]
    [InlineData(@"{ id: 'new', name: 'Lantern Road', folder: 'C:\\G\\Road' }", "[]", "['edit.exe', 'LanternRoad.exe']", @"C:\G\Road|C:\G\Road\LanternRoad.exe||")]
    // Two that could be it: nothing is named, and the folder is opened.
    [InlineData(@"{ id: 'new', name: 'Lantern Road', folder: 'C:\\G\\Road' }", "[]", "['edit.exe', 'play.exe']", @"C:\G\Road|||")]
    // The uninstaller is the one Windows says it is, whatever it is called:
    // not by its shortcut, nor as the icon, nor as the only program there.
    [InlineData(Odd, @"[{ id: 'p', name: 'Play LANTERN ROAD 1.7.0', target: 'C:\\G\\Road\\road.x86_64.exe' }, { id: 'u', name: 'Uninstall LANTERN ROAD 1.7.0', target: 'c:\\g\\road\\UNROAD.exe' }]", "[]", @"C:\G\Road|C:\G\Road\road.x86_64.exe||")]
    [InlineData(Odd, @"[{ id: 'u', name: 'Road away', target: 'c:\\g\\road\\UNROAD.exe' }, { id: 'q', name: 'Road away, quickly', target: 'C:\\G\\Road\\unroad.exe', args: '/S' }]", "['unroad.exe', 'game.exe']", @"C:\G\Road|C:\G\Road\game.exe||")]
    [InlineData(Odd, "[]", "['unroad.exe', 'game.exe']", @"C:\G\Road|C:\G\Road\game.exe||")]
    [InlineData(Odd, "[]", "['unroad.exe', 'edit.exe', 'play.exe']", @"C:\G\Road|||")]
    // A game that uninstalls itself when told to: only a shortcut that does not tell it to says it is the game.
    [InlineData(@"{ id: 'new', name: 'Lantern Road', folder: 'C:\\G\\Road', icon: 'C:\\G\\Road\\road.exe', uninstaller: 'C:\\G\\Road\\road.exe /remove' }", "[]", "['road.exe']", @"C:\G\Road|||")]
    [InlineData(@"{ id: 'new', name: 'Lantern Road', folder: 'C:\\G\\Road', uninstaller: 'C:\\G\\Road\\road.exe /remove' }", @"[{ id: 'u', name: 'Lantern Road', target: 'C:\\G\\Road\\road.exe', args: '/remove' }, { id: 'p', name: 'Road', target: 'C:\\G\\Road\\road.exe' }]", "['road.exe']", @"C:\G\Road|C:\G\Road\road.exe||")]
    // Nothing in Windows' list to say which is the uninstaller: its shortcut's own name does.
    [InlineData("null", @"[{ id: 'u', name: 'Uninstall Lantern Road', target: 'C:\\G\\Road\\unroad.exe' }, { id: 'p', name: 'Play', target: 'C:\\G\\Road\\road.exe' }]", "[]", @"C:\G\Road|C:\G\Road\road.exe||")]
    [InlineData("null", @"[{ id: 'p', name: 'Uninstalled Dreams', target: 'C:\\G\\Dreams\\dreams.exe' }]", "[]", @"C:\G\Dreams|C:\G\Dreams\dreams.exe||")]
    // The folder is not there at all.
    [InlineData(@"{ id: 'new', name: 'Lantern Road', folder: 'C:\\G\\Road' }", "[]", "null", "nothing")]
    // Nothing in Windows' list, only a new shortcut: that is where it is.
    [InlineData("null", @"[{ id: 's', name: 'Play', target: 'C:\\G\\Road\\road.exe' }]", "[]", @"C:\G\Road|C:\G\Road\road.exe||")]
    // And one that was there before says nothing.
    [InlineData("null", @"[{ id: 'was', name: 'Lantern Road', target: 'C:\\G\\Road\\road.exe' }]", "[]", "nothing")]
    [InlineData("null", @"[{ id: 'a', name: 'One', target: 'C:\\G\\One\\1.exe' }, { id: 'b', name: 'Two', target: 'C:\\G\\Two\\2.exe' }]", "[]", "nothing")]
    // What an .msi keeps in Windows' own folder is an icon, not the game.
    [InlineData("null", @"[{ id: 's', name: 'Lantern Road', target: 'C:\\Windows\\Installer\\{A-1}\\Road.exe' }]", "[]", "nothing")]
    [InlineData("null", @"[{ id: 'i', name: 'Lantern Road', target: 'C:\\Windows\\Installer\\{A-1}\\Road.exe' }, { id: 's', name: 'Play', target: 'C:\\G\\Road\\road.exe' }]", "[]", @"C:\G\Road|C:\G\Road\road.exe||")]
    public void Play_starts_what_the_shops_own_shortcut_starts_or_the_next_best(string entry, string shortcuts, string inTheFolder, string went)
    {
        Assert.Equal(
            went,
            Ask(
                "(function (it) { return it ? [it.path, it.exe, it.args, it.from].join('|') : 'nothing'; }("
                + $"whereAnotherShopsGameWent('Lantern Road', {{ before: {{}}, listed: {entry} ? [{entry}] : [], theRest: function (e) {{ return e; }}, "
                + $"shortcuts: {shortcuts}, hadShortcuts: {{ was: true }}, windows: 'C:\\\\Windows' }}, function () {{ return true; }}, function () {{ return {inTheFolder}; }})))"));
    }

    [Fact]
    public void A_name_that_is_not_the_discs_is_said()
    {
        const string Went = @"{ name: 'LR 1.2', path: 'C:\\G\\Road', exe: 'x' }";

        Assert.Equal(
            @"Lantern Road is installed as LR 1.2 in C:\G\Road. Play starts it.",
            Ask($"whereItWentSays('Lantern Road', 'Lantern Road', {Went})"));
        Assert.Equal(
            @"Lantern Road is installed in C:\G\Road. Play starts it.",
            Ask(@"whereItWentSays('Lantern Road', 'Lantern Road', { name: 'Lantern Road version 1.2', path: 'C:\\G\\Road', exe: 'x' })"));
        Assert.Equal(
            @"My Road is installed in C:\G\Road. Open shows its folder.",
            Ask(@"whereItWentSays('Lantern Road', 'My Road', { name: 'Lantern Road', path: 'C:\\G\\Road', exe: '' })"));
    }

    // ---------------------------------------------------------- uninstalling it

    [Theory]
    [InlineData(@"""C:\\G\\Road\\uninst.exe"" /x", "\"C:\\G\\Road\\uninst.exe\" /x")]
    // No quotes and a space in the path, which cmd reads as C:\Program.
    [InlineData(@"C:\\Program Files\\Road\\uninst.exe _?=C:\\Program Files\\Road", "\"C:\\Program Files\\Road\\uninst.exe\" _?=C:\\Program Files\\Road")]
    [InlineData("MsiExec.exe /I{1234}", "\"MsiExec.exe\" /X{1234}")]
    [InlineData("MsiExec.exe /X{1234}", "\"MsiExec.exe\" /X{1234}")]
    public void Its_own_uninstaller_is_run_as_Windows_would(string command, string run)
    {
        Assert.Equal(run, Ask($"theUninstallCommand({{ kind: 'another', uninstaller: '{command}', folder: 'C:\\\\G\\\\Road' }})"));
    }

    [Theory]
    [InlineData("'Au_.exe'", "true")]
    [InlineData("'Un_A.exe'", "true")]
    [InlineData("'Un.exe'", "true")]
    [InlineData("'unreal.exe', 'under.exe'", "false")]
    [InlineData("'_iu14D2N.tmp'", "true")]
    [InlineData("'unins000.exe'", "true")]
    [InlineData("'explorer.exe', 'road.exe', 'setup.tmp'", "false")]
    public void An_uninstaller_that_goes_on_under_another_name_is_still_at_work(string names, string atWork)
    {
        Assert.Equal(atWork, Ask($"String(anUninstallerIsAmong([{names}]))"));
    }

    [Fact]
    public void The_menu_never_removes_its_folder_itself()
    {
        const string Others = @"[{ name: 'Lantern Road', path: 'C:\\G\\Road', uninstaller: 'C:\\G\\Road\\uninst.exe', key: 'k', id: 'i' }]";

        Assert.Equal(
            @"another|C:\G\Road",
            Ask($"(function (h) {{ return h.kind + '|' + h.folder; }}(whichCopyIsUninstalled([], [], 'Lantern Road', function () {{ return true; }}, {Others})))"));

        Assert.Equal(
            @"Press Uninstall to remove Lantern Road from C:\G\Road. Its own uninstaller opens and asks what it needs to.",
            Ask(@"anUninstallPageSays('Lantern Road', { kind: 'another', folder: 'C:\\G\\Road' }, '', false).says"));

        // Kept apart from the folders the menu copied: a menu made before
        // this one removes whatever is written among those.
        Assert.Equal("false", Ask("String(WHERE_OTHER_GAMES_ARE_WRITTEN.indexOf(WHERE_FOLDER_GAMES_ARE_WRITTEN) === 0)"));
    }

    // ---------------------------------------------------------------- the page

    // Named like nothing on the PC the suite runs on.
    private const string Road = "Lantern Road Of This Test";

    private static MenuFacts ADisc() =>
        new(
            "Road", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games:
            [
                new MenuGame(Road, "setup.exe", string.Empty),
                new MenuGame("Second Of This Test", "setup.exe", string.Empty),
            ]);

    /// <summary>
    /// The machine: what is installed is a list the test adds to, under a key
    /// of its own, and the installer runs for as long as the test says.
    /// </summary>
    private string AMachine =>
        "function el(id) { return document.getElementById(id); }\n"
        + "var HDD = " + ThePageOnADiscOfASet.AsJScript(_hdd) + ";\n"
        + "WHERE_OTHER_GAMES_ARE_WRITTEN = 'Software' + BACKSLASH + '" + _key + "' + BACKSLASH + 'Installed';\n"
        + "WHERE_FOLDER_GAMES_ARE_WRITTEN = 'Software' + BACKSLASH + '" + _key + "' + BACKSLASH + 'Games';\n"
        + "var LISTED = 'Software' + BACKSLASH + '" + _key + "' + BACKSLASH + 'Listed', ID = 'HKCU' + BACKSLASH + LISTED + BACKSLASH + 'road';\n"
        + "var installs = false, running = false, started = [], jobs = [];\n"
        + "function tag(p) { return String(p).split(HDD).join('<HDD>').split(DISCROOT).join('<disc>'); }\n"
        + "function put(value, says) { new ActiveXObject('WScript.Shell').RegWrite(ID + BACKSLASH + value, says, 'REG_SZ'); }\n"
        + "function itIsInstalled(name) { installs = true; put('DisplayName', name); put('InstallLocation', HDD + BACKSLASH + 'Road'); put('UninstallString', HDD + BACKSLASH + 'Road' + BACKSLASH + 'uninst.exe'); }\n"
        + "whatWindowsLists = function (idsAlone) { return installs ? [{ id: ID, name: idsAlone ? undefined : whatItsEntrySays(wmiFor('default').Get('StdRegProv'), ID, 'DisplayName') }] : []; };\n"
        + "theShortcutsThereAre = function () { return []; };\n"
        + "installerIsRunning = function () { return running; };\n"
        + "anUninstallerIsRunning = function () { return running; };\n"
        + "aGameIsRunningFrom = function () { return false; };\n"
        + "var reallyStartIt = startIt; startIt = function (what, from) { started.push(tag(what)); running = true; return null; };\n"
        + "startAJob = function (command) { jobs.push(tag(command)); return {}; }; jobIsDone = function () { return true; }; jobCode = function () { return 0; };\n"
        + "function buttonIs() { return el('doIt').innerText.split(String.fromCharCode(8230)).join('...'); }\n"
        + "function now() { return buttonIs() + ' | ' + tag(el('stillWanted').innerText); }\n"
        + "function ticks(n) { for (var i = 0; i < n; i++) { tick(); } }\n";

    [Fact]
    public void The_installer_closes_and_Play_starts_what_it_put_there_now_and_the_next_time()
    {
        string[] went = OnThePage(
            "showGame(0); out.push(now()); doTheThing(); out.push(now()); doTheThing(); out.push('started ' + started.length); tick(); tick(); out.push(now());\n"
            + "itIsInstalled('" + Road + "'); running = false; tick(); out.push(now());\n"
            + "out.push('waiting ' + window.timers.length);\n"
            + "elsewhere.was = null; showGame(1); out.push(buttonIs()); showGame(0); out.push(buttonIs());\n"
            + "doTheThing(); out.push(started.join(' + '));\n");

        Assert.Equal(
            [
                "Install |",
                // Said before the start, which can hold the page for a minute,
                // and a press meanwhile starts nothing.
                "Starting... | Starting the installer. Windows checks a file this size before it runs it, which can take a minute.",
                "started 0",
                "Installing... | Installing " + Road + ". This menu waits for the installer and says when it is done.",
                "Play | " + Road + " is installed in <HDD>\\Road. Play starts it.",
                "waiting 0",
                "Install",
                "Play",
                "close",
                "<disc>\\setup.exe + <HDD>\\Road\\road.exe",
            ],
            went);
    }

    [Fact]
    public void One_that_will_not_start_gives_the_button_back()
    {
        string[] went = OnThePage(
            "startIt = function () { return 'That would not start.'; };\n"
            + "showGame(0); doTheThing(); tick(); out.push(buttonIs() + ' ' + el('doIt').parentNode.className + ' | ' + alerts.join() + ' | waiting ' + window.timers.length + ', busy ' + restoring.busy);\n");

        Assert.Equal(["Install btn next | That would not start. | waiting 0, busy false"], went);
    }

    [Fact]
    public void Closed_with_nothing_installed_it_says_so_and_finds_one_that_comes_a_moment_later()
    {
        string[] went = OnThePage(
            "showGame(0); doTheThing(); tick(); running = false; ticks(6); out.push(now()); out.push('waiting ' + window.timers.length);\n"
            + "ticks(3); out.push(buttonIs());\n"
            + "itIsInstalled('" + Road + "'); tick(); out.push(now()); out.push('waiting ' + window.timers.length);\n");

        Assert.Equal(
            [
                "Install | The installer closed, and " + Road + " is not on this machine. Install runs it again.",
                "waiting 1",
                "Install",
                "Play | " + Road + " is installed in <HDD>\\Road. Play starts it.",
                "waiting 0",
            ],
            went);
    }

    [Fact]
    public void It_stops_looking_after_ten_minutes_or_when_another_installer_starts()
    {
        string[] went = OnThePage(
            "showGame(0); doTheThing(); tick(); running = false; ticks(6);\n"
            + "ticks(130); out.push('waiting ' + window.timers.length);\n"
            + "doTheThing(); tick(); running = false; ticks(6); out.push('waiting ' + window.timers.length);\n"
            + "showGame(1); doTheThing(); tick(); running = false; ticks(6); out.push('waiting ' + window.timers.length);\n");

        Assert.Equal(["waiting 0", "waiting 1", "waiting 1"], went);
    }

    [Fact]
    public void Uninstall_runs_its_own_uninstaller_waits_for_it_and_leaves_the_folder_alone()
    {
        string[] went = OnThePage(
            "showGame(0); doTheThing(); tick(); itIsInstalled('" + Road + "'); running = false; ticks(6);\n"
            + "uninstallIt(); out.push(tag(el('whereSays').innerText)); running = true; whereGo(); out.push(now()); ticks(9); out.push(now()); out.push(jobs.join(' + '));\n"
            // Gone from Windows' list, with a save left in the folder.
            + "new ActiveXObject('WScript.Shell').RegDelete(ID + BACKSLASH); running = false; ticks(7); out.push(now());\n"
            + "out.push('written down still: ' + (whereTheGameIs('" + Road + "') !== null));\n");

        Assert.Equal(
            [
                "Press Uninstall to remove " + Road + " from <HDD>\\Road. Its own uninstaller opens and asks what it needs to.",
                "Uninstalling... | Uninstalling " + Road + ". Its own uninstaller has the rest of the questions.",
                "Uninstalling... | Uninstalling " + Road + ". Its own uninstaller has the rest of the questions.",
                "\"<HDD>\\Road\\uninst.exe\"",
                "Install | " + Road + " is uninstalled. 2 files are left in <HDD>\\Road.",
                "written down still: false",
            ],
            went);

        Assert.True(File.Exists(Path.Combine(_hdd, "Road", "road.exe")));
    }

    [Fact]
    public void An_uninstaller_closed_without_uninstalling_leaves_Play()
    {
        string[] went = OnThePage(
            "showGame(0); doTheThing(); tick(); itIsInstalled('" + Road + "'); running = false; ticks(6);\n"
            + "uninstallIt(); whereGo(); ticks(9); out.push(now());\n");

        Assert.Equal(
            ["Play | " + Road + " was not uninstalled, because its uninstaller was not allowed to start or was cancelled. Uninstall tries again."],
            went);
    }

    // With no program found, Windows' list is all that says it is there.
    [Fact]
    public void One_with_no_program_found_is_gone_when_Windows_stops_listing_it()
    {
        string[] went = OnThePage(
            "function howMany() { return theOtherGamesWrittenDown(wmiFor('default').Get('StdRegProv'), '" + Road + "').length; }\n"
            + "itIsInstalled('" + Road + "');\n"
            + "writeAnotherShopsGameDown('" + Road + "', { id: ID, name: '" + Road + "', path: '', exe: '', args: '', from: '' });\n"
            + "out.push('listed ' + howMany());\n"
            + "new ActiveXObject('WScript.Shell').RegDelete(ID + BACKSLASH); out.push('gone ' + howMany());\n");

        Assert.Equal(["listed 1", "gone 0"], went);
    }

    [Fact]
    public void A_preview_starts_nothing_and_looks_at_nothing()
    {
        string[] went = OnThePage(
            "thisIsAPreview(); startIt = reallyStartIt; var looked = 0; howThingsAreBeforeAnInstaller = function () { looked++; return { listed: {}, shortcuts: {} }; };\n"
            + "showGame(0); doTheThing(); out.push('looked ' + looked + ' | ' + alerts.join(' + '));\n");

        Assert.Equal(["looked 0 | This is a preview of the menu. Nothing starts from here, because the disc has not been made yet."], went);
    }

    // ------------------------------------------------ what this PC really lists

    [Fact]
    public void Windows_list_and_the_shortcuts_are_really_read()
    {
        // Read and nothing else. Every Windows has something in both, CI's too.
        string said = Ask(
            "(function () { var l = whatWindowsLists(false), n = 0, i; for (i = 0; i < l.length; i++) { n += l[i].name ? 1 : 0; }"
            + " var s = theShortcutsThereAre(), w = howThingsAreBeforeAnInstaller();"
            + " return (n > 0) + ' ' + (s.length > 0) + ' ' + (whatAShortcutStarts(s[0]).id === s[0]) + ' ' + anythingIsNewSince(w) + ' ' + anythingIsNewSince({ listed: {}, shortcuts: {} }); }())");

        Assert.Equal("true true true false true", said);
    }

    private string[] OnThePage(string test)
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(ADisc()),
            new Uri(Path.Combine(_disc, "AUTORUN", "menu.hta")).AbsoluteUri,
            "var DISCROOT = " + ThePageOnADiscOfASet.AsJScript(_disc) + ";\n"
                + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
                + AMachine + test + "WScript.Echo(out.join('\\n'));\n");

        return went.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.js");

        File.WriteAllText(
            job,
            File.ReadAllText(Path.Combine(_folder, "menu.js")) + "\nWScript.Echo(" + expression + ");\n",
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

        string output = WaitingForAScript.WhatItSaid(running, 60_000);

        Assert.True(running.ExitCode == 0, $"cscript failed for `{expression}`:\n{output}");

        return output.Trim();
    }
}
