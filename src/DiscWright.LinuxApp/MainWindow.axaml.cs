using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>The main window. It decides nothing, and every panel on it is bound to its own area.</summary>
public partial class MainWindow : Window
{
    public MainWindow(
        MakeADisc screen, GameFolderReader reader, IFileSystem disk, IWorkTheTray tray, ChoosingTheLook look, IAskTheDesktop desktop)
    {
        InitializeComponent();
        DataContext = screen;

        // Before it is shown, so it never appears at a size and then jumps.
        OnThisScreen.Fit(this);

        TheTopLine.Reader = reader;
        TheTopLine.Disk = disk;
        TheTopLine.Look = look;
        TheTopLine.Desktop = desktop;

        TheListOfGames.Reader = reader;
        TheListOfGames.Disk = disk;
        TheListOfGames.Desktop = desktop;

        TheDiscItself.Desktop = desktop;

        TheFoot.Tray = tray;
        TheFoot.Desktop = desktop;
        TheFoot.WantsAFolder += (_, _) => TheDiscItself.ChooseWhereItGoes(this, new RoutedEventArgs());
        TheFoot.WantsAName += (_, _) => TheDiscItself.PutTheCursorOnTheName();
    }

    /// <summary>What is in the drives as it opens. Hearing of a disc put in later comes with the drives.</summary>
    private async void ListenForDiscs(object? sender, RoutedEventArgs e) =>
        await ((MakeADisc)DataContext!).InTheDrives.LookAtTheDrives();
}
