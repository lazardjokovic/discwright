using System.Diagnostics;
using System.Runtime.InteropServices;
using DiscWright.Machine;

namespace DiscWright.Platform;

/// <summary>
/// Opens the page a menu is arranged in: on the screen it was on, and with a
/// title bar in the page's own colour.
/// </summary>
/// <remarks>
/// <para>
/// The page is mshta's window and not ours, so it came with Windows' white
/// bar over a dark page, which the owner asked about on 29 December 2026.
/// Windows lets one program ask for another's bar to be dark, so this does.
/// The page is dark whichever theme DiscWright wears, and so is its bar.
/// </para>
/// <para>
/// Only that page. A preview of a menu keeps the bar it will have on a disc,
/// where nothing of ours is running to paint it.
/// </para>
/// </remarks>
public static class TheArrangingPagesWindow
{
    /// <summary>The colour behind the page's top row of tools, in editor.js.</summary>
    public static (byte Red, byte Green, byte Blue) Bar => (0x26, 0x2A, 0x31);

    /// <summary>Opens the page, and paints its bar as soon as it has one.</summary>
    public static Process? Opened(string page, Func<string, Process?> open)
    {
        WhereThePageWas.SayAScreenIsThere(WhereThePageWas.Kept, TheScreenMshtaSees.At);

        Process? started = open(page);

        // Somebody who chose a contrast theme chose the bar's colours too.
        if (started is not null && !System.Windows.SystemParameters.HighContrast)
        {
            int id = started.Id;
            _ = Task.Run(() => PaintWhenThere(id, TimeSpan.FromSeconds(15)));
        }

        return started;
    }

    /// <summary>
    /// Waits for the window and paints it, and says whether it did. Found
    /// before it is shown, so the white bar is not seen first.
    /// </summary>
    public static async Task<bool> PaintWhenThere(int process, TimeSpan patience)
    {
        long began = Stopwatch.GetTimestamp();

        while (Stopwatch.GetElapsedTime(began) < patience)
        {
            if (WindowOf(process) is nint window and not 0)
            {
                PaintingTheTitleBar.OfWindow(window, Bar.Red, Bar.Green, Bar.Blue);
                return true;
            }

            await Task.Delay(15).ConfigureAwait(false);
        }

        return false;
    }

    private static nint WindowOf(int process)
    {
        nint window = 0;

        while ((window = FindWindowEx(0, window, "HTML Application Host Window Class", null)) != 0)
        {
            _ = GetWindowThreadProcessId(window, out int owner);

            if (owner == process)
            {
                return window;
            }
        }

        return 0;
    }

    [DllImport("user32.dll", EntryPoint = "FindWindowExW", CharSet = CharSet.Unicode)]
    private static extern nint FindWindowEx(nint parent, nint after, string kind, string? title);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out int process);
}
