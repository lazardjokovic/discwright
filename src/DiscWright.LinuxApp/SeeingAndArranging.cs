using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;

using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// The two buttons that show the menu: seeing it, and arranging it with this
/// window following what is arranged. In the Windows app this is part of
/// MainWindow, which says more about each step.
/// </summary>
internal sealed class SeeingAndArranging
{
    /// <summary>How often a page that is open is looked at for something new.</summary>
    private static readonly TimeSpan NowAndThen = TimeSpan.FromMilliseconds(700);

    private readonly Window _window;
    private readonly MakeADisc _screen;
    private readonly Func<Task> _artwork;
    private readonly DispatcherTimer _whileArranging;
    private int _timesArranged;
    private bool _isWriting;

    /// <param name="window">The window the buttons are on.</param>
    /// <param name="screen">The disc on it.</param>
    /// <param name="shown">The menus that are open.</param>
    /// <param name="artwork">Opens Artwork, music and extras, and comes back when it is closed.</param>
    public SeeingAndArranging(Window window, MakeADisc screen, MenusShown shown, Func<Task> artwork)
    {
        (_window, _screen, Shown, _artwork) = (window, screen, shown, artwork);
        Arranged = AnsweringThePage.For(window, screen, shown, new WhatThePageSays(screen), artwork, Arrange);
        _whileArranging = new DispatcherTimer(NowAndThen, DispatcherPriority.Background, (_, _) => Arranged.Look());
        _whileArranging.Stop();
        window.Closed += (_, _) => shown.Dispose();
    }

    /// <summary>The menus that are open.</summary>
    public MenusShown Shown { get; }

    /// <summary>What follows the page being arranged and hands each change to the project.</summary>
    public WhatIsBeingArranged Arranged { get; }

    private string Into =>
        Path.Combine(Path.GetTempPath(), WhereAPreviewGoes.TheFolderTheyAllGoIn, _screen.Preview.WhereAPreviewWouldGo);

    /// <summary>Writes the menu this disc would get, and shows it.</summary>
    public async Task See()
    {
        string into = Into;

        if (!await Written(() => _screen.Preview.PreviewTheMenu(into)))
        {
            return;
        }

        string[] menus = [.. _screen.Preview.ThePreviews.Where(File.Exists)];

        // A set asks before any window opens, one or one for each disc.
        if (menus.Length > 0
            && _screen.Preview.WhatThePreviewAsks(menus.Length) is AQuestion crowd
            && await WorthAsking.Ask(_window, crowd))
        {
            menus = [menus[0]];
        }

        try
        {
            foreach (string menu in menus)
            {
                await Shown.Open(menu);
            }
        }
        catch (InvalidOperationException)
        {
            await SayingSo.Tell(
                _window,
                menus.Length == 1 ? "The menu was written but nothing would open it" : "The menus were written but nothing would open them",
                "They are in:" + Environment.NewLine + into);
        }
    }

    /// <summary>Writes the page this disc's menu is arranged in, shows it, and follows it.</summary>
    public async Task Arrange()
    {
        string into = Into;
        string? page = null;

        if (!await Written(() => page = _screen.Preview.ArrangeTheMenu(into)) || page is null || !File.Exists(page))
        {
            return;
        }

        Arranged.Follow(Path.Combine(Path.GetDirectoryName(page)!, MenuDesign.FileName));

        int thisTime = ++_timesArranged;

        try
        {
            await Shown.OpenToArrange(page, () =>
            {
                // Unless another has been opened since, which is then the one
                // being followed.
                if (thisTime == _timesArranged)
                {
                    StopFollowing();
                }
            });
        }
        catch (InvalidOperationException)
        {
            StopFollowing();
            await SayingSo.Tell(
                _window, "The menu was written but nothing would open it to be arranged", "It is in:" + Environment.NewLine + into);
            return;
        }

        // Let go again while a browser was being started for it.
        if (Arranged.IsFollowing && thisTime == _timesArranged)
        {
            _whileArranging.Start();
        }
    }

    /// <summary>
    /// Stops following a page that is arranging the disc on the window and
    /// shuts it, before another disc takes the window.
    /// </summary>
    public void LetGoOfThePage()
    {
        if (Arranged.IsFollowing)
        {
            StopFollowing();
            Shown.CloseTheLast();
        }
    }

    /// <summary>
    /// Shuts what is open, writes, and says what was wrong if anything was.
    /// What was being arranged is taken first, so this shows it.
    /// </summary>
    private async Task<bool> Written(Action write)
    {
        // Pressed again while the first is still being written.
        if (_isWriting)
        {
            return false;
        }

        _isWriting = true;
        StopFollowing();
        Shown.CloseTheLast();
        _window.Cursor = new Cursor(StandardCursorType.Wait);

        try
        {
            // The pointer has to be drawn before this thread is busy: a
            // background that moves has each of its pictures drawn first.
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            write();
        }
        finally
        {
            _window.Cursor = null;
            _isWriting = false;
        }

        if (_screen.Work.ItWentWrong is Refusal refusal)
        {
            await SayingSo.Explain(_window, refusal);
            return false;
        }

        return true;
    }

    private void StopFollowing()
    {
        Arranged.Stop();
        _whileArranging.Stop();
    }
}
