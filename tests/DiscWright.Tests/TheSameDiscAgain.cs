using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// A disc saved and opened again holds the files it held: what somebody left
/// off a game stays off, and what was kept beside its installer stays on.
/// </summary>
/// <remarks>
/// Until 2.5.0 the project file named a game's folder and nothing of what was
/// on or off in it, so opening read the folder afresh. A file somebody had
/// unticked came back ticked and went onto the next disc, and a file kept
/// beside the installer was gone from it. Found on 29 December 2026. These
/// go the whole road, through the real folder, the window, the file and the
/// window again.
/// </remarks>
public class TheSameDiscAgain : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "dw-same-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void A_file_unticked_stays_off_the_disc_and_on_the_list()
    {
        string folder = AFolderOfFiles();
        MakeADisc before = WithTheGame(folder);
        Row(before, "german.pak").IsOn = false;
        string[] was = OnTheDisc(before);

        MakeADisc after = SavedAndOpened(before);

        Assert.DoesNotContain(@"voices\german.pak", was);
        Assert.Equal(was, OnTheDisc(after));
        Assert.False(Row(after, "german.pak").IsOn);
        Assert.True(Row(after, "english.pak").IsOn);

        // One click from coming back, as an unticked row is.
        Row(after, "german.pak").IsOn = true;
        Assert.Contains(@"voices\german.pak", OnTheDisc(after));
    }

    [Fact]
    public void Ticked_again_after_opening_it_is_on_the_disc_saved_next()
    {
        MakeADisc before = WithTheGame(AFolderOfFiles());
        Row(before, "german.pak").IsOn = false;
        MakeADisc after = SavedAndOpened(before);
        Row(after, "german.pak").IsOn = true;

        MakeADisc last = SavedAndOpened(after);

        Assert.True(Row(last, "german.pak").IsOn);
        Assert.Contains(@"voices\german.pak", OnTheDisc(last));
    }

    [Fact]
    public void It_is_still_off_after_being_saved_twice()
    {
        MakeADisc before = WithTheGame(AFolderOfFiles());
        Row(before, "german.pak").IsOn = false;

        MakeADisc last = SavedAndOpened(SavedAndOpened(before));

        Assert.DoesNotContain(@"voices\german.pak", OnTheDisc(last));
    }

    [Fact]
    public void A_file_taken_off_the_list_does_not_go_on_the_disc_either()
    {
        MakeADisc before = WithTheGame(AFolderOfFiles());
        before.Adding.TakeOff(Row(before, "german.pak"));
        string[] was = OnTheDisc(before);

        MakeADisc after = SavedAndOpened(before);

        Assert.Equal(was, OnTheDisc(after));
        Assert.False(Row(after, "german.pak").IsOn);
    }

    [Fact]
    public void A_file_put_back_by_adding_the_folder_again_arrives_ticked()
    {
        string folder = AFolderOfFiles();
        MakeADisc before = WithTheGame(folder);
        before.Adding.TakeOff(Row(before, "german.pak"));

        before.Adding.PutBack(Assert.IsType<TheSameFolderAgain>(before.Adding.WhatIsMissingFrom(Read(folder), [])));

        Assert.True(Row(before, "german.pak").IsOn);
        Assert.Contains(@"voices\german.pak", OnTheDisc(SavedAndOpened(before)));
    }

    [Fact]
    public void An_installer_unticked_stays_off_with_its_parts()
    {
        string folder = ADownload("read me.txt");
        MakeADisc before = WithTheGame(folder, beside: "read me.txt");
        Row(before, "setup_a_game_1.0_(1).exe").IsOn = false;
        Assert.Equal(["read me.txt"], OnTheDisc(before));

        MakeADisc after = SavedAndOpened(before);

        Assert.Equal(["read me.txt"], OnTheDisc(after));
        Assert.Null(after.AsAProject().Games[0].Installer);
    }

    [Fact]
    public void A_file_kept_beside_the_installer_is_still_on_the_disc()
    {
        MakeADisc before = WithTheGame(ADownload("read me.txt"), beside: "read me.txt");
        string[] was = OnTheDisc(before);
        Assert.Contains("read me.txt", was);

        MakeADisc after = SavedAndOpened(before);

        Assert.Equal(was, OnTheDisc(after));
        Assert.True(Row(after, "read me.txt").IsOn);
    }

    [Fact]
    public void One_kept_beside_the_installer_that_has_gone_since_is_named_as_gone()
    {
        string folder = ADownload("read me.txt");
        string saved = Saved(WithTheGame(folder, beside: "read me.txt"));
        File.Delete(Path.Combine(folder, "read me.txt"));

        Reopened back = Reopen(saved);

        Assert.Equal([Path.Combine(folder, "read me.txt")], back.Gone);
        Assert.DoesNotContain(back.Project.Games[0].Files, file => file.RelativePath == "read me.txt");

        // Saved while it was away, and there again the next time.
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.OpenThis(back);
        saved = Saved(window);
        File.WriteAllBytes(Path.Combine(folder, "read me.txt"), new byte[40]);

        Assert.Contains("read me.txt", OnTheDisc(Opened(saved)));
    }

    [Fact]
    public void Found_again_from_the_window_what_was_left_off_is_not_put_on()
    {
        string folder = AFolderOfFiles();
        MakeADisc before = WithTheGame(folder);
        Row(before, "german.pak").IsOn = false;
        string saved = Saved(before);
        string now = Path.Combine(_root, "now", "Gothic");
        Directory.CreateDirectory(Path.GetDirectoryName(now)!);
        Directory.Move(folder, now);

        MakeADisc window = TheMainWindowWithoutAWindow.New(disk: new Platform.WindowsFileSystem(), reader: Reader);
        window.OpenThis(Reopen(saved));
        Assert.Empty(window.WhatGoesOnIt);

        Assert.Null(window.Reopening.FindIt(Assert.Single(window.Reopening.NotFound), now));

        Assert.False(Row(window, "german.pak").IsOn);
        Assert.DoesNotContain(@"voices\german.pak", OnTheDisc(window));
        Assert.Contains(@"voices\english.pak", OnTheDisc(window));
    }

    [Fact]
    public void A_game_that_goes_while_it_is_on_the_list_keeps_both()
    {
        string folder = ADownload("read me.txt");
        MakeADisc before = WithTheGame(folder, beside: "read me.txt");
        Row(before, "setup_a_game_1.0_(1).exe").IsOn = false;

        AGameNotFound gone = AGameNotFound.Of(
            before.AsAProject().Games[0], [], [new KeptThoughGone(folder, Beside: "map.png")]);

        Assert.Equal(["read me.txt", "map.png"], gone.Game.BesideOrNone);
        Assert.Contains("setup_a_game_1.0_(1).exe", gone.Game.LeftOffOrNone);
    }

    [Fact]
    public void A_game_whose_folder_is_away_keeps_what_was_left_off_until_it_is_found()
    {
        string folder = AFolderOfFiles();
        MakeADisc before = WithTheGame(folder);
        Row(before, "german.pak").IsOn = false;
        string saved = Saved(before);
        string moved = folder + " moved";
        Directory.Move(folder, moved);

        // Opened without it, saved like that, and opened again.
        Reopened without = Reopen(saved);
        AGameNotFound missing = Assert.Single(Reopen(Written(without.Project with { NotFound = without.NotFound })).NotFound);

        AGameFoundAgain found = Assert.IsType<Outcome<AGameFoundAgain>.Ok>(
            ReopenAProject.FoundAgain(missing, moved, Reader, new Platform.WindowsFileSystem(), HowBig)).Value;

        Assert.Equal([@"voices\german.pak"], found.Game.LeftOff);
    }

    [Fact]
    public void A_game_with_everything_on_writes_the_file_it_always_did()
    {
        string plain = Saved(WithTheGame(AFolderOfFiles()));

        Assert.DoesNotContain("LeftOff", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("Beside", plain, StringComparison.Ordinal);
    }

    [Fact]
    public void Names_that_are_in_no_folder_any_more_change_nothing()
    {
        MakeADisc before = WithTheGame(AFolderOfFiles());
        Row(before, "german.pak").IsOn = false;
        string saved = Saved(before).Replace("german.pak", "nobody.pak", StringComparison.Ordinal);

        MakeADisc after = Opened(saved);

        Assert.Equal(OnTheDisc(WithTheGame(Path.Combine(_root, "Gothic"))), OnTheDisc(after));
    }

    [Fact]
    public void The_program_chosen_out_of_several_still_starts_it()
    {
        string folder = AFolderWithTwoPrograms();
        GameFolder read = Read(folder);
        Assert.Equal(2, read.LauncherCandidates.Count);
        MakeADisc before = TheMainWindowWithoutAWindow.New();
        before.Adding.Add(read with { LauncherCandidates = [read.LauncherCandidates[1]] });
        string? was = before.AsAProject().Games[0].WhatStartsIt;
        Assert.NotNull(was);

        MakeADisc after = SavedAndOpened(before);

        Assert.Equal(was, after.AsAProject().Games[0].WhatStartsIt);
    }

    [Fact]
    public void Versions_under_one_button_are_still_under_it()
    {
        string folder = AFolderWithTwoPrograms();
        MakeADisc before = TheMainWindowWithoutAWindow.New();
        before.Adding.Add(Read(folder));

        // Nothing of it in the file of a disc that has none.
        Assert.DoesNotContain("\"Under\"", Saved(before), StringComparison.Ordinal);

        before = TheMainWindowWithoutAWindow.New();
        before.Adding.Add(Read(folder) with { Under = "Harbour Tales" });

        Assert.Equal("Harbour Tales", SavedAndOpened(before).AsAProject().Games[0].Under);

        // And one whose folder is away keeps it for when it is found.
        string saved = Saved(before);
        Directory.Move(folder, folder + " moved");
        Reopened without = Reopen(saved);

        Assert.Equal("Harbour Tales", without.NotFound[0].Game.Under);
        Assert.Contains("Harbour Tales", Written(without.Project with { NotFound = without.NotFound }), StringComparison.Ordinal);
        Assert.Equal("Harbour Tales", AGameNotFound.Of(Opened(saved).AsAProject().Games is [var game, ..] ? game : before.AsAProject().Games[0], [], []).Game.Under);
    }

    [Fact]
    public void Nobody_said_which_and_one_that_has_gone_are_still_a_question()
    {
        string folder = AFolderWithTwoPrograms();
        MakeADisc asked = TheMainWindowWithoutAWindow.New();
        asked.Adding.Add(Read(folder));
        string saved = Saved(asked);

        Assert.DoesNotContain("StartedBy", saved, StringComparison.Ordinal);
        Assert.Null(Opened(saved).AsAProject().Games[0].WhatStartsIt);

        GameFolder read = Read(folder);
        MakeADisc chosen = TheMainWindowWithoutAWindow.New();
        chosen.Adding.Add(read with { LauncherCandidates = [read.LauncherCandidates[1]] });
        saved = Saved(chosen);
        File.Move(Path.Combine(folder, read.LauncherCandidates[1].RelativePath), Path.Combine(folder, "called_something_else.exe"));

        Assert.Null(Opened(saved).AsAProject().Games[0].WhatStartsIt);
    }

    [Fact]
    public void A_game_that_is_away_keeps_the_program_that_starts_it()
    {
        string folder = AFolderWithTwoPrograms();
        GameFolder read = Read(folder);
        GameFolder game = read with { LauncherCandidates = [read.LauncherCandidates[1]] };

        Assert.Equal(game.WhatStartsIt, AGameNotFound.Of(game, [], []).Game.StartedBy);

        MakeADisc before = TheMainWindowWithoutAWindow.New();
        before.Adding.Add(game);
        string saved = Saved(before);
        Directory.Move(folder, folder + " moved");
        Reopened without = Reopen(saved);

        Assert.Contains("StartedBy", Written(without.Project with { NotFound = without.NotFound }), StringComparison.Ordinal);
    }

    // ---------------------------------------------------------- helpers

    private static GameFolderReader Reader => GameFolderReader.InTheUsualOrder(new NoFacts());

    private static long HowBig(string path) => File.Exists(path) ? new FileInfo(path).Length : 0;

    private static GameFolder Read(string folder) =>
        Assert.IsType<Outcome<GameFolder>.Ok>(Reader.Read(new Platform.WindowsFileSystem().List(folder))).Value;

    private static MakeADisc WithTheGame(string folder, string? beside = null)
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        GameFolder game = Read(folder);

        if (beside is not null)
        {
            game = WhatWasLeftBehind.Taking(
                game, [new LeftBehind(new ListedFile(beside, HowBig(Path.Combine(folder, beside))), LeftBehindKind.LooksLikeSomethingToKeep)]);
        }

        window.Adding.Add(game);
        return window;
    }

    private static string Saved(MakeADisc window) => Written(window.AsAProject());

    private static string Written(DiscProject project) =>
        TheProjectAsJson.Of(project, "2.5.0", "DVD5", string.Empty, DateTimeOffset.UnixEpoch);

    private static Reopened Reopen(string saved) => ReopenAProject.From(
        Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value, Reader, new Platform.WindowsFileSystem(), HowBig);

    private static MakeADisc Opened(string saved)
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.OpenThis(Reopen(saved));
        return window;
    }

    private static MakeADisc SavedAndOpened(MakeADisc window) => Opened(Saved(window));

    private static string[] OnTheDisc(MakeADisc window) =>
        [.. window.AsAProject().Games[0].Files.Select(file => file.RelativePath).Order(StringComparer.Ordinal)];

    private static AThingOnTheDisc Row(MakeADisc window, string name) =>
        Assert.Single(window.WhatGoesOnIt[0].EveryRow(), row => row.Name == name);

    private string AFolderOfFiles()
    {
        string folder = Path.Combine(_root, "Gothic");
        Write(folder, "gothic.exe", 900);
        Write(folder, @"voices\english.pak", 300);
        Write(folder, @"voices\german.pak", 300);
        return folder;
    }

    private string AFolderWithTwoPrograms()
    {
        string folder = Path.Combine(_root, "Arcanum");
        Write(folder, "arcanum.exe", 900);
        Write(folder, "editor.exe", 700);
        Write(folder, @"data\world.dat", 3000);
        return folder;
    }

    private string ADownload(string beside)
    {
        string folder = Path.Combine(_root, "A Game");
        Write(folder, "setup_a_game_1.0_(1).exe", 900);
        Write(folder, "setup_a_game_1.0_(1)-1.bin", 5000);
        Write(folder, beside, 40);
        return folder;
    }

    private static void Write(string folder, string name, int bytes)
    {
        string path = Path.Combine(folder, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, new byte[bytes]);
    }

    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }
}
