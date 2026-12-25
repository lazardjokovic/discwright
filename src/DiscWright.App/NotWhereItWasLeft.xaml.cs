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
    /// box why, when it is not in that folder, as adding a game does.
    /// </summary>
    private void FindIt(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: AGameNotFound missing } || DataContext is not MakeADisc screen)
        {
            return;
        }

        if (WhichFolder($"Where is {missing.Name} now? Its folder, or the one your games are in", missing) is string folder)
        {
            SayWhyNot(screen.Reopening.FindIt(
                missing, folder, LookingThroughThem, question => WorthAsking.Ask(Window.GetWindow(this), question)));
        }
    }

    /// <summary>The same for all of them at once, in the folder they were moved to.</summary>
    private void FindThemAll(object sender, RoutedEventArgs e)
    {
        if (DataContext is MakeADisc screen
            && screen.Reopening.NotFound.FirstOrDefault() is AGameNotFound first
            && WhichFolder("Which folder are your games in now?", first) is string folder)
        {
            SayWhyNot(screen.Reopening.FindThemAll(folder, LookingThroughThem));
        }
    }

    /// <summary>A drive of games takes a while to look through: said, counted, and able to be stopped.</summary>
    private IFileSystem? LookingThroughThem(IFileSystem disk, IReadOnlyList<string> folders) =>
        LookingThrough.Through(Window.GetWindow(this), disk, folders);

    private string? WhichFolder(string title, AGameNotFound nearWhere)
    {
        OpenFolderDialog asking = new() { Title = title };

        if (TheNearestFolderThereIs(nearWhere.Folder) is string near)
        {
            asking.InitialDirectory = near;
        }

        return asking.ShowDialog(Window.GetWindow(this)) == true ? asking.FolderName : null;
    }

    private void SayWhyNot(Refusal? refusal)
    {
        if (refusal is Refusal refused)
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
