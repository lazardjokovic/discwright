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
    /// <summary>What puts a look on the menu. The window that shows what it brought is still to come.</summary>
    internal static Action<string, Window, MakeADisc> WearIt { get; set; } =
        (look, _, _) => WorthAsking.Log.Write("A look was handed over, and nothing here can put it on yet: " + look);

    /// <summary>Hands on whatever is not a look, and then puts the look on, when there is one.</summary>
    internal static void TakeApart(Window window, MakeADisc screen, IEnumerable<string> paths, Action<IReadOnlyList<string>> takeTheRest)
    {
        (string? look, IReadOnlyList<string> rest) = WhatWasDropped.ALookApart(paths, Directory.Exists);

        if (rest.Count > 0)
        {
            takeTheRest(rest);
        }

        if (look is not null && File.Exists(look))
        {
            Dispatcher.UIThread.Post(() => WearIt(look, window, screen));
        }
    }
}
