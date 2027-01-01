using System.Text.Json;

using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.Staging;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// A folder holding another shop's installer: when it is asked whether the
/// program installs the game, what the answer makes of the folder, and that a
/// saved project still knows.
/// </summary>
/// <remarks>
/// One setup program in a folder was taken for the game. The disc copied it
/// to the PC, called it installed, and Play ran the installer.
/// </remarks>
public sealed class AnotherShopsInstallerSaidToBeOne : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dw-other-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private sealed class Facts(params string[] saySo) : IFileFacts
    {
        public string? ProductNameOf(string path) => null;

        public bool SaysItInstalls(string path) => saySo.Contains(APath.GetFileName(path));
    }

    private static GameFolder AFolder(params (string Name, long Bytes)[] files)
    {
        ListedFile[] listed = [.. files.Select(file => new ListedFile(file.Name, file.Bytes))];

        return new GameFolder(
            @"C:\g\Lantern Road", GameKind.FilesWithLauncher, "Lantern Road", "Lantern Road", null, listed,
            [.. listed.Where(file => file.Extension == ".exe")], null);
    }

    // ------------------------------------------------------- what looks like one

    [Theory]
    [InlineData("setup.exe", true)]
    [InlineData("Setup_Lantern_Road.exe", true)]
    [InlineData("lantern-road-install.exe", true)]
    [InlineData("LanternRoadSetup.exe", true)]
    [InlineData("LanternRoad_Installer_1.2.exe", true)]
    [InlineData("LanternRoadInstaller.exe", true)]
    [InlineData("Lantern Road.exe", false)]
    [InlineData("setupapi.exe", false)]
    [InlineData("reinstalled.exe", false)]
    public void An_installer_is_suspected_by_its_name(string name, bool suspected)
    {
        Assert.Equal(suspected, AnInstallerFromAnotherShop.IsCalledOne(name));
    }

    [Theory]
    [InlineData("Lantern Road Setup", true)]
    [InlineData("This installation was built with Inno Setup.", true)]
    [InlineData("InstallShield (R)", true)]
    [InlineData("Lantern Road", false)]
    [InlineData("Uninstalled Dreams", false)]
    [InlineData(null, false)]
    public void Or_by_what_it_says_about_itself(string? says, bool suspected)
    {
        Assert.Equal(suspected, AnInstallerFromAnotherShop.IsSaidToInstall([null, says]));
    }

    [Fact]
    public void A_file_that_is_not_there_says_nothing_about_itself()
    {
        Assert.False(new FileVersionFacts().SaysItInstalls(Path.Combine(_root, "gone.exe")));
        Assert.Null(new FileVersionFacts().ProductNameOf(Path.Combine(_root, "gone.exe")));
    }

    // ------------------------------------------------------------- the question

    [Fact]
    public void Said_to_install_the_game_the_whole_folder_goes_on_with_its_installer_and_nothing_to_play()
    {
        GameFolder game = AFolder(("setup.exe", 10), (@"data\one.cab", 900));

        GameFolder said = AboutAnInstaller.Asked(game, new Facts(), question => true);

        Assert.Equal(GameKind.AnotherInstaller, said.Kind);
        Assert.Equal("setup.exe", said.Installer?.Name);
        Assert.Empty(said.LauncherCandidates);
        Assert.Equal(game.Files, said.Files);
    }

    [Fact]
    public void Said_to_be_the_game_it_stays_what_it_was()
    {
        GameFolder game = AFolder(("setup.exe", 10), (@"data\one.cab", 900));

        Assert.Same(game, AboutAnInstaller.Asked(game, new Facts(), question => false));
    }

    [Fact]
    public void The_likely_answer_comes_first_and_is_what_closing_the_question_means()
    {
        List<AQuestion> asked = [];

        bool TheLikelyOne(AQuestion question)
        {
            asked.Add(question);

            return question.IfClosed == AnAnswer.TheLikelyOne;
        }

        // Called like one, saying it is one, and neither but all there is.
        GameFolder byName = AboutAnInstaller.Asked(AFolder(("setup.exe", 10), ("data.cab", 900)), new Facts(), TheLikelyOne);
        GameFolder byItsWord = AboutAnInstaller.Asked(AFolder(("road.exe", 10), ("data.cab", 900)), new Facts("road.exe"), TheLikelyOne);
        GameFolder alone = AboutAnInstaller.Asked(AFolder(("road.exe", 900), ("read me.txt", 10)), new Facts(), TheLikelyOne);

        Assert.Equal(["It installs the game", "It installs the game", "It is the game"], asked.Select(each => each.Words(AnAnswer.TheLikelyOne)));
        Assert.Equal(["It is the game", "It is the game", "It installs the game"], asked.Select(each => each.Words(AnAnswer.TheOtherWay)));
        Assert.Equal([GameKind.AnotherInstaller, GameKind.AnotherInstaller, GameKind.FilesWithLauncher], new[] { byName.Kind, byItsWord.Kind, alone.Kind });

        // And the other answer to the last of them is the installer.
        Assert.Equal(GameKind.AnotherInstaller, AboutAnInstaller.Asked(AFolder(("road.exe", 900)), new Facts(), question => false).Kind);
    }

    [Fact]
    public void Nothing_is_asked_about_a_game_among_its_files_or_with_nothing_picked_or_already_installed_by_something()
    {
        static bool Never(AQuestion question) => throw new InvalidOperationException("Asked: " + question.Headline);

        GameFolder amongItsFiles = AFolder(("road.exe", 10), ("data.pak", 900));
        GameFolder notPicked = AFolder(("setup.exe", 10), ("road.exe", 900));
        GameFolder installed = AFolder(("setup.exe", 10)).InstalledBy(new ListedFile("setup.exe", 10));

        Assert.Same(amongItsFiles, AboutAnInstaller.Asked(amongItsFiles, new Facts(), Never));
        Assert.Same(notPicked, AboutAnInstaller.Asked(notPicked, new Facts(), Never));
        Assert.Same(installed, AboutAnInstaller.Asked(installed, new Facts(), Never));

        // And with nobody to ask it stays a folder of files.
        GameFolder one = AFolder(("setup.exe", 10));
        Assert.Same(one, AboutAnInstaller.Asked(one, new Facts(), null));
    }

    [Fact]
    public void Adding_the_folder_asks_it_of_the_one_picked_out_of_several()
    {
        string folder = OnDisk(("setup.exe", 10), ("editor.exe", 20), ("data.cab", 900));
        List<string> asked = [];

        TakingFoldersOn.TheQuestions questions = TakingFoldersOn.TheQuestions.NobodyIsAsked with
        {
            WhicheverStartsIt = game => game with { LauncherCandidates = [game.LauncherCandidates.Single(each => each.Name == "setup.exe")] },
            Which = question =>
            {
                asked.Add(question.Headline);
                return true;
            },
        };

        TakingFoldersOn.WhatToDo step = Assert.Single(
            new TakingFoldersOn(new WindowsFileSystem(), GameFolderReader.InTheUsualOrder(new Facts())).From([folder], questions));

        Assert.Equal(["Does setup.exe install the game?"], asked);
        Assert.Equal(GameKind.AnotherInstaller, Assert.IsType<TakingFoldersOn.WhatToDo.PutItOn>(step).Game.Kind);
    }

    [Fact]
    public void The_window_hands_over_its_own_way_of_asking()
    {
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml.cs"));

        Assert.Matches(@"WhicheverStartsIt,\s+Ask\);", code);
    }

    // ------------------------------------------------------------ in a project

    [Fact]
    public void A_project_opened_again_still_knows_which_file_installs_it()
    {
        string folder = OnDisk(("setup.exe", 10), ("data.cab", 900));
        GameFolder game = AsItCameBack(folder, Path.Combine(folder, "setup.exe"));

        Assert.Equal(GameKind.AnotherInstaller, game.Kind);
        Assert.Equal("setup.exe", game.Installer?.Name);
        Assert.Equal(2, game.Files.Count);

        // Gone from the folder, or never named: a folder of files.
        Assert.Equal(GameKind.FilesWithLauncher, AsItCameBack(folder, Path.Combine(folder, "other.exe")).Kind);
        Assert.Equal(GameKind.FilesWithLauncher, AsItCameBack(folder, null).Kind);
    }

    [Fact]
    public void And_the_project_file_says_it()
    {
        string folder = OnDisk(("setup.exe", 10), ("data.cab", 900));
        Reopened back = Opened(folder, Path.Combine(folder, "setup.exe"));

        string written = TheProjectAsJson.Of(back.Project, "2.4.0", "DVD5", @"C:\out", DateTimeOffset.UnixEpoch);
        OpenedProject again = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(written)).Value;

        ProjectEntry entry = Assert.Single(again.Entries);
        Assert.False(entry.WasAGogDownload);
        Assert.Equal(Path.Combine(folder, "setup.exe"), entry.Installer);
    }

    private static GameFolder AsItCameBack(string folder, string? installer) =>
        Assert.Single(Opened(folder, installer).Project.Games);

    private static Reopened Opened(string folder, string? installer)
    {
        string json = $$"""
            { "Label": "ROAD", "Games": [ { "Folder": {{JsonSerializer.Serialize(folder)}}, "Source": "Files", "Setup": {{JsonSerializer.Serialize(installer)}} } ] }
            """;

        return ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value,
            GameFolderReader.InTheUsualOrder(new Facts()),
            new WindowsFileSystem(),
            path => new FileInfo(path).Length);
    }

    private string OnDisk(params (string Name, int Bytes)[] files)
    {
        string folder = Path.Combine(_root, "Lantern Road");
        Directory.CreateDirectory(folder);

        foreach ((string name, int bytes) in files)
        {
            File.WriteAllBytes(Path.Combine(folder, name), new byte[bytes]);
        }

        return folder;
    }
}
