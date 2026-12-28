using System.Text;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Menu;

using Microsoft.Win32;

namespace DiscWright.Tests;

/// <summary>
/// An installer from another shop that is made as GOG's are, installed by
/// the menu with its own bar: which ones the disc says that of, what the page
/// says and offers, and that Play is there afterwards.
/// </summary>
public sealed class AnotherShopsInstallerRunQuietly : IDisposable
{
    // Named like nothing on the PC the suite runs on.
    private const string Road = "Quiet Road Of This Test";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwothers_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _key = "DiscWright-Test-" + Guid.NewGuid().ToString("N")[..8];

    public AnotherShopsInstallerRunQuietly()
    {
        Directory.CreateDirectory(Path.Combine(_folder, "disc", "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_folder, "games"));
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

    // ------------------------------------------------ which the disc says it of

    [Theory]
    [InlineData("5.5.7")]
    [InlineData("5.6.1")]
    [InlineData("6.0.0")]
    [InlineData("6.7.0")]
    public void One_made_with_a_version_that_was_tried_is_run_quietly(string version)
    {
        Assert.Equal(
            new AQuietInstall(400_000_000, 0, FromAnotherShop: true),
            AnInnoSetupInstaller.HowItInstallsQuietly(AGame(GameKind.AnotherInstaller, "setup.exe"), AFrontThatSays(version)));
    }

    [Theory]
    // Versions nobody tried, 7 among them, and one that only begins like 6.
    [InlineData(GameKind.AnotherInstaller, "setup.exe", "5.2.3")]
    [InlineData(GameKind.AnotherInstaller, "setup.exe", "5.3.10")]
    [InlineData(GameKind.AnotherInstaller, "setup.exe", "7.0.0")]
    [InlineData(GameKind.AnotherInstaller, "setup.exe", "60.1.0")]
    // Made another way.
    [InlineData(GameKind.AnotherInstaller, "setup.exe", "")]
    [InlineData(GameKind.AnotherInstaller, "setup.msi", "6.7.0")]
    // GOG's has rules of its own, and a folder of files installs nothing.
    [InlineData(GameKind.GogInstaller, "setup.exe", "5.6.2")]
    [InlineData(GameKind.FilesWithLauncher, "setup.exe", "6.7.0")]
    public void Any_other_keeps_its_own_window(GameKind kind, string file, string version)
    {
        Assert.Null(AnInnoSetupInstaller.HowItInstallsQuietly(AGame(kind, file), AFrontThatSays(version)));
    }

    [Theory]
    [InlineData("6.7.0", true)]
    [InlineData("", false)]
    public async Task The_menu_a_disc_carries_says_so(string version, bool quiet)
    {
        RecordingWriter wrote = new();
        PlannedDisc disc = new(1, [], 0);

        await new WriteTheMenuStep(theFrontOfAFile: (_, _) => AFrontThatSays(version)).Run(
            new BuildContext(
                new DiscProject("ROAD", [AGame(GameKind.AnotherInstaller, "setup.exe")], new DiscOptions(), Artwork: null, Extras: null),
                new DiscLayout([disc], 1_000_000, true),
                disc,
                @"C:\stage",
                wrote),
            CancellationToken.None);

        string page = wrote.Texts.Single(text => text.Path.EndsWith("menu.hta", StringComparison.Ordinal)).Text;

        Assert.Equal(quiet, page.Contains("quiet: 1, reads: 0, bytes: 400000000, other: 1", StringComparison.Ordinal));
        Assert.Equal(quiet, page.Contains("quiet: 1", StringComparison.Ordinal));
    }

    [Fact]
    public void GOGs_are_never_said_to_be_another_shops()
    {
        Assert.DoesNotContain("other: 1", MenuWriter.MenuPage(ADisc(new AQuietInstall(1000, 290))), StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- the page

    [Fact]
    public void The_page_offers_its_own_installer_and_Play_is_there_when_it_is_done()
    {
        string[] went = OnThePage(
            "showGame(0); doTheThing(); out.push(thePage());\n"
            + "itIsInstalled(HDD + BACKSLASH + ROAD); whereGo(); out.push(own());\n"
            + "ends(0); out.push(now());\n"
            + "out.push(jobs.join(' + ')); out.push('windows ' + started.length);\n"
            + "showGame(1); showGame(0); out.push(el('doIt').innerText); doTheThing(); out.push(started.join());\n");

        Assert.Equal(
            [
                "Install | Installing accepts the game's licence. Its own installer shows it, and anything else it asks. | offered",
                "not offered",
                "Play | " + Road + " is installed in <games>\\" + Road + ". Play starts it.",
                "quietly",
                "windows 0",
                "Play",
                "close",
                "<games>\\" + Road + "\\road.exe",
            ],
            went);
    }

    [Fact]
    public void One_that_went_somewhere_else_is_found_there()
    {
        string[] went = OnThePage(
            "showGame(0); doTheThing(); itIsInstalled(HDD + BACKSLASH + 'Elsewhere'); whereGo(); ends(0); out.push(now());\n");

        Assert.Equal(["Play | " + Road + @" is installed in <games>\Elsewhere. Play starts it."], went);
    }

    [Fact]
    public void Its_own_installer_opens_its_window_and_the_next_Install_asks_again()
    {
        string[] went = OnThePage(
            "showGame(0); doTheThing(); openItsOwnInstaller(); tick(); out.push(started.join() + ' | jobs ' + jobs.length + ' | ' + el('whereScreen').style.display + ' | ' + own());\n"
            + "opened = false; for (var i = 0; i < 6; i++) { tick(); }\n"
            + "doTheThing(); out.push('asks ' + el('whereScreen').style.display + ', windows ' + started.length);\n"
            + "whereCancel(); out.push(own());\n");

        Assert.Equal([@"<disc>\setup.exe | jobs 0 | none | not offered", "asks block, windows 1", "not offered"], went);
    }

    [Fact]
    public void One_that_stopped_part_way_names_the_games_installer_and_not_GOGs()
    {
        string[] went = OnThePage("showGame(0); doTheThing(); whereGo(); ends(4); out.push(now());\n");

        Assert.Single(went);
        Assert.StartsWith("Install | ", went[0], StringComparison.Ordinal);
        Assert.Contains("the game's own installer", went[0], StringComparison.Ordinal);
        Assert.DoesNotContain("GOG", went[0], StringComparison.Ordinal);
    }

    // No entry in Windows' list, no uninstaller and no shortcut: allowed, and
    // the game was taken for a broken one and deleted.
    [Fact]
    public void One_that_ended_well_is_never_taken_away_because_it_was_not_found()
    {
        string[] went = OnThePage(
            "function inside() { var files = new ActiveXObject('Scripting.FileSystemObject'), at = HDD + BACKSLASH + ROAD; return files.FolderExists(at) ? files.GetFolder(at).Files.Count + ' files' : 'gone'; }\n"
            + "function copies() { var files = new ActiveXObject('Scripting.FileSystemObject'); files.CreateFolder(HDD + BACKSLASH + ROAD); files.CreateTextFile(HDD + BACKSLASH + ROAD + BACKSLASH + 'road.exe', true).Close(); }\n"
            + "showGame(0); doTheThing(); whereGo(); copies(); ends(0); out.push(now()); out.push(inside());\n"

            // The same, and it says that it failed: half a game, taken away.
            + "new ActiveXObject('Scripting.FileSystemObject').DeleteFolder(HDD + BACKSLASH + ROAD); DISC.games[0].quietFailed = false; done = false;\n"
            + "doTheThing(); whereGo(); copies(); ends(4); out.push(inside());\n");

        Assert.Equal(
            [
                "Install | " + Road + " is in <games>\\" + Road + ", but the menu cannot find it among the games on this PC. Start it from that folder.",
                "1 files",
                "gone",
            ],
            went);
    }

    [Fact]
    public void One_that_ended_well_and_is_nowhere_is_not_said_to_have_stopped()
    {
        string[] went = OnThePage("showGame(0); doTheThing(); whereGo(); ends(0); out.push(now());\n");

        Assert.Equal(
            ["Install | " + Road + "'s installer finished, and the menu cannot find where it put the game. Install opens the game's own installer, which says where."],
            went);
    }

    [Fact]
    public void A_GOG_game_has_no_such_button_and_keeps_its_words()
    {
        string[] went = OnThePage(
            "showGame(0); doTheThing(); out.push(el('whereNote').innerText.indexOf('EULA.txt') > 0 ? 'GOG note' : 'other note'); out.push(own());\n"
            + "whereGo(); ends(4); out.push(now().indexOf(\"GOG's own installer\") > 0 ? 'GOG words' : now());\n",
            fromAnotherShop: false);

        Assert.Equal(["GOG note", "not offered", "GOG words"], went);
    }

    [Theory]
    [InlineData(true, "false")]
    [InlineData(false, "true")]
    public void On_a_set_only_GOGs_is_installed_quietly(bool fromAnotherShop, string quietly)
    {
        Assert.Equal([quietly], OnThePage("out.push(String(aSetsGameInstallsQuietly(DISC.games[0], false)));\n", fromAnotherShop));
    }

    private static MenuFacts ADisc(AQuietInstall quietly) =>
        new(
            "Road", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games: [new MenuGame(Road, "setup.exe", string.Empty, Quietly: quietly), new MenuGame("Second Of This Test", "setup.exe", string.Empty)]);

    private string AMachine =>
        "function el(id) { return document.getElementById(id); }\n"
        + "var ROAD = '" + Road + "', HDD = " + ThePageOnADiscOfASet.AsJScript(Path.Combine(_folder, "games")) + ";\n"
        + "var KEY = 'Software' + BACKSLASH + '" + _key + "' + BACKSLASH, ID = 'HKCU' + BACKSLASH + KEY + 'Listed' + BACKSLASH + 'road';\n"
        + "var installs = false, opened = false, done = false, code = 0, started = [], jobs = [];\n"
        + "WHERE_OTHER_GAMES_ARE_WRITTEN = KEY + 'Installed'; WHERE_FOLDER_GAMES_ARE_WRITTEN = KEY + 'Games';\n"
        + "function tag(p) { return String(p).split(HDD).join('<games>').split(DISCROOT).join('<disc>'); }\n"
        + "function put(value, says) { new ActiveXObject('WScript.Shell').RegWrite(ID + BACKSLASH + value, says, 'REG_SZ'); }\n"
        + "function itIsInstalled(folder) { var files = new ActiveXObject('Scripting.FileSystemObject'); files.CreateFolder(folder); files.CreateTextFile(folder + BACKSLASH + 'road.exe', true).Close();\n"
        + "  installs = true; put('DisplayName', ROAD + ' version 1.2'); put('InstallLocation', folder + BACKSLASH); put('UninstallString', folder + BACKSLASH + 'unins000.exe'); }\n"
        // Listed only once the installer has ended, so that what was there
        // before it is really looked at before it.
        + "whatWindowsLists = function (idsAlone) { return installs && done ? [{ id: ID, name: idsAlone ? undefined : whatItsEntrySays(wmiFor('default').Get('StdRegProv'), ID, 'DisplayName') }] : []; };\n"
        + "theShortcutsThereAre = function () { return []; };\n"
        + "installerIsRunning = function () { return opened; };\n"
        + "startIt = function (what) { started.push(tag(what)); opened = true; return null; };\n"
        + "startAJob = function (command) { jobs.push(command.indexOf('/VERYSILENT') > 0 && command.indexOf('/DIR=') > 0 ? 'quietly' : tag(command)); return {}; };\n"
        + "jobIsDone = function () { return done; }; jobCode = function () { return code; };\n"
        + "theFoldersGogKeeps = function () { return [HDD]; };\n"
        + "whatTheDriveOfAFolderIs = function () { return { drive: 'C:', exists: true, kind: 2, ready: true, free: 128849018880 }; };\n"
        + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
        + "function ends(with_) { quietly.read = 500000000; code = with_; done = true; tick(); }\n"
        + "function own() { return el('whereOwn').style.display === 'none' ? 'not offered' : 'offered'; }\n"
        + "function thePage() { return el('whereHeadline').innerText + ' | ' + el('whereNote').innerText + ' | ' + own(); }\n"
        + "function now() { return el('doIt').innerText + ' | ' + tag(el('stillWanted').innerText); }\n";

    private string[] OnThePage(string test, bool fromAnotherShop = true)
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(ADisc(new AQuietInstall(400_000_000, 0, FromAnotherShop: fromAnotherShop))),
            new Uri(Path.Combine(_folder, "disc", "AUTORUN", "menu.hta")).AbsoluteUri,
            "var DISCROOT = " + ThePageOnADiscOfASet.AsJScript(Path.Combine(_folder, "disc")) + ";\n" + AMachine + test + "WScript.Echo(out.join('\\n'));\n");

        return went.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    [Theory]
    [InlineData("setup-1.bin,setup-2.bin", true)]
    [InlineData("setup-1.bin,setup-10.bin,setup-2.bin,setup-3.bin,setup-4.bin,setup-5.bin,setup-6.bin,setup-7.bin,setup-8.bin,setup-9.bin", true)]
    // Named the other way Inno Setup has, one out of the row, and something
    // else that only begins like a part.
    [InlineData("setup-1a.bin,setup-1b.bin", false)]
    [InlineData("setup-1.bin,setup-3.bin", false)]
    [InlineData("setup-1.bin,setup-extra.bin", false)]
    public void Parts_the_menu_would_not_find_leave_it_its_own_window(string parts, bool quietly)
    {
        ListedFile setup = new("setup.exe", 1_000_000);
        GameFolder game = new(
            @"C:\games\Road", GameKind.AnotherInstaller, "Road", "Road", setup,
            [setup, .. parts.Split(',').Select(name => new ListedFile(name, 5_000_000))], [], null);

        AQuietInstall? how = AnInnoSetupInstaller.HowItInstallsQuietly(game, AFrontThatSays("6.7.0"));

        Assert.Equal(quietly, how is not null);
        Assert.Equal(quietly ? parts.Split(',').Length : 0, how?.Parts ?? 0);
    }

    [Theory]
    // Windows was told No: nothing was read. The copy listed is another shop's.
    [InlineData("5; quietly.read = 0", "Install")]
    [InlineData("0; quietly.read = 9", "Play")]
    public void One_refused_is_not_said_to_be_a_copy_that_was_there_before(string ended, string button)
    {
        string[] went = OnThePage(
            "whatWindowsLists = function () { return [{ id: ID, name: ROAD }]; }; itIsInstalled(HDD + BACKSLASH + 'Elsewhere'); put('DisplayName', ROAD);\n"
            + "showGame(0); doTheThing(); whereGo(); code = " + ended + "; done = true; tick(); out.push(now().split(' | ')[0]);\n");

        Assert.Equal([button], went);
    }

    private static GameFolder AGame(GameKind kind, string file)
    {
        ListedFile setup = new(file, 400_000_000);

        return new GameFolder(@"C:\games\Road", kind, "Road", "Road", setup, [setup], [], null);
    }

    private static byte[] AFrontThatSays(string version)
    {
        byte[] front = new byte[760_000];

        if (version.Length > 0)
        {
            Encoding.ASCII.GetBytes($"Inno Setup Setup Data ({version})").CopyTo(front, 742_000);
        }

        return front;
    }
}
