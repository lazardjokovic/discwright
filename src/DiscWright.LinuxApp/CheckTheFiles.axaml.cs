using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>The link that checks whether every file is still there. What it finds is <see cref="CheckingTheFiles"/>'s.</summary>
public partial class CheckTheFiles : UserControl
{
    public CheckTheFiles() => InitializeComponent();

    /// <summary>What it presses. Handed over as the program starts.</summary>
    internal void Offer(CheckingTheFiles checking)
    {
        TheCheck.DataContext = checking;
        TheCheck.IsVisible = true;
    }

    private async void LookOrStop(object? sender, RoutedEventArgs e) => await ((CheckingTheFiles)TheCheck.DataContext!).LookOrStop();
}
