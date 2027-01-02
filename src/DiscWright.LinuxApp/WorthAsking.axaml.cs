using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// A question with two answers, where neither of them is a refusal.
/// </summary>
/// <remarks>
/// It asks what the Windows one asks, in the same words, and writes the same
/// lines in the log. One thing differs, and it is the framework's: there the
/// answer is there when <c>ShowDialog</c> returns, and here it is awaited.
/// The window behind cannot be pressed meanwhile.
/// </remarks>
public partial class WorthAsking : Window
{
    private readonly AQuestion _question;

    private WorthAsking(AQuestion question)
    {
        _question = question;

        InitializeComponent();
        DataContext = this;

        if (question.ThrowsSomethingAway is AnAnswer risky)
        {
            bool likelyIsRisky = risky == AnAnswer.TheLikelyOne;
            TheLikelyOneButton.Theme = Called(likelyIsRisky ? "Risky" : "Ordinary");
            TheOtherWayButton.Theme = Called(likelyIsRisky ? "Ordinary" : "Risky");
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

    /// <summary>
    /// Where every question and its answer are written down. Set once, as the
    /// program starts.
    /// </summary>
    public static IKeepALog Log { get; set; } = new NothingIsLogged();

    /// <summary>
    /// Asks, and answers true for the likely one. Closed without an answer,
    /// it is the one the question says closing means, and the log says so.
    /// </summary>
    public static async Task<bool> Ask(Window owner, AQuestion question)
    {
        string headline = question.Headline;
        Log.Write($"Asked: {headline}");

        AnAnswer? answered = await new WorthAsking(question).ShowDialog<AnAnswer?>(owner);
        AnAnswer answer = answered ?? question.IfClosed;

        Log.Write(answered is null
            ? $"Answered: {question.Words(answer)}, by closing the question"
            : $"Answered: {question.Words(answer)}");

        return answer == AnAnswer.TheLikelyOne;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e is { Handled: false, Key: Key.Escape })
        {
            e.Handled = true;
            Close();
        }
    }

    private ControlTheme Called(string name) => (ControlTheme)this.FindResource(name)!;

    private void TakeTheLikelyOne(object? sender, RoutedEventArgs e) => Close(AnAnswer.TheLikelyOne);

    private void TakeTheOtherWay(object? sender, RoutedEventArgs e) => Close(AnAnswer.TheOtherWay);
}
