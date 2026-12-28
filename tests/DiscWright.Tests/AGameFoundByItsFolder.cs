using DiscWright.Core;
using DiscWright.Menu;
using Microsoft.Win32;

namespace DiscWright.Tests;

/// <summary>
/// A GOG game that is on the machine after a quiet install and is not in
/// GOG's list under the disc's name: found by the folder the menu sent it to.
/// </summary>
/// <remarks>
/// Two real ones did this on 28 December 2026, and the menu offered to
/// install them again. What Windows lists is stood in for by a key of the
/// test's own, and the shortcuts by real ones in a folder of its own.
/// </remarks>
public sealed class AGameFoundByItsFolder : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwfound_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _key = "DiscWright tests " + Guid.NewGuid().ToString("N")[..8];

    private const string Castle = "Castle Of This Test HD";

    public AGameFoundByItsFolder()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "disc", "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_folder, "menu"));
        Directory.CreateDirectory(Path.Combine(_folder, "games", Castle));
        File.WriteAllText(Path.Combine(_folder, "disc", "setup.exe"), "an installer");
    }

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + _key, throwOnMissingSubKey: false);

        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private string AMachine =>
        "function el(id) { return document.getElementById(id); }\n"
        + "var HDD = " + ThePageOnADiscOfASet.AsJScript(Path.Combine(_folder, "games")) + ", MENU = " + ThePageOnADiscOfASet.AsJScript(Path.Combine(_folder, "menu")) + ";\n"
        + "var KEY = 'Software' + BACKSLASH + '" + _key + "' + BACKSLASH, code = 0, reads = 500000000, ids = [], links = [], started = [];\n"
        + "WHERE_OTHER_GAMES_ARE_WRITTEN = KEY + 'Installed'; WHERE_FOLDER_GAMES_ARE_WRITTEN = KEY + 'Games';\n"
        + "function lists(id, name, folder) { var at = 'HKCU' + BACKSLASH + KEY + 'Listed' + BACKSLASH + id, shell = new ActiveXObject('WScript.Shell'); ids.push(at);\n"
        + "  shell.RegWrite(at + BACKSLASH + 'DisplayName', name, 'REG_SZ'); shell.RegWrite(at + BACKSLASH + 'InstallLocation', folder, 'REG_SZ'); shell.RegWrite(at + BACKSLASH + 'UninstallString', '\"' + HDD + BACKSLASH + '" + Castle + "' + BACKSLASH + 'unins000.exe\"', 'REG_SZ'); }\n"
        + "function file(name) { new ActiveXObject('Scripting.FileSystemObject').CreateTextFile(HDD + BACKSLASH + '" + Castle + "' + BACKSLASH + name, true).Close(); }\n"
        + "function shortcut(name, to) { var path = MENU + BACKSLASH + name + '.lnk', made = new ActiveXObject('WScript.Shell').CreateShortcut(path); made.TargetPath = HDD + BACKSLASH + '" + Castle + "' + BACKSLASH + to; made.Save(); links.push(path); }\n"
        + "whatWindowsLists = function (idsAlone) { var all = [], i; for (i = 0; i < ids.length; i++) { all.push({ id: ids[i], name: idsAlone ? undefined : whatItsEntrySays(wmiFor('default').Get('StdRegProv'), ids[i], 'DisplayName') }); } return all; };\n"
        + "theShortcutsThereAre = function () { return links; };\n"
        + "startAJob = function () { return {}; }; jobIsDone = function () { return true; }; jobCode = function () { return code; };\n"
        + "theFoldersGogKeeps = function () { return [HDD]; };\n"
        + "whatTheDriveOfAFolderIs = function () { return { drive: 'C:', exists: true, kind: 2, ready: true, free: 128849018880 }; };\n"
        + "startIt = function (what) { started.push(tag(what)); return null; };\n"
        + "function tag(said) { return String(said).split(HDD).join('<games>'); }\n"
        + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
        + "function install() { showGame(0); doTheThing(); whereGo(); quietly.read = reads; tick(); }\n"
        + "function now() { return el('doIt').innerText + ' | ' + tag(el('stillWanted').innerText); }\n";

    private const string IsThere = "Play | " + Castle + " is installed in <games>\\" + Castle + ". Play starts it.";

    [Fact]
    public void Registered_under_another_name_it_is_found_and_the_disc_says_Play_from_now_on()
    {
        string[] went = OnThePage(
            "file('Castle Extreme.exe'); file('Castle.exe'); file('unins000.exe');\n"
            + "lists('1207658713_is1', 'Castle Of This Test Extreme HD', HDD + BACKSLASH + '" + Castle + "' + BACKSLASH);\n"
            + "shortcut('" + Castle + "', 'Castle.exe'); shortcut('Uninstall it', 'unins000.exe');\n"
            + "install(); out.push(now());\n"

            // The next time the disc is put in: only what is written down.
            + "ids = []; links = []; showGame(0); out.push(el('doIt').innerText); doTheThing(); out.push(started.join());\n");

        Assert.Equal([IsThere, "Play", "close", $@"<games>\{Castle}\Castle.exe"], went);
    }

    [Fact]
    public void With_no_shortcut_the_one_program_in_the_folder_is_the_game()
    {
        string[] went = OnThePage(
            "file('Castle.exe'); file('unins000.exe'); lists('GOGPACKCASTLE_is1', 'Something Else', HDD + BACKSLASH + '" + Castle + "');\n"
            + "install(); out.push(now()); doTheThing(); out.push(started.join());\n");

        Assert.Equal([IsThere, "close", $@"<games>\{Castle}\Castle.exe"], went);
    }

    [Fact]
    public void An_installer_that_ends_with_a_number_of_its_own_is_not_believed_over_the_game_it_left()
    {
        // Stronghold Crusader HD's, on the test machine.
        string[] went = OnThePage(
            "file('Castle.exe'); file('unins000.exe'); lists('1207658713_is1', 'Castle Of This Test Extreme HD', HDD + BACKSLASH + '" + Castle + "'); code = 5;\n"
            + "install(); out.push(now());\n");

        Assert.Equal([IsThere], went);
    }

    public static TheoryData<string, string> NotFound => new()
    {
        { "nothing is listed", string.Empty },
        { "what is listed is somewhere else", "lists('1_is1', 'Castle Of This Test Extreme HD', HDD + BACKSLASH + 'Another');" },
        { "it is not a GOG installer's entry", "lists('Castle', 'Castle Of This Test Extreme HD', HDD + BACKSLASH + '" + Castle + "');" },
        { "nobody can say which program it is", "file('Another.exe'); lists('1_is1', 'Something Else', HDD + BACKSLASH + '" + Castle + "');" },
        { "it never began", "code = 5; reads = 0; lists('1_is1', 'Something Else', HDD + BACKSLASH + '" + Castle + "');" },
        { "it broke before its end", "new ActiveXObject('Scripting.FileSystemObject').DeleteFile(HDD + BACKSLASH + '" + Castle + "' + BACKSLASH + 'unins000.exe'); lists('1_is1', 'Something Else', HDD + BACKSLASH + '" + Castle + "');" },
    };

    [Theory]
    [MemberData(nameof(NotFound))]
    public void When_it_cannot_be_told_nothing_is_written_down_and_Install_stays(string because, string so)
    {
        string[] went = OnThePage("file('Castle.exe'); file('unins000.exe'); " + so + " install(); out.push(el('doIt').innerText); out.push(String(whereTheGameIs('" + Castle + "') === null));\n");

        Assert.True(went.SequenceEqual(["Install", "true"]), because + ": " + string.Join(" / ", went));
    }

    // The search after it looks at names as well, so these are asked of the
    // rule itself: only what is in the folder is new, and nothing in it is
    // nothing to look for.
    [Fact]
    public void Only_what_is_in_the_folder_counts_as_new()
    {
        Assert.Equal(
            ["a_is1 is old, b_is1 is new", "nothing"],
            OnThePage(
                "function rest(entry) { return { folder: entry.at }; }\n"
                + "var was = asBeforeWhatIsInAFolder('C:/G/One', [{ id: 'a_is1', at: 'C:/G/Two' }, { id: 'b_is1', at: 'C:/G/One' }], rest);\n"
                + "out.push('a_is1 is ' + (was.listed.a_is1 ? 'old' : 'new') + ', b_is1 is ' + (was.listed.b_is1 ? 'old' : 'new'));\n"
                + "out.push(asBeforeWhatIsInAFolder('C:/G/Three', [{ id: 'a_is1', at: 'C:/G/Two' }], rest) === null ? 'nothing' : 'something');\n"));
    }

    [Theory]
    [InlineData(@"C:\Games\One\", @"c:\games\one", "true")]
    [InlineData("\"C:\\Games\\One\"", @"C:\Games\One", "true")]
    [InlineData(@"C:\Games\One Two", @"C:\Games\One", "false")]
    [InlineData("", "", "false")]
    public void A_folder_is_the_same_however_it_is_written(string one, string other, string same)
    {
        Assert.Equal([same], OnThePage($"out.push(String(isTheSameFolder({ThePageOnADiscOfASet.AsJScript(one)}, {ThePageOnADiscOfASet.AsJScript(other)})));\n"));
    }

    private string[] OnThePage(string test)
    {
        MenuFacts facts = new(
            "Castle", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games: [new MenuGame(Castle, "setup.exe", string.Empty, Quietly: new AQuietInstall(1241513984, AQuietInstall.TheCurrentKindReads))]);

        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(facts),
            new Uri(Path.Combine(_folder, "disc", "AUTORUN", "menu.hta")).AbsoluteUri,
            "var DISCROOT = " + ThePageOnADiscOfASet.AsJScript(Path.Combine(_folder, "disc")) + ";\n" + AMachine + test + "WScript.Echo(out.join('\\n'));\n");

        return went.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }
}
