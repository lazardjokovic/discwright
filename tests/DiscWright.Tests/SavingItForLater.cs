using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// Saving the recipe without building anything.
/// </summary>
/// <remarks>
/// Asked for in discwright#98: keeping a project to come back to used to
/// mean building the whole thing first, minutes of discs for a file of
/// recipe. The recipe is the same <c>discproject.json</c> a build leaves at
/// the top of the output folder, written the same way to the same place, so
/// a saved project and a built one are opened identically.
/// </remarks>
public class SavingItForLater
{
    [Fact]
    public void Writes_the_recipe_through_the_builder_exactly_as_the_window_stands()
    {
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);

        screen.Adding.Add(AGame("Hollow Knight"));
        screen.Label = "HOLLOW KNIGHT";
        screen.Medium = Media.Dvd5;
        screen.OutputFolder = @"C:\out\hollow";

        screen.Saving.SaveItForLater();

        Assert.NotNull(builder.Saved);
        (DiscProject project, Medium medium, string folder) = builder.Saved.Value;
        Assert.Equal("HOLLOW KNIGHT", project.Label);
        Assert.Single(project.Games);
        Assert.Equal(Media.Dvd5.Key, medium.Key);
        Assert.Equal(@"C:\out\hollow", folder);
    }

    [Fact]
    public void Has_nothing_to_save_on_an_empty_window()
    {
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);
        screen.OutputFolder = @"C:\out";

        Assert.False(screen.Saving.CanSaveItForLater);

        // Pressed anyway, the way a test can and a person cannot, it still
        // declines: the guard is the method's own, not only the button's.
        screen.Saving.SaveItForLater();

        Assert.Null(builder.Saved);
        Assert.Null(screen.Saving.HowTheSaveWent);
    }

    [Fact]
    public void Has_nowhere_to_save_without_a_folder()
    {
        // The recipe lands where the discs would, so with nowhere named
        // there is nowhere to save. A refusal after the press would be the
        // window's only button that complains instead of greying.
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);

        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = "   ";

        Assert.False(screen.Saving.CanSaveItForLater);

        screen.Saving.SaveItForLater();

        Assert.Null(builder.Saved);
    }

    [Fact]
    public void Says_where_it_went_and_announces_everything_that_moved()
    {
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);
        List<string> changed = [];

        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";
        PropertyChangedEventHandler heard86 = (_, moved) => changed.Add(moved.PropertyName!);
        screen.PropertyChanged += heard86;
        screen.Work.PropertyChanged += heard86;
        screen.Saving.PropertyChanged += heard86;

        screen.Saving.SaveItForLater();

        Assert.NotNull(screen.Saving.HowTheSaveWent);
        Assert.Contains(@"C:\out\hollow", screen.Saving.HowTheSaveWent, StringComparison.Ordinal);
        Assert.Contains(nameof(SavingForLater.HowTheSaveWent), changed, StringComparer.Ordinal);
    }

    [Fact]
    public async Task The_saved_line_goes_when_the_disc_is_built()
    {
        // Found by a planted fault on 10 December 2026, when building moved
        // into its own area: only clearing the window was tested, and a build
        // writes the same file again, so the sentence about the old save
        // stayed under a build that had replaced it.
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);

        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";
        screen.Saving.SaveItForLater();
        Assert.NotNull(screen.Saving.HowTheSaveWent);
        Assert.True(screen.CanMakeIt);

        await screen.Building.MakeIt();

        Assert.Null(screen.Saving.HowTheSaveWent);
    }

    [Fact]
    public void The_saved_line_goes_when_the_window_is_cleared()
    {
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);

        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";
        screen.Saving.SaveItForLater();
        Assert.NotNull(screen.Saving.HowTheSaveWent);

        screen.StartAgain();

        // The sentence was about a project that is no longer on the window.
        Assert.Null(screen.Saving.HowTheSaveWent);
    }

    [Fact]
    public void The_saved_line_goes_when_another_project_is_opened()
    {
        // Found by a planted fault on 10 December 2026, when saving moved
        // into its own area: clearing the window and building were tested,
        // opening was not, and the line went on saying where a project had
        // been saved under a different one that had just been opened.
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);

        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";
        screen.Saving.SaveItForLater();
        Assert.NotNull(screen.Saving.HowTheSaveWent);

        List<string> changed = [];
        screen.Saving.PropertyChanged += (_, moved) => changed.Add(moved.PropertyName!);

        screen.OpenThis(new Reopened(
            new DiscProject(
                "OPENED",
                [AGame("Celeste")],
                new DiscOptions(Checksums: false, LegacyFileSystems: false, CutFiles: false)),
            null,
            null,
            [],
            []));

        Assert.Null(screen.Saving.HowTheSaveWent);
        Assert.Contains(nameof(SavingForLater.HowTheSaveWent), changed, StringComparer.Ordinal);
    }

    [Fact]
    public async Task Saves_nothing_while_a_disc_is_being_made()
    {
        // Found by a planted fault on 10 December 2026, when saving moved
        // into its own area: the press could be left working during a build
        // and no test noticed. The build writes this same file at its end,
        // so a save in the middle would race it for the same file.
        ABuilderThatWaitsAndKeeps builder = new();
        MakeADisc screen = TheScreen(builder);

        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";
        Assert.True(screen.Saving.CanSaveItForLater);

        Task making = screen.Building.MakeIt();
        await builder.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(screen.Work.IsWorking);

        Assert.False(screen.Saving.CanSaveItForLater);
        screen.Saving.SaveItForLater();
        Assert.Null(builder.Saved);
        Assert.Null(screen.Saving.HowTheSaveWent);

        builder.LetItFinish();
        await making;

        // And it comes back when the build is over, so the refusal was the
        // build's doing.
        Assert.True(screen.Saving.CanSaveItForLater);
    }

    [Fact]
    public void The_window_hands_the_press_to_saving_and_shows_its_line()
    {
        // Found by planted faults on 10 December 2026, when saving moved
        // into its own area: the press could do nothing and the line could
        // read a property the screen no longer has, which WPF shows as an
        // empty line rather than an error, with every test passing.
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "MainWindow.xaml.cs"));
        string markup = File.ReadAllText(Repository.File("src", "DiscWright.App", "MainWindow.xaml"));

        Assert.Contains(
            "private void SaveItForLater(object sender, RoutedEventArgs e) => _screen.Saving.SaveItForLater();",
            code,
            StringComparison.Ordinal);
        Assert.Contains("Text=\"{Binding Saving.HowTheSaveWent}\"", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void The_real_builder_writes_the_same_file_a_build_leaves_behind()
    {
        RecordingWriter writer = new();
        DiscBuilder builder = new(
            new ADiskWithNothingOnIt(), writer, new PicturesThatRead(), new NoHashing(),
            "2.0.0-test", () => new DateTimeOffset(2026, 11, 7, 12, 0, 0, TimeSpan.Zero));

        builder.SaveTheRecipe(
            new DiscProject("HOLLOW KNIGHT", [AGame("Hollow Knight")], new DiscOptions()),
            Media.Dvd5,
            @"C:\out\hollow");

        // The folder first, because a build has made it long before the
        // recipe is written and a save is the one path where nothing has.
        Assert.Contains(@"C:\out\hollow", writer.Folders);

        RecordingWriter.Written recipe = Assert.Single(writer.Texts);
        Assert.Equal(System.IO.Path.Combine(@"C:\out\hollow", TheProjectAsJson.FileName), recipe.Path);
        Assert.Contains("HOLLOW KNIGHT", recipe.Text, StringComparison.Ordinal);
        Assert.Contains("2.0.0-test", recipe.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_is_saved_into_a_nameless_folder()
    {
        // The screen never offers this, and the builder still refuses to
        // write a recipe into the root of nowhere, because a guard that only
        // exists on one side of an interface is a guard half the callers do
        // not have.
        RecordingWriter writer = new();
        DiscBuilder builder = new(
            new ADiskWithNothingOnIt(), writer, new PicturesThatRead(), new NoHashing(), "x");

        builder.SaveTheRecipe(
            new DiscProject("A", [AGame("A Game")], new DiscOptions()), Media.Cd, string.Empty);

        Assert.Empty(writer.Folders);
        Assert.Empty(writer.Texts);
    }

    // ------------------------------------------------------------- helpers

    private static GameFolder AGame(string name)
    {
        ListedFile only = new($"setup_{name}.exe", 1000);

        return new GameFolder(@"C:\games\" + name, GameKind.GogInstaller, name, name, only, [only], [], null);
    }

    [Fact]
    public void What_was_arranged_in_the_preview_is_part_of_the_recipe()
    {
        // The prototype of December 2026: the page a menu is arranged in
        // saves a file, and the window hands that file's text to the screen.
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);

        screen.Adding.Add(AGame("Hollow Knight"));
        screen.Label = "HOLLOW KNIGHT";
        screen.OutputFolder = @"C:\out\hollow";

        Assert.False(screen.IsArranged);

        screen.TakeTheDesign("{ \"format\": 1, \"panel\": { \"left\": 262, \"top\": 10, \"width\": 240, \"height\": 370, \"colour\": \"#102030\", \"opacity\": 40 } }");
        screen.Saving.SaveItForLater();

        Assert.True(screen.IsArranged);
        Assert.NotNull(builder.Saved);
        Assert.Equal(new DesignPanel(262, 10, 240, 370, "#102030", 40), builder.Saved.Value.Item1.Options.Design!.Panel);

        // Start again in that page saves a design of nothing, which takes
        // the design off rather than keeping an empty one.
        screen.TakeTheDesign("{ \"format\": 1 }");

        Assert.False(screen.IsArranged);
        Assert.Null(screen.Options.Design);
    }

    [Fact]
    public void Start_a_new_disc_takes_what_was_arranged_off()
    {
        // 7 December 2026: a disc arranged, Start a new disc, and the next
        // disc was built wearing the last one's border, because the design
        // sits with the look's ticks, which Start a new disc keeps.
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);

        screen.Adding.Add(AGame("Hollow Knight"));
        screen.TakeTheDesign("{ \"format\": 1, \"panel\": { \"left\": 262, \"top\": 10, \"width\": 240, \"height\": 370, \"colour\": \"#102030\", \"opacity\": 40 } }");
        screen.Look.MenuWithoutAFrame = true;
        Assert.True(screen.IsArranged);

        List<string?> told = [];
        PropertyChangedEventHandler heard206 = (_, what) => told.Add(what.PropertyName);
        screen.PropertyChanged += heard206;
        screen.Work.PropertyChanged += heard206;
        screen.Saving.PropertyChanged += heard206;

        screen.StartAgain();

        Assert.False(screen.IsArranged);
        Assert.Null(screen.AsAProject().Options.Design);
        Assert.Contains(nameof(MakeADisc.IsArranged), told);

        // The ticks of the look stay, as they did in 2.0.7.
        Assert.True(screen.Look.MenuWithoutAFrame);
    }

    [Fact]
    public void An_arrangement_alone_is_something_to_start_again_from()
    {
        // With the games and the name taken off by hand the arrangement is
        // still there, and nothing else takes it off: the button has to be
        // lit for it.
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);

        Assert.False(screen.CanStartAgain);

        List<string?> told = [];
        PropertyChangedEventHandler heard230 = (_, what) => told.Add(what.PropertyName);
        screen.PropertyChanged += heard230;
        screen.Work.PropertyChanged += heard230;
        screen.Saving.PropertyChanged += heard230;

        screen.TakeTheDesign("{ \"format\": 1, \"panel\": { \"left\": 262, \"top\": 10, \"width\": 240, \"height\": 370, \"colour\": \"#102030\", \"opacity\": 40 } }");

        Assert.True(screen.HasAnythingOnIt);
        Assert.True(screen.CanStartAgain);
        Assert.Contains(nameof(MakeADisc.CanStartAgain), told);

        screen.StartAgain();

        Assert.False(screen.CanStartAgain);
    }

    [Fact]
    public void The_window_lets_go_of_a_page_being_arranged_before_another_disc_takes_it()
    {
        // The window cannot be driven from here, so its two handlers are
        // read: a page left open went on handing what it saved to whichever
        // disc was on the window by then.
        string window = File.ReadAllText(Repository.File("src", "DiscWright.App", "MainWindow.xaml.cs"));

        int opening = window.IndexOf("_screen.OpenThis(back);", StringComparison.Ordinal);
        int starting = window.IndexOf("_screen.StartAgain();", StringComparison.Ordinal);
        Assert.True(opening > 0 && starting > 0);

        Assert.Contains("LetGoOfThePageBeingArranged();", window[(opening - 900)..opening], StringComparison.Ordinal);
        Assert.Contains("LetGoOfThePageBeingArranged();", window[(starting - 300)..starting], StringComparison.Ordinal);

        // And only a page that is being followed is closed.
        int letting = window.IndexOf("private void LetGoOfThePageBeingArranged()", StringComparison.Ordinal);
        Assert.Contains("if (_arranged is not { IsFollowing: true })", window[letting..(letting + 400)], StringComparison.Ordinal);
    }

    private static MakeADisc TheScreen(IBuildDiscs builder) =>
        new(new TheMachine(
            new NoEncoding(),
            builder,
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

    private sealed class ABuilderThatKeepsTheRecipe : IBuildDiscs
    {
        public (DiscProject Project, Medium Medium, string Folder)? Saved { get; private set; }

        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BuiltDiscs>>(new BuiltDiscs([]));

        public void SaveTheRecipe(DiscProject project, Medium medium, string outputFolder) =>
            Saved = (project, medium, outputFolder);
    }

    private sealed class ABuilderThatWaitsAndKeeps : IBuildDiscs
    {
        private readonly TaskCompletionSource _go = new();

        internal TaskCompletionSource Started { get; } = new();

        public (DiscProject Project, Medium Medium, string Folder)? Saved { get; private set; }

        internal void LetItFinish() => _go.TrySetResult();

        public async Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct)
        {
            Started.TrySetResult();
            await _go.Task;

            return new BuiltDiscs([]);
        }

        public void SaveTheRecipe(DiscProject project, Medium medium, string outputFolder) =>
            Saved = (project, medium, outputFolder);
    }

    private sealed class NoEncoding : IAutorunEncoding
    {
        public string AsAutorunWillSeeIt(string text) => text;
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
        // The games these tests put on the list are there, as a game on a
        // list is. Since 21 December 2026 one that is not there is taken off
        // it when a disc or a preview is asked for.
        public bool FolderExists(string path) => path.StartsWith(@"C:\games\", StringComparison.OrdinalIgnoreCase);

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
