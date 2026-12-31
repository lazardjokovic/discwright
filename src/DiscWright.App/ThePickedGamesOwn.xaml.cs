using System.Windows;
using System.Windows.Controls;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// The links under the games list about the picked game: a manual, extras and
/// add-ons of its own.
/// </summary>
/// <remarks>
/// Its own file so that MainWindow gets smaller. It asks for the files and
/// hands them to the area, <c>Areas/AttachingToAGame</c>, through the screen
/// it sits on.
/// </remarks>
public partial class ThePickedGamesOwn : UserControl
{
    public ThePickedGamesOwn() => InitializeComponent();

    /// <summary>Which other games are versions of the picked one.</summary>
    private void AskAboutThePickedGamesVersions(object sender, RoutedEventArgs e)
    {
        if (DataContext is MakeADisc screen && Window.GetWindow(this) is Window owner)
        {
            OneButtonForSeveralWindow.Ask(owner, screen, screen.WhatIsSelected);
        }
    }

    /// <summary>A manual of the picked game's own, from anywhere on the machine.</summary>
    private void AddAManualToThePickedGame(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MakeADisc screen)
        {
            return;
        }

        Microsoft.Win32.OpenFileDialog asking = new()
        {
            Title = "The manual of " + screen.ThePickedGame,
            Filter = AManual.ForThePicker,
            Multiselect = true
        };

        if (asking.ShowDialog(Window.GetWindow(this)) == true)
        {
            screen.Attaching.AddTheGamesOwn(asking.FileNames, GameExtraKind.Manual);
        }
    }

    /// <summary>
    /// Add-ons of the picked game, from anywhere on the machine: the
    /// installers, each of which brings the parts beside it.
    /// </summary>
    private void AttachAnAddOnToThePickedGame(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MakeADisc screen)
        {
            return;
        }

        Microsoft.Win32.OpenFileDialog asking = new()
        {
            Title = "An add-on of " + screen.ThePickedGame + ": a DLC, a patch, a mod",
            Filter = "Something that installs|*.exe;*.msi|Anything|*.*",
            Multiselect = true
        };

        if (asking.ShowDialog(Window.GetWindow(this)) == true)
        {
            screen.Attaching.AttachToThePickedGame(asking.FileNames);
        }
    }

    /// <summary>
    /// Extras of the picked game's own: a folder, going on whole, the way an
    /// artbook or a folder of maps is kept.
    /// </summary>
    /// <remarks>
    /// One folder at a time, and the link pressed again for the next. It
    /// offered several at once until the by-hand pass on 2026-11-14 found
    /// Windows' folder picker refusing exactly that: two folders picked and
    /// Select Folder answered "The folder name is not valid" and added
    /// nothing, whatever the names were and however Select Folder was
    /// pressed. Somebody would have met that with their own artbook.
    /// </remarks>
    private void AddExtrasToThePickedGame(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MakeADisc screen)
        {
            return;
        }

        Microsoft.Win32.OpenFolderDialog asking = new()
        {
            Title = "An extra of " + screen.ThePickedGame + ", one folder at a time"
        };

        if (asking.ShowDialog(Window.GetWindow(this)) == true)
        {
            screen.Attaching.AddTheGamesOwn([asking.FolderName], GameExtraKind.Extra);
        }
    }

    /// <summary>
    /// A patch of the picked game that is a folder of files, one folder at a
    /// time as extras are, and in a box why when that folder will not do.
    /// </summary>
    private void AddAPatchToThePickedGame(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MakeADisc screen)
        {
            return;
        }

        Microsoft.Win32.OpenFolderDialog asking = new()
        {
            Title = "A patch of " + screen.ThePickedGame + ": the folder of its files, one patch at a time"
        };

        if (asking.ShowDialog(Window.GetWindow(this)) == true
            && screen.Attaching.AddAPatchOfFiles(asking.FolderName) is Refusal refused)
        {
            MessageBox.Show(
                Window.GetWindow(this),
                $"{refused.Headline}\n\n{refused.Because}",
                "DiscWright",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
