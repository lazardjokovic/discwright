using System.Globalization;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Interop;

using System.Threading.Tasks;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Platform;
using DiscWright.Staging;
using DiscWright.ViewModels;

using Microsoft.Win32;

namespace DiscWright.App;

/// <summary>
/// The main window, and nothing more than the window.
/// </summary>
/// <remarks>
/// <para>
/// Every method here is the same three steps: ask the operating system
/// something, hand the answer to <see cref="MakeADisc"/>, and let the bindings
/// catch up. There is no arithmetic, no judgement and no refusal wording in
/// this file, because none of that can be tested from here.
/// </para>
/// <para>
/// If this file starts deciding things, the decision has escaped to the one
/// place in the program where a test cannot reach it.
/// </para>
/// </remarks>
public partial class MainWindow : Window
{
    private readonly MakeADisc _screen;
    private readonly OnePreviewAtATime _previews = OnePreviewAtATime.WithMshta();

    public MainWindow(
        MakeADisc screen, GameFolderReader reader, IFileSystem disk, IWorkTheTray tray, ChoosingTheLook look)
    {
        _screen = screen;

        InitializeComponent();
        DataContext = screen;

        // Before it is shown, so it never appears at a size and then jumps.
        OnThisScreen.Fit(this);
        SourceInitialized += (_, _) => TakingAwayMaximise.From(new WindowInteropHelper(this).Handle);

        // The top line opens discs, and says before one takes the window.
        TheTopLine.Reader = reader;
        TheTopLine.Disk = disk;
        TheTopLine.Look = look;
        TheTopLine.AnotherDiscIsComing += (_, _) => LetGoOfThePageBeingArranged();

        // The list reads folders, and leaves the page a menu is shown or
        // arranged in to the window, which follows it.
        TheListOfGames.Reader = reader;
        TheListOfGames.Disk = disk;
        TheListOfGames.WantsToSeeTheMenu += PreviewTheMenu;
        TheListOfGames.WantsToArrangeTheMenu += ArrangeTheMenu;

        // The foot takes a way out to a box that is not on it, and shuts the
        // tray between the discs of a set.
        TheFoot.Tray = tray;
        TheFoot.WantsAFolder += (_, _) => TheDiscItself.ChooseWhereItGoes(this, new RoutedEventArgs());
        TheFoot.WantsAName += (_, _) => TheDiscItself.PutTheCursorOnTheName();
    }

    /// <summary>
    /// Opens the window for everything that is not a game.
    /// </summary>
    /// <summary>
    /// Everything that is not a game.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A picture is looked at the moment it is picked rather than at build
    /// time. The icon used to be checked when it was chosen and the background
    /// never was, so a file Windows cannot decode sailed through the whole
    /// window and failed at the end as "A generic error occurred in GDI+",
    /// which tells somebody nothing about which file is at fault.
    /// </para>
    /// <para>
    /// Cancelling leaves what was there. Choosing the same file again is how
    /// somebody confirms it, and there is a Clear beside nothing because the
    /// picker itself can be pointed at the thing they want instead.
    /// </para>
    /// </remarks>
    private void ChooseTheDiscIcon(object sender, RoutedEventArgs e) =>
        TakeAPicture("The icon the disc wears", path => _screen.Artwork.DiscIcon = path);

    private void ChooseTheBackground(object sender, RoutedEventArgs e) =>
        TakeAPicture("The picture the menu is drawn on", path => _screen.Artwork.Background = path);

    private void ChooseTheCover(object sender, RoutedEventArgs e) =>
        TakeAPicture("The picture for the printed cover", path => _screen.Artwork.Cover = path);

    private void ChooseTheDiscFace(object sender, RoutedEventArgs e) =>
        TakeAPicture("The picture for the printed disc face", path => _screen.Artwork.DiscFace = path);

    private void ChooseTheMusic(object sender, RoutedEventArgs e) =>
        TakeAFile(
            "What plays behind the menu",
            MusicForTheMenu.ForThePicker,
            path => _screen.MusicAndExtras.Music = path);

    private void ChooseTheManual(object sender, RoutedEventArgs e) =>
        TakeAFile(
            "The manual",
            AManual.ForThePicker,
            path => _screen.MusicAndExtras.Manual = path);

    private void ChooseTheExtras(object sender, RoutedEventArgs e)
    {
        OpenFolderDialog asking = new() { Title = "A folder of extras to put on the disc" };

        if (asking.ShowDialog(this) == true)
        {
            _screen.MusicAndExtras.ExtrasFolder = asking.FolderName;
        }
    }

    private void TakeAPicture(string title, Action<string> keep)
    {
        TakeAFile(
            title,
            "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.webp|Anything|*.*",
            path =>
            {
                // Said now, with the file named, rather than at the end of a
                // build in somebody else's words.
                if (_screen.Artwork.ThatPictureIsUsable(path))
                {
                    keep(path);
                }
            });
    }

    private void TakeAFile(string title, string kinds, Action<string> keep)
    {
        OpenFileDialog asking = new()
        {
            Title = title,
            Filter = kinds,
            CheckFileExists = true
        };

        if (asking.ShowDialog(this) == true)
        {
            keep(asking.FileName);
        }
    }

    /// <summary>
    /// What Windows sends when a drive gains or loses a disc.
    /// </summary>
    private const int ADeviceChanged = 0x0219;

    /// <summary>
    /// Starts listening for discs going in and coming out.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Windows says so, rather than this asking over and over. Polling optical
    /// drives spins them up, so a window that checked every few seconds would
    /// keep somebody's drive awake all day to answer a question nobody asked.
    /// </para>
    /// <para>
    /// The handle only exists once the window is on screen, which is why this
    /// is hooked here and not in the constructor.
    /// </para>
    /// </remarks>
    private async void ListenForDiscs(object sender, EventArgs e)
    {
        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            source.AddHook(WhenSomethingChanged);
        }

        await _screen.InTheDrives.LookAtTheDrives();
    }

    private IntPtr WhenSomethingChanged(IntPtr hwnd, int message, IntPtr big, IntPtr small, ref bool handled)
    {
        if (message == ADeviceChanged)
        {
            // Not handled: this is listening in, and the rest of Windows is
            // still entitled to hear about it. Not waited for either, because
            // this is Windows' thread and it wants it back.
            _ = _screen.InTheDrives.LookAtTheDrives();
        }

        return IntPtr.Zero;
    }

    /// <summary>
    /// Writes the menu this disc would get and opens it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Somewhere temporary, and one folder per project rather than one per
    /// press. A preview left in somebody's output folder is a file they
    /// have to wonder about later, and a folder stamped with the time is a
    /// new one every press that nothing ever removes: twenty eight of them
    /// had collected in three days before this was changed.
    /// </para>
    /// <para>
    /// The objection to reusing one was that a preview which refuses to plan
    /// would leave the last one sitting there looking like an answer. That is
    /// why the folder is emptied before the plan is attempted rather than
    /// after it succeeds, so a refusal leaves nothing behind to be mistaken
    /// for this one.
    /// </para>
    /// <para>
    /// Opened with mshta, which is what the disc itself uses, so what is on
    /// screen is the thing that would be on the disc rather than an
    /// approximation of it in a browser.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Opens the menu this project would get in the page it is arranged in,
    /// and takes what was arranged into the project when that page closes.
    /// </summary>
    /// <remarks>
    /// The prototype of December 2026. The page keeps every change in a file
    /// beside itself as it is made, so nothing here waits on a Save: when the
    /// page's window has gone the file is read, once, and the design in it is
    /// the project's. Read on this window's own thread, because the project
    /// is its.
    /// </remarks>
    private void ArrangeTheMenu(object sender, RoutedEventArgs e)
    {
        string into = Path.Combine(
            Path.GetTempPath(),
            WhereAPreviewGoes.TheFolderTheyAllGoIn,
            _screen.Preview.WhereAPreviewWouldGo);

        // What an earlier page arranged is taken before its folder is emptied.
        StopFollowingWhatIsArranged();
        _previews.CloseTheLast();

        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        string? page;

        try
        {
            page = _screen.Preview.ArrangeTheMenu(into);
        }
        finally
        {
            System.Windows.Input.Mouse.OverrideCursor = null;
        }

        if (_screen.Work.ItWentWrong is Refusal refusal)
        {
            Explain(refusal);
            return;
        }

        if (page is null || !File.Exists(page))
        {
            return;
        }

        Arranged ??= AnsweringThePage.For(this, _screen, _previews, new WhatThePageSays(_screen), () => TheDiscItself.WhatElseGoesOnIt(this, e), () => ArrangeTheMenu(this, e));
        Arranged.Follow(Path.Combine(Path.GetDirectoryName(page)!, DiscWright.Core.MenuDesign.FileName));

        int thisTime = ++_timesArranged;

        try
        {
            // Through the one that remembers every preview's window, so the
            // next preview closes this one like any other.
            _previews.Open(page, () => Dispatcher.BeginInvoke(() =>
            {
                // Its window has gone. Unless another has been opened since,
                // which is then the one being followed.
                if (thisTime == _timesArranged)
                {
                    StopFollowingWhatIsArranged();
                }
            }));
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            StopFollowingWhatIsArranged();

            MessageBox.Show(
                this,
                "The menu was written but nothing would open it to be arranged. It is in:"
                    + Environment.NewLine + Environment.NewLine + into,
                "DiscWright",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            return;
        }

        _whileArranging ??= new System.Windows.Threading.DispatcherTimer(
            TimeSpan.FromMilliseconds(700),
            System.Windows.Threading.DispatcherPriority.Background,
            (_, _) => Arranged?.Look(),
            Dispatcher);

        _whileArranging.Start();
    }

    /// <summary>
    /// What follows the file the page being arranged saves into, and hands
    /// each change to the project. Made the first time a menu is arranged.
    /// </summary>
    internal WhatIsBeingArranged? Arranged { get; private set; }

    /// <summary>How many times a menu has been opened to arrange, to tell the last one's closing from an earlier one's.</summary>
    private int _timesArranged;

    /// <summary>When to look: now and then while the page is open. Looking is <see cref="WhatIsBeingArranged"/>'s.</summary>
    private System.Windows.Threading.DispatcherTimer? _whileArranging;

    /// <summary>One last look, and no more: before the folder it is in is emptied, and when the page has gone.</summary>
    private void StopFollowingWhatIsArranged()
    {
        Arranged?.Stop();
        _whileArranging?.Stop();
    }

    /// <summary>
    /// Stops following a page that is arranging the disc on the window and
    /// closes it, before another disc takes the window.
    /// </summary>
    /// <remarks>
    /// Left open, the page went on being followed, and the next thing saved
    /// in it was handed to whichever disc was on the window by then: one
    /// opened from a file, or an empty one after Start a new disc. Only when
    /// a page is being followed, so nobody who never arranges loses a preview
    /// they had open.
    /// </remarks>
    private void LetGoOfThePageBeingArranged()
    {
        if (Arranged is not { IsFollowing: true })
        {
            return;
        }

        StopFollowingWhatIsArranged();
        _previews.CloseTheLast();
    }

    private void PreviewTheMenu(object sender, RoutedEventArgs e)
    {
        string into = Path.Combine(
            Path.GetTempPath(),
            WhereAPreviewGoes.TheFolderTheyAllGoIn,
            _screen.Preview.WhereAPreviewWouldGo);

        // The last preview's windows go first: they show the disc as it was,
        // and one still playing its tune holds a file in the folder this
        // preview is about to empty (discwright#98, 15 November). And what
        // was being arranged is taken first, so this preview shows it.
        StopFollowingWhatIsArranged();
        _previews.CloseTheLast();

        // The pointer says it is working. A background that moves has each of
        // its pictures drawn first: xniwo's 64 took 3.4 seconds through this
        // button on 5 December 2026, and a window that sits that long with an
        // arrow on it looks as if the press was never heard.
        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;

        try
        {
            _screen.Preview.PreviewTheMenu(into);
        }
        finally
        {
            System.Windows.Input.Mouse.OverrideCursor = null;
        }

        if (_screen.Work.ItWentWrong is Refusal refusal)
        {
            Explain(refusal);
            return;
        }

        string[] menus = [.. _screen.Preview.ThePreviews.Where(File.Exists)];

        if (menus.Length == 0)
        {
            return;
        }

        // Asked of the screen, which knows whether these are a set or games
        // with a disc each, and says which: the two are not the same thing
        // to somebody choosing one window.
        //
        // A set asks before any window opens, the owner's design on
        // 2026-11-09: the windows land exactly on top of one another, and
        // every menu at once with no warning read to him as a bug. One
        // window, disc 1, is the likely answer, and the question says the
        // manual and the extras are on every disc, so one window misses
        // nothing of them.
        if (_screen.Preview.WhatThePreviewAsks(menus.Length) is AQuestion crowd && Ask(crowd))
        {
            menus = [menus[0]];
        }

        foreach (string where in menus)
        {
            try
            {
                _previews.Open([where]);
            }
            catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                MessageBox.Show(
                    this,
                    (menus.Length == 1 ? "The menu was written" : "The menus were written")
                        + " but nothing would open them. They are in:"
                        + Environment.NewLine + Environment.NewLine + into,
                    "DiscWright",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                return;
            }
        }
    }

    /// <summary>The log the app keeps, for the link that opens it.</summary>
    internal TheLogOnDisk? TheLog { init => TheTopLine.Log = value; }

    /// <summary>
    /// Asks a question the screen worded, and answers true for the likely one.
    /// </summary>
    /// <remarks>
    /// The words, which answer is the likely one, which throws something
    /// away and what closing it means are all the screen's, so a test can
    /// read them. Decided in here, two of these had the accent and Enter on
    /// the answer that walks away from a half-made set.
    /// </remarks>
    private bool Ask(AQuestion question) => WorthAsking.Ask(this, question);

    private void Explain(Refusal refusal) => ABoxThatSaysWhyNot.Show(this, refusal);
}
