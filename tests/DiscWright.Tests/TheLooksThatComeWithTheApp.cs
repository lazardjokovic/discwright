using System.Xml.Linq;
using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The looks DiscWright comes with: that each is a look the program itself
/// would take from a stranger, with a border of its own, and what putting
/// one on a disc changes, whole or border only.
/// </summary>
public sealed class TheLooksThatComeWithTheApp : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwcomeswith_" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    public static TheoryData<string> EveryOne => [.. TheLooksThatComeWithIt.All.Select(each => each.Name)];

    [Fact]
    public void One_another_program_holds_open_is_refused_in_words()
    {
        // A double click opens a look now, and this ended in the box that
        // says DiscWright stopped.
        Directory.CreateDirectory(_folder);
        string file = Path.Combine(_folder, "held.dwlook");

        using FileStream held = new(file, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        Refusal refused = Assert.IsType<Outcome<AKeptLook>.No>(
            new LooksAsFiles(new WindowsImages()).Use(file, Path.Combine(_folder, "unpacked"))).Refusal;

        Assert.Equal("That look could not be opened", refused.Headline);
    }

    [Fact]
    public void There_are_thirteen_each_with_a_name_of_its_own_and_a_line_about_it()
    {
        Assert.Equal(
            [
                "Midnight", "Parchment", "Terminal", "Ember", "Slate",
                "Sunset", "Castle", "Orbit", "Pixels", "Peaks",
                "Pines", "Deep", "Blueprint",
            ],
            TheLooksThatComeWithIt.All.Select(each => each.Name));
        Assert.All(TheLooksThatComeWithIt.All, each => Assert.InRange(each.InWords.Length, 20, 70));
        Assert.All(TheLooksThatComeWithIt.All, each => Assert.EndsWith(".", each.InWords, StringComparison.Ordinal));

        Assert.Equal("Ember", TheLooksThatComeWithIt.Named("ember")!.Name);
        Assert.Null(TheLooksThatComeWithIt.Named("Granite"));
        Assert.Null(TheLooksThatComeWithIt.Named(null));
    }

    [Theory]
    [MemberData(nameof(EveryOne))]
    public void Each_is_a_look_the_program_takes_with_a_border_the_window_is_cut_to(string name)
    {
        // Through the real door, pictures decoded and written again, as a
        // stranger's look is: one that would be refused is no look to ship.
        ALookThatComesWithIt which = TheLooksThatComeWithIt.Named(name)!;
        string file = TheLooksThatComeWithIt.WrittenInto(which, _folder);

        Outcome<AKeptLook>.Ok taken = Assert.IsType<Outcome<AKeptLook>.Ok>(
            new LooksAsFiles(new WindowsImages()).Use(file, Path.Combine(_folder, "unpacked")));
        AKeptLook look = taken.Value;

        // The owner, 14 December 2026: a border of its own, not the Windows frame.
        Assert.True(look.Look!.NoFrame);
        Assert.True(look.Design!.Shaped);
        Assert.True(File.Exists(look.Design.Border));
        Assert.True(File.Exists(look.Background));

        // The cross and the dash and the small buttons are placed inside the
        // border, and the panel where it leaves room.
        Assert.NotNull(look.Design.WindowButtons);
        Assert.NotNull(look.Design.Corner);
        Assert.InRange(look.Design.Panel!.Left + look.Design.Panel.Width, 400, 740);
        Assert.InRange(look.Design.Panel.Top, 20, 100);

        // The disc's message has a place of its own, in the room to the left
        // of the panel and clear of the border's foot, three lines of it at
        // least. In the panel it had none: the panel a border leaves room
        // for is 390 tall, and a game with an update, a manual and extras
        // fills it to its foot, so "Installing..." began under the panel and
        // ran over the border and off the menu, in all five. Measured on the
        // test machine on 14 December 2026, on a disc of fourteen games.
        DesignLine line = Assert.IsType<DesignLine>(look.Design.Line);
        Assert.InRange(line.Left, 36, 80);
        Assert.InRange(line.Left + line.Width, 300, look.Design.Panel.Left - 20);
        Assert.InRange(line.Top + 48, 380, MenuDesign.StageHeight - 40);

        // Which 2.1.0 does not know, so the look says so: see TheFormatItNeeds.
        Assert.Equal(2, look.Design.TheFormatItNeeds);

        // Nothing of anybody's disc travels in it.
        Assert.Null(look.Look.Heading);
        Assert.Null(look.Design.Words);
        Assert.Null(look.FontFile);
    }

    [Theory]
    [InlineData("Midnight", "#4e78a8", "#14263e", true)]
    [InlineData("Parchment", "#7a5a2e", "#d8c596", false)]
    [InlineData("Terminal", "#1faa3a", "#002a10", false)]
    [InlineData("Ember", "#b8743a", "#3a1a0e", true)]
    [InlineData("Slate", "#5c6b7a", "#e6ebf0", true)]
    [InlineData("Sunset", "#ff4fb8", "#3a1259", true)]
    [InlineData("Castle", "#e0a070", "#33264e", true)]
    [InlineData("Orbit", "#d9a066", "#1b2340", true)]
    [InlineData("Pixels", "#ffd34d", "#27407c", false)]
    [InlineData("Peaks", "#1f5f95", "#e3eef7", true)]
    [InlineData("Pines", "#8db7a6", "#1f4a43", true)]
    [InlineData("Deep", "#5fc9d6", "#0b4a69", true)]
    [InlineData("Blueprint", "#bfd9f5", "#174c8a", false)]
    public void Each_has_an_install_bar_in_its_own_colours(string name, string fill, string track, bool round)
    {
        // The owner, 18 December 2026: "default templates should have default
        // progress bars added to them". Each fills in the colour of its
        // buttons' edge, or near it, over the colour of its buttons, thick
        // enough to be seen beside the border, with ends like its buttons'.
        ALookThatComesWithIt which = TheLooksThatComeWithIt.Named(name)!;
        string file = TheLooksThatComeWithIt.WrittenInto(which, _folder);

        AKeptLook look = Assert.IsType<Outcome<AKeptLook>.Ok>(
            new LooksAsFiles(new WindowsImages()).Use(file, Path.Combine(_folder, "unpacked"))).Value;

        Assert.Equal(new DesignProgress(fill, track, 6, round), look.Design!.Progress);
        Assert.Equal(round, look.Look!.ButtonShape == MenuButtonShape.Round);
        Assert.Equal(track, look.Design.Buttons!.Colour);
    }

    [Theory]
    [MemberData(nameof(EveryOne))]
    public void Each_has_a_small_picture_and_weighs_little(string name)
    {
        ALookThatComesWithIt which = TheLooksThatComeWithIt.Named(name)!;

        using Stream picture = which.ThePicture();
        byte[] start = new byte[8];
        picture.ReadExactly(start);

        Assert.Equal([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], start);
        Assert.InRange(picture.Length, 2_000, 120_000);

        using Stream file = which.TheFile();
        Assert.InRange(file.Length, 10_000, 200_000);
    }

    [Fact]
    public void The_window_that_shows_them_stays_on_the_screen_and_scrolls_only_the_list()
    {
        // Three rows of them are taller than a laptop's screen. The window
        // grows with what is in it and cannot be resized by hand, so one that
        // outgrew the screen would have its buttons under the edge.
        XDocument window = XDocument.Load(Repository.File("src", "DiscWright.App", "LooksThatComeWithIt.xaml"));
        XNamespace wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XElement root = window.Root!;

        Assert.Contains("SystemParameters.WorkArea", (string?)root.Attribute("MaxHeight"), StringComparison.Ordinal);
        Assert.Contains("SystemParameters.WorkArea", (string?)root.Attribute("MaxWidth"), StringComparison.Ordinal);

        // Everything but the list has a side of its own, and the list is last,
        // which gives it what room is left and no more. In a StackPanel it
        // would be given all it asked for, and never scroll.
        XElement[] parts = [.. root.Elements(wpf + "DockPanel").Single().Elements()];

        Assert.Equal(["Top", "Top", "Bottom", null], parts.Select(each => (string?)each.Attribute("DockPanel.Dock")));
        Assert.Single(parts[^1].Descendants(wpf + "ListBox"));
        Assert.Equal(2, parts[2].Elements(wpf + "Button").Count(each => (string?)each.Attribute("IsCancel") == "True" || (string?)each.Attribute("IsDefault") == "True"));
    }

    [Fact]
    public void One_written_out_is_the_file_the_program_holds_under_its_own_name()
    {
        ALookThatComesWithIt slate = TheLooksThatComeWithIt.Named("Slate")!;
        string file = TheLooksThatComeWithIt.WrittenInto(slate, Path.Combine(_folder, "not there yet"));

        using MemoryStream held = new();
        using (Stream from = slate.TheFile())
        {
            from.CopyTo(held);
        }

        Assert.Equal("Slate.dwlook", Path.GetFileName(file));
        Assert.Equal(held.ToArray(), File.ReadAllBytes(file));

        // Written over, not refused, the second time one is used.
        Assert.Equal(file, TheLooksThatComeWithIt.WrittenInto(slate, Path.Combine(_folder, "not there yet")));
    }

    private static readonly AKeptLook TheirLook = new(
        new MenuLook(Font: MenuFont.Georgia, NoFrame: true, Ink: "#F3D9B8"),
        new MenuDesign(
            Border: @"C:\looks\1\border.png",
            Shaped: true,
            Panel: new DesignPanel(478, 58, 250, 390, "#1a0c08", 60),
            Buttons: new DesignButtons(Colour: "#3a1a0e"),
            Corner: new DesignCorner(34, 26),
            WindowButtons: new DesignPlace(674, 26),
            Line: new DesignLine(40, 372, 400)),
        @"C:\looks\1\background.jpg");

    [Fact]
    public void One_used_whole_is_worn_as_a_look_from_a_file_is_and_named()
    {
        MakeADisc screen = TheScreen();
        screen.Look.MenuHeading = "Emberfall";
        LooksThatHold looks = new(TheirLook);
        KeepingALook keeping = new(looks, _folder, ALookOnTheScreen.Of(screen));

        keeping.UseOneThatComesWithIt(@"C:\looks\that come with it\Ember.dwlook", "Ember");

        Assert.Equal(TheirLook.Look! with { Heading = "Emberfall" }, screen.Options.Look);
        Assert.Equal(TheirLook.Design, screen.Options.Design);
        Assert.Equal(TheirLook.Background, screen.Artwork.Background);
        Assert.Equal("Wearing Ember, a look that comes with DiscWright.", keeping.WhatHappened);

        // Read from the file it was handed, and unpacked like any other.
        Assert.Equal(@"C:\looks\that come with it\Ember.dwlook", Assert.Single(looks.Files));
        Assert.Equal(_folder, Path.GetDirectoryName(Assert.Single(looks.Into)));
    }

    [Fact]
    public void Only_its_border_leaves_the_background_the_colours_the_font_and_what_was_arranged()
    {
        MakeADisc screen = TheScreen();
        MenuDesign mine = new(
            Panel: new DesignPanel(20, 30, 300, 400, "#224466", 80),
            Buttons: new DesignButtons(Colour: "#102030"),
            Corner: new DesignCorner(700, 440),
            HeadingSize: 30);

        screen.Look.Wear(new MenuLook(ListOn: MenuSide.Left, Font: MenuFont.Verdana, Ink: "#FFFFFF"));
        ALookOnTheScreen.Of(screen).TakeDesign(mine);
        screen.Artwork.Background = @"C:\mine\castle.jpg";

        KeepingALook keeping = new(new LooksThatHold(TheirLook), _folder, ALookOnTheScreen.Of(screen));
        keeping.UseOneThatComesWithIt(@"C:\looks\that come with it\Ember.dwlook", "Ember", onlyItsBorder: true);

        // The border, the window cut to it and no frame of Windows' own.
        Assert.Equal(@"C:\looks\1\border.png", screen.Options.Design!.Border);
        Assert.True(screen.Options.Design.Shaped);
        Assert.True(screen.Options.Look!.NoFrame);

        // The small buttons where the border leaves them room, wherever they were.
        Assert.Equal(new DesignCorner(34, 26), screen.Options.Design.Corner);
        Assert.Equal(new DesignPlace(674, 26), screen.Options.Design.WindowButtons);

        // And everything else as it was. The message stays in a panel
        // somebody placed: where it goes then is theirs to say.
        Assert.Null(screen.Options.Design.Line);
        Assert.Equal(mine.Panel, screen.Options.Design.Panel);
        Assert.Equal(mine.Buttons, screen.Options.Design.Buttons);
        Assert.Equal(30, screen.Options.Design.HeadingSize);
        Assert.Equal(MenuSide.Left, screen.Options.Look.ListOn);
        Assert.Equal(MenuFont.Verdana, screen.Options.Look.Font);
        Assert.Equal("#FFFFFF", screen.Options.Look.Ink);
        Assert.Equal(@"C:\mine\castle.jpg", screen.Artwork.Background);
        Assert.Equal("Wearing the border of Ember. The rest of the menu is as it was.", keeping.WhatHappened);
    }

    [Fact]
    public void Only_its_border_on_a_menu_nobody_arranged_puts_the_panel_where_the_border_leaves_room_in_its_own_colour()
    {
        // The panel as it comes runs to the menu's edge, under the border
        // and out of the window where a corner is cut.
        MakeADisc screen = TheScreen();
        KeepingALook keeping = new(new LooksThatHold(TheirLook), _folder, ALookOnTheScreen.Of(screen));

        keeping.UseOneThatComesWithIt(@"C:\looks\that come with it\Midnight.dwlook", "Midnight", onlyItsBorder: true);

        Assert.Equal(new DesignPanel(478, 58, 250, 390), screen.Options.Design!.Panel);
        Assert.Equal(DesignPanel.TheColourItComesIn, screen.Options.Design.Panel!.Colour);

        // And the disc's message where the look puts it, since that panel
        // has no room for it under a full game's screen.
        Assert.Equal(new DesignLine(40, 372, 400), screen.Options.Design.Line);
        Assert.Null(screen.Options.Design.Buttons);
        Assert.Null(screen.Artwork.Background);
    }

    [Fact]
    public void Only_its_border_makes_room_on_the_games_screens_too_when_they_are_placed_apart()
    {
        // The main menu's panel was placed and stays. The games' screens
        // were placed apart and their panel left as it comes, which would
        // run under the border.
        MakeADisc screen = TheScreen();
        DesignPanel mine = new(20, 30, 300, 400);
        ALookOnTheScreen.Of(screen).TakeDesign(new MenuDesign(Panel: mine, OnAGame: new MenuDesign(LineIn: MenuDesign.LineInItsCorner)));

        KeepingALook keeping = new(new LooksThatHold(TheirLook), _folder, ALookOnTheScreen.Of(screen));
        keeping.UseOneThatComesWithIt(@"C:\looks\that come with it\Ember.dwlook", "Ember", onlyItsBorder: true);

        Assert.Equal(mine, screen.Options.Design!.Panel);
        Assert.Null(screen.Options.Design.Line);
        Assert.Equal(new DesignPanel(478, 58, 250, 390), screen.Options.Design.OnAGame!.Panel);
        Assert.Equal(new DesignLine(40, 372, 400), screen.Options.Design.OnAGame.Line);
        Assert.Equal(new DesignCorner(34, 26), screen.Options.Design.OnAGame.Corner);
    }

    [Fact]
    public void Only_its_border_leaves_the_message_where_somebody_put_it()
    {
        MakeADisc screen = TheScreen();
        ALookOnTheScreen.Of(screen).TakeDesign(new MenuDesign(Line: new DesignLine(100, 300, 200)));

        KeepingALook keeping = new(new LooksThatHold(TheirLook), _folder, ALookOnTheScreen.Of(screen));
        keeping.UseOneThatComesWithIt(@"C:\looks\that come with it\Ember.dwlook", "Ember", onlyItsBorder: true);

        Assert.Equal(new DesignLine(100, 300, 200), screen.Options.Design!.Line);
        Assert.Equal(new DesignPanel(478, 58, 250, 390), screen.Options.Design.Panel);
    }

    [Fact]
    public void Only_its_border_leaves_the_message_under_the_buttons_when_somebody_said_so()
    {
        MakeADisc screen = TheScreen();
        ALookOnTheScreen.Of(screen).TakeDesign(new MenuDesign(LineIn: MenuDesign.LineUnderTheButtons));

        KeepingALook keeping = new(new LooksThatHold(TheirLook), _folder, ALookOnTheScreen.Of(screen));
        keeping.UseOneThatComesWithIt(@"C:\looks\that come with it\Ember.dwlook", "Ember", onlyItsBorder: true);

        Assert.Null(screen.Options.Design!.Line);
        Assert.Equal(MenuDesign.LineUnderTheButtons, screen.Options.Design.LineIn);
        Assert.Equal(new DesignPanel(478, 58, 250, 390), screen.Options.Design.Panel);
    }

    [Theory]
    [InlineData("Midnight", "#4e78a8", "#14263e", true)]
    [InlineData("Parchment", "#7a5a2e", "#d8c596", false)]
    public void One_worn_whole_brings_its_install_bar_to_the_disc(string name, string fill, string track, bool round)
    {
        // The look's own file, unpacked by what the program unpacks a look
        // with, through the door the looks' buttons go through.
        MakeADisc screen = TheScreen();
        KeepingALook keeping = new(new LooksAsFiles(new WindowsImages()), Path.Combine(_folder, "looks"), ALookOnTheScreen.Of(screen));

        keeping.UseOneThatComesWithIt(TheLooksThatComeWithIt.WrittenInto(TheLooksThatComeWithIt.Named(name)!, _folder), name);

        Assert.Equal("Wearing " + name + ", a look that comes with DiscWright.", keeping.WhatHappened);
        Assert.Equal(new DesignProgress(fill, track, 6, round), screen.Options.Design!.Progress);
    }

    [Fact]
    public void Only_its_border_leaves_the_install_bar_as_it_was()
    {
        // The bar goes with a look's colours, which stay the menu's own
        // when only the border is taken.
        AKeptLook theirs = TheirLook with { Design = TheirLook.Design! with { Progress = new DesignProgress("#b8743a", "#3a1a0e", 6, true) } };
        DesignProgress mine = new("#aa3300", "#221100", 10);

        MakeADisc arranged = TheScreen();
        ALookOnTheScreen.Of(arranged).TakeDesign(new MenuDesign(Progress: mine));
        new KeepingALook(new LooksThatHold(theirs), _folder, ALookOnTheScreen.Of(arranged))
            .UseOneThatComesWithIt(@"C:\looks\that come with it\Ember.dwlook", "Ember", onlyItsBorder: true);

        Assert.Equal(mine, arranged.Options.Design!.Progress);
        Assert.Equal(@"C:\looks\1\border.png", arranged.Options.Design.Border);

        MakeADisc plain = TheScreen();
        new KeepingALook(new LooksThatHold(theirs), _folder, ALookOnTheScreen.Of(plain))
            .UseOneThatComesWithIt(@"C:\looks\that come with it\Ember.dwlook", "Ember", onlyItsBorder: true);

        Assert.Null(plain.Options.Design!.Progress);
        Assert.Equal(@"C:\looks\1\border.png", plain.Options.Design.Border);
    }

    [Fact]
    public void A_look_kept_from_a_disc_holds_its_install_bar_and_gives_it_to_the_next()
    {
        DesignProgress mine = new("#aa3300", "#221100", 10, true);
        string file = Path.Combine(_folder, "mine.dwlook");
        Directory.CreateDirectory(_folder);

        MakeADisc first = TheScreen();
        ALookOnTheScreen.Of(first).TakeDesign(new MenuDesign(Progress: mine));
        KeepingALook keeping = new(new LooksAsFiles(new WindowsImages()), Path.Combine(_folder, "looks"), ALookOnTheScreen.Of(first));
        keeping.Keep(file);

        Assert.True(File.Exists(file), keeping.WhatHappened);

        MakeADisc second = TheScreen();
        new KeepingALook(new LooksAsFiles(new WindowsImages()), Path.Combine(_folder, "looks"), ALookOnTheScreen.Of(second)).Use(file);

        Assert.Equal(mine, second.Options.Design!.Progress);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_that_will_not_open_changes_nothing_and_says_why(bool onlyItsBorder)
    {
        MakeADisc screen = TheScreen();
        screen.Artwork.Background = @"C:\mine\castle.jpg";
        KeepingALook keeping = new(
            new LooksThatHold(new Refusal("That is not a look", "It would not open.")), _folder, ALookOnTheScreen.Of(screen));

        keeping.UseOneThatComesWithIt(@"C:\looks\that come with it\Slate.dwlook", "Slate", onlyItsBorder);

        Assert.Null(screen.Options.Design);
        Assert.Equal(@"C:\mine\castle.jpg", screen.Artwork.Background);
        Assert.Equal("That is not a look. It would not open.", keeping.WhatHappened);
    }

    [Theory]
    [MemberData(nameof(EveryOne))]
    public void Each_goes_on_a_disc_through_the_real_door_whole_and_border_only(string name)
    {
        ALookThatComesWithIt which = TheLooksThatComeWithIt.Named(name)!;

        MakeADisc whole = TheScreen();
        KeepingALook keeping = new(new LooksAsFiles(new WindowsImages()), _folder, ALookOnTheScreen.Of(whole));
        keeping.UseOneThatComesWithIt(TheLooksThatComeWithIt.WrittenInto(which, Path.Combine(_folder, "that come with it")), which.Name);

        Assert.Equal("Wearing " + name + ", a look that comes with DiscWright.", keeping.WhatHappened);
        Assert.True(File.Exists(whole.Options.Design!.Border));
        Assert.True(File.Exists(whole.Artwork.Background));

        MakeADisc border = TheScreen();
        keeping = new(new LooksAsFiles(new WindowsImages()), _folder, ALookOnTheScreen.Of(border));
        keeping.UseOneThatComesWithIt(TheLooksThatComeWithIt.WrittenInto(which, Path.Combine(_folder, "that come with it")), which.Name, onlyItsBorder: true);

        Assert.Equal("Wearing the border of " + name + ". The rest of the menu is as it was.", keeping.WhatHappened);
        Assert.True(border.Options.Look!.NoFrame);
        Assert.True(File.Exists(border.Options.Design!.Border));
        Assert.Null(border.Artwork.Background);
        Assert.Null(border.Options.Design.Buttons);
    }

    // ------------------------------------------------------------ the window

    private static XElement Markup(string file) =>
        XDocument.Load(Repository.File("src", "DiscWright.App", file)).Root!;

    [Fact]
    public void The_window_offers_them_beside_use_a_look_and_hands_the_answer_to_the_keeper()
    {
        XElement button = Assert.Single(
            Markup("WhatElseGoesOnIt.xaml").Descendants(),
            each => (string?)each.Attribute("Click") == "UseALookThatComesWithIt");

        Assert.Equal("Looks that come with it...", (string?)button.Attribute("Content"));
        Assert.Equal("UseALook", (string?)button.ElementsBeforeSelf().Last().Attribute("Click"));

        string behind = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml.cs")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains(
            "_keeping.UseOneThatComesWithIt(\n                TheLooksThatComeWithIt.WrittenInto(look, System.IO.Path.Combine(LooksAsFiles.WhereLooksAreUsed, \"that come with it\")),\n                look.Name,\n                onlyItsBorder);",
            behind,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_is_chosen_for_anybody_and_each_look_is_shown_and_named()
    {
        XElement window = Markup("LooksThatComeWithIt.xaml");
        XElement list = Assert.Single(window.Descendants(), each => each.Name.LocalName == "ListBox");

        // As for PickOne: a look replaces the background, the colours and
        // everything arranged, so Enter on a window just opened must not.
        Assert.Null(list.Attribute("SelectedIndex"));
        Assert.Equal("False", (string?)list.Attribute("IsSynchronizedWithCurrentItem"));
        Assert.Equal("SomethingWasChosen", (string?)list.Attribute("SelectionChanged"));

        string behind = File.ReadAllText(Repository.File("src", "DiscWright.App", "LooksThatComeWithIt.xaml.cs")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("TheList.SelectedIndex = -1;", behind, StringComparison.Ordinal);
        Assert.Contains("TheButton.IsEnabled = TheList.SelectedIndex >= 0;\n        TheBorderButton.IsEnabled = TheList.SelectedIndex >= 0;", behind, StringComparison.Ordinal);
        Assert.Contains("if (Chosen is not null)\n        {\n            DialogResult = true;\n        }", behind, StringComparison.Ordinal);

        // All of them seen at once: one under another, the last two were under the fold.
        Assert.Single(window.Descendants(), each => each.Name.LocalName == "WrapPanel");
        Assert.Null(list.Attribute("MaxHeight"));

        // A picture, a name and a line, and a reader says the name.
        Assert.Single(window.Descendants(), each => each.Name.LocalName == "Image" && (string?)each.Attribute("Source") == "{Binding Picture}");
        Assert.Contains(window.Descendants(), each => (string?)each.Attribute("Text") == "{Binding InWords}");
        Assert.Contains(window.Descendants(), each => each.Name.LocalName == "Setter" && (string?)each.Attribute("Value") == "{Binding Name}");

        // Both ways of using one, and a way out that is also Esc.
        Assert.Single(window.Descendants(), each => (string?)each.Attribute("Click") == "UseOnlyItsBorder");
        Assert.Single(window.Descendants(), each => (string?)each.Attribute("Click") == "UseAllOfIt" && (string?)each.Attribute("IsDefault") == "True");
        Assert.Single(window.Descendants(), each => (string?)each.Attribute("Click") == "NoneOfThem" && (string?)each.Attribute("IsCancel") == "True");

        // And what was asked and answered is written down, like every question.
        Assert.Contains("WorthAsking.Log.Write(\"Asked: Looks that come with DiscWright\");", behind, StringComparison.Ordinal);
        Assert.Contains("\"Answered: \" + taken.Name + (border ? \", only its border\" : string.Empty)", behind, StringComparison.Ordinal);
    }

    private static MakeADisc TheScreen() =>
        AFontOfOnesOwn.TheScreen(new AFontOfOnesOwn.FontsThatSay(null), installed: new AFontOfOnesOwn.TheseFontsAreInstalled([]));

    /// <summary>One look, or one refusal, for every file, with what was asked written down.</summary>
    private sealed class LooksThatHold : ILooksAsFiles
    {
        private readonly Outcome<AKeptLook> _holds;

        public LooksThatHold(AKeptLook look) => _holds = look;

        public LooksThatHold(Refusal refused) => _holds = refused;

        public List<string> Files { get; } = [];

        public List<string> Into { get; } = [];

        public Refusal? Keep(AKeptLook look, string file) => null;

        public Outcome<AKeptLook> Use(string file, string into)
        {
            Files.Add(file);
            Into.Add(into);
            return _holds;
        }
    }
}
