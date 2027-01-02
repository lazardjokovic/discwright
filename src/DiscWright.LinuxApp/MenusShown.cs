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
/// one, so nothing of it can be left behind when DiscWright goes. A computer
/// without the web engine shows it in a tab of its browser.
/// </remarks>
/// <param name="desktop">What asks for a file when a page wants one.</param>
/// <param name="log">Told what broke in a page.</param>
/// <param name="main">DiscWright's own window, which a page may send somebody to.</param>
/// <param name="canShow">Whether there is a web engine here to show a menu in a window with.</param>
internal sealed class MenusShown(IAskTheDesktop desktop, Action<string> log, Window main, Func<bool> canShow) : IDisposable
{
    private readonly PagesServed _served = new(log);
    private readonly Dictionary<int, IAMenuOnTheScreen> _open = [];

    // Far from any program's number: a page brings DiscWright forward by that.
    private int _last = 1_000_000_000;
    private bool _saidOfTheVideo;

    /// <summary>How many are open.</summary>
    public int StillOpen => _open.Count;

    /// <summary>The windows themselves, in the order they were opened.</summary>
    internal IReadOnlyList<AMenusWindow> Windows => [.. InOrder.OfType<AMenusWindow>()];

    private IAMenuOnTheScreen[] InOrder => [.. _open.OrderBy(each => each.Key).Select(each => each.Value)];

    public bool IsOpen(int which) => _open.ContainsKey(which);

    /// <summary>Opens one menu, and says which it is.</summary>
    /// <param name="menu">The page, as it was written for the disc.</param>
    /// <param name="whenItHasGone">Told when its window has gone, however it went.</param>
    /// <exception cref="InvalidOperationException">Nothing here can show it.</exception>
    public async Task<int> Open(string menu, Action? whenItHasGone = null)
    {
        // The disc's own folder, which the page's folder is in.
        string disc = Path.GetDirectoryName(Path.GetDirectoryName(menu)!)!;
        string kept = WhatDiscWrightKeeps.Folder;
        string icon = Path.Combine(disc, "AUTORUN", "menu.ico");

        AMenuForThisEngine.ItsWindow its = AMenuForThisEngine.WindowOf(File.ReadAllText(menu));
        WhatThePageMayTouch touch = new(disc, kept, LooksAsFiles.WhereLooksAreUsed);
        IAMenuOnTheScreen shown;
        Uri at;

        if (canShow())
        {
            AMenusWindow window = new(its, File.Exists(icon) ? icon : null);
            (shown, at) = (window, _served.Show(menu, touch, AnsweredBy(new WhatAMenuAsks(window, this, desktop))));
        }
        else
        {
            AMenuInATab tab = new(its, desktop);
            (shown, at) = (tab, _served.Show(menu, touch, AnsweredBy(new WhatATabAsks(tab, main, this, desktop)), tab.Tab));
        }

        int which = ++_last;
        _open[which] = shown;

        shown.Closed += (_, _) =>
        {
            _open.Remove(which);
            _served.LetGo(at);
            whenItHasGone?.Invoke();
        };

        if (!await shown.Open(at))
        {
            shown.Close();
            throw new InvalidOperationException("Nothing here can show a menu.");
        }

        return which;

        WhatThePageAsks AnsweredBy(IAmThePagesWindow window) => new(touch, window, Path.GetDirectoryName(kept)!);
    }

    /// <summary>Opens the page a menu is arranged in, where it was when a screen is still there.</summary>
    public async Task OpenToArrange(string page, Action whenItHasGone)
    {
        WhereThePageWas.SayAScreenIsThere(WhereThePageWas.Kept, TheRoomAt);
        await Open(page, whenItHasGone);
    }

    public void Close(int which)
    {
        if (_open.TryGetValue(which, out IAMenuOnTheScreen? menu))
        {
            menu.Close();
        }
    }

    public void CloseTheLast()
    {
        foreach (IAMenuOnTheScreen menu in InOrder)
        {
            menu.Close();
        }
    }

    /// <summary>Puts those still open in front again, the last one foremost.</summary>
    public void BringTheLastForward()
    {
        foreach (IAMenuOnTheScreen menu in InOrder)
        {
            menu.BringForward();
        }
    }

    /// <summary>One of these in front, or DiscWright itself for any other number.</summary>
    public void BringForward(int which)
    {
        if (_open.TryGetValue(which, out IAMenuOnTheScreen? menu))
        {
            menu.BringForward();
            return;
        }

        if (main.WindowState == WindowState.Minimized)
        {
            main.WindowState = WindowState.Normal;
        }

        main.Activate();
    }

    /// <summary>
    /// Says why there is no video behind a menu. Once: it is this computer,
    /// and not the menu or the video, and is the same for the next one.
    /// </summary>
    public async void SayItHasNoVideo(Window over, string whatHelps)
    {
        if (!_saidOfTheVideo)
        {
            _saidOfTheVideo = true;
            await SayingSo.Tell(
                over,
                "This computer cannot play the video behind the menu",
                "The video goes on the disc and plays on a Windows PC. Here the menu shows its background instead. " + whatHelps);
        }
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
