using System.Diagnostics;

namespace DiscWright.Platform;

/// <summary>
/// The preview windows this program opened, closed before the next ones open.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 15 November: preview, add more games, preview again,
/// and both windows were open, the first one now drawn from files the second
/// preview had just replaced. A preview is a question about the disc as it
/// stands, so the old answer goes when a new one is asked for.
/// </para>
/// <para>
/// Closed before the new preview is written, not after, because a menu still
/// playing its tune holds that file, and the folder the next preview empties
/// is the same folder.
/// </para>
/// <para>
/// Only the windows this program started. A menu somebody opened themselves,
/// from Start Here on a disc or a disc folder, is theirs and is never touched.
/// </para>
/// </remarks>
/// <param name="open">Opens a menu's window.</param>
/// <param name="openToArrange">Opens the page a menu is arranged in, when that takes more than opening it.</param>
public sealed class OnePreviewAtATime(Func<string, Process?> open, Func<string, Process?>? openToArrange = null)
{
    private readonly List<Process> _shown = [];

    /// <summary>The preview windows this program opened, through mshta as the disc does.</summary>
    public static OnePreviewAtATime WithMshta() =>
        new OnePreviewAtATime(ThroughMshta, page => TheArrangingPagesWindow.Opened(page, ThroughMshta))
            .GoingWhenTheProgramDoes(go => AppDomain.CurrentDomain.ProcessExit += (_, _) => go());

    private static Process? ThroughMshta(string menu) =>
        Process.Start(new ProcessStartInfo("mshta.exe", $"\"{menu}\"") { UseShellExecute = false });

    /// <summary>The same, with its windows closed when the program goes.</summary>
    /// <param name="whenTheProgramGoes">Handed what closes them, to call as the program ends.</param>
    /// <remarks>
    /// xniwo, 20 December 2026: DiscWright closed with the page a menu is
    /// arranged in still open. The page stayed, with nothing behind it to
    /// keep what was arranged or to check a picture, saying that Artwork
    /// "is opening" for ever. A preview stayed open the same way. They are
    /// this program's windows, and have nothing to stay for.
    /// </remarks>
    public OnePreviewAtATime GoingWhenTheProgramDoes(Action<Action> whenTheProgramGoes)
    {
        whenTheProgramGoes(CloseTheLast);

        return this;
    }

    /// <summary>How many of the windows opened last are still open.</summary>
    public int StillOpen => _shown.Count(each => !HasGone(each));

    /// <summary>Closes every preview window this program opened, and waits until each has gone.</summary>
    public void CloseTheLast()
    {
        foreach (Process shown in _shown)
        {
            try
            {
                if (!shown.HasExited)
                {
                    shown.Kill(entireProcessTree: true);
                    shown.WaitForExit(5000);
                }
            }
            catch (Exception gone) when (gone is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Closed by hand in the meantime, which is what was wanted.
            }
            finally
            {
                shown.Dispose();
            }
        }

        _shown.Clear();
    }

    /// <summary>
    /// Puts the windows opened last in front again. For the page a menu is
    /// arranged in, after it sent somebody to this program's own window and
    /// they have finished there: they are handed back where they came from.
    /// </summary>
    public void BringTheLastForward()
    {
        foreach (Process shown in _shown)
        {
            try
            {
                if (shown.HasExited)
                {
                    continue;
                }

                shown.Refresh();

                if (shown.MainWindowHandle != 0)
                {
                    _ = SetForegroundWindow(shown.MainWindowHandle);
                }
            }
            catch (Exception gone) when (gone is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Closed in the meantime.
            }
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint window);

    /// <summary>Opens one window for each menu, remembering them for the next time.</summary>
    /// <exception cref="System.ComponentModel.Win32Exception">Nothing would open them.</exception>
    public void Open(IEnumerable<string> menus)
    {
        foreach (string menu in menus)
        {
            if (open(menu) is Process started)
            {
                _shown.Add(started);
            }
        }
    }

    /// <summary>
    /// Opens one page and says when its window has gone, however it went:
    /// closed by hand, or closed here to make way for the next.
    /// </summary>
    /// <remarks>
    /// For the page a menu is arranged in, whose closing is when the window
    /// takes a last look at what was arranged. Remembered with the rest, so
    /// the next preview closes it like any other.
    /// </remarks>
    public void Open(string page, Action whenItHasGone)
    {
        if ((openToArrange ?? open)(page) is not Process started)
        {
            return;
        }

        _shown.Add(started);

        try
        {
            started.Exited += (_, _) => whenItHasGone();
            started.EnableRaisingEvents = true;
        }
        catch (InvalidOperationException)
        {
            // Gone before anybody could listen.
            whenItHasGone();
        }
    }

    private static bool HasGone(Process process)
    {
        try
        {
            return process.HasExited;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }
}
