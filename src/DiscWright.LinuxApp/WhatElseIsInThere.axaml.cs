using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// What else was in a folder a game came out of, and what to do with each.
/// What is ticked and what becomes of it is <see cref="WhatElseWasInThere"/>'s.
/// </summary>
public partial class WhatElseIsInThere : Window
{
    private readonly WhatElseWasInThere _asking;

    private WhatElseIsInThere(WhatElseWasInThere asking)
    {
        _asking = asking;
        InitializeComponent();
        DataContext = asking;
    }

    /// <summary>The game with what was ticked, or nothing when it was shut without an answer.</summary>
    internal static async Task<(GameFolder Game, IReadOnlyList<LeftBehind> AddOns, TheSameAnswers? ForTheRest)?> Ask(
        Window owner, GameFolder game, IReadOnlyList<LeftBehind> left, int after)
    {
        // Nothing to ask about.
        if (left.Count == 0)
        {
            return (game, [], null);
        }

        WhatElseIsInThere shown = new(new WhatElseWasInThere(game, left, after));

        return shown._asking.Answered(
            await shown.ShowDialog<HowItWasAnswered?>(owner) ?? HowItWasAnswered.ShutWithoutAnswering);
    }

    private void TickThemAll(object? sender, RoutedEventArgs e) => _asking.TickThemAll();

    private void TakeThem(object? sender, RoutedEventArgs e) => Close(HowItWasAnswered.PutTheseOnToo);

    private void NoneOfThem(object? sender, RoutedEventArgs e) => Close(HowItWasAnswered.NoneOfThem);
}
