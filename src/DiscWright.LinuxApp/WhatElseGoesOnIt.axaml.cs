using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.Machine;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// Everything that goes on a disc and is not a game. The twin of
/// WhatElseGoesOnIt in the Windows app, which says more about why.
/// </summary>
/// <remarks>
/// It holds no decisions. Every choice goes straight to the screen the main
/// window is bound to as well, so closing this hands nothing back.
/// </remarks>
public partial class WhatElseGoesOnIt : Window
{
    private readonly MakeADisc _screen;
    private readonly KeepingALook _keeping;
    private readonly IAskTheDesktop _desktop;

    internal WhatElseGoesOnIt(MakeADisc screen, IAskTheDesktop desktop, Window owner)
    {
        _screen = screen;
        _desktop = desktop;

        InitializeComponent();
        DataContext = screen;
        TheCoverLink.Desktop = desktop;

        // Made here and not by the screen, which is never to grow: a look is
        // kept from the screen and put back on it through its own doors.
        _keeping = new KeepingALook(new LooksAsFiles(new SkiaImages()), LooksAsFiles.WhereLooksAreUsed, ALookOnTheScreen.Of(screen));
        WhatBecameOfTheLook.DataContext = _keeping;

        // What was said about a font the last time this was open was about
        // a choice made then.
        screen.Artwork.NothingIsSaidAboutAFont();

        OnThisScreen.NoLargerThanTheScreen(this, owner);

        // Heard on the way down, before a list takes them for itself.
        AddHandler(PointerWheelChangedEvent, TheWheelScrollsTheWindow, RoutingStrategies.Tunnel);
        TheListOfInstalledFonts.AddHandler(TextInputEvent, TypeInTheInstalledFonts, RoutingStrategies.Tunnel);
        TheListOfInstalledFonts.AddHandler(KeyDownEvent, StepThroughTheInstalledFonts, RoutingStrategies.Tunnel);
    }

    /// <summary>
    /// Opened on a look that was dropped on the main window: put on, and what
    /// became of it said here, above everything it changed. It asks first when
    /// the menu has a look somebody chose.
    /// </summary>
    internal static async Task WearingTheLookFrom(string file, Window window, MakeADisc screen, IAskTheDesktop desktop)
    {
        WhatElseGoesOnIt shown = new(screen, desktop, window);

        if (shown._keeping.WouldReplaceSomething
            && !await WorthAsking.Ask(window, WhatTheWindowAsks.ToWearAnotherLook(Path.GetFileName(file))))
        {
            return;
        }

        shown._keeping.Use(file);
        await shown.ShowDialog(window);
    }

    private async void ChooseTheDiscIcon(object? sender, RoutedEventArgs e) =>
        await TakeAPicture("The icon the disc wears", path => _screen.Artwork.DiscIcon = path);

    private void ClearTheDiscIcon(object? sender, RoutedEventArgs e) => _screen.Artwork.DiscIcon = null;

    private async void ChooseTheBackground(object? sender, RoutedEventArgs e) =>
        await TakeAPicture("The picture the menu is drawn on", path => _screen.Artwork.Background = path);

    private void ClearTheBackground(object? sender, RoutedEventArgs e) => _screen.Artwork.Background = null;

    // ---------------------------------------- the part of the picture kept
    //
    // Every sum is the screen's. This turns a pointer's travel into a
    // fraction of the frame, which is all the screen is ever told.

    private Point? _heldAt;

    private void TakeHoldOfThePicture(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(TheFrame).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _heldAt = e.GetPosition(TheFrame);
        TheFrame.Focus();
        e.Pointer.Capture(TheFrame);
        e.Handled = true;
    }

    private void DragThePicture(object? sender, PointerEventArgs e)
    {
        if (_heldAt is not { } from || TheFrame.Bounds.Width <= 0 || TheFrame.Bounds.Height <= 0)
        {
            return;
        }

        Point now = e.GetPosition(TheFrame);

        _screen.Artwork.DragTheBackground(
            (now.X - from.X) / TheFrame.Bounds.Width,
            (now.Y - from.Y) / TheFrame.Bounds.Height);

        _heldAt = now;
    }

    private void LetGoOfThePicture(object? sender, PointerReleasedEventArgs e)
    {
        _heldAt = null;
        e.Pointer.Capture(null);
    }

    // Also when the desktop takes the pointer away: without this the picture
    // would go on following a pointer that is no longer held down.
    private void ThePictureWasLetGo(object? sender, PointerCaptureLostEventArgs e) => _heldAt = null;

    private void ZoomWithTheWheel(object? sender, PointerWheelEventArgs e)
    {
        if (e.Delta.Y != 0)
        {
            _screen.Artwork.BackgroundZoom += e.Delta.Y > 0 ? 0.1 : -0.1;
        }

        // Or the window scrolls under a pointer that is zooming.
        e.Handled = true;
    }

    private void NudgeThePicture(object? sender, KeyEventArgs e)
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

    private void KeepTheMiddle(object? sender, RoutedEventArgs e) => _screen.Artwork.KeepTheMiddleOfTheBackground();

    private void PickAColour(object? sender, RoutedEventArgs e) =>
        _screen.Artwork.BackgroundColourText = (string)((Control)sender!).DataContext!;

    private void PickAnInk(object? sender, RoutedEventArgs e) =>
        _screen.Look.MenuInkText = (string)((Control)sender!).DataContext!;

    // A colour picker, over this one and starting at the colour in the box.
    // Cancelled, the box keeps what it had.
    private async void PickAnyBackgroundColour(object? sender, RoutedEventArgs e)
    {
        if (await AnyColour.Ask(this, _screen.Artwork.BackgroundColourText) is string picked)
        {
            _screen.Artwork.BackgroundColourText = picked;
        }
    }

    private async void PickAnyInk(object? sender, RoutedEventArgs e)
    {
        if (await AnyColour.Ask(this, _screen.Look.MenuInkText) is string picked)
        {
            _screen.Look.MenuInkText = picked;
        }
    }

    private async void ChooseTheCover(object? sender, RoutedEventArgs e) =>
        await TakeAPicture("The picture for the printed cover", path => _screen.Artwork.Cover = path);

    private void ClearTheCover(object? sender, RoutedEventArgs e) => _screen.Artwork.Cover = null;

    private async void ChooseTheDiscFace(object? sender, RoutedEventArgs e) =>
        await TakeAPicture("The picture for the printed disc face", path => _screen.Artwork.DiscFace = path);

    private void ClearTheDiscFace(object? sender, RoutedEventArgs e) => _screen.Artwork.DiscFace = null;

    private async void ChooseTheMenuFont(object? sender, RoutedEventArgs e) =>
        await TakeAFile(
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

    private void ClearTheMenuFont(object? sender, RoutedEventArgs e) => _screen.Artwork.MenuFontFile = null;

    // ------------------------------------- the keys in the installed fonts
    //
    // Where a key goes is TypedIntoAList's. This chooses the row it says and
    // tells it whether the screen took the font.

    private readonly TypedIntoAList _typedIntoTheFonts = new();

    private DateTime _lastTypedIntoTheFonts;

    private void TypeInTheInstalledFonts(object? sender, TextInputEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Text) || char.IsControl(e.Text[0]))
        {
            return;
        }

        DateTime now = DateTime.UtcNow;
        bool afterAPause = now - _lastTypedIntoTheFonts > TypedIntoAList.APause;

        _lastTypedIntoTheFonts = now;
        _typedIntoTheFonts.Typed(
            [.. _screen.Artwork.TheInstalledFontsFound.Select(each => each.Name)],
            TheListOfInstalledFonts.SelectedIndex,
            e.Text,
            afterAPause,
            TheMenuTakes);
        e.Handled = true;
    }

    // Up and Down on the closed list. Open, the list's own way with them
    // stands, and so does Alt with Down, which opens it.
    private void StepThroughTheInstalledFonts(object? sender, KeyEventArgs e)
    {
        if (TheListOfInstalledFonts.IsDropDownOpen || e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.Down or Key.Up))
        {
            return;
        }

        TypedIntoAList.Stepped(
            _screen.Artwork.TheInstalledFontsFound.Count,
            TheListOfInstalledFonts.SelectedIndex,
            e.Key == Key.Down ? 1 : -1,
            TheMenuTakes);
        e.Handled = true;
    }

    private bool TheMenuTakes(int row)
    {
        TheListOfInstalledFonts.SelectedIndex = row;

        return Equals(_screen.Artwork.TheInstalledFont, _screen.Artwork.TheInstalledFontsFound[row]);
    }

    // The list shows the font the menu wears and no other, also when a font
    // was turned away, and when the rows change under it as somebody types in
    // the box beside it. Once this turn of the window is over, because the
    // list is still in the middle of choosing when it says so.
    private void ShowTheFontTheMenuWears(object? sender, SelectionChangedEventArgs e) => ShowTheFontWorn();

    private void ShowTheFontWornAmongThoseFound(object? sender, TextChangedEventArgs e) => ShowTheFontWorn();

    private void ShowTheFontWorn() => Dispatcher.UIThread.Post(
        () =>
        {
            int worn = _screen.Artwork.TheInstalledFont is AnInstalledFont font
                ? _screen.Artwork.TheInstalledFontsFound.ToList().IndexOf(font)
                : -1;

            if (TheListOfInstalledFonts.SelectedIndex != worn)
            {
                TheListOfInstalledFonts.SelectedIndex = worn;
            }
        },
        DispatcherPriority.Input);

    // The wheel over a closed list scrolls the window. A list that has the
    // keys takes the wheel for itself, so somebody who had just picked a font
    // and went to scroll on would change the font instead. Open, a list
    // scrolls its own rows.
    private void TheWheelScrollsTheWindow(object? sender, PointerWheelEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<ComboBox>(includeSelf: true) is { IsDropDownOpen: false })
        {
            e.Handled = true;

            if (e.Delta.Y > 0)
            {
                WhatScrolls.LineUp();
                WhatScrolls.LineUp();
                WhatScrolls.LineUp();
            }
            else if (e.Delta.Y < 0)
            {
                WhatScrolls.LineDown();
                WhatScrolls.LineDown();
                WhatScrolls.LineDown();
            }
        }
    }

    private async void ChooseTheMusic(object? sender, RoutedEventArgs e) =>
        await TakeAFile(
            "What plays behind the menu",
            MusicForTheMenu.ForThePicker,
            path => _screen.MusicAndExtras.Music = path,
            SoundsOnDisk.WhatIsWrongWith);

    private void ClearTheMusic(object? sender, RoutedEventArgs e) => _screen.MusicAndExtras.Music = null;

    private async void ChooseTheMoveSound(object? sender, RoutedEventArgs e) =>
        await TakeAFile(
            "The sound of moving to another button",
            SoundsForTheMenu.ForThePicker,
            path => _screen.MusicAndExtras.MoveSound = path,
            SoundsOnDisk.WhatIsWrongWith);

    private void ClearTheMoveSound(object? sender, RoutedEventArgs e) => _screen.MusicAndExtras.MoveSound = null;

    private async void ChooseThePressSound(object? sender, RoutedEventArgs e) =>
        await TakeAFile(
            "The sound of pressing a button",
            SoundsForTheMenu.ForThePicker,
            path => _screen.MusicAndExtras.PressSound = path,
            SoundsOnDisk.WhatIsWrongWith);

    private void ClearThePressSound(object? sender, RoutedEventArgs e) => _screen.MusicAndExtras.PressSound = null;

    private async void ChooseTheManual(object? sender, RoutedEventArgs e) =>
        await TakeAFile("The manual", AManual.ForThePicker, path => _screen.MusicAndExtras.Manual = path);

    private void ClearTheManual(object? sender, RoutedEventArgs e) => _screen.MusicAndExtras.Manual = null;

    private async void ChooseTheExtras(object? sender, RoutedEventArgs e)
    {
        if (await _desktop.ForAFolder(this, "A folder of extras to put on the disc") is string folder)
        {
            _screen.MusicAndExtras.ExtrasFolder = folder;
        }
    }

    private void ClearTheExtras(object? sender, RoutedEventArgs e) => _screen.MusicAndExtras.ExtrasFolder = null;

    private void Done(object? sender, RoutedEventArgs e) => Close();

    private Task TakeAPicture(string title, Action<string> keep) =>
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

    private async void KeepThisLook(object? sender, RoutedEventArgs e)
    {
        string? file = await _desktop.ForWhereToSave(
            this, "Keep this look", AKindOfFile.Of(LooksForThePicker), "My look" + ALookFile.Ending);

        if (file is null)
        {
            return;
        }

        // Not every desktop adds the ending when somebody leaves it out, and
        // then none has asked about a file that has it already.
        if (!file.EndsWith(ALookFile.Ending, StringComparison.OrdinalIgnoreCase))
        {
            file += ALookFile.Ending;

            if (File.Exists(file) && !await WorthAsking.Ask(this, new AQuestion(
                $"{Path.GetFileName(file)} is there already", "Keeping this look under that name replaces it.", "Replace it", "Leave it alone")
                { ThrowsSomethingAway = AnAnswer.TheLikelyOne }))
            {
                return;
            }
        }

        _keeping.Keep(file);
    }

    private async void UseALook(object? sender, RoutedEventArgs e) =>
        await TakeAFile("Use a look", LooksForThePicker, _keeping.Use);

    private async void UseALookThatComesWithIt(object? sender, RoutedEventArgs e)
    {
        if (await LooksThatComeWithIt.Ask(this) is (ALookThatComesWithIt look, bool onlyItsBorder))
        {
            // Written out beside the looks that were unpacked, and read back
            // through the door every look goes through.
            _keeping.UseOneThatComesWithIt(
                TheLooksThatComeWithIt.WrittenInto(look, Path.Combine(LooksAsFiles.WhereLooksAreUsed, "that come with it")),
                look.Name,
                onlyItsBorder);
        }
    }

    private async Task TakeAFile(string title, string kinds, Action<string> keep, Func<string, Refusal?>? wrong = null)
    {
        if (await _desktop.ForAFile(this, title, AKindOfFile.Of(kinds)) is not string file)
        {
            return;
        }

        if (wrong?.Invoke(file) is Refusal refused)
        {
            await SayingSo.Explain(this, refused);
            return;
        }

        keep(file);
    }
}
