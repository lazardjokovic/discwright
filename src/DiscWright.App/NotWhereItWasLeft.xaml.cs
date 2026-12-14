using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// What a project opened again named that did not come back, under the list:
/// the games not found, in red, and the amber line about the rest.
/// </summary>
/// <remarks>
/// Its own file so that MainWindow does not grow. It reads the screen it sits
/// on through the window's DataContext, and each red row through its own.
/// </remarks>
public partial class NotWhereItWasLeft : UserControl
{
    public NotWhereItWasLeft() => InitializeComponent();

    /// <summary>
    /// Hides the line until it says something else, as the window's other
    /// amber lines do. Its own copy, because a control's markup can only call
    /// into its own code.
    /// </summary>
    private void PutTheNoticeAside(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string which } && DataContext is MakeADisc screen)
        {
            screen.Notices.PutAside(which);
        }
    }

    /// <summary>
    /// Asks where the game is now, starting beside where it was, since a
    /// folder renamed or moved one level is the commonest case; and says in a
    /// box why, when that folder will not do, as adding a game does.
    /// </summary>
    private void FindIt(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: AGameNotFound missing } || DataContext is not MakeADisc screen)
        {
            return;
        }

        OpenFolderDialog asking = new() { Title = $"Where is {missing.Name} now?" };

        if (TheNearestFolderThereIs(missing.Folder) is string near)
        {
            asking.InitialDirectory = near;
        }

        if (asking.ShowDialog(Window.GetWindow(this)) != true)
        {
            return;
        }

        if (screen.Reopening.FindIt(missing, asking.FolderName) is Refusal refused)
        {
            MessageBox.Show(
                Window.GetWindow(this),
                refused.Because.Length == 0 ? refused.Headline : $"{refused.Headline}\n\n{refused.Because}",
                "DiscWright",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void LeaveTheRestOff(object sender, RoutedEventArgs e)
    {
        if (DataContext is MakeADisc screen)
        {
            screen.Reopening.LeaveTheRestOff();
        }
    }

    private void LeaveItOff(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: AGameNotFound missing } && DataContext is MakeADisc screen)
        {
            screen.Reopening.LeaveItOff(missing);
        }
    }

    /// <summary>
    /// The folder it was in, or the nearest one above it still there, or
    /// nothing when the whole drive has gone.
    /// </summary>
    private static string? TheNearestFolderThereIs(string folder)
    {
        for (string? at = Path.GetDirectoryName(folder.TrimEnd('\\', '/')); at is not null; at = Path.GetDirectoryName(at))
        {
            if (Directory.Exists(at))
            {
                return at;
            }
        }

        return null;
    }
}
