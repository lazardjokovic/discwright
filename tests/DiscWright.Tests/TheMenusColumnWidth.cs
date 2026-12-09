using System.Text.RegularExpressions;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// How wide the menu's column is. xniwo, discwright#98, 26 November 2026:
/// "Being able to choose column width on the disc menu (eg with a numerical
/// value) would be useful to suit the change in font size. The change in
/// column width could affect the whole menu to be consistent."
/// </summary>
/// <remarks>
/// Four steps and no free number, as the text size is, so nothing a project
/// file says can reach the page's style as anything but a width this program
/// chose. That every screen is the same width follows from every screen
/// drawing in the one panel, which the real menu was photographed showing.
/// </remarks>
public class TheMenusColumnWidth
{
    [Fact]
    public void Four_steps_and_the_menu_as_it_always_was_is_the_one_every_disc_has()
    {
        Assert.Equal(["Narrower", "As it is", "Wider", "Widest"], MenuColumnWidths.All.Select(each => each.InWords));
        Assert.Equal(MenuColumnWidth.AsItIs, default(MenuColumnWidth));
        Assert.Equal(MenuColumnWidth.AsItIs, new MenuLook().ColumnWidth);
        Assert.Null(new MenuLook(ColumnWidth: MenuColumnWidth.AsItIs).OrNothingWhenPlain());
        Assert.NotNull(new MenuLook(ColumnWidth: MenuColumnWidth.Wider).OrNothingWhenPlain());

        AMenuColumnWidth asItWas = MenuColumnWidths.For(MenuColumnWidth.AsItIs);

        Assert.Equal(240, asItWas.Pixels);
        Assert.Equal(196, asItWas.ButtonPixels);
        Assert.Equal("As it is", asItWas.ToString());
        Assert.Equal(Enum.GetValues<MenuColumnWidth>().Length, MenuColumnWidths.All.Count);
    }

    [Fact]
    public void Each_step_is_wider_than_the_one_before_and_the_widest_leaves_the_picture_room_for_a_row_of_small_buttons()
    {
        for (int at = 1; at < MenuColumnWidths.All.Count; at++)
        {
            Assert.True(MenuColumnWidths.All[at].Pixels > MenuColumnWidths.All[at - 1].Pixels);
        }

        // More than half the 760 wide stage stays the picture's.
        Assert.True(MenuColumnWidths.All[^1].Pixels < 760 / 2);

        // Five small buttons, the most a disc has, 16 from the edge and 36
        // apart, end clear of the widest column on the other side.
        Assert.True(16 + (5 * 36) < 760 - MenuColumnWidths.All[^1].Pixels);

        // And on a menu with no frame, against the right edge, 74 in from
        // it for the window's own two.
        Assert.True(760 - 74 - (5 * 36) > MenuColumnWidths.All[^1].Pixels);

        // The narrowest still holds a dozen capitals at the menu's own size
        // before a word is drawn closer: twenty-one of them filled 192
        // pixels, measured in the real menu on 2026-11-22.
        Assert.True((MenuColumnWidths.All[0].ButtonPixels - 14) / (192.0 / 21) >= 12);
    }

    [Theory]
    [InlineData("Wider", MenuColumnWidth.Wider)]
    [InlineData("widest", MenuColumnWidth.Widest)]
    [InlineData("As it is", MenuColumnWidth.AsItIs)]
    [InlineData("AsItIs", MenuColumnWidth.AsItIs)]
    [InlineData(" narrower ", MenuColumnWidth.Narrower)]
    [InlineData("huge", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("320px", null)]
    [InlineData("320", null)]
    public void A_word_names_a_step_or_none(string? word, MenuColumnWidth? named) =>
        Assert.Equal(named, MenuColumnWidths.Named(word));

    [Fact]
    public void A_menu_as_it_always_was_is_written_at_the_width_it_always_had()
    {
        string page = MenuWriter.MenuPage(AMenu(null));

        Assert.Contains("#panel { position: absolute; right: 0; top: 0; width: 240px; height: 480px;", page, StringComparison.Ordinal);
        Assert.Contains("buttonWidth: 196", page, StringComparison.Ordinal);
        Assert.DoesNotContain("%%", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(MenuColumnWidth.Narrower, "210px", "166")]
    [InlineData(MenuColumnWidth.Wider, "280px", "236")]
    [InlineData(MenuColumnWidth.Widest, "320px", "276")]
    public void A_width_chosen_reaches_the_panel_and_how_much_of_a_name_is_kept(MenuColumnWidth which, string panel, string button)
    {
        string page = MenuWriter.MenuPage(AMenu(new MenuLook(ColumnWidth: which)));

        Assert.Contains($"#panel {{ position: absolute; right: 0; top: 0; width: {panel}; height: 480px;", page, StringComparison.Ordinal);
        Assert.Contains($"buttonWidth: {button}", page, StringComparison.Ordinal);

        // One panel, so one width: nothing else on the page says 240.
        Assert.DoesNotContain("240px", page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_width_does_not_move_the_text_size_and_the_text_size_does_not_move_the_width()
    {
        string both = MenuWriter.MenuPage(AMenu(new MenuLook(ColumnWidth: MenuColumnWidth.Widest, TextSize: MenuTextSize.Largest)));

        Assert.Contains("width: 320px; height: 480px;", both, StringComparison.Ordinal);
        Assert.Contains("padding-left: 14px; font-size: 14px; font-weight: bold;", both, StringComparison.Ordinal);
        Assert.Contains("buttonSize: 14", both, StringComparison.Ordinal);
    }

    [Fact]
    public void It_is_saved_with_the_project_last_in_the_look_and_comes_back()
    {
        string saved = Saved(new MenuLook(ColumnWidth: MenuColumnWidth.Widest));

        Assert.Contains("\"ColumnWidth\": \"Widest\"", saved, StringComparison.Ordinal);
        Assert.True(
            saved.IndexOf("\"TextSize\"", StringComparison.Ordinal) < saved.IndexOf("\"ColumnWidth\"", StringComparison.Ordinal),
            "The width goes after everything an older version reads.");
        Assert.Equal(
            MenuColumnWidth.Widest,
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value.Options.LookOrPlain.ColumnWidth);
    }

    [Fact]
    public void A_file_from_before_there_was_a_choice_or_with_a_word_that_names_none_is_the_width_as_it_was()
    {
        string saved = Saved(new MenuLook(ListOn: MenuSide.Left, ColumnWidth: MenuColumnWidth.Wider));

        foreach (string instead in new[] { string.Empty, "\"ColumnWidth\": \"enormous\",", "\"ColumnWidth\": 400," })
        {
            string doctored = Regex.Replace(
                saved,
                ",(\\s*)\"ColumnWidth\": \"Wider\"",
                match => instead.Length == 0 ? string.Empty : "," + match.Groups[1].Value + instead.TrimEnd(','));

            Assert.NotEqual(saved, doctored);

            MenuLook back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(doctored)).Value.Options.LookOrPlain;

            Assert.Equal(MenuColumnWidth.AsItIs, back.ColumnWidth);
            Assert.Equal(MenuSide.Left, back.ListOn);
        }
    }

    [Fact]
    public void The_dialog_has_a_list_for_it_under_the_text_size_and_the_samples_panel_follows()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement dialog = System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

        string? Id(System.Xml.Linq.XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

        System.Xml.Linq.XElement list = Assert.Single(dialog.Descendants(xaml + "ComboBox"), each => Id(each) == "MenuColumnWidth");

        Assert.Equal("{Binding Look.TheMenusColumnWidths}", (string?)list.Attribute("ItemsSource"));
        Assert.Equal("{Binding Look.TheMenusColumnWidth}", (string?)list.Attribute("SelectedItem"));
        Assert.Equal("InWords", (string?)list.Attribute("DisplayMemberPath"));
        Assert.Equal(
            ["MenuTextSize", "MenuColumnWidth"],
            dialog.Descendants().Select(Id).Where(each => each is "MenuTextSize" or "MenuColumnWidth"));

        // The sample's panel: the Border that holds its heading.
        System.Xml.Linq.XElement heading = Assert.Single(dialog.Descendants(xaml + "TextBlock"), each => Id(each) == "TheSampleHeading");
        System.Xml.Linq.XElement panel = heading.Ancestors(xaml + "Border").First();

        Assert.Equal("{Binding Look.TheSamplePanelWidth}", (string?)panel.Attribute("Width"));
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
            "2.0.7",
            "DVD5",
            @"C:\out",
            DateTimeOffset.UtcNow);
    }
}
