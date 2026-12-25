using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// A patch or a mod that is a program of its own, from anywhere but GOG: its
/// window asks which folder the game is in, and the menu says which.
/// </summary>
public sealed class AnInstallerThatAsksForAFolder : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("dwasksfolder_").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [InlineData("'C:/Games/Loose'", "true", "Installing The Patch. If it asks for a folder, choose C:\\Games\\Loose (copied, so you can paste it).")]
    [InlineData("'C:/Games/Loose'", "false", "Installing The Patch. If it asks for a folder, choose C:\\Games\\Loose.")]
    [InlineData("'C:/Games/Loose/'", "false", "Installing The Patch. If it asks for a folder, choose C:\\Games\\Loose.")]

    // Not known, or no folder anybody keeps one game in: as it always was.
    [InlineData("''", "false", Waits)]
    [InlineData("null", "true", Waits)]
    [InlineData("'D:/'", "true", Waits)]
    public void It_says_which_folder_to_choose_when_it_knows(string folder, string copied, string says)
    {
        Assert.Equal(
            [says],
            OnThePage($"var folder = {folder}; out.push(whatAnInstallerMayAskSays('The Patch', folder === null ? null : folder.split('/').join(BACKSLASH), {copied}));\n"));
    }

    private const string Waits = "Installing The Patch. This menu waits for the installer and says when it is done.";

    [Fact]
    public void Its_line_names_the_folder_until_it_has_closed()
    {
        string[] went = OnThePage(
            "showGame(0); runTheAddOn(1); out.push(lineIs() + ' | copied ' + copied.join());\n"
            + "running = true; tick(); out.push(lineIs());\n"
            + "running = false; tick(); out.push(lineIs() + ' | ' + windows.join());\n");

        Assert.Equal(
            [
                @"Installing Map Pack. If it asks for a folder, choose C:\Games\Loose (copied, so you can paste it). | copied C:\Games\Loose",
                @"Installing Map Pack. If it asks for a folder, choose C:\Games\Loose (copied, so you can paste it).",
                "The installer for Map Pack has closed. | mappack.exe",
            ],
            went);
    }

    [Theory]
    [InlineData("window.clipboardData = { setData: function () { return false; } };")]
    [InlineData("window.clipboardData = { setData: function () { throw new Error('busy'); } };")]
    [InlineData("window.clipboardData = undefined;")]
    public void Nothing_says_it_is_copied_when_Windows_would_not(string clipboard)
    {
        string[] went = OnThePage(clipboard + "\nshowGame(0); runTheAddOn(1); out.push(lineIs());\n");

        Assert.Equal([@"Installing Map Pack. If it asks for a folder, choose C:\Games\Loose."], went);
    }

    [Fact]
    public void Updates_with_a_window_of_their_own_say_it_too()
    {
        string[] went = OnThePage("showGame(0); runTheUpdate(); out.push(lineIs() + ' | ' + commands.length);\n");

        Assert.Equal(
            [@"Installing the update to 1.3. If it asks for a folder, choose C:\Games\Loose (copied, so you can paste it). | 1"],
            went);
    }

    [Fact]
    public void Nothing_is_copied_or_said_when_it_did_not_start_or_installs_by_itself()
    {
        string[] went = OnThePage(
            "startIt = function () { return 'It would not start.'; }; startTheCommand = startIt;\n"
            + "showGame(0); runTheAddOn(1); runTheUpdate();\n"
            + "out.push(alerts.join() + ' | ' + lineIs() + ' | copied ' + copied.length);\n"
            + "runTheAddOn(0); out.push('jobs ' + jobs.length + ' | copied ' + copied.length);\n");

        Assert.Equal(["It would not start.,It would not start. |  | copied 0", "jobs 1 | copied 0"], went);
    }

    private string[] OnThePage(string test)
    {
        string disc = Path.Combine(_root, Guid.NewGuid().ToString("N")[..8]);
        string autorun = Directory.CreateDirectory(Path.Combine(disc, "AUTORUN")).FullName;
        Directory.CreateDirectory(Path.Combine(disc, "Add-ons"));

        foreach (string file in new[] { "gogs.exe", "mappack.exe", "p12.exe", "p13.exe" })
        {
            File.WriteAllText(Path.Combine(disc, "Add-ons", file), "not a program");
        }

        MenuFacts facts = new(
            "Loose", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games:
            [
                new MenuGame(
                    "Loose", "Loose/game.exe", string.Empty,
                    Given:
                    [
                        new MenuAddOn("Gogs Own", "Add-ons/gogs.exe", null, new AQuietInstall(1000, AQuietInstall.TheCurrentKindReads)),
                        new MenuAddOn("Map Pack", "Add-ons/mappack.exe"),
                        new MenuAddOn("Update 1.2", "Add-ons/p12.exe"),
                        new MenuAddOn("Update 1.3", "Add-ons/p13.exe"),
                    ]),
            ]);

        string went = ThePageOnADiscOfASet.RunIn(
            _root,
            ThePageOnADiscOfASet.PageScriptFor(facts),
            new Uri(Path.Combine(autorun, "menu.hta")).AbsoluteUri,
            "var windows = [], commands = [], jobs = [], copied = [], running = false;\n"
            + "function el(id) { return document.getElementById(id); }\n"
            + "function lineIs() { return el('stillWanted').innerText; }\n"
            + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
            + "whereTheGameIs = function () { return { exe: 'x', dir: ['C:', 'Games', 'Loose', ''].join(BACKSLASH) }; };\n"
            + "window.clipboardData = { setData: function (kind, what) { copied.push(what); return kind === 'Text'; } };\n"
            + "startIt = function (what) { windows.push(String(what).split(BACKSLASH).pop()); return ''; };\n"
            + "startTheCommand = function (line) { commands.push(line); return null; };\n"
            + "startAJob = function (command) { jobs.push(command); return { flag: 'none' }; };\n"
            + "jobIsDone = function () { return false; };\n"
            + "aGameIsRunningFrom = function () { return false; };\n"
            + "installerIsRunning = function () { return running; };\n"
            + "whatAQuietInstallerIsDoing = function () { return { workers: 0, read: 0 }; };\n"
            + "whatGogHasRegistered = function () { return {}; };\n"
            + test + "WScript.Echo(out.join('\\n'));\n");

        return [.. went.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0)];
    }
}
