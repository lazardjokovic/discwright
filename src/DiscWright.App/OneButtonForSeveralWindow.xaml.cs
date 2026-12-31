using System.Windows;

using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// Asks which games are versions of one, and what their button says.
/// </summary>
public partial class OneButtonForSeveralWindow : Window
{
    private OneButtonForSeveralWindow(OneButtonForSeveral about)
    {
        InitializeComponent();
        DataContext = about;
    }

    /// <summary>Asks about that game, and does what was answered. Nothing when it cannot be asked.</summary>
    internal static void Ask(Window owner, MakeADisc screen, AThingOnTheDisc? row)
    {
        if (screen.Versions.AskAbout(row) is OneButtonForSeveral about
            && new OneButtonForSeveralWindow(about) { Owner = owner }.ShowDialog() == true)
        {
            screen.Versions.Take(about);
        }
    }

    private void TakeTheVersions(object sender, RoutedEventArgs e) => DialogResult = true;
}
