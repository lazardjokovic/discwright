using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// The line about what an opened project named and could not bring back,
/// discwright#98.
/// </summary>
/// <remarks>
/// The games that did not come back are the one part of a project that
/// cannot sit on the window as rows, so a line under the list is their only
/// trace. The news used to arrive in a box, and a box is gone at OK while
/// the games are still gone an hour later.
/// </remarks>
public class TheNewsAfterOpening : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "dw-notfound-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void Says_nothing_when_everything_came_back()
    {
        MakeADisc screen = TheScreen();

        screen.OpenThis(Opened());

        Assert.Null(screen.Reopening.WhatDidNotComeBack);
    }

    [Fact]
    public void Counts_and_names_what_is_gone()
    {
        MakeADisc screen = TheScreen();

        screen.OpenThis(Opened(gone: [@"C:\games\one", @"C:\games\two"]));

        Assert.NotNull(screen.Reopening.WhatDidNotComeBack);
        Assert.Contains("2 things", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Contains(@"C:\games\one", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Contains(@"C:\games\two", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
    }

    [Fact]
    public void Speaks_of_one_missing_thing_in_the_singular()
    {
        MakeADisc screen = TheScreen();

        screen.OpenThis(Opened(gone: [@"C:\games\one"]));

        Assert.Contains(
            "1 thing this project points at is not where it left it",
            screen.Reopening.WhatDidNotComeBack,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Caps_the_names_at_five_and_counts_the_rest()
    {
        MakeADisc screen = TheScreen();
        string[] gone = [.. Enumerable.Range(1, 7).Select(at => @"C:\games\" + at)];

        screen.OpenThis(Opened(gone: gone));

        Assert.Contains(@"C:\games\5", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Contains("and 2 more", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.DoesNotContain(@"C:\games\6", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
    }

    [Fact]
    public void Counts_the_folders_that_could_not_be_read()
    {
        MakeADisc screen = TheScreen();

        screen.OpenThis(Opened(trouble:
        [
            Refusals.SomethingNobodyExpected("reading the folder", "its installer is gone"),
            Refusals.SomethingNobodyExpected("reading the folder", "its files are locked")
        ]));

        Assert.Contains(
            "2 folders are still there but could not be read",
            screen.Reopening.WhatDidNotComeBack,
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_window_hears_about_it_when_a_project_opens()
    {
        MakeADisc screen = TheScreen();
        List<string> told = [];
        PropertyChangedEventHandler heard91 = (_, moved) => told.Add(moved.PropertyName!);
        screen.Reopening.PropertyChanged += heard91;

        screen.OpenThis(Opened(gone: [@"C:\games\one"]));

        Assert.Contains(nameof(WhatOpeningFound.WhatDidNotComeBack), told, StringComparer.Ordinal);
    }

    [Fact]
    public void Starting_a_new_disc_takes_the_line_down()
    {
        MakeADisc screen = TheScreen();
        screen.OpenThis(Opened(gone: [@"C:\games\one"]));
        Assert.NotNull(screen.Reopening.WhatDidNotComeBack);

        List<string> told = [];
        PropertyChangedEventHandler heard106 = (_, moved) => told.Add(moved.PropertyName!);
        screen.Reopening.PropertyChanged += heard106;
        screen.StartAgain();

        Assert.Null(screen.Reopening.WhatDidNotComeBack);
        Assert.Contains(nameof(WhatOpeningFound.WhatDidNotComeBack), told, StringComparer.Ordinal);
    }

    [Fact]
    public async Task Stays_through_a_build_because_that_disc_is_short_of_it()
    {
        MakeADisc screen = TheScreen();
        screen.OpenThis(Opened(gone: [@"C:\games\one"]));
        screen.OutputFolder = @"C:\out";

        await screen.Building.MakeIt();

        // A disc built while something is missing is a disc built without
        // it, which is exactly when the line is worth reading again.
        Assert.NotNull(screen.Reopening.WhatDidNotComeBack);
    }

    // ------------------------------------------- the games not found, xniwo 12 Dec

    [Fact]
    public void A_game_not_found_is_a_red_row_and_not_said_again_in_the_amber_line()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();

        screen.OpenThis(AProjectWithAGameThatMoved());

        AGameNotFound missing = Assert.Single(screen.Reopening.NotFound);
        Assert.Equal("Moved Game", missing.Name);
        Assert.Equal(Moved, missing.Folder);
        Assert.True(screen.Reopening.AnyNotFound);
        Assert.Single(screen.Reopening.NotFound[0].AddOns);

        // Its folder and its patch are the row; nothing else is missing.
        Assert.Null(screen.Reopening.WhatDidNotComeBack);
        Assert.Single(screen.WhatGoesOnIt);
    }

    [Fact]
    public void A_save_after_opening_still_names_the_game_not_found_and_brings_it_back_later()
    {
        // The bug inside xniwo's point, proved from the code on 12 December:
        // a save after opening wrote the project without the game that had
        // moved, for good, while the window said the file still named it.
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        screen.OutputFolder = Path.Combine(_root, "out");

        screen.Saving.SaveItForLater();

        string json = TheProjectAsJson.Of(builder.Saved!, "test", "", screen.OutputFolder, DateTimeOffset.UnixEpoch);

        // And the game is put back where it was, and the project opened again.
        AGameFolder(Moved, "setup_moved_game.exe");
        File.WriteAllText(Path.Combine(Moved, "patch_moved_game_1_to_2.exe"), "a patch");
        File.WriteAllText(Path.Combine(Moved, "manual.pdf"), "a manual");

        Reopened later = ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value,
            Reader, Disk, SizeOf);

        Assert.True(later.WholeAgain);
        Assert.Equal(["Still Here", "Moved Game"], later.Project.Games.Select(game => game.Name));
        AddOn patch = Assert.Single(later.Project.AddOnsOrNone);
        Assert.Equal(1, patch.BelongsTo);
    }

    [Fact]
    public async Task The_disc_is_not_made_while_a_game_is_not_found_and_says_which()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        screen.OutputFolder = Path.Combine(_root, "out");

        await screen.Building.MakeIt();

        Assert.Equal(0, builder.Builds);
        Assert.NotNull(screen.Work.ItWentWrong);
        Assert.Contains("Moved Game", screen.Work.ItWentWrong!.Headline, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leave_it_off_answers_the_refusal_lets_the_disc_be_made_and_a_save_no_longer_names_it()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        screen.OutputFolder = Path.Combine(_root, "out");
        await screen.Building.MakeIt();

        screen.Reopening.LeaveItOff(screen.Reopening.NotFound[0]);

        Assert.Empty(screen.Reopening.NotFound);
        Assert.False(screen.Reopening.AnyNotFound);
        Assert.Null(screen.Work.ItWentWrong);

        await screen.Building.MakeIt();
        Assert.Equal(1, builder.Builds);

        screen.Saving.SaveItForLater();
        Assert.Empty(builder.Saved!.NotFound);
    }

    [Fact]
    public void Find_it_reads_the_game_where_it_is_now_with_its_name_manual_and_patch()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());

        // Moved whole, folder and all, to another drive's worth of folders.
        string now = AGameFolder(Path.Combine(_root, "elsewhere", "Moved"), "setup_moved_game.exe");
        File.WriteAllText(Path.Combine(now, "patch_moved_game_1_to_2.exe"), "a patch");
        File.WriteAllText(Path.Combine(now, "manual.pdf"), "a manual");

        Refusal? refused = screen.Reopening.FindIt(screen.Reopening.NotFound[0], now);

        Assert.Null(refused);
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal(2, screen.WhatGoesOnIt.Count);

        GameFolder found = screen.AsAProject().Games[1];
        Assert.Equal("Moved Game", found.Name);
        Assert.Equal(now, found.Path);
        Assert.Equal(Path.Combine(now, "manual.pdf"), Assert.Single(found.OwnOrNone).Path);

        AddOn patch = Assert.Single(screen.AsAProject().AddOnsOrNone);
        Assert.Equal(Path.Combine(now, "patch_moved_game_1_to_2.exe"), patch.Path);
        Assert.Equal(1, patch.BelongsTo);
        Assert.Null(screen.Reopening.WhatDidNotComeBack);
    }

    [Fact]
    public void Find_it_says_what_it_could_not_find_beside_the_game_in_the_amber_line()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());

        // The game, without its manual or its patch.
        string now = AGameFolder(Path.Combine(_root, "elsewhere", "Moved"), "setup_moved_game.exe");

        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], now));

        Assert.Contains(Path.Combine(now, "manual.pdf"), screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Contains(Path.Combine(now, "patch_moved_game_1_to_2.exe"), screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Empty(screen.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public void Find_it_keeps_the_row_when_the_folder_is_not_a_game()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        string empty = Path.Combine(_root, "empty");
        Directory.CreateDirectory(empty);

        Assert.NotNull(screen.Reopening.FindIt(screen.Reopening.NotFound[0], empty));

        Assert.Single(screen.Reopening.NotFound);
        Assert.Single(screen.WhatGoesOnIt);
    }

    [Fact]
    public void Find_it_will_not_take_a_folder_already_on_the_list()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());

        Refusal? refused = screen.Reopening.FindIt(screen.Reopening.NotFound[0], Here);

        Assert.Equal("That folder is on the list already", refused?.Headline);
        Assert.Single(screen.Reopening.NotFound);
        Assert.Single(screen.WhatGoesOnIt);
    }

    [Fact]
    public void Starting_a_new_disc_takes_the_red_rows_down()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());

        screen.StartAgain();

        Assert.Empty(screen.Reopening.NotFound);
        Assert.False(screen.Reopening.AnyNotFound);
        Assert.Empty(screen.AsAProject().NotFound);
    }

    // ------------------------------------------------------------- helpers

    private string Here => Path.Combine(_root, "Still Here");

    private string Moved => Path.Combine(_root, "Moved");

    private static readonly GameFolderReader Reader = GameFolderReader.InTheUsualOrder(new NoFacts());

    private static readonly DiscWright.Platform.WindowsFileSystem Disk = new();

    private static long SizeOf(string path) => File.Exists(path) ? new FileInfo(path).Length : 0;

    /// <summary>
    /// A project naming a game that is here and one whose folder has moved,
    /// which had a typed name, a manual inside it and a patch inside it.
    /// </summary>
    private Reopened AProjectWithAGameThatMoved()
    {
        AGameFolder(Here, "setup_still_here.exe");

        string json = $$"""
            {
              "Label": "TWO GAMES",
              "Games": [
                { "Folder": {{Json(Here)}}, "GameName": "Still Here" },
                { "Folder": {{Json(Moved)}}, "GameName": "Moved Game", "OwnManuals": [{{Json(Path.Combine(Moved, "manual.pdf"))}}] },
                { "Folder": {{Json(Moved)}}, "Kind": "AddOn", "Parent": 1, "Setup": {{Json(Path.Combine(Moved, "patch_moved_game_1_to_2.exe"))}} }
              ]
            }
            """;

        return ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value, Reader, Disk, SizeOf);
    }

    private static string AGameFolder(string folder, string installer)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, installer), "an installer");
        File.WriteAllText(Path.Combine(folder, installer.Replace(".exe", "-1.bin", StringComparison.Ordinal)), "its parts");

        return folder;
    }

    private static string Json(string path) => System.Text.Json.JsonSerializer.Serialize(path);

    private static (MakeADisc Screen, ABuilderThatDoesNothing Builder) TheScreenOnThisDisk()
    {
        ABuilderThatDoesNothing builder = new();

        return (new MakeADisc(new TheMachine(
            new NoEncoding(),
            builder,
            new ImagesThatDoNothing(),
            new NoDrives(),
            new ABurnerThatDoesNothing(),
            new AnEraserThatDoesNothing(),
            Disk,
            new NoHashing(),
            new NothingIsRemembered(),
            new ATrayThatShuts(),
            new NothingIsReleased(),
            new NoPreview(),
            new PicturesThatRead(),
            "2.0.0",
            SizeOf,
            Patience: new AClockThatMovesItself().Patience,
            Reader: Reader)), builder);
    }

    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }

    private static Reopened Opened(
        IReadOnlyList<string>? gone = null, IReadOnlyList<Refusal>? trouble = null) =>
        new(new DiscProject(
                "OPENED",
                [AGame("Still Here")],
                new DiscOptions(Checksums: false, LegacyFileSystems: false, CutFiles: false),
                Artwork: null,
                Extras: null,
                AddOns: []),
            null,
            null,
            gone ?? [],
            trouble ?? []);

    private static GameFolder AGame(string name)
    {
        ListedFile only = new($"setup_{name}.exe", 1000);

        return new GameFolder(
            @"C:\games\somewhere", GameKind.GogInstaller, name, name, only, [only], [], null);
    }

    private static MakeADisc TheScreen() =>
        new(new TheMachine(
            new NoEncoding(),
            new ABuilderThatDoesNothing(),
            new ImagesThatDoNothing(),
            new NoDrives(),
            new ABurnerThatDoesNothing(),
            new AnEraserThatDoesNothing(),
            new ADiskWithNothingOnIt(),
            new NoHashing(),
            new NothingIsRemembered(),
            new ATrayThatShuts(),
            new NothingIsReleased(),
            new NoPreview(),
            new PicturesThatRead(),
            "2.0.0",
            _ => 1000,
            Patience: new AClockThatMovesItself().Patience));

    private sealed class NoEncoding : IAutorunEncoding
    {
        public string AsAutorunWillSeeIt(string text) => text;
    }

    private sealed class ABuilderThatDoesNothing : IBuildDiscs
    {
        internal int Builds { get; private set; }

        internal DiscProject? Saved { get; private set; }

        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct)
        {
            Builds++;
            return Task.FromResult<Outcome<BuiltDiscs>>(new BuiltDiscs([]));
        }

        public void SaveTheRecipe(DiscProject project, Medium medium, string outputFolder) => Saved = project;
    }

    private sealed class NoDrives : IFindRecorders
    {
        public IReadOnlyList<Recorder> All() => [];
    }

    private sealed class ImagesThatDoNothing : IMakeImages
    {
        public Task<Outcome<MadeImage>> Make(
            string stagedFolder, string imagePath, string label, bool wantsLegacyFileSystems,
            int discNumber, int ofDiscs, IProgress<ImageProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<MadeImage>>(new MadeImage(imagePath, 0, null));
    }

    private sealed class ABurnerThatDoesNothing : IBurnDiscs
    {
        public Task<Outcome<BurnedDisc>> Burn(
            string imagePath, Recorder onto, IProgress<BurnProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BurnedDisc>>(Refusals.ThereIsNoDiscWriter());
    }

    private sealed class AnEraserThatDoesNothing : IEraseDiscs
    {
        public Task<Outcome<string>> BlankIt(
            Recorder disc, IProgress<EraseProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<string>>(Refusals.ThereIsNoDiscWriter());
    }

    private sealed class ATrayThatShuts : IWorkTheTray
    {
        public bool ShutIt(Recorder drive) => true;

        public bool CanShutItsOwnTray(Recorder drive) => true;
    }

    private sealed class ADiskWithNothingOnIt : IFileSystem
    {
        public bool FolderExists(string path) => false;

        public FolderListing List(string path) => new(path, []);
    }

    private sealed class NoHashing : IHasher
    {
        public string Sha256(string path, CancellationToken ct) => string.Empty;
    }

    private sealed class NothingIsRemembered : IKeepTheSetsPlace
    {
        public string? WhatItSays(string folder) => null;

        public void Leave(string folder, string text)
        {
        }
    }

    private sealed class NothingIsReleased : IAskWhatIsReleased
    {
        public Task<WhatWasReleased> TheLatest(CancellationToken ct) =>
            Task.FromResult(new WhatWasReleased(null, null, "no asking in a test"));
    }

    private sealed class NoPreview : IShowTheMenu
    {
        public Outcome<IReadOnlyList<string>> Write(
            DiscProject project, Medium medium, Func<string, long> sizeOf, string into) =>
            Refusals.ThereIsNothingToPutOnADisc();
    }

    private sealed class PicturesThatRead : IImages
    {
        public ImageFacts Read(string path) => new(true, 512, 512, null);

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null)
        {
        }
    }
}
