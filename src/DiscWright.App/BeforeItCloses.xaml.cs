using System.Windows;

using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The question before the window closes with a disc on it that is kept
/// nowhere as it stands, and the one place the window's closing is heard.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, 20 December 2026: closing DiscWright asked nothing, and the disc he
/// was making was gone. Whether there is anything to ask, and in which words,
/// is <see cref="SavingForLater.WhatClosingAsks"/>'s to say: only when
/// something changed since the disc was last saved, built or opened.
/// </para>
/// <para>
/// A run comes first. While a disc is built, burned, erased or copied,
/// <see cref="ClosingDuringARun"/> asks about that, and this question is asked
/// once the run is over and the window closes again, so an answer about the
/// disc is never given while the disc is still being made.
/// </para>
/// <para>
/// Kept out of <c>MainWindow</c>, which only hands itself over to
/// <see cref="Watch"/>.
/// </para>
/// </remarks>
public partial class BeforeItCloses : Window
{
    private readonly WhatClosingAsks _asked;

    private Leaving? _answered;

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
            SaveButton.Visibility = Visibility.Collapsed;
            SaveButton.IsDefault = false;
            StayButton.Margin = new Thickness(0);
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

    /// <summary>
    /// Says that the close about to come is an update replacing the
    /// program, which asks nothing.
    /// </summary>
    /// <remarks>
    /// A shutdown cannot be called off from a window's closing, so a
    /// question asked there would be asked over a program already going.
    /// </remarks>
    internal static void AnUpdateIsClosingIt() => _anUpdateIsClosingIt = true;

    /// <summary>
    /// Asks whenever this window is closed with something to lose, and keeps
    /// it open unless the answer lets it go.
    /// </summary>
    /// <param name="window">The window that is closed.</param>
    /// <param name="screen">The disc on it.</param>
    /// <param name="runs">What may be running, which is asked about first.</param>
    /// <param name="takeWhatIsArranged">
    /// Takes what the page a menu is arranged in saved last. It is looked at
    /// now and then, so what was moved there just before the close was not on
    /// the disc yet: it was lost, and with nothing else to lose not even
    /// asked about.
    /// </param>
    internal static void Watch(Window window, MakeADisc screen, ClosingDuringARun runs, Action takeWhatIsArranged)
    {
        window.Closing += (_, closing) =>
        {
            if (closing.Cancel || _anUpdateIsClosingIt)
            {
                return;
            }

            if (!runs.MayCloseNow(question => WorthAsking.Ask(window, question)))
            {
                closing.Cancel = true;
                return;
            }

            takeWhatIsArranged();

            if (screen.Saving.WhatClosingAsks() is not WhatClosingAsks asked)
            {
                return;
            }

            closing.Cancel = Ask(window, asked) switch
            {
                // A save that failed has said why on the window, which stays.
                Leaving.Save => !screen.Saving.SaveItBeforeClosing(),
                Leaving.Lose => false,
                _ => true
            };
        };
    }

    // Closed with its cross, Alt+F4 or Esc, the answer is Stay: the one
    // that loses nothing.
    private static Leaving Ask(Window owner, WhatClosingAsks asked)
    {
        WorthAsking.Log.Write($"Asked: {asked.Headline}");

        BeforeItCloses asking = new(asked) { Owner = owner };
        _ = asking.ShowDialog();
        Leaving? answer = asking._answered ?? Leaving.Stay;

        string words = answer switch
        {
            Leaving.Save => asked.SaveAndClose ?? asked.Stay,
            Leaving.Lose => asked.CloseWithoutSaving,
            _ => asked.Stay
        };

        WorthAsking.Log.Write(asking._answered is null
            ? $"Answered: {words}, by closing the question"
            : $"Answered: {words}");

        return answer.Value;
    }

    private void Save(object sender, RoutedEventArgs e) => Answer(Leaving.Save);

    private void Lose(object sender, RoutedEventArgs e) => Answer(Leaving.Lose);

    private void StayHere(object sender, RoutedEventArgs e) => Answer(Leaving.Stay);

    private void Answer(Leaving answer)
    {
        _answered = answer;
        Close();
    }

    private void ShutWithoutAnAnswer(object sender, System.Windows.Input.ExecutedRoutedEventArgs e) => Close();
}
