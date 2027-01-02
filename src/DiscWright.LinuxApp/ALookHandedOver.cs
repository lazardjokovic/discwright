using Avalonia.Controls;
using Avalonia.Threading;

using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// A look dropped on the list of games, or handed over as DiscWright is
/// opened. What is a look is <see cref="WhatWasDropped"/>'s to say.
/// </summary>
internal static class ALookHandedOver
{
    /// <summary>Hands on whatever is not a look, and then puts the look on, when there is one.</summary>
    internal static void TakeApart(
        Window window, MakeADisc screen, IAskTheDesktop desktop, IEnumerable<string> paths, Action<IReadOnlyList<string>> takeTheRest)
    {
        (string? look, IReadOnlyList<string> rest) = WhatWasDropped.ALookApart(paths, Directory.Exists);

        if (rest.Count > 0)
        {
            takeTheRest(rest);
        }

        if (look is not null && File.Exists(look))
        {
            Dispatcher.UIThread.Post(async () => await WhatElseGoesOnIt.WearingTheLookFrom(look, window, screen, desktop));
        }
    }
}
