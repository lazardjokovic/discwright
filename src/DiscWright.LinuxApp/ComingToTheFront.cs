using System.Runtime.InteropServices;

using Avalonia.Controls;

namespace DiscWright.LinuxApp;

/// <summary>
/// A window brought to the front from wherever it is: behind another, or put
/// away. The twin of the one in DiscWright.Platform.
/// </summary>
/// <remarks>
/// <para>
/// With a question open over it, it is the question that comes to the front.
/// </para>
/// <para>
/// A desktop keeps programs from pushing themselves in front of what somebody
/// is doing, and only marks them in its bar. Here somebody did ask for it,
/// but from another program, which the desktop cannot see. So it is asked the
/// way a taskbar asks, which is for what somebody pressed. Tried on KDE, 2
/// January 2027: asked the toolkit's way the window stayed behind.
/// </para>
/// </remarks>
internal static class ComingToTheFront
{
    private const int AMessage = 33;
    private const int InPiecesOf32 = 32;
    private const nint AskedByATaskbar = 2;
    private const nint ToWhoeverMindsTheWindows = (1 << 19) | (1 << 20);

    internal static void Bring(Window window)
    {
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        Window front = window;

        while (front.OwnedWindows.Count > 0)
        {
            front = front.OwnedWindows[^1];
        }

        front.Activate();
        AskAsATaskbarDoes(front);
    }

    /// <summary>Whether a window takes clicks, which one with a question open over it does not.</summary>
    internal static bool TakesClicks(Window window) => window.OwnedWindows.Count == 0;

    private static void AskAsATaskbarDoes(Window window)
    {
        if (window.TryGetPlatformHandle() is not { HandleDescriptor: "XID" } handle)
        {
            return;
        }

        try
        {
            nint display = XOpenDisplay(0);

            if (display == 0)
            {
                return;
            }

            AnXMessage message = new()
            {
                Kind = AMessage,
                Window = handle.Handle,
                What = XInternAtom(display, "_NET_ACTIVE_WINDOW", false),
                Format = InPiecesOf32,
                Who = AskedByATaskbar,
            };

            _ = XSendEvent(display, XDefaultRootWindow(display), false, ToWhoeverMindsTheWindows, ref message);

            // Which sends it before it closes.
            _ = XCloseDisplay(display);
        }
        catch (DllNotFoundException)
        {
        }
    }

    /// <summary>A message as X has it, in the room X keeps for the biggest kind.</summary>
    [StructLayout(LayoutKind.Sequential, Size = 192)]
    private struct AnXMessage
    {
        public int Kind;
        public nuint Number;
        public int WasSent;
        public nint Display;
        public nint Window;
        public nint What;
        public int Format;
        public nint Who;
        public nint When;
        public nint From;
    }

    [DllImport("libX11.so.6")]
    private static extern nint XOpenDisplay(nint which);

    [DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(nint display);

    [DllImport("libX11.so.6")]
    private static extern nint XDefaultRootWindow(nint display);

    [DllImport("libX11.so.6", CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    private static extern nint XInternAtom(nint display, string name, [MarshalAs(UnmanagedType.Bool)] bool onlyIfThere);

    [DllImport("libX11.so.6")]
    private static extern int XSendEvent(nint display, nint window, [MarshalAs(UnmanagedType.Bool)] bool further, nint whom, ref AnXMessage message);
}
