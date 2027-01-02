using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;

using DiscWright.Core;
using DiscWright.LinuxApp;
using DiscWright.Tests;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The window of artwork, music, extras and looks: everything on it chosen and
/// cleared, the background dragged, zoomed and tiled, and read off what was drawn.
/// </summary>
public sealed class TheArtworkOnLinux : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-art").FullName;
    private readonly ADesktopThatAnswers _desktop = new();
    private readonly MakeADisc _screen;
    private readonly MainWindow _main;
    private readonly WhatElseGoesOnIt _window;

    private static readonly string[] Fonts = ["Alder", "Birch", "Broken", "Cedar"];

    private sealed class TheseFonts(string folder) : IInstalledFonts
    {
        public IReadOnlyList<AnInstalledFont> List() =>
            [.. Fonts.Select(each => new AnInstalledFont(each, Path.Combine(folder, each + ".ttf"), false))];
    }

    public TheArtworkOnLinux()
    {
        foreach (string font in Fonts.Where(each => each != "Broken"))
        {
            using Stream inter = AssetLoader.Open(new Uri("avares://Avalonia.Fonts.Inter/Assets/Inter-Regular.ttf"));
            using FileStream to = File.Create(Path.Combine(_folder, font + ".ttf"));
            inter.CopyTo(to);
        }

        File.WriteAllText(Path.Combine(_folder, "Broken.ttf"), "no font");

        _screen = new(TheLinuxMachine.Composed(new NothingIsLogged()) with { Drives = new APretendMachine(), InstalledFonts = new TheseFonts(_folder) });
        _main = TheWindow.Showing(_screen, _desktop);
        _main.Press("OpenWhatElseGoesOnIt");
        _window = TheWindow.TheBoxOver<WhatElseGoesOnIt>(_main);
    }

    public void Dispose()
    {
        _main.Close();
        Directory.Delete(_folder, recursive: true);
    }

    private T Found<T>(string id)
        where T : Control => _window.Found<T>(id);

    private string? Said(string id) => Found<TextBlock>(id) is { } line && line.CanBeSeen() ? line.Text : null;

    private T ThereAndSeen<T>(string id)
        where T : Control
    {
        T found = Found<T>(id);
        found.BringIntoView();
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();

        return found;
    }

    private void Key(PhysicalKey key)
    {
        _window.KeyPressQwerty(key, RawInputModifiers.None);
        _window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>A picture of four colours: red and green over blue and white.</summary>
    private string FourColours(int wide, int high, string name = "four.png")
    {
        int[] all = new int[wide * high];

        for (int at = 0; at < all.Length; at++)
        {
            bool right = at % wide >= wide / 2, low = at / wide >= high / 2;
            all[at] = unchecked((int)(low ? right ? 0xFFFFFFFF : 0xFF0000FF : right ? 0xFF00FF00 : 0xFFFF0000));
        }

        string path = Path.Combine(_folder, name);
        GCHandle held = GCHandle.Alloc(all, GCHandleType.Pinned);

        using (Bitmap picture = new(PixelFormat.Bgra8888, AlphaFormat.Opaque, held.AddrOfPinnedObject(), new PixelSize(wide, high), new Vector(96, 96), wide * 4))
        {
            picture.Save(path, new PngBitmapEncoderOptions());
        }

        held.Free();

        return path;
    }

    private void Choose(string id, string path)
    {
        _desktop.WillPick = [path];
        _window.Press(id);
    }

    // ------------------------------------------------------- chosen and cleared

    [AvaloniaTheory]
    [InlineData("TheDiscIcon", "The icon the disc wears", true)]
    [InlineData("TheBackground", "The picture the menu is drawn on", true)]
    [InlineData("TheCover", "The picture for the printed cover", true)]
    [InlineData("TheDiscFace", "The picture for the printed disc face", true)]
    [InlineData("TheManual", "The manual", false)]
    [InlineData("TheExtrasFolder", "A folder of extras to put on the disc", false)]
    public void Each_is_chosen_shown_by_its_name_and_cleared(string what, string title, bool picture)
    {
        string button = what == "TheExtrasFolder" ? "TheExtras" : what;
        string path = what == "TheExtrasFolder" ? _folder : picture ? FourColours(40, 40) : Path.Combine(_folder, "manual.pdf");

        if (what == "TheManual")
        {
            File.WriteAllText(path, "%PDF-1.4");
        }

        Assert.Equal("Nothing chosen", Said(what));
        Choose("Choose" + button, path);

        Assert.Equal(title, _desktop.AskedFor[^1].Title);
        Assert.Equal(path, Said(what));

        if (picture && what != "TheBackground")
        {
            Assert.NotNull(Found<Image>(what + "Picture").Source);
        }

        // Nobody chose, and what was there stays.
        _desktop.WillPick = [];
        _window.Press("Choose" + button);
        Assert.Equal(path, Said(what));

        _window.Press("Clear" + button);
        Assert.Equal("Nothing chosen", Said(what));
    }

    [AvaloniaTheory]
    [InlineData("TheMusic", "What plays behind the menu")]
    [InlineData("TheMoveSound", "The sound of moving to another button")]
    [InlineData("ThePressSound", "The sound of pressing a button")]
    public void A_sound_is_chosen_and_one_nothing_can_play_says_why(string what, string title)
    {
        string good = Repository.File("tests", "fixtures", "sounds", "one-channel.wav");
        Choose("Choose" + what, good);
        Assert.Equal(title, _desktop.AskedFor[^1].Title);
        Assert.Equal(good, Said(what));

        string bad = Path.Combine(_folder, "bad.ogg");
        File.WriteAllText(bad, "no sound at all");
        Choose("Choose" + what, bad);
        TheWindow.TheBoxOver<SayingSo>(_window).Close();
        Assert.Equal(good, Said(what));

        _window.Press("Clear" + what);
        Assert.Equal("Nothing chosen", Said(what));
    }

    [AvaloniaFact]
    public void A_picture_nobody_can_read_says_why_and_is_not_taken()
    {
        string bad = Path.Combine(_folder, "bad.png");
        File.WriteAllText(bad, "no picture");
        Choose("ChooseTheCover", bad);

        Assert.Equal("Nothing chosen", Said("TheCover"));
        Assert.Equal(_screen.Artwork.WhyNotThatPicture, Said("WhyNotThatPicture"));
    }

    [AvaloniaFact]
    public void A_picture_that_is_shown_can_be_replaced_and_is_then_shown_anew()
    {
        string path = FourColours(40, 40);
        Choose("ChooseTheCover", path);
        object? first = Found<Image>("TheCoverPicture").Source;

        using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
        }

        File.Delete(path);
        FourColours(80, 80);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
        Choose("ChooseTheCover", path);
        Assert.NotSame(first, Found<Image>("TheCoverPicture").Source);
        Assert.Equal(80, ((Bitmap)Found<Image>("TheCoverPicture").Source!).PixelSize.Height);
    }

    // ------------------------------------------------------- the background

    /// <summary>The colour drawn somewhere in the small picture, given as a fraction of it. The menu's list covers its right side.</summary>
    private string At(double across, double down)
    {
        Border frame = _window.GetVisualDescendants().OfType<Border>().Single(each => each.Name == "TheFrame");
        Visual small = frame.GetVisualParent()!;
        Point where = small.TranslatePoint(new Point(2 + (across * 190), 2 + (down * 120)), _window)!.Value;
        Color colour = _window.ColourAt(where);

        return $"{colour.R:X2}{colour.G:X2}{colour.B:X2}";
    }

    private const string Red = "FF0000", Green = "00FF00", Blue = "0000FF", White = "FFFFFF", Dark = "0C1316";

    [AvaloniaFact]
    public void The_background_is_drawn_the_way_it_will_lie_on_the_menu()
    {
        _screen.Look.ListOnTheLeft = false;
        Choose("ChooseTheBackground", FourColours(760, 480));

        foreach (AWayToFit way in _screen.Artwork.TheWaysABackgroundFits)
        {
            Found<ComboBox>("BackgroundFit").SelectedItem = way;
            Assert.Equal((Red, Blue, Green), (At(0.1, 0.1), At(0.1, 0.9), At(0.55, 0.1)));
            Assert.Equal(way.WhatItDoes, Said("WhatThatFitDoes"));
        }
    }

    [AvaloniaFact]
    public void A_narrow_one_has_the_menus_dark_beside_it_when_fitted_and_is_repeated_when_tiled()
    {
        // Shown a quarter of its size: 60 by 60 in a picture of 190 by 120.
        string path = FourColours(240, 240);
        Choose("ChooseTheBackground", path);
        AWayToFit[] ways = [.. _screen.Artwork.TheWaysABackgroundFits];

        Found<ComboBox>("BackgroundFit").SelectedItem = ways.Single(each => each.How == BackgroundFit.Fit);
        Assert.Equal((Dark, Red), (At(0.05, 0.2), At(0.3, 0.2)));

        Found<ComboBox>("BackgroundFit").SelectedItem = ways.Single(each => each.How == BackgroundFit.Tile);
        Assert.Equal((Red, Green, Red), (At(0.05, 0.1), At(45 / 190.0, 0.1), At(75 / 190.0, 0.1)));
        Assert.Equal((Blue, Red), (At(0.05, 0.4), At(0.05, 0.6)));
    }

    [AvaloniaFact]
    public void Flipped_it_is_drawn_flipped()
    {
        Choose("ChooseTheBackground", FourColours(760, 480));
        Found<CheckBox>("FlipAcross").IsChecked = true;
        Assert.Equal((Green, White), (At(0.1, 0.1), At(0.1, 0.9)));
        Found<CheckBox>("FlipDown").IsChecked = true;
        Assert.Equal((White, Green), (At(0.1, 0.1), At(0.1, 0.9)));
    }

    [AvaloniaFact]
    public void It_is_dragged_with_the_mouse_moved_with_the_arrows_and_zoomed_with_the_wheel()
    {
        // Twice as wide as the menu: the middle half of it is kept.
        Choose("ChooseTheBackground", FourColours(1520, 480));
        Border frame = TheFrame;
        Point middle = frame.MiddleIn(_window);
        Kept before = _screen.Artwork.WhatTheMenuKeeps;
        Assert.Equal((Red, Green), (At(0.45, 0.1), At(0.55, 0.1)));
        Assert.False(Found<Button>("CentreTheBackground").IsEffectivelyEnabled);

        // A quarter of the frame to the right shows what lies to the left.
        _window.MouseDown(middle, MouseButton.Left);
        _window.MouseMove(middle + new Point(20, 0));
        _window.MouseMove(middle + new Point(47.5, 0));
        _window.MouseUp(middle + new Point(47.5, 0), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before.X - 0.125, _screen.Artwork.WhatTheMenuKeeps.X, 3);
        Assert.Equal((Red, Red), (At(0.45, 0.1), At(0.6, 0.1)));

        // Let go of, it stays where it is.
        Kept dragged = _screen.Artwork.WhatTheMenuKeeps;
        _window.MouseMove(middle);
        Assert.Equal(dragged, _screen.Artwork.WhatTheMenuKeeps);

        // The other button takes hold of nothing.
        _window.MouseDown(middle, MouseButton.Right);
        _window.MouseMove(middle + new Point(30, 0));
        _window.MouseUp(middle + new Point(30, 0), MouseButton.Right);
        Assert.Equal(dragged, _screen.Artwork.WhatTheMenuKeeps);

        Key(PhysicalKey.ArrowLeft);
        Assert.Equal(dragged.X + 0.025, _screen.Artwork.WhatTheMenuKeeps.X, 3);

        double scrolled = WhatScrolls.Offset.Y;
        _window.MouseWheel(middle, new Vector(0, 1));
        _window.MouseWheel(middle, new Vector(0, 1));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((1.2, scrolled), (Math.Round(_screen.Artwork.BackgroundZoom, 3), WhatScrolls.Offset.Y));
        Assert.Equal(1.2, Found<Slider>("BackgroundZoom").Value, 3);

        _window.Press("CentreTheBackground");
        Assert.Equal(before, _screen.Artwork.WhatTheMenuKeeps);
    }

    [AvaloniaFact]
    public void Turned_on_the_arranging_page_it_is_turned_here_too()
    {
        Choose("ChooseTheBackground", FourColours(760, 480));
        _screen.Artwork.FrameTheBackground(new KeptPart(Turned: 180));
        Assert.Equal((White, Green), (At(0.1, 0.1), At(0.1, 0.9)));
    }

    private Border TheFrame => _window.GetVisualDescendants().OfType<Border>().Single(each => each.Name == "TheFrame");

    private ScrollViewer WhatScrolls => _window.GetVisualDescendants().OfType<ScrollViewer>().Single(each => each.Name == "WhatScrolls");

    // ------------------------------------------------------- colours

    [AvaloniaFact]
    public void A_colour_is_picked_from_the_row_typed_or_chosen_from_the_picker()
    {
        Button second = Found<ItemsControl>("TheColoursOffered").Each<Button>()[1];
        second.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(_screen.Artwork.TheColoursOffered[1], Found<TextBox>("BackgroundColourText").Text);

        Found<TextBox>("BackgroundColourText").Text = "#GG0000";
        Assert.NotNull(Said("WhatTheColourSays"));
        Found<TextBox>("BackgroundColourText").Text = "00FF00";
        Assert.Null(Said("WhatTheColourSays"));
        Assert.Equal(Green, At(0.1, 0.1));

        // The picker starts at the colour in the box.
        _window.Press("AnyBackgroundColour");
        AnyColour picker = TheWindow.TheBoxOver<AnyColour>(_window);
        Assert.Equal("#00ff00", SolidColour.Tidied(picker.Found<TextBox>("ColourInFigures").Text));
        picker.Found<TextBox>("ColourInFigures").Text = "0000FF";
        picker.Press("UseThisColour");
        Assert.Equal(Blue, At(0.1, 0.1));

        // And is shut without changing anything.
        _window.Press("AnyBackgroundColour");
        picker = TheWindow.TheBoxOver<AnyColour>(_window);
        picker.Found<TextBox>("ColourInFigures").Text = "FF0000";
        picker.Press("NoneOfThem");
        Assert.Equal(Blue, At(0.1, 0.1));
    }

    [AvaloniaFact]
    public void The_menus_letters_get_a_colour_the_same_way_and_the_sample_wears_it()
    {
        _window.Press("AnyInk");
        AnyColour picker = TheWindow.TheBoxOver<AnyColour>(_window);
        picker.Found<TextBox>("ColourInFigures").Text = "FF0000";
        picker.Press("UseThisColour");

        Assert.Equal("#ff0000", SolidColour.Tidied(_screen.Look.MenuInkText));
        Assert.Equal(Colors.Red, Found<TextBlock>("TheSampleButton").Foreground.AsColour());
    }

    [AvaloniaFact]
    public void A_colour_kept_in_the_picker_is_there_the_next_time_and_the_next_day()
    {
        Machine.ANoteOfTheColoursKept note = new(_folder);

        try
        {
            AnyColour.TheyAreKeptIn(note);
            _window.Press("AnyInk");
            AnyColour picker = TheWindow.TheBoxOver<AnyColour>(_window);
            picker.Found<TextBox>("ColourInFigures").Text = "123456";
            picker.Press("KeepThisColour");
            picker.Found<TextBox>("ColourInFigures").Text = "ABCDEF";
            picker.Press("KeepThisColour");

            // In the place that was pressed, when one was.
            picker.Found<ListBox>("TheColoursKept").SelectedIndex = 0;
            picker.Found<TextBox>("ColourInFigures").Text = "FEDCBA";
            picker.Press("KeepThisColour");
            picker.Press("NoneOfThem");

            AnyColour.TheyAreKeptIn(new(_folder));
            _window.Press("AnyInk");
            picker = TheWindow.TheBoxOver<AnyColour>(_window);
            Assert.Equal(["#fedcba", "#abcdef", "#ffffff"], picker.Found<ListBox>("TheColoursKept").Items.Cast<string>().Take(3).Select(each => SolidColour.Tidied(each)!));

            picker.Found<ListBox>("TheColoursKept").SelectedIndex = 1;
            picker.Press("UseThisColour");
            Assert.Equal("#abcdef", SolidColour.Tidied(_screen.Look.MenuInkText));
        }
        finally
        {
            AnyColour.TheyAreKeptIn(new(Path.Combine(_folder, "nothing here")));
        }
    }

    // ------------------------------------------------------- fonts

    [AvaloniaFact]
    public void A_font_file_is_chosen_and_the_sample_is_written_in_it()
    {
        string cedar = Path.Combine(_folder, "Cedar.ttf");
        Choose("ChooseTheMenuFont", cedar);

        Assert.Equal(cedar, Said("TheMenuFontFile"));
        FontFamily face = Found<TextBlock>("TheSampleButton").FontFamily;
        Assert.StartsWith("fonts:chosen-", face.Key?.Source.ToString() ?? face.Name, StringComparison.Ordinal);
        Assert.True(FontManager.Current.TryGetGlyphTypeface(new Typeface(face), out GlyphTypeface? drawn));
        Assert.Equal("Inter", drawn!.FamilyName);

        // Shown, and not held: it can still be taken away.
        File.Delete(cedar);

        Choose("ChooseTheMenuFont", Path.Combine(_folder, "Broken.ttf"));
        Assert.NotNull(Said("WhyNotThatFont"));
        Assert.Equal(cedar, Said("TheMenuFontFile"));
    }

    [AvaloniaFact]
    public void Letters_and_arrows_go_through_the_installed_fonts_and_a_broken_one_is_passed_by()
    {
        ComboBox list = ThereAndSeen<ComboBox>("AnInstalledFont");
        list.Focus();
        _window.KeyTextInput("b");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Birch", _screen.Artwork.TheInstalledFont?.Name);

        Key(PhysicalKey.ArrowDown);
        Assert.Equal("Cedar", _screen.Artwork.TheInstalledFont?.Name);
        Assert.Equal("Cedar", ((AnInstalledFont)list.SelectedItem!).Name);

        Key(PhysicalKey.ArrowUp);
        Assert.Equal("Birch", _screen.Artwork.TheInstalledFont?.Name);

        // Picked with the mouse, the broken one is turned away, and the list
        // goes back to the one the menu wears.
        list.SelectedIndex = 2;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Birch", ((AnInstalledFont)list.SelectedItem!).Name);
        Assert.NotNull(Said("WhyNotThatFont"));
    }

    [AvaloniaFact]
    public void Looking_for_a_font_leaves_only_those_found_and_still_shows_the_one_worn()
    {
        ComboBox list = Found<ComboBox>("AnInstalledFont");
        list.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();

        Found<TextBox>("FindAFont").Text = "ced";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((1, -1), (list.ItemCount, list.SelectedIndex));
        Assert.NotNull(Said("HowManyFontsWereFound"));

        Found<TextBox>("FindAFont").Text = string.Empty;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Birch", ((AnInstalledFont)list.SelectedItem!).Name);
        Assert.Equal("Birch", _screen.Artwork.TheInstalledFont?.Name);
    }

    [AvaloniaFact]
    public void The_wheel_over_a_list_that_has_the_keys_scrolls_the_window_and_changes_nothing()
    {
        ComboBox sizes = ThereAndSeen<ComboBox>("MenuTextSize");
        object? before = sizes.SelectedItem;
        sizes.Focus();
        double from = WhatScrolls.Offset.Y;

        _window.MouseWheel(sizes.MiddleIn(_window), new Vector(0, -1));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(before, sizes.SelectedItem);
        Assert.True(WhatScrolls.Offset.Y > from, "The window did not scroll.");
    }

    // ------------------------------------------------------- the menu's layout

    /// <summary>Every list and tick of the layout does something to the screen, and shows what the screen holds.</summary>
    [AvaloniaFact]
    public void Every_list_and_tick_is_joined_to_the_screen()
    {
        Choose("ChooseTheBackground", FourColours(760, 480));
        ComboBox[] lists = [.. _window.Each<ComboBox>().Where(each => each.Name != "TheListOfInstalledFonts")];
        Assert.Equal(9, lists.Length);

        foreach (ComboBox list in lists)
        {
            Assert.True(list.SelectedIndex >= 0, Avalonia.Automation.AutomationProperties.GetAutomationId(list));
            int other = list.SelectedIndex == 0 ? 1 : 0;
            object wanted = list.Items[other]!;
            list.SelectedIndex = other;
            Dispatcher.UIThread.RunJobs();

            // What was chosen is still chosen once the screen has said what it holds.
            Assert.Equal(wanted, list.SelectedItem);
            string id = Avalonia.Automation.AutomationProperties.GetAutomationId(list)!;
            WhatElseGoesOnIt again = new(_screen, _desktop, _main);
            again.Show(_main);
            Assert.Equal(wanted, again.Found<ComboBox>(id).SelectedItem);
            again.Close();
        }

        CheckBox[] ticks = [.. _window.Each<CheckBox>()];
        Assert.Equal(9, ticks.Length);

        foreach (CheckBox tick in ticks.Where(each => each.IsEffectivelyEnabled))
        {
            bool before = tick.IsChecked == true;
            tick.IsChecked = !before;
            string id = Avalonia.Automation.AutomationProperties.GetAutomationId(tick)!;
            WhatElseGoesOnIt again = new(_screen, _desktop, _main);
            again.Show(_main);
            Assert.Equal((id, !before), (id, again.Found<CheckBox>(id).IsChecked == true));
            again.Close();
            tick.IsChecked = before;
        }
    }

    // ------------------------------------------------------- looks

    [AvaloniaFact]
    public void A_look_that_comes_with_it_is_chosen_by_its_picture()
    {
        _window.Press("UseALookThatComesWithIt");
        LooksThatComeWithIt looks = TheWindow.TheBoxOver<LooksThatComeWithIt>(_window);
        ListBox list = looks.Found<ListBox>("Choices");

        Assert.Equal(TheLooksThatComeWithIt.All.Count, list.ItemCount);
        Assert.Equal(-1, list.SelectedIndex);
        Assert.False(looks.Found<Button>("UseThisLook").IsEffectivelyEnabled);
        Assert.False(looks.Found<Button>("UseOnlyItsBorder").IsEffectivelyEnabled);
        Assert.All(list.Each<Image>(), each => Assert.True(each.Source!.Size.Width > 100));

        looks.Press("NoneOfThem");
        Assert.Null(Said("WhatBecameOfTheLook"));

        _window.Press("UseALookThatComesWithIt");
        looks = TheWindow.TheBoxOver<LooksThatComeWithIt>(_window);
        looks.Found<ListBox>("Choices").SelectedIndex = 1;
        looks.Press("UseThisLook");
        Assert.NotNull(Said("WhatBecameOfTheLook"));
        Assert.NotEqual("Nothing chosen", Said("TheBackground"));
    }

    [AvaloniaFact]
    public void A_look_is_kept_and_used_again_and_dropped_on_the_list_it_asks_first()
    {
        string file = Path.Combine(_folder, "mine");
        Choose("ChooseTheBackground", FourColours(760, 480));
        _desktop.WillPick = [file];
        _window.Press("KeepThisLook");
        file += ALookFile.Ending;
        Assert.True(File.Exists(file), "The ending was not added.");

        // The ending added makes it a file that is there already.
        _window.Press("KeepThisLook");
        WorthAsking there = TheWindow.TheBoxOver<WorthAsking>(_window);
        Assert.Contains("mine.dwlook", there.Headline);
        there.Press("TheOtherWay");

        _window.Press("ClearTheBackground");
        Choose("UseALook", file);
        Assert.NotEqual("Nothing chosen", Said("TheBackground"));
        _window.Press("ClearTheBackground");
        _window.Close();

        // Onto a menu that has no look: no question. Then onto one that has.
        void Drop() => ALookHandedOver.TakeApart(_main, _screen, _desktop, [file], _ => Assert.Fail("Nothing else was dropped."));
        Drop();
        WhatElseGoesOnIt shown = TheWindow.TheBoxOver<WhatElseGoesOnIt>(_main);
        Assert.True(shown.Found<TextBlock>("WhatBecameOfTheLook").CanBeSeen());
        shown.Close();

        Drop();
        TheWindow.TheBoxOver<WorthAsking>(_main).Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(_main.OwnedWindows);
    }

    [AvaloniaFact]
    public void The_cover_makers_page_is_opened_and_Done_shuts_the_window()
    {
        _window.Press("MakeACover");
        Assert.Equal([WhereCoversAreMade.Page], _desktop.Opened);
        _window.Press("Done");
        Assert.Empty(_main.OwnedWindows);
    }

    /// <summary>What was drawn, kept in artifacts/the-look to be looked at.</summary>
    [AvaloniaFact]
    public void Is_drawn_and_kept()
    {
        Choose("ChooseTheBackground", FourColours(1520, 480));
        string folder = Path.GetDirectoryName(Repository.File("artifacts", "the-look", "x"))!;
        Directory.CreateDirectory(folder);

        for (int part = 0; part < 4; part++)
        {
            WhatScrolls.Offset = new Vector(0, part * 480);
            Keep(_window, $"artwork-{part}.png");
        }

        _window.Press("AnyInk");
        Keep(TheWindow.TheBoxOver<AnyColour>(_window), "any-colour.png");
        TheWindow.TheBoxOver<AnyColour>(_window).Close();
        _window.Press("UseALookThatComesWithIt");
        Keep(TheWindow.TheBoxOver<LooksThatComeWithIt>(_window), "looks.png");

        void Keep(Window window, string name)
        {
            Dispatcher.UIThread.RunJobs();
            using WriteableBitmap drawn = window.CaptureRenderedFrame()!;
            drawn.Save(Path.Combine(folder, name), new PngBitmapEncoderOptions());
            Assert.True(new FileInfo(Path.Combine(folder, name)).Length > 2000);
        }
    }
}
