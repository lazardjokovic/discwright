using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// The question before the window closes with a disc on it that is kept
/// nowhere as it stands, and the one place the window's closing is heard. The
/// twin of BeforeItCloses in the Windows app.
/// </summary>
/// <remarks>
/// Whether there is anything to ask, and in which words, is
/// <see cref="SavingForLater.WhatClosingAsks"/>'s to say. A run comes first:
/// <see cref="ClosingDuringARun"/> asks about that, and this question is asked
/// once the run is over and the window closes again.
/// </remarks>
public partial class BeforeItCloses : Window
{
    private readonly WhatClosingAsks _asked;

    // An update closes the program to replace it, and was asked for.
    private static bool _anUpdateIsClosingIt;

    private BeforeItCloses(WhatClosingAsks asked)
    {
        _asked = asked;

        InitializeComponent();
        DataContext = this;

        // With nowhere to save there is no first answer, and Enter stays.
        if (asked.SaveAndClose is null)
        {
            SaveButton.IsVisible = false;
            SaveButton.IsDefault = false;
            StayButton.Margin = default;
            StayButton.IsDefault = true;
        }
    }

    private enum Leaving
    {
        Save,
        Lose,
        Stay
    }

    public string Headline => _asked.Headline;

    public string Because => _asked.Because;

    public string? SaveAndClose => _asked.SaveAndClose;

    public string CloseWithoutSaving => _asked.CloseWithoutSaving;

    public string Stay => _asked.Stay;

    /// <summary>Says that the close about to come is an update replacing the program, which asks nothing.</summary>
    internal static void AnUpdateIsClosingIt() => _anUpdateIsClosingIt = true;

    /// <summary>
    /// Asks whenever this window is closed with something to lose, and keeps
    /// it open unless the answer lets it go.
    /// </summary>
    /// <remarks>
    /// The answer comes long after the closing has been let through or not.
    /// So it is always held, and the window is closed a second time when the
    /// answer lets it go.
    /// </remarks>
    /// <param name="window">The window that is closed.</param>
    /// <param name="screen">The disc on it.</param>
    /// <param name="runs">What may be running, which is asked about first.</param>
    /// <param name="takeWhatIsArranged">Takes what the page a menu is arranged in saved last.</param>
    internal static void Watch(Window window, MakeADisc screen, ClosingDuringARun runs, Action takeWhatIsArranged)
    {
        bool isAsking = false, mayGo = false;

        window.Closing += async (_, closing) =>
        {
            if (closing.Cancel || _anUpdateIsClosingIt || mayGo)
            {
                return;
            }

            // Closed again from the taskbar while it asks.
            if (isAsking)
            {
                closing.Cancel = true;
                return;
            }

            Task<bool> mayCloseNow = runs.MayCloseOnceAnswered(question => WorthAsking.Ask(window, question));

            if (!mayCloseNow.IsCompleted)
            {
                // Held before the answer, which comes long after this returns.
                // The run may be over by then, and then the window closes.
                closing.Cancel = true;

                if (await mayCloseNow)
                {
                    window.Close();
                }

                return;
            }

            if (!await mayCloseNow)
            {
                closing.Cancel = true;
                return;
            }

            takeWhatIsArranged();

            if (screen.Saving.WhatClosingAsks() is not WhatClosingAsks asked)
            {
                return;
            }

            closing.Cancel = true;
            isAsking = true;

            try
            {
                mayGo = await Ask(window, asked) switch
                {
                    // A save that failed has said why on the window, which stays.
                    Leaving.Save => screen.Saving.SaveItBeforeClosing(),
                    Leaving.Lose => true,
                    _ => false
                };
            }
            finally
            {
                isAsking = false;
            }

            if (mayGo)
            {
                window.Close();
            }
        };
    }

    // Closed with its cross, Alt+F4 or Esc, the answer is Stay: the one
    // that loses nothing.
    private static async Task<Leaving> Ask(Window owner, WhatClosingAsks asked)
    {
        WorthAsking.Log.Write($"Asked: {asked.Headline}");

        Leaving? answered = await new BeforeItCloses(asked).ShowDialog<Leaving?>(owner);
        Leaving answer = answered ?? Leaving.Stay;

        string words = answer switch
        {
            Leaving.Save => asked.SaveAndClose ?? asked.Stay,
            Leaving.Lose => asked.CloseWithoutSaving,
            _ => asked.Stay
        };

        WorthAsking.Log.Write(answered is null
            ? $"Answered: {words}, by closing the question"
            : $"Answered: {words}");

        return answer;
    }

    private void Save(object? sender, RoutedEventArgs e) => Close(Leaving.Save);

    private void Lose(object? sender, RoutedEventArgs e) => Close(Leaving.Lose);

    private void StayHere(object? sender, RoutedEventArgs e) => Close(Leaving.Stay);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e is { Handled: false, Key: Key.Escape })
        {
            e.Handled = true;
            Close();
        }
    }
}
