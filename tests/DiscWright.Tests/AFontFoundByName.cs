using System.ComponentModel;
using System.Xml.Linq;

using DiscWright.Core;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// The box that finds an installed font by any part of its name. xniwo,
/// discwright#98, 8 December 2026: "A font search box would help finding a
/// specific font without scrolling a large list".
/// </summary>
/// <remarks>
/// The rule is held against a plainer way of saying the same thing, over
/// every word and every run of three letters of every name. The screen is
/// held without a window. That the real list in the real window holds only
/// what was found, and still chooses, was driven on the test machine.
/// </remarks>
public class AFontFoundByName
{
    private static readonly string[] Names =
    [
        "Arial", "Arial Black", "Bahnschrift", "Calibri", "Candara", "Comic Sans MS", "Consolas", "Constantia",
        "Corbel", "Courier New", "Ebrima", "Franklin Gothic Medium", "Gabriola", "Gadugi", "Georgia", "Impact",
        "Ink Free", "Lucida Console", "Lucida Sans Unicode", "Malgun Gothic", "Microsoft Sans Serif", "Palatino Linotype",
        "Segoe Print", "Segoe Script", "Segoe UI", "Segoe UI Black", "Segoe UI Emoji", "Sylfaen", "Tahoma",
        "Times New Roman", "Trebuchet MS", "Verdana", "Webdings", "Wingdings", "Press Start 2P", "Jersey 10",
    ];

    private static readonly AnInstalledFont[] Fonts =
        [.. Names.Select((name, at) => new AnInstalledFont(name, @"C:\Windows\Fonts\" + at + ".ttf", ForThisUserOnly: at % 7 == 0))];

    // ------------------------------------------------------------ the rule

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData(" \t \r\n ")]
    public void With_nothing_typed_it_is_every_font_and_the_very_list_that_was_given(string? sought)
    {
        Assert.Same(Fonts, TheFontsFound.Among(Fonts, sought));
        Assert.Equal(string.Empty, TheFontsFound.InWords(Fonts.Length, Fonts.Length, sought));
    }

    [Theory]
    [InlineData("sans", new[] { "Comic Sans MS", "Lucida Sans Unicode", "Microsoft Sans Serif" })]
    [InlineData("SANS", new[] { "Comic Sans MS", "Lucida Sans Unicode", "Microsoft Sans Serif" })]
    [InlineData("  sans  ", new[] { "Comic Sans MS", "Lucida Sans Unicode", "Microsoft Sans Serif" })]
    [InlineData("comic", new[] { "Comic Sans MS" })]
    [InlineData("uc s", new[] { "Lucida Console", "Lucida Sans Unicode", "Trebuchet MS" })]
    [InlineData("sans comic", new[] { "Comic Sans MS" })]
    [InlineData("comic sans", new[] { "Comic Sans MS" })]
    [InlineData("ms comic", new[] { "Comic Sans MS" })]
    [InlineData("segoe ui", new[] { "Segoe UI", "Segoe UI Black", "Segoe UI Emoji" })]
    [InlineData("ui segoe black", new[] { "Segoe UI Black" })]
    [InlineData("gothic", new[] { "Franklin Gothic Medium", "Malgun Gothic" })]
    [InlineData("2p", new[] { "Press Start 2P" })]
    [InlineData("10", new[] { "Jersey 10" })]
    [InlineData("dings", new[] { "Webdings", "Wingdings" })]
    [InlineData("arial", new[] { "Arial", "Arial Black" })]
    [InlineData("black", new[] { "Arial Black", "Segoe UI Black" })]
    [InlineData("new", new[] { "Courier New", "Times New Roman" })]
    [InlineData("zzz", new string[0])]
    [InlineData("arial zzz", new string[0])]
    [InlineData("arialblack", new string[0])]
    [InlineData("Ari al", new[] { "Arial", "Arial Black" })]
    public void What_is_typed_finds_the_fonts_with_every_word_of_it_in_their_names_in_the_lists_order(string sought, string[] found)
    {
        Assert.Equal(found, TheFontsFound.Among(Fonts, sought).Select(each => each.Name));
    }

    public static TheoryData<string> EveryWordAndEveryThreeLetters()
    {
        SortedSet<string> all = new(StringComparer.Ordinal);

        foreach (string name in Names)
        {
            foreach (string word in name.Split(' '))
            {
                all.Add(word);
                all.Add(word.ToUpperInvariant());
            }

            for (int at = 0; at + 3 <= name.Length; at++)
            {
                string run = name.Substring(at, 3);

                if (run.Trim().Length == 3 && !run.Contains(' ', StringComparison.Ordinal))
                {
                    all.Add(run.ToLowerInvariant());
                }
            }
        }

        return [.. all];
    }

    [Theory]
    [MemberData(nameof(EveryWordAndEveryThreeLetters))]
    public void Every_part_of_every_name_finds_just_the_names_it_is_in(string part)
    {
        // Said the plain way: put both in capitals and look for one in the other.
        string[] plainly = [.. Names.Where(name => name.ToUpperInvariant().Contains(part.ToUpperInvariant(), StringComparison.Ordinal))];

        Assert.NotEmpty(plainly);
        Assert.Equal(plainly, TheFontsFound.Among(Fonts, part).Select(each => each.Name));

        foreach (string name in Names)
        {
            Assert.Equal(plainly.Contains(name), TheFontsFound.Finds(name, part));
        }
    }

    public static TheoryData<string> EveryName() => [.. Names];

    [Theory]
    [MemberData(nameof(EveryName))]
    public void A_name_is_found_by_itself_by_its_words_turned_about_and_by_its_ends(string name)
    {
        string turned = string.Join(' ', name.Split(' ').Reverse());

        Assert.Contains(name, TheFontsFound.Among(Fonts, name).Select(each => each.Name));
        Assert.Contains(name, TheFontsFound.Among(Fonts, turned).Select(each => each.Name));
        Assert.Contains(name, TheFontsFound.Among(Fonts, name[..2]).Select(each => each.Name));
        Assert.Contains(name, TheFontsFound.Among(Fonts, name[^2..]).Select(each => each.Name));
        Assert.True(TheFontsFound.Finds(name, name.ToLowerInvariant()));
        Assert.False(TheFontsFound.Finds(name, name + "x"));
        Assert.False(TheFontsFound.Finds(name, name + " qqq"));
    }

    [Fact]
    public void What_is_found_are_the_fonts_themselves_with_their_files()
    {
        AnInstalledFont found = Assert.Single(TheFontsFound.Among(Fonts, "impact"));

        Assert.Same(Fonts[Array.IndexOf(Names, "Impact")], found);
    }

    [Fact]
    public void Looking_among_no_fonts_finds_none()
    {
        Assert.Empty(TheFontsFound.Among([], "arial"));
        Assert.Empty(TheFontsFound.Among([], null));
    }

    [Theory]
    [InlineData(0, 36, "zzz", "None by that name.")]
    [InlineData(1, 36, "impact", "1 of 36, in the list.")]
    [InlineData(2, 36, "arial", "2 of 36, in the list.")]
    [InlineData(36, 36, "a", "36 of 36, in the list.")]
    [InlineData(3, 412, "sans", "3 of 412, in the list.")]
    [InlineData(0, 0, "sans", "None by that name.")]
    [InlineData(5, 36, "", "")]
    [InlineData(5, 36, null, "")]
    [InlineData(5, 36, "  ", "")]
    public void How_many_were_found_is_said_only_while_something_is_typed(int found, int ofAll, string? sought, string said)
    {
        Assert.Equal(said, TheFontsFound.InWords(found, ofAll, sought));
    }

    // ------------------------------------------------------------ the screen

    private static (MakeADisc Screen, AFontOfOnesOwn.TheseFontsAreInstalled Machine) AScreen()
    {
        AFontOfOnesOwn.TheseFontsAreInstalled machine = new(Fonts);

        return (AFontOfOnesOwn.TheScreen(null, installed: machine), machine);
    }

    [Fact]
    public void With_nothing_typed_the_list_is_every_installed_font_and_nothing_is_said()
    {
        (MakeADisc screen, _) = AScreen();

        Assert.Equal(string.Empty, screen.Artwork.TheFontSought);
        Assert.Same(screen.Artwork.TheInstalledFonts, screen.Artwork.TheInstalledFontsFound);
        Assert.Equal(string.Empty, screen.Artwork.HowManyFontsWereFound);
    }

    [Fact]
    public void Typing_puts_what_was_found_in_the_list_says_how_many_and_tells_the_window()
    {
        (MakeADisc screen, _) = AScreen();
        List<string?> told = [];
        PropertyChangedEventHandler heard189 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard189;
        screen.Work.PropertyChanged += heard189;
        screen.Artwork.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.Artwork.TheFontSought = "sans";

        Assert.Equal(["Comic Sans MS", "Lucida Sans Unicode", "Microsoft Sans Serif"], screen.Artwork.TheInstalledFontsFound.Select(each => each.Name));
        Assert.Equal("3 of 36, in the list.", screen.Artwork.HowManyFontsWereFound);
        Assert.Equal(
            [nameof(TheArtwork.TheFontSought), nameof(TheArtwork.TheInstalledFontsFound), nameof(TheArtwork.HowManyFontsWereFound), nameof(TheArtwork.TheInstalledFont)],
            told);
    }

    [Fact]
    public void The_list_is_told_which_font_is_worn_after_it_is_told_its_rows()
    {
        (MakeADisc screen, _) = AScreen();
        List<string?> told = [];
        PropertyChangedEventHandler heard206 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard206;
        screen.Work.PropertyChanged += heard206;
        screen.Artwork.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.Artwork.TheFontSought = "a";

        Assert.True(told.IndexOf(nameof(TheArtwork.TheInstalledFontsFound)) < told.IndexOf(nameof(TheArtwork.TheInstalledFont)));
    }

    [Theory]
    [MemberData(nameof(EveryName))]
    public void Every_font_can_be_found_by_its_name_and_chosen_from_what_was_found(string name)
    {
        (MakeADisc screen, _) = AScreen();

        screen.Artwork.TheFontSought = name.ToLowerInvariant();

        AnInstalledFont found = Assert.Single(screen.Artwork.TheInstalledFontsFound, each => each.Name == name);

        screen.Artwork.TheInstalledFont = found;

        Assert.Equal(found.Path, screen.Artwork.MenuFontFile);
        Assert.Equal(found, screen.Artwork.TheInstalledFont);
        Assert.Contains(found, screen.Artwork.TheInstalledFontsFound);
    }

    [Fact]
    public void Typing_chooses_nothing_and_the_menu_wears_what_it_wore()
    {
        (MakeADisc screen, _) = AScreen();
        AnInstalledFont georgia = Fonts[Array.IndexOf(Names, "Georgia")];
        screen.Artwork.TheInstalledFont = georgia;
        DiscProject before = screen.AsAProject();

        foreach (string sought in new[] { "impact", "zzz", "sans", "geo", string.Empty })
        {
            screen.Artwork.TheFontSought = sought;

            Assert.Equal(georgia.Path, screen.Artwork.MenuFontFile);
            Assert.Equal(georgia, screen.Artwork.TheInstalledFont);
            Assert.Equal(before.Options, screen.AsAProject().Options);
        }
    }

    [Fact]
    public void Typing_with_no_font_chosen_chooses_none_even_when_one_is_found()
    {
        (MakeADisc screen, _) = AScreen();

        screen.Artwork.TheFontSought = "impact";

        Assert.Single(screen.Artwork.TheInstalledFontsFound);
        Assert.Null(screen.Artwork.MenuFontFile);
        Assert.Null(screen.Artwork.TheInstalledFont);
        Assert.Null(screen.AsAProject().Options.Look);
    }

    [Fact]
    public void The_font_worn_need_not_be_among_what_was_found()
    {
        (MakeADisc screen, _) = AScreen();
        AnInstalledFont georgia = Fonts[Array.IndexOf(Names, "Georgia")];
        screen.Artwork.TheInstalledFont = georgia;

        screen.Artwork.TheFontSought = "impact";

        Assert.DoesNotContain(georgia, screen.Artwork.TheInstalledFontsFound);
        Assert.Equal(georgia, screen.Artwork.TheInstalledFont);
    }

    [Fact]
    public void The_list_emptying_its_choice_as_its_rows_change_takes_no_font_off()
    {
        (MakeADisc screen, _) = AScreen();
        AnInstalledFont georgia = Fonts[Array.IndexOf(Names, "Georgia")];
        screen.Artwork.TheInstalledFont = georgia;
        screen.Artwork.TheFontSought = "impact";

        // What a list does when the font it showed is not in its new rows.
        screen.Artwork.TheInstalledFont = null;

        Assert.Equal(georgia.Path, screen.Artwork.MenuFontFile);
    }

    [Fact]
    public void Nothing_found_is_an_empty_list_and_says_so()
    {
        (MakeADisc screen, _) = AScreen();

        screen.Artwork.TheFontSought = "no such font";

        Assert.Empty(screen.Artwork.TheInstalledFontsFound);
        Assert.Equal("None by that name.", screen.Artwork.HowManyFontsWereFound);
    }

    [Fact]
    public void The_box_emptied_is_every_font_again_and_the_same_list_as_before()
    {
        (MakeADisc screen, _) = AScreen();
        IReadOnlyList<AnInstalledFont> all = screen.Artwork.TheInstalledFontsFound;

        screen.Artwork.TheFontSought = "sans";
        Assert.NotSame(all, screen.Artwork.TheInstalledFontsFound);

        screen.Artwork.TheFontSought = string.Empty;

        Assert.Same(all, screen.Artwork.TheInstalledFontsFound);
        Assert.Equal(string.Empty, screen.Artwork.HowManyFontsWereFound);
    }

    [Fact]
    public void Only_spaces_typed_is_nothing_typed()
    {
        (MakeADisc screen, _) = AScreen();

        screen.Artwork.TheFontSought = "   ";

        Assert.Same(screen.Artwork.TheInstalledFonts, screen.Artwork.TheInstalledFontsFound);
        Assert.Equal(string.Empty, screen.Artwork.HowManyFontsWereFound);
        Assert.Equal("   ", screen.Artwork.TheFontSought);
    }

    [Fact]
    public void The_list_is_the_same_one_each_time_it_is_looked_at_until_what_is_typed_changes()
    {
        (MakeADisc screen, _) = AScreen();

        screen.Artwork.TheFontSought = "segoe";
        IReadOnlyList<AnInstalledFont> first = screen.Artwork.TheInstalledFontsFound;

        Assert.Same(first, screen.Artwork.TheInstalledFontsFound);
        _ = screen.Artwork.HowManyFontsWereFound;
        Assert.Same(first, screen.Artwork.TheInstalledFontsFound);

        screen.Artwork.TheFontSought = "segoe ui";

        Assert.NotSame(first, screen.Artwork.TheInstalledFontsFound);
        Assert.Equal(3, screen.Artwork.TheInstalledFontsFound.Count);
    }

    [Fact]
    public void The_same_thing_typed_again_tells_nobody_anything()
    {
        (MakeADisc screen, _) = AScreen();
        screen.Artwork.TheFontSought = "sans";
        List<string?> told = [];
        PropertyChangedEventHandler heard351 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard351;
        screen.Work.PropertyChanged += heard351;
        screen.Artwork.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.Artwork.TheFontSought = "sans";

        Assert.Empty(told);
    }

    [Fact]
    public void Nothing_at_all_is_an_empty_box()
    {
        (MakeADisc screen, _) = AScreen();
        screen.Artwork.TheFontSought = "sans";

        screen.Artwork.TheFontSought = null!;

        Assert.Equal(string.Empty, screen.Artwork.TheFontSought);
        Assert.Same(screen.Artwork.TheInstalledFonts, screen.Artwork.TheInstalledFontsFound);
    }

    [Fact]
    public void The_machine_is_asked_for_its_fonts_once_however_much_is_typed()
    {
        (MakeADisc screen, AFontOfOnesOwn.TheseFontsAreInstalled machine) = AScreen();

        foreach (string sought in new[] { "s", "se", "seg", "sego", "segoe", string.Empty, "arial" })
        {
            screen.Artwork.TheFontSought = sought;
            _ = screen.Artwork.TheInstalledFontsFound.Count;
            _ = screen.Artwork.HowManyFontsWereFound;
        }

        Assert.Equal(1, machine.Asked);
    }

    [Fact]
    public void What_was_typed_is_no_part_of_the_project()
    {
        (MakeADisc screen, _) = AScreen();
        DiscProject before = screen.AsAProject();

        screen.Artwork.TheFontSought = "sans";

        Assert.Equal(before.Options, screen.AsAProject().Options);
    }

    // ------------------------------------------------------------ the dialog

    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static readonly XElement Dialog =
        XDocument.Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

    private static string? Id(XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

    [Fact]
    public void The_box_is_beside_the_list_and_is_read_as_it_is_typed()
    {
        XElement box = Assert.Single(Dialog.Descendants(Xaml + "TextBox"), each => Id(each) == "FindAFont");
        XElement list = Assert.Single(Dialog.Descendants(Xaml + "ComboBox"), each => Id(each) == "AnInstalledFont");

        Assert.Equal("{Binding Artwork.TheFontSought, UpdateSourceTrigger=PropertyChanged}", (string?)box.Attribute("Text"));
        Assert.Same(list.Parent, box.Parent);
        Assert.Equal("Horizontal", (string?)box.Parent!.Attribute("Orientation"));
        Assert.Equal("Find an installed font by name", (string?)box.Attribute("AutomationProperties.Name"));
        Assert.NotNull(box.Attribute("ToolTip"));
        Assert.Equal("Find", (string?)box.ElementsBeforeSelf(Xaml + "TextBlock").Last().Attribute("Text"));
    }

    [Fact]
    public void The_list_is_put_back_to_the_font_worn_when_its_rows_change_under_it()
    {
        // Seen in the real window: the box emptied, every font back, and the
        // list blank over a menu that wore one of them.
        XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";
        XElement box = Assert.Single(Dialog.Descendants(Xaml + "TextBox"), each => Id(each) == "FindAFont");
        XElement list = Assert.Single(Dialog.Descendants(Xaml + "ComboBox"), each => Id(each) == "AnInstalledFont");

        Assert.Equal("ShowTheFontWornAmongThoseFound", (string?)box.Attribute("TextChanged"));
        Assert.Equal("TheListOfInstalledFonts", (string?)list.Attribute(x + "Name"));

        string window = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml.cs")).Replace("\r\n", "\n", StringComparison.Ordinal);
        int from = window.IndexOf("private void ShowTheFontWornAmongThoseFound(object sender, TextChangedEventArgs e)", StringComparison.Ordinal);

        Assert.True(from >= 0);

        string handler = window[from..window.IndexOf("private int TheRowOfTheFontWorn()", from, StringComparison.Ordinal)];

        // Once this turn of the window is over, when the list has its rows.
        Assert.Contains("Dispatcher.BeginInvoke(\n            DispatcherPriority.Input,", handler, StringComparison.Ordinal);
        Assert.Contains("int worn = TheRowOfTheFontWorn();", handler, StringComparison.Ordinal);
        Assert.Contains("if (TheListOfInstalledFonts.SelectedIndex != worn)", handler, StringComparison.Ordinal);
        Assert.Contains("TheListOfInstalledFonts.SelectedIndex = worn;", handler, StringComparison.Ordinal);
    }

    [Fact]
    public void The_list_holds_what_was_found_and_keeps_its_width_whatever_that_is()
    {
        XElement list = Assert.Single(Dialog.Descendants(Xaml + "ComboBox"), each => Id(each) == "AnInstalledFont");

        Assert.Equal("{Binding Artwork.TheInstalledFontsFound}", (string?)list.Attribute("ItemsSource"));
        Assert.Equal("{Binding Artwork.TheInstalledFont}", (string?)list.Attribute("SelectedItem"));

        // A width of its own, or the box beside it would slide about as the
        // longest name found changed.
        Assert.Equal("190", (string?)list.Attribute("Width"));
        Assert.Null(list.Attribute("MinWidth"));
    }

    [Fact]
    public void How_many_were_found_is_said_beside_the_box_and_read_out()
    {
        XElement says = Assert.Single(Dialog.Descendants(Xaml + "TextBlock"), each => Id(each) == "HowManyFontsWereFound");

        Assert.Equal("{Binding Artwork.HowManyFontsWereFound}", (string?)says.Attribute("Text"));
        Assert.Equal("Polite", (string?)says.Attribute("AutomationProperties.LiveSetting"));
        Assert.Equal("FindAFont", Id(says.ElementsBeforeSelf().Last()));
    }

    [Fact]
    public void The_windows_keys_and_its_putting_back_go_by_the_rows_the_list_has()
    {
        string window = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml.cs"));

        Assert.Contains("[.. _screen.Artwork.TheInstalledFontsFound.Select(each => each.Name)],", window, StringComparison.Ordinal);
        Assert.Contains("_screen.Artwork.TheInstalledFontsFound.Count,", window, StringComparison.Ordinal);
        Assert.Contains("return Equals(_screen.Artwork.TheInstalledFont, _screen.Artwork.TheInstalledFontsFound[row]);", window, StringComparison.Ordinal);
        Assert.Contains("IReadOnlyList<AnInstalledFont> fonts = _screen.Artwork.TheInstalledFontsFound;", window, StringComparison.Ordinal);

        // And nowhere by all the fonts, whose rows are other rows.
        Assert.DoesNotContain("_screen.Artwork.TheInstalledFonts.", window, StringComparison.Ordinal);
        Assert.DoesNotContain("_screen.Artwork.TheInstalledFonts[", window, StringComparison.Ordinal);
        Assert.DoesNotContain("_screen.Artwork.TheInstalledFonts;", window, StringComparison.Ordinal);
    }
}
