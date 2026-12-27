using System.Windows;

using DiscWright.Core;

namespace DiscWright.App;

/// <summary>
/// A refusal in a box of its own, for the window and every panel on it.
/// </summary>
/// <remarks>
/// One place, so a refusal reads the same wherever it was met.
/// </remarks>
internal static class ABoxThatSaysWhyNot
{
    internal static void Show(Window owner, Refusal refusal) =>
        MessageBox.Show(
            owner,
            refusal.Because.Length == 0 ? refusal.Headline : $"{refusal.Headline}\n\n{refusal.Because}",
            "DiscWright",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
}
