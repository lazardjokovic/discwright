using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;

using DiscWright.Core;
using DiscWright.LinuxApp;
using DiscWright.Machine;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// One out of a few, what else was in the folder, several versions of a game,
/// and the wait while a folder is looked through: each pressed to its end.
/// </summary>
public sealed class TheBoxesTheListAsksWith : IDisposable
{
    private static readonly string[] Two = ["first", "second"];

    private readonly string _folder = Directory.CreateTempSubdirectory("dw-boxes").FullName;
    private readonly ALogToRead _log = new();

    public TheBoxesTheListAsksWith() => WorthAsking.Log = _log;

    public void Dispose()
    {
        WorthAsking.Log = new NothingIsLogged();
        Directory.Delete(_folder, recursive: true);
    }

    // ------------------------------------------------------------ one of a few

    private static (PickOne Box, Task<string?> Asked) Picking(bool pickTheFirst = true)
    {
        Window window = TheWindow.Showing();
        Task<string?> asked = PickOne.From(window, "Which?", "Because.", Two, each => each.ToUpperInvariant(), pickTheFirst);

        return (TheWindow.TheBoxOver<PickOne>(window), asked);
    }

    [AvaloniaFact]
    public void The_one_picked_is_the_answer_and_the_log_has_the_question_with_its_choices()
    {
        (PickOne box, Task<string?> asked) = Picking();

        box.Found<ListBox>("Choices").SelectedIndex = 1;
        box.Press("TakeThatOne");

        Assert.Equal("second", asked.ComesTo());
        Assert.Equal(["Asked: Which? (FIRST; SECOND)", "Answered: SECOND"], _log.Lines);
    }

    [AvaloniaFact]
    public void Nothing_is_picked_for_somebody_where_the_answer_destroys_a_disc()
    {
        (PickOne box, Task<string?> asked) = Picking(pickTheFirst: false);

        Assert.False(box.Found<Button>("TakeThatOne").IsEffectivelyEnabled);
        box.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.False(asked.IsCompleted);

        box.Found<ListBox>("Choices").SelectedIndex = 0;
        Assert.True(box.Found<Button>("TakeThatOne").IsEffectivelyEnabled);

        box.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.Null(asked.ComesTo());
        Assert.Equal("Answered: none of them", _log.Lines[^1]);
    }

    // ------------------------------------------------- what else was in there

    private (GameFolder Game, IReadOnlyList<LeftBehind> Left) AGameWithAManualBesideIt()
    {
        File.WriteAllText(Path.Combine(_folder, "setup_a_game_1.0.exe"), "MZ");
        File.WriteAllText(Path.Combine(_folder, "manual.pdf"), "%PDF");
        File.WriteAllText(Path.Combine(_folder, "notes.txt"), "x");
        GameFolderReader reader = TheLinuxMachine.TheReaderOfFolders();
        FolderListing listing = new WindowsFileSystem().List(_folder);
        GameFolder game = ((Outcome<GameFolder>.Ok)reader.Read(listing)).Value;

        return (game, WhatWasLeftBehind.In(listing, game, reader.Facts));
    }

    [AvaloniaTheory]
    [InlineData("TakeThem", false)]
    [InlineData("NoneOfThem", false)]
    [InlineData(null, true)]
    public void What_was_beside_the_game_is_listed_and_shutting_the_box_is_neither_answer(string? pressed, bool nothing)
    {
        (GameFolder game, IReadOnlyList<LeftBehind> left) = AGameWithAManualBesideIt();
        Assert.Equal(2, left.Count);
        Window window = TheWindow.Showing();

        var asked = WhatElseIsInThere.Ask(window, game, left, after: 0);
        WhatElseIsInThere box = TheWindow.TheBoxOver<WhatElseIsInThere>(window);

        Assert.Equal(2, box.Found<ItemsControl>("Files").ItemCount);
        Assert.True(box.Found<CheckBox>("manual.pdf").CanBeSeen());
        Assert.False(box.Found<CheckBox>("TheSameForTheRest").CanBeSeen());

        if (pressed is null)
        {
            box.Close();
        }
        else
        {
            box.Found<CheckBox>("manual.pdf").IsChecked = true;
            box.Press(pressed);
        }

        var answer = asked.ComesTo();
        Assert.Equal(nothing, answer is null);
        Assert.Equal(pressed == "TakeThem", answer?.Game.OwnOrNone.Any(each => each.Name == "manual.pdf") ?? false);
    }

    [AvaloniaFact]
    public void A_folder_with_nothing_else_in_it_is_not_asked_about()
    {
        (GameFolder game, _) = AGameWithAManualBesideIt();
        Window window = TheWindow.Showing();

        Assert.Equal(game, WhatElseIsInThere.Ask(window, game, [], after: 0).ComesTo()?.Game);
        Assert.Empty(window.OwnedWindows);
    }

    // ------------------------------------------------------- several versions

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Two_versions_share_a_button_only_when_it_is_pressed(bool taken)
    {
        MakeADisc screen = TheWindow.AScreen();
        (GameFolder game, _) = AGameWithAManualBesideIt();
        screen.Adding.Add(game with { Path = "/a", Name = "A Game" });
        screen.Adding.Add(game with { Path = "/b", Name = "A Game Remastered" });
        Window window = TheWindow.Showing(screen);

        Task asked = OneButtonForSeveralWindow.Ask(window, screen, screen.WhatGoesOnIt[0]);
        OneButtonForSeveralWindow box = TheWindow.TheBoxOver<OneButtonForSeveralWindow>(window);

        foreach (CheckBox each in box.Found<ItemsControl>("Versions").Each<CheckBox>())
        {
            each.IsChecked = true;
        }

        box.Found<TextBox>("WordsOfTheButton").Text = "One of them";

        if (taken)
        {
            box.Press("TakeTheVersions");
        }
        else
        {
            box.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        }

        Assert.True(asked.IsCompletedSuccessfully);
        Assert.All(screen.Games, each => Assert.Equal(taken ? "One of them" : null, each.Under));
    }

    // ------------------------------------------------------------- the waiting

    /// <summary>A disk that is never done until it is told to stop, or let go.</summary>
    private sealed class ASlowDisk : IFileSystem, IListAFolderWhileSomebodyWaits
    {
        public ManualResetEventSlim Done { get; } = new();

        public bool FolderExists(string path) => true;

        public FolderListing List(string path) => throw new InvalidOperationException("Not without somebody waiting.");

        public FolderListing List(string path, Action<int> filesSoFar, CancellationToken whenToStop)
        {
            filesSoFar(1234);
            Done.Wait(whenToStop);

            return new FolderListing(path, [new ListedFile("a.exe", 1)]);
        }
    }

    private static async Task Until(Func<bool> isSo)
    {
        for (int i = 0; i < 200 && !isSo(); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        Assert.True(isSo());
    }

    [AvaloniaTheory]
    [InlineData("Stop")]
    [InlineData("the cross")]
    [InlineData("nothing")]
    public async Task A_folder_that_takes_long_is_said_counted_and_can_be_stopped(string what)
    {
        ASlowDisk disk = new();
        Window window = TheWindow.Showing();
        Task<IFileSystem?> going = LookingThrough.Through(window, disk, [Path.Combine(_folder, "Big Game")]);
        await Until(() => window.OwnedWindows.Count == 1);
        LookingThrough box = TheWindow.TheBoxOver<LookingThrough>(window);

        Assert.StartsWith("Looking through Big Game. 1,234 files so far", box.Found<TextBlock>("HowFar").Text, StringComparison.Ordinal);

        switch (what)
        {
            case "Stop":
                box.Press("StopLooking");
                break;
            case "the cross":
                box.Close();
                break;
            default:
                disk.Done.Set();
                break;
        }

        IFileSystem? found = await going;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(what == "nothing", found is not null);
        Assert.Empty(window.OwnedWindows);
        Assert.Equal(
            what == "nothing" ? "Looked through 1 files." : "Stopped after 1234 files. Nothing was added.", _log.Lines[^1]);
    }

    [AvaloniaFact]
    public async Task A_folder_that_takes_no_time_shows_nothing()
    {
        ASlowDisk disk = new();
        disk.Done.Set();
        Window window = TheWindow.Showing();

        Assert.NotNull(await LookingThrough.Through(window, disk, [_folder]));
        Assert.Empty(window.OwnedWindows);
        Assert.Empty(_log.Lines);
    }
}
