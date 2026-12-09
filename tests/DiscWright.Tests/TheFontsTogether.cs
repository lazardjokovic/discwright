using System.ComponentModel;
using System.Xml.Linq;

using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The three places a font can be chosen sit together, a line under them
/// says which the menu wears, and the size, the colour and the width of
/// what is written come after. xniwo, discwright#98, 8 December 2026: "it
/// might not always be clear to a user what one has been chosen from a
/// menu, since more than one font type and a font path can show on screen
/// at the same time", "grouping font choices together with Colour and Width
/// underneath, and a way to show what font is active (or with a message
/// somewhere stating the exact font in use ...) could be useful".
/// </summary>
/// <remarks>
/// The line's words are held here every way round, and the order of the
/// dialog. That the screen says the line and says it again when a font
/// changes is in <see cref="AFontOfOnesOwn"/>, beside the fonts it is about.
/// </remarks>
public class TheFontsTogether
{
    private static readonly string[] Faces = [.. MenuFonts.All.Select(each => each.InWords)];

    // ------------------------------------------------------------ the line

    public static TheoryData<string> EveryFace() => [.. MenuFonts.All.Select(each => each.InWords)];

    [Theory]
    [MemberData(nameof(EveryFace))]
    public void With_no_font_of_ones_own_the_menu_wears_the_face_from_the_list(string face)
    {
        Assert.Equal($"The menu wears {face}.", WhichFontTheMenuWears.InWords(face, null, null));
    }

    public static TheoryData<string, string?, string?> NoFileEveryWay()
    {
        TheoryData<string, string?, string?> rows = [];

        foreach (string face in MenuFonts.All.Select(each => each.InWords))
        {
            foreach (string? file in new[] { null, string.Empty, " ", "   ", "\t" })
            {
                foreach (string? installed in new[] { null, string.Empty, "Georgia", "  " })
                {
                    rows.Add(face, file, installed);
                }
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(NoFileEveryWay))]
    public void No_file_is_no_font_of_ones_own_whatever_else_is_said(string face, string? file, string? installed)
    {
        // An installed font's name with no file behind it is nobody's choice.
        Assert.Equal($"The menu wears {face}.", WhichFontTheMenuWears.InWords(face, file, installed));
    }

    public static TheoryData<string, string, string> AnInstalledFontOverEveryFace()
    {
        TheoryData<string, string, string> rows = [];

        foreach (string face in MenuFonts.All.Select(each => each.InWords))
        {
            foreach ((string file, string name) in new[]
            {
                (@"C:\Windows\Fonts\georgia.ttf", "Georgia"),
                (@"C:\Windows\Fonts\comic.ttf", "Comic Sans MS"),
                (@"C:\Users\someone\AppData\Local\Microsoft\Windows\Fonts\alien.ttf", "Alien League"),
                (@"D:\fonts\8514oem.ttf", "8514oem"),
            })
            {
                rows.Add(face, file, name);
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(AnInstalledFontOverEveryFace))]
    public void An_installed_font_is_named_as_Windows_names_it_and_the_face_is_what_an_old_PC_wears(string face, string file, string name)
    {
        string line = WhichFontTheMenuWears.InWords(face, file, name);

        Assert.Equal($"The menu wears {name}, the font of your own. A PC too old to load it wears {face}.", line);
        Assert.DoesNotContain(file, line, StringComparison.Ordinal);
    }

    public static TheoryData<string, string, string> AFileOverEveryFace()
    {
        TheoryData<string, string, string> rows = [];

        foreach (string face in MenuFonts.All.Select(each => each.InWords))
        {
            foreach ((string file, string name) in new[]
            {
                (@"C:\fonts\Trajan Pro.otf", "Trajan Pro.otf"),
                ("C:/fonts/Trajan Pro.otf", "Trajan Pro.otf"),
                (@"C:\fonts/mixed\strokes/one.woff", "one.woff"),
                ("alone.ttf", "alone.ttf"),
                (@"\\server\share\fonts\far.ttf", "far.ttf"),
                (@"  C:\fonts\with room.ttf  ", "with room.ttf"),
                (@"C:\fonts\a folder\", "a folder"),
                (@"C:\fonts\no extension", "no extension"),
                (@"C:\fonts\two.dots.in.it.ttf", "two.dots.in.it.ttf"),
            })
            {
                rows.Add(face, file, name);
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(AFileOverEveryFace))]
    public void A_file_that_is_no_installed_font_is_named_by_its_own_name_and_not_its_path(string face, string file, string name)
    {
        foreach (string? installed in new[] { null, string.Empty, "  " })
        {
            Assert.Equal(
                $"The menu wears {name}, the font of your own. A PC too old to load it wears {face}.",
                WhichFontTheMenuWears.InWords(face, file, installed));
        }
    }

    [Fact]
    public void A_path_that_is_only_strokes_is_said_as_it_is_and_nothing_falls_over()
    {
        Assert.Equal(
            @"The menu wears \, the font of your own. A PC too old to load it wears Tahoma.",
            WhichFontTheMenuWears.InWords("Tahoma", @"\", null));
        Assert.Equal(
            "The menu wears ///, the font of your own. A PC too old to load it wears Tahoma.",
            WhichFontTheMenuWears.InWords("Tahoma", "///", null));
    }

    [Fact]
    public void An_installed_fonts_name_is_said_without_the_room_round_it()
    {
        Assert.Equal(
            "The menu wears Georgia, the font of your own. A PC too old to load it wears Verdana.",
            WhichFontTheMenuWears.InWords("Verdana", @"C:\Windows\Fonts\georgia.ttf", "  Georgia "));
    }

    [Fact]
    public void The_line_never_names_two_fonts_of_ones_own_and_always_ends_a_sentence()
    {
        foreach (string face in Faces)
        {
            foreach (string? file in new[] { null, @"C:\fonts\one.ttf" })
            {
                foreach (string? installed in new[] { null, "Georgia" })
                {
                    string line = WhichFontTheMenuWears.InWords(face, file, installed);

                    Assert.StartsWith("The menu wears ", line, StringComparison.Ordinal);
                    Assert.EndsWith(".", line, StringComparison.Ordinal);
                    Assert.InRange(line.Split("the font of your own").Length, 1, 2);
                    Assert.Contains(face, line, StringComparison.Ordinal);
                }
            }
        }
    }

    // ------------------------------------------------------------ the dialog

    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly XElement Dialog =
        XDocument.Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

    private static string? Id(XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

    private static readonly string[] InOrder = [.. Dialog.Descendants().Select(Id).OfType<string>()];

    [Fact]
    public void The_three_places_a_font_is_chosen_come_one_after_another_with_nothing_else_between()
    {
        int font = Array.IndexOf(InOrder, "MenuFont");
        int says = Array.IndexOf(InOrder, "WhichFontTheMenuWears");

        Assert.True(font >= 0 && says > font);
        string[] together = ["MenuFont", "TheMenuFontFile", "ChooseTheMenuFont", "ClearTheMenuFont", "AnInstalledFont", "FindAFont", "HowManyFontsWereFound", "WhichFontTheMenuWears"];

        Assert.Equal(together, InOrder[font..(says + 1)]);
    }

    [Fact]
    public void What_is_said_about_a_font_comes_straight_after_the_line_that_names_it()
    {
        int says = Array.IndexOf(InOrder, "WhichFontTheMenuWears");

        string[] said = ["WhyNotThatFont", "WhatThatFontsMakerSays"];

        Assert.Equal(said, InOrder[(says + 1)..(says + 3)]);
    }

    [Theory]
    [InlineData("MenuHeading", "MenuFont")]
    [InlineData("WhatThatFontsMakerSays", "MenuTextSize")]
    [InlineData("MenuTextSize", "TheInksOffered")]
    [InlineData("TheInksOffered", "MenuInkText")]
    [InlineData("MenuInkText", "MenuColumnWidth")]
    [InlineData("WhatTheInkSays", "MenuColumnWidth")]
    [InlineData("MenuColumnWidth", "MenuHeadingHidden")]
    [InlineData("AnInstalledFont", "MenuTextSize")]
    [InlineData("AnInstalledFont", "MenuColumnWidth")]
    public void The_size_the_colour_and_the_width_come_after_the_fonts_in_that_order(string first, string then)
    {
        int one = Array.IndexOf(InOrder, first);
        int other = Array.IndexOf(InOrder, then);

        Assert.True(one >= 0, $"No {first}.");
        Assert.True(other > one, $"{then} is not after {first}.");
    }

    [Theory]
    [InlineData("MenuTextSize")]
    [InlineData("MenuColumnWidth")]
    public void Nothing_that_is_not_a_font_sits_among_the_fonts(string notAFont)
    {
        int font = Array.IndexOf(InOrder, "MenuFont");
        int says = Array.IndexOf(InOrder, "WhichFontTheMenuWears");

        Assert.DoesNotContain(notAFont, InOrder[font..says]);
    }

    [Theory]
    [InlineData("MenuFont")]
    [InlineData("TheMenuFontFile")]
    [InlineData("AnInstalledFont")]
    [InlineData("WhichFontTheMenuWears")]
    [InlineData("MenuTextSize")]
    [InlineData("MenuColumnWidth")]
    [InlineData("MenuInkText")]
    public void Each_is_there_once(string id)
    {
        Assert.Single(InOrder, each => each == id);
    }

    [Fact]
    public void The_line_shows_what_the_screen_says_under_the_boxes_and_wraps()
    {
        XElement line = Assert.Single(Dialog.Descendants(Xaml + "TextBlock"), each => Id(each) == "WhichFontTheMenuWears");

        Assert.Equal("{Binding WhichFontTheMenuWears}", (string?)line.Attribute("Text"));
        Assert.Equal("Wrap", (string?)line.Attribute("TextWrapping"));

        // In from the left as far as the labels are wide, so it sits under the boxes.
        Assert.StartsWith("110,", (string?)line.Attribute("Margin"), StringComparison.Ordinal);

        // Always there: there is always a font the menu wears.
        Assert.Null(line.Attribute("Visibility"));
    }

    [Theory]
    [InlineData("Text size", "MenuTextSize")]
    [InlineData("Column width", "MenuColumnWidth")]
    public void A_row_that_moved_kept_its_label_and_its_list(string label, string id)
    {
        XElement list = Assert.Single(Dialog.Descendants(Xaml + "ComboBox"), each => Id(each) == id);
        XElement row = list.Parent!;

        Assert.Equal("Grid", row.Name.LocalName);
        Assert.Equal(label, (string?)row.Elements(Xaml + "TextBlock").Single().Attribute("Text"));
        Assert.Equal("0,8,0,0", (string?)row.Attribute("Margin"));
    }

    [Theory]
    [InlineData("a face chosen in the list")]
    [InlineData("a font file chosen")]
    [InlineData("a project opened")]
    public void The_screen_says_it_again_wherever_it_says_the_samples_font_again(string how)
    {
        // Once a check that the line after each announcement of the sample's
        // font in MakeADisc announced this line too. Since 9 December 2026
        // the sample is the menu's look's, an area of its own, and the line is
        // the screen's, so the promise is held by doing each thing that
        // changes the sample's font and listening to both.
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        List<string?> look = [];
        List<string?> said = [];
        screen.Look.PropertyChanged += (_, moved) => look.Add(moved.PropertyName);
        PropertyChangedEventHandler heard291 = (_, moved) => said.Add(moved.PropertyName);
        screen.PropertyChanged += heard291;
        screen.Work.PropertyChanged += heard291;

        switch (how)
        {
            case "a face chosen in the list":
                screen.Look.TheMenusFont = MenuFonts.For(MenuFont.Georgia);
                break;
            case "a font file chosen":
                screen.Artwork.MenuFontFile = @"D:\fonts\mine.ttf";
                break;
            default:
                screen.OpenThis(new Reopened(
                    new DiscProject(
                        "OPENED",
                        [],
                        new DiscOptions(Look: new MenuLook(Font: MenuFont.Georgia)),
                        Artwork: null,
                        Extras: null,
                        AddOns: []),
                    null,
                    null,
                    [],
                    []));
                break;
        }

        Assert.Contains(nameof(ViewModels.Areas.TheMenusLook.TheSampleFont), look);
        Assert.Contains(nameof(MakeADisc.WhichFontTheMenuWears), said);
    }
}
