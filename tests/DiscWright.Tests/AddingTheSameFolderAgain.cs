using System.ComponentModel;
using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The same folder added a second time, which used to put the same game on
/// twice and now offers back what was taken off.
/// </summary>
/// <remarks>
/// The scene is the one the owner described: a game goes on with its patches,
/// a couple of the patches are removed, and the folder is added again. What
/// should come back is the missing patches and nothing else.
/// </remarks>
public class AddingTheSameFolderAgain
{
    private static readonly string Folder = @"C:\games\Hollow Knight";

    // ------------------------------------------------- is it on already

    [Fact]
    public void Knows_a_folder_that_is_on_the_list()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame());

        Assert.True(window.Adding.IsOnAlready(Folder));
        Assert.False(window.Adding.IsOnAlready(@"C:\games\Gothic"));
    }

    [Fact]
    public void The_same_folder_typed_differently_is_the_same_folder()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame());

        Assert.True(window.Adding.IsOnAlready(@"c:\GAMES\hollow knight\"));
    }

    [Fact]
    public void A_folder_that_is_not_on_the_list_has_nothing_missing_to_report()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();

        Assert.Null(window.Adding.WhatIsMissingFrom(AGame(), []));
    }

    // -------------------------------------------------- what is missing

    [Fact]
    public void Nothing_is_missing_when_nothing_was_taken_off()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame(), [APatch("patch_1.1.exe"), APatch("patch_1.2.exe")]);

        TheSameFolderAgain missing = Assert.IsType<TheSameFolderAgain>(
            window.Adding.WhatIsMissingFrom(AGame(), [APatch("patch_1.1.exe"), APatch("patch_1.2.exe")]));

        Assert.True(missing.NothingIsMissing);
        Assert.Equal("Hollow Knight is already on the disc", missing.AlreadyWhole.Headline);
    }

    [Fact]
    public void The_patches_that_were_removed_are_what_is_missing()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame(), [APatch("patch_1.1.exe"), APatch("patch_1.2.exe"), APatch("patch_1.3.exe")]);

        TakeOff(window, "patch_1.1.exe");
        TakeOff(window, "patch_1.3.exe");

        TheSameFolderAgain missing = Assert.IsType<TheSameFolderAgain>(window.Adding.WhatIsMissingFrom(
            AGame(), [APatch("patch_1.1.exe"), APatch("patch_1.2.exe"), APatch("patch_1.3.exe")]));

        Assert.Equal(["patch_1.1.exe", "patch_1.3.exe"], missing.WhatIsMissing);
        Assert.Empty(missing.Files);
    }

    [Fact]
    public void A_file_of_the_game_that_was_removed_is_missing_too()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame());

        TakeOff(window, "hollow_knight_soundtrack.zip");

        TheSameFolderAgain missing = Assert.IsType<TheSameFolderAgain>(window.Adding.WhatIsMissingFrom(AGame(), []));

        Assert.Equal(["hollow_knight_soundtrack.zip"], missing.WhatIsMissing);
        Assert.Empty(missing.Left);
    }

    [Fact]
    public void An_unticked_row_is_not_missing_because_it_is_still_on_the_window()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame(), [APatch("patch_1.1.exe")]);

        Row(window, "patch_1.1.exe").IsOn = false;

        TheSameFolderAgain missing = Assert.IsType<TheSameFolderAgain>(
            window.Adding.WhatIsMissingFrom(AGame(), [APatch("patch_1.1.exe")]));

        Assert.True(missing.NothingIsMissing);
    }

    [Fact]
    public void Something_beside_the_game_that_was_never_taken_on_counts_as_missing()
    {
        // From the folder's side it is the same thing as a patch that was
        // removed: in the folder, and not on the disc.
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame());

        TheSameFolderAgain missing = Assert.IsType<TheSameFolderAgain>(
            window.Adding.WhatIsMissingFrom(AGame(), [AThingToKeep("read me.txt")]));

        Assert.Equal(["read me.txt"], missing.WhatIsMissing);
    }

    [Fact]
    public void Its_own_manual_and_extras_are_on_the_disc_and_so_not_missing()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame() with
        {
            Own =
            [
                new GameExtra(Folder + @"\manual.pdf", GameExtraKind.Manual, 20, 1),
                new GameExtra(Folder + @"\Artbook", GameExtraKind.Extra, 40, 2)
            ]
        });

        TheSameFolderAgain missing = Assert.IsType<TheSameFolderAgain>(window.Adding.WhatIsMissingFrom(
            AGame(),
            [AThingToKeep("manual.pdf"), AThingToKeep(@"Artbook\1.png"), AThingToKeep(@"Artbook\2.png"), AThingToKeep("Artbook 2.pdf")]));

        // The last one only begins with the name of the folder.
        Assert.Equal(["Artbook 2.pdf"], missing.WhatIsMissing);
    }

    [Fact]
    public void One_of_its_own_that_was_taken_off_is_missing()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame() with { Own = [new GameExtra(Folder + @"\manual.pdf", GameExtraKind.Manual, 20, 1)] });
        window.Adding.TakeOff(window.WhatGoesOnIt[0].EveryRow().Single(row => row.ItsPath == Folder + @"\manual.pdf"));

        TheSameFolderAgain missing = Assert.IsType<TheSameFolderAgain>(
            window.Adding.WhatIsMissingFrom(AGame(), [AThingToKeep("manual.pdf")]));

        Assert.Equal(["manual.pdf"], missing.WhatIsMissing);
    }

    // ------------------------------------------------------ the question

    [Fact]
    public void The_question_names_what_is_missing_and_putting_it_back_is_the_likely_answer()
    {
        TheSameFolderAgain missing = new(0, "Hollow Knight", [], [APatch("patch_1.1.exe"), APatch("patch_1.3.exe")]);

        AQuestion question = missing.Question;

        Assert.Equal("Hollow Knight is already on the disc, with 2 things from its folder left off", question.Headline);
        Assert.StartsWith("The folder holds patch_1.1.exe and patch_1.3.exe and the disc does not.", question.Because);
        Assert.Equal("Put them back", question.TheLikelyOne);
        Assert.Equal("Leave it as it is", question.TheOtherWay);
        // Closing it means the other way; nothing wears red.
        Assert.Equal((AnAnswer.TheOtherWay, (AnAnswer?)null), (question.IfClosed, question.ThrowsSomethingAway));
    }

    [Fact]
    public void One_thing_missing_is_asked_about_in_the_singular()
    {
        TheSameFolderAgain missing = new(0, "Hollow Knight", [new ListedFile("extras\\map.png", 10)], []);

        Assert.Equal("Hollow Knight is already on the disc, with one thing from its folder left off", missing.Question.Headline);
        Assert.StartsWith("The folder holds map.png and the disc does not.", missing.Question.Because);
        Assert.Equal("Put it back", missing.Question.TheLikelyOne);
    }

    [Fact]
    public void Many_missing_things_are_counted_rather_than_listed()
    {
        TheSameFolderAgain missing = new(
            0, "Hollow Knight", [.. Enumerable.Range(1, 8).Select(at => new ListedFile($"part{at}.bin", 10))], []);

        Assert.Contains("part1.bin, part2.bin, part3.bin, part4.bin, part5.bin and 3 more", missing.Question.Because);
    }

    // ----------------------------------------------------- putting back

    [Fact]
    public void Puts_back_exactly_what_was_missing_and_nothing_twice()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame(), [APatch("patch_1.1.exe"), APatch("patch_1.2.exe"), APatch("patch_1.3.exe")]);

        // Copied, not kept. The project hands out the window's own lists, so
        // one kept here would be read after the putting back and compared
        // with itself, which is how this test passed with nothing put back,
        // found by a planted fault on 10 December 2026.
        string[] filesFirst = [.. window.AsAProject().Games[0].Files.Select(file => file.RelativePath).Order()];
        string[] addOnsFirst = [.. window.AsAProject().AddOnsOrNone.Select(addOn => addOn.Path).Order()];

        TakeOff(window, "patch_1.1.exe");
        TakeOff(window, "patch_1.3.exe");
        TakeOff(window, "hollow_knight_soundtrack.zip");

        TheSameFolderAgain missing = Assert.IsType<TheSameFolderAgain>(window.Adding.WhatIsMissingFrom(
            AGame(), [APatch("patch_1.1.exe"), APatch("patch_1.2.exe"), APatch("patch_1.3.exe")]));

        window.Adding.PutBack(missing);

        DiscProject now = window.AsAProject();

        Assert.Single(now.Games);
        Assert.Equal(filesFirst, now.Games[0].Files.Select(file => file.RelativePath).Order());
        Assert.Equal(addOnsFirst, now.AddOnsOrNone.Select(addOn => addOn.Path).Order());
        Assert.All(now.AddOnsOrNone, addOn => Assert.Equal(0, addOn.BelongsTo));
    }

    [Fact]
    public void Puts_back_nothing_when_nothing_is_missing()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame(), [APatch("patch_1.1.exe")]);
        int files = window.AsAProject().Games[0].Files.Count;
        int addOns = window.AsAProject().AddOnsOrNone.Count;

        window.Adding.PutBack(Assert.IsType<TheSameFolderAgain>(window.Adding.WhatIsMissingFrom(AGame(), [APatch("patch_1.1.exe")])));

        Assert.Equal(files, window.AsAProject().Games[0].Files.Count);
        Assert.Equal(addOns, window.AsAProject().AddOnsOrNone.Count);
    }

    [Fact]
    public void Something_to_keep_goes_back_with_the_game_and_an_add_on_goes_back_as_one()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame());

        window.Adding.PutBack(Assert.IsType<TheSameFolderAgain>(
            window.Adding.WhatIsMissingFrom(AGame(), [AThingToKeep("read me.txt"), APatch("patch_1.1.exe")])));

        DiscProject now = window.AsAProject();

        Assert.Contains(now.Games[0].Files, file => file.RelativePath == "read me.txt");
        Assert.Equal([Folder + @"\patch_1.1.exe"], now.AddOnsOrNone.Select(addOn => addOn.Path));
    }

    [Fact]
    public void Putting_back_lands_on_the_right_game_when_it_is_not_the_first()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame("Gothic", @"C:\games\Gothic"), [APatch("patch_gothic.exe")]);
        window.Adding.Add(AGame(), [APatch("patch_1.1.exe")]);

        TakeOff(window, "patch_1.1.exe");

        window.Adding.PutBack(Assert.IsType<TheSameFolderAgain>(window.Adding.WhatIsMissingFrom(AGame(), [APatch("patch_1.1.exe")])));

        Assert.Equal(
            [(0, "patch_gothic.exe"), (1, "patch_1.1.exe")],
            window.AsAProject().AddOnsOrNone.Select(addOn => (addOn.BelongsTo, System.IO.Path.GetFileName(addOn.Path))).Order());
    }

    [Fact]
    public void Putting_back_says_what_changed_about_the_list()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame(), [APatch("patch_1.1.exe")]);
        TakeOff(window, "patch_1.1.exe");

        List<string> told = [];
        PropertyChangedEventHandler heard237 = (_, what) => told.Add(what.PropertyName ?? string.Empty);
        window.PropertyChanged += heard237;
        window.Work.PropertyChanged += heard237;

        window.Adding.PutBack(Assert.IsType<TheSameFolderAgain>(window.Adding.WhatIsMissingFrom(AGame(), [APatch("patch_1.1.exe")])));

        Assert.Contains(nameof(MakeADisc.WhatIsOnIt), told);
        Assert.Contains(window.WhatGoesOnIt[0].EveryThing(), thing => thing.ItsPath.EndsWith("patch_1.1.exe", StringComparison.Ordinal));
    }

    [Fact]
    public void Putting_back_leaves_the_ticks_and_the_open_folders_alone()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame(), [APatch("patch_1.1.exe"), APatch("patch_1.2.exe")]);
        TakeOff(window, "patch_1.1.exe");

        // One row unticked and the Add-ons folder opened by hand: the state
        // the rebuild already lost once, through the cross (discwright#152).
        // Putting pieces back rebuilds the same way and must not lose it
        // either.
        AThingOnTheDisc addOns = window.WhatGoesOnIt[0].Inside
            .Single(each => each.Name == TheTreeOfWhatGoesOn.AddOnsAreUnder);
        addOns.IsOpened = true;
        addOns.Inside
            .Single(each => each.ItsPath.EndsWith("patch_1.2.exe", StringComparison.Ordinal))
            .IsOn = false;

        window.Adding.PutBack(Assert.IsType<TheSameFolderAgain>(
            window.Adding.WhatIsMissingFrom(AGame(), [APatch("patch_1.1.exe"), APatch("patch_1.2.exe")])));

        // What was put back arrives ticked, what was merely unticked stays
        // unticked, and the folder somebody was looking into stays open.
        AThingOnTheDisc after = window.WhatGoesOnIt[0].Inside
            .Single(each => each.Name == TheTreeOfWhatGoesOn.AddOnsAreUnder);
        Assert.True(after.IsOpened);
        Assert.True(after.Inside
            .Single(each => each.ItsPath.EndsWith("patch_1.1.exe", StringComparison.Ordinal)).IsOn);
        Assert.False(after.Inside
            .Single(each => each.ItsPath.EndsWith("patch_1.2.exe", StringComparison.Ordinal)).IsOn);
    }

    [Fact]
    public void Putting_back_against_a_game_that_has_gone_does_nothing()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        window.Adding.Add(AGame());

        window.Adding.PutBack(new TheSameFolderAgain(3, "Nobody", [new ListedFile("x.bin", 1)], []));

        Assert.Single(window.AsAProject().Games[0].Files, file => file.RelativePath == "setup_hollow_knight.exe");
        Assert.Equal(2, window.AsAProject().Games[0].Files.Count);
    }

    // ------------------------------------------------- what the window does

    [Fact]
    public void The_window_hands_every_folder_add_and_take_off_to_theScreen_as_it_is()
    {
        // Found by planted faults on 10 December 2026, when adding and
        // taking off moved into their own area: the window could add a game
        // without its add-ons, drop loose files, never ask whether a folder
        // was on already, put nothing back, and leave the cross, Delete and
        // the clear-out link doing nothing, with every test passing. The test
        // machine's list job drives Delete, the clear-out and the same folder
        // again for real; this reads what the handlers hand over.
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml.cs"))
            .Replace("\r\n", "\n", StringComparison.Ordinal);

        foreach (string handed in new[]
                 {
                     ".From(folders, asking, Screen.Adding.IsOnAlready) : [])",
                     "Screen.Adding.Add(game, asAddOns);",
                     "Screen.Adding.AlsoOnTheDisc(paths);",
                     "if (Screen.Adding.WhatIsMissingFrom(game, left) is not TheSameFolderAgain missing)",
                     "        else if (Ask(missing.Question))\n        {\n            Screen.Adding.PutBack(missing);",
                     "pressed.DataContext is AThingOnTheDisc row)\n        {\n            Screen.Adding.TakeOff(row);",
                     "            && Screen.CanTakeSomethingOff)\n        {\n            Screen.Adding.TakeOff(Screen.WhatIsSelected);",
                     "    private void TakeOffWhatIsLeftOff(object sender, RoutedEventArgs e) =>\n        Screen.Adding.TakeOffWhatIsLeftOff();",
                 })
        {
            Assert.Contains(handed, code, StringComparison.Ordinal);
        }
    }

    // ---------------------------------------------------------- helpers

    private static GameFolder AGame(string name = "Hollow Knight", string? path = null)
    {
        ListedFile installer = new($"setup_{name.ToLowerInvariant().Replace(' ', '_')}.exe", 1000);
        // A second file that is the game's own and not one of the installer's
        // numbered parts, so it has a row and a cross of its own to press.
        ListedFile part = new($"{name.ToLowerInvariant().Replace(' ', '_')}_soundtrack.zip", 1000);

        return new GameFolder(path ?? Folder, GameKind.GogInstaller, name, name, installer, [installer, part], [], null);
    }

    private static LeftBehind APatch(string name) =>
        new(new ListedFile(name, 200), LeftBehindKind.LooksLikeAnAddOn);

    private static LeftBehind AThingToKeep(string name) =>
        new(new ListedFile(name, 20), LeftBehindKind.LooksLikeSomethingToKeep);

    private static AThingOnTheDisc Row(MakeADisc window, string named) =>
        window.WhatGoesOnIt.SelectMany(game => game.EveryThing()).First(thing => thing.ItsPath.EndsWith(named, StringComparison.Ordinal));

    private static void TakeOff(MakeADisc window, string named) => window.Adding.TakeOff(Row(window, named));
}
