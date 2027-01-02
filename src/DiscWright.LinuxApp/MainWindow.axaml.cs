using Avalonia.Controls;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>The main window. It decides nothing, and every panel on it is bound to its own area.</summary>
public partial class MainWindow : Window
{
    public MainWindow(
        MakeADisc screen, GameFolderReader reader, IFileSystem disk, ChoosingTheLook look, IAskTheDesktop desktop)
    {
        InitializeComponent();
        DataContext = screen;

        TheTopLine.Reader = reader;
        TheTopLine.Disk = disk;
        TheTopLine.Look = look;
        TheTopLine.Desktop = desktop;

        TheListOfGames.Reader = reader;
        TheListOfGames.Disk = disk;
        TheListOfGames.Desktop = desktop;

        TheDiscItself.Desktop = desktop;
    }
}
