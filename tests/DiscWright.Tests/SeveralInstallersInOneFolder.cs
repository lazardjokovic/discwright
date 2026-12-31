using DiscWright.Core;
using DiscWright.Core.Recognisers;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

using Step = DiscWright.ViewModels.TakingFoldersOn.WhatToDo;

namespace DiscWright.Tests;

/// <summary>
/// One folder with several installers of a game in it, the way GOG saves
/// them: each made into a version of its own under one button, as ShaMana999
/// asked on 30 December 2026, and still that after a save, a Remove, an Undo
/// and the folder being moved.
/// </summary>
public sealed class SeveralInstallersInOneFolder : IDisposable
{
    private const string Both = "setup_harbour_tales_1.4_(64bit)_(60000).exe";
    private const string Old = "setup_harbour_tales_1.4_(32bit)_(60000).exe";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwseveral_" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        foreach (string each in (string[])[_folder, _folder + " moved"])
        {
            if (Directory.Exists(each))
            {
                Directory.Delete(each, recursive: true);
            }
        }
    }

    // -------------------------------------------------- what the dialog says

    [Fact]
    public void Another_build_of_the_same_game_is_offered_as_a_version_and_a_DLC_is_not()
    {
        FolderListing folder = Listing(Both, Old, "setup_harbour_tales_-_the_isles_1.4_(64bit)_(60000).exe", "patch_harbour_tales_1.3_to_1.4_(59999).exe", "manual.pdf");
        GameFolder game = Read(folder);
        IReadOnlyList<LeftBehind> left = WhatWasLeftBehind.In(folder, game);

        LeftBehind other = left.Single(each => each.Name == Old);
        Assert.Equal(WhatBecomesOfIt.AVersion, other.Suggested);
        Assert.True(other.WantedAgainst(Both));
        Assert.StartsWith("Another version of the game itself. With it on, the menu has one button", other.ExplainedAgainst(Both), StringComparison.Ordinal);

        Assert.Equal(WhatBecomesOfIt.AddOn, left.Single(each => each.Name.Contains("isles", StringComparison.Ordinal)).Suggested);
        Assert.Equal(["setup_harbour_tales_-_the_isles_1.4_(64bit)_(60000).exe", Old], left.Where(each => each.CanBeAVersion).Select(each => each.Name).Order(StringComparer.Ordinal));

        // An answer kept for later games is never forced on what cannot be one.
        LeftBehind patch = left.Single(each => each.Name.StartsWith("patch_", StringComparison.Ordinal));
        (_, IReadOnlyList<LeftBehind> attached) = WhatWasLeftBehind.Answered(game, [(patch, WhatBecomesOfIt.AVersion)]);
        Assert.False(Assert.Single(attached).AsAVersion);
    }

    [Theory]
    [InlineData(Both, Old, "Harbour Tales (64-bit)", "Harbour Tales (32-bit)")]
    [InlineData("setup_harbour_tales_3.0_(64bit)_(700).exe", "setup_harbour_tales_1.0_(64bit)_(600).exe", "Harbour Tales (version 3.0)", "Harbour Tales (version 1.0)")]
    [InlineData("setup_harbour_tales_3.0_(700).exe", "setup_harbour_tales_3.0_(600).exe", "Harbour Tales (build 700)", "Harbour Tales (build 600)")]
    [InlineData("setup_harbour_tales_1.0_(en)_(700).exe", "setup_harbour_tales_1.0_(cs)_(700).exe", "Harbour Tales (en)", "Harbour Tales (cs)")]
    [InlineData("setup_harbour_tales_1.0_(600).exe", "setup_harbour_tales_remastered_2.0_(700).exe", "Harbour Tales", "Harbour Tales Remastered")]
    public void Each_is_named_by_what_tells_it_from_the_other(string first, string second, string firstIs, string secondIs)
    {
        FolderListing folder = new(@"C:\g\Harbour", [new(first, 9000), new(second, 5000)]);
        GameFolder game = Read(folder);
        Assert.Equal(first, game.Installer!.Name);

        IReadOnlyList<(GameFolder Game, IReadOnlyList<LeftBehind> AddOns)> apart = Apart(folder, game, second);

        Assert.Equal([firstIs, secondIs], apart.Select(each => each.Game.Name));
        Assert.All(apart, each => Assert.Equal("Harbour Tales", each.Game.Under));
        Assert.All(apart, each => Assert.Null(each.Game.Warning));
    }

    [Fact]
    public void Each_takes_its_own_parts_and_the_DLC_built_for_it()
    {
        FolderListing folder = new(@"C:\g\Harbour",
        [
            new("setup_harbour_tales_3.0_(700).exe", 10), new("setup_harbour_tales_3.0_(700)-1.bin", 9000),
            new("setup_harbour_tales_1.0_(600).exe", 10), new("setup_harbour_tales_1.0_(600)-1.bin", 5000), new("setup_harbour_tales_1.0_(600)-3.bin", 10),
            new("setup_harbour_tales_-_isles_3.0_(700).exe", 100), new("setup_harbour_tales_-_isles_1.0_(600).exe", 90),
        ]);
        GameFolder game = Read(folder);
        (GameFolder taken, IReadOnlyList<LeftBehind> attached) = WhatWasLeftBehind.Answered(
            game, WhatWasLeftBehind.In(folder, game).Select(each => (each, each.Suggested)));

        IReadOnlyList<(GameFolder Game, IReadOnlyList<LeftBehind> AddOns)> apart = AVersionOfItsOwn.Apart(taken, attached, null);

        Assert.Equal(["setup_harbour_tales_3.0_(700).exe", "setup_harbour_tales_3.0_(700)-1.bin"], apart[0].Game.Files.Select(file => file.Name));
        Assert.Equal(3, apart[1].Game.Files.Count);
        Assert.Equal("setup_harbour_tales_-_isles_3.0_(700).exe", Assert.Single(apart[0].AddOns).Name);
        Assert.Equal("setup_harbour_tales_-_isles_1.0_(600).exe", Assert.Single(apart[1].AddOns).Name);

        // A download that stopped early is said of the version it is.
        Assert.Null(apart[0].Game.Warning);
        Assert.StartsWith("INCOMPLETE", apart[1].Game.Warning, StringComparison.Ordinal);
    }

    [Fact]
    public void A_folder_answered_without_a_version_goes_on_as_it_always_did()
    {
        FolderListing folder = Listing(Both, Old);
        GameFolder game = Read(folder);

        (GameFolder same, IReadOnlyList<LeftBehind> addOns) = Assert.Single(AVersionOfItsOwn.Apart(game, [], null));

        Assert.Same(game, same);
        Assert.Empty(addOns);
        Assert.False(same.InstallerWasChosen);
        Assert.Null(same.Under);
    }

    // ------------------------------------------------------------ the window

    [Fact]
    public void Both_go_on_as_two_games_under_one_button_and_the_disc_is_named_after_the_game()
    {
        MakeADisc screen = WithBothOn();

        Assert.Equal(["Harbour Tales (64-bit)", "Harbour Tales (32-bit)"], screen.AsAProject().Games.Select(game => game.Name));
        Assert.All(screen.AsAProject().Games, game => Assert.Equal("Harbour Tales", game.Under));
        Assert.All(screen.WhatGoesOnIt, row => Assert.Equal("version", row.WhatItSays));
        Assert.Equal("HARBOUR TALES", screen.Label);
    }

    [Fact]
    public void A_project_saved_with_both_opens_with_both_and_each_on_its_own_installer()
    {
        MakeADisc before = WithBothOn();
        string saved = Saved(before);

        Assert.Contains("\"InstallerChosen\": true", saved, StringComparison.Ordinal);

        Reopened after = Reopen(saved);
        Assert.True(after.WholeAgain);
        Assert.Equal([Both, Old], after.Project.Games.Select(game => game.Installer!.Name));
        Assert.Equal(before.AsAProject().Games.Select(game => (game.Name, game.Under, game.Files.Count)), after.Project.Games.Select(game => (game.Name, game.Under, game.Files.Count)));
        Assert.Equal(saved, Saved(after.Project));

        // One of them gone from the folder is that one gone, and never the
        // other in its place.
        File.Delete(Path.Combine(_folder, Old));
        after = Reopen(saved);

        Assert.Equal(Both, Assert.Single(after.Project.Games).Installer!.Name);
        Assert.Equal(Old, Path.GetFileName(Assert.Single(after.NotFound).Game.Installer));
        Assert.Equal(Path.Combine(_folder, Old), Assert.Single(after.Gone));
    }

    [Fact]
    public void Both_are_found_again_when_their_folder_was_moved()
    {
        string saved = Saved(WithBothOn());
        Directory.Move(_folder, _folder + " moved");
        Reopened after = Reopen(saved);
        Assert.Equal(2, after.NotFound.Count);

        MakeADisc screen = AScreen();
        screen.OpenThis(after);
        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[1], _folder + " moved"));

        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal([Both, Old], screen.AsAProject().Games.Select(game => game.Installer!.Name));
    }

    [Fact]
    public void One_that_is_not_in_the_folder_is_never_taken_for_the_other()
    {
        string saved = Saved(WithBothOn());
        Directory.Move(_folder, _folder + " moved");
        File.Delete(Path.Combine(_folder + " moved", Old));

        MakeADisc screen = AScreen();
        screen.OpenThis(Reopen(saved));
        AGameNotFound old = screen.Reopening.NotFound[1];

        // The other one is in there and comes back; this one is said not to be.
        Refusal refused = screen.Reopening.FindIt(old, _folder + " moved", ask: _ => true)!;
        Assert.Equal("Harbour Tales (32-bit) is not in that folder", refused.Headline);
        Assert.Equal(Both, Assert.Single(screen.AsAProject().Games).Installer!.Name);
        Assert.Same(old, Assert.Single(screen.Reopening.NotFound));

        // And asked again, with nothing else left to find in there.
        refused = screen.Reopening.FindIt(old, _folder + " moved", ask: _ => true)!;
        Assert.Contains(Old + ", is not in ", refused.Because, StringComparison.Ordinal);
        Assert.Same(old, Assert.Single(screen.Reopening.NotFound));
    }

    [Fact]
    public void What_one_of_them_lost_is_kept_for_that_one_and_not_for_both()
    {
        MakeADisc screen = WithBothOn();
        string patch = Path.Combine(_folder, "patch_harbour_tales_1.4_to_1.5_(60001).exe");
        File.WriteAllText(patch, "a patch");
        screen.WhatIsSelected = screen.WhatGoesOnIt[1];
        screen.Attaching.AttachToThePickedGame([patch]);
        Assert.Equal(1, Assert.Single(screen.AsAProject().AddOnsOrNone).BelongsTo);
        string saved = Saved(screen);
        File.Delete(patch);

        Reopened after = Reopen(saved);
        Assert.True(Assert.Single(after.Kept).IsOf(after.Project.Games[1]));
        Assert.False(after.Kept[0].IsOf(after.Project.Games[0]));

        File.WriteAllText(patch, "a patch");
        after = Reopen(Saved(after.Project with { Kept = after.Kept }));
        Assert.Equal(1, Assert.Single(after.Project.AddOnsOrNone).BelongsTo);
    }

    [Theory]
    [InlineData(1, Old)]
    [InlineData(0, Both)]
    public void One_taken_off_comes_back_as_a_version_when_the_folder_is_added_again(int which, string installer)
    {
        MakeADisc screen = WithBothOn();
        FolderListing folder = new Platform.WindowsFileSystem().List(_folder);
        GameFolder fresh = Read(folder);

        // With both on, nothing is missing.
        Assert.True(screen.Adding.WhatIsMissingFrom(fresh, WhatWasLeftBehind.In(folder, fresh))!.NothingIsMissing);

        screen.Adding.TakeOff(screen.WhatGoesOnIt[which]);
        Assert.StartsWith("Undo taking off Harbour Tales (", screen.Undo.WhatUndoDoes, StringComparison.Ordinal);

        TheSameFolderAgain missing = screen.Adding.WhatIsMissingFrom(fresh, WhatWasLeftBehind.In(folder, fresh))!;
        Assert.Equal([installer], missing.WhatIsMissing);

        screen.Adding.PutBack(missing);

        Assert.Equal([Both, Old], screen.AsAProject().Games.Select(game => game.Installer!.Name).OrderDescending(StringComparer.Ordinal));
        Assert.Equal(["Harbour Tales (32-bit)", "Harbour Tales (64-bit)"], screen.AsAProject().Games.Select(game => game.Name).Order(StringComparer.Ordinal));
        Assert.All(screen.AsAProject().Games, game => Assert.Equal("Harbour Tales", game.Under));
        Assert.Empty(screen.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public void One_unticked_the_first_time_can_be_put_back_as_a_version_and_the_first_is_named_apart()
    {
        AFolder();
        FolderListing folder = new Platform.WindowsFileSystem().List(_folder);
        GameFolder fresh = Read(folder);
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Adding.Add(fresh);
        screen.Renaming.BeginRenaming(screen.WhatGoesOnIt[0]);
        screen.Renaming.FinishRenaming(screen.WhatGoesOnIt[0], "Mine");

        screen.Adding.PutBack(screen.Adding.WhatIsMissingFrom(fresh, WhatWasLeftBehind.In(folder, fresh))!);

        // A name somebody typed is kept.
        Assert.Equal(["Mine", "Harbour Tales (32-bit)"], screen.AsAProject().Games.Select(game => game.Name));
        Assert.All(screen.AsAProject().Games, game => Assert.Equal("Harbour Tales", game.Under));
    }

    // --------------------------------------------------------------- helpers

    private void AFolder()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllBytes(Path.Combine(_folder, Both), new byte[3000]);
        File.WriteAllBytes(Path.Combine(_folder, Both.Replace(".exe", "-1.bin", StringComparison.Ordinal)), new byte[900]);
        File.WriteAllBytes(Path.Combine(_folder, Old), new byte[2000]);
    }

    private MakeADisc WithBothOn()
    {
        AFolder();
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        TakingFoldersOn.TheQuestions taken = TakingFoldersOn.TheQuestions.NobodyIsAsked with
        {
            WhatElseIsInThere = (game, left, _) =>
            {
                (GameFolder it, IReadOnlyList<LeftBehind> attached) = WhatWasLeftBehind.Answered(game, left.Select(each => (each, each.Suggested)));
                return (it, attached, null);
            }
        };

        foreach (Step.PutItOn put in new TakingFoldersOn(new Platform.WindowsFileSystem(), Reader).From([_folder], taken).Cast<Step.PutItOn>())
        {
            screen.Adding.Add(put.Game, put.AsAddOns);
        }

        return screen;
    }

    private static MakeADisc AScreen() =>
        TheMainWindowWithoutAWindow.New(disk: new Platform.WindowsFileSystem(), reader: Reader);

    private static GameFolderReader Reader => GameFolderReader.InTheUsualOrder(new NothingToSay());

    private static string Saved(MakeADisc screen) => Saved(screen.AsAProject());

    private static string Saved(DiscProject project) => TheProjectAsJson.Of(project, "2.5.0", "DVD5", string.Empty, DateTimeOffset.UnixEpoch);

    private static Reopened Reopen(string saved) =>
        ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value, Reader, new Platform.WindowsFileSystem(), path => new FileInfo(path).Length);

    private static IReadOnlyList<(GameFolder Game, IReadOnlyList<LeftBehind> AddOns)> Apart(FolderListing folder, GameFolder game, string version)
    {
        LeftBehind row = WhatWasLeftBehind.In(folder, game).Single(each => each.Name == version);
        (GameFolder taken, IReadOnlyList<LeftBehind> attached) = WhatWasLeftBehind.Answered(game, [(row, WhatBecomesOfIt.AVersion)]);

        return AVersionOfItsOwn.Apart(taken, attached, null);
    }

    private static FolderListing Listing(params string[] names) =>
        new(@"C:\g\Harbour", [.. names.Select((name, at) => new ListedFile(name, 9000 - (at * 1000)))]);

    private static GameFolder Read(FolderListing folder) =>
        Assert.IsType<Outcome<GameFolder>.Ok>(new GogDownloadRecogniser(new NothingToSay()).Recognise(folder)).Value;

    private sealed class NothingToSay : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }
}
