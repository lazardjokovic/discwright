using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

using DiscWright.Core;
using DiscWright.Menu;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// How loud the menu's music plays and how loud its own sounds, each chosen
/// by itself in five steps. xniwo, discwright#98, 8 December 2026: "Volume
/// control for music/menu effects within settings, or an editor with a live
/// test, would be useful so external volume editing isn't necessary."
/// </summary>
/// <remarks>
/// Held here from the list in the dialog to the figure the page is given:
/// the steps, the project file there and back, every pair of the two
/// through the writer, and the screen. What the page does with the figure
/// runs under cscript in <see cref="TheMenusSounds"/>. That a real player
/// is quieter and louder for it was heard, and read off the player, in the
/// real menu on the test machine.
/// </remarks>
public partial class HowLoudTheMenuIs
{
    private static readonly MenuLoudness[] Steps = Enum.GetValues<MenuLoudness>();

    // ------------------------------------------------------------ the steps

    [Fact]
    public void Five_steps_quietest_first_and_the_menu_as_it_always_was_is_the_one_every_disc_has()
    {
        Assert.Equal(
            ["Quietest", "Quieter", "As it is", "Louder", "Loudest"],
            MenuLoudnesses.All.Select(each => each.InWords));

        // The first of the enum, so a look nobody touched has it.
        Assert.Equal(MenuLoudness.AsItIs, default(MenuLoudness));
        Assert.Equal(MenuLoudness.AsItIs, MenuLook.Plain.MusicLoudness);
        Assert.Equal(MenuLoudness.AsItIs, MenuLook.Plain.SoundsLoudness);
        Assert.Equal(MenuLoudness.AsItIs, new MenuLook().MusicLoudness);
        Assert.Equal(MenuLoudness.AsItIs, new MenuLook().SoundsLoudness);
    }

    [Fact]
    public void As_it_is_is_what_the_menu_always_played_at()
    {
        AMenuLoudness asItIs = MenuLoudnesses.For(MenuLoudness.AsItIs);

        Assert.Equal(55, asItIs.ForMusic);
        Assert.Equal(80, asItIs.ForSounds);
        Assert.Equal(55, MenuLoudnesses.TheMusicAsItWas);
        Assert.Equal(80, MenuLoudnesses.TheSoundsAsTheyWere);
    }

    [Fact]
    public void Each_step_is_louder_than_the_one_before_for_the_music_and_for_the_sounds()
    {
        IReadOnlyList<AMenuLoudness> all = MenuLoudnesses.All;

        for (int at = 1; at < all.Count; at++)
        {
            Assert.True(all[at].ForMusic > all[at - 1].ForMusic, $"{all[at].InWords} is no louder for music.");
            Assert.True(all[at].ForSounds > all[at - 1].ForSounds, $"{all[at].InWords} is no louder for sounds.");
        }
    }

    [Fact]
    public void The_quietest_can_be_heard_and_the_loudest_is_all_the_player_has()
    {
        Assert.InRange(MenuLoudnesses.All[0].ForMusic, 10, 30);
        Assert.InRange(MenuLoudnesses.All[0].ForSounds, 10, 40);
        Assert.Equal(100, MenuLoudnesses.All[^1].ForMusic);
        Assert.Equal(100, MenuLoudnesses.All[^1].ForSounds);
    }

    public static TheoryData<MenuLoudness> EveryStep() => [.. Enum.GetValues<MenuLoudness>()];

    [Theory]
    [MemberData(nameof(EveryStep))]
    public void Every_step_is_in_the_list_once_and_is_a_figure_the_player_takes(MenuLoudness step)
    {
        AMenuLoudness row = Assert.Single(MenuLoudnesses.All, each => each.Which == step);

        Assert.Same(row, MenuLoudnesses.For(step));
        Assert.InRange(row.ForMusic, 1, 100);
        Assert.InRange(row.ForSounds, 1, 100);
        Assert.Equal(row.InWords, row.ToString());
    }

    [Theory]
    [MemberData(nameof(EveryStep))]
    public void At_every_step_the_sounds_are_no_quieter_than_the_music(MenuLoudness step)
    {
        // So a press is heard over the tune when both lists say the same.
        Assert.True(MenuLoudnesses.For(step).ForSounds >= MenuLoudnesses.For(step).ForMusic);
    }

    [Fact]
    public void There_are_as_many_rows_as_steps()
    {
        Assert.Equal(Steps.Length, MenuLoudnesses.All.Count);
        Assert.Equal(5, Steps.Length);
    }

    // ------------------------------------------------------------ the words

    [Theory]
    [InlineData("Quietest", MenuLoudness.Quietest)]
    [InlineData("quietest", MenuLoudness.Quietest)]
    [InlineData("QUIETER", MenuLoudness.Quieter)]
    [InlineData("As it is", MenuLoudness.AsItIs)]
    [InlineData("AsItIs", MenuLoudness.AsItIs)]
    [InlineData("as it is", MenuLoudness.AsItIs)]
    [InlineData(" asitis ", MenuLoudness.AsItIs)]
    [InlineData("Louder", MenuLoudness.Louder)]
    [InlineData("Loudest", MenuLoudness.Loudest)]
    [InlineData("  Loudest  ", MenuLoudness.Loudest)]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("loud", null)]
    [InlineData("11", null)]
    [InlineData("100", null)]
    [InlineData("55", null)]
    [InlineData("0", null)]
    [InlineData("Loudest; alert(1)", null)]
    [InlineData("Off", null)]
    [InlineData("Mute", null)]
    public void A_word_names_a_step_or_none(string? word, MenuLoudness? named) =>
        Assert.Equal(named, MenuLoudnesses.Named(word));

    [Theory]
    [MemberData(nameof(EveryStep))]
    public void Every_step_is_named_by_its_own_name_and_by_the_lists_words(MenuLoudness step)
    {
        Assert.Equal(step, MenuLoudnesses.Named(step.ToString()));
        Assert.Equal(step, MenuLoudnesses.Named(MenuLoudnesses.For(step).InWords));
        Assert.Equal(step, MenuLoudnesses.Named(MenuLoudnesses.For(step).InWords.ToUpperInvariant()));
        Assert.Equal(step, MenuLoudnesses.Named(step.ToString().ToLowerInvariant()));
    }

    // ------------------------------------------------------------ the page

    public static TheoryData<MenuLoudness, MenuLoudness> EveryPair()
    {
        TheoryData<MenuLoudness, MenuLoudness> rows = [];

        foreach (MenuLoudness music in Enum.GetValues<MenuLoudness>())
        {
            foreach (MenuLoudness sounds in Enum.GetValues<MenuLoudness>())
            {
                rows.Add(music, sounds);
            }
        }

        return rows;
    }

    [Fact]
    public void A_menu_as_it_always_was_is_given_the_figures_it_always_played_at()
    {
        foreach (MenuLook? look in new[] { null, MenuLook.Plain, new MenuLook(ListOn: MenuSide.Left) })
        {
            string page = MenuWriter.MenuPage(AMenu(look));

            Assert.Contains("    musicVolume: 55,\n", page, StringComparison.Ordinal);
            Assert.Contains("    soundsVolume: 80,\n", page, StringComparison.Ordinal);
            Assert.DoesNotContain("%%", page, StringComparison.Ordinal);
        }
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void Each_choice_reaches_the_page_as_its_own_figure_and_does_not_move_the_other(MenuLoudness music, MenuLoudness sounds)
    {
        string page = MenuWriter.MenuPage(AMenu(new MenuLook(MusicLoudness: music, SoundsLoudness: sounds)));

        Assert.Equal(MenuLoudnesses.For(music).ForMusic, TheFigure(page, "musicVolume"));
        Assert.Equal(MenuLoudnesses.For(sounds).ForSounds, TheFigure(page, "soundsVolume"));
        Assert.DoesNotContain("%%", page, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void The_figures_are_among_the_discs_facts_once_each_and_as_whole_numbers(MenuLoudness music, MenuLoudness sounds)
    {
        string page = MenuWriter.MenuPage(AMenu(new MenuLook(MusicLoudness: music, SoundsLoudness: sounds)));

        Assert.Single(MusicVolume().Matches(page));
        Assert.Single(SoundsVolume().Matches(page));

        // After the sounds they are the loudness of, in the same list of facts.
        Assert.True(
            page.IndexOf("    pressSound: ", StringComparison.Ordinal) < page.IndexOf("    musicVolume: ", StringComparison.Ordinal));
        Assert.True(
            page.IndexOf("    musicVolume: ", StringComparison.Ordinal) < page.IndexOf("    soundsVolume: ", StringComparison.Ordinal));
    }

    [Fact]
    public void How_loud_does_not_change_anything_else_on_the_page()
    {
        string asItIs = MenuWriter.MenuPage(AMenu(null));
        string loud = MenuWriter.MenuPage(AMenu(new MenuLook(MusicLoudness: MenuLoudness.Loudest, SoundsLoudness: MenuLoudness.Quietest)));

        Assert.Equal(
            asItIs,
            loud.Replace("    musicVolume: 100,\n", "    musicVolume: 55,\n", StringComparison.Ordinal)
                .Replace("    soundsVolume: 30,\n", "    soundsVolume: 80,\n", StringComparison.Ordinal));
    }

    [Fact]
    public void The_page_plays_its_music_and_its_sounds_at_what_the_disc_says()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Contains("player.settings.volume = theVolume(DISC.musicVolume, 55);", page, StringComparison.Ordinal);
        Assert.Contains("sounds.move = aSoundPlayer(onTheDisc(theDisc(), DISC.moveSound), make, DISC.soundsVolume);", page, StringComparison.Ordinal);
        Assert.Contains("sounds.press = aSoundPlayer(onTheDisc(theDisc(), DISC.pressSound), make, DISC.soundsVolume);", page, StringComparison.Ordinal);

        // And nowhere a figure of its own any more.
        Assert.DoesNotContain("settings.volume = 55;", page, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "settings.volume = 80;", File.ReadAllText(TheMenusFiles.AsBuilt("menu.js")), StringComparison.Ordinal);
    }

    // ------------------------------------------------------------ the project

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void Each_choice_is_saved_with_the_project_and_comes_back(MenuLoudness music, MenuLoudness sounds)
    {
        string saved = Saved(new MenuLook(MusicLoudness: music, SoundsLoudness: sounds));

        Assert.Contains($"\"MusicLoudness\": \"{music}\"", saved, StringComparison.Ordinal);
        Assert.Contains($"\"SoundsLoudness\": \"{sounds}\"", saved, StringComparison.Ordinal);

        MenuLook back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value.Options.LookOrPlain;

        Assert.Equal(music, back.MusicLoudness);
        Assert.Equal(sounds, back.SoundsLoudness);
    }

    [Fact]
    public void They_are_written_last_in_the_look_after_everything_an_older_version_reads()
    {
        string saved = Saved(new MenuLook(MusicLoudness: MenuLoudness.Louder));

        int backing = saved.IndexOf("\"ButtonBacking\"", StringComparison.Ordinal);
        int music = saved.IndexOf("\"MusicLoudness\"", StringComparison.Ordinal);
        int sounds = saved.IndexOf("\"SoundsLoudness\"", StringComparison.Ordinal);

        Assert.True(backing >= 0 && backing < music && music < sounds);

        // And nothing after them before the look closes but what came
        // later still: whether the games' names are in capitals, 2.3.0.
        Assert.Matches("^\"SoundsLoudness\": \"AsItIs\",\\s*\"GameNames\": \"AsListed\"\\s*\\}", saved[sounds..]);
    }

    [Fact]
    public void A_look_with_only_a_loudness_chosen_is_not_plain_and_is_kept()
    {
        Assert.NotNull(new MenuLook(MusicLoudness: MenuLoudness.Quieter).OrNothingWhenPlain());
        Assert.NotNull(new MenuLook(SoundsLoudness: MenuLoudness.Louder).OrNothingWhenPlain());
        Assert.Null(new MenuLook(MusicLoudness: MenuLoudness.AsItIs, SoundsLoudness: MenuLoudness.AsItIs).OrNothingWhenPlain());
    }

    [Theory]
    [InlineData("")]
    [InlineData("\"MusicLoudness\": \"deafening\",")]
    [InlineData("\"MusicLoudness\": 100,")]
    [InlineData("\"MusicLoudness\": null,")]
    [InlineData("\"MusicLoudness\": true,")]
    [InlineData("\"MusicLoudness\": \"\",")]
    [InlineData("\"MusicLoudness\": [\"Loudest\"],")]
    public void A_file_from_before_there_was_a_choice_or_with_a_word_that_names_none_is_as_loud_as_it_was(string instead)
    {
        string saved = Saved(new MenuLook(ListOn: MenuSide.Left, MusicLoudness: MenuLoudness.Louder, SoundsLoudness: MenuLoudness.Quieter));

        string doctored = Regex.Replace(
            saved,
            ",(\\s*)\"MusicLoudness\": \"Louder\"",
            match => instead.Length == 0 ? string.Empty : "," + match.Groups[1].Value + instead.TrimEnd(','));

        Assert.NotEqual(saved, doctored);

        MenuLook back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(doctored)).Value.Options.LookOrPlain;

        Assert.Equal(MenuLoudness.AsItIs, back.MusicLoudness);

        // And what the file does say is still read.
        Assert.Equal(MenuLoudness.Quieter, back.SoundsLoudness);
        Assert.Equal(MenuSide.Left, back.ListOn);
    }

    [Fact]
    public void A_file_with_neither_is_the_menu_as_loud_as_it_always_was()
    {
        string saved = Saved(new MenuLook(ListOn: MenuSide.Left, MusicLoudness: MenuLoudness.Louder, SoundsLoudness: MenuLoudness.Quieter));

        string older = Regex.Replace(saved, ",\\s*\"(Music|Sounds)Loudness\": \"[A-Za-z]*\"", string.Empty);

        Assert.DoesNotContain("Loudness", older, StringComparison.Ordinal);

        MenuLook back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(older)).Value.Options.LookOrPlain;

        Assert.Equal(MenuLoudness.AsItIs, back.MusicLoudness);
        Assert.Equal(MenuLoudness.AsItIs, back.SoundsLoudness);
        Assert.Equal(MenuSide.Left, back.ListOn);
    }

    // ------------------------------------------------------------ the screen

    [Fact]
    public void The_screen_offers_the_five_for_each_and_begins_at_as_it_is()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();

        Assert.Equal(MenuLoudnesses.All, screen.Look.TheMenusLoudnesses);
        Assert.Equal(MenuLoudness.AsItIs, screen.Look.TheMusicsLoudness!.Which);
        Assert.Equal(MenuLoudness.AsItIs, screen.Look.TheSoundsLoudness!.Which);
        Assert.Null(screen.AsAProject().Options.Look);
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void Each_chosen_on_the_screen_is_in_the_project_it_makes_and_leaves_the_other_alone(MenuLoudness music, MenuLoudness sounds)
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();

        screen.Look.TheMusicsLoudness = MenuLoudnesses.For(music);

        Assert.Equal(music, screen.AsAProject().Options.LookOrPlain.MusicLoudness);
        Assert.Equal(MenuLoudness.AsItIs, screen.AsAProject().Options.LookOrPlain.SoundsLoudness);

        screen.Look.TheSoundsLoudness = MenuLoudnesses.For(sounds);

        Assert.Equal(music, screen.AsAProject().Options.LookOrPlain.MusicLoudness);
        Assert.Equal(sounds, screen.AsAProject().Options.LookOrPlain.SoundsLoudness);
        Assert.Equal(music, screen.Look.TheMusicsLoudness!.Which);
        Assert.Equal(sounds, screen.Look.TheSoundsLoudness!.Which);
    }

    [Theory]
    [MemberData(nameof(EveryStep))]
    public void The_window_hears_about_each_choice(MenuLoudness step)
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        MenuLoudness from = step == MenuLoudness.Loudest ? MenuLoudness.Quietest : MenuLoudness.Loudest;
        screen.Look.TheMusicsLoudness = MenuLoudnesses.For(from);
        screen.Look.TheSoundsLoudness = MenuLoudnesses.For(from);
        List<string?> told = [];
        PropertyChangedEventHandler heard354 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard354;
        screen.Work.PropertyChanged += heard354;
        screen.Look.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.Look.TheMusicsLoudness = MenuLoudnesses.For(step);

        Assert.Contains(nameof(TheMenusLook.TheMusicsLoudness), told);

        told.Clear();
        screen.Look.TheSoundsLoudness = MenuLoudnesses.For(step);

        Assert.Contains(nameof(TheMenusLook.TheSoundsLoudness), told);
    }

    [Fact]
    public void A_list_emptying_its_choice_for_a_moment_is_not_somebody_choosing_nothing()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Look.TheMusicsLoudness = MenuLoudnesses.For(MenuLoudness.Louder);
        screen.Look.TheSoundsLoudness = MenuLoudnesses.For(MenuLoudness.Quieter);

        screen.Look.TheMusicsLoudness = null;
        screen.Look.TheSoundsLoudness = null;

        Assert.Equal(MenuLoudness.Louder, screen.Look.TheMusicsLoudness!.Which);
        Assert.Equal(MenuLoudness.Quieter, screen.Look.TheSoundsLoudness!.Which);
    }

    [Fact]
    public void Put_back_to_as_it_is_the_project_has_no_look_at_all()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Look.TheMusicsLoudness = MenuLoudnesses.For(MenuLoudness.Louder);
        screen.Look.TheSoundsLoudness = MenuLoudnesses.For(MenuLoudness.Quieter);

        Assert.NotNull(screen.AsAProject().Options.Look);

        screen.Look.TheMusicsLoudness = MenuLoudnesses.For(MenuLoudness.AsItIs);
        screen.Look.TheSoundsLoudness = MenuLoudnesses.For(MenuLoudness.AsItIs);

        Assert.Null(screen.AsAProject().Options.Look);
    }

    [Fact]
    public void How_loud_does_not_move_the_rest_of_the_look_and_the_rest_does_not_move_it()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Look.ListOnTheLeft = true;
        screen.Look.TheMenusColumnWidth = MenuColumnWidths.For(MenuColumnWidth.Widest);

        screen.Look.TheMusicsLoudness = MenuLoudnesses.For(MenuLoudness.Loudest);

        MenuLook look = screen.AsAProject().Options.LookOrPlain;

        Assert.Equal(MenuSide.Left, look.ListOn);
        Assert.Equal(MenuColumnWidth.Widest, look.ColumnWidth);
        Assert.Equal(MenuLoudness.Loudest, look.MusicLoudness);

        screen.Look.TheMenusColumnWidth = MenuColumnWidths.For(MenuColumnWidth.Narrower);

        Assert.Equal(MenuLoudness.Loudest, screen.AsAProject().Options.LookOrPlain.MusicLoudness);
    }

    [Theory]
    [MemberData(nameof(EveryPair))]
    public void An_opened_project_shows_both_lists_as_they_were_saved_and_the_window_hears_of_both(MenuLoudness music, MenuLoudness sounds)
    {
        // A list is told when somebody chooses in it, by its own setter. An
        // opened project chooses for both at once, and a list not told goes
        // on showing what it showed before.
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        ListedFile only = new("setup_hollow_knight.exe", 1000);
        List<string?> told = [];
        PropertyChangedEventHandler heard426 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard426;
        screen.Work.PropertyChanged += heard426;
        screen.Look.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.OpenThis(new Reopened(
            new DiscProject(
                "OPENED",
                [new GameFolder(@"C:\games\Hollow Knight", GameKind.GogInstaller, "Hollow Knight", "Hollow Knight", only, [only], [], null)],
                new DiscOptions(Look: new MenuLook(MusicLoudness: music, SoundsLoudness: sounds).OrNothingWhenPlain()),
                Artwork: null,
                Extras: null,
                AddOns: []),
            null,
            null,
            [],
            []));

        Assert.Equal(music, screen.Look.TheMusicsLoudness!.Which);
        Assert.Equal(sounds, screen.Look.TheSoundsLoudness!.Which);
        Assert.Contains(nameof(TheMenusLook.TheMusicsLoudness), told);
        Assert.Contains(nameof(TheMenusLook.TheSoundsLoudness), told);
    }

    // ------------------------------------------------------------ the dialog

    [Theory]
    [InlineData("MusicLoudness", "{Binding Look.TheMusicsLoudness}", "Music volume", "ClearTheMusic", "TheMoveSound")]
    [InlineData("SoundsLoudness", "{Binding Look.TheSoundsLoudness}", "Sound volume", "ClearThePressSound", "TheManual")]
    public void The_dialog_has_a_list_for_each_under_what_it_is_the_loudness_of(
        string id, string bound, string label, string after, string before)
    {
        XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        XElement dialog = XDocument.Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

        string? Id(XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

        XElement list = Assert.Single(dialog.Descendants(xaml + "ComboBox"), each => Id(each) == id);

        Assert.Equal("{Binding Look.TheMenusLoudnesses}", (string?)list.Attribute("ItemsSource"));
        Assert.Equal(bound, (string?)list.Attribute("SelectedItem"));
        Assert.Equal("InWords", (string?)list.Attribute("DisplayMemberPath"));
        Assert.Equal(label, (string?)list.Parent!.Elements(xaml + "TextBlock").Single().Attribute("Text"));

        // A reader says the step's words and not what the row prints as.
        XElement named = list.Descendants(xaml + "Setter").Single();

        Assert.Equal("AutomationProperties.Name", (string?)named.Attribute("Property"));
        Assert.Equal("{Binding InWords}", (string?)named.Attribute("Value"));

        string[] order = [.. dialog.Descendants().Select(Id).OfType<string>()];

        Assert.Equal(Array.IndexOf(order, after) + 1, Array.IndexOf(order, id));
        Assert.Equal(Array.IndexOf(order, id) + 1, Array.IndexOf(order, before));
    }

    // ---------------------------------------------------------------- helpers

    private static int TheFigure(string page, string named)
    {
        Match figure = Regex.Match(page, "^    " + named + ": (\\d+),$", RegexOptions.Multiline);

        Assert.True(figure.Success, $"The page has no {named}.");

        return int.Parse(figure.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    [GeneratedRegex("musicVolume: ")]
    private static partial Regex MusicVolume();

    [GeneratedRegex("soundsVolume: ")]
    private static partial Regex SoundsVolume();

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
            "2.0.8",
            "DVD5",
            @"C:\out",
            DateTimeOffset.UtcNow);
    }
}
