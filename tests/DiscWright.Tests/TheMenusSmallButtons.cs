using System.Text.RegularExpressions;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The small buttons' shape and what shows behind them. xniwo,
/// discwright#98, 26 November 2026: "I may not notice as much with
/// alignment if a user could customise - and x or any other small button,
/// with optional rounded corners or custom transparency."
/// </summary>
/// <remarks>
/// Steps, as the text size and the width are, so nothing a project file
/// says reaches the page's style as anything but what this program wrote.
/// Whether a shape looks right is the real menu's, which was photographed.
/// </remarks>
public class TheMenusSmallButtons
{
    [Fact]
    public void The_steps_and_the_buttons_as_they_always_were_are_what_every_disc_has()
    {
        Assert.Equal(["Square", "Rounded", "Round"], MenuButtonShapes.All.Select(each => each.InWords));
        Assert.Equal(["As it is", "Lighter", "See-through", "None"], MenuButtonBackings.All.Select(each => each.InWords));
        Assert.Equal(MenuButtonShape.Square, default(MenuButtonShape));
        Assert.Equal(MenuButtonBacking.AsItIs, default(MenuButtonBacking));
        Assert.Equal(MenuButtonShape.Square, new MenuLook().ButtonShape);
        Assert.Equal(MenuButtonBacking.AsItIs, new MenuLook().ButtonBacking);
        Assert.Null(new MenuLook(ButtonShape: MenuButtonShape.Square, ButtonBacking: MenuButtonBacking.AsItIs).OrNothingWhenPlain());
        Assert.NotNull(new MenuLook(ButtonShape: MenuButtonShape.Round).OrNothingWhenPlain());
        Assert.NotNull(new MenuLook(ButtonBacking: MenuButtonBacking.None).OrNothingWhenPlain());
        Assert.Equal(Enum.GetValues<MenuButtonShape>().Length, MenuButtonShapes.All.Count);
        Assert.Equal(Enum.GetValues<MenuButtonBacking>().Length, MenuButtonBackings.All.Count);
        Assert.Equal("See-through", MenuButtonBackings.For(MenuButtonBacking.SeeThrough).ToString());
    }

    [Fact]
    public void Each_backing_lets_more_of_the_picture_through_than_the_one_before()
    {
        for (int at = 1; at < MenuButtonBackings.All.Count; at++)
        {
            Assert.True(MenuButtonBackings.All[at].Opacity < MenuButtonBackings.All[at - 1].Opacity);
        }

        Assert.Equal(0.85, MenuButtonBackings.All[0].Opacity);
        Assert.Equal(0, MenuButtonBackings.All[^1].Opacity);
    }

    [Theory]
    [InlineData(MenuButtonBacking.AsItIs, "background: #060E11; background: rgba(6, 14, 17, 0.85);")]
    [InlineData(MenuButtonBacking.Lighter, "background: #060E11; background: rgba(6, 14, 17, 0.55);")]
    [InlineData(MenuButtonBacking.SeeThrough, "background: #060E11; background: rgba(6, 14, 17, 0.25);")]
    [InlineData(MenuButtonBacking.None, "background: transparent;")]
    public void A_backing_is_written_the_way_the_style_wants_it_whatever_the_machines_decimal_point(MenuButtonBacking which, string style)
    {
        System.Globalization.CultureInfo was = System.Globalization.CultureInfo.CurrentCulture;

        try
        {
            // A comma for a decimal point would be a style the page ignores.
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");

            Assert.Equal(style, MenuButtonBackings.For(which).AsTheStyleHasIt);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = was;
        }
    }

    [Theory]
    [InlineData("Rounded", MenuButtonShape.Rounded)]
    [InlineData("round", MenuButtonShape.Round)]
    [InlineData(" square ", MenuButtonShape.Square)]
    [InlineData("oval", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("6px", null)]
    public void A_word_names_a_shape_or_none(string? word, MenuButtonShape? named) =>
        Assert.Equal(named, MenuButtonShapes.Named(word));

    [Theory]
    [InlineData("As it is", MenuButtonBacking.AsItIs)]
    [InlineData("AsItIs", MenuButtonBacking.AsItIs)]
    [InlineData("See-through", MenuButtonBacking.SeeThrough)]
    [InlineData("SeeThrough", MenuButtonBacking.SeeThrough)]
    [InlineData("see through", MenuButtonBacking.SeeThrough)]
    [InlineData("lighter", MenuButtonBacking.Lighter)]
    [InlineData("None", MenuButtonBacking.None)]
    [InlineData("0.5", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void A_word_names_a_backing_or_none(string? word, MenuButtonBacking? named) =>
        Assert.Equal(named, MenuButtonBackings.Named(word));

    [Fact]
    public void A_menu_as_it_always_was_has_square_nearly_solid_small_buttons()
    {
        string page = MenuWriter.MenuPage(AMenu(null));

        Assert.Equal(3, Count(page, "border: 1px solid #27353B; border-radius: 0;"));
        Assert.Equal(3, Count(page, "background: #060E11; background: rgba(6, 14, 17, 0.85); }"));
        Assert.DoesNotContain("%%", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MenuButtonShape.Rounded, "6px", "5px")]
    [InlineData(MenuButtonShape.Round, "50%", "50%")]
    public void A_shape_chosen_reaches_every_corner_button_and_the_cross_and_the_dash(MenuButtonShape which, string corner, string window)
    {
        string page = MenuWriter.MenuPage(AMenu(new MenuLook(ButtonShape: which)));

        Assert.Contains($"color: #CBD6DB; border: 1px solid #27353B; border-radius: {corner};", Rule(page, ".corner {"), StringComparison.Ordinal);
        Assert.Contains($"border-radius: {window};", Rule(page, "#shut {"), StringComparison.Ordinal);
        Assert.Contains($"border-radius: {window};", Rule(page, "#tuck {"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MenuButtonBacking.Lighter, "rgba(6, 14, 17, 0.55)")]
    [InlineData(MenuButtonBacking.SeeThrough, "rgba(6, 14, 17, 0.25)")]
    [InlineData(MenuButtonBacking.None, "background: transparent;")]
    public void A_backing_chosen_reaches_every_corner_button_and_the_cross_and_the_dash(MenuButtonBacking which, string backing)
    {
        string page = MenuWriter.MenuPage(AMenu(new MenuLook(ButtonBacking: which)));

        foreach (string rule in new[] { ".corner {", "#shut {", "#tuck {" })
        {
            Assert.Contains(backing, Rule(page, rule), StringComparison.Ordinal);
            Assert.DoesNotContain("0.85", Rule(page, rule), StringComparison.Ordinal);
        }

        // The list's own panel and buttons are not small buttons.
        Assert.Contains("background: #060E11; background: rgba(6, 14, 17, 0.58);", Rule(page, "#panel {"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_cross_still_turns_red_and_the_dash_still_lights_under_the_pointer()
    {
        string page = MenuWriter.MenuPage(AMenu(new MenuLook(ButtonShape: MenuButtonShape.Round, ButtonBacking: MenuButtonBacking.None)));

        Assert.Contains("#shut:hover { background: #C42B1C; border-color: #C42B1C; color: #FFFFFF; }", page, StringComparison.Ordinal);
        Assert.Contains("#tuck:hover { background: #1B2A30; border-color: #3A4A52; color: #FFFFFF; }", page, StringComparison.Ordinal);
    }

    [Fact]
    public void They_are_saved_with_the_project_last_in_the_look_and_come_back()
    {
        string saved = Saved(new MenuLook(ButtonShape: MenuButtonShape.Rounded, ButtonBacking: MenuButtonBacking.SeeThrough));

        Assert.Contains("\"ButtonShape\": \"Rounded\"", saved, StringComparison.Ordinal);
        Assert.Contains("\"ButtonBacking\": \"SeeThrough\"", saved, StringComparison.Ordinal);
        Assert.True(
            saved.IndexOf("\"ColumnWidth\"", StringComparison.Ordinal) < saved.IndexOf("\"ButtonShape\"", StringComparison.Ordinal)
                && saved.IndexOf("\"ButtonShape\"", StringComparison.Ordinal) < saved.IndexOf("\"ButtonBacking\"", StringComparison.Ordinal),
            "They go after everything an older version reads.");

        MenuLook back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value.Options.LookOrPlain;

        Assert.Equal(MenuButtonShape.Rounded, back.ButtonShape);
        Assert.Equal(MenuButtonBacking.SeeThrough, back.ButtonBacking);
    }

    [Fact]
    public void A_file_from_before_there_was_a_choice_or_with_words_that_name_none_has_them_as_they_were()
    {
        string saved = Saved(new MenuLook(ListOn: MenuSide.Left, ButtonShape: MenuButtonShape.Round, ButtonBacking: MenuButtonBacking.None));

        foreach ((string shape, string backing) in new[] { (string.Empty, string.Empty), ("\"ButtonShape\": \"oval\",", "\"ButtonBacking\": \"0.3\","), ("\"ButtonShape\": 4,", "\"ButtonBacking\": 0,") })
        {
            string doctored = Regex.Replace(
                saved,
                ",(\\s*)\"ButtonShape\": \"Round\"",
                match => shape.Length == 0 ? string.Empty : "," + match.Groups[1].Value + shape.TrimEnd(','));
            doctored = Regex.Replace(
                doctored,
                ",(\\s*)\"ButtonBacking\": \"None\"",
                match => backing.Length == 0 ? string.Empty : "," + match.Groups[1].Value + backing.TrimEnd(','));

            Assert.DoesNotContain("\"Round\"", doctored, StringComparison.Ordinal);
            Assert.DoesNotContain("\"None\"", doctored, StringComparison.Ordinal);

            MenuLook back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(doctored)).Value.Options.LookOrPlain;

            Assert.Equal(MenuButtonShape.Square, back.ButtonShape);
            Assert.Equal(MenuButtonBacking.AsItIs, back.ButtonBacking);
            Assert.Equal(MenuSide.Left, back.ListOn);
        }
    }

    [Fact]
    public void The_dialog_has_a_list_for_each_under_the_small_buttons_ticks()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement dialog = System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

        string? Id(System.Xml.Linq.XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

        foreach ((string id, string items, string chosen) in new[]
                 {
                     ("SmallButtonShape", "Look.TheSmallButtonsShapes", "Look.TheSmallButtonsShape"),
                     ("SmallButtonBacking", "Look.TheSmallButtonsBackings", "Look.TheSmallButtonsBacking"),
                 })
        {
            System.Xml.Linq.XElement list = Assert.Single(dialog.Descendants(xaml + "ComboBox"), each => Id(each) == id);

            Assert.Equal("{Binding " + items + "}", (string?)list.Attribute("ItemsSource"));
            Assert.Equal("{Binding " + chosen + "}", (string?)list.Attribute("SelectedItem"));
            Assert.Equal("InWords", (string?)list.Attribute("DisplayMemberPath"));
        }

        Assert.Equal(
            ["OpenTheDiscButton", "SmallButtonShape", "SmallButtonBacking", "WhereTheCornerButtonsSit"],
            dialog.Descendants().Select(Id).Where(each => each is "OpenTheDiscButton" or "SmallButtonShape" or "SmallButtonBacking" or "WhereTheCornerButtonsSit"));
    }

    // ---------------------------------------------------------------- helpers

    private static int Count(string text, string what) => text.Split(what).Length - 1;

    /// <summary>One rule of the page's style, from its selector to its closing brace.</summary>
    private static string Rule(string page, string selector)
    {
        int at = page.IndexOf("\n" + selector, StringComparison.Ordinal);

        Assert.True(at >= 0, "No rule " + selector);

        return page[at..page.IndexOf('}', at)];
    }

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
            "2.0.7",
            "DVD5",
            @"C:\out",
            DateTimeOffset.UtcNow);
    }
}
