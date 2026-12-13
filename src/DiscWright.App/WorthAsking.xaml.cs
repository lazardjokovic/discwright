using System.Windows;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// A question with two answers, where neither of them is a refusal.
/// </summary>
public partial class WorthAsking : Window
{
    private readonly AQuestion _question;

    private AnAnswer? _answered;

    private WorthAsking(AQuestion question)
    {
        _question = question;

        InitializeComponent();
        DataContext = this;

        if (question.ThrowsSomethingAway is AnAnswer risky)
        {
            bool likelyIsRisky = risky == AnAnswer.TheLikelyOne;
            TheLikelyOneButton.Style = (Style)FindResource(likelyIsRisky ? "Risky" : "Ordinary");
            TheOtherWayButton.Style = (Style)FindResource(likelyIsRisky ? "Ordinary" : "Risky");
            TheLikelyOneButton.IsDefault = !likelyIsRisky;
            TheOtherWayButton.IsDefault = likelyIsRisky;
        }
    }

    public string Headline => _question.Headline;

    public string Because => _question.Because;

    /// <summary>The answer that is nearly always wanted.</summary>
    public string TheLikelyOne => _question.TheLikelyOne;

    /// <summary>The other one, which is still perfectly reasonable.</summary>
    public string TheOtherWay => _question.TheOtherWay;

    /// <summary>Where every question and its answer are written down.</summary>
    /// <remarks>
    /// Every question the program asks comes through here, so the log hears
    /// all of them without anybody remembering to tell it: "The blank is in"
    /// pressed at 01:11 is the line that would have dated the swap.
    /// </remarks>
    internal static IKeepALog Log { get; set; } = new NothingIsLogged();

    /// <summary>Asks, and answers true for the likely one.</summary>
    /// <remarks>
    /// Closed with its cross or Alt+F4, or Esc, the answer is the one the
    /// question says closing means, and the log says it was closed. A box
    /// closed without an answer used to read as the other way, which on
    /// Start a new disc cleared the window.
    /// </remarks>
    internal static bool Ask(Window owner, AQuestion question)
    {
        string headline = question.Headline;
        Log.Write($"Asked: {headline}");

        WorthAsking asking = new(question) { Owner = owner };
        _ = asking.ShowDialog();
        AnAnswer answer = asking._answered ?? question.IfClosed;

        Log.Write(asking._answered is null
            ? $"Answered: {question.Words(answer)}, by closing the question"
            : $"Answered: {question.Words(answer)}");

        return answer == AnAnswer.TheLikelyOne;
    }

    private void TakeTheLikelyOne(object sender, RoutedEventArgs e) => Answer(AnAnswer.TheLikelyOne);

    private void TakeTheOtherWay(object sender, RoutedEventArgs e) => Answer(AnAnswer.TheOtherWay);

    private void Answer(AnAnswer answer)
    {
        _answered = answer;
        DialogResult = answer == AnAnswer.TheLikelyOne;
    }

    private void ShutWithoutAnAnswer(object sender, System.Windows.Input.ExecutedRoutedEventArgs e) => Close();
}
