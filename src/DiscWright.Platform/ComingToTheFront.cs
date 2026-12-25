using System.Runtime.InteropServices;

namespace DiscWright.Platform;

/// <summary>
/// A window brought to the front from wherever it is: behind another, or down
/// on the taskbar.
/// </summary>
/// <remarks>
/// With a question open over it, it is the question that comes to the front.
/// The window behind one takes no clicks, and in front of it would look as if
/// DiscWright had stopped.
/// </remarks>
public static class ComingToTheFront
{
    private const int PutBackAsItWas = 9;

    /// <summary>Brings a window to the front, or whatever is open over it.</summary>
    public static void Bring(nint window)
    {
        if (IsIconic(window))
        {
            // As it was before, and so filling the screen if it did.
            _ = ShowWindow(window, PutBackAsItWas);
        }

        _ = SetForegroundWindow(GetLastActivePopup(window));
    }

    /// <summary>Whether a window takes clicks, which one with a question open over it does not.</summary>
    public static bool TakesClicks(nint window) => IsWindowEnabled(window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(nint window, int how);

    [DllImport("user32.dll")]
    private static extern nint GetLastActivePopup(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowEnabled(nint window);
}
