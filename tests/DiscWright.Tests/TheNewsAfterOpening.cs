using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// The line about what an opened project named and could not bring back,
/// discwright#98.
/// </summary>
/// <remarks>
/// The games that did not come back are the one part of a project that
/// cannot sit on the window as rows, so a line under the list is their only
/// trace. The news used to arrive in a box, and a box is gone at OK while
/// the games are still gone an hour later.
/// </remarks>
public class TheNewsAfterOpening : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "dw-notfound-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void Says_nothing_when_everything_came_back()
    {
        MakeADisc screen = TheScreen();

        screen.OpenThis(Opened());

        Assert.Null(screen.Reopening.WhatDidNotComeBack);
    }

    [Fact]
    public void Counts_and_names_what_is_gone()
    {
        MakeADisc screen = TheScreen();

        screen.OpenThis(Opened(gone: [@"C:\games\one", @"C:\games\two"]));

        Assert.NotNull(screen.Reopening.WhatDidNotComeBack);
        Assert.Contains("2 things", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Contains(@"C:\games\one", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Contains(@"C:\games\two", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
    }

    [Fact]
    public void Speaks_of_one_missing_thing_in_the_singular()
    {
        MakeADisc screen = TheScreen();

        screen.OpenThis(Opened(gone: [@"C:\games\one"]));

        Assert.Contains(
            "1 thing this project points at is not where it left it",
            screen.Reopening.WhatDidNotComeBack,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Caps_the_names_at_five_and_counts_the_rest()
    {
        MakeADisc screen = TheScreen();
        string[] gone = [.. Enumerable.Range(1, 7).Select(at => @"C:\games\" + at)];

        screen.OpenThis(Opened(gone: gone));

        Assert.Contains(@"C:\games\5", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Contains("and 2 more", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.DoesNotContain(@"C:\games\6", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
    }

    [Fact]
    public void Counts_the_folders_that_could_not_be_read()
    {
        MakeADisc screen = TheScreen();

        screen.OpenThis(Opened(trouble:
        [
            Refusals.SomethingNobodyExpected("reading the folder", "its installer is gone"),
            Refusals.SomethingNobodyExpected("reading the folder", "its files are locked")
        ]));

        Assert.Contains(
            "2 folders are still there but could not be read",
            screen.Reopening.WhatDidNotComeBack,
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_window_hears_about_it_when_a_project_opens()
    {
        MakeADisc screen = TheScreen();
        List<string> told = [];
        PropertyChangedEventHandler heard91 = (_, moved) => told.Add(moved.PropertyName!);
        screen.Reopening.PropertyChanged += heard91;

        screen.OpenThis(Opened(gone: [@"C:\games\one"]));

        Assert.Contains(nameof(WhatOpeningFound.WhatDidNotComeBack), told, StringComparer.Ordinal);
    }

    [Fact]
    public void Starting_a_new_disc_takes_the_line_down()
    {
        MakeADisc screen = TheScreen();
        screen.OpenThis(Opened(gone: [@"C:\games\one"]));
        Assert.NotNull(screen.Reopening.WhatDidNotComeBack);

        List<string> told = [];
        PropertyChangedEventHandler heard106 = (_, moved) => told.Add(moved.PropertyName!);
        screen.Reopening.PropertyChanged += heard106;
        screen.StartAgain();

        Assert.Null(screen.Reopening.WhatDidNotComeBack);
        Assert.Contains(nameof(WhatOpeningFound.WhatDidNotComeBack), told, StringComparer.Ordinal);
    }

    [Fact]
    public async Task Stays_through_a_build_because_that_disc_is_short_of_it()
    {
        MakeADisc screen = TheScreen();
        screen.OpenThis(Opened(gone: [@"C:\games\one"]));
        screen.OutputFolder = @"C:\out";

        await screen.Building.MakeIt();

        // A disc built while something is missing is a disc built without
        // it, which is exactly when the line is worth reading again.
        Assert.NotNull(screen.Reopening.WhatDidNotComeBack);
    }

    // ------------------------------------------- the games not found, xniwo 12 Dec

    [Fact]
    public void A_game_not_found_is_a_red_row_and_not_said_again_in_the_amber_line()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();

        screen.OpenThis(AProjectWithAGameThatMoved());

        AGameNotFound missing = Assert.Single(screen.Reopening.NotFound);
        Assert.Equal("Moved Game", missing.Name);
        Assert.Equal(Moved, missing.Folder);
        Assert.True(screen.Reopening.AnyNotFound);
        Assert.Single(screen.Reopening.NotFound[0].AddOns);

        // Its folder and its patch are the row; nothing else is missing.
        Assert.Null(screen.Reopening.WhatDidNotComeBack);
        Assert.Single(screen.WhatGoesOnIt);
    }

    [Fact]
    public void A_save_after_opening_still_names_the_game_not_found_and_brings_it_back_later()
    {
        // The bug inside xniwo's point, proved from the code on 12 December:
        // a save after opening wrote the project without the game that had
        // moved, for good, while the window said the file still named it.
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        screen.OutputFolder = Path.Combine(_root, "out");

        screen.Saving.SaveItForLater();

        string json = TheProjectAsJson.Of(builder.Saved!, "test", "", screen.OutputFolder, DateTimeOffset.UnixEpoch);

        // And the game is put back where it was, and the project opened again.
        AGameFolder(Moved, "setup_moved_game.exe");
        File.WriteAllText(Path.Combine(Moved, "patch_moved_game_1_to_2.exe"), "a patch");
        File.WriteAllText(Path.Combine(Moved, "manual.pdf"), "a manual");

        Reopened later = ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value,
            Reader, Disk, SizeOf);

        Assert.True(later.WholeAgain);
        Assert.Equal(["Still Here", "Moved Game"], later.Project.Games.Select(game => game.Name));
        AddOn patch = Assert.Single(later.Project.AddOnsOrNone);
        Assert.Equal(1, patch.BelongsTo);
    }

    // ------------------------------ there, and not a game any more, 30 December

    [Fact]
    public void A_game_whose_folder_was_emptied_is_a_red_row_that_says_why_and_not_a_line()
    {
        Directory.CreateDirectory(Moved);
        (MakeADisc screen, _) = TheScreenOnThisDisk();

        screen.OpenThis(AProjectWithAGameThatMoved());

        AGameNotFound emptied = Assert.Single(screen.Reopening.NotFound);
        Assert.Equal("Moved Game", emptied.Name);
        Assert.StartsWith("The folder is there, but it could not be read as a game: ", emptied.WhyNot, StringComparison.Ordinal);
        Assert.Single(emptied.AddOns);
        Assert.Null(screen.Reopening.WhatDidNotComeBack);
        Assert.Equal("Moved Game could not be read", screen.Reopening.AGameIsNotFound()?.Headline);
    }

    [Fact]
    public void A_save_keeps_a_game_that_could_not_be_read_and_it_comes_back_when_it_can()
    {
        // Lost for good until 30 December 2026: counted in a sentence when
        // the project was opened, and left out of the file by the next save.
        Directory.CreateDirectory(Moved);
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        screen.OutputFolder = Path.Combine(_root, "out");

        screen.Saving.SaveItForLater();
        string json = AsSaved(builder, screen);
        AGameFolder(Moved, "setup_moved_game.exe");
        File.WriteAllText(Path.Combine(Moved, "patch_moved_game_1_to_2.exe"), "a patch");
        File.WriteAllText(Path.Combine(Moved, "manual.pdf"), "a manual");

        Reopened later = ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value, Reader, Disk, SizeOf);

        Assert.True(later.WholeAgain);
        Assert.Equal(["Still Here", "Moved Game"], later.Project.Games.Select(game => game.Name));
        Assert.Equal(1, Assert.Single(later.Project.AddOnsOrNone).BelongsTo);
        Assert.Single(later.Project.Games[1].OwnOrNone);
    }

    [Fact]
    public async Task Find_it_reads_the_same_folder_again_once_the_game_is_back_in_it()
    {
        Directory.CreateDirectory(Moved);
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        screen.OutputFolder = Path.Combine(_root, "out");

        await screen.Building.MakeIt();
        Assert.Equal(0, builder.Builds);

        Assert.NotNull(screen.Reopening.FindIt(screen.Reopening.NotFound[0], Moved));
        Assert.Single(screen.Reopening.NotFound);

        AGameFolder(Moved, "setup_moved_game.exe");
        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], Moved));

        Assert.Empty(screen.Reopening.NotFound);
        Assert.Null(screen.Work.ItWentWrong);
        Assert.Equal(2, screen.WhatGoesOnIt.Count);
        await screen.Building.MakeIt();
        Assert.Equal(1, builder.Builds);
    }

    [Fact]
    public void One_gone_and_one_unreadable_are_both_named_in_the_refusal()
    {
        string emptied = Path.Combine(_root, "Emptied");
        Directory.CreateDirectory(emptied);
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(
                $$"""{ "Label": "TWO", "Games": [ { "Folder": {{Json(emptied)}} }, { "Folder": {{Json(Moved)}} } ] }""")).Value,
            Reader, Disk, SizeOf));

        Refusal why = Assert.IsType<Refusal>(screen.Reopening.AGameIsNotFound());

        Assert.Equal("2 games are not found or could not be read", why.Headline);
        Assert.StartsWith("Emptied, Moved. ", why.Because, StringComparison.Ordinal);
        Assert.Equal([true, false], screen.Reopening.NotFound.Select(each => each.WhyNot is not null));
    }

    [Fact]
    public async Task The_disc_is_not_made_while_a_game_is_not_found_and_says_which()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        screen.OutputFolder = Path.Combine(_root, "out");

        await screen.Building.MakeIt();

        Assert.Equal(0, builder.Builds);
        Assert.NotNull(screen.Work.ItWentWrong);
        Assert.Contains("Moved Game", screen.Work.ItWentWrong!.Headline, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leave_it_off_answers_the_refusal_lets_the_disc_be_made_and_a_save_no_longer_names_it()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        screen.OutputFolder = Path.Combine(_root, "out");
        await screen.Building.MakeIt();

        screen.Reopening.LeaveItOff(screen.Reopening.NotFound[0]);

        Assert.Empty(screen.Reopening.NotFound);
        Assert.False(screen.Reopening.AnyNotFound);
        Assert.Null(screen.Work.ItWentWrong);

        await screen.Building.MakeIt();
        Assert.Equal(1, builder.Builds);

        screen.Saving.SaveItForLater();
        Assert.Empty(builder.Saved!.NotFound);
    }

    [Fact]
    public void Find_it_reads_the_game_where_it_is_now_with_its_name_manual_and_patch()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());

        // Moved whole, folder and all, to another drive's worth of folders.
        string now = AGameFolder(Path.Combine(_root, "elsewhere", "Moved"), "setup_moved_game.exe");
        File.WriteAllText(Path.Combine(now, "patch_moved_game_1_to_2.exe"), "a patch");
        File.WriteAllText(Path.Combine(now, "manual.pdf"), "a manual");

        Refusal? refused = screen.Reopening.FindIt(screen.Reopening.NotFound[0], now);

        Assert.Null(refused);
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal(2, screen.WhatGoesOnIt.Count);

        GameFolder found = screen.AsAProject().Games[1];
        Assert.Equal("Moved Game", found.Name);
        Assert.Equal(now, found.Path);
        Assert.Equal(Path.Combine(now, "manual.pdf"), Assert.Single(found.OwnOrNone).Path);

        AddOn patch = Assert.Single(screen.AsAProject().AddOnsOrNone);
        Assert.Equal(Path.Combine(now, "patch_moved_game_1_to_2.exe"), patch.Path);
        Assert.Equal(1, patch.BelongsTo);
        Assert.Null(screen.Reopening.WhatDidNotComeBack);
    }

    [Fact]
    public void Find_it_says_what_it_could_not_find_beside_the_game_in_the_amber_line()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());

        // The game, without its manual or its patch.
        string now = AGameFolder(Path.Combine(_root, "elsewhere", "Moved"), "setup_moved_game.exe");

        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], now));

        Assert.Contains(Path.Combine(now, "manual.pdf"), screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Contains(Path.Combine(now, "patch_moved_game_1_to_2.exe"), screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.Empty(screen.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public void Find_it_keeps_the_row_when_the_folder_is_not_a_game()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        string empty = Path.Combine(_root, "empty");
        Directory.CreateDirectory(empty);

        Assert.NotNull(screen.Reopening.FindIt(screen.Reopening.NotFound[0], empty));

        Assert.Single(screen.Reopening.NotFound);
        Assert.Single(screen.WhatGoesOnIt);
    }

    [Fact]
    public void Find_it_will_not_take_a_folder_already_on_the_list()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());

        Refusal? refused = screen.Reopening.FindIt(screen.Reopening.NotFound[0], Here);

        Assert.Equal("That folder is on the list already", refused?.Headline);
        Assert.Single(screen.Reopening.NotFound);
        Assert.Single(screen.WhatGoesOnIt);
    }

    [Fact]
    public void Starting_a_new_disc_takes_the_red_rows_down()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());

        screen.StartAgain();

        Assert.Empty(screen.Reopening.NotFound);
        Assert.False(screen.Reopening.AnyNotFound);
        Assert.Empty(screen.AsAProject().NotFound);
    }

    // ------------------------------- what has gone, of a game that came back

    [Fact]
    public void A_save_still_names_a_manual_an_extra_and_an_add_on_that_were_not_there_and_they_come_back_later()
    {
        // The line used to end "Saving before then leaves it out of the
        // file", and it did: a manual on a drive unplugged for an afternoon
        // was out of the project for good at the next save.
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithThingsThatHaveGone());
        screen.OutputFolder = Path.Combine(_root, "out");

        // Not on the disc: they are not there to put on it.
        Assert.Empty(screen.AsAProject().Games[0].OwnOrNone);
        Assert.Empty(screen.AsAProject().AddOnsOrNone);

        screen.Saving.SaveItForLater();
        string json = AsSaved(builder, screen);

        OpenedProject written = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value;
        Assert.Equal(
            [(TheManual, GameExtraKind.Manual), (TheArt, GameExtraKind.Extra)],
            written.Entries[0].OwnOrNone.Select(own => (own.Path, own.Kind)));
        ProjectEntry patch = Assert.Single(written.Entries, each => each.IsAnAddOn);
        Assert.Equal(ThePatch, patch.Installer);
        Assert.Equal(0, patch.BelongsTo);

        // Opened while they are still gone, and saved again: still named.
        (MakeADisc again, ABuilderThatDoesNothing second) = TheScreenOnThisDisk();
        again.OpenThis(ReopenAProject.From(written, Reader, Disk, SizeOf));
        again.OutputFolder = Path.Combine(_root, "out");
        again.Saving.SaveItForLater();
        json = AsSaved(second, again);

        // And they are put back, and the project opened once more.
        PutThemBack();

        Reopened later = ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value, Reader, Disk, SizeOf);

        Assert.True(later.WholeAgain);
        Assert.Empty(later.Kept);
        Assert.Equal([TheManual, TheArt], later.Project.Games[0].OwnOrNone.Select(own => own.Path));
        Assert.Equal(ThePatch, Assert.Single(later.Project.AddOnsOrNone).Path);
    }

    [Fact]
    public void The_line_says_a_save_keeps_them_and_no_longer_that_it_leaves_them_out()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();

        screen.OpenThis(AProjectWithThingsThatHaveGone());

        Assert.Contains("3 things this project points at are not where it left them", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.EndsWith(
            "Saving keeps them in the project, and opening the project again once they are back brings them back.",
            screen.Reopening.WhatDidNotComeBack,
            StringComparison.Ordinal);
        Assert.DoesNotContain("leaves", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.True(screen.Reopening.AnyKept);
    }

    [Fact]
    public void Of_one_thing_kept_the_line_speaks_in_the_singular()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        Directory.CreateDirectory(TheArt);
        Directory.CreateDirectory(Path.GetDirectoryName(ThePatch)!);
        File.WriteAllText(ThePatch, "a patch");

        screen.OpenThis(AProjectWithThingsThatHaveGone());

        Assert.EndsWith(
            TheManual + ". Saving keeps it in the project, and opening the project again once it is back brings it back.",
            screen.Reopening.WhatDidNotComeBack,
            StringComparison.Ordinal);
    }

    [Fact]
    public void What_a_save_cannot_keep_is_still_said_to_be_left_out()
    {
        // Something gone that nothing was kept for is still told the truth,
        // which for it is the old one.
        MakeADisc screen = TheScreen();

        screen.OpenThis(Opened(gone: [@"C:\games\one"]));

        Assert.EndsWith("Saving before then leaves it out of the file.", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.False(screen.Reopening.AnyKept);

        // And with a folder that could not be read beside things kept, both
        // are said.
        (MakeADisc mixed, _) = TheScreenOnThisDisk();
        Reopened back = AProjectWithThingsThatHaveGone();
        mixed.OpenThis(back with { Trouble = [Refusals.SomethingNobodyExpected("reading the folder", "its installer is gone")] });

        Assert.Contains("Saving keeps the manuals, extras and add-ons among them in the project", mixed.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.EndsWith("The rest a save leaves out.", mixed.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
    }

    [Fact]
    public void Leave_them_off_stops_the_save_naming_them_and_takes_the_line_down()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithThingsThatHaveGone());
        screen.OutputFolder = Path.Combine(_root, "out");
        List<string> told = [];
        PropertyChangedEventHandler heard = (_, moved) => told.Add(moved.PropertyName!);
        screen.Reopening.PropertyChanged += heard;

        screen.Reopening.LeaveTheRestOff();

        Assert.Null(screen.Reopening.WhatDidNotComeBack);
        Assert.False(screen.Reopening.AnyKept);
        Assert.Contains(nameof(WhatOpeningFound.AnyKept), told, StringComparer.Ordinal);
        Assert.Contains(nameof(WhatOpeningFound.WhatDidNotComeBack), told, StringComparer.Ordinal);

        screen.Saving.SaveItForLater();
        OpenedProject written = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(AsSaved(builder, screen))).Value;

        Assert.Empty(written.Entries[0].OwnOrNone);
        Assert.DoesNotContain(written.Entries, each => each.IsAnAddOn);
    }

    [Fact]
    public void Leave_them_off_leaves_a_folder_that_could_not_be_read_in_the_line()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        Reopened back = AProjectWithThingsThatHaveGone();
        screen.OpenThis(back with { Trouble = [Refusals.SomethingNobodyExpected("reading the folder", "its installer is gone")] });

        screen.Reopening.LeaveTheRestOff();

        Assert.StartsWith("1 folder is still there but could not be read", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
        Assert.DoesNotContain(TheManual, screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
    }

    [Fact]
    public void An_add_on_kept_follows_its_game_when_the_list_is_put_in_another_order()
    {
        // Held by its game's folder: by where the game sat, a patch would be
        // written onto whichever game sits there now.
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithThingsThatHaveGone());
        screen.OutputFolder = Path.Combine(_root, "out");
        screen.Saving.SaveItForLater();

        DiscProject turned = builder.Saved! with { Games = [.. builder.Saved!.Games.Reverse()] };
        OpenedProject written = Assert.IsType<Outcome<OpenedProject>.Ok>(
            AProjectFile.Read(TheProjectAsJson.Of(turned, "test", "", screen.OutputFolder, DateTimeOffset.UnixEpoch))).Value;

        Assert.Equal(["Another", "Still Here"], written.Entries.Where(each => !each.IsAnAddOn).Select(each => each.Name));
        Assert.Equal(1, Assert.Single(written.Entries, each => each.IsAnAddOn).BelongsTo);
        Assert.Empty(written.Entries[0].OwnOrNone);
        Assert.Equal([TheManual, TheArt], written.Entries[1].OwnOrNone.Select(own => own.Path));
    }

    [Fact]
    public void A_game_taken_off_the_list_takes_what_was_kept_for_it_along()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithThingsThatHaveGone());
        screen.OutputFolder = Path.Combine(_root, "out");
        screen.Saving.SaveItForLater();

        DiscProject without = builder.Saved! with { Games = [builder.Saved!.Games[1]] };
        OpenedProject written = Assert.IsType<Outcome<OpenedProject>.Ok>(
            AProjectFile.Read(TheProjectAsJson.Of(without, "test", "", screen.OutputFolder, DateTimeOffset.UnixEpoch))).Value;

        ProjectEntry only = Assert.Single(written.Entries);
        Assert.Equal("Another", only.Name);
        Assert.Empty(only.OwnOrNone);
    }

    [Fact]
    public void One_added_again_by_hand_is_not_written_twice()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithThingsThatHaveGone());
        screen.OutputFolder = Path.Combine(_root, "out");
        screen.Saving.SaveItForLater();
        DiscProject saved = builder.Saved!;

        DiscProject addedAgain = saved with
        {
            Games = [saved.Games[0] with { Own = [new GameExtra(AsTyped(TheManual), GameExtraKind.Manual)] }, saved.Games[1]],
            AddOns = [new AddOn(0, AsTyped(ThePatch), "Patch", 7)]
        };
        OpenedProject written = Assert.IsType<Outcome<OpenedProject>.Ok>(
            AProjectFile.Read(TheProjectAsJson.Of(addedAgain, "test", "", screen.OutputFolder, DateTimeOffset.UnixEpoch))).Value;

        Assert.Equal([AsTyped(TheManual), TheArt], written.Entries[0].OwnOrNone.Select(own => own.Path));
        Assert.Equal(AsTyped(ThePatch), Assert.Single(written.Entries, each => each.IsAnAddOn).Installer);

        // Other capitals are the same file to Windows, and another one to Linux.
        static string AsTyped(string path) => APath.IsFromLinux(path) ? path : path.ToUpperInvariant();
    }

    [Fact]
    public void What_a_game_found_again_did_not_have_beside_it_is_kept_for_the_save_too()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        screen.OutputFolder = Path.Combine(_root, "out");
        string now = AGameFolder(Path.Combine(_root, "elsewhere", "Moved"), "setup_moved_game.exe");

        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], now));
        screen.Saving.SaveItForLater();

        OpenedProject written = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(AsSaved(builder, screen))).Value;

        Assert.Equal(Path.Combine(now, "manual.pdf"), Assert.Single(written.Entries[1].OwnOrNone).Path);
        ProjectEntry patch = Assert.Single(written.Entries, each => each.IsAnAddOn);
        Assert.Equal(Path.Combine(now, "patch_moved_game_1_to_2.exe"), patch.Installer);
        Assert.Equal(1, patch.BelongsTo);
        Assert.Contains("Saving keeps them in the project", screen.Reopening.WhatDidNotComeBack, StringComparison.Ordinal);
    }

    [Fact]
    public void Starting_a_new_disc_or_opening_another_project_forgets_what_was_kept()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithThingsThatHaveGone());
        Assert.Equal(3, screen.AsAProject().Kept.Count);

        screen.OpenThis(Opened());
        Assert.Empty(screen.AsAProject().Kept);

        screen.OpenThis(AProjectWithThingsThatHaveGone());
        screen.StartAgain();

        Assert.Empty(screen.AsAProject().Kept);
        Assert.False(screen.Reopening.AnyKept);
    }

    // ------------------------------------------------------------- helpers

    // ------------------------------------ a game that goes while it is on the list

    // xniwo, 20 December 2026, on 2.2.0: "if you remove a game that's in the
    // list and you click 'Preview' or 'Arrange' it'll just show nothing
    // happen, if you click 'Make the disc' it'll show an error ... but it
    // doesn't say which game is missing". A project opened again already had
    // an answer for a game that is not there: a red row with Find it... and
    // Leave it off. A game that went while the window was open had none.

    [Fact]
    public async Task A_game_that_has_gone_since_it_was_added_becomes_a_red_row_when_the_disc_is_asked_for()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithBothGamesThere());
        screen.OutputFolder = Path.Combine(_root, "out");
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal(2, screen.WhatGoesOnIt.Count);

        Directory.Delete(Moved, recursive: true);
        await screen.Building.MakeIt();

        Assert.Equal(0, builder.Builds);

        AGameNotFound gone = Assert.Single(screen.Reopening.NotFound);
        Assert.Equal("Moved Game", gone.Name);
        Assert.Equal(Moved, gone.Folder);
        Assert.Equal(Path.Combine(Moved, "manual.pdf"), Assert.Single(gone.Game.OwnOrNone).Path);
        Assert.Equal(Path.Combine(Moved, "patch_moved_game_1_to_2.exe"), Assert.Single(gone.AddOns).Installer);

        // Off the list, with its patch, and the one that is there stays.
        Assert.Equal("Still Here", Assert.Single(screen.AsAProject().Games).Name);
        Assert.Empty(screen.AsAProject().AddOnsOrNone);
        Assert.Single(screen.WhatGoesOnIt);

        // And it says which, with what to do about it.
        Assert.Equal("Moved Game is not where it was", screen.Work.ItWentWrong!.Headline);
        Assert.Contains("Find it...", screen.Work.ItWentWrong.Because, StringComparison.Ordinal);
    }

    [Fact]
    public void A_preview_and_arranging_say_which_game_has_gone_too()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithBothGamesThere());
        Directory.Delete(Moved, recursive: true);

        screen.Preview.PreviewTheMenu(Path.Combine(_root, "preview"));

        Assert.Equal("Moved Game", Assert.Single(screen.Reopening.NotFound).Name);
        Assert.Equal("Moved Game is not where it was", screen.Work.ItWentWrong!.Headline);
        Assert.Empty(screen.Preview.ThePreviews);

        Assert.Null(screen.Preview.ArrangeTheMenu(Path.Combine(_root, "arrange")));
        Assert.Single(screen.Reopening.NotFound);
        Assert.Equal("Moved Game is not where it was", screen.Work.ItWentWrong!.Headline);
    }

    [Fact]
    public async Task One_that_has_gone_is_found_again_or_left_off_like_any_other_and_a_save_keeps_it()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithBothGamesThere());
        screen.OutputFolder = Path.Combine(_root, "out");
        Directory.Delete(Moved, recursive: true);
        await screen.Building.MakeIt();

        // A save writes it back, as it does one a project did not find.
        screen.Saving.SaveItForLater();
        string saved = AsSaved(builder, screen);
        Assert.Contains(Json(Moved), saved, StringComparison.Ordinal);
        Assert.Contains("\"GameName\": \"Moved Game\"", saved, StringComparison.Ordinal);
        Assert.Contains(Json(Path.Combine(Moved, "patch_moved_game_1_to_2.exe")), saved, StringComparison.Ordinal);
        Assert.Contains(Json(Path.Combine(Moved, "manual.pdf")), saved, StringComparison.Ordinal);

        // Found where it is now, it is back with its name, manual and patch.
        string now = AGameFolder(Path.Combine(_root, "elsewhere", "Moved"), "setup_moved_game.exe");
        File.WriteAllText(Path.Combine(now, "patch_moved_game_1_to_2.exe"), "a patch");
        File.WriteAllText(Path.Combine(now, "manual.pdf"), "a manual");

        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], now));
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Null(screen.Work.ItWentWrong);
        Assert.Equal("Moved Game", screen.AsAProject().Games[1].Name);
        Assert.Equal(1, Assert.Single(screen.AsAProject().AddOnsOrNone).BelongsTo);

        await screen.Building.MakeIt();
        Assert.Equal(1, builder.Builds);
    }

    [Fact]
    public async Task One_that_has_gone_and_is_found_again_keeps_what_was_unticked_in_it()
    {
        // The night of 20 December 2026 left this open: a game found again
        // was read afresh, so what somebody had unticked in it came back
        // ticked, and went onto the disc without anybody asking for it.
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithBothGamesThere());
        screen.OutputFolder = Path.Combine(_root, "out");

        AThingOnTheDisc Row(string named) =>
            screen.WhatGoesOnIt.SelectMany(game => game.EveryThing()).First(row => row.ItsPath.EndsWith(named, StringComparison.Ordinal));

        Row("patch_moved_game_1_to_2.exe").IsOn = false;
        Assert.Empty(screen.AsAProject().AddOnsOrNone);

        Directory.Delete(Moved, recursive: true);
        await screen.Building.MakeIt();
        Assert.Single(screen.Reopening.NotFound);

        string now = AGameFolder(Path.Combine(_root, "elsewhere", "Moved"), "setup_moved_game.exe");
        File.WriteAllText(Path.Combine(now, "patch_moved_game_1_to_2.exe"), "a patch");
        File.WriteAllText(Path.Combine(now, "manual.pdf"), "a manual");

        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], now));

        // Still unticked, where it is now, and so still off the disc.
        Assert.False(Row("patch_moved_game_1_to_2.exe").IsOn);
        Assert.StartsWith(now, Row("patch_moved_game_1_to_2.exe").ItsPath, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(screen.AsAProject().AddOnsOrNone);

        // And what was ticked is ticked.
        Assert.True(Row("manual.pdf").IsOn);
        Assert.True(Row("setup_moved_game.exe").IsOn);

        await screen.Building.MakeIt();
        Assert.Equal(1, builder.Builds);

        // And a save writes it without the patch, as the window has it.
        screen.Saving.SaveItForLater();
        Assert.Empty(builder.Saved!.AddOnsOrNone);
    }

    [Fact]
    public void One_a_project_did_not_find_is_found_with_everything_ticked_as_before()
    {
        // A project file says nothing of ticks, so a game it did not find
        // has no rows to remember, and comes back whole.
        (MakeADisc screen, _) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithAGameThatMoved());
        Assert.Single(screen.Reopening.NotFound);

        string now = AGameFolder(Path.Combine(_root, "elsewhere", "Moved"), "setup_moved_game.exe");
        File.WriteAllText(Path.Combine(now, "patch_moved_game_1_to_2.exe"), "a patch");

        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], now));

        Assert.Single(screen.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public async Task A_patch_of_a_game_after_the_one_that_went_stays_with_its_own_game()
    {
        (MakeADisc screen, _) = TheScreenOnThisDisk();

        // The one that will go is first, and the one with the patch second.
        AGameFolder(Moved, "setup_moved_game.exe");
        AGameFolder(Here, "setup_still_here.exe");
        File.WriteAllText(Path.Combine(Here, "patch_still_here_1_to_2.exe"), "a patch");

        string json = $$"""
            {
              "Label": "TWO GAMES",
              "Games": [
                { "Folder": {{Json(Moved)}}, "GameName": "Moved Game" },
                { "Folder": {{Json(Here)}}, "GameName": "Still Here" },
                { "Folder": {{Json(Here)}}, "Kind": "AddOn", "Parent": 1, "Setup": {{Json(Path.Combine(Here, "patch_still_here_1_to_2.exe"))}} }
              ]
            }
            """;

        screen.OpenThis(ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value, Reader, Disk, SizeOf));
        screen.OutputFolder = Path.Combine(_root, "out");
        Assert.Equal(1, Assert.Single(screen.AsAProject().AddOnsOrNone).BelongsTo);

        Directory.Delete(Moved, recursive: true);
        await screen.Building.MakeIt();

        Assert.Equal("Still Here", Assert.Single(screen.AsAProject().Games).Name);
        Assert.Equal(0, Assert.Single(screen.AsAProject().AddOnsOrNone).BelongsTo);
        Assert.Empty(Assert.Single(screen.Reopening.NotFound).AddOns);
    }

    [Fact]
    public async Task Games_that_are_all_there_are_left_alone()
    {
        (MakeADisc screen, ABuilderThatDoesNothing builder) = TheScreenOnThisDisk();
        screen.OpenThis(AProjectWithBothGamesThere());
        screen.OutputFolder = Path.Combine(_root, "out");

        await screen.Building.MakeIt();

        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal(2, screen.AsAProject().Games.Count);
        Assert.Equal(1, builder.Builds);
    }

    /// <summary>The project of two games with the second one there, patch and manual and all.</summary>
    private Reopened AProjectWithBothGamesThere()
    {
        AGameFolder(Moved, "setup_moved_game.exe");
        File.WriteAllText(Path.Combine(Moved, "patch_moved_game_1_to_2.exe"), "a patch");
        File.WriteAllText(Path.Combine(Moved, "manual.pdf"), "a manual");

        return AProjectWithAGameThatMoved();
    }

    private string Another => Path.Combine(_root, "Another");

    private string TheManual => Path.Combine(_root, "kept apart", "manual.pdf");

    private string TheArt => Path.Combine(_root, "kept apart", "art");

    private string ThePatch => Path.Combine(_root, "patches", "patch_still_here_1_to_2.exe");

    /// <summary>
    /// Two games that are there. The first names a manual, a folder of
    /// extras and a patch, all kept outside its folder and none of them
    /// there, unless a test made them first.
    /// </summary>
    private Reopened AProjectWithThingsThatHaveGone()
    {
        AGameFolder(Here, "setup_still_here.exe");
        AGameFolder(Another, "setup_another.exe");

        string json = $$"""
            {
              "Label": "TWO GAMES",
              "Games": [
                { "Folder": {{Json(Here)}}, "GameName": "Still Here", "OwnManuals": [{{Json(TheManual)}}], "OwnExtras": [{{Json(TheArt)}}] },
                { "Folder": {{Json(Another)}}, "GameName": "Another" },
                { "Folder": {{Json(Path.GetDirectoryName(ThePatch)!)}}, "Kind": "AddOn", "Parent": 0, "Setup": {{Json(ThePatch)}} }
              ]
            }
            """;

        return ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value, Reader, Disk, SizeOf);
    }

    private void PutThemBack()
    {
        Directory.CreateDirectory(TheArt);
        File.WriteAllText(Path.Combine(TheArt, "poster.png"), "a poster");
        File.WriteAllText(TheManual, "a manual");
        Directory.CreateDirectory(Path.GetDirectoryName(ThePatch)!);
        File.WriteAllText(ThePatch, "a patch");
    }

    private static string AsSaved(ABuilderThatDoesNothing builder, MakeADisc screen) =>
        TheProjectAsJson.Of(builder.Saved!, "test", "", screen.OutputFolder, DateTimeOffset.UnixEpoch);

    private string Here => Path.Combine(_root, "Still Here");

    private string Moved => Path.Combine(_root, "Moved");

    private static readonly GameFolderReader Reader = GameFolderReader.InTheUsualOrder(new NoFacts());

    private static readonly DiscWright.Machine.WindowsFileSystem Disk = new();

    private static long SizeOf(string path) => File.Exists(path) ? new FileInfo(path).Length : 0;

    /// <summary>
    /// A project naming a game that is here and one whose folder has moved,
    /// which had a typed name, a manual inside it and a patch inside it.
    /// </summary>
    private Reopened AProjectWithAGameThatMoved()
    {
        AGameFolder(Here, "setup_still_here.exe");

        string json = $$"""
            {
              "Label": "TWO GAMES",
              "Games": [
                { "Folder": {{Json(Here)}}, "GameName": "Still Here" },
                { "Folder": {{Json(Moved)}}, "GameName": "Moved Game", "OwnManuals": [{{Json(Path.Combine(Moved, "manual.pdf"))}}] },
                { "Folder": {{Json(Moved)}}, "Kind": "AddOn", "Parent": 1, "Setup": {{Json(Path.Combine(Moved, "patch_moved_game_1_to_2.exe"))}} }
              ]
            }
            """;

        return ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value, Reader, Disk, SizeOf);
    }

    private static string AGameFolder(string folder, string installer)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, installer), "an installer");
        File.WriteAllText(Path.Combine(folder, installer.Replace(".exe", "-1.bin", StringComparison.Ordinal)), "its parts");

        return folder;
    }

    private static string Json(string path) => System.Text.Json.JsonSerializer.Serialize(path);

    /// <summary>The same screen, for the tests that build nothing with it.</summary>
    internal static MakeADisc AScreenOnThisDisk() => TheScreenOnThisDisk().Screen;

    private static (MakeADisc Screen, ABuilderThatDoesNothing Builder) TheScreenOnThisDisk()
    {
        ABuilderThatDoesNothing builder = new();

        return (new MakeADisc(new TheMachine(
            new NoEncoding(),
            builder,
            new ImagesThatDoNothing(),
            new NoDrives(),
            new ABurnerThatDoesNothing(),
            new AnEraserThatDoesNothing(),
            Disk,
            new NoHashing(),
            new NothingIsRemembered(),
            new ATrayThatShuts(),
            new NothingIsReleased(),
            new NoPreview(),
            new PicturesThatRead(),
            "2.0.0",
            SizeOf,
            Patience: new AClockThatMovesItself().Patience,
            Reader: Reader)), builder);
    }

    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }

    private static Reopened Opened(
        IReadOnlyList<string>? gone = null, IReadOnlyList<Refusal>? trouble = null) =>
        new(new DiscProject(
                "OPENED",
                [AGame("Still Here")],
                new DiscOptions(Checksums: false, LegacyFileSystems: false, CutFiles: false),
                Artwork: null,
                Extras: null,
                AddOns: []),
            null,
            null,
            gone ?? [],
            trouble ?? []);

    private static GameFolder AGame(string name)
    {
        ListedFile only = new($"setup_{name}.exe", 1000);

        return new GameFolder(
            @"C:\games\somewhere", GameKind.GogInstaller, name, name, only, [only], [], null);
    }

    private static MakeADisc TheScreen() =>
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
            new PicturesThatRead(),
            "2.0.0",
            _ => 1000,
            Patience: new AClockThatMovesItself().Patience));

    private sealed class NoEncoding : IAutorunEncoding
    {
        public string AsAutorunWillSeeIt(string text) => text;
    }

    private sealed class ABuilderThatDoesNothing : IBuildDiscs
    {
        internal int Builds { get; private set; }

        internal DiscProject? Saved { get; private set; }

        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct)
        {
            Builds++;
            return Task.FromResult<Outcome<BuiltDiscs>>(new BuiltDiscs([]));
        }

        public void SaveTheRecipe(DiscProject project, Medium medium, string outputFolder) => Saved = project;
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

    private sealed class PicturesThatRead : IImages
    {
        public ImageFacts Read(string path) => new(true, 512, 512, null);

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null)
        {
        }
    }
}
