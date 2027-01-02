using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.Core;
using DiscWright.Machine;

namespace DiscWright.LinuxApp;

/// <summary>The link under the name that opens the log, and beside it Get help.</summary>
public partial class TheLogsLink : UserControl
{
    public TheLogsLink() => InitializeComponent();

    /// <summary>The log the app keeps. Without one the link does nothing.</summary>
    internal TheLogOnDisk? Log { get; set; }

    /// <summary>What opens things. The window's, handed over as it opens.</summary>
    internal IAskTheDesktop Desktop { get; set; } = null!;

    /// <summary>Opens today's log, or the folder when today has nothing in it yet.</summary>
    private async void OpenTheLog(object? sender, RoutedEventArgs e)
    {
        if (Log is not TheLogOnDisk log)
        {
            return;
        }

        bool opened;

        try
        {
            Directory.CreateDirectory(log.Folder);
            opened = await Desktop.Open(File.Exists(log.Today) ? log.Today : log.Folder);
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            opened = false;
        }

        if (!opened && TopLevel.GetTopLevel(this) is Window window)
        {
            await SayingSo.Tell(window, "Nothing would open the log. It is in:", log.Folder);
        }
    }

    private async void GetHelp(object? sender, RoutedEventArgs e) =>
        await APageInTheBrowser.Open(this, Desktop, WhereHelpIs.Page);
}
