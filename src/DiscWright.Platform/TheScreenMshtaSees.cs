using System.Runtime.InteropServices;
using DiscWright.Machine;

namespace DiscWright.Platform;

/// <summary>Asks Windows which screen is at a point, for <see cref="WhereThePageWas"/>.</summary>
public static class TheScreenMshtaSees
{
    /// <summary>The room of the screen at that point, or null when none is there.</summary>
    /// <remarks>
    /// Asked the way mshta sees the screens. This program measures each screen
    /// at its own scaling and mshta measures them all at the main one's, so the
    /// same place has two names where the screens are scaled differently.
    /// </remarks>
    public static WhereThePageWas.Room? At(int x, int y)
    {
        nint before = SetThreadDpiAwarenessContext(AsMshtaSeesIt);

        try
        {
            nint screen = MonitorFromPoint(new Point { X = x, Y = y }, NoneIfNoneIsThere);
            MonitorInfo about = new() { Size = Marshal.SizeOf<MonitorInfo>() };

            return screen != 0 && GetMonitorInfo(screen, ref about) ? about.Work : null;
        }
        finally
        {
            if (before != 0)
            {
                _ = SetThreadDpiAwarenessContext(before);
            }
        }
    }

    private const nint AsMshtaSeesIt = -2;

    private const uint NoneIfNoneIsThere = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public WhereThePageWas.Room Whole;
        public WhereThePageWas.Room Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern nint SetThreadDpiAwarenessContext(nint context);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(Point at, uint otherwise);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint screen, ref MonitorInfo about);
}
