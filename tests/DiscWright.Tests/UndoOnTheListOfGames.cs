using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using DiscWright.Core;
using DiscWright.Core.Recognisers;
using DiscWright.Core.Staging;
using DiscWright.Machine;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// Undo and Redo on the list of games: every way of changing the list is
/// taken back by one press, whole, and done again by one.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 25 December 2026: "I thought the main DW window
/// could use an Undo option. If someone moves a file and points to the wrong
/// folder, I don't think there's a Ctrl+Z option to reverse the action."
/// </remarks>
public sealed class UndoOnTheListOfGames : IDisposable
{
    private readonly string _root = APath.Combine(Path.GetTempPath(), "dw-undo-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    // ------------------------------------------------ any order of anything

    public static TheoryData<int> Walks() => [.. Enumerable.Range(1, 24)];

    // Whatever is done to a list, in whatever order: each press that changed
    // something is one step, undone the list is what it was before it, to
    // the last tick, and done again it is what it was after.
    [Theory]
    [MemberData(nameof(Walks))]
    public void Every_change_is_one_step_and_goes_back_and_forth(int walk)
    {
        for (int seed = walk * 100; seed < (walk * 100) + 6; seed++)
        {
            Walk(seed);
        }
    }

    private void Walk(int seed)
    {
        Random dice = new(seed);
        MakeADisc screen = seed % 2 == 0 ? AScreen() : AProjectOfFive(["Ion", "Raptor", "Sam"], "k" + seed);
        List<string> stood = [Everything(screen)];
        List<string> did = [];

        for (int at = 0; at < 24; at++)
        {
            string what = Something(dice, screen, seed);
            string now = Everything(screen);
            did.Add(what);

            if (now != stood[^1])
            {
                stood.Add(now);
            }

            Assert.True(screen.Undo.CanUndo == stood.Count > 1, $"{seed}: {string.Join(", ", did)}");
            Assert.False(screen.Undo.CanRedo);
        }

        string story = $"{seed}: {string.Join(", ", did)}";

        for (int at = stood.Count - 2; at >= 0; at--)
        {
            Assert.True(screen.Undo.CanUndo, $"{at} left of {story}");
            screen.Undo.Undo();
            TheSame(stood[at], Everything(screen), $"back to {at} of {story}");
        }

        Assert.False(screen.Undo.CanUndo, story);

        for (int at = 1; at < stood.Count; at++)
        {
            Assert.True(screen.Undo.CanRedo, story);
            screen.Undo.Redo();
            TheSame(stood[at], Everything(screen), $"on to {at} of {story}");
        }

        Assert.False(screen.Undo.CanRedo, story);

        // Half way back, and something else done: what was taken back is gone.
        int half = stood.Count / 2;

        for (int at = stood.Count - 1; at > half; at--)
        {
            screen.Undo.Undo();
        }

        TheSame(stood[half], Everything(screen), $"half of {story}");
        screen.Adding.Add(Read(AGame("Zork" + seed)));
        Assert.False(screen.Undo.CanRedo);
        screen.Undo.Undo();
        TheSame(stood[half], Everything(screen), $"half and one of {story}");
    }

    private static void TheSame(string expected, string now, string story)
    {
        if (expected != now)
        {
            Assert.Fail($"{story}\n--- it was\n{expected}\n--- it is\n{now}");
        }
    }

    // One thing somebody does on the window, done the way the window does it.
    private string Something(Random dice, MakeADisc screen, int seed)
    {
        System.Collections.ObjectModel.ReadOnlyObservableCollection<AThingOnTheDisc> tree = screen.WhatGoesOnIt;
        AThingOnTheDisc[] rows = [.. tree.SelectMany(each => each.EveryRow())];
        AThingOnTheDisc? any = rows.Length > 0 ? rows[dice.Next(rows.Length)] : null;
        AThingOnTheDisc? game = tree.Count > 0 ? tree[dice.Next(tree.Count)] : null;
        screen.WhatIsSelected = any;

        switch (dice.Next(18))
        {
            case 0 or 1:
                screen.Adding.Add(Read(AGame("New" + dice.Next(100000), patch: dice.Next(2) == 0)));
                return "add";

            case 2:
                using (screen.Undo.OneStep())
                {
                    for (int at = 0; at < 3; at++)
                    {
                        screen.Adding.Add(Read(AGame("Many" + dice.Next(100000), files: at == 1)));
                    }
                }

                return "add three";

            case 3:
                screen.Adding.TakeOff(any);
                return $"take off {any?.Name}";

            case 4:
                screen.Adding.TakeOffWhatIsLeftOff();
                return "take off what is left off";

            case 5 or 6:
                screen.Order.MoveThePicked(dice.Next(2) == 0 ? -1 : 1);
                return $"move {any?.Name}";

            case 7:
                screen.Order.LetGoOver(game, tree.Count > 0 ? tree[dice.Next(tree.Count)] : null);
                return $"drag {game?.Name}";

            case 8:
                HowToSort how = (HowToSort)dice.Next(4);
                screen.Order.SortTheGames(how);
                return $"sort {how}";

            case 9:
                if (game is not null)
                {
                    screen.Renaming.FinishRenaming(game, "Called " + dice.Next(1000));
                }

                return $"rename {game?.Name}";

            case 10 or 11 or 12:
                if (any is not null)
                {
                    any.IsOn = AThingOnTheDisc.WhatAClickMakes(any.IsOn);
                }

                return $"tick {any?.Name}";

            case 13:
                screen.Attaching.AddTheGamesOwn([AFile($"own{dice.Next(3)}.pdf")], dice.Next(2) == 0 ? GameExtraKind.Manual : GameExtraKind.Extra);
                return "a manual or an extra";

            case 14:
                screen.Attaching.AttachToThePickedGame([AFile($"patch_{dice.Next(3)}.exe")]);
                return "an add-on";

            case 15:
                AThingOnTheDisc? either = rows.FirstOrDefault(each => each.CanBeEither);

                if (either is not null)
                {
                    screen.Attaching.SwapWhatItIs(either);
                }

                return "a manual into an extra";

            case 16:
                screen.Adding.AlsoOnTheDisc([AFile($"loose{dice.Next(1000)}.txt")]);
                return "a loose file";

            default:
                if (screen.Reopening.AnyKept && dice.Next(4) == 0)
                {
                    screen.Reopening.LeaveTheRestOff();
                    return "leave the rest off";
                }

                if (screen.Reopening.NotFound.Count == 0)
                {
                    screen.WhatIsSelected = game;
                    return "pick";
                }

                AGameNotFound missing = screen.Reopening.NotFound[dice.Next(screen.Reopening.NotFound.Count)];

                switch (dice.Next(3))
                {
                    case 0:
                        screen.Reopening.LeaveItOff(missing);
                        return $"leave off {missing.Name}";

                    case 1:
                        string there = APath.Combine(_root, "now" + dice.Next(100000));
                        Make(TheShort(missing.Name), APath.Combine(there, TheShort(missing.Name)));

                        // Now and then without its patch, which is still missing then.
                        if (dice.Next(2) == 0)
                        {
                            File.Delete(APath.Combine(there, TheShort(missing.Name), PatchOf(TheShort(missing.Name))));
                        }

                        screen.Reopening.FindIt(missing, there);
                        return $"find {missing.Name}";

                    default:
                        string all = APath.Combine(_root, "all" + dice.Next(100000));

                        foreach (AGameNotFound each in screen.Reopening.NotFound)
                        {
                            Make(TheShort(each.Name), APath.Combine(all, TheShort(each.Name)));
                        }

                        screen.Reopening.FindThemAll(all);
                        return "find them all";
                }
        }
    }

    /// <summary>All of it that somebody can see or that goes on a disc, but for the name they type.</summary>
    private static string Everything(MakeADisc screen)
    {
        StringBuilder said = new();
        DiscProject project = screen.AsAProject();

        foreach (AThingOnTheDisc each in screen.WhatGoesOnIt)
        {
            said.AppendLine(CultureInfo.InvariantCulture, $"{each.Name}: {string.Join(" ", each.EveryRow().Select(row => (row.IsOn is bool on ? on ? "+" : "-" : "~") + row.ItsPath + "/" + row.What))}");
        }

        foreach (GameFolder game in project.Games)
        {
            said.AppendLine(CultureInfo.InvariantCulture, $"{game.Name} in {game.Path} of {game.Kind}: {string.Join(" ", game.Files.Select(each => each.RelativePath))}; {string.Join(" ", game.OwnOrNone.Select(each => each.Path + " " + each.Kind))}");
        }

        said.AppendLine(string.Join(" ", project.AddOnsOrNone.Select(each => $"{each.BelongsTo} {each.Path} {each.Name}")));
        said.AppendLine(string.Join(" ", project.Extras?.Loose ?? []));
        said.AppendLine("not found: " + string.Join(" ", screen.Reopening.NotFound.Select(each => each.Folder)));
        said.AppendLine("kept: " + string.Join(" ", screen.Reopening.Kept.Select(each => each.Path)));
        said.AppendLine(screen.Reopening.WhatDidNotComeBack);
        said.AppendLine(screen.WhatIsOnIt);
        said.AppendLine(screen.WhatIsLeftOff);
        said.AppendLine(screen.APatchWithNothingToPatch);
        return said.ToString();
    }

    // --------------------------------------------------- what xniwo met

    [Fact]
    public void A_game_found_in_the_wrong_folder_is_red_again_and_can_be_found_in_the_right_one()
    {
        MakeADisc screen = AProjectOfFive(["Raptor"], "wrong");
        string before = Everything(screen);
        string wrong = APath.Combine(_root, "not it");
        Directory.CreateDirectory(wrong);
        File.WriteAllText(APath.Combine(wrong, "other.exe"), "another game");

        Assert.Null(screen.Reopening.FindIt(Assert.Single(screen.Reopening.NotFound), wrong, ask: _ => true));
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal("Undo finding Raptor as named (Ctrl+Z)", screen.Undo.WhatUndoDoes);

        screen.Undo.Undo();

        TheSame(before, Everything(screen), "found wrong and undone");
        string right = Make("Raptor", APath.Combine(_root, "right", "Raptor"));
        Assert.Null(screen.Reopening.FindIt(Assert.Single(screen.Reopening.NotFound), right));
        Assert.Equal(right, screen.AsAProject().Games[3].Path);
        Assert.Equal("Duke Ion Quake Raptor Sam", InOrder(screen));
    }

    [Fact]
    public void Several_found_by_one_press_go_back_by_one()
    {
        MakeADisc screen = AProjectOfFive(["Duke", "Ion", "Raptor"], "several");
        string before = Everything(screen);

        foreach (string each in new[] { "Duke", "Ion", "Raptor" })
        {
            Make(each, APath.Combine(_root, "together", each));
        }

        screen.Reopening.FindIt(screen.Reopening.NotFound[0], APath.Combine(_root, "together", "Duke"));
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal("Undo finding 3 games (Ctrl+Z)", screen.Undo.WhatUndoDoes);

        screen.Undo.Undo();
        TheSame(before, Everything(screen), "three found and undone");
        Assert.False(screen.Undo.CanUndo);

        screen.Undo.Redo();
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal("Duke Ion Quake Raptor Sam", InOrder(screen));
    }

    // ----------------------------------------- a game that goes by itself

    [Fact]
    public void A_game_whose_folder_went_is_nobodys_step_and_never_comes_back_as_if_it_were_there()
    {
        MakeADisc screen = AScreen();
        screen.Adding.Add(Read(AGame("Duke")));
        string ion = AGame("Ion", files: true);
        File.WriteAllText(APath.Combine(ion, "maps.dat"), "maps");
        screen.Adding.Add(Read(ion));
        screen.WhatGoesOnIt[1].EveryThing().First(each => each.Name == "maps.dat").IsOn = false;
        screen.Renaming.FinishRenaming(screen.WhatGoesOnIt[0], "Duke Nukem");
        string ticks = Ticks(screen.WhatGoesOnIt[1]);
        Assert.Contains("maps.dat-", ticks, StringComparison.Ordinal);

        Directory.Delete(APath.Combine(_root, "Ion"), recursive: true);
        Assert.NotNull(screen.Reopening.AGameHasGone());
        Assert.Equal("Undo renaming Duke to Duke Nukem (Ctrl+Z)", screen.Undo.WhatUndoDoes);

        // The step before it went is undone, and it is red still.
        screen.Undo.Undo();
        Assert.Equal("Duke", Assert.Single(screen.WhatGoesOnIt).Name);
        Assert.Equal("Ion", Assert.Single(screen.Reopening.NotFound).Name);

        // Found, it has the ticks it had.
        string now = AGame("Ion", files: true, at: APath.Combine("moved", "Ion"));
        File.WriteAllText(APath.Combine(now, "maps.dat"), "maps");
        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], now));
        Assert.Equal(ticks, Ticks(screen.WhatGoesOnIt[1]));

        // Which is a step: red again, and found again.
        screen.Undo.Undo();
        Assert.Equal("Ion", Assert.Single(screen.Reopening.NotFound).Name);
        screen.Undo.Redo();
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal(ticks, Ticks(screen.WhatGoesOnIt[1]));
    }

    [Fact]
    public void One_taken_off_whose_folder_has_gone_since_comes_back_red()
    {
        MakeADisc screen = AScreen();
        screen.Adding.Add(Read(AGame("Duke")));
        screen.Adding.Add(Read(AGame("Ion")));
        screen.Adding.TakeOff(screen.WhatGoesOnIt[1]);
        Directory.Delete(APath.Combine(_root, "Ion"), recursive: true);

        screen.Undo.Undo();

        Assert.Equal("Duke", Assert.Single(screen.WhatGoesOnIt).Name);
        Assert.Equal("Ion", Assert.Single(screen.Reopening.NotFound).Name);

        // And the steps before and after it are still there to press.
        Assert.True(screen.Undo.CanUndo);
        screen.Undo.Redo();
        Assert.Empty(screen.Reopening.NotFound);
        Assert.Equal("Duke", Assert.Single(screen.WhatGoesOnIt).Name);
    }

    [Fact]
    public async Task The_refusal_about_a_missing_game_goes_with_the_game()
    {
        MakeADisc screen = AProjectOfFive(["Ion"], "refusal");
        screen.OutputFolder = APath.Combine(_root, "out");
        screen.Reopening.LeaveItOff(screen.Reopening.NotFound[0]);
        screen.Undo.Undo();

        // Asked for with one game red, the disc is refused, in so many words.
        await screen.Building.MakeIt();
        Assert.Contains("Ion as named", screen.Work.ItWentWrong?.Headline + screen.Work.ItWentWrong?.Because, StringComparison.Ordinal);

        screen.Undo.Redo();
        Assert.Null(screen.Work.ItWentWrong);
    }

    // ------------------------------------------------- in which words

    public static TheoryData<string, string> Words() => new()
    {
        { "add", "adding Quake" },
        { "add two", "adding 2 games" },
        { "take off a game", "taking off Duke" },
        { "take off both", "taking off 2 games" },
        { "take off a file", "taking maps.zip off Duke" },
        { "take off two files", "taking 2 things off Duke" },
        { "take off an add-on", "taking patch_duke_1.0_(100)_to_1.1_(200).exe off Duke" },
        { "move", "changing the order of the games" },
        { "sort", "changing the order of the games" },
        { "rename", "renaming Duke to Duke 3D" },
        { "untick", "unticking maps.zip" },
        { "untick the folder", "unticking 2 things in Duke" },
        { "untick the game", "unticking Duke" },
        { "untick a game of one file", "unticking Ion" },
        { "tick and untick", "changing what is ticked in Duke" },
        { "tick it again", "ticking maps.zip" },
        { "a manual", "adding manual.pdf to Duke" },
        { "two extras", "adding 2 things to Duke" },
        { "swap", "changing what is the manual of Duke" },
        { "an add-on", "adding patch_more.exe to Duke" },
        { "the add-ons' order", "changing the order of Duke's add-ons" },
        { "loose", "adding notes.txt" },
        { "two loose", "adding 2 files" },
    };

    [Theory]
    [MemberData(nameof(Words))]
    public void It_says_what_it_would_undo_and_do_again(string what, string words)
    {
        MakeADisc screen = AScreen();
        string duke = AGame("Duke", patch: true);
        Directory.CreateDirectory(APath.Combine(duke, "Goodies"));
        File.WriteAllText(APath.Combine(duke, "Goodies", "maps.zip"), "maps");
        File.WriteAllText(APath.Combine(duke, "Goodies", "art.zip"), "art");
        GameFolder game = Read(duke);
        IReadOnlyList<LeftBehind> left = WhatWasLeftBehind.In(new WindowsFileSystem().List(duke), game);
        screen.Adding.Add(
            WhatWasLeftBehind.Taking(game, left.Where(each => each.Kind == LeftBehindKind.LooksLikeSomethingToKeep)),
            left.Where(each => each.Kind == LeftBehindKind.LooksLikeAnAddOn));
        screen.Adding.Add(Read(AGame("Ion")));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];
        screen.WhatIsSelected = row;
        AThingOnTheDisc TheRow(string name) => screen.WhatGoesOnIt[0].EveryRow().First(each => each.Name == name);

        switch (what)
        {
            case "add": screen.Adding.Add(Read(AGame("Quake"))); break;
            case "add two":
                screen.Adding.TakeTheDrop(
                    [new ADroppedFolder(AGame("Quake"), null), new ADroppedFolder(AGame("Sam"), null)],
                    folders => { foreach (string each in folders) { screen.Adding.Add(Read(each)); } });
                break;
            case "take off a game": screen.Adding.TakeOff(row); break;
            case "take off both":
                row.IsOn = false;
                screen.WhatGoesOnIt[1].IsOn = false;
                screen.Adding.TakeOffWhatIsLeftOff();
                break;
            case "take off a file": screen.Adding.TakeOff(TheRow("maps.zip")); break;
            case "take off two files":
                TheRow("maps.zip").IsOn = false;
                TheRow("art.zip").IsOn = false;
                screen.Adding.TakeOffWhatIsLeftOff();
                break;
            case "take off an add-on": screen.Adding.TakeOff(row.EveryThing().First(each => each.What == TheTreeOfWhatGoesOn.AnAddOn)); break;
            case "move": screen.Order.MoveThePicked(1); break;
            case "sort": screen.Order.SortTheGames(HowToSort.ByNameZToA); break;
            case "rename": screen.Renaming.FinishRenaming(row, "Duke 3D"); break;
            case "untick": TheRow("maps.zip").IsOn = false; break;
            case "untick the folder": row.EveryRow().First(each => each.HasThingsInside && each.EveryThing().Any(thing => thing.Name == "maps.zip") && !each.IsAWholeGame).IsOn = false; break;
            case "untick the game": row.IsOn = false; break;
            case "untick a game of one file": screen.WhatGoesOnIt[1].EveryThing().Single().IsOn = false; break;
            case "tick and untick":
                TheRow("maps.zip").IsOn = false;

                using (screen.Undo.OneStep())
                {
                    TheRow("maps.zip").IsOn = true;
                    TheRow("art.zip").IsOn = false;
                }

                break;
            case "tick it again":
                TheRow("maps.zip").IsOn = false;
                TheRow("maps.zip").IsOn = true;
                break;
            case "a manual": screen.Attaching.AddTheGamesOwn([AFile("manual.pdf")], GameExtraKind.Manual); break;
            case "two extras": screen.Attaching.AddTheGamesOwn([AFile("one.pdf"), AFile("two.pdf")], GameExtraKind.Extra); break;
            case "swap":
                screen.Attaching.AddTheGamesOwn([AFile("manual.pdf")], GameExtraKind.Manual);
                screen.Attaching.SwapWhatItIs(screen.WhatGoesOnIt[0].EveryThing().First(each => each.CanBeEither));
                break;
            case "an add-on": screen.Attaching.AttachToThePickedGame([AFile("patch_more.exe")]); break;
            case "the add-ons' order":
                screen.Attaching.AttachToThePickedGame([AFile("patch_more.exe")]);
                screen.WhatIsSelected = screen.WhatGoesOnIt[0].EveryThing().Last(each => each.What == TheTreeOfWhatGoesOn.AnAddOn);
                Assert.NotNull(screen.Order.MoveThePicked(-1));
                break;
            case "loose": screen.Adding.AlsoOnTheDisc([AFile("notes.txt")]); break;
            case "two loose": screen.Adding.AlsoOnTheDisc([AFile("notes.txt"), AFile("more.txt")]); break;
        }

        Assert.Equal($"Undo {words} (Ctrl+Z)", screen.Undo.WhatUndoDoes);
        Assert.Equal("Nothing to redo. Redo does again what Undo took back. (Ctrl+Y)", screen.Undo.WhatRedoDoes);
        screen.Undo.Undo();
        Assert.Equal($"Redo {words} (Ctrl+Y)", screen.Undo.WhatRedoDoes);
    }

    [Fact]
    public void Leaving_a_missing_game_off_and_the_rest_of_what_is_missing_are_steps_too()
    {
        MakeADisc screen = AProjectOfFive(["Ion", "Sam"], "left");
        screen.Reopening.LeaveItOff(screen.Reopening.NotFound[0]);
        Assert.Equal("Undo leaving off Ion as named (Ctrl+Z)", screen.Undo.WhatUndoDoes);
        screen.Undo.Undo();
        Assert.Equal(["Ion as named", "Sam as named"], screen.Reopening.NotFound.Select(each => each.Name));
        Assert.False(screen.Undo.CanUndo);
        Assert.Equal("Nothing to undo. Undo takes back the last change to this list. (Ctrl+Z)", screen.Undo.WhatUndoDoes);

        string missing = screen.Reopening.WhatDidNotComeBack!;
        Assert.Contains("one.pdf", missing, StringComparison.Ordinal);
        screen.Reopening.LeaveTheRestOff();
        Assert.Null(screen.Reopening.WhatDidNotComeBack);
        Assert.Equal("Undo leaving off 2 missing things (Ctrl+Z)", screen.Undo.WhatUndoDoes);

        // The line about them comes back with them, and is told to the window.
        List<string?> told = [];
        screen.Reopening.PropertyChanged += (_, said) => told.Add(said.PropertyName);
        screen.Undo.Undo();
        Assert.Equal(missing, screen.Reopening.WhatDidNotComeBack);
        Assert.Equal(2, screen.Reopening.Kept.Count);
        Assert.Contains("WhatDidNotComeBack", told);
        screen.Undo.Redo();
        Assert.Null(screen.Reopening.WhatDidNotComeBack);
    }

    // What is known of a game in red is still known after something else was
    // taken back: what was not ticked in it, and where it belongs.
    [Fact]
    public void A_game_found_after_something_else_was_undone_has_its_ticks_and_its_place()
    {
        MakeADisc screen = AScreen();
        string duke = AGame("Duke", files: true);
        File.WriteAllText(APath.Combine(duke, "maps.zip"), "maps");
        screen.Adding.Add(Read(duke));
        screen.Adding.Add(Read(AGame("Ion")));
        screen.WhatGoesOnIt[0].EveryThing().Last().IsOn = false;
        string ticked = Ticks(screen.WhatGoesOnIt[0]);
        Assert.Matches(@"\+.*-$", ticked);
        string now = APath.Combine(_root, "moved", "Duke");
        Directory.CreateDirectory(APath.GetDirectoryName(now)!);
        Directory.Move(duke, now);
        Assert.NotNull(screen.Reopening.AGameHasGone());

        screen.Renaming.FinishRenaming(screen.WhatGoesOnIt[0], "Ion Fury");
        screen.Undo.Undo();
        Assert.Null(screen.Reopening.FindIt(Assert.Single(screen.Reopening.NotFound), now));
        Assert.Equal("Duke Ion", InOrder(screen));
        Assert.Equal(ticked, Ticks(screen.WhatGoesOnIt[0]));

        // Two in red. The second goes after the first, though that one is in
        // another folder than the one the project knew.
        screen = AProjectOfFive(["Duke", "Ion"], "places");
        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], Make("Duke", APath.Combine(_root, "there", "Duke"))));
        screen.Renaming.FinishRenaming(screen.WhatGoesOnIt[1], "Quake II");
        screen.Undo.Undo();
        Assert.Null(screen.Reopening.FindIt(screen.Reopening.NotFound[0], Make("Ion", APath.Combine(_root, "there", "Ion"))));
        Assert.Equal("Duke Ion Quake Raptor Sam", InOrder(screen));
    }

    // --------------------------------------------- what is not a step

    [Fact]
    public void What_leaves_the_list_as_it_was_is_no_step()
    {
        MakeADisc screen = AScreen();
        Assert.False(screen.Undo.CanUndo);
        screen.Adding.Add(Read(AGame("Duke", patch: true)));
        screen.WhatIsSelected = screen.WhatGoesOnIt[0];
        screen.Attaching.AddTheGamesOwn([AFile("manual.pdf")], GameExtraKind.Manual);
        string said = screen.Undo.WhatUndoDoes;

        // The same again, and what is not the list's.
        screen.Attaching.AddTheGamesOwn([AFile("manual.pdf")], GameExtraKind.Manual);
        screen.WhatIsSelected = null;
        screen.WhatIsSelected = screen.WhatGoesOnIt[0].EveryThing().First();
        screen.WhatGoesOnIt[0].IsOpened = false;
        screen.WhatGoesOnIt[0].EveryThing().First().IsOn = true;
        screen.Renaming.FinishRenaming(screen.WhatGoesOnIt[0], "Duke");
        screen.Order.MoveThePicked(1);
        screen.Order.SortTheGames();
        screen.Label = "TYPED";
        screen.OutputFolder = APath.Combine(_root, "chosen");
        screen.Medium = Media.Dvd9;
        screen.Checksums = !screen.Checksums;
        screen.MusicAndExtras.Manual = AFile("the disc's.pdf");
        screen.Look.MenuHeading = "A heading";
        screen.Adding.TakeOff(null);
        screen.Adding.TakeOffWhatIsLeftOff();
        Assert.Equal(said, screen.Undo.WhatUndoDoes);

        // Which the undo of a step before them leaves as they are.
        screen.Undo.Undo();
        Assert.Empty(screen.AsAProject().Games[0].OwnOrNone);
        Assert.Equal("TYPED", screen.Label);
        Assert.Equal(APath.Combine(_root, "chosen"), screen.OutputFolder);
        Assert.Equal(Media.Dvd9, screen.Medium);
        Assert.Equal("A heading", screen.Look.MenuHeading);
        Assert.NotNull(screen.MusicAndExtras.Manual);
        Assert.True(screen.Undo.CanUndo);
        screen.Undo.Undo();
        Assert.Empty(screen.WhatGoesOnIt);
        Assert.False(screen.Undo.CanUndo);
        Assert.Equal("TYPED", screen.Label);
        Assert.Equal(APath.Combine(_root, "chosen"), screen.OutputFolder);
    }

    // ------------------------------------- what the first game names

    [Fact]
    public void The_name_and_the_folder_a_game_gave_the_disc_go_and_come_with_it()
    {
        MakeADisc screen = AScreen();
        screen.Adding.Add(Read(AGame("Duke")));
        Assert.Equal("DUKE", screen.Label);
        Assert.Equal(@"C:\d\Duke Disc", screen.OutputFolder);

        screen.Undo.Undo();
        Assert.Equal(string.Empty, screen.Label);
        Assert.Equal(string.Empty, screen.OutputFolder);

        // So the next one names it, and Redo brings the first one's back.
        screen.Undo.Redo();
        Assert.Equal("DUKE", screen.Label);
        Assert.Equal(@"C:\d\Duke Disc", screen.OutputFolder);

        // Suggested again, so a new disc does not keep it.
        screen.StartAgain();
        Assert.Equal(string.Empty, screen.OutputFolder);
        screen.Adding.Add(Read(AGame("Ion")));
        Assert.Equal("ION", screen.Label);
        Assert.Equal(@"C:\d\Ion Disc", screen.OutputFolder);
    }

    [Fact]
    public void A_name_typed_or_a_folder_chosen_since_stays()
    {
        MakeADisc screen = AScreen();
        screen.Adding.Add(Read(AGame("Duke")));
        screen.Label = "MINE";
        screen.Undo.Undo();
        Assert.Equal("MINE", screen.Label);
        Assert.Equal(string.Empty, screen.OutputFolder);

        screen.OutputFolder = @"C:\chosen";
        screen.Undo.Redo();
        Assert.Equal("MINE", screen.Label);
        Assert.Equal(@"C:\chosen", screen.OutputFolder);
        screen.Undo.Undo();
        Assert.Equal(@"C:\chosen", screen.OutputFolder);

        // Chosen, so a new disc keeps it.
        screen.Undo.Redo();
        screen.StartAgain();
        Assert.Equal(@"C:\chosen", screen.OutputFolder);
    }

    // -------------------------------------------- another disc, and a run

    [Fact]
    public void Another_disc_has_nothing_to_undo_or_redo()
    {
        MakeADisc screen = AScreen();
        screen.Adding.Add(Read(AGame("Duke")));
        screen.Adding.Add(Read(AGame("Ion")));
        screen.Undo.Undo();
        Assert.True(screen.Undo.CanUndo && screen.Undo.CanRedo);

        screen.StartAgain();
        Assert.False(screen.Undo.CanUndo || screen.Undo.CanRedo);
        Assert.Null(screen.Undo.Undo());
        Assert.Null(screen.Undo.Redo());
        Assert.Empty(screen.WhatGoesOnIt);

        screen.Adding.Add(Read(AGame("Sam")));
        screen.Adding.Add(Read(AGame("Quake")));
        screen.Undo.Undo();
        screen.OpenThis(TheProjectOfFive(["Ion"], "another"));
        Assert.False(screen.Undo.CanUndo || screen.Undo.CanRedo);

        // And the next step goes back to what was opened, and no further.
        screen.Adding.TakeOff(screen.WhatGoesOnIt[0]);
        Assert.True(screen.Undo.CanUndo);
        screen.Undo.Undo();
        Assert.Equal("Duke Quake Raptor Sam", InOrder(screen));
        Assert.False(screen.Undo.CanUndo);
    }

    // Into a window just opened, where nothing has looked at the list since
    // it was empty: opening is not something to take back.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_project_opened_first_of_all_is_where_things_begin(bool withOneOffTheList)
    {
        MakeADisc screen = AScreen();
        screen.OpenThis(TheProjectOfFive(withOneOffTheList ? ["Ion"] : [], "first of all"));

        Assert.NotEmpty(screen.WhatGoesOnIt);
        Assert.False(screen.Undo.CanUndo || screen.Undo.CanRedo);

        string stands = InOrder(screen);
        screen.Label = "TYPED";
        Assert.False(screen.Undo.CanUndo);
        screen.Adding.TakeOff(screen.WhatGoesOnIt[2]);
        screen.Undo.Undo();
        Assert.Equal(stands, InOrder(screen));
        Assert.False(screen.Undo.CanUndo);
    }

    [Fact]
    public async Task Nothing_is_undone_while_a_disc_is_being_made()
    {
        ABuilderThatWaits builder = new();
        MakeADisc screen = AScreen(builder);
        screen.Adding.Add(Read(AGame("Duke")));
        screen.Adding.Add(Read(AGame("Ion")));
        screen.Undo.Undo();
        List<string?> told = [];
        screen.Undo.PropertyChanged += (_, said) => told.Add(said.PropertyName);

        Task making = screen.Building.MakeIt();
        Assert.True(screen.Work.IsWorking);
        Assert.False(screen.Undo.CanUndo || screen.Undo.CanRedo);
        Assert.Contains(nameof(UndoOnTheList.CanUndo), told);
        Assert.Null(screen.Undo.Undo());
        Assert.Null(screen.Undo.Redo());
        Assert.Equal("Duke", InOrder(screen));

        told.Clear();
        builder.Finish();
        await making;
        Assert.True(screen.Undo.CanUndo && screen.Undo.CanRedo);
        Assert.Contains(nameof(UndoOnTheList.CanRedo), told);
    }

    // ------------------------------------------------------- the rows

    [Fact]
    public void A_game_put_back_is_picked_and_has_open_what_it_had_open_and_the_others_are_not_drawn_again()
    {
        MakeADisc screen = AScreen();

        foreach (string each in Five)
        {
            screen.Adding.Add(Read(AGame(each)));
        }

        AThingOnTheDisc[] rows = [.. screen.WhatGoesOnIt];
        rows[1].IsOpened = false;
        screen.Adding.TakeOff(rows[1]);
        List<string> drawn = [];
        ((System.Collections.Specialized.INotifyCollectionChanged)screen.WhatGoesOnIt).CollectionChanged += (_, e) => drawn.Add(e.Action.ToString());

        Assert.Same(rows[1], screen.Undo.Undo());

        Assert.Equal(["Add"], drawn);
        Assert.Equal(rows, screen.WhatGoesOnIt);
        Assert.False(rows[1].IsOpened);
        Assert.Same(rows[1], screen.WhatIsSelected);

        // Gone again, nothing of it is picked.
        Assert.Null(screen.Undo.Redo());
        Assert.Null(screen.ThePickedGame);
    }

    // The window puts the keys on the row it is given, so with nothing that
    // stands out they stay on the one that was picked.
    [Fact]
    public void With_no_game_that_stands_out_the_picked_one_is_looked_at()
    {
        MakeADisc screen = AScreen();
        screen.Adding.Add(Read(AGame("Duke")));
        screen.Adding.Add(Read(AGame("Ion")));
        screen.Adding.Add(Read(AGame("Sam")));
        AThingOnTheDisc duke = screen.WhatGoesOnIt[0];
        screen.WhatIsSelected = duke;

        Assert.Same(duke, screen.Undo.Undo());
        Assert.Same(duke, screen.WhatIsSelected);
        Assert.Equal("Duke Ion", InOrder(screen));
    }

    // Looking for a game asks its disk, which may be a slow one in another
    // room. Taking back an order or a tick asks for nothing.
    [Fact]
    public void Only_when_a_game_comes_back_is_it_seen_whether_any_is_gone()
    {
        MakeADisc screen = AScreen();
        string duke = AGame("Duke");
        screen.Adding.Add(Read(duke));
        screen.Adding.Add(Read(AGame("Ion")));
        screen.Adding.Add(Read(AGame("Sam")));
        screen.WhatIsSelected = screen.WhatGoesOnIt[2];
        screen.Order.MoveThePicked(-1);
        Directory.Delete(duke, recursive: true);

        screen.Undo.Undo();
        Assert.Equal("Duke Ion Sam", InOrder(screen));
        Assert.Empty(screen.Reopening.NotFound);

        screen.Adding.TakeOff(screen.WhatGoesOnIt[2]);
        screen.Undo.Undo();
        Assert.Equal("Ion Sam", InOrder(screen));
        Assert.Single(screen.Reopening.NotFound);
    }

    [Fact]
    public void Every_row_whose_tick_goes_back_says_so_and_so_do_those_it_is_in()
    {
        MakeADisc screen = AScreen();
        string duke = AGame("Duke", files: true);
        Directory.CreateDirectory(APath.Combine(duke, "Data"));
        File.WriteAllText(APath.Combine(duke, "Data", "one.dat"), "one");
        File.WriteAllText(APath.Combine(duke, "Data", "two.dat"), "two");
        screen.Adding.Add(Read(duke));
        AThingOnTheDisc game = screen.WhatGoesOnIt[0];
        AThingOnTheDisc data = game.EveryRow().First(each => each.Name == "Data");
        AThingOnTheDisc one = data.EveryThing().First();
        one.IsOn = false;
        List<string> said = [];

        foreach (AThingOnTheDisc each in new[] { game, data, one })
        {
            each.PropertyChanged += (_, what) => said.Add(each.Name + " " + what.PropertyName);
        }

        Assert.Same(game, screen.Undo.Undo());
        Assert.True(game.IsOn == true && data.IsOn == true && one.IsOn == true);
        Assert.Contains("Duke IsOn", said);
        Assert.Contains("Data IsOn", said);
        Assert.Contains("one.dat IsOn", said);
        Assert.Contains(screen.AsAProject().Games[0].Files, each => each.Name == "one.dat");
    }

    [Fact]
    public void An_order_somebody_made_is_theirs_again_when_the_sort_is_undone()
    {
        MakeADisc screen = AScreen();

        foreach (string each in Five)
        {
            screen.Adding.Add(Read(AGame(each)));
        }

        screen.WhatIsSelected = screen.WhatGoesOnIt[0];
        screen.Order.MoveThePicked(1);
        AQuestion? asked = screen.Order.WhatSortingWouldLose(HowToSort.ByNameZToA);
        Assert.Contains("Undo, above the list, puts it back.", asked?.Because, StringComparison.Ordinal);
        screen.Order.SortTheGames(HowToSort.ByNameZToA);
        Assert.Null(screen.Order.WhatSortingWouldLose(HowToSort.ByNameAToZ));

        screen.Undo.Undo();
        Assert.Equal("Ion Duke Quake Raptor Sam", InOrder(screen));
        Assert.NotNull(screen.Order.WhatSortingWouldLose(HowToSort.ByNameZToA));

        // And before it was moved it was nobody's.
        screen.Undo.Undo();
        Assert.Equal("Duke Ion Quake Raptor Sam", InOrder(screen));
        Assert.Null(screen.Order.WhatSortingWouldLose(HowToSort.ByNameZToA));
    }

    [Fact]
    public void A_hundred_steps_are_kept_and_the_oldest_is_let_go_of()
    {
        MakeADisc screen = AScreen();
        screen.Adding.Add(Read(AGame("Duke")));

        for (int at = 1; at <= 105; at++)
        {
            screen.Renaming.FinishRenaming(screen.WhatGoesOnIt[0], "Duke " + at);
        }

        int undone = 0;

        while (screen.Undo.CanUndo)
        {
            screen.Undo.Undo();
            undone++;
        }

        Assert.Equal(100, undone);
        Assert.Equal("Duke 5", InOrder(screen));
    }

    // -------------------------------------------------- on the window

    [Theory]
    [InlineData("UndoOnTheList", "Undo", "{Binding Undo.CanUndo}", "{Binding Undo.WhatUndoDoes}", "TakeItBack", "Undo.Undo()")]
    [InlineData("RedoOnTheList", "Redo", "{Binding Undo.CanRedo}", "{Binding Undo.WhatRedoDoes}", "DoItAgain", "Undo.Redo()")]
    public void Each_link_is_grey_with_nothing_to_do_and_says_what_it_does_even_then(
        string name, string says, string live, string pointedAt, string pressed, string does)
    {
        XElement links = XDocument.Load(Repository.File("src", "DiscWright.App", "UndoAndRedo.xaml")).Root!;
        XElement link = Assert.Single(links.Descendants(Xaml + "Button"), each => (string?)each.Attribute("AutomationProperties.AutomationId") == name);

        Assert.Equal(says, (string?)link.Attribute("Content"));
        Assert.Equal(live, (string?)link.Attribute("IsEnabled"));
        Assert.Equal(pointedAt, (string?)link.Attribute("ToolTip"));
        Assert.Equal("True", (string?)link.Attribute("ToolTipService.ShowOnDisabled"));
        Assert.Equal(pointedAt, (string?)link.Attribute("AutomationProperties.HelpText"));
        Assert.Equal(pressed, (string?)link.Attribute("Click"));
        Assert.Contains(
            $"private void {pressed}(object sender, RoutedEventArgs e) => LookAt((DataContext as MakeADisc)?.{does});",
            Code("UndoAndRedo.xaml.cs"), StringComparison.Ordinal);

        // Over the list, on the line that says what the list is.
        XElement there = Assert.Single(
            XDocument.Load(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml")).Descendants(XNamespace.Get("clr-namespace:DiscWright.App") + "UndoAndRedo"));
        Assert.Equal("WHAT GOES ON IT", (string?)Assert.Single(there.Parent!.Elements(Xaml + "TextBlock")).Attribute("Text"));
        Assert.Equal("Right", (string?)there.Attribute("HorizontalAlignment"));
    }

    [Fact]
    public void The_keys_are_the_boxs_own_in_a_box_and_a_folder_of_games_is_one_step()
    {
        string code = Code("UndoAndRedo.xaml.cs");

        Assert.Contains("if (Keyboard.Modifiers != ModifierKeys.Control || e.OriginalSource is TextBoxBase || ", code, StringComparison.Ordinal);
        Assert.Matches(@"e\.Key == Key\.Z\)\s*\{\s*LookAt\(screen\.Undo\.Undo\(\)\);\s*e\.Handled = true;", code);
        Assert.Matches(@"e\.Key == Key\.Y\)\s*\{\s*LookAt\(screen\.Undo\.Redo\(\)\);\s*e\.Handled = true;", code);
        Assert.Contains("(_window as MainWindow)?.TheListOfGames.KeepPicked(row)", code, StringComparison.Ordinal);

        // Held over the whole of adding, the questions between included.
        string window = Code("TheListOfGames.xaml.cs");
        string adding = window[window.IndexOf("private void Add(IEnumerable<string> folders)", StringComparison.Ordinal)..];
        Assert.InRange(
            adding.IndexOf("using IDisposable one = Screen.Undo.OneStep();", StringComparison.Ordinal),
            0,
            adding.IndexOf("foreach (TakingFoldersOn.WhatToDo step in ", StringComparison.Ordinal));
    }

    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static string Code(string file) => File.ReadAllText(Repository.File("src", "DiscWright.App", file));

    // ------------------------------------------------- made for the tests

    private static readonly string[] Five = ["Duke", "Ion", "Quake", "Raptor", "Sam"];

    private static readonly GameFolderReader Reader = GameFolderReader.InTheUsualOrder(new NoFacts());

    private static MakeADisc AScreen(IBuildDiscs? builder = null) =>
        TheMainWindowWithoutAWindow.New(
            builder: builder, disk: new WindowsFileSystem(), reader: Reader, places: new WhereDiscsWouldGo(@"C:\d", @"C:\h", []));

    private static GameFolder Read(string folder) =>
        Assert.IsType<Outcome<GameFolder>.Ok>(Reader.Read(new WindowsFileSystem().List(folder))).Value;

    private string AFile(string name)
    {
        string path = APath.Combine(_root, "files", name);
        Directory.CreateDirectory(APath.GetDirectoryName(path)!);
        File.WriteAllText(path, name);
        return path;
    }

    /// <summary>A folder with a game in it, a GOG download unless it is to be files.</summary>
    private string AGame(string name, bool patch = false, bool files = false, string? at = null)
    {
        string folder = APath.Combine(_root, at ?? name);
        Directory.CreateDirectory(folder);
        string small = name.ToLowerInvariant();
        File.WriteAllText(APath.Combine(folder, files ? small + ".exe" : $"setup_{small}_1.0_(100).exe"), "a game");

        if (!files)
        {
            File.WriteAllText(APath.Combine(folder, "readme.txt"), "a file beside it");
        }

        if (patch)
        {
            File.WriteAllText(APath.Combine(folder, $"patch_{small}_1.0_(100)_to_1.1_(200).exe"), "a patch");
        }

        return folder;
    }

    private MakeADisc AProjectOfFive(string[] moved, string at)
    {
        MakeADisc screen = AScreen();
        screen.OpenThis(TheProjectOfFive(moved, at));
        Assert.Equal(moved.Select(each => each + " as named"), screen.Reopening.NotFound.Select(each => each.Name));
        return screen;
    }

    /// <summary>
    /// Duke, Ion, Quake, Raptor and Sam, each with a patch and Raptor a folder
    /// of files, some of them not where they were.
    /// </summary>
    private Reopened TheProjectOfFive(string[] moved, string at)
    {
        List<object> entries = [];

        foreach (string name in Five)
        {
            string folder = APath.Combine(_root, "was", at, name);

            // Quake had two manuals, and neither is there any more.
            entries.Add(name == "Raptor" ? new { Folder = folder, GameName = name + " as named", Source = "Files" }
                : name == "Quake" ? new { Folder = folder, GameName = name + " as named", Source = "GOG", Setup = APath.Combine(folder, InstallerOf(name)), OwnManuals = (string[])[APath.Combine(folder, "one.pdf"), APath.Combine(folder, "two.pdf")] }
                : new { Folder = folder, GameName = name + " as named", Source = "GOG", Setup = APath.Combine(folder, InstallerOf(name)) });

            if (!moved.Contains(name))
            {
                Make(name, folder);
            }
        }

        for (int which = 0; which < Five.Length; which++)
        {
            if (Five[which] != "Raptor")
            {
                string folder = APath.Combine(_root, "was", at, Five[which]);

                entries.Add(new { Folder = folder, GameName = Five[which] + " patch", Kind = "AddOn", Source = "GOG", Parent = which, Setup = APath.Combine(folder, PatchOf(Five[which])) });
            }
        }

        return ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(JsonSerializer.Serialize(new { Label = "FIVE", Games = entries }))).Value,
            Reader,
            new WindowsFileSystem(),
            path => new FileInfo(path).Length);
    }

    private static string InstallerOf(string name) => $"setup_{name.ToLowerInvariant()}_1.0_(100).exe";

    private static string PatchOf(string name) => $"patch_{name.ToLowerInvariant()}_1.0_(100)_to_1.1_(200).exe";

    private static string TheShort(string name) => name.Replace(" as named", string.Empty, StringComparison.Ordinal);

    private static string Make(string name, string folder)
    {
        Directory.CreateDirectory(folder);

        if (name == "Raptor")
        {
            File.WriteAllText(APath.Combine(folder, "raptor.exe"), "the game");
            return folder;
        }

        File.WriteAllText(APath.Combine(folder, InstallerOf(name)), "an installer");
        File.WriteAllText(APath.Combine(folder, PatchOf(name)), "a patch");
        return folder;
    }

    private static string InOrder(MakeADisc screen)
    {
        Assert.Equal(screen.WhatGoesOnIt.Select(each => each.Name), screen.AsAProject().Games.Select(each => each.Name));

        return string.Join(' ', screen.WhatGoesOnIt.Select(each => TheShort(each.Name)));
    }

    private static string Ticks(AThingOnTheDisc row) =>
        string.Join(" ", row.EveryThing().Select(each => each.Name + (each.IsOn == true ? "+" : "-")));

    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }

    private sealed class ABuilderThatWaits : IBuildDiscs
    {
        private readonly TaskCompletionSource<Outcome<BuiltDiscs>> _made = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder, IProgress<BuildProgress>? progress, CancellationToken ct) => _made.Task;

        internal void Finish() => _made.SetResult(new BuiltDiscs([]));
    }
}
