using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

using DiscWright.Core;
using DiscWright.Platform;

namespace DiscWright.App;

/// <summary>
/// The link under the name that opens the log, and beside it Get help.
/// </summary>
/// <remarks>
/// Taken out of the main window on 28 December 2026 as it was, with nothing it
/// does changed.
/// </remarks>
public partial class TheLogsLink : UserControl
{
    public TheLogsLink() => InitializeComponent();

    /// <summary>The log the app keeps. Without one the link does nothing.</summary>
    internal TheLogOnDisk? Log { get; set; }

    /// <summary>
    /// Opens today's log, or the folder when today has nothing in it yet.
    /// </summary>
    private void OpenTheLog(object sender, RoutedEventArgs e)
    {
        if (Log is not TheLogOnDisk log)
        {
            return;
        }

        string target = File.Exists(log.Today) ? log.Today : log.Folder;

        try
        {
            Directory.CreateDirectory(log.Folder);
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or InvalidOperationException
            or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                Window.GetWindow(this)!,
                "Nothing would open the log. It is in:" + Environment.NewLine + Environment.NewLine + log.Folder,
                "DiscWright",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    /// <summary>
    /// Opens the Contact page in the browser. A browser that will not open is
    /// not worth losing the address over, so it is said instead.
    /// </summary>
    private void GetHelp(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(WhereHelpIs.Page) { UseShellExecute = true });
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(
                Window.GetWindow(this)!,
                "No browser would open. The page is:" + Environment.NewLine + Environment.NewLine + WhereHelpIs.Page,
                "DiscWright",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
