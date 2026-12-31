using System.Windows;
using System.Windows.Controls;

using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The link that looks whether every file is still there.
/// </summary>
/// <remarks>Only the press. The looking is <see cref="CheckingTheFiles"/>'s.</remarks>
public partial class CheckTheFiles : UserControl
{
    public CheckTheFiles() => InitializeComponent();

    /// <summary>The check it offers. Handed over as the program starts.</summary>
    internal void Offer(CheckingTheFiles checking)
    {
        TheCheck.DataContext = checking;
        TheCheck.Visibility = Visibility.Visible;
    }

    private async void LookOrStop(object sender, RoutedEventArgs e) => await ((CheckingTheFiles)TheCheck.DataContext).LookOrStop();
}
