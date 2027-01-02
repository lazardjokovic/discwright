using Avalonia.Controls;

using DiscWright.Linux.ThePage;
using DiscWright.Machine;

namespace DiscWright.LinuxApp;

/// <summary>
/// The menus this program has on the screen, shut before the next ones open:
/// the twin of OnePreviewAtATime in the Windows app, which says why.
/// </summary>
/// <remarks>
/// There every menu is a program of its own. Here each is a window of this
/// one, so nothing of it can be left behind when DiscWright goes.
/// </remarks>
/// <param name="desktop">What asks for a file when a page wants one.</param>
/// <param name="log">Told what broke in a page.</param>
/// <param name="main">DiscWright's own window, which a page may send somebody to.</param>
/// <param name="canShow">Whether there is anything here to show a menu with.</param>
internal sealed class MenusShown(IAskTheDesktop desktop, Action<string> log, Window main, Func<bool> canShow) : IDisposable
{
    private readonly PagesServed _served = new(log);
    private readonly Dictionary<int, AMenusWindow> _open = [];

    // Far from any program's number: a page brings DiscWright forward by that.
    private int _last = 1_000_000_000;

    /// <summary>How many are open.</summary>
    public int StillOpen => _open.Count;

    /// <summary>The windows themselves, in the order they were opened.</summary>
    internal IReadOnlyList<AMenusWindow> Windows => [.. _open.OrderBy(each => each.Key).Select(each => each.Value)];

    public bool IsOpen(int which) => _open.ContainsKey(which);

    /// <summary>Opens one menu, and says which it is.</summary>
    /// <param name="menu">The page, as it was written for the disc.</param>
    /// <param name="whenItHasGone">Told when its window has gone, however it went.</param>
    /// <exception cref="InvalidOperationException">Nothing here can show it.</exception>
    public int Open(string menu, Action? whenItHasGone = null)
    {
        if (!canShow())
        {
            throw new InvalidOperationException("There is no web engine here.");
        }

        // The disc's own folder, which the page's folder is in.
        string disc = Path.GetDirectoryName(Path.GetDirectoryName(menu)!)!;
        string kept = WhatDiscWrightKeeps.Folder;
        string icon = Path.Combine(disc, "AUTORUN", "menu.ico");

        AMenusWindow window = new(AMenuForThisEngine.WindowOf(File.ReadAllText(menu)), File.Exists(icon) ? icon : null);
        WhatThePageMayTouch touch = new(disc, kept, LooksAsFiles.WhereLooksAreUsed);
        Uri at = _served.Show(menu, touch, new WhatThePageAsks(touch, new WhatAMenuAsks(window, this, desktop), Path.GetDirectoryName(kept)!));

        int which = ++_last;
        _open[which] = window;

        window.Closed += (_, _) =>
        {
            _open.Remove(which);
            _served.LetGo(at);
            whenItHasGone?.Invoke();
        };

        window.Page = at;
        window.Show();

        return which;
    }

    /// <summary>Opens the page a menu is arranged in, where it was when a screen is still there.</summary>
    public void OpenToArrange(string page, Action whenItHasGone)
    {
        WhereThePageWas.SayAScreenIsThere(WhereThePageWas.Kept, TheRoomAt);
        Open(page, whenItHasGone);
    }

    public void Close(int which)
    {
        if (_open.TryGetValue(which, out AMenusWindow? window))
        {
            window.Close();
        }
    }

    public void CloseTheLast()
    {
        foreach (AMenusWindow window in Windows)
        {
            window.Close();
        }
    }

    /// <summary>Puts those still open in front again, the last one foremost.</summary>
    public void BringTheLastForward()
    {
        foreach (AMenusWindow window in Windows)
        {
            window.BringForward();
        }
    }

    /// <summary>One of these in front, or DiscWright itself for any other number.</summary>
    public void BringForward(int which)
    {
        if (_open.TryGetValue(which, out AMenusWindow? window))
        {
            window.BringForward();
            return;
        }

        if (main.WindowState == WindowState.Minimized)
        {
            main.WindowState = WindowState.Normal;
        }

        main.Activate();
    }

    public void Dispose()
    {
        CloseTheLast();
        _served.Dispose();
    }

    private WhereThePageWas.Room? TheRoomAt(int x, int y) =>
        main.Screens.ScreenFromPoint(new Avalonia.PixelPoint(x, y)) is { } screen
            ? new(screen.WorkingArea.X, screen.WorkingArea.Y, screen.WorkingArea.Right, screen.WorkingArea.Bottom)
            : null;
}
