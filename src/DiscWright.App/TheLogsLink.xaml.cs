using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

using DiscWright.Platform;

namespace DiscWright.App;

/// <summary>
/// The link under the name that opens the log.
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
}
