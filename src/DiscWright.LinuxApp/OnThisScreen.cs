using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// Keeps a window on the screen it opens on. The twin of OnThisScreen in the
/// Windows app. How big is <see cref="FittingTheScreen"/>'s.
/// </summary>
/// <remarks>
/// A height here is without the title bar, which belongs to the desktop and is
/// there only once the window is, so room is left for one. Where a desktop
/// places its windows itself, which Wayland does, the place is only a wish.
/// </remarks>
internal static class OnThisScreen
{
    /// <summary>The tallest title bar of the desktops tried, and a little more.</summary>
    private const double ATitleBar = 40;

    /// <summary>Gives the window the size and the place it opens with. Before it is shown, so it never jumps.</summary>
    internal static void Fit(Window window)
    {
        if (TheScreen(window) is not Screen screen)
        {
            return;
        }

        FittingTheScreen.Fitted fitted = FittingTheScreen.In(
            (window.Width, window.Height), (window.MinWidth, window.MinHeight), TheRoomOn(screen));

        window.MinWidth = fitted.MinWidth;
        window.MinHeight = fitted.MinHeight;
        window.Width = fitted.Width;
        window.Height = fitted.Height;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Position = new PixelPoint((int)(fitted.Left * screen.Scaling), (int)(fitted.Top * screen.Scaling));
    }

    /// <summary>For a box whose place is over its owner: no larger than the screen its owner is on.</summary>
    internal static void NoLargerThanTheScreen(Window dialog, Window owner)
    {
        if (TheScreen(owner) is Screen screen)
        {
            FittingTheScreen.Room room = TheRoomOn(screen);
            dialog.MaxHeight = room.Height;
            dialog.MaxWidth = room.Width;
        }
    }

    private static Screen? TheScreen(Window window) =>
        window.Screens.ScreenFromWindow(window) ?? window.Screens.Primary ?? (window.Screens.All is [Screen first, ..] ? first : null);

    private static FittingTheScreen.Room TheRoomOn(Screen screen) =>
        new(
            screen.WorkingArea.X / screen.Scaling,
            screen.WorkingArea.Y / screen.Scaling,
            screen.WorkingArea.Width / screen.Scaling,
            (screen.WorkingArea.Height / screen.Scaling) - ATitleBar);
}
