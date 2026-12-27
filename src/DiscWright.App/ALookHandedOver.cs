using System.IO;
using System.Windows;

using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// A look dropped on the list of games, or handed over as DiscWright is
/// opened: put on the menu, in the window that shows what it brought.
/// </summary>
/// <remarks>
/// It decides nothing. What is a look is <see cref="WhatWasDropped"/>'s, and
/// whether anything would be lost is asked of the look's own area, both where
/// a test can reach them. Before this a look dropped on the list was a file
/// like any other, and put the whole folder it lay in on the disc.
/// </remarks>
internal static class ALookHandedOver
{
    /// <summary>Hands on whatever is not a look, and then puts the look on, when there is one.</summary>
    /// <remarks>
    /// The look is put on once the drop is over rather than inside it. The
    /// Explorer window something was dragged from does nothing at all until
    /// the drop is answered, and the window this opens may stay open a while.
    /// </remarks>
    internal static void TakeApart(Window window, MakeADisc screen, IEnumerable<string> paths, Action<IReadOnlyList<string>> takeTheRest)
    {
        (string? look, IReadOnlyList<string> rest) = WhatWasDropped.ALookApart(paths, Directory.Exists);

        if (rest.Count > 0)
        {
            takeTheRest(rest);
        }

        if (look is not null && File.Exists(look))
        {
            window.Dispatcher.BeginInvoke(() => WhatElseGoesOnIt.WearingTheLookFrom(look, window, screen));
        }
    }
}
