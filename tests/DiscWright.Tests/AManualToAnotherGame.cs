using DiscWright.Core;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// A manual or an extra added to the wrong game, moved to the right one by
/// dragging it there or by its right click. xniwo, discwright#98.
/// </summary>
public class AManualToAnotherGame
{
    private const string Book = @"D:\goodies\ion.pdf";
    private const string Map = @"D:\goodies\map.png";

    private static MakeADisc ThreeGames()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        GameFolder one = TheMainWindowWithoutAWindow.AGame("one", 1000, parts: 1);
        GameFolder two = TheMainWindowWithoutAWindow.AGame("two", 1000, parts: 1);

        window.Adding.Add(one with { Own = [new GameExtra(Book, GameExtraKind.Manual, 40), new GameExtra(Map, GameExtraKind.Extra, 7)] });
        window.WhatIsSelected = window.WhatGoesOnIt[0];
        window.Attaching.AttachToThePickedGame([@"D:\one\setup_one_dlc.exe"]);
        window.Adding.Add(two with { Own = [new GameExtra(@"D:\goodies\two.pdf", GameExtraKind.Manual, 5)] });
        window.Adding.Add(TheMainWindowWithoutAWindow.AGame("three", 1000, parts: 1));

        return window;
    }

    private static AThingOnTheDisc RowOf(MakeADisc window, string path) =>
        window.WhatGoesOnIt.SelectMany(game => game.EveryRow()).Single(row => row.CanBeEither && row.ItsPath == path);

    private static string[] TheOwnOf(MakeADisc window, int game) =>
        [.. window.AsAProject().Games[game].OwnOrNone.Select(own => $"{own.Kind} {own.Path} {own.Bytes}")];

    [Fact]
    public void It_goes_to_the_other_game_as_what_it_was_and_after_what_is_there()
    {
        MakeADisc window = ThreeGames();

        AThingOnTheDisc? there = window.Attaching.GiveTo(RowOf(window, Book), window.WhatGoesOnIt[1]);

        Assert.Equal([$"Extra {Map} 7"], TheOwnOf(window, 0));
        Assert.Equal([@"Manual D:\goodies\two.pdf 5", $"Manual {Book} 40"], TheOwnOf(window, 1));
        Assert.Same(RowOf(window, Book), there);
        Assert.Contains(there!, window.WhatGoesOnIt[1].EveryRow());
    }

    /// <summary>Wherever on the other game it is let go: its name, its installer, its folder.</summary>
    [Fact]
    public void Any_row_of_the_other_game_takes_it()
    {
        int rows = ThreeGames().WhatGoesOnIt[1].EveryRow().Count();
        Assert.True(rows > 3);

        for (int at = 0; at < rows; at++)
        {
            MakeADisc window = ThreeGames();
            AThingOnTheDisc over = window.WhatGoesOnIt[1].EveryRow().ElementAt(at);
            Assert.True(window.Attaching.MayBeGivenTo(RowOf(window, Map), over));
            Assert.NotNull(window.Attaching.GiveTo(RowOf(window, Map), over));
            Assert.Contains($"Extra {Map} 7", TheOwnOf(window, 1));
        }
    }

    [Fact]
    public void One_that_is_not_ticked_stays_not_ticked()
    {
        MakeADisc window = ThreeGames();
        RowOf(window, Book).IsOn = false;

        AThingOnTheDisc there = Assert.IsType<AThingOnTheDisc>(window.Attaching.GiveTo(RowOf(window, Book), window.WhatGoesOnIt[2]));

        Assert.False(there.IsOn);
        Assert.Empty(TheOwnOf(window, 2));

        there.IsOn = true;
        Assert.Equal([$"Manual {Book} 40"], TheOwnOf(window, 2));
    }

    [Fact]
    public void Nothing_else_is_carried_there_and_it_goes_nowhere_it_already_is()
    {
        MakeADisc window = ThreeGames();
        AThingOnTheDisc[] all = [.. window.WhatGoesOnIt.SelectMany(game => game.EveryRow())];

        foreach (AThingOnTheDisc row in all)
        {
            Assert.Equal(row.What is "the manual" or "an extra", AttachingToAGame.WhatADragCarries(row) is not null);

            foreach (AThingOnTheDisc over in all)
            {
                bool may = row.CanBeEither && window.WhatGoesOnIt.All(game => !game.EveryRow().Contains(row) || !game.EveryRow().Contains(over));
                Assert.Equal(may, window.Attaching.MayBeGivenTo(row, over));

                // Never both ways at once, so letting go means one thing.
                Assert.False(may && window.Order.MayBeLetGoOver(row, over));
            }

            Assert.False(window.Attaching.MayBeGivenTo(row, null));
        }

        Assert.False(window.Attaching.MayBeGivenTo(null, all[0]));
        Assert.Null(window.Attaching.GiveTo(RowOf(window, Book), window.WhatGoesOnIt[0]));
        Assert.Equal(2, TheOwnOf(window, 0).Length);
    }

    /// <summary>Two buttons for one file, and one name twice in the folder on the disc.</summary>
    [Fact]
    public void A_game_that_has_the_same_file_does_not_take_it_again()
    {
        MakeADisc window = ThreeGames();
        window.WhatIsSelected = window.WhatGoesOnIt[2];
        window.Attaching.AddTheGamesOwn([Book.ToUpperInvariant()], GameExtraKind.Extra);

        Assert.False(window.Attaching.MayBeGivenTo(RowOf(window, Book), window.WhatGoesOnIt[2]));
        Assert.Equal(["two"], window.Attaching.TheGamesItCouldGoTo(RowOf(window, Book)).Select(game => game.Name));
    }

    [Fact]
    public void The_right_click_lists_every_other_game_and_none_on_a_disc_of_one()
    {
        MakeADisc window = ThreeGames();
        Assert.Equal(["two", "three"], window.Attaching.TheGamesItCouldGoTo(RowOf(window, Book)).Select(game => game.Name));
        Assert.Empty(window.Attaching.TheGamesItCouldGoTo(window.WhatGoesOnIt[0]));

        MakeADisc alone = TheMainWindowWithoutAWindow.New();
        alone.Adding.Add(TheMainWindowWithoutAWindow.AGame("one", 1000, parts: 1) with { Own = [new GameExtra(Book, GameExtraKind.Manual, 40)] });
        Assert.Empty(alone.Attaching.TheGamesItCouldGoTo(RowOf(alone, Book)));
    }

    /// <summary>One press of Undo, as the window does it, and its add-on never left.</summary>
    [Fact]
    public void Undo_brings_it_back_in_one_step_and_the_add_on_stayed()
    {
        MakeADisc window = ThreeGames();
        string[] was = TheOwnOf(window, 0);

        using (window.Undo.OneStep())
        {
            window.Attaching.GiveTo(RowOf(window, Book), window.WhatGoesOnIt[1]);
        }

        Assert.Equal(0, Assert.Single(window.AsAProject().AddOnsOrNone).BelongsTo);
        window.Undo.Undo();

        Assert.Equal(was, TheOwnOf(window, 0));
        Assert.Single(TheOwnOf(window, 1));
    }

    /// <summary>The window asks both, carries either, and moves it as one step.</summary>
    [Theory]
    [InlineData("TheOrder.WhatADragCarries(row) ?? AttachingToAGame.WhatADragCarries(row)")]
    [InlineData("Screen.Order.MayBeLetGoOver(carried, over) || Screen.Attaching.MayBeGivenTo(carried, over)")]
    [InlineData("using (Screen.Undo.OneStep())\n        {\n            there = Screen.Attaching.GiveTo(carried, over);")]
    [InlineData("one.Click += (_, _) => GiveItTo(row, game);")]
    public void The_window_says_so_too(string code) =>
        Assert.Contains(
            code,
            File.ReadAllText(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml.cs")).Replace("\r\n", "\n", StringComparison.Ordinal),
            StringComparison.Ordinal);
}
