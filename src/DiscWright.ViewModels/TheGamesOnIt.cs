using System.Collections.ObjectModel;
using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// The games on the disc being made: what was found, the tree of ticks over
/// it, what will actually be written, and the row that is picked. The one
/// list every part that changes the games shares.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Adding games, taking them off, putting
/// them in order, renaming one and giving one its add-ons all change the same
/// list, and the window shows that one list. This holds it, so that each of
/// those can be its own area and still change the same games, the way
/// <see cref="TheWork"/> lets every part that runs something share one bar.
/// </para>
/// <para>
/// <strong>What it is not.</strong> It is not an area, and it decides
/// nothing. Areas never reach into one another; every area that changes the
/// games reaches into this, so it lives beside the screen rather than among
/// the areas. It does not tell the window anything either: what changed is
/// said by the part that changed it, at the point it was said before this
/// existed, so the window hears things in the same order.
/// </para>
/// <para>
/// <strong>How the lists fit together.</strong> <see cref="AsFound"/> and
/// <see cref="AddOnsAsFound"/> are what was found, before anything was turned
/// off. <see cref="Tree"/> is the ticks over them, one branch per game, and
/// never forgets a row that was turned off, because turning it back on has
/// to put the same file back. <see cref="Games"/> and <see cref="AddOns"/>
/// are what will be written, read off the tree whenever a tick changes. The
/// three game lists are always the same length and in the same order: the
/// game at one place in one is the game at that place in the others.
/// </para>
/// <para>
/// Made on 10 December 2026 out of <c>MakeADisc</c>, moved as it was with
/// nothing it does changed, so that the order of the games, renaming a game,
/// add-ons and adding and taking off can each become an area.
/// </para>
/// </remarks>
public sealed class TheGamesOnIt
{
    /// <summary>What will be written, trimmed to whatever is still ticked.</summary>
    internal ObservableCollection<GameFolder> Games { get; } = [];

    /// <summary>The games as they were found, before anything was turned off.</summary>
    internal List<GameFolder> AsFound { get; } = [];

    /// <summary>The add-ons as they were found, each saying which game it belongs to.</summary>
    internal List<AddOn> AddOnsAsFound { get; } = [];

    /// <summary>The tree of ticks over what was found, one branch per game.</summary>
    internal ObservableCollection<AThingOnTheDisc> Tree { get; } = [];

    /// <summary>The add-ons that will be written, read off the tree.</summary>
    internal List<AddOn> AddOns { get; } = [];

    /// <summary>Files added on their own, to sit loose in the extras.</summary>
    internal List<string> Loose { get; } = [];

    /// <summary>The row the tree has picked, or nothing.</summary>
    internal AThingOnTheDisc? Picked
    {
        get;
        set
        {
            field = value;
            AnotherIsPicked?.Invoke();
        }
    }

    /// <summary>Said when another row is picked, for what depends on which game it is of.</summary>
    internal event Action? AnotherIsPicked;

    /// <summary>
    /// Which game a row belongs to, as its place in the list, or minus one
    /// when it belongs to none.
    /// </summary>
    internal int GameOf(AThingOnTheDisc? row)
    {
        if (row is null)
        {
            return -1;
        }

        for (int at = 0; at < Tree.Count; at++)
        {
            // A part of an installer is under its installer's row to be
            // looked at and is not one of the branch's own rows, so it is
            // found by the row it is shown under.
            if (Tree[at].EveryRow().Contains(row)
                || (row.IsOnlyToLookAt && Tree[at].EveryRow().Any(each => each.ShownUnderIt.Contains(row))))
            {
                return at;
            }
        }

        return -1;
    }
}
