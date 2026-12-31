using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// Choosing which part of a picture the menu keeps when it is filled and
/// cropped, asked for on Reddit on 20 November 2026: "the option to select
/// the area that gets cropped for the menu image".
/// </summary>
/// <remarks>
/// The sum, the screen and the project file. What is drawn from it is
/// <see cref="TheRealIconWriter"/>'s, by the pixel. The dragging itself is a
/// pointer over a Border, which no test can reach, and is checked by hand.
/// </remarks>
public class ThePartOfTheBackgroundKept
{
    /// <summary>System.Windows.Media.Stretch, which this project cannot see.</summary>
    private static readonly string[] TheWaysWpfDraws = ["None", "Fill", "Uniform", "UniformToFill"];

    private const int MenuWide = 760;
    private const int MenuTall = 480;

    // ---------------------------------------------------------------- the sum

    [Fact]
    public void Nothing_chosen_keeps_the_middle_as_every_disc_did_before()
    {
        // A picture twice as wide as the menu's shape: half of it is kept,
        // and a quarter comes off each side.
        Kept part = KeptPart.TheMiddle.In(1520, 480, MenuWide, MenuTall);

        Assert.Equal(new Kept(380, 0, 760, 480), part);
        Assert.True(KeptPart.TheMiddle.IsTheMiddle);
    }

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(0.25, 190)]
    [InlineData(1.0, 760)]
    public void Across_slides_the_frame_from_the_left_edge_to_the_right(double across, double left)
    {
        Kept part = new KeptPart(Across: across).In(1520, 480, MenuWide, MenuTall);

        Assert.Equal(left, part.X, 6);
        Assert.Equal(760, part.Width, 6);
        Assert.Equal(0, part.Y, 6);
        Assert.Equal(480, part.Height, 6);
    }

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(1.0, 480)]
    public void Down_slides_it_from_the_top_to_the_bottom_of_a_tall_picture(double down, double top)
    {
        Kept part = new KeptPart(Down: down).In(760, 960, MenuWide, MenuTall);

        Assert.Equal(top, part.Y, 6);
        Assert.Equal(480, part.Height, 6);
        Assert.Equal(0, part.X, 6);
        Assert.Equal(760, part.Width, 6);
    }

    [Fact]
    public void Zoomed_in_twice_it_keeps_half_as_much_each_way_and_can_move_both_ways()
    {
        // The menu's own shape: at no zoom there is no slack at all.
        Assert.Equal(new Kept(0, 0, 760, 480), new KeptPart(0, 0).In(760, 480, MenuWide, MenuTall));

        Assert.Equal(new Kept(190, 120, 380, 240), new KeptPart(Zoom: 2).In(760, 480, MenuWide, MenuTall));
        Assert.Equal(new Kept(0, 0, 380, 240), new KeptPart(0, 0, 2).In(760, 480, MenuWide, MenuTall));
        Assert.Equal(new Kept(380, 240, 380, 240), new KeptPart(1, 1, 2).In(760, 480, MenuWide, MenuTall));
    }

    [Theory]
    [InlineData(1520, 480)]
    [InlineData(300, 900)]
    [InlineData(64, 64)]
    [InlineData(4000, 3000)]
    public void What_is_kept_is_always_the_menus_shape_and_always_inside_the_picture(int wide, int tall)
    {
        foreach (double zoom in new[] { 1.0, 1.7, 4.0 })
        {
            foreach (double at in new[] { 0.0, 0.33, 1.0 })
            {
                Kept part = new KeptPart(at, 1 - at, zoom).In(wide, tall, MenuWide, MenuTall);

                // Its shape, or the picture would be pulled.
                Assert.Equal((double)MenuWide / MenuTall, part.Width / part.Height, 6);

                // Inside, or the menu's dark would show down one side.
                Assert.True(part.X >= -1e-9 && part.Y >= -1e-9, $"{part} starts outside {wide}x{tall}.");
                Assert.True(part.X + part.Width <= wide + 1e-9, $"{part} runs past the right of {wide}x{tall}.");
                Assert.True(part.Y + part.Height <= tall + 1e-9, $"{part} runs past the bottom of {wide}x{tall}.");
            }
        }
    }

    [Theory]
    [InlineData(-3.0, 9.0, 0.5, 0.0, 1.0, 1.0)]
    [InlineData(0.2, 0.8, 99.0, 0.2, 0.8, 4.0)]
    [InlineData(double.NaN, double.PositiveInfinity, double.NaN, 0.5, 0.5, 1.0)]
    public void Numbers_that_mean_nothing_are_brought_inside_what_they_can_mean(
        double across, double down, double zoom, double tidyAcross, double tidyDown, double tidyZoom)
    {
        Assert.Equal(new KeptPart(tidyAcross, tidyDown, tidyZoom), new KeptPart(across, down, zoom).Tidied());

        // And the sum never trusts that it was tidied first.
        Assert.Equal(
            new KeptPart(tidyAcross, tidyDown, tidyZoom).In(1520, 960, MenuWide, MenuTall),
            new KeptPart(across, down, zoom).In(1520, 960, MenuWide, MenuTall));
    }

    [Fact]
    public void A_picture_with_no_size_keeps_nothing_and_divides_by_nothing()
    {
        Assert.Equal(new Kept(0, 0, 0, 0), new KeptPart(0.3, 0.3, 2).In(0, 0, MenuWide, MenuTall));
        Assert.Equal(new Kept(0, 0, 1, 1), new Kept(0, 0, 0, 0).AsFractionsOf(0, 0));
        Assert.Equal(new KeptPart(0.3, 0.3, 2), new KeptPart(0.3, 0.3, 2).Dragged(0.5, 0.5, 0, 0, MenuWide, MenuTall));
    }

    [Fact]
    public void Dragging_the_picture_right_brings_its_left_into_the_frame()
    {
        // Twice the menu's width: the frame shows 760 of 1520, from 380.
        KeptPart dragged = KeptPart.TheMiddle.Dragged(0.25, 0, 1520, 480, MenuWide, MenuTall);

        // A quarter of the frame is 190 of the picture's pixels, so the
        // frame now starts at 190, a quarter of the way across the slack.
        Assert.Equal(190, dragged.In(1520, 480, MenuWide, MenuTall).X, 6);
        Assert.Equal(0.25, dragged.Across, 6);

        // And left again by the same puts it back.
        Assert.True(dragged.Dragged(-0.25, 0, 1520, 480, MenuWide, MenuTall).IsTheMiddle);
    }

    [Fact]
    public void A_drag_stops_at_the_pictures_edge()
    {
        KeptPart dragged = KeptPart.TheMiddle.Dragged(5, 0, 1520, 480, MenuWide, MenuTall);

        Assert.Equal(0, dragged.Across, 6);
        Assert.Equal(0, dragged.In(1520, 480, MenuWide, MenuTall).X, 6);

        Assert.Equal(1, KeptPart.TheMiddle.Dragged(-5, 0, 1520, 480, MenuWide, MenuTall).Across, 6);
    }

    [Fact]
    public void A_drag_the_way_there_is_no_more_picture_changes_nothing()
    {
        // Wide and exactly as tall as it needs to be: nothing to show up or down.
        KeptPart dragged = new KeptPart(0.3, 0.7).Dragged(0, 0.4, 1520, 480, MenuWide, MenuTall);

        Assert.Equal(new KeptPart(0.3, 0.7), dragged);
    }

    [Fact]
    public void Fractions_of_the_picture_are_what_a_thumbnail_of_any_size_can_show()
    {
        Kept part = new KeptPart(0, 0, 2).In(760, 480, MenuWide, MenuTall).AsFractionsOf(760, 480);

        Assert.Equal(new Kept(0, 0, 0.5, 0.5), part);
        Assert.Equal("0,0,0.5,0.5", part.ToString());
    }

    // ------------------------------------------------------------- the screen

    [Fact]
    public void There_is_a_part_to_choose_only_for_a_picture_filled_and_cropped()
    {
        MakeADisc screen = TheScreen(1520, 480);

        Assert.False(screen.Artwork.TheBackgroundCanBeFramed);

        screen.Artwork.Background = @"C:\art\back.png";
        Assert.True(screen.Artwork.TheBackgroundCanBeFramed);

        foreach (BackgroundFit other in new[] { BackgroundFit.Fit, BackgroundFit.Stretch, BackgroundFit.Tile })
        {
            screen.Artwork.HowTheBackgroundFits = WaysToFit.For(other);
            Assert.False(screen.Artwork.TheBackgroundCanBeFramed, $"{other} offered a part to choose.");
        }

        screen.Artwork.HowTheBackgroundFits = WaysToFit.For(BackgroundFit.Fill);
        Assert.True(screen.Artwork.TheBackgroundCanBeFramed);

        screen.Artwork.BackgroundColourText = "#1B3A4B";
        Assert.False(screen.Artwork.TheBackgroundCanBeFramed);
    }

    [Theory]
    [InlineData(BackgroundFit.Fill, "UniformToFill")]
    [InlineData(BackgroundFit.Fit, "Uniform")]
    [InlineData(BackgroundFit.Stretch, "Fill")]
    [InlineData(BackgroundFit.Tile, "None")]
    public void The_small_picture_is_drawn_the_way_the_list_says(BackgroundFit how, string drawn)
    {
        // Fitted inside, a wide picture showed its left third in the
        // dialog and all of itself on the disc.
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        List<string> told = [];
        PropertyChangedEventHandler heard206 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard206;
        screen.Work.PropertyChanged += heard206;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        screen.Artwork.HowTheBackgroundFits = WaysToFit.For(how);

        Assert.Equal(drawn, screen.Artwork.HowTheSmallPictureIsDrawn);
        Assert.Contains(nameof(TheArtwork.HowTheSmallPictureIsDrawn), told, StringComparer.Ordinal);

        // And every word is one WPF can draw by.
        Assert.Contains(drawn, TheWaysWpfDraws);
    }

    [Theory]
    [InlineData(BackgroundFit.Fill, false, false)]
    [InlineData(BackgroundFit.Fit, true, false)]
    [InlineData(BackgroundFit.Stretch, true, false)]
    [InlineData(BackgroundFit.Tile, false, true)]
    public void Exactly_one_thing_draws_the_small_picture_for_each_way_to_fit(
        BackgroundFit how, bool inOnePiece, bool tiled)
    {
        // The owner, on the recording of the four ways to fit: what the list
        // is changed to should show in the dialog as well as in the preview.
        MakeADisc screen = TheScreen(400, 100);
        screen.Artwork.Background = @"C:\art\banner.png";
        List<string> told = [];
        PropertyChangedEventHandler heard231 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard231;
        screen.Work.PropertyChanged += heard231;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        screen.Artwork.HowTheBackgroundFits = WaysToFit.For(how);

        Assert.Equal(inOnePiece, screen.Artwork.TheSmallPictureIsInOnePiece);
        Assert.Equal(tiled, screen.Artwork.TheSmallPictureIsTiled);
        Assert.Equal(how == BackgroundFit.Fill, screen.Artwork.TheBackgroundCanBeFramed);

        // One of the three, and never two at once or none.
        Assert.Single(
            new[] { screen.Artwork.TheSmallPictureIsInOnePiece, screen.Artwork.TheSmallPictureIsTiled, screen.Artwork.TheBackgroundCanBeFramed },
            each => each);

        foreach (string named in new[]
                 {
                     nameof(TheArtwork.TheSmallPictureIsInOnePiece), nameof(TheArtwork.TheSmallPictureIsTiled),
                     nameof(TheArtwork.TheTileInTheSmallPicture),
                 })
        {
            Assert.Contains(named, told, StringComparer.Ordinal);
        }
    }

    [Fact]
    public void With_no_picture_nothing_draws_one()
    {
        MakeADisc screen = TheScreen(400, 100);

        foreach (BackgroundFit how in Enum.GetValues<BackgroundFit>())
        {
            screen.Artwork.HowTheBackgroundFits = WaysToFit.For(how);

            Assert.False(screen.Artwork.TheSmallPictureIsInOnePiece);
            Assert.False(screen.Artwork.TheSmallPictureIsTiled);
            Assert.False(screen.Artwork.TheBackgroundCanBeFramed);
        }
    }

    [Theory]
    [InlineData(400, 100, 100, 25)]
    [InlineData(64, 64, 16, 16)]
    [InlineData(1520, 960, 380, 240)]
    public void A_tile_in_the_small_picture_is_the_picture_at_a_quarter_of_its_size(
        int wide, int tall, double tileWide, double tileTall)
    {
        // The menu is 760 by 480 and the small picture of it 190 by 120, so
        // a tile there is a quarter of the tile on the disc, from the same
        // corner. A 400 by 100 banner is seen nearly twice across and nearly
        // five times down in both.
        MakeADisc screen = TheScreen(wide, tall);
        screen.Artwork.Background = @"C:\art\banner.png";
        screen.Artwork.HowTheBackgroundFits = WaysToFit.For(BackgroundFit.Tile);

        Assert.Equal(new Kept(0, 0, tileWide, tileTall), screen.Artwork.TheTileInTheSmallPicture);
        Assert.Equal(CopyTheArtworkStep.MenuWidth / 190.0, TheArtwork.TheSmallPictureIsThisMuchSmaller);
        Assert.Equal(CopyTheArtworkStep.MenuHeight / 120.0, TheArtwork.TheSmallPictureIsThisMuchSmaller);
    }

    [Fact]
    public void A_picture_that_cannot_be_read_is_one_tile_and_divides_by_nothing()
    {
        MakeADisc screen = TheScreen(new PicturesOfOneSize(0, 0, readable: false));
        screen.Artwork.Background = @"C:\art\broken.png";
        screen.Artwork.HowTheBackgroundFits = WaysToFit.For(BackgroundFit.Tile);

        Assert.Equal(new Kept(0, 0, 190, 120), screen.Artwork.TheTileInTheSmallPicture);
    }

    [Fact]
    public void The_dialog_draws_a_tiled_picture_as_tiles_from_the_top_left_over_the_menus_own_dark()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement dialog = System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

        System.Xml.Linq.XElement tiles = Assert.Single(
            dialog.Descendants(xaml + "ImageBrush"), each => (string?)each.Attribute("ViewportUnits") == "Absolute");

        Assert.Equal("Tile", (string?)tiles.Attribute("TileMode"));
        Assert.Equal("{Binding Artwork.TheTileInTheSmallPicture, Converter={StaticResource AsARect}}", (string?)tiles.Attribute("Viewport"));

        // In the small picture's own pixels, or a tile would be a fraction
        // of the frame whatever size the picture is.
        Assert.Equal("Absolute", (string?)tiles.Attribute("ViewportUnits"));
        Assert.Equal("Left", (string?)tiles.Attribute("AlignmentX"));
        Assert.Equal("Top", (string?)tiles.Attribute("AlignmentY"));

        System.Xml.Linq.XElement holder = tiles.Ancestors(xaml + "Border").First();

        Assert.Equal(
            "{Binding Artwork.TheSmallPictureIsTiled, Converter={StaticResource WhenSo}}",
            (string?)holder.Attribute("Visibility"));
        Assert.Equal("True", (string?)holder.Attribute("ClipToBounds"));

        System.Xml.Linq.XElement picture = Assert.Single(
            dialog.Descendants(xaml + "Image"),
            each => (string?)each.Attribute("AutomationProperties.AutomationId") == "TheBackgroundPicture");

        Assert.Equal(
            "{Binding Artwork.TheSmallPictureIsInOnePiece, Converter={StaticResource WhenSo}}",
            (string?)picture.Attribute("Visibility"));

        // What a picture fitted inside leaves showing is the menu's dark,
        // on the disc and here.
        Assert.Contains(
            dialog.Descendants(xaml + "Border"),
            each => (string?)each.Attribute("Background") == "{DynamicResource TheMenusOwnDark}");
    }

    [Fact]
    public void The_dialogs_small_picture_asks_the_screen_how_to_draw_itself()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement picture = Assert.Single(
            System.Xml.Linq.XDocument.Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml"))
                .Root!.Descendants(xaml + "Image"),
            each => (string?)each.Attribute("AutomationProperties.AutomationId") == "TheBackgroundPicture");

        Assert.Equal("{Binding Artwork.HowTheSmallPictureIsDrawn}", (string?)picture.Attribute("Stretch"));
    }

    [Fact]
    public void Zooming_and_sliding_reach_the_disc_and_the_frame_shows_the_same_part()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";

        Assert.False(screen.Artwork.TheBackgroundIsFramed);
        Assert.Equal(new Kept(0.25, 0, 0.5, 1), screen.Artwork.WhatTheMenuKeeps);

        screen.Artwork.BackgroundZoom = 2;
        screen.Artwork.BackgroundAcross = 0;
        screen.Artwork.BackgroundDown = 1;

        Assert.Equal(new KeptPart(0, 1, 2), screen.AsAProject().Artwork!.Kept);
        Assert.True(screen.Artwork.TheBackgroundIsFramed);
        Assert.Equal(2, screen.Artwork.BackgroundZoom);
        Assert.Equal(0, screen.Artwork.BackgroundAcross);
        Assert.Equal(1, screen.Artwork.BackgroundDown);

        // The left quarter of the width, the bottom half of the height.
        Assert.Equal(new Kept(0, 0.5, 0.25, 0.5), screen.Artwork.WhatTheMenuKeeps);
    }

    [Fact]
    public void Turned_on_the_page_it_is_turned_in_the_frame_and_the_zoom_here_leaves_it_turned()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.TakeTheFramingFrom("{ \"backgroundKept\": { \"across\": 0.5, \"down\": 0.5, \"zoom\": 1, \"turned\": 90 } }");

        Assert.Equal(90, screen.Artwork.HowFarTheBackgroundIsTurned);
        Assert.True(screen.Artwork.TheBackgroundIsFramed);

        // On its side the menu is 480 wide and 760 tall in the picture.
        Kept lies = screen.Artwork.WhereThatLiesInTheFrame;
        Assert.Equal(480 / 760.0, lies.Width, 6);
        Assert.Equal(760 / 480.0, lies.Height, 6);
        Assert.Equal((1 - lies.Width) / 2, lies.X, 6);
        Assert.Equal((1 - lies.Height) / 2, lies.Y, 6);

        screen.Artwork.BackgroundZoom = 2;
        screen.Artwork.DragTheBackground(0.1, 0);
        Assert.Equal(90, screen.AsAProject().Artwork!.Kept!.Turned);
        Assert.Contains("\"Turned\": 90", Saved(screen), StringComparison.Ordinal);
        Assert.Equal(90, Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(Saved(screen))).Value.Artwork.BackgroundKept!.Turned);

        screen.Artwork.KeepTheMiddleOfTheBackground();
        Assert.Equal(0, screen.Artwork.HowFarTheBackgroundIsTurned);
    }

    [Fact]
    public void The_small_frame_turns_its_picture_about_its_own_middle()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement turn = Assert.Single(System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!.Descendants(xaml + "ImageBrush.Transform")).Elements().Single();

        Assert.Equal("{Binding Artwork.HowFarTheBackgroundIsTurned}", (string?)turn.Attribute("Angle"));
        Assert.Equal(("95", "60"), ((string?)turn.Attribute("CenterX"), (string?)turn.Attribute("CenterY")));
    }

    [Fact]
    public void Dragging_on_the_screen_uses_the_pictures_real_size()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";

        screen.Artwork.DragTheBackground(0.25, 0);

        Assert.Equal(0.25, screen.Artwork.BackgroundAcross, 6);
        Assert.Equal(0.125, screen.Artwork.WhatTheMenuKeeps.X, 6);
    }

    [Fact]
    public void The_picture_is_measured_once_however_far_it_is_dragged()
    {
        PicturesOfOneSize pictures = new(1520, 480);
        MakeADisc screen = TheScreen(pictures);
        screen.Artwork.Background = @"C:\art\back.png";
        int before = pictures.TimesAsked;

        for (int move = 0; move < 50; move++)
        {
            screen.Artwork.DragTheBackground(0.001, 0);
            _ = screen.Artwork.WhatTheMenuKeeps;
        }

        Assert.True(pictures.TimesAsked - before <= 1, $"Asked {pictures.TimesAsked - before} times in one drag.");
    }

    [Fact]
    public void Centre_puts_the_middle_back_and_leaves_nothing_behind()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundZoom = 3;
        screen.Artwork.DragTheBackground(0.4, 0.4);

        screen.Artwork.KeepTheMiddleOfTheBackground();

        Assert.False(screen.Artwork.TheBackgroundIsFramed);
        Assert.Null(screen.AsAProject().Artwork!.Kept);
        Assert.Equal(1, screen.Artwork.BackgroundZoom);
    }

    [Fact]
    public void Sliding_back_to_the_middle_by_hand_is_the_middle_too()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundAcross = 0.1;

        screen.Artwork.BackgroundAcross = 0.5;

        Assert.Null(screen.AsAProject().Artwork!.Kept);
        Assert.False(screen.Artwork.TheBackgroundIsFramed);
    }

    [Fact]
    public void Another_picture_starts_in_the_middle_and_the_same_one_chosen_again_does_not()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundZoom = 2;

        screen.Artwork.Background = @"C:\art\back.png";
        Assert.Equal(2, screen.Artwork.BackgroundZoom);

        screen.Artwork.Background = @"C:\art\another.png";
        Assert.Equal(1, screen.Artwork.BackgroundZoom);
        Assert.Null(screen.AsAProject().Artwork!.Kept);
    }

    [Fact]
    public void Clearing_the_picture_or_choosing_a_colour_takes_the_part_off()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundZoom = 2;

        screen.Artwork.Background = null;
        Assert.Null(screen.AsAProject().Artwork);

        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundZoom = 2;
        screen.Artwork.BackgroundColourText = "#1B3A4B";

        Assert.Null(screen.AsAProject().Artwork!.Kept);
    }

    [Fact]
    public void Nothing_is_kept_where_there_is_nothing_to_frame()
    {
        MakeADisc screen = TheScreen(1520, 480);

        // No picture at all.
        screen.Artwork.BackgroundZoom = 3;
        screen.Artwork.DragTheBackground(0.5, 0.5);
        Assert.Null(screen.AsAProject().Artwork);

        // A picture, tiled.
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.HowTheBackgroundFits = WaysToFit.For(BackgroundFit.Tile);
        screen.Artwork.BackgroundZoom = 3;
        screen.Artwork.DragTheBackground(0.5, 0.5);

        Assert.Null(screen.AsAProject().Artwork!.Kept);
    }

    [Fact]
    public void A_part_chosen_waits_while_the_picture_is_fitted_another_way()
    {
        // Somebody trying Fit and coming back should find their framing.
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundAcross = 0.1;

        screen.Artwork.HowTheBackgroundFits = WaysToFit.For(BackgroundFit.Fit);
        screen.Artwork.HowTheBackgroundFits = WaysToFit.For(BackgroundFit.Fill);

        Assert.Equal(0.1, screen.Artwork.BackgroundAcross);
    }

    [Fact]
    public void A_picture_that_cannot_be_read_shows_all_of_itself_and_breaks_nothing()
    {
        MakeADisc screen = TheScreen(new PicturesOfOneSize(0, 0, readable: false));
        screen.Artwork.Background = @"C:\art\broken.png";

        screen.Artwork.DragTheBackground(0.3, 0.3);
        screen.Artwork.BackgroundZoom = 2;

        Assert.Equal(new Kept(0, 0, 1, 1), screen.Artwork.WhatTheMenuKeeps);
    }

    [Fact]
    public void The_window_hears_about_everything_the_frame_shows()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        List<string> told = [];
        PropertyChangedEventHandler heard516 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard516;
        screen.Work.PropertyChanged += heard516;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        screen.Artwork.DragTheBackground(0.1, 0);

        foreach (string named in new[]
                 {
                     nameof(TheArtwork.WhatTheMenuKeeps), nameof(TheArtwork.BackgroundAcross),
                     nameof(TheArtwork.BackgroundDown), nameof(TheArtwork.BackgroundZoom),
                     nameof(TheArtwork.TheBackgroundIsFramed), nameof(TheArtwork.TheBackgroundCanBeFramed),
                 })
        {
            Assert.Contains(named, told, StringComparer.Ordinal);
        }
    }

    // -------------------------------------------------------- the copy step

    [Fact]
    public void The_frame_is_the_shape_the_disc_is_drawn_at()
    {
        Assert.Equal(MenuWide, CopyTheArtworkStep.MenuWidth);
        Assert.Equal(MenuTall, CopyTheArtworkStep.MenuHeight);
    }

    // ------------------------------------------------------ the project file

    [Fact]
    public void A_saved_project_carries_the_part_and_comes_back_with_it()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundZoom = 2.5;
        screen.Artwork.BackgroundAcross = 0.125;
        screen.Artwork.BackgroundDown = 1;

        string written = Saved(screen);

        Assert.Contains("\"BgKept\"", written, StringComparison.Ordinal);
        Assert.Contains("\"Across\": 0.125", written, StringComparison.Ordinal);
        Assert.Contains("\"Down\": 1", written, StringComparison.Ordinal);
        Assert.Contains("\"Zoom\": 2.5", written, StringComparison.Ordinal);

        OpenedProject back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(written)).Value;

        Assert.Equal(new KeptPart(0.125, 1, 2.5), back.Artwork.BackgroundKept);
    }

    [Fact]
    public void A_project_with_the_middle_kept_says_nothing_about_it()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.Artwork.Background = @"C:\art\back.png";

        string written = Saved(screen);

        Assert.DoesNotContain("BgKept", written, StringComparison.Ordinal);
        Assert.Null(Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(written)).Value.Artwork.BackgroundKept);
    }

    [Theory]
    [InlineData("\"BgKept\": { \"Across\": 7, \"Down\": -2, \"Zoom\": 900 }", 1.0, 0.0, 4.0)]
    [InlineData("\"BgKept\": { \"Across\": \"left\", \"Zoom\": 2 }", 0.5, 0.5, 2.0)]
    [InlineData("\"BgKept\": { }", 0.5, 0.5, 1.0)]
    public void Numbers_typed_into_a_file_are_tidied_on_the_way_in(
        string doctored, double across, double down, double zoom)
    {
        OpenedProject back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(Doctored(doctored))).Value;

        Assert.Equal(new KeptPart(across, down, zoom), back.Artwork.BackgroundKept);
    }

    [Theory]
    [InlineData("\"BgKept\": \"the left\"")]
    [InlineData("\"BgKept\": 3")]
    [InlineData("\"BgKept\": null")]
    public void Something_that_is_not_three_numbers_is_the_middle(string doctored)
    {
        OpenedProject back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(Doctored(doctored))).Value;

        Assert.Null(back.Artwork.BackgroundKept);
    }

    [Fact]
    public void An_opened_project_shows_its_part_in_the_frame()
    {
        MakeADisc screen = TheScreen(1520, 480);

        screen.OpenThis(new Reopened(
            new DiscProject(
                "OPENED",
                [AGame("Hollow Knight")],
                new DiscOptions(),
                Artwork: new DiscArtwork(BackgroundPath: @"C:\art\back.png").Keeping(new KeptPart(0, 0.5, 2)),
                Extras: null,
                AddOns: []),
            null,
            null,
            [],
            []));

        Assert.True(screen.Artwork.TheBackgroundIsFramed);
        Assert.Equal(2, screen.Artwork.BackgroundZoom);
        Assert.Equal(new Kept(0, 0.25, 0.25, 0.5), screen.Artwork.WhatTheMenuKeeps);
    }

    // ------------------------------------------------------------- the dialog

    [Fact]
    public void The_dialog_has_a_frame_a_slider_and_a_way_back_to_the_middle()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement dialog = System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

        // The frame's brush, which is the one told which part to show. The
        // dialog has another, for a picture that is tiled.
        System.Xml.Linq.XElement brush = Assert.Single(
            dialog.Descendants(xaml + "ImageBrush"), each => each.Attribute("Viewbox") is not null);

        Assert.Equal("{Binding Artwork.WhatTheMenuKeeps, Converter={StaticResource AsARect}}", (string?)brush.Attribute("Viewbox"));
        Assert.Equal("RelativeToBoundingBox", (string?)brush.Attribute("ViewboxUnits"));

        // Fill, because the part kept is the frame's shape already. Anything
        // else would crop it a second time.
        Assert.Equal("Fill", (string?)brush.Attribute("Stretch"));

        System.Xml.Linq.XElement slider = Assert.Single(
            dialog.Descendants(xaml + "Slider"),
            each => (string?)each.Attribute("AutomationProperties.AutomationId") == "BackgroundZoom");

        Assert.Equal("{Binding Artwork.BackgroundZoom}", (string?)slider.Attribute("Value"));
        Assert.Equal("1", (string?)slider.Attribute("Minimum"));
        Assert.Equal("{x:Static core:KeptPart.MostZoom}", (string?)slider.Attribute("Maximum"));
        Assert.False(string.IsNullOrWhiteSpace((string?)slider.Attribute("AutomationProperties.Name")));

        System.Xml.Linq.XElement centre = Assert.Single(
            dialog.Descendants(xaml + "Button"),
            each => (string?)each.Attribute("AutomationProperties.AutomationId") == "CentreTheBackground");

        Assert.Equal("{Binding Artwork.TheBackgroundIsFramed}", (string?)centre.Attribute("IsEnabled"));

        // The slider has no width of its own. At 120 wide, in a row of
        // fixed widths, it pushed Centre off the edge of the column, which
        // only the real window showed. It takes what the other two leave.
        Assert.Null(slider.Attribute("Width"));
        Assert.Equal(xaml + "Grid", slider.Parent!.Name);
        Assert.Same(slider.Parent, centre.Parent);
        Assert.Equal(
            ["Auto", "*", "Auto"],
            slider.Parent.Element(xaml + "Grid.ColumnDefinitions")!.Elements().Select(each => (string?)each.Attribute("Width")));
        Assert.Equal("1", (string?)slider.Attribute("Grid.Column"));
        Assert.Equal("2", (string?)centre.Attribute("Grid.Column"));

        // The frame's shape is the menu's, a quarter each way, inside a
        // margin of 2 and an edge of 1 on every side.
        System.Xml.Linq.XElement holder = brush.Ancestors(xaml + "Border").Last();

        Assert.Equal((MenuWide / 4) + 6, (int)holder.Attribute("Width")!);
        Assert.Equal((MenuTall / 4) + 6, (int)holder.Attribute("Height")!);
    }

    // ---------------------------------------------------------------- helpers

    private static string Saved(MakeADisc screen) =>
        TheProjectAsJson.Of(screen.AsAProject(), "2.0.5", "DVD5", @"C:\out", DateTimeOffset.UtcNow);

    /// <summary>A real saved project with one more thing written into it.</summary>
    private static string Doctored(string with)
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Adding.Add(AGame("Hollow Knight"));
        screen.Artwork.Background = @"C:\art\back.png";

        string written = Saved(screen).TrimEnd();

        Assert.EndsWith("}", written, StringComparison.Ordinal);

        return written[..^1].TrimEnd() + ",\n  " + with + "\n}";
    }

    private static GameFolder AGame(string name)
    {
        ListedFile only = new($"setup_{name}.exe", 1000);

        return new GameFolder(
            @"C:\games\somewhere", GameKind.GogInstaller, name, name, only, [only], [], null);
    }

    [Fact]
    public void The_arranging_page_and_the_zoom_here_are_the_one_framing()
    {
        // 11 December 2026: the owner asked for the zoom on the arranging
        // page to be the same setting as this one, not a second.
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        Action<string> saves = new WhatThePageSays(screen).Take;

        saves("{ \"format\": 1, \"backgroundKept\": { \"across\": 0.1, \"down\": 0.9, \"zoom\": 2.5 } }");

        Assert.Equal(2.5, screen.Artwork.BackgroundZoom, 6);
        Assert.Equal(0.1, screen.Artwork.BackgroundAcross, 6);
        Assert.Equal(0.9, screen.Artwork.BackgroundDown, 6);
        Assert.Equal(new KeptPart(0.1, 0.9, 2.5), screen.AsAProject().Artwork!.Kept);

        // A save that says nothing of it, which is every save before this
        // one and every page that has not touched it, changes nothing.
        saves("{ \"format\": 1, \"panel\": { \"left\": 20, \"top\": 20, \"width\": 200, \"height\": 200 } }");

        Assert.Equal(new KeptPart(0.1, 0.9, 2.5), screen.AsAProject().Artwork!.Kept);
        Assert.NotNull(screen.Options.Design);
    }

    [Fact]
    public void A_background_zoomed_here_while_the_page_is_open_is_not_put_back_by_its_next_save()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundZoom = 1.33333333;
        WhatThePageSays page = new(screen);

        screen.Artwork.BackgroundZoom = 2;
        page.Take("{ \"format\": 1, \"backgroundKept\": { \"across\": 0.5, \"down\": 0.5, \"zoom\": 1.3333 } }");
        Assert.Equal(2, screen.Artwork.BackgroundZoom, 6);

        // Framed on the page, and that undone there: both are taken.
        page.Take("{ \"format\": 1, \"backgroundKept\": { \"across\": 0.1, \"down\": 0.5, \"zoom\": 3 } }");
        Assert.Equal(3, screen.Artwork.BackgroundZoom, 6);
        page.Take("{ \"format\": 1, \"backgroundKept\": { \"across\": 0.5, \"down\": 0.5, \"zoom\": 1.3333 } }");
        Assert.Equal(1.3333, screen.Artwork.BackgroundZoom, 6);
    }

    [Fact]
    public void The_page_saving_what_is_already_kept_does_not_tell_the_window_it_changed()
    {
        // The page saves every 700 milliseconds of change and the window
        // reads it back: the same framing must not set the window going.
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundZoom = 2;
        List<string?> told = [];
        ((INotifyPropertyChanged)screen.Artwork).PropertyChanged += (_, e) => told.Add(e.PropertyName);

        screen.Artwork.TakeTheFramingFrom("{ \"backgroundKept\": { \"across\": 0.5, \"down\": 0.5, \"zoom\": 2 } }");

        Assert.Empty(told);
    }

    [Fact]
    public void A_framing_from_the_page_does_not_stick_to_a_picture_that_cannot_be_framed()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.HowTheBackgroundFits = WaysToFit.For(BackgroundFit.Tile);

        screen.Artwork.TakeTheFramingFrom("{ \"backgroundKept\": { \"across\": 0, \"down\": 0, \"zoom\": 3 } }");

        Assert.Null(screen.AsAProject().Artwork!.Kept);
    }

    [Fact]
    public void A_look_keeps_the_framing_and_puts_it_back_after_its_picture()
    {
        MakeADisc framedHere = TheScreen(1520, 480);
        framedHere.Artwork.Background = @"C:\art\back.png";
        framedHere.Artwork.BackgroundZoom = 3;
        framedHere.Artwork.BackgroundAcross = 0.2;
        LooksOnePlace looks = new();

        new KeepingALook(looks, @"C:\looks", ALookOnTheScreen.Of(framedHere)).Keep(@"C:\Users\me\framed.dwlook");
        Assert.Equal(new KeptPart(0.2, 0.5, 3), looks.Held!.Kept);

        // Onto a disc with a picture of its own, framed its own way: the
        // look's picture goes on and then the look's framing, since a picture
        // put on starts in the middle.
        MakeADisc another = TheScreen(1520, 480);
        another.Artwork.Background = @"C:\art\other.png";
        another.Artwork.BackgroundZoom = 1.5;

        new KeepingALook(looks, @"C:\looks", ALookOnTheScreen.Of(another)).Use(@"C:\Users\me\framed.dwlook");

        Assert.Equal(new KeptPart(0.2, 0.5, 3), another.AsAProject().Artwork!.Kept);
        Assert.Equal(3, another.Artwork.BackgroundZoom, 6);
    }

    [Fact]
    public void A_look_that_says_nothing_of_framing_leaves_its_picture_in_the_middle()
    {
        MakeADisc screen = TheScreen(1520, 480);
        screen.Artwork.Background = @"C:\art\back.png";
        screen.Artwork.BackgroundZoom = 2;
        LooksOnePlace looks = new() { Held = new AKeptLook(Background: @"C:\art\plain.png") };

        new KeepingALook(looks, @"C:\looks", ALookOnTheScreen.Of(screen)).Use(@"C:\a.dwlook");

        Assert.True(screen.Artwork.BackgroundZoom is 1);
        Assert.True(screen.AsAProject().Artwork!.WhatIsKept.IsTheMiddle);
    }

    /// <summary>One look, kept and used again, without a disk.</summary>
    private sealed class LooksOnePlace : ILooksAsFiles
    {
        public AKeptLook? Held { get; set; }

        public Refusal? Keep(AKeptLook look, string file)
        {
            Held = look;
            return null;
        }

        public Outcome<AKeptLook> Use(string file, string into) => Held!;
    }

    private static MakeADisc TheScreen(int wide, int tall) => TheScreen(new PicturesOfOneSize(wide, tall));

    private static MakeADisc TheScreen(PicturesOfOneSize pictures) =>
        new(new TheMachine(
            new NoEncoding(),
            new ABuilderThatDoesNothing(),
            new ImagesThatDoNothing(),
            new NoDrives(),
            new ABurnerThatDoesNothing(),
            new AnEraserThatDoesNothing(),
            new ADiskWithNothingOnIt(),
            new NoHashing(),
            new NothingIsRemembered(),
            new ATrayThatShuts(),
            new NothingIsReleased(),
            new NoPreview(),
            pictures,
            "2.0.0",
            _ => 1000,
            Patience: new AClockThatMovesItself().Patience));

    private sealed class PicturesOfOneSize(int wide, int tall, bool readable = true) : IImages
    {
        public int TimesAsked { get; private set; }

        public ImageFacts Read(string path)
        {
            TimesAsked++;

            return new ImageFacts(readable, wide, tall, readable ? null : "It cannot be read.");
        }

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null)
        {
        }
    }

    private sealed class NoEncoding : IAutorunEncoding
    {
        public string AsAutorunWillSeeIt(string text) => text;
    }

    private sealed class ABuilderThatDoesNothing : IBuildDiscs
    {
        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BuiltDiscs>>(new BuiltDiscs([]));
    }

    private sealed class NoDrives : IFindRecorders
    {
        public IReadOnlyList<Recorder> All() => [];
    }

    private sealed class ImagesThatDoNothing : IMakeImages
    {
        public Task<Outcome<MadeImage>> Make(
            string stagedFolder, string imagePath, string label, bool wantsLegacyFileSystems,
            int discNumber, int ofDiscs, IProgress<ImageProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<MadeImage>>(new MadeImage(imagePath, 0, null));
    }

    private sealed class ABurnerThatDoesNothing : IBurnDiscs
    {
        public Task<Outcome<BurnedDisc>> Burn(
            string imagePath, Recorder onto, IProgress<BurnProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BurnedDisc>>(Refusals.ThereIsNoDiscWriter());
    }

    private sealed class AnEraserThatDoesNothing : IEraseDiscs
    {
        public Task<Outcome<string>> BlankIt(
            Recorder disc, IProgress<EraseProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<string>>(Refusals.ThereIsNoDiscWriter());
    }

    private sealed class ATrayThatShuts : IWorkTheTray
    {
        public bool ShutIt(Recorder drive) => true;

        public bool CanShutItsOwnTray(Recorder drive) => true;
    }

    private sealed class ADiskWithNothingOnIt : IFileSystem
    {
        public bool FolderExists(string path) => false;

        public FolderListing List(string path) => new(path, []);
    }

    private sealed class NoHashing : IHasher
    {
        public string Sha256(string path, CancellationToken ct) => string.Empty;
    }

    private sealed class NothingIsRemembered : IKeepTheSetsPlace
    {
        public string? WhatItSays(string folder) => null;

        public void Leave(string folder, string text)
        {
        }
    }

    private sealed class NothingIsReleased : IAskWhatIsReleased
    {
        public Task<WhatWasReleased> TheLatest(CancellationToken ct) =>
            Task.FromResult(new WhatWasReleased(null, null, "no asking in a test"));
    }

    private sealed class NoPreview : IShowTheMenu
    {
        public Outcome<IReadOnlyList<string>> Write(
            DiscProject project, Medium medium, Func<string, long> sizeOf, string into) =>
            Refusals.ThereIsNothingToPutOnADisc();
    }
}
