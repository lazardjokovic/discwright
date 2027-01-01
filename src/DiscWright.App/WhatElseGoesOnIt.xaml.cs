using DiscWright.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;
using Microsoft.Win32;

namespace DiscWright.App;

/// <summary>
/// Everything that goes on a disc and is not a game.
/// </summary>
/// <remarks>
/// <para>
/// It holds no decisions either. Every choice goes straight to
/// <see cref="MakeADisc"/>, which is also what the main window is bound to, so
/// closing this window needs no handing anything back: both are looking at the
/// same screen.
/// </para>
/// <para>
/// A picture is checked the moment it is picked rather than at build time. The
/// icon used to be checked when it was chosen and the background never was, so
/// a file Windows cannot decode sailed through the whole window and failed at
/// the end as "A generic error occurred in GDI+", which names no file.
/// </para>
/// </remarks>
public partial class WhatElseGoesOnIt : Window
{
    private readonly MakeADisc _screen;
    private readonly KeepingALook _keeping;

    public WhatElseGoesOnIt(MakeADisc screen)
    {
        _screen = screen;

        InitializeComponent();

        DataContext = screen;

        // Made here and not by the screen, which is never to grow: a look is
        // kept from the screen and put back on it through its own doors.
        _keeping = new KeepingALook(new LooksAsFiles(new WindowsImages()), LooksAsFiles.WhereLooksAreUsed, ALookOnTheScreen.Of(screen));
        WhatBecameOfTheLook.DataContext = _keeping;

        // What was said about a font the last time this was open was about
        // a choice made then.
        screen.Artwork.NothingIsSaidAboutAFont();

        // Drawn 700 tall, which is more than an older laptop has once the
        // taskbar has its share. What is in it scrolls, so shorter loses
        // nothing.
        OnThisScreen.NoTallerThanTheScreen(this);
    }

    /// <summary>
    /// Opened on a look that was dropped on the main window: put on, and what
    /// became of it said here, above everything it changed. It asks first when
    /// the menu has a look somebody chose.
    /// </summary>
    internal static void WearingTheLookFrom(string file, Window window, MakeADisc screen)
    {
        // Given its owner only when it is to be shown. The main window counts
        // what it owns to know whether something is open over it, and one
        // that was made and never shown was counted for good: after Leave the
        // menu alone, two buttons of the arranging page did nothing more.
        WhatElseGoesOnIt shown = new(screen);

        if (shown._keeping.WouldReplaceSomething
            && !WorthAsking.Ask(window, WhatTheWindowAsks.ToWearAnotherLook(System.IO.Path.GetFileName(file))))
        {
            shown.Close();
            return;
        }

        shown.Owner = window;
        shown._keeping.Use(file);
        shown.ShowDialog();
    }

    private void ChooseTheDiscIcon(object sender, RoutedEventArgs e) =>
        TakeAPicture("The icon the disc wears", path => _screen.Artwork.DiscIcon = path);

    private void ClearTheDiscIcon(object sender, RoutedEventArgs e) => _screen.Artwork.DiscIcon = null;

    private void ChooseTheBackground(object sender, RoutedEventArgs e) =>
        TakeAPicture("The picture the menu is drawn on", path => _screen.Artwork.Background = path);

    private void ClearTheBackground(object sender, RoutedEventArgs e) => _screen.Artwork.Background = null;

    // ---------------------------------------- the part of the picture kept
    //
    // Every sum is the screen's. This turns a pointer's travel into a
    // fraction of the frame, which is all the screen is ever told.

    private Point? _heldAt;

    private void TakeHoldOfThePicture(object sender, MouseButtonEventArgs e)
    {
        _heldAt = e.GetPosition(TheFrame);

        TheFrame.Focus();
        TheFrame.CaptureMouse();
        e.Handled = true;
    }

    private void DragThePicture(object sender, MouseEventArgs e)
    {
        if (_heldAt is not { } from || TheFrame.ActualWidth <= 0 || TheFrame.ActualHeight <= 0)
        {
            return;
        }

        Point now = e.GetPosition(TheFrame);

        _screen.Artwork.DragTheBackground(
            (now.X - from.X) / TheFrame.ActualWidth,
            (now.Y - from.Y) / TheFrame.ActualHeight);

        _heldAt = now;
    }

    private void LetGoOfThePicture(object sender, MouseButtonEventArgs e) => TheFrame.ReleaseMouseCapture();

    // Also when Windows takes the pointer away, a dialog opening or Alt and
    // Tab: without this the picture would go on following a pointer that is
    // no longer held down.
    private void ThePictureWasLetGo(object sender, MouseEventArgs e) => _heldAt = null;

    private void ZoomWithTheWheel(object sender, MouseWheelEventArgs e)
    {
        _screen.Artwork.BackgroundZoom += e.Delta > 0 ? 0.1 : -0.1;

        // Or the dialog scrolls under a pointer that is zooming.
        e.Handled = true;
    }

    private void NudgeThePicture(object sender, KeyEventArgs e)
    {
        // The arrows move the picture the way they point, as a drag does.
        const double AStep = 0.05;

        (double across, double down) = e.Key switch
        {
            Key.Left => (-AStep, 0.0),
            Key.Right => (AStep, 0.0),
            Key.Up => (0.0, -AStep),
            Key.Down => (0.0, AStep),
            _ => (0.0, 0.0),
        };

        if (across != 0 || down != 0)
        {
            _screen.Artwork.DragTheBackground(across, down);
            e.Handled = true;
        }
    }

    private void KeepTheMiddle(object sender, RoutedEventArgs e) => _screen.Artwork.KeepTheMiddleOfTheBackground();

    private void PickAColour(object sender, RoutedEventArgs e) =>
        _screen.Artwork.BackgroundColourText = (string)((FrameworkElement)sender).DataContext;

    private void PickAnInk(object sender, RoutedEventArgs e) =>
        _screen.Look.MenuInkText = (string)((FrameworkElement)sender).DataContext;

    // Windows' own colour dialog, over this one and starting at the colour
    // in the box. Cancelled, the box keeps what it had.
    private void PickAnyBackgroundColour(object sender, RoutedEventArgs e)
    {
        string? picked = DiscWright.Platform.WindowsColourDialog.Ask(
            new System.Windows.Interop.WindowInteropHelper(this).Handle, _screen.Artwork.BackgroundColourText);

        if (picked is not null)
        {
            _screen.Artwork.BackgroundColourText = picked;
        }
    }

    private void PickAnyInk(object sender, RoutedEventArgs e)
    {
        string? picked = DiscWright.Platform.WindowsColourDialog.Ask(
            new System.Windows.Interop.WindowInteropHelper(this).Handle, _screen.Look.MenuInkText);

        if (picked is not null)
        {
            _screen.Look.MenuInkText = picked;
        }
    }

    private void ChooseTheCover(object sender, RoutedEventArgs e) =>
        TakeAPicture("The picture for the printed cover", path => _screen.Artwork.Cover = path);

    private void ClearTheCover(object sender, RoutedEventArgs e) => _screen.Artwork.Cover = null;

    private void ChooseTheDiscFace(object sender, RoutedEventArgs e) =>
        TakeAPicture("The picture for the printed disc face", path => _screen.Artwork.DiscFace = path);

    private void ClearTheDiscFace(object sender, RoutedEventArgs e) => _screen.Artwork.DiscFace = null;

    private void ChooseTheMenuFont(object sender, RoutedEventArgs e) =>
        TakeAFile(
            "A font for the menu to be written in",
            AFontForTheMenu.ForThePicker,
            path =>
            {
                // Said now, with the reason, rather than a menu that turns
                // up on the disc in another face.
                if (_screen.Artwork.ThatFontIsUsable(path))
                {
                    _screen.Artwork.MenuFontFile = path;
                }
            });

    private void ClearTheMenuFont(object sender, RoutedEventArgs e) => _screen.Artwork.MenuFontFile = null;

    // ------------------------------------- the keys in the installed fonts
    //
    // Where a key goes is TypedIntoAList's. This chooses the row it says and
    // tells it whether the screen took the font.

    private readonly TypedIntoAList _typedIntoTheFonts = new();

    private DateTime _lastTypedIntoTheFonts;

    private void TypeInTheInstalledFonts(object sender, TextCompositionEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text) || char.IsControl(e.Text[0]))
        {
            return;
        }

        ComboBox list = (ComboBox)sender;
        DateTime now = DateTime.UtcNow;
        bool afterAPause = now - _lastTypedIntoTheFonts > TypedIntoAList.APause;

        _lastTypedIntoTheFonts = now;
        _typedIntoTheFonts.Typed(
            [.. _screen.Artwork.TheInstalledFontsFound.Select(each => each.Name)],
            list.SelectedIndex,
            e.Text,
            afterAPause,
            row => TheMenuTakes(list, row));
        e.Handled = true;
    }

    // Up and Down on the closed list. Open, the list's own way with them
    // stands, and so does Alt with Down, which opens it.
    private void StepThroughTheInstalledFonts(object sender, KeyEventArgs e)
    {
        ComboBox list = (ComboBox)sender;

        if (list.IsDropDownOpen || Keyboard.Modifiers != ModifierKeys.None || e.Key is not (Key.Down or Key.Up))
        {
            return;
        }

        TypedIntoAList.Stepped(
            _screen.Artwork.TheInstalledFontsFound.Count,
            list.SelectedIndex,
            e.Key == Key.Down ? 1 : -1,
            row => TheMenuTakes(list, row));
        e.Handled = true;
    }

    private bool TheMenuTakes(ComboBox list, int row)
    {
        list.SelectedIndex = row;

        return Equals(_screen.Artwork.TheInstalledFont, _screen.Artwork.TheInstalledFontsFound[row]);
    }

    // The list shows the font the menu wears and no other. A font that was
    // turned away stayed showing in it, over a menu that still wore the one
    // before: seen in the real window on 8 December 2026, with the screen
    // saying all along that the choice had not changed. Once this turn of
    // the window is over, because the list is still in the middle of
    // choosing when it says so. And by the row, not by the font: the window
    // wrote down that the list by then held the font worn and still showed
    // the row of the other, the 21st with the 6th's font.
    private void ShowTheFontTheMenuWears(object sender, SelectionChangedEventArgs e)
    {
        ComboBox list = (ComboBox)sender;

        Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            () =>
            {
                int worn = TheRowOfTheFontWorn();

                if (list.SelectedIndex != worn)
                {
                    list.SelectedIndex = worn;
                }
            });
    }

    // The same when the rows change under the list, as somebody types in the
    // box beside it. A list given new rows shows nothing chosen, and says
    // nothing about it when it showed nothing before, so the handler above
    // never hears. Seen in the real window on 8 December 2026: the box
    // emptied, every font back in the list, and the list blank over a menu
    // that wore Comic Sans MS.
    private void ShowTheFontWornAmongThoseFound(object sender, TextChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            () =>
            {
                int worn = TheRowOfTheFontWorn();

                if (TheListOfInstalledFonts.SelectedIndex != worn)
                {
                    TheListOfInstalledFonts.SelectedIndex = worn;
                }
            });
    }

    private int TheRowOfTheFontWorn()
    {
        AnInstalledFont? worn = _screen.Artwork.TheInstalledFont;
        // The rows the list has, which are the fonts found when somebody is
        // looking for one, and the font worn may not be among them.
        IReadOnlyList<AnInstalledFont> fonts = _screen.Artwork.TheInstalledFontsFound;

        for (int row = 0; worn is not null && row < fonts.Count; row++)
        {
            if (Equals(fonts[row], worn))
            {
                return row;
            }
        }

        return -1;
    }

    // The wheel over a closed list scrolls the window. A list that has the
    // keys takes the wheel for itself, so somebody who had just picked a
    // font and went to scroll on changed the font instead, a notch at a
    // time: measured in the real window on 8 December 2026. Open, a list
    // scrolls its own rows.
    private void TheWheelScrollsTheWindow(object sender, MouseWheelEventArgs e)
    {
        for (DependencyObject? at = e.OriginalSource as DependencyObject; at is not null; at = TheOneAbove(at))
        {
            if (at is ComboBox list)
            {
                if (!list.IsDropDownOpen)
                {
                    e.Handled = true;
                    WhatScrolls.RaiseEvent(
                        new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent });
                }

                return;
            }
        }
    }

    private static DependencyObject? TheOneAbove(DependencyObject at) =>
        (at is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(at) : null)
        ?? LogicalTreeHelper.GetParent(at);

    private void ChooseTheMusic(object sender, RoutedEventArgs e) =>
        TakeAFile(
            "What plays behind the menu",
            MusicForTheMenu.ForThePicker,
            path => _screen.MusicAndExtras.Music = path,
            SoundsOnDisk.WhatIsWrongWith);

    private void ClearTheMusic(object sender, RoutedEventArgs e) => _screen.MusicAndExtras.Music = null;

    private void ChooseTheMoveSound(object sender, RoutedEventArgs e) =>
        TakeAFile(
            "The sound of moving to another button",
            SoundsForTheMenu.ForThePicker,
            path => _screen.MusicAndExtras.MoveSound = path,
            SoundsOnDisk.WhatIsWrongWith);

    private void ClearTheMoveSound(object sender, RoutedEventArgs e) => _screen.MusicAndExtras.MoveSound = null;

    private void ChooseThePressSound(object sender, RoutedEventArgs e) =>
        TakeAFile(
            "The sound of pressing a button",
            SoundsForTheMenu.ForThePicker,
            path => _screen.MusicAndExtras.PressSound = path,
            SoundsOnDisk.WhatIsWrongWith);

    private void ClearThePressSound(object sender, RoutedEventArgs e) => _screen.MusicAndExtras.PressSound = null;

    private void ChooseTheManual(object sender, RoutedEventArgs e) =>
        TakeAFile(
            "The manual",
            AManual.ForThePicker,
            path => _screen.MusicAndExtras.Manual = path);

    private void ClearTheManual(object sender, RoutedEventArgs e) => _screen.MusicAndExtras.Manual = null;

    private void ChooseTheExtras(object sender, RoutedEventArgs e)
    {
        OpenFolderDialog asking = new() { Title = "A folder of extras to put on the disc" };

        if (asking.ShowDialog(this) == true)
        {
            _screen.MusicAndExtras.ExtrasFolder = asking.FolderName;
        }
    }

    private void ClearTheExtras(object sender, RoutedEventArgs e) => _screen.MusicAndExtras.ExtrasFolder = null;

    private void Done(object sender, RoutedEventArgs e) => Close();

    private void TakeAPicture(string title, Action<string> keep) =>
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

    private const string LooksForThePicker = "A DiscWright look (*.dwlook)|*.dwlook";

    private void KeepThisLook(object sender, RoutedEventArgs e)
    {
        SaveFileDialog asking = new()
        {
            Title = "Keep this look",
            Filter = LooksForThePicker,
            DefaultExt = ALookFile.Ending,
            AddExtension = true,
            FileName = "My look" + ALookFile.Ending
        };

        if (asking.ShowDialog(this) == true)
        {
            _keeping.Keep(asking.FileName);
        }
    }

    private void UseALook(object sender, RoutedEventArgs e) =>
        TakeAFile("Use a look", LooksForThePicker, _keeping.Use);

    private void UseALookThatComesWithIt(object sender, RoutedEventArgs e)
    {
        if (LooksThatComeWithIt.Ask(this) is (ALookThatComesWithIt look, bool onlyItsBorder))
        {
            // Written out beside the looks that were unpacked, and read back
            // through the door every look goes through.
            _keeping.UseOneThatComesWithIt(
                TheLooksThatComeWithIt.WrittenInto(look, System.IO.Path.Combine(LooksAsFiles.WhereLooksAreUsed, "that come with it")),
                look.Name,
                onlyItsBorder);
        }
    }

    private void TakeAFile(string title, string kinds, Action<string> keep, Func<string, Refusal?>? wrong = null)
    {
        OpenFileDialog asking = new()
        {
            Title = title,
            Filter = kinds,
            CheckFileExists = true
        };

        if (asking.ShowDialog(this) != true)
        {
            return;
        }

        if (wrong?.Invoke(asking.FileName) is Refusal refused)
        {
            ABoxThatSaysWhyNot.Show(this, refused);
            return;
        }

        keep(asking.FileName);
    }
}
