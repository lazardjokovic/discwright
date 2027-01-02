using System.Threading.Channels;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// Closing the window while a disc is built, burned, checked or erased: what
/// is asked at each moment, and what each answer does to the run and to the
/// disc in the drive.
/// </summary>
/// <remarks>
/// It closed without a word. Case D9 of the pass by hand asks for one, and the
/// owner said yes on 2 January 2027. Every fake here waits in the middle until
/// the test lets it go on, so each moment can be stood in and closed from.
/// </remarks>
public class ClosingInTheMiddleOfARun
{
    private const string Waits = "DiscWright closes by itself once ";
    private const string Ruins = "Cutting it short would ruin the disc, and only a rewritable one can be erased and used again. ";
    private const string SaysSo = "If something is wrong with it, the window stays open and says so.";

    // ------------------------------------------------------------------ nothing

    [Fact]
    public void With_nothing_running_the_window_just_closes()
    {
        ARig rig = new();

        Assert.True(rig.Close());
        Assert.Empty(rig.Asked);
        Assert.False(rig.Closing.ClosesNow());
    }

    // -------------------------------------------------------------------- build

    [Fact]
    public async Task A_build_asks_and_staying_changes_nothing()
    {
        ARig rig = new();
        Task building = rig.Screen.Building.MakeIt();
        await rig.Builder.Begun();

        Assert.False(rig.Close(stays: true));

        Assert.Equal(
            new AQuestion(
                "Stop the build and close?",
                "The disc is still being built. Closing stops the build and deletes the disc folders and images it has "
                    + "written so far. Your games are not touched, and neither is anything else in the folder.",
                "Keep building",
                "Stop and close")
            {
                IfClosed = AnAnswer.TheLikelyOne,
                ThrowsSomethingAway = AnAnswer.TheOtherWay,
            },
            Assert.Single(rig.Asked));
        Assert.False(rig.Closing.IsWaitingToClose);

        rig.Builder.GoOn();
        await Ended(building);

        Assert.NotNull(rig.Screen.Building.Made);
        Assert.False(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task A_build_left_is_stopped_and_the_window_closes_once_it_has_tidied_up()
    {
        ARig rig = new();
        rig.Builder.TidiesUntilToldTo = true;
        Task building = rig.Screen.Building.MakeIt();
        await rig.Builder.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.True(rig.Closing.IsWaitingToClose);

        // Closed again while what was built is being deleted: no second
        // question, and the window still waits.
        Assert.False(rig.Close());
        Assert.Single(rig.Asked);
        Assert.False(building.IsCompleted);

        rig.Builder.GoOn();
        await Ended(building);

        Assert.Null(rig.Screen.Building.Made);
        Assert.True(rig.Closing.ClosesNow());

        // Once, and then the ordinary question about a disc never saved.
        Assert.False(rig.Closing.ClosesNow());
        Assert.True(rig.Close());
        Assert.Equal("This disc has not been saved", rig.Screen.Saving.WhatClosingAsks()?.Headline);
    }

    [Fact]
    public async Task A_build_that_could_not_delete_everything_keeps_the_window_open_to_say_so()
    {
        ARig rig = new();
        rig.Builder.LeavesBehind = [@"C:\out\disc"];
        Task building = rig.Screen.Building.MakeIt();
        await rig.Builder.Begun();

        Assert.False(rig.Close(stays: false));
        await Ended(building);

        Assert.Contains(@"C:\out\disc", rig.Screen.Building.HowTheStopWent, StringComparison.Ordinal);
        Assert.False(rig.Closing.ClosesNow());
        Assert.False(rig.Closing.IsWaitingToClose);
    }

    [Fact]
    public async Task A_build_stopped_by_its_own_button_is_waited_for_without_a_question()
    {
        ARig rig = new();
        rig.Builder.TidiesUntilToldTo = true;
        Task building = rig.Screen.Building.MakeIt();
        await rig.Builder.Begun();
        rig.Screen.Building.StopTheBuild();

        Assert.False(rig.Close());
        Assert.Empty(rig.Asked);

        rig.Builder.GoOn();
        await Ended(building);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task A_build_whose_images_are_made_is_waited_for_and_keeps_its_disc()
    {
        ARig rig = new();
        rig.Screen.OnlyTheImage = true;
        Task building = rig.Screen.Building.MakeIt();
        await rig.Builder.Begun();

        bool? closed = null;
        AQuestion? asks = null;
        rig.Remover.WhileRemoving = () =>
        {
            asks = rig.Screen.Building.BeforeLeavingIt();
            closed = rig.Close();
        };
        rig.Builder.GoOn();
        await Ended(building);

        // The disc is made and only its folder is being tidied away, so there
        // is nothing a stop could still save or spoil.
        Assert.False(closed);
        Assert.Null(asks);
        Assert.Empty(rig.Asked);
        Assert.NotNull(rig.Screen.Building.Made);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task A_build_that_ends_while_the_question_is_open_is_not_stopped()
    {
        ARig rig = new();
        Task building = rig.Screen.Building.MakeIt();
        await rig.Builder.Begun();

        bool closes = rig.Closing.MayCloseNow(_ =>
        {
            rig.Builder.GoOn();
            Assert.True(SpinWait.SpinUntil(() => building.IsCompleted, TimeSpan.FromSeconds(30)));

            // The run's own end must not close a window that is being asked.
            Assert.False(rig.Closing.ClosesNow());
            return false;
        });

        Assert.True(closes);
        Assert.NotNull(rig.Screen.Building.Made);
        Assert.Null(rig.Screen.Building.HowTheStopWent);
        Assert.Null(rig.Screen.Saving.WhatClosingAsks());
    }

    [Fact]
    public async Task One_question_at_a_time()
    {
        ARig rig = new();
        Task building = rig.Screen.Building.MakeIt();
        await rig.Builder.Begun();
        bool? again = null;

        Assert.False(rig.Closing.MayCloseNow(_ =>
        {
            again = rig.Close();
            return true;
        }));

        Assert.False(again);
        Assert.Empty(rig.Asked);

        rig.Builder.GoOn();
        await Ended(building);
    }

    // ----------------------------------------------------------------- one disc

    [Fact]
    public async Task Before_anything_is_written_a_burn_can_be_left_and_nothing_is_written()
    {
        ARig rig = new();
        rig.Drives.Holds = [Blank("D:"), Blank("E:")];
        AMoment choosing = new();
        Task burning = rig.Burn(async ready =>
        {
            await choosing.Here(CancellationToken.None);
            return ready[0];
        });
        await choosing.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.Equal(
            Stopping("Stop the burn and close?", "Nothing has been written to a disc yet.", "Keep burning"),
            Assert.Single(rig.Asked));

        // Whatever is answered to the question that was up already.
        choosing.GoOn();
        await Ended(burning);

        Assert.Empty(rig.Burner.Wrote);
        Assert.Null(rig.Screen.Work.ItWentWrong);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task A_disc_being_written_is_never_stopped_and_the_window_closes_once_it_is_checked()
    {
        ARig rig = new();
        await rig.Build();
        Task burning = rig.Burn();
        await rig.Burner.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.Equal(
            Waiting(
                "Close when the disc is done?",
                "The disc is being written, and that cannot be stopped part way. " + Ruins + Waits
                    + "the disc is written and checked. " + SaysSo),
            Assert.Single(rig.Asked));
        Assert.False(rig.Burner.ToldToStop);

        rig.Burner.GoOn();
        await Ended(burning);

        Assert.False(rig.Burner.ToldToStop);
        Assert.True(rig.Screen.Burning.HowTheDiscCameOut?.Good);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task A_disc_that_came_out_wrong_keeps_the_window_open()
    {
        ARig rig = new();
        await rig.Build();
        rig.Disk.TheDiscIsEmpty = true;
        Task burning = rig.Burn();
        await rig.Burner.Begun();

        Assert.False(rig.Close(stays: false));
        rig.Burner.GoOn();
        await Ended(burning);

        Assert.False(rig.Screen.Burning.HowTheDiscCameOut?.Good);
        Assert.False(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task A_burn_the_drive_refused_keeps_the_window_open()
    {
        ARig rig = new();
        rig.Burner.Refuses = true;
        Task burning = rig.Burn();
        await rig.Burner.Begun();

        Assert.False(rig.Close(stays: false));
        rig.Burner.GoOn();
        await Ended(burning);

        Assert.NotNull(rig.Screen.Work.ItWentWrong);
        Assert.False(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task A_check_can_be_stopped_and_the_disc_is_left_as_it_was_written()
    {
        ARig rig = new();
        await rig.Build();
        rig.Hasher.Waits = true;
        Task burning = rig.Burn();
        await rig.Burner.Begun();
        rig.Burner.GoOn();
        await rig.Hasher.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.Equal(
            Stopping(
                "Stop the check and close?",
                "The disc is written, and DiscWright is reading it back to be sure of it. Closing stops that. It does "
                    + "the disc no harm, but nobody will know whether every file on it is right.",
                "Keep checking"),
            Assert.Single(rig.Asked));

        await Ended(burning);

        Assert.Single(rig.Burner.Wrote);
        Assert.Null(rig.Screen.Burning.HowTheDiscCameOut);
        Assert.Null(rig.Screen.Work.ItWentWrong);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task Leaving_while_the_tray_is_asked_about_says_nothing_of_a_disc_not_checked()
    {
        ARig rig = new();
        AMoment pushing = new();
        Task burning = rig.Burn(shutTheTray: async _ =>
        {
            await pushing.Here(CancellationToken.None);
            return false;
        });
        await rig.Burner.Begun();
        rig.Burner.GoOn();
        await pushing.Begun();

        Assert.False(rig.Close(stays: false));
        pushing.GoOn();
        await Ended(burning);

        Assert.Null(rig.Screen.Work.ItWentWrong);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task An_answer_about_the_writing_is_not_taken_for_one_about_the_check()
    {
        ARig rig = new();
        await rig.Build();
        rig.Hasher.Waits = true;
        Task burning = rig.Burn();
        await rig.Burner.Begun();
        List<string> asked = [];

        Assert.False(rig.Closing.MayCloseNow(question =>
        {
            asked.Add(question.Headline);

            if (asked.Count > 1)
            {
                return true;
            }

            rig.Burner.GoOn();
            rig.Hasher.Begun().Wait(TimeSpan.FromSeconds(30));
            return false;
        }));

        Assert.Equal(["Close when the disc is done?", "Stop the check and close?"], asked);
        Assert.False(rig.Closing.IsWaitingToClose);

        rig.Hasher.GoOn();
        await Ended(burning);
        Assert.True(rig.Screen.Burning.HowTheDiscCameOut?.Good);
    }

    [Fact]
    public async Task A_disc_erased_on_the_way_to_a_burn_is_waited_for_and_then_not_burned()
    {
        ARig rig = new();
        rig.Drives.Holds = [Used("E:")];
        Task burning = rig.Burn();
        await rig.Eraser.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.Equal(
            Waiting(
                "Close when the disc is blank?",
                "The disc is being erased first, and that cannot be stopped part way. It usually takes under a minute. "
                    + Waits + "it is blank, and nothing is burned."),
            Assert.Single(rig.Asked));

        rig.Drives.Holds = [Blank("E:")];
        rig.Eraser.GoOn();
        await Ended(burning);

        Assert.Equal(1, rig.Eraser.Erased);
        Assert.Empty(rig.Burner.Wrote);
        Assert.True(rig.Closing.ClosesNow());
    }

    // -------------------------------------------------------------------- a set

    [Fact]
    public async Task A_set_left_while_a_disc_is_written_ends_after_that_disc_and_keeps_its_place()
    {
        ARig rig = new(discs: 3);
        await rig.Build();
        int askedForABlank = 0;
        Task burning = rig.BurnTheSet((_, _, _) =>
        {
            askedForABlank++;
            return Task.FromResult(true);
        });
        await rig.Burner.Begun();
        rig.Burner.GoOn();
        await rig.Burner.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.Equal(
            Waiting(
                "Close when the disc is done?",
                "Disc 2 of 3 is being written, and that cannot be stopped part way. " + Ruins + Waits
                    + "this disc is written and checked. Another time it can carry on from disc 3. " + SaysSo),
            Assert.Single(rig.Asked));

        rig.Burner.GoOn();
        await Ended(burning);

        Assert.Equal(2, rig.Burner.Wrote.Count);
        Assert.Equal(1, askedForABlank);
        Assert.Equal(2, rig.Screen.Burning.HowTheSetWent?.Written);
        Assert.Equal(3, TheNoteBesideTheDiscs.Read(rig.Note.Says)?.CarryOnFrom);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task A_set_stayed_with_after_all_goes_on_to_the_next_disc()
    {
        ARig rig = new(discs: 2);
        await rig.Build();
        Task burning = rig.BurnTheSet();
        await rig.Burner.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.False(rig.Close(stays: true));
        Assert.Equal(2, rig.Asked.Count);
        Assert.False(rig.Closing.IsWaitingToClose);

        rig.Burner.GoOn();
        await rig.Burner.Begun();

        // The last one has no disc to carry on from.
        Assert.False(rig.Close(stays: true));
        Assert.DoesNotContain("carry on", rig.Asked[^1].Because, StringComparison.Ordinal);
        rig.Burner.GoOn();
        await Ended(burning);

        Assert.True(rig.Screen.Burning.HowTheSetWent?.Whole);
        Assert.False(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task Between_two_discs_a_set_can_be_left_and_nothing_more_is_written()
    {
        ARig rig = new(discs: 4);
        await rig.Build();
        AMoment swapping = new();
        Task burning = rig.BurnTheSet(async (number, _, _) =>
        {
            if (number == 3)
            {
                await swapping.Here(CancellationToken.None);
            }

            return true;
        });
        await rig.Burner.Begun();
        rig.Burner.GoOn();
        await rig.Burner.Begun();
        rig.Burner.GoOn();
        await swapping.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.Equal(
            Stopping(
                "Stop the burn and close?",
                "Discs 1 to 2 are written and checked, and nothing has been written to disc 3 yet. "
                    + "Another time DiscWright can carry on from disc 3.",
                "Keep burning"),
            Assert.Single(rig.Asked));

        // Whatever is in the drive by now: somebody said to close, so a disc
        // that will not do is neither refused nor offered to be erased.
        rig.Drives.Holds = [new("id-E:", "E:", "A Drive", 1, false, 0, [750])];
        swapping.GoOn();
        await Ended(burning);

        Assert.Equal(2, rig.Burner.Wrote.Count);
        Assert.Null(rig.Screen.Work.ItWentWrong);
        Assert.Equal(3, TheNoteBesideTheDiscs.Read(rig.Note.Says)?.CarryOnFrom);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task A_disc_of_a_set_left_during_its_check_does_not_count_as_done()
    {
        ARig rig = new(discs: 2);
        await rig.Build();
        rig.Hasher.Waits = true;
        Task burning = rig.BurnTheSet();
        await rig.Burner.Begun();
        rig.Burner.GoOn();
        await rig.Hasher.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.Equal(
            Stopping(
                "Stop the check and close?",
                "Disc 1 of 2 is written, and DiscWright is reading it back to be sure of it. Closing stops that. It does "
                    + "the disc no harm, but it does not count as done, so burning the set another time starts at disc 1 again.",
                "Keep checking"),
            Assert.Single(rig.Asked));

        await Ended(burning);

        Assert.Equal(0, rig.Screen.Burning.HowTheSetWent?.Written);
        Assert.Null(rig.Note.Says);
        Assert.True(rig.Closing.ClosesNow());
    }

    // -------------------------------------------------------------------- erase

    [Fact]
    public async Task An_erase_is_never_stopped_and_the_window_closes_once_it_is_over()
    {
        ARig rig = new();
        rig.Drives.Holds = [Used("D:")];
        Task erasing = rig.Screen.Erasing.EraseADisc(TheFirst);
        await rig.Eraser.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.Equal(
            Waiting(
                "Close when the disc is blank?",
                "The disc is being erased, and that cannot be stopped part way. It usually takes under a minute. "
                    + Waits + "it is blank. If something goes wrong, the window stays open and says so."),
            Assert.Single(rig.Asked));
        Assert.False(rig.Eraser.ToldToStop);

        rig.Eraser.GoOn();
        await Ended(erasing);

        Assert.Equal(1, rig.Eraser.Erased);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task An_erase_that_failed_keeps_the_window_open()
    {
        ARig rig = new();
        rig.Drives.Holds = [Used("D:")];
        rig.Eraser.Refuses = true;
        Task erasing = rig.Screen.Erasing.EraseADisc(TheFirst);
        await rig.Eraser.Begun();

        Assert.False(rig.Close(stays: false));
        rig.Eraser.GoOn();
        await Ended(erasing);

        Assert.NotNull(rig.Screen.Work.ItWentWrong);
        Assert.False(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task An_erase_not_begun_yet_is_never_begun_once_it_is_left()
    {
        ARig rig = new();
        rig.Drives.Holds = [Used("D:")];
        AMoment choosing = new();
        Task erasing = rig.Screen.Erasing.EraseADisc(async could =>
        {
            await choosing.Here(CancellationToken.None);
            return could[0];
        });
        await choosing.Begun();

        Assert.False(rig.Close(stays: false));
        Assert.Equal(
            new AQuestion("Close without erasing?", "Nothing has been erased yet.", "Stay open", "Close")
            {
                IfClosed = AnAnswer.TheLikelyOne,
            },
            Assert.Single(rig.Asked));

        choosing.GoOn();
        await Ended(erasing);

        Assert.Equal(0, rig.Eraser.Erased);
        Assert.Null(rig.Screen.Work.ItWentWrong);
        Assert.True(rig.Closing.ClosesNow());
    }

    [Fact]
    public async Task Where_a_question_is_answered_later_one_is_enough_and_the_answer_counts_when_it_comes()
    {
        ARig rig = new();

        // With nothing running there is no question, and no waiting either.
        Task<bool> atOnce = rig.Closing.MayCloseOnceAnswered(_ => throw new InvalidOperationException("nothing to ask"));
        Assert.True(atOnce.IsCompletedSuccessfully && await atOnce);

        Task building = rig.Screen.Building.MakeIt();
        await rig.Builder.Begun();
        TaskCompletionSource<bool> stays = new();
        Task<bool> closing = rig.Closing.MayCloseOnceAnswered(_ => stays.Task);

        Assert.False(closing.IsCompleted);
        Assert.False(rig.Close());
        Assert.Empty(rig.Asked);

        // Over behind the question: nothing closes until it is answered.
        rig.Builder.GoOn();
        await Ended(building);
        Assert.False(rig.Closing.ClosesNow());

        stays.SetResult(false);
        Assert.True(await closing.WaitAsync(TimeSpan.FromSeconds(30)));
        Assert.NotNull(rig.Screen.Building.Made);
    }

    // --------------------------------------------------------------- the window

    [Fact]
    public void An_update_asks_nothing_and_a_run_is_asked_about_before_an_unsaved_disc()
    {
        string asking = App("BeforeItCloses.xaml.cs");

        int update = asking.IndexOf("if (closing.Cancel || _anUpdateIsClosingIt)", StringComparison.Ordinal);
        int run = asking.IndexOf("if (!runs.MayCloseNow(question => WorthAsking.Ask(window, question)))", StringComparison.Ordinal);
        int unsaved = asking.IndexOf("screen.Saving.WhatClosingAsks()", StringComparison.Ordinal);

        Assert.True(update > 0 && update < run && run < unsaved, $"{update}, {run}, {unsaved}");
        Assert.Contains("closing.Cancel = true;", asking[run..unsaved], StringComparison.Ordinal);

        // And it is the one place that listens, so nothing is asked twice.
        Assert.DoesNotContain("Closing +=", App("TheStickLine.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Every_run_the_foot_starts_ends_by_closing_the_window_if_that_was_asked()
    {
        string foot = App("TheFoot.xaml.cs");

        foreach ((string handler, string run) in new[] { ("EraseADisc", "Erase"), ("MakeTheDisc", "Make"), ("BurnIt", "Burn") })
        {
            int at = foot.IndexOf($"private async void {handler}(", StringComparison.Ordinal);
            string body = foot[at..foot.IndexOf("    }", at, StringComparison.Ordinal)];

            Assert.Contains($"await {run}();", body, StringComparison.Ordinal);
            Assert.True(
                body.IndexOf("CloseIfThatWasAsked();", StringComparison.Ordinal) > body.IndexOf($"await {run}();", StringComparison.Ordinal),
                handler + " never closes the window");
        }

        Assert.Contains("TheStickLine.ACopyIsOver += (_, _) => CloseIfThatWasAsked();", foot, StringComparison.Ordinal);
        Assert.Contains("ACopyIsOver?.Invoke(this, EventArgs.Empty);", App("TheStickLine.xaml.cs"), StringComparison.Ordinal);

        // No "Open the folder?" from a window somebody is waiting to see close.
        Assert.Contains("Leaving?.IsWaitingToClose != true && Screen.Building.Made is BuiltDiscs made", foot, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------------ the rig

    private static string App(string file) => File.ReadAllText(Repository.File("src", "DiscWright.App", file));

    private static Task Ended(Task run) => run.WaitAsync(TimeSpan.FromSeconds(30));

    private static AQuestion Stopping(string headline, string because, string stay) =>
        new(headline, because, stay, "Stop and close")
        {
            IfClosed = AnAnswer.TheLikelyOne,
            ThrowsSomethingAway = AnAnswer.TheOtherWay,
        };

    private static AQuestion Waiting(string headline, string because) =>
        new(headline, because, "Stay open", "Close when it is done") { IfClosed = AnAnswer.TheLikelyOne };

    private static Recorder Blank(string drive) => new("id-" + drive, drive, "A Drive", 2, true, 360_000, [750]);

    private static Recorder Used(string drive) => new("id-" + drive, drive, "A Drive", 3, false, 0, [750]);

    private static Task<Recorder?> TheFirst(IReadOnlyList<Recorder> could) => Task.FromResult<Recorder?>(could[0]);

    /// <summary>A screen whose every run waits where a real one takes its time.</summary>
    private sealed class ARig
    {
        internal ARig(int discs = 1)
        {
            Builder = new ABuilder(discs);
            Screen = TheMainWindowWithoutAWindow.New(
                builder: Builder, drives: Drives, burner: Burner, eraser: Eraser, disk: Disk, hasher: Hasher, note: Note,
                remover: Remover);
            Screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("hollow_knight", 1000));
            Screen.Label = "A SET";
            Screen.OutputFolder = @"C:\out";
            Closing = ClosingOnTheScreen.Of(Screen, AStickOnTheScreen.Of(Screen, new NoSticks(), new NoImages()));
        }

        internal MakeADisc Screen { get; }

        internal ClosingDuringARun Closing { get; }

        internal ABuilder Builder { get; }

        internal Drives Drives { get; } = new();

        internal ABurner Burner { get; } = new();

        internal AnEraser Eraser { get; } = new();

        internal AHasher Hasher { get; } = new();

        internal ADisk Disk { get; } = new();

        internal ANote Note { get; } = new();

        internal ARemover Remover { get; } = new();

        internal List<AQuestion> Asked { get; } = [];

        /// <summary>Presses the cross, and gives that answer to whatever is asked.</summary>
        internal bool Close(bool stays = true) => Closing.MayCloseNow(question =>
        {
            Asked.Add(question);
            return stays;
        });

        internal async Task Build()
        {
            Task building = Screen.Building.MakeIt();
            await Builder.Begun();
            Builder.GoOn();
            await Ended(building);
        }

        internal Task Burn(
            Func<IReadOnlyList<Recorder>, Task<Recorder?>>? choose = null, Func<Recorder, Task<bool>>? shutTheTray = null) =>
            Screen.Burning.BurnIt(
                @"C:\out\A SET.iso", choose ?? TheFirst, TheFirst, shutTheTray ?? (_ => Task.FromResult(true)));

        internal Task BurnTheSet(Func<int, int, Recorder, Task<bool>>? next = null) =>
            Screen.Burning.BurnTheSet(
                Screen.Burning.TheSetToBurn, TheFirst, TheFirst, _ => Task.FromResult(true),
                next ?? ((_, _, _) => Task.FromResult(true)), (_, _) => Task.FromResult(false));
    }

    /// <summary>A place a run stops at until the test lets it on, as often as it comes there.</summary>
    private class AMoment
    {
        private readonly Channel<bool> _here = Channel.CreateUnbounded<bool>();
        private readonly Channel<bool> _on = Channel.CreateUnbounded<bool>();

        internal async Task Here(CancellationToken ct)
        {
            _here.Writer.TryWrite(true);
            await _on.Reader.ReadAsync(ct);
        }

        internal async Task Begun() => await _here.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(30));

        internal void GoOn() => _on.Writer.TryWrite(true);
    }

    private sealed class ABuilder(int discs) : AMoment, IBuildDiscs
    {
        internal IReadOnlyList<string> LeavesBehind { get; set; } = [];

        internal bool TidiesUntilToldTo { get; set; }

        public async Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder, IProgress<BuildProgress>? progress, CancellationToken ct)
        {
            try
            {
                await Here(TidiesUntilToldTo ? CancellationToken.None : ct);
            }
            catch (OperationCanceledException)
            {
            }

            if (ct.IsCancellationRequested)
            {
                throw new ABuildThatWasStopped(LeavesBehind);
            }

            return new BuiltDiscs(
            [
                .. Enumerable.Range(1, discs).Select(number => new BuiltDisc(
                    project.Label, number, discs, Path.Combine(outputFolder, discs > 1 ? $"disc D{number}" : "disc"), 1000))
            ]);
        }
    }

    private sealed class ABurner : AMoment, IBurnDiscs
    {
        private CancellationToken _told;

        internal List<string> Wrote { get; } = [];

        internal bool Refuses { get; set; }

        internal bool ToldToStop => _told.IsCancellationRequested;

        // Like the real one, it writes on whatever it is told.
        public async Task<Outcome<BurnedDisc>> Burn(
            string imagePath, Recorder onto, IProgress<BurnProgress>? progress, CancellationToken ct)
        {
            _told = ct;
            Wrote.Add(imagePath);
            await Here(CancellationToken.None);

            return Refuses
                ? Refusals.TheDriveCouldNotWriteIt(onto.Drive, "The drive said no.")
                : new BurnedDisc(onto.Drive, 47, 16, true);
        }
    }

    private sealed class AnEraser : AMoment, IEraseDiscs
    {
        private CancellationToken _told;

        internal int Erased { get; private set; }

        internal bool Refuses { get; set; }

        internal bool ToldToStop => _told.IsCancellationRequested;

        public async Task<Outcome<string>> BlankIt(Recorder disc, IProgress<EraseProgress>? progress, CancellationToken ct)
        {
            _told = ct;
            Erased++;
            await Here(CancellationToken.None);

            return Refuses ? Refusals.WindowsLetGoOfTheDrive(disc.Drive, "It let go.") : "blank again";
        }
    }

    /// <summary>Reads files back at once, or waits in the first one it is asked about.</summary>
    private sealed class AHasher : AMoment, IHasher
    {
        internal bool Waits { get; set; }

        public string Sha256(string path, CancellationToken ct)
        {
            if (Waits)
            {
                Waits = false;
                Here(ct).GetAwaiter().GetResult();
            }

            return string.Empty;
        }
    }

    private sealed class Drives : IFindRecorders
    {
        internal IReadOnlyList<Recorder> Holds { get; set; } = [Blank("E:")];

        public IReadOnlyList<Recorder> All() => Holds;
    }

    private sealed class ADisk : IFileSystem
    {
        internal bool TheDiscIsEmpty { get; set; }

        public bool FolderExists(string path) => true;

        public FolderListing List(string path) =>
            TheDiscIsEmpty && path.StartsWith("E:", StringComparison.OrdinalIgnoreCase)
                ? new FolderListing(path, [])
                : new FolderListing(path, [new ListedFile("setup_a_game.exe", 1000)]);
    }

    private sealed class ANote : IKeepTheSetsPlace
    {
        internal string? Says { get; private set; }

        public string? WhatItSays(string folder) => Says;

        public void Leave(string folder, string text) => Says = text;
    }

    private sealed class ARemover : IRemoveADiscFolder
    {
        internal Action? WhileRemoving { get; set; }

        public void Remove(string folder) => WhileRemoving?.Invoke();

        public void RemoveIfEmpty(string folder)
        {
        }

        public void RemoveTheImage(string imagePath)
        {
        }
    }

    private sealed class NoSticks : ISticks
    {
        public IReadOnlyList<Stick> All() => [];

        public bool IsThere(string path) => false;

        public string Copy(Func<Stream> from, string onto, Action<long> read, CancellationToken ct) => string.Empty;

        public void Write(string path, string text)
        {
        }

        public string ReadBack(string path, Action<long> read, CancellationToken ct) => string.Empty;

        public void TakeAway(IReadOnlyList<string> files, IReadOnlyList<string> folders)
        {
        }
    }

    private sealed class NoImages : IOpenImages
    {
        public Outcome<IOpenedImage> Open(string image) => Refusals.TheImageWouldNotOpen(image, "There is none.");
    }
}
