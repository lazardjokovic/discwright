using System.Text.RegularExpressions;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// How large the menu's heading and buttons are written. xniwo,
/// discwright#98, 23 November 2026: some fonts of his own came out "quite
/// small", and he asked to adjust the size "slightly", "up to the limit of
/// its confined space".
/// </summary>
/// <remarks>
/// Four steps and no free number, so nothing a project file says can reach
/// the page's style as anything but one of the sizes this program chose.
/// </remarks>
public class TheMenusTextSize
{
    [Fact]
    public void Four_steps_and_the_menu_as_it_always_was_is_the_one_every_disc_has()
    {
        Assert.Equal(["Smaller", "As it is", "Larger", "Largest"], MenuTextSizes.All.Select(each => each.InWords));
        Assert.Equal(MenuTextSize.AsItIs, default(MenuTextSize));
        Assert.Equal(MenuTextSize.AsItIs, new MenuLook().TextSize);

        AMenuTextSize asItWas = MenuTextSizes.For(MenuTextSize.AsItIs);

        Assert.Equal(11, asItWas.ButtonPixels);
        Assert.Equal(15, asItWas.HeadingPixels);
        Assert.Equal(20, asItWas.HeadingLinePixels);
        Assert.Equal("As it is", asItWas.ToString());
        Assert.Equal(Enum.GetValues<MenuTextSize>().Length, MenuTextSizes.All.Count);
    }

    [Fact]
    public void Each_step_is_larger_than_the_one_before_and_the_largest_still_fits_a_button()
    {
        for (int at = 1; at < MenuTextSizes.All.Count; at++)
        {
            Assert.True(MenuTextSizes.All[at].ButtonPixels > MenuTextSizes.All[at - 1].ButtonPixels);
            Assert.True(MenuTextSizes.All[at].HeadingPixels > MenuTextSizes.All[at - 1].HeadingPixels);
        }

        // A button is 38 high: its words with room above and below.
        Assert.True(MenuTextSizes.All[^1].ButtonPixels <= 14);

        // A heading's line always has room for its letters, so two lines of
        // it never write over each other, and never less than it had.
        foreach (AMenuTextSize each in MenuTextSizes.All)
        {
            Assert.True(each.HeadingLinePixels >= each.HeadingPixels + 5);
            Assert.True(each.HeadingLinePixels >= 20);
        }
    }

    [Theory]
    [InlineData("Larger", MenuTextSize.Larger)]
    [InlineData("largest", MenuTextSize.Largest)]
    [InlineData("As it is", MenuTextSize.AsItIs)]
    [InlineData("AsItIs", MenuTextSize.AsItIs)]
    [InlineData(" smaller ", MenuTextSize.Smaller)]
    [InlineData("huge", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("14px", null)]
    public void A_word_names_a_step_or_none(string? word, MenuTextSize? named) =>
        Assert.Equal(named, MenuTextSizes.Named(word));

    [Fact]
    public void A_menu_as_it_always_was_is_written_at_the_sizes_it_always_had()
    {
        string page = MenuWriter.MenuPage(AMenu(null));

        Assert.Contains("font-size: 15px; font-weight: bold; letter-spacing: 1.5px;", page, StringComparison.Ordinal);
        Assert.Contains("text-transform: uppercase; line-height: 20px; }", page, StringComparison.Ordinal);
        Assert.Contains("padding-left: 14px; font-size: 11px; font-weight: bold;", page, StringComparison.Ordinal);
        Assert.Contains("buttonSize: 11", page, StringComparison.Ordinal);
        Assert.DoesNotContain("%%", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MenuTextSize.Smaller, "13px", "20px", "10px", "10")]
    [InlineData(MenuTextSize.Larger, "17px", "22px", "13px", "13")]
    [InlineData(MenuTextSize.Largest, "19px", "24px", "14px", "14")]
    public void A_size_chosen_reaches_the_heading_the_buttons_and_the_squeeze(
        MenuTextSize which, string heading, string line, string button, string squeezedFrom)
    {
        string page = MenuWriter.MenuPage(AMenu(new MenuLook(TextSize: which)));

        Assert.Contains($"font-size: {heading}; font-weight: bold; letter-spacing: 1.5px;", page, StringComparison.Ordinal);
        Assert.Contains($"text-transform: uppercase; line-height: {line}; }}", page, StringComparison.Ordinal);
        Assert.Contains($"padding-left: 14px; font-size: {button}; font-weight: bold;", page, StringComparison.Ordinal);
        Assert.Contains($"buttonSize: {squeezedFrom}", page, StringComparison.Ordinal);
    }

    // ------------------------------------------------- the same height of letter

    [Fact]
    public void Tahoma_and_Verdana_are_written_at_the_steps_as_they_always_were()
    {
        foreach (MenuFont face in new[] { MenuFont.Tahoma, MenuFont.Verdana })
        {
            foreach (AMenuTextSize step in MenuTextSizes.All)
            {
                Assert.Equal(step, MenuTextSizes.ForTheLetters(new MenuLook(Font: face, TextSize: step.Which)));
            }
        }
    }

    [Theory]
    [InlineData(MenuFont.TrebuchetMs, MenuTextSize.AsItIs, 11, 15)]
    [InlineData(MenuFont.TrebuchetMs, MenuTextSize.Largest, 14, 19)]
    [InlineData(MenuFont.Georgia, MenuTextSize.AsItIs, 12, 16)]
    [InlineData(MenuFont.Georgia, MenuTextSize.Largest, 15, 20)]
    [InlineData(MenuFont.TimesNewRoman, MenuTextSize.Smaller, 11, 14)]
    [InlineData(MenuFont.TimesNewRoman, MenuTextSize.AsItIs, 12, 16)]
    [InlineData(MenuFont.TimesNewRoman, MenuTextSize.Largest, 15, 21)]
    [InlineData(MenuFont.CourierNew, MenuTextSize.Smaller, 12, 16)]
    [InlineData(MenuFont.CourierNew, MenuTextSize.AsItIs, 14, 18)]
    [InlineData(MenuFont.CourierNew, MenuTextSize.Larger, 16, 21)]
    [InlineData(MenuFont.CourierNew, MenuTextSize.Largest, 17, 23)]
    public void A_face_with_shorter_capitals_is_written_larger(MenuFont face, MenuTextSize which, int button, int heading)
    {
        AMenuTextSize written = MenuTextSizes.ForTheLetters(new MenuLook(Font: face, TextSize: which));

        Assert.Equal(button, written.ButtonPixels);
        Assert.Equal(heading, written.HeadingPixels);
        Assert.Equal(which, written.Which);
        Assert.Equal(MenuTextSizes.For(which).InWords, written.InWords);
    }

    [Fact]
    public void In_every_face_a_step_is_the_height_of_Tahomas_capitals_at_it_to_within_the_half_pixel_the_rounding_costs()
    {
        foreach (AMenuFont face in MenuFonts.All)
        {
            foreach (AMenuTextSize step in MenuTextSizes.All)
            {
                AMenuTextSize written = MenuTextSizes.ForTheLetters(new MenuLook(Font: face.Which, TextSize: step.Which));

                Assert.InRange(
                    written.ButtonPixels * face.CapHeight,
                    (step.ButtonPixels * MenuTextSizes.TahomasCapHeight) - (0.5 * face.CapHeight) - 1e-9,
                    (step.ButtonPixels * MenuTextSizes.TahomasCapHeight) + (0.5 * face.CapHeight) + 1e-9);
                Assert.InRange(
                    written.HeadingPixels * face.CapHeight,
                    (step.HeadingPixels * MenuTextSizes.TahomasCapHeight) - (0.5 * face.CapHeight) - 1e-9,
                    (step.HeadingPixels * MenuTextSizes.TahomasCapHeight) + (0.5 * face.CapHeight) + 1e-9);
            }
        }
    }

    [Theory]
    [InlineData(MenuFont.Tahoma, "tahomabd.ttf")]
    [InlineData(MenuFont.Verdana, "verdanab.ttf")]
    [InlineData(MenuFont.TrebuchetMs, "trebucbd.ttf")]
    [InlineData(MenuFont.Georgia, "georgiab.ttf")]
    [InlineData(MenuFont.TimesNewRoman, "timesbd.ttf")]
    [InlineData(MenuFont.CourierNew, "courbd.ttf")]
    public void Each_faces_capitals_are_what_its_bold_file_on_this_machine_says(MenuFont face, string file)
    {
        string path = APath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), file);

        Assert.Equal(AFontForTheMenu.CapHeightOf(File.ReadAllBytes(path)), MenuFonts.For(face).CapHeight);
    }

    [Fact]
    public void A_font_of_ones_own_goes_by_its_own_capitals_and_not_the_faces_from_the_list()
    {
        MenuLook courier = new(Font: MenuFont.CourierNew);

        Assert.Equal(MenuTextSizes.For(MenuTextSize.AsItIs), MenuTextSizes.ForTheLetters(courier, MenuTextSizes.TahomasCapHeight));
        Assert.Equal(14, MenuTextSizes.ForTheLetters(courier).ButtonPixels);
        Assert.Equal(14, MenuTextSizes.ForTheLetters(new MenuLook(), MenuFonts.For(MenuFont.CourierNew).CapHeight).ButtonPixels);
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(0.3)]
    [InlineData(0.95)]
    [InlineData(5.0)]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void However_odd_a_fonts_figure_every_step_stays_in_order_inside_a_button_and_where_the_squeeze_can_read_it(double capitals)
    {
        AMenuTextSize[] steps = [.. MenuTextSizes.All.Select(each =>
            MenuTextSizes.ForTheLetters(new MenuLook(TextSize: each.Which), capitals))];

        for (int at = 0; at < steps.Length; at++)
        {
            // menu.js takes a button's size from 8 to 20 and nothing else.
            Assert.InRange(steps[at].ButtonPixels, 8, 20);
            Assert.True(steps[at].HeadingLinePixels >= steps[at].HeadingPixels + 5);
            Assert.InRange(
                (double)steps[at].ButtonPixels / MenuTextSizes.All[at].ButtonPixels,
                MenuTextSizes.AtTheMostSmaller - 0.05,
                MenuTextSizes.AtTheMostLarger + 0.05);

            if (at > 0)
            {
                Assert.True(steps[at].ButtonPixels > steps[at - 1].ButtonPixels);
                Assert.True(steps[at].HeadingPixels > steps[at - 1].HeadingPixels);
            }
        }
    }

    [Theory]
    [InlineData(MenuFont.CourierNew, MenuTextSize.AsItIs, "18px", "23px", "14px", "14")]
    [InlineData(MenuFont.CourierNew, MenuTextSize.Largest, "23px", "28px", "17px", "17")]
    [InlineData(MenuFont.Georgia, MenuTextSize.Larger, "18px", "23px", "14px", "14")]
    [InlineData(MenuFont.Verdana, MenuTextSize.Largest, "19px", "24px", "14px", "14")]
    public void The_page_is_written_at_the_faces_own_sizes_and_the_squeeze_starts_from_them(
        MenuFont face, MenuTextSize which, string heading, string line, string button, string squeezedFrom)
    {
        string page = MenuWriter.MenuPage(AMenu(new MenuLook(Font: face, TextSize: which)));

        Assert.Contains($"font-size: {heading}; font-weight: bold; letter-spacing: 1.5px;", page, StringComparison.Ordinal);
        Assert.Contains($"text-transform: uppercase; line-height: {line}; }}", page, StringComparison.Ordinal);
        Assert.Contains($"padding-left: 14px; font-size: {button}; font-weight: bold;", page, StringComparison.Ordinal);
        Assert.Contains($"buttonSize: {squeezedFrom}", page, StringComparison.Ordinal);
    }

    [Fact]
    public void It_is_saved_with_the_project_and_comes_back()
    {
        string saved = Saved(new MenuLook(TextSize: MenuTextSize.Largest));

        Assert.Contains("\"TextSize\": \"Largest\"", saved, StringComparison.Ordinal);
        Assert.Equal(
            MenuTextSize.Largest,
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value.Options.LookOrPlain.TextSize);
    }

    [Fact]
    public void A_file_from_before_there_was_a_choice_or_with_a_word_that_names_none_is_the_size_as_it_was()
    {
        string saved = Saved(new MenuLook(ListOn: MenuSide.Left, TextSize: MenuTextSize.Larger));

        foreach (string instead in new[] { string.Empty, "\"TextSize\": \"enormous\",", "\"TextSize\": 40," })
        {
            // The key as written, and the comma that separates it from the
            // one before, taken out or swapped: the file stays readable.
            string doctored = Regex.Replace(
                saved,
                ",(\\s*)\"TextSize\": \"Larger\"",
                match => instead.Length == 0 ? string.Empty : "," + match.Groups[1].Value + instead.TrimEnd(','));

            Assert.NotEqual(saved, doctored);

            MenuLook back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(doctored)).Value.Options.LookOrPlain;

            Assert.Equal(MenuTextSize.AsItIs, back.TextSize);
            Assert.Equal(MenuSide.Left, back.ListOn);
        }
    }

    [Fact]
    public void The_dialog_has_a_list_for_it_and_the_sample_follows()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement dialog = System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

        string? Id(System.Xml.Linq.XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

        System.Xml.Linq.XElement list = Assert.Single(dialog.Descendants(xaml + "ComboBox"), each => Id(each) == "MenuTextSize");

        Assert.Equal("{Binding Look.TheMenusTextSizes}", (string?)list.Attribute("ItemsSource"));
        Assert.Equal("{Binding Look.TheMenusTextSize}", (string?)list.Attribute("SelectedItem"));
        Assert.Equal("InWords", (string?)list.Attribute("DisplayMemberPath"));

        Assert.Equal(
            "{Binding Look.TheSampleHeadingSize}",
            (string?)Assert.Single(dialog.Descendants(xaml + "TextBlock"), each => Id(each) == "TheSampleHeading").Attribute("FontSize"));
        Assert.Equal(
            "{Binding Look.TheSampleButtonSize}",
            (string?)Assert.Single(dialog.Descendants(xaml + "TextBlock"), each => Id(each) == "TheSampleButton").Attribute("FontSize"));
    }

    // ---------------------------------------------------------------- helpers

    private static MenuFacts AMenu(MenuLook? look) =>
        new("Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true, Look: look);

    private static string Saved(MenuLook look)
    {
        ListedFile only = new("setup_hollow_knight.exe", 1000);

        return TheProjectAsJson.Of(
            new DiscProject(
                "HOLLOW KNIGHT",
                [new GameFolder(@"C:\games\Hollow Knight", GameKind.GogInstaller, "Hollow Knight", "Hollow Knight", only, [only], [], null)],
                new DiscOptions(Look: look),
                Artwork: null,
                Extras: null,
                AddOns: []),
            "2.0.6",
            "DVD5",
            @"C:\out",
            DateTimeOffset.UtcNow);
    }
}
