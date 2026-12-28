using System.Diagnostics;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// A game whose download is an <c>.msi</c>: it is the installer without a
/// question, what games bring with them never is, and the menu knows when
/// Windows is done with it.
/// </summary>
/// <remarks>
/// DiscWright looked only for programs, and an <c>.msi</c> is not one. Such a
/// folder was one with nothing to start: its disc copied the package to the
/// PC and said the game was installed.
/// </remarks>
public sealed class AGameThatComesAsAnMsi
{
    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }

    private static GameFolder Read(params string[] files) =>
        Assert.IsType<Outcome<GameFolder>.Ok>(GameFolderReader.InTheUsualOrder(new NoFacts()).Read(
            new FolderListing(@"C:\g\Lantern Road", [.. files.Select((file, at) => new ListedFile(file, 1000 - at))]))).Value;

    [Theory]
    // Alone, and beside what it reads.
    [InlineData("LanternRoad.msi")]
    [InlineData("LanternRoad.MSI; Data1.cab; read me.txt")]
    // Beside what games bring with them, as a program or as a package.
    [InlineData("LanternRoad.msi; vcredist_x64.exe; dxsetup.exe")]
    [InlineData("LanternRoad.msi; PhysX_9.msi; XNAFx40_Redist.msi; vc_runtimeMinimum_x86.msi; DotNetFX.msi")]
    public void Is_installed_by_it_and_nobody_is_asked(string files)
    {
        GameFolder game = Read(files.Split("; "));

        Assert.Equal(GameKind.AnotherInstaller, game.Kind);
        Assert.StartsWith("LanternRoad.", game.Installer?.Name, StringComparison.Ordinal);
        Assert.Empty(game.LauncherCandidates);
        Assert.Equal(files.Split("; ").Length, game.Files.Count);
        Assert.Same(game, AboutAnInstaller.Asked(game, new NoFacts(), question => throw new InvalidOperationException(question.Headline)));
    }

    [Theory]
    // A setup program beside an .msi is what starts it, and a game is a game.
    [InlineData("setup.exe; LanternRoad.msi", "setup.exe")]
    [InlineData(@"bin\road.exe; Redist\XNAFx40_Redist.msi; Tools\editor.msi", @"bin\road.exe")]
    // Only what games bring with them, or one that is deep among the files.
    [InlineData("game.dat; PhysX_9.msi", "")]
    [InlineData(@"game.dat; support\tools.msi", "")]
    public void Is_not_when_something_else_is_the_game_or_starts_it(string files, string candidates)
    {
        GameFolder game = Read(files.Split("; "));

        Assert.Null(game.Installer);
        Assert.Equal(candidates, string.Join("; ", game.LauncherCandidates.Select(file => file.RelativePath)));
    }

    [Fact]
    public void Of_two_the_one_picked_installs_it_and_none_picked_picks_none()
    {
        GameFolder two = Read("LanternRoad-x64.msi", "LanternRoad-x86.msi");

        Assert.Null(two.Installer);
        Assert.Equal(["LanternRoad-x64.msi", "LanternRoad-x86.msi"], two.LauncherCandidates.Select(file => file.Name));
        Assert.Same(two, AboutAnInstaller.Asked(two, new NoFacts(), null));

        GameFolder picked = AboutAnInstaller.Asked(two with { LauncherCandidates = [two.LauncherCandidates[1]] }, new NoFacts(), null);

        Assert.Equal(GameKind.AnotherInstaller, picked.Kind);
        Assert.Equal("LanternRoad-x86.msi", picked.Installer?.Name);
    }

    [Fact]
    public void Beside_a_game_it_is_suggested_as_an_add_on()
    {
        GameFolder game = Read("setup_lantern_road_1.0.exe", "More Roads.msi", "manual.pdf");
        IReadOnlyList<LeftBehind> left = WhatWasLeftBehind.In(
            new FolderListing(game.Path, [new("setup_lantern_road_1.0.exe", 10), new("More Roads.msi", 9), new("manual.pdf", 8)]), game);

        Assert.Equal(
            [("More Roads.msi", LeftBehindKind.LooksLikeAnAddOn), ("manual.pdf", LeftBehindKind.LooksLikeSomethingToKeep)],
            left.Select(each => (each.File.Name, each.Kind)));
    }

    [Theory]
    // Windows' own msiexec runs it: the one told this file's name, and no other.
    [InlineData("Lantern Road.msi", @"'""C:\\Windows\\System32\\msiexec.exe"" /i ""D:\\Lantern Road.msi""'", "true")]
    [InlineData("Lantern Road.msi", @"'""C:\\WINDOWS\\SYSTEM32\\MSIEXEC.EXE"" /I ""D:\\LANTERN ROAD.MSI""'", "true")]
    [InlineData("Lantern Road.msi", @"'""C:\\Windows\\System32\\msiexec.exe"" /i ""D:\\Another.msi""'", "false")]
    // The service it leaves running, which this person may not ask about.
    [InlineData("Lantern Road.msi", @"'C:\\Windows\\system32\\msiexec.exe /V', null", "false")]
    [InlineData("Lantern Road.msi", "", "false")]
    public void The_menu_waits_for_the_one_that_was_told_its_name(string file, string running, string expected)
    {
        string folder = Path.Combine(Path.GetTempPath(), "dwmsi_" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(folder);

        try
        {
            // WMI stood in for, handing over the command lines there are.
            string script = File.ReadAllText(TheMenusFiles.AsBuilt("menu.js"))
                + "\nvar lines = [" + running + "], asked = '', real = Enumerator;\n"
                + "wmiFor = function () { return { ExecQuery: function (query) { asked = query; return lines; } }; };\n"
                + "Enumerator = function (list) { var at = 0; return { atEnd: function () { return at >= list.length; },"
                + " moveNext: function () { at++; }, item: function () { return { CommandLine: list[at] }; } }; };\n"
                + $"WScript.Echo(installerIsRunning('{file}') + ' ' + (asked.indexOf(\"Name = 'msiexec.exe'\") > 0));\n";
            string path = Path.Combine(folder, "ask.js");
            File.WriteAllText(path, script);

            using Process cscript = Process.Start(new ProcessStartInfo("cscript.exe", $"//nologo //E:JScript \"{path}\"")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            })!;

            Assert.Equal(expected + " true", cscript.StandardOutput.ReadToEnd().Trim());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
