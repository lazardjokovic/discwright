using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>Which games share one button of the menu. It decides nothing: see <see cref="OneButtonForSeveral"/>.</summary>
public partial class OneButtonForSeveralWindow : Window
{
    private OneButtonForSeveralWindow(OneButtonForSeveral about)
    {
        InitializeComponent();
        DataContext = about;
    }

    /// <summary>Asks about the versions of a game, and gives the answer to the screen.</summary>
    internal static async Task Ask(Window owner, MakeADisc screen, AThingOnTheDisc? row)
    {
        if (screen.Versions.AskAbout(row) is OneButtonForSeveral about
            && await new OneButtonForSeveralWindow(about).ShowDialog<bool>(owner))
        {
            screen.Versions.Take(about);
        }
    }

    private void TakeTheVersions(object? sender, RoutedEventArgs e) => Close(true);

    private void LeaveThem(object? sender, RoutedEventArgs e) => Close(false);
}
