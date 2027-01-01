using System.Windows;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// What else was in the folder, and what to do with it. What it knows is in
/// <see cref="WhatElseWasInThere"/>, and this only shows it.
/// </summary>
public partial class WhatElseIsInThere : Window
{
    private readonly WhatElseWasInThere _asking;

    /// <summary>
    /// Shut with the X until one of the two buttons says otherwise.
    /// ShowDialog answers false for None of them and for the X alike.
    /// </summary>
    private HowItWasAnswered _how = HowItWasAnswered.ShutWithoutAnswering;

    private WhatElseIsInThere(WhatElseWasInThere asking)
    {
        _asking = asking;
        InitializeComponent();
        DataContext = asking;
    }

    /// <summary>
    /// Asks about the files a folder held beyond the game, and answers with
    /// the game as it should now be and whatever is to be attached to it, or
    /// with nothing when the question was closed rather than answered.
    /// </summary>
    /// <remarks>
    /// Nothing is asked when nothing was left behind, which is every folder of
    /// game files and most downloads. A dialog that appears to say "there is
    /// nothing to tell you" is worse than silence.
    /// </remarks>
    internal static (GameFolder Game, IReadOnlyList<LeftBehind> AddOns, TheSameAnswers? ForTheRest)? Ask(
        Window owner, GameFolder game, IReadOnlyList<LeftBehind> left, int after)
    {
        if (left.Count == 0)
        {
            return (game, [], null);
        }

        WhatElseIsInThere shown = new(new WhatElseWasInThere(game, left, after)) { Owner = owner };
        shown.ShowDialog();

        return shown._asking.Answered(shown._how);
    }

    private void TickThemAll(object sender, RoutedEventArgs e) => _asking.TickThemAll();

    private void TakeThem(object sender, RoutedEventArgs e) => Answer(HowItWasAnswered.PutTheseOnToo);

    private void NoneOfThem(object sender, RoutedEventArgs e) => Answer(HowItWasAnswered.NoneOfThem);

    private void Answer(HowItWasAnswered how)
    {
        _how = how;
        DialogResult = true;
    }
}
