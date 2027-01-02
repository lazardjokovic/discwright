using Avalonia.Controls;

using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>The main window. It decides nothing, and every panel on it is bound to its own area.</summary>
public partial class MainWindow : Window
{
    public MainWindow(MakeADisc screen)
    {
        InitializeComponent();
        DataContext = screen;
    }
}
