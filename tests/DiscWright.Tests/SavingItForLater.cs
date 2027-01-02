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
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheTopLine.xaml.cs"));
        string markup = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheTopLine.xaml"));

        Assert.Contains(
            "private void SaveItForLater(object sender, RoutedEventArgs e) => Screen.Saving.SaveItForLater();",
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

        string top = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheTopLine.xaml.cs"));

        // The top line says so and the window, which follows the page, lets go.
        Assert.Contains("TheTopLine.AnotherDiscIsComing += (_, _) => LetGoOfThePageBeingArranged();", window, StringComparison.Ordinal);

        int opening = top.IndexOf("Screen.OpenThis(back);", StringComparison.Ordinal);
        int starting = top.IndexOf("Screen.StartAgain();", StringComparison.Ordinal);
        Assert.True(opening > 0 && starting > 0);

        Assert.Contains("AnotherDiscIsComing?.Invoke(this, EventArgs.Empty);", top[(opening - 900)..opening], StringComparison.Ordinal);
        Assert.Contains("AnotherDiscIsComing?.Invoke(this, EventArgs.Empty);", top[(starting - 300)..starting], StringComparison.Ordinal);

        // And only a page that is being followed is closed.
        int letting = window.IndexOf("private void LetGoOfThePageBeingArranged()", StringComparison.Ordinal);
        Assert.Contains("if (Arranged is not { IsFollowing: true })", window[letting..(letting + 400)], StringComparison.Ordinal);
    }

    // ------------------------------------------- closing with it unsaved
    //
    // xniwo, 20 December 2026: closing DiscWright asked nothing, and the disc
    // on the window was gone. The owner, 21 December: ask, but only when
    // something changed since it was last saved or built.

    [Fact]
    public void Closing_an_empty_window_asks_nothing()
    {
        MakeADisc screen = TheScreen(new ABuilderThatKeepsTheRecipe());

        Assert.Null(screen.Saving.WhatClosingAsks());

        // A folder named, and still nothing on the disc.
        screen.OutputFolder = @"C:\out";
        Assert.Null(screen.Saving.WhatClosingAsks());
    }

    [Fact]
    public void Closing_with_a_disc_never_saved_asks_and_offers_to_save_it()
    {
        MakeADisc screen = TheScreen(new ABuilderThatKeepsTheRecipe());
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";

        WhatClosingAsks asked = Assert.IsType<WhatClosingAsks>(screen.Saving.WhatClosingAsks());

        Assert.Equal("This disc has not been saved", asked.Headline);
        Assert.Equal(
            @"Closing now loses what is on the window. Saving keeps it in C:\out\hollow, and Open one you built brings it back.",
            asked.Because);
        Assert.Equal("Save it for later and close", asked.SaveAndClose);
        Assert.Equal("Close without saving", asked.CloseWithoutSaving);
        Assert.Equal("Stay", asked.Stay);
    }

    [Fact]
    public void With_nowhere_to_save_it_closing_still_asks_and_says_how_to_save()
    {
        MakeADisc screen = TheScreen(new ABuilderThatKeepsTheRecipe());
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = string.Empty;

        WhatClosingAsks asked = Assert.IsType<WhatClosingAsks>(screen.Saving.WhatClosingAsks());

        Assert.Null(asked.SaveAndClose);
        Assert.Equal(
            "Closing now loses what is on the window. To save it, stay and say where the disc goes, then press Save it for later.",
            asked.Because);
    }

    [Fact]
    public void Closing_after_saving_asks_nothing_until_something_changes()
    {
        MakeADisc screen = TheScreen(new ABuilderThatKeepsTheRecipe());
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";

        screen.Saving.SaveItForLater();
        Assert.Null(screen.Saving.WhatClosingAsks());

        // A name typed since.
        screen.Label = "HOLLOW";
        WhatClosingAsks asked = Assert.IsType<WhatClosingAsks>(screen.Saving.WhatClosingAsks());
        Assert.Equal("This disc has changed since it was saved", asked.Headline);
        Assert.Equal(
            @"Closing now loses the changes. Saving keeps it in C:\out\hollow, and Open one you built brings it back.",
            asked.Because);

        // And typed back to what was saved: there is nothing to lose.
        screen.Label = string.Empty;
        screen.Saving.SaveItForLater();
        screen.Label = "X";
        screen.Label = string.Empty;
        Assert.Null(screen.Saving.WhatClosingAsks());

        // A game added, a tick changed, an add-on taken on: each is a change.
        screen.Adding.Add(AGame("Celeste"));
        Assert.NotNull(screen.Saving.WhatClosingAsks());
        screen.Saving.SaveItForLater();
        Assert.Null(screen.Saving.WhatClosingAsks());

        screen.Options = screen.Options with { Checksums = !screen.Options.Checksums };
        Assert.NotNull(screen.Saving.WhatClosingAsks());
    }

    [Fact]
    public void Saving_from_the_question_saves_and_says_it_did()
    {
        ABuilderThatKeepsTheRecipe builder = new();
        MakeADisc screen = TheScreen(builder);
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";

        Assert.True(screen.Saving.SaveItBeforeClosing());

        Assert.NotNull(builder.Saved);
        Assert.Null(screen.Saving.WhatClosingAsks());
    }

    [Fact]
    public void A_save_that_fails_keeps_the_window_open_and_says_why()
    {
        MakeADisc screen = TheScreen(new ABuilderThatCannotWrite());
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";

        Assert.False(screen.Saving.SaveItBeforeClosing());

        Assert.Equal(@"It could not be saved in C:\out\hollow: The disk is full.", screen.Saving.HowTheSaveWent);
        Assert.NotNull(screen.Saving.WhatClosingAsks());
    }

    [Fact]
    public async Task Closing_after_a_disc_was_built_asks_nothing_until_something_changes()
    {
        MakeADisc screen = TheScreen(new ABuilderThatKeepsTheRecipe());
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";
        Assert.NotNull(screen.Saving.WhatClosingAsks());

        await screen.Building.MakeIt();
        Assert.Null(screen.Work.ItWentWrong);

        Assert.Null(screen.Saving.WhatClosingAsks());

        screen.Label = "HOLLOW";
        WhatClosingAsks asked = Assert.IsType<WhatClosingAsks>(screen.Saving.WhatClosingAsks());
        Assert.Equal("This disc has changed since it was built", asked.Headline);
    }

    [Fact]
    public async Task A_build_that_made_no_disc_does_not_count_as_keeping_it()
    {
        MakeADisc screen = TheScreen(new ABuilderThatRefuses());
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";

        await screen.Building.MakeIt();
        Assert.NotNull(screen.Work.ItWentWrong);

        Assert.Equal("This disc has not been saved", Assert.IsType<WhatClosingAsks>(screen.Saving.WhatClosingAsks()).Headline);
    }

    [Fact]
    public async Task Closing_while_a_disc_is_being_made_is_not_this_questions_business()
    {
        ABuilderThatWaitsAndKeeps builder = new();
        MakeADisc screen = TheScreen(builder);
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";

        Task making = screen.Building.MakeIt();
        await builder.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Nothing can be saved while the build runs, so there is nothing to
        // offer. What a close does to a build is the build's to say.
        Assert.Null(screen.Saving.WhatClosingAsks());

        builder.LetItFinish();
        await making;
        Assert.Null(screen.Saving.WhatClosingAsks());
    }

    [Fact]
    public void Closing_a_project_just_opened_asks_nothing_until_something_changes()
    {
        MakeADisc screen = TheScreen(new ABuilderThatKeepsTheRecipe());
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";

        screen.OpenThis(new Reopened(
            new DiscProject(
                "OPENED",
                [AGame("Celeste"), AGame("Doom")],
                new DiscOptions(Checksums: false, LegacyFileSystems: false, CutFiles: false)),
            null,
            null,
            [],
            []));

        Assert.Null(screen.Saving.WhatClosingAsks());

        screen.Label = "OPENED AND CHANGED";
        Assert.Equal(
            "This disc has changed since it was opened",
            Assert.IsType<WhatClosingAsks>(screen.Saving.WhatClosingAsks()).Headline);
    }

    [Fact]
    public void Starting_a_new_disc_leaves_nothing_to_ask_about_and_the_next_one_is_unsaved()
    {
        MakeADisc screen = TheScreen(new ABuilderThatKeepsTheRecipe());
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.OutputFolder = @"C:\out\hollow";
        screen.Saving.SaveItForLater();

        screen.StartAgain();
        Assert.Null(screen.Saving.WhatClosingAsks());

        // The same game again is a new disc, not the one that was saved.
        screen.Adding.Add(AGame("Hollow Knight"));
        Assert.Equal("This disc has not been saved", Assert.IsType<WhatClosingAsks>(screen.Saving.WhatClosingAsks()).Headline);
    }

    [Fact]
    public void The_window_asks_before_it_closes_and_an_update_closes_without_asking()
    {
        string app = File.ReadAllText(Repository.File("src", "DiscWright.App", "App.xaml.cs"));
        string asking = File.ReadAllText(Repository.File("src", "DiscWright.App", "BeforeItCloses.xaml.cs"));

        Assert.Contains("BeforeItCloses.Watch(window, screen, runs, () => window.Arranged?.TakeWhatItSaved());", app, StringComparison.Ordinal);
        Assert.Contains("BeforeItCloses.AnUpdateIsClosingIt();", app, StringComparison.Ordinal);
        Assert.Contains("window.Closing +=", asking, StringComparison.Ordinal);

        // What was moved on the arranging page a moment ago is taken before
        // anything is asked, and so before it is known whether to ask.
        int taken = asking.IndexOf("            takeWhatIsArranged();", StringComparison.Ordinal);
        Assert.True(taken > 0 && taken < asking.IndexOf("screen.Saving.WhatClosingAsks()", StringComparison.Ordinal));

        // Closed by its cross or Esc, the question means Stay: never the
        // answer that throws the disc away.
        Assert.Contains("Leaving? answer = asking._answered ?? Leaving.Stay;", asking, StringComparison.Ordinal);
    }

    private sealed class ABuilderThatCannotWrite : IBuildDiscs
    {
        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BuiltDiscs>>(new BuiltDiscs([]));

        public void SaveTheRecipe(DiscProject project, Medium medium, string outputFolder) =>
            throw new IOException("The disk is full.");
    }

    private sealed class ABuilderThatRefuses : IBuildDiscs
    {
        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BuiltDiscs>>(Refusals.ThereIsNothingToPutOnADisc());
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
