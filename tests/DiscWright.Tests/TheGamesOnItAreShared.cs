using System.Collections.ObjectModel;
using System.Reflection;
using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The games on the disc are one list, shared by every part that changes
/// them: what was found, the tree of ticks over it, what will be written and
/// the row that is picked. The window shows one list, so there is one of
/// each, and it is <see cref="TheGamesOnIt"/>'s.
/// </summary>
/// <remarks>
/// Made on 10 December 2026, when the games were moved out of
/// <c>MakeADisc</c> so that the order, renaming, add-ons and adding and
/// taking off can each become an area. The danger is the same quiet one as
/// with <see cref="TheWorkIsShared"/>: an area moved later that kept its own
/// copy of the list would compile and pass its own tests, and sort a list
/// the window is not showing.
/// </remarks>
public sealed class TheGamesOnItAreShared
{
    private static readonly Type[] WhatOnlyTheGamesHold =
    [
        typeof(ObservableCollection<GameFolder>),
        typeof(List<GameFolder>),
        typeof(ObservableCollection<AThingOnTheDisc>),
        typeof(List<AThingOnTheDisc>),
        typeof(List<AddOn>),
        typeof(AThingOnTheDisc),
    ];

    // The one thing allowed to hold a row besides: a step of Undo, which has
    // to put that very row back, open where it was open. It is a note of how
    // the list stood and is never shown or changed, which is why the setter
    // is looked at below.
    private const string AStepsOwnRow = "AGameAsItStood.<Row>k__BackingField";

    private const BindingFlags Everything =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    [Fact]
    public void Nothing_but_the_games_on_it_holds_a_list_of_games_or_the_picked_row()
    {
        Type[] everything = [typeof(MakeADisc), .. TheAreas()];
        List<string> twice = [];

        foreach (Type each in everything)
        {
            foreach (FieldInfo field in each.GetFields(Everything))
            {
                Type held = Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType;

                if (WhatOnlyTheGamesHold.Contains(held))
                {
                    twice.Add($"{each.Name}.{field.Name}");
                }
            }
        }

        // Once and no more, and written once, as the note is made.
        Assert.True(twice.Remove(AStepsOwnRow), "A step of Undo holds no row any more, so nothing here has to allow it one.");
        Assert.Contains(
            typeof(System.Runtime.CompilerServices.IsExternalInit),
            everything.Single(each => each.Name == "AGameAsItStood").GetProperty("Row", Everything)!.SetMethod!.ReturnParameter.GetRequiredCustomModifiers());

        Assert.True(
            twice.Count == 0,
            "These belong to the games on it, and a second one is a list the window is not showing: "
            + string.Join(", ", twice));
    }

    [Fact]
    public void The_screen_has_one_and_nobody_can_swap_it_for_another()
    {
        PropertyInfo[] held = [.. typeof(MakeADisc).GetProperties(Everything)
            .Where(each => each.PropertyType == typeof(TheGamesOnIt))];

        PropertyInfo onIt = Assert.Single(held);
        Assert.Null(onIt.SetMethod);
    }

    [Fact]
    public void What_the_window_shows_is_the_shared_list_and_not_a_copy()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        TheGamesOnIt onIt = TheOnesOn(screen);

        screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("one", 1_000));
        screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("two", 1_000));

        Assert.Equal(["one", "two"], screen.Games.Select(game => game.Name));
        Assert.Equal(screen.Games, TheList<GameFolder>(onIt, "Games"));
        Assert.Equal(screen.WhatGoesOnIt, TheList<AThingOnTheDisc>(onIt, "Tree"));
    }

    [Fact]
    public void A_part_of_an_installer_belongs_to_the_game_it_is_shown_under()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("one", 1_000));
        screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("two", 1_000, 3));

        AThingOnTheDisc installer = screen.WhatGoesOnIt[1].EveryThing()
            .Single(row => row.What == TheTreeOfWhatGoesOn.TheInstaller);
        AThingOnTheDisc part = installer.ShownUnderIt[1];
        Assert.True(part.IsOnlyToLookAt);

        screen.WhatIsSelected = part;
        Assert.Equal("two", screen.ThePickedGame);

        screen.WhatIsSelected = screen.WhatGoesOnIt[0];
        Assert.Equal("one", screen.ThePickedGame);

        // A row from another screen's list belongs to no game on this one.
        MakeADisc another = TheMainWindowWithoutAWindow.New();
        another.Adding.Add(TheMainWindowWithoutAWindow.AGame("three", 1_000));
        screen.WhatIsSelected = another.WhatGoesOnIt[0];
        Assert.Null(screen.ThePickedGame);

        screen.WhatIsSelected = null;
        Assert.Null(screen.ThePickedGame);
    }

    private static TheGamesOnIt TheOnesOn(MakeADisc screen) =>
        (TheGamesOnIt)typeof(MakeADisc).GetProperty("OnIt", Everything)!.GetValue(screen)!;

    private static IEnumerable<T> TheList<T>(TheGamesOnIt onIt, string named) =>
        (IEnumerable<T>)typeof(TheGamesOnIt).GetProperty(named, Everything)!.GetValue(onIt)!;

    private static IEnumerable<Type> TheAreas() =>
        typeof(MakeADisc).Assembly.GetTypes()
            .Where(each => each.Namespace == "DiscWright.ViewModels.Areas" && !each.Name.Contains('<', StringComparison.Ordinal));
}
