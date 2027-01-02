using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;

using DiscWright.Linux.ThePage;

namespace DiscWright.LinuxApp;

/// <summary>
/// The window a menu is shown in, or the page it is arranged in. On Windows
/// that is mshta's, and nothing of DiscWright's.
/// </summary>
/// <remarks>
/// It is as the page's first lines say: with a bar or without, and with a
/// button to make it bigger or without. How big it is and where it stands the
/// page says itself, as on Windows.
/// </remarks>
internal sealed class AMenusWindow : Window, IAMenuOnTheScreen
{
    /// <summary>What Windows says of a window that is put away, and what the page looks for.</summary>
    private const int FarOffTheScreen = -32000;

    /// <summary>The colour behind both pages, so that neither begins with a white flash.</summary>
    private static readonly IBrush Behind = new SolidColorBrush(Color.FromRgb(0x26, 0x2A, 0x31));

    private readonly NativeWebView _view = TheWebEngine.View();

    public AMenusWindow(AMenuForThisEngine.ItsWindow its, string? icon)
    {
        Title = its.Title;
        Background = Behind;
        Content = _view;
        CanResize = its.MayBeMadeBigger;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        (Width, Height) = its.MayBeMadeBigger ? (1080, 600) : (760, 480);

        if (!its.HasABar)
        {
            WindowDecorations = WindowDecorations.None;
        }

        if (icon is not null)
        {
            Icon = new WindowIcon(icon);
        }

        _view.Background = Behind;

        // The keys go to the page, which has Esc, the arrows and Ctrl+Z.
        Activated += (_, _) => _view.Focus(NavigationMethod.Unspecified);
    }

    /// <summary>What it shows.</summary>
    public Uri? Page => _view.Source;

    public Task<bool> Open(Uri page)
    {
        _view.Source = page;
        Show();

        return Task.FromResult(true);
    }

    /// <summary>What the page answers to a line of script, for a test.</summary>
    internal Task<string?> Says(string script) => _view.InvokeScript(script);

    /// <summary>The screen this window is on, in real points.</summary>
    public TheScreen ItsScreen()
    {
        Screen? on = Screens.ScreenFromWindow(this) ?? Screens.Primary;

        return on is null
            ? new TheScreen(1024, 768, 1024, 768, 1)
            : new TheScreen(on.Bounds.Width, on.Bounds.Height, on.WorkingArea.Width, on.WorkingArea.Height, on.Scaling);
    }

    public (int Left, int Top) Place =>
        WindowState == WindowState.Minimized ? (FarOffTheScreen, FarOffTheScreen) : (Position.X, Position.Y);

    /// <summary>As big as this inside its frame, in real points.</summary>
    public void Resize(int wide, int high)
    {
        // Made as big as the screen by its button, it goes back first.
        WindowState = WindowState.Normal;
        Width = wide / RenderScaling;
        Height = high / RenderScaling;
    }

    public void MoveTo(int left, int top) => Position = new PixelPoint(left, top);

    public void BringForward()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }
}
