using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;

using DiscWright.Core;
using DiscWright.LinuxApp;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The box with two answers, the box with one, and a fault nobody expected,
/// pressed the way somebody presses them.
/// </summary>
public sealed class AskingAndSaying
{
    private static AQuestion Plain { get; } = new("Headline?", "Because.", "Likely", "Other") { IfClosed = AnAnswer.TheLikelyOne };

    private static void Press(Window box, string id)
    {
        box.Found<Button>(id).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaTheory]
    [InlineData("TheLikelyOne", true, "Answered: Likely")]
    [InlineData("TheOtherWay", false, "Answered: Other")]
    public void Each_button_is_its_own_answer_and_the_log_hears_it(string pressed, bool likely, string written)
    {
        ALogToRead log = new();
        WorthAsking.Log = log;
        Window window = TheWindow.Showing();

        Task<bool> asked = WorthAsking.Ask(window, Plain);
        WorthAsking box = TheWindow.TheBoxOver<WorthAsking>(window);

        Assert.Equal("Headline?", box.Found<TextBlock>("Headline").Text);
        Assert.Equal("Because.", box.Found<TextBlock>("Because").Text);
        Press(box, pressed);

        Assert.Equal(likely, asked.ComesTo());
        Assert.Equal(["Asked: Headline?", written], log.Lines);
        WorthAsking.Log = new NothingIsLogged();
    }

    [AvaloniaTheory]
    [InlineData(AnAnswer.TheLikelyOne, true)]
    [InlineData(AnAnswer.TheLikelyOne, false)]
    [InlineData(AnAnswer.TheOtherWay, true)]
    [InlineData(AnAnswer.TheOtherWay, false)]
    public void Esc_and_the_cross_answer_what_the_question_says_closing_means(AnAnswer closing, bool withEsc)
    {
        ALogToRead log = new();
        WorthAsking.Log = log;
        Window window = TheWindow.Showing();

        Task<bool> asked = WorthAsking.Ask(window, Plain with { IfClosed = closing });
        WorthAsking box = TheWindow.TheBoxOver<WorthAsking>(window);

        if (withEsc)
        {
            box.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        }
        else
        {
            box.Close();
        }

        Assert.Equal(closing == AnAnswer.TheLikelyOne, asked.ComesTo());
        Assert.EndsWith(", by closing the question", log.Lines[^1], StringComparison.Ordinal);
        WorthAsking.Log = new NothingIsLogged();
    }

    [AvaloniaTheory]
    [InlineData(null, "TheLikelyOne", null)]
    [InlineData(AnAnswer.TheLikelyOne, "TheOtherWay", "TheLikelyOne")]
    [InlineData(AnAnswer.TheOtherWay, "TheLikelyOne", "TheOtherWay")]
    public void The_answer_that_throws_something_away_is_red_and_enter_is_never_on_it(
        AnAnswer? risky, string onEnter, string? red)
    {
        Window window = TheWindow.Showing();
        Task<bool> asked = WorthAsking.Ask(window, Plain with { ThrowsSomethingAway = risky });
        WorthAsking box = TheWindow.TheBoxOver<WorthAsking>(window);

        foreach (string id in new[] { "TheLikelyOne", "TheOtherWay" })
        {
            Button button = box.Found<Button>(id);
            Assert.Equal(id == onEnter, button.IsDefault);
            Assert.Equal(id == red, ReferenceEquals(button.Theme, box.FindResource("Risky")));
        }

        box.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.Equal(onEnter == "TheLikelyOne", asked.ComesTo());
    }

    [AvaloniaFact]
    public void A_refusal_is_said_with_its_figures_and_goes_at_ok()
    {
        Window window = TheWindow.Showing();
        Task said = SayingSo.Explain(window, new Refusal("No", "Because of this", [new Figure("Ubuntu", "sudo apt install xorriso")], null));
        SayingSo box = TheWindow.TheBoxOver<SayingSo>(window);

        Assert.Equal("No", box.Found<TextBlock>("Headline").Text);
        Assert.Equal("Because of this", box.Found<SelectableTextBlock>("Because").Text);
        Assert.True(box.Found<ItemsControl>("Figures").CanBeSeen());

        Press(box, "Understood");
        Assert.True(said.IsCompleted);
        Assert.Empty(window.OwnedWindows);
    }

    [AvaloniaFact]
    public void A_refusal_that_is_all_headline_leaves_no_gap()
    {
        Window window = TheWindow.Showing();
        _ = SayingSo.Explain(window, new Refusal("No", string.Empty));
        SayingSo box = TheWindow.TheBoxOver<SayingSo>(window);

        Assert.False(box.Found<SelectableTextBlock>("Because").CanBeSeen());
        Assert.False(box.Found<ItemsControl>("Figures").CanBeSeen());
    }

    [AvaloniaFact]
    public void A_fault_nobody_expected_is_written_down_whole_and_said_and_the_program_goes_on()
    {
        ALogToRead log = new();
        Window window = TheWindow.Showing();

        using (AFaultNobodyExpected.IsHeardBy(Dispatcher.UIThread, log, () => window))
        {
            Dispatcher.UIThread.Post(() => throw new InvalidOperationException("planted"));
            Dispatcher.UIThread.RunJobs();
        }

        string line = Assert.Single(log.Lines);
        Assert.StartsWith("Stopped by something nobody expected: System.InvalidOperationException: planted", line, StringComparison.Ordinal);
        Assert.Contains(nameof(A_fault_nobody_expected_is_written_down_whole_and_said_and_the_program_goes_on), line, StringComparison.Ordinal);
        Assert.Equal(AFaultNobodyExpected.Headline, TheWindow.TheBoxOver<SayingSo>(window).Found<TextBlock>("Headline").Text);
    }
}
