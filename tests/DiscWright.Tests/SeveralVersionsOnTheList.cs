using DiscWright.Core;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// Putting several versions of a game under one button of the menu, from the
/// list of games: what the question starts with, what taking it does, and
/// that it lasts through everything else done to the list.
/// </summary>
public class SeveralVersionsOnTheList
{
    [Fact]
    public void Two_games_go_under_one_button_and_come_out_again()
    {
        MakeADisc screen = AScreen("Emberfall", "Harbour Tales", "Harbour Tales (Remastered)");
        OneButtonForSeveral about = About(screen, 1);

        Assert.Equal([false, true, false], about.Games.Select(each => each.IsTicked));
        Assert.False(about.CanTakeIt);

        about.Games[2].IsTicked = true;

        Assert.Equal("Harbour Tales", about.Words);
        Assert.True(about.CanTakeIt);
        Assert.Equal("Put them under one button", about.WhatTheButtonSays);
        Assert.Contains("one button, Harbour Tales.", about.WhatItWillDo, StringComparison.Ordinal);
        Assert.Contains("each of the 2,", about.WhatItWillDo, StringComparison.Ordinal);

        // Nothing until it is taken.
        Assert.All(screen.AsAProject().Games, game => Assert.Null(game.Under));

        screen.Versions.Take(about);

        Assert.Equal([null, "Harbour Tales", "Harbour Tales"], Under(screen));
        Assert.Equal([null, "version", "version"], screen.WhatGoesOnIt.Select(row => row.WhatItSays));
        Assert.Contains("Under one button on the menu, Harbour Tales", screen.WhatGoesOnIt[1].OnHover, StringComparison.Ordinal);

        // Asked again, it starts as it is, and with one ticked it is undone.
        about = About(screen, 2);
        Assert.Equal([false, true, true], about.Games.Select(each => each.IsTicked));
        about.Games[1].IsTicked = false;
        Assert.Equal("Give each its own button", about.WhatTheButtonSays);
        Assert.True(about.CanTakeIt);
        screen.Versions.Take(about);

        Assert.Equal([null, null, null], Under(screen));
        Assert.All(screen.WhatGoesOnIt, row => Assert.Null(row.WhatItSays));
        Assert.DoesNotContain("Under one button", screen.WhatGoesOnIt[1].OnHover, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Harbour Tales|Harbour Tales (Remastered)", "Harbour Tales")]
    [InlineData("Harbour Tales - Gold|Harbour Tales - Silver", "Harbour Tales")]
    [InlineData("Harbour Tales: Gold|harbour tales Remastered", "Harbour Tales")]
    [InlineData("Metro Exodus 1.0.8.39|Metro Exodus 3.0.8.39", "Metro Exodus")]
    [InlineData("Emberfall|Quiet Orchard", "Emberfall")]
    [InlineData("Harbour|Harbour", "Harbour")]
    public void The_words_offered_are_what_their_names_share(string names, string words)
    {
        MakeADisc screen = AScreen(names.Split('|'));
        OneButtonForSeveral about = About(screen, 0);
        about.Games[1].IsTicked = true;

        Assert.Equal(words, about.Words);
    }

    [Fact]
    public void Words_somebody_typed_are_kept_whatever_is_ticked_and_never_nothing()
    {
        MakeADisc screen = AScreen("A one", "A two", "A three");
        OneButtonForSeveral about = About(screen, 0);
        about.Games[1].IsTicked = true;
        about.Words = "  Every\nA  ";
        about.Games[2].IsTicked = true;

        Assert.Equal("  Every\nA  ", about.Words);
        screen.Versions.Take(about);
        Assert.Equal(["Every A", "Every A", "Every A"], Under(screen));

        about = About(screen, 0);
        about.Words = "   ";
        Assert.False(about.CanTakeIt);
        Assert.Equal("The button needs something to say.", about.WhatItWillDo);
    }

    [Fact]
    public void It_lasts_through_a_tick_a_rename_and_another_game_and_Undo_takes_it_back()
    {
        MakeADisc screen = AScreen("Harbour Tales", "Harbour Tales (Remastered)");
        Together(screen, 0, 1);

        screen.WhatGoesOnIt[0].Inside[0].IsOn = false;
        screen.Renaming.BeginRenaming(screen.WhatGoesOnIt[1]);
        screen.Renaming.FinishRenaming(screen.WhatGoesOnIt[1], "Harbour Tales (New)");
        screen.Adding.Add(AGame("Emberfall"));

        Assert.Equal(["Harbour Tales", "Harbour Tales", null], Under(screen));
        Assert.Equal(["version", "version", null], screen.WhatGoesOnIt.Select(row => row.WhatItSays));

        MakeADisc again = AScreen("Harbour Tales", "Harbour Tales (Remastered)");
        Together(again, 0, 1);
        Assert.Equal("Undo putting versions under one button, Harbour Tales (Ctrl+Z)", again.Undo.WhatUndoDoes);
        again.Undo.Undo();

        Assert.Equal([null, null], Under(again));
        Assert.All(again.WhatGoesOnIt, row => Assert.Null(row.WhatItSays));

        again.Undo.Redo();

        Assert.Equal(["Harbour Tales", "Harbour Tales"], Under(again));
        Assert.All(again.WhatGoesOnIt, row => Assert.Equal("version", row.WhatItSays));

        OneButtonForSeveral about = About(again, 0);
        about.Games[1].IsTicked = false;
        again.Versions.Take(about);

        Assert.Equal("Undo giving each version its own button (Ctrl+Z)", again.Undo.WhatUndoDoes);
    }

    [Fact]
    public void The_last_one_left_says_nothing_of_a_button_it_does_not_share()
    {
        MakeADisc screen = AScreen("Harbour Tales", "Harbour Tales (Remastered)", "Emberfall");
        Together(screen, 0, 1);

        screen.Adding.TakeOff(screen.WhatGoesOnIt[1]);

        Assert.All(screen.WhatGoesOnIt, row => Assert.Null(row.WhatItSays));
    }

    [Fact]
    public void Three_with_two_taken_out_leaves_none_of_them_under_it()
    {
        MakeADisc screen = AScreen("A one", "A two", "A three");
        Together(screen, 0, 1, 2);

        // Only one of the three stays ticked, so there is no button to share.
        OneButtonForSeveral about = About(screen, 0);
        about.Games[1].IsTicked = false;
        about.Games[2].IsTicked = false;
        screen.Versions.Take(about);

        Assert.Equal([null, null, null], Under(screen));
    }

    [Fact]
    public void One_taken_from_a_pair_to_another_button_leaves_no_button_with_one()
    {
        MakeADisc screen = AScreen("A one", "A two", "B one");
        Together(screen, 0, 1);

        OneButtonForSeveral about = About(screen, 2);
        about.Games[1].IsTicked = true;
        about.Words = "B";
        screen.Versions.Take(about);

        Assert.Equal([null, "B", "B"], Under(screen));
    }

    [Fact]
    public void One_game_alone_is_asked_nothing()
    {
        MakeADisc screen = AScreen("Emberfall");

        Assert.False(screen.Versions.ThereAreOthers);
        Assert.Null(screen.Versions.AskAbout(screen.WhatGoesOnIt[0]));
        Assert.Null(screen.Versions.AskAbout(null));

        List<string?> said = [];
        screen.Versions.PropertyChanged += (_, what) => said.Add(what.PropertyName);
        screen.Adding.Add(AGame("Quiet Orchard"));

        Assert.True(screen.Versions.ThereAreOthers);
        Assert.Contains(nameof(SeveralVersions.ThereAreOthers), said);

        // A row inside the game asks about the game.
        Assert.True(screen.Versions.AskAbout(screen.WhatGoesOnIt[1].Inside[0])!.Games[1].IsTicked);
    }

    [Fact]
    public void Two_names_alike_are_only_worth_saying_on_the_same_list()
    {
        MakeADisc screen = AScreen("Remastered", "A one", "Remastered", "B one");
        Assert.Contains("2 games on this disc answer to the same name, Remastered.", screen.WhoWearsTheSameName, StringComparison.Ordinal);

        OneButtonForSeveral about = About(screen, 2);
        about.Games[3].IsTicked = true;
        about.Words = "B";
        screen.Versions.Take(about);

        Assert.Null(screen.WhoWearsTheSameName);
    }

    private static MakeADisc AScreen(params string[] names)
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();

        foreach (string name in names)
        {
            screen.Adding.Add(AGame(name));
        }

        return screen;
    }

    private static OneButtonForSeveral About(MakeADisc screen, int at) => screen.Versions.AskAbout(screen.WhatGoesOnIt[at])!;

    private static void Together(MakeADisc screen, params int[] which)
    {
        OneButtonForSeveral about = About(screen, which[0]);

        foreach (int at in which)
        {
            about.Games[at].IsTicked = true;
        }

        screen.Versions.Take(about);
    }

    private static IEnumerable<string?> Under(MakeADisc screen) => screen.AsAProject().Games.Select(game => game.Under);

    private static GameFolder AGame(string name)
    {
        ListedFile setup = new($"setup_{name}.exe", 1000);

        return new GameFolder(@"C:\games\" + name + Guid.NewGuid().ToString("N")[..4], GameKind.GogInstaller, name, name, setup, [setup, new("readme.txt", 10)], [], null);
    }
}
