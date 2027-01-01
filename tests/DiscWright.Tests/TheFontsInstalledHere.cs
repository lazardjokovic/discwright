using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// A font installed on this machine for the menu to wear. xniwo,
/// discwright#98, 26 November 2026: "an option to select from installed
/// system fonts. This would prevent someone who has a system font they wish
/// to use having to download and select it externally."
/// </summary>
/// <remarks>
/// What the list is made of is tested from what Windows lists, held here,
/// and once against the real lists on this machine. That a font chosen
/// from it goes onto the disc is the font of one's own, tested in
/// <see cref="AFontOfOnesOwn"/>.
/// </remarks>
public class TheFontsInstalledHere
{
    private const string WindowsFonts = @"C:\Windows\Fonts";

    [Fact]
    public void A_font_is_offered_by_its_name_without_what_Windows_adds_and_from_the_folder_its_file_is_in()
    {
        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [("Trajan Pro Bold (OpenType)", @"C:\Users\someone\AppData\Local\Microsoft\Windows\Fonts\TrajanPro-Bold.otf")],
            [("Georgia (TrueType)", "georgia.ttf"), ("Arial Bold", "ARIALBD.TTF")],
            WindowsFonts);

        Assert.Equal(
            [
                new AnInstalledFont("Trajan Pro Bold", @"C:\Users\someone\AppData\Local\Microsoft\Windows\Fonts\TrajanPro-Bold.otf", true),
                new AnInstalledFont("Arial Bold", @"C:\Windows\Fonts\ARIALBD.TTF", false),
                new AnInstalledFont("Georgia", @"C:\Windows\Fonts\georgia.ttf", false),
            ],
            fonts);
        Assert.Equal("Georgia", fonts[2].ToString());
    }

    [Fact]
    public void Only_a_file_holding_one_font_is_offered()
    {
        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [],
            [
                ("Cambria & Cambria Math (TrueType)", "cambria.ttc"),
                ("Modern & Roman & Script", "modern.fon"),
                ("Courier 10,12,15", "COURE.FON"),
                ("Somebody's (TrueType)", "somebody.woff"),
                ("Georgia (TrueType)", "georgia.ttf"),
                ("An OpenType one", "Something.OTF"),
            ],
            WindowsFonts);

        Assert.Equal(["An OpenType one", "Georgia"], fonts.Select(each => each.Name));
    }

    [Fact]
    public void The_users_own_come_first_each_part_in_the_order_of_its_names()
    {
        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [("zebra", @"D:\mine\zebra.ttf"), ("Apple", @"D:\mine\apple.ttf")],
            [("Verdana", "verdana.ttf"), ("arial", "arial.ttf")],
            WindowsFonts);

        Assert.Equal(["Apple", "zebra", "arial", "Verdana"], fonts.Select(each => each.Name));
        Assert.Equal([true, true, false, false], fonts.Select(each => each.ForThisUserOnly));
    }

    [Fact]
    public void A_file_listed_twice_is_offered_once_as_the_users_own()
    {
        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [("Mine", @"C:\Windows\Fonts\shared.ttf")],
            [("Shared (TrueType)", "SHARED.ttf"), ("Shared again", "shared.ttf")],
            WindowsFonts);

        AnInstalledFont only = Assert.Single(fonts);

        Assert.Equal("Mine", only.Name);
        Assert.True(only.ForThisUserOnly);
    }

    // xniwo, discwright#98, 8 December 2026: Windows listed codicon-0.0.36.ttf
    // and the file was not there. Offered, it could only ever be an error.
    [Fact]
    public void A_font_Windows_lists_whose_file_has_gone_is_not_offered()
    {
        List<string> asked = [];

        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [("Alien League (TrueType)", @"C:\Users\someone\AppData\Local\Microsoft\Windows\Fonts\alien.ttf"), ("Gone too (TrueType)", @"D:\was\here.ttf")],
            [("Candara (TrueType)", "candara.ttf"), ("codicon (TrueType)", "codicon-0.0.36.ttf"), ("Comic Sans MS (TrueType)", "comic.ttf")],
            WindowsFonts,
            path =>
            {
                asked.Add(path);

                return !path.EndsWith("codicon-0.0.36.ttf", StringComparison.Ordinal) && !path.EndsWith("here.ttf", StringComparison.Ordinal);
            });

        Assert.Equal(["Alien League", "Candara", "Comic Sans MS"], fonts.Select(each => each.Name));

        // Asked about the file where it would be, not about the bare name.
        Assert.Contains(@"C:\Windows\Fonts\codicon-0.0.36.ttf", asked);
        Assert.Contains(@"D:\was\here.ttf", asked);
    }

    [Fact]
    public void With_nobody_to_ask_whether_a_file_is_there_Windows_is_taken_at_its_word()
    {
        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [], [("codicon (TrueType)", "codicon-0.0.36.ttf")], WindowsFonts);

        Assert.Equal(["codicon"], fonts.Select(each => each.Name));
    }

    [Fact]
    public void Every_font_this_machine_offers_is_in_a_file_that_is_there()
    {
        IReadOnlyList<AnInstalledFont> fonts = new WindowsInstalledFonts().List();

        Assert.NotEmpty(fonts);
        Assert.All(fonts, each => Assert.True(File.Exists(each.Path), each.Path));
    }

    [Fact]
    public void The_machines_own_list_asks_whether_each_file_is_there()
    {
        string code = File.ReadAllText(Repository.File("src", "DiscWright.Platform", "WindowsInstalledFonts.cs"));

        Assert.Contains("Environment.GetFolderPath(Environment.SpecialFolder.Fonts),", code, StringComparison.Ordinal);
        Assert.Contains("File.Exists);", code, StringComparison.Ordinal);
    }

    [Fact]
    public void A_listing_with_no_name_or_no_file_is_passed_over()
    {
        IReadOnlyList<AnInstalledFont> fonts = InstalledFonts.From(
            [("", @"D:\mine\nameless.ttf"), (" (TrueType)", @"D:\mine\only-the-suffix.ttf")],
            [("No file", ""), ("Spaces", "   "), ("Georgia", "  georgia.ttf  ")],
            WindowsFonts);

        Assert.Equal([new AnInstalledFont("Georgia", @"C:\Windows\Fonts\georgia.ttf", false)], fonts);
    }

    [Fact]
    public void The_dialog_has_a_list_of_them_under_the_file_of_ones_own_and_says_what_a_maker_says()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement dialog = System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

        string? Id(System.Xml.Linq.XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

        System.Xml.Linq.XElement list = Assert.Single(dialog.Descendants(xaml + "ComboBox"), each => Id(each) == "AnInstalledFont");

        Assert.Equal("{Binding Artwork.TheInstalledFontsFound}", (string?)list.Attribute("ItemsSource"));
        Assert.Equal("{Binding Artwork.TheInstalledFont}", (string?)list.Attribute("SelectedItem"));
        Assert.Equal("Name", (string?)list.Attribute("DisplayMemberPath"));

        // The keys in it are the window's own, and the list's are off: see
        // TypingIntoAList.
        Assert.Equal("False", (string?)list.Attribute("IsTextSearchEnabled"));
        Assert.Equal("TypeInTheInstalledFonts", (string?)list.Attribute("PreviewTextInput"));
        Assert.Equal("StepThroughTheInstalledFonts", (string?)list.Attribute("PreviewKeyDown"));
        Assert.Equal("ShowTheFontTheMenuWears", (string?)list.Attribute("SelectionChanged"));

        System.Xml.Linq.XElement maker = Assert.Single(dialog.Descendants(xaml + "TextBlock"), each => Id(each) == "WhatThatFontsMakerSays");

        Assert.Equal("{Binding Artwork.WhatThatFontsMakerSays}", (string?)maker.Attribute("Text"));

        // And how the menu will draw it, under that, shown only when there is something to say.
        System.Xml.Linq.XElement drawn = Assert.Single(dialog.Descendants(xaml + "TextBlock"), each => Id(each) == "HowTheMenuDrawsThatFont");

        Assert.Equal("{Binding Artwork.HowTheMenuDrawsThatFont}", (string?)drawn.Attribute("Text"));
        Assert.Equal("{Binding Artwork.HowTheMenuDrawsThatFont, Converter={StaticResource WhenAnything}}", (string?)drawn.Attribute("Visibility"));
        Assert.Same(maker, drawn.ElementsBeforeSelf().Last());

        Assert.Equal(
            ["MenuFont", "ChooseTheMenuFont", "AnInstalledFont", "WhyNotThatFont", "WhatThatFontsMakerSays"],
            dialog.Descendants().Select(Id).Where(each => each is "MenuFont" or "ChooseTheMenuFont" or "AnInstalledFont" or "WhyNotThatFont" or "WhatThatFontsMakerSays"));
    }

    [Fact]
    public void The_app_hands_the_window_the_real_list()
    {
        string app = File.ReadAllText(Repository.File("src", "DiscWright.App", "App.xaml.cs"));

        Assert.Contains("InstalledFonts: new WindowsInstalledFonts()", app, StringComparison.Ordinal);
    }

    [Fact]
    public void The_real_lists_on_this_machine_offer_Georgia_from_Windows_own_folder_and_no_collection()
    {
        IReadOnlyList<AnInstalledFont> fonts = new WindowsInstalledFonts().List();
        string folder = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

        Assert.Contains(fonts, each => each.Name == "Georgia" && string.Equals(each.Path, Path.Combine(folder, "georgia.ttf"), StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(fonts, each => each.Path.EndsWith(".ttc", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(fonts, each => each.Path.EndsWith(".fon", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(fonts, each => each.Name.EndsWith("(TrueType)", StringComparison.Ordinal));

        // Every one is a file that is there, and the first few, read, are
        // fonts the menu can wear.
        Assert.All(fonts, each => Assert.True(File.Exists(each.Path), each.Path + " is listed and is not there."));
        Assert.All(fonts.Take(8), each => Assert.Null(AFontForTheMenu.WhyNot(File.ReadAllBytes(each.Path))));
    }
}
