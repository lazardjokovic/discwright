using System.Runtime.InteropServices;

using Avalonia.Controls;

using DiscWright.Linux.ThePage;

namespace DiscWright.LinuxApp;

/// <summary>A window that is not a rectangle: only these pieces of it are there, to be seen and to be pressed.</summary>
/// <remarks>
/// The X server does it, which has been able to since 1989. The toolkit has
/// no word for it. Under Wayland these windows are X windows too, and the
/// desktop asks for their shape there.
/// </remarks>
internal static class CutToAShape
{
    private const int TheWholeWindow = 0;
    private const int InPlaceOfTheLast = 0;
    private const int InNoOrder = 0;

    /// <summary>Says whether it was done. Where it was not, the menu is the same menu in a square window.</summary>
    public static bool Cut(Window window, TheShapeOfAWindow shape)
    {
        if (window.TryGetPlatformHandle() is not { HandleDescriptor: "XID" } handle)
        {
            return false;
        }

        // As big as it was asked to be. It may still be on its way there.
        IReadOnlyList<APieceOfAWindow>? kept = shape.KeptOf(
            (int)Math.Round(window.Width * window.RenderScaling), (int)Math.Round(window.Height * window.RenderScaling));

        // Nothing left of it would be a menu nobody can see or close.
        if (kept is not { Count: > 0 })
        {
            return false;
        }

        AnXRectangle[] pieces = [.. kept.Select(each => new AnXRectangle((short)each.Left, (short)each.Top, (ushort)each.Wide, (ushort)each.High))];

        try
        {
            nint display = XOpenDisplay(0);

            if (display == 0)
            {
                return false;
            }

            XShapeCombineRectangles(display, handle.Handle, TheWholeWindow, 0, 0, pieces, pieces.Length, InPlaceOfTheLast, InNoOrder);
            _ = XCloseDisplay(display);

            return true;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct AnXRectangle(short X, short Y, ushort Wide, ushort High);

    [DllImport("libX11.so.6")]
    private static extern nint XOpenDisplay(nint which);

    [DllImport("libX11.so.6")]
    private static extern int XCloseDisplay(nint display);

    [DllImport("libXext.so.6")]
    private static extern void XShapeCombineRectangles(
        nint display, nint window, int kind, int left, int top, [In] AnXRectangle[] pieces, int count, int how, int order);
}
