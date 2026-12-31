using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// The order of the games: moving one up or down, dragging one or an add-on
/// to where another is, and sorting them all. The arrows and the list of ways
/// to sort beside the list of games.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> The menu lists the games in the order
/// they are in here, and under each its add-ons in theirs. The list is the
/// order: what moves here moves in the menu, in the project file and across
/// the discs of a set. Before this, the only way to change it was to take
/// every game off and add them again in the order wanted (discwright#98).
/// </para>
/// <para>
/// <strong>What it owns.</strong> Whether the picked row can go up or down,
/// whether there is any order to change or anything to sort, the ways to
/// sort and which way the headings point, what a drag carries and where it may be let go, whether the games
/// are in an order somebody made by hand, the question asked before a sort
/// would lose that order, and putting every list kept by a game's place into
/// a new order together.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The games on the disc, shared with the
/// screen, whose lists it puts in order and whose picked row it reads. The
/// work, to move nothing while something is running.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never adds, takes off or renames
/// a game, and never builds a game's branch of the tree itself: the screen
/// builds it again when an add-on has moved, picks the row it is handed, and
/// says what changed once the games are in their new order. The screen also
/// says when the order may have become changeable, asking this at the points
/// it always did, and says when there is no longer an order to be anybody's.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 10 December 2026, moved as it was with
/// nothing it does changed.
/// </para>
/// </remarks>
public sealed class TheOrder : INotifyPropertyChanged
{
    private readonly TheGamesOnIt _onIt;
    private readonly TheWork _work;
    private readonly Action<int> _buildTheBranchAgain;
    private readonly Action<AThingOnTheDisc?> _pick;
    private readonly Action _theyMoved;

    /// <summary>The order, handed the games it puts in order and what it asks of the screen.</summary>
    /// <param name="onIt">The games on the disc, shared with the screen.</param>
    /// <param name="work">Whether something is running.</param>
    /// <param name="buildTheBranchAgain">Builds a game's branch of the tree again from what it now holds, by the game's place.</param>
    /// <param name="pick">Picks a row, as the tree picking it would.</param>
    /// <param name="theyMoved">Says what changed, once the games are in their new order.</param>
    internal TheOrder(
        TheGamesOnIt onIt,
        TheWork work,
        Action<int> buildTheBranchAgain,
        Action<AThingOnTheDisc?> pick,
        Action theyMoved)
    {
        _onIt = onIt;
        _work = work;
        _buildTheBranchAgain = buildTheBranchAgain;
        _pick = pick;
        _theyMoved = theyMoved;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// The order names are sorted in: no capitals, and a number read as a
    /// number, so "Gothic 2" comes before "Gothic 10". The same on every
    /// machine, whatever language it is set to.
    /// </summary>
    private static readonly StringComparer ByName = StringComparer.Create(
        System.Globalization.CultureInfo.InvariantCulture,
        System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.NumericOrdering);

    /// <summary>Whether the picked row's game can go one place up.</summary>
    public bool CanMoveTheGameUp => !_work.IsWorking && _onIt.GameOf(_onIt.Picked) > 0;

    /// <summary>Whether the picked row's game can go one place down.</summary>
    public bool CanMoveTheGameDown =>
        !_work.IsWorking && _onIt.GameOf(_onIt.Picked) is int at && at >= 0 && at < _onIt.Tree.Count - 1;

    /// <summary>
    /// Where the picked row is among the things it can change places with,
    /// and how many of those there are: an add-on among its game's add-ons,
    /// and anything else as its game among the games.
    /// </summary>
    private (int At, int Of) WhereThePickedIs()
    {
        int game = _onIt.GameOf(_onIt.Picked);

        // A file, a part or a folder inside a game is in no order, and the
        // arrows are grey for it: they moved its whole game, and on the
        // recording of 21 November 2026 that read as nothing happening and
        // the list jumping to the top.
        if (game < 0 || !HasAnOrder(_onIt.Picked))
        {
            return (-1, 0);
        }

        if (_onIt.Picked!.What != TheTreeOfWhatGoesOn.AnAddOn)
        {
            return (game, _onIt.Tree.Count);
        }

        List<AThingOnTheDisc> its = TheAddOnRowsOf(game);

        return (its.FindIndex(each => ReferenceEquals(each, _onIt.Picked)), its.Count);
    }

    private List<AThingOnTheDisc> TheAddOnRowsOf(int game) =>
        [.. _onIt.Tree[game].EveryThing().Where(each => each.What == TheTreeOfWhatGoesOn.AnAddOn)];

    /// <summary>Whether what is picked can go one place up.</summary>
    public bool CanMoveThePickedUp => !_work.IsWorking && WhereThePickedIs().At > 0;

    /// <summary>Whether what is picked can go one place down.</summary>
    public bool CanMoveThePickedDown =>
        !_work.IsWorking && WhereThePickedIs() is var (at, of) && at >= 0 && at < of - 1;

    /// <summary>
    /// Whether anything on the window has an order that could be another
    /// order: two games, or a game with two add-ons. The two arrows beside
    /// the list of ways to sort show only then, so a disc of one game with
    /// nothing under it has no dead buttons in its corner.
    /// </summary>
    public bool ThereIsAnOrderToChange =>
        _onIt.Tree.Count > 1 || Enumerable.Range(0, _onIt.Tree.Count).Any(game => TheAddOnRowsOf(game).Count > 1);

    /// <summary>
    /// Moves what is picked one place up or down: an add-on among its own
    /// game's add-ons, and anything else as its whole game among the games.
    /// </summary>
    /// <remarks>
    /// The two arrows and Alt with an arrow moved only games. An add-on
    /// could be dragged since the day before, and dragging needs a mouse and
    /// has to be guessed at, so the visible way and the keyboard's way move
    /// whatever dragging moves.
    /// </remarks>
    /// <param name="by">Minus one for up, one for down.</param>
    /// <returns>The moved row, for the window to keep picked, or nothing when nothing moved.</returns>
    public AThingOnTheDisc? MoveThePicked(int by)
    {
        if (!HasAnOrder(_onIt.Picked))
        {
            return null;
        }

        if (_onIt.Picked is not { What: TheTreeOfWhatGoesOn.AnAddOn } picked)
        {
            return MoveTheGame(by);
        }

        (int from, int of) = WhereThePickedIs();
        int to = from + Math.Sign(by);

        if (_work.IsWorking || by == 0 || from < 0 || to < 0 || to >= of)
        {
            return null;
        }

        return MoveTheAddOnTo(picked, TheAddOnRowsOf(_onIt.GameOf(picked))[to], after: by > 0);
    }

    /// <summary>
    /// Whether there is anything to sort: two games or more, and nothing
    /// running. The list of ways shows only then.
    /// </summary>
    public bool CanSortTheGames => !_work.IsWorking && _onIt.Tree.Count > 1;

    /// <summary>Every way to put the games in order, for the list.</summary>
    public IReadOnlyList<AWayToSort> TheWaysToSort { get; } = AWayToSort.All;

    // Whether somebody put the games in an order of their own, by moving
    // one, since the last time they were sorted. A sort would replace it.
    private bool _theOrderIsSomebodysOwn;

    /// <summary>
    /// What to ask before sorting, when the games are in an order somebody
    /// arranged by hand and sorting would change it, or nothing.
    /// </summary>
    /// <remarks>
    /// The owner, on the recording of 2026-11-20: a sort overrides the order
    /// arranged by dragging, so there should be a warning first. Only when
    /// there is such an order to lose, and only when this sort would change
    /// it: asking every time teaches people to press Enter. The likely
    /// answer is to sort, because that is what was just chosen.
    /// </remarks>
    public AQuestion? WhatSortingWouldLose(HowToSort how) =>
        !_work.IsWorking && _theOrderIsSomebodysOwn && !InOrder(TheGamesInOrder(how))
            ? new AQuestion(
                "Sort the games, and lose the order you put them in?",
                "You moved games into an order of your own. Sorting replaces it. Undo, above the list, "
                    + "puts it back.",
                "Sort them",
                "Keep my order")
            {
                IfClosed = AnAnswer.TheOtherWay,
                ThrowsSomethingAway = AnAnswer.TheLikelyOne,
            }
            : null;

    /// <summary>
    /// Moves one game to where another is: before it, or after. For a game
    /// dragged in the list and let go over another.
    /// </summary>
    /// <param name="moved">Any row of the game that is moved.</param>
    /// <param name="onto">Any row of the game it was let go over.</param>
    /// <param name="after">Whether it goes after that game rather than before it.</param>
    /// <returns>The moved game's row, for the window to keep picked, or nothing when nothing moved.</returns>
    public AThingOnTheDisc? MoveTheGameTo(AThingOnTheDisc? moved, AThingOnTheDisc? onto, bool after)
    {
        int from = _onIt.GameOf(moved);

        if (_work.IsWorking || TheOrderWith(from, _onIt.GameOf(onto), after) is not int[] order)
        {
            return null;
        }

        AThingOnTheDisc game = _onIt.Tree[from];
        _theOrderIsSomebodysOwn = true;

        return PutInOrder(order, game);
    }

    /// <summary>
    /// The games' order with one of them moved to where another is, or
    /// nothing when that is the order they are already in.
    /// </summary>
    private int[]? TheOrderWith(int from, int target, bool after)
    {
        if (from < 0 || target < 0)
        {
            return null;
        }

        List<int> order = [.. Enumerable.Range(0, _onIt.Tree.Count)];
        order.RemoveAt(from);

        // Where the game it was let go over is, now that the moved one is out.
        int at = order.IndexOf(target);
        order.Insert(target == from ? Math.Min(from, order.Count) : (after ? at + 1 : at), from);

        return InOrder([.. order]) ? null : [.. order];
    }

    /// <summary>
    /// Lets what is carried go over a row: it takes that row's place. Going
    /// down the list it lands after the one it was let go over, going up it
    /// lands before it, so either way it ends where that one was.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It went by halves: before the thing when over its upper half, after
    /// it over its lower. For a game that was the half of the whole game,
    /// files and all, so the owner, on a recording of 21 November 2026,
    /// carried the first game onto the second game's name and was refused:
    /// the name is in the upper half, which means before it, which is where
    /// the first game already was. To put it below he had to aim at the
    /// files further down. "It should be possible, the arrow is really hard
    /// to set up." Carried upward onto the same name, it worked.
    /// </para>
    /// <para>
    /// With no halves there is nowhere over another game, or over another of
    /// a game's add-ons, where letting go does nothing, so wherever the
    /// pointer says yes it means it and it says yes over the whole of them.
    /// </para>
    /// </remarks>
    /// <returns>The moved row, for the window to keep picked, or nothing when nothing moved.</returns>
    public AThingOnTheDisc? LetGoOver(AThingOnTheDisc? carried, AThingOnTheDisc? over)
    {
        if (!MayBeLetGoOver(carried, over))
        {
            return null;
        }

        if (carried!.What != TheTreeOfWhatGoesOn.AnAddOn)
        {
            return MoveTheGameTo(carried, over, after: _onIt.GameOf(carried) < _onIt.GameOf(over));
        }

        List<AThingOnTheDisc> its = TheAddOnRowsOf(_onIt.GameOf(carried));

        return MoveTheAddOnTo(
            carried,
            over,
            after: its.FindIndex(each => ReferenceEquals(each, carried)) < its.FindIndex(each => ReferenceEquals(each, over)));
    }

    /// <summary>
    /// Whether a row is one of the two things that have an order: a game,
    /// by its own row, or an add-on. The menu lists games and, under each,
    /// its add-ons. Nothing else on the list is in any order that reaches
    /// the disc.
    /// </summary>
    public static bool HasAnOrder(AThingOnTheDisc? row) =>
        row is not null && (row.IsAWholeGame || row.What == TheTreeOfWhatGoesOn.AnAddOn);

    /// <summary>
    /// What a drag that starts on a row carries: the row itself when it is a
    /// game's own row or an add-on, and nothing from anywhere else.
    /// </summary>
    /// <remarks>
    /// A drag from any row inside a game used to carry the whole game. On
    /// the recording of 21 November 2026 the owner took hold of an
    /// installer's part and of an extra, meaning to move those, and what he
    /// was carrying without knowing it was the game: no-entry over every row
    /// near it, and no way to tell why. "Should a person even be able to
    /// move this up and down? There is no reason." There is none: a file
    /// inside a game is in no order that reaches the disc. So it does not
    /// start a drag, and the game is moved by its own row.
    /// </remarks>
    public static AThingOnTheDisc? WhatADragCarries(AThingOnTheDisc? row) => HasAnOrder(row) ? row : null;

    /// <summary>
    /// Whether what is carried would move if it were let go over a row. The
    /// window asks while the drag is in the air, and wears no-entry where
    /// the answer is no.
    /// </summary>
    /// <remarks>
    /// An add-on moves among its own game's add-ons and nowhere else: not
    /// above its game, not into another game, not onto the folder it is in.
    /// A game moves to where another game is, so over its own rows, which
    /// is the whole list when it is the only game, there is nowhere to go.
    /// The owner, 20 November 2026, dragging in a list of one game: nothing
    /// happened and nothing said why.
    /// </remarks>
    public bool MayBeLetGoOver(AThingOnTheDisc? carried, AThingOnTheDisc? over)
    {
        // Only what has an order is carried at all. The window never starts
        // a drag from anything else, and this does not lean on that.
        if (_work.IsWorking || !HasAnOrder(carried) || over is null || _onIt.GameOf(carried) < 0 || _onIt.GameOf(over) < 0)
        {
            return false;
        }

        return carried!.What == TheTreeOfWhatGoesOn.AnAddOn
            ? over.What == TheTreeOfWhatGoesOn.AnAddOn
              && !ReferenceEquals(carried, over)
              && _onIt.GameOf(carried) == _onIt.GameOf(over)
            : _onIt.GameOf(carried) != _onIt.GameOf(over);
    }

    /// <summary>
    /// Moves one add-on to where another of the same game is: before it, or
    /// after. The menu lists a game's add-ons in the order they are in here.
    /// </summary>
    /// <returns>The moved add-on's row, for the window to keep picked, or nothing when nothing moved.</returns>
    public AThingOnTheDisc? MoveTheAddOnTo(AThingOnTheDisc? moved, AThingOnTheDisc? onto, bool after)
    {
        if (!MayBeLetGoOver(moved, onto) || moved!.What != TheTreeOfWhatGoesOn.AnAddOn)
        {
            return null;
        }

        int at = _onIt.GameOf(moved);
        string path = moved.ItsPath;

        if (AddOn.WithOneMoved(_onIt.AddOnsAsFound, at, path, onto!.ItsPath, after) is not IReadOnlyList<AddOn> now)
        {
            return null;
        }

        Replace(_onIt.AddOnsAsFound, now);

        // The branch again, remembering its ticks and what was open, and the
        // ticks carried into what goes on the disc in the new order.
        _buildTheBranchAgain(at);

        AThingOnTheDisc? row = _onIt.Tree[at].EveryThing().FirstOrDefault(each =>
            each.What == TheTreeOfWhatGoesOn.AnAddOn && TheSameFile(each.ItsPath, path));

        if (row is not null)
        {
            _pick(row);
        }

        return row;
    }

    /// <summary>
    /// Moves the game the picked row belongs to one place up or down, with
    /// everything that is its own. Returns its row, for the window to keep
    /// picked, or nothing when it could not move.
    /// </summary>
    /// <param name="by">Minus one for up, one for down.</param>
    public AThingOnTheDisc? MoveTheGame(int by)
    {
        int from = _onIt.GameOf(_onIt.Picked);
        int to = from + Math.Sign(by);

        if (_work.IsWorking || by == 0 || from < 0 || to < 0 || to >= _onIt.Tree.Count)
        {
            return null;
        }

        int[] order = [.. Enumerable.Range(0, _onIt.Tree.Count)];
        (order[from], order[to]) = (order[to], order[from]);

        _theOrderIsSomebodysOwn = true;

        return PutInOrder(order, _onIt.Tree[from]);
    }

    /// <summary>
    /// Puts the games in order, by name unless another way is asked for.
    /// Two that come out level stay as they were. Returns the picked row's
    /// game, for the window to keep picked, or nothing when they were in
    /// that order already.
    /// </summary>
    public AThingOnTheDisc? SortTheGames(HowToSort how = HowToSort.ByNameAToZ)
    {
        int[] order = TheGamesInOrder(how);

        if (_work.IsWorking)
        {
            return null;
        }

        // Kept when they are in that order already too: pressed, a heading
        // shows its arrow, and pressed again it turns them round.
        _sorted = how;

        if (InOrder(order))
        {
            TellHowItCanChange();
            return null;
        }

        int picked = _onIt.GameOf(_onIt.Picked);

        // Sorted, they are in nobody's own order any more.
        _theOrderIsSomebodysOwn = false;

        return PutInOrder(order, picked >= 0 ? _onIt.Tree[picked] : null) ?? (_onIt.Tree.Count > 0 ? _onIt.Tree[0] : null);
    }

    /// <summary>
    /// The old place of each game, in the order asked for. By size is by
    /// what the list shows beside the game, add-ons and all, which is what
    /// somebody is looking at when they ask.
    /// </summary>
    private int[] TheGamesInOrder(HowToSort how)
    {
        IEnumerable<int> places = Enumerable.Range(0, _onIt.Tree.Count);

        return
        [
            .. how switch
            {
                HowToSort.ByNameZToA => places.OrderByDescending(at => _onIt.Tree[at].Name, ByName),
                HowToSort.BiggestFirst => places.OrderByDescending(at => _onIt.Tree[at].Bytes),
                HowToSort.SmallestFirst => places.OrderBy(at => _onIt.Tree[at].Bytes),
                _ => places.OrderBy(at => _onIt.Tree[at].Name, ByName),
            }
        ];
    }

    // The way they were last put in order, whichever way it was asked for.
    private HowToSort? _sorted;

    /// <summary>
    /// The way the headings point: how the games were last sorted, while they
    /// still are. One added since, or moved, and they point no way.
    /// </summary>
    private HowToSort? AsTheyAreSorted() =>
        _sorted is HowToSort how && _onIt.Tree.Count > 1 && InOrder(TheGamesInOrder(how)) ? how : null;

    /// <summary>What the heading over the names says, with an arrow while they are sorted by it.</summary>
    public string TheNamesHeading => "Name" + Arrow(HowToSort.ByNameAToZ, HowToSort.ByNameZToA);

    /// <summary>The same over the sizes.</summary>
    public string TheSizesHeading => "Size" + Arrow(HowToSort.SmallestFirst, HowToSort.BiggestFirst);

    private string Arrow(HowToSort up, HowToSort down) =>
        AsTheyAreSorted() is not HowToSort now ? "" : now == up ? " \u25B2" : now == down ? " \u25BC" : "";

    /// <summary>
    /// How pressing the heading over the names sorts: A first, and the other
    /// way round when that is how they are.
    /// </summary>
    public HowToSort WhatPressingTheNamesDoes() =>
        AsTheyAreSorted() == HowToSort.ByNameAToZ ? HowToSort.ByNameZToA : HowToSort.ByNameAToZ;

    /// <summary>
    /// The same over the sizes: the biggest first, which is what somebody
    /// looking for room wants to see.
    /// </summary>
    public HowToSort WhatPressingTheSizesDoes() =>
        AsTheyAreSorted() == HowToSort.BiggestFirst ? HowToSort.SmallestFirst : HowToSort.BiggestFirst;

    private static bool InOrder(int[] order) => order.Select((old, now) => old == now).All(same => same);

    /// <summary>
    /// Every list that is kept by a game's place, put in one new order
    /// together, and the add-ons told where their games went.
    /// </summary>
    /// <param name="order">For each new place, the old place of the game that goes there.</param>
    /// <param name="picked">The row to leave picked.</param>
    private AThingOnTheDisc? PutInOrder(int[] order, AThingOnTheDisc? picked)
    {
        GameFolder[] games = [.. order.Select(old => _onIt.Games[old])];
        GameFolder[] asFound = [.. order.Select(old => _onIt.AsFound[old])];
        AThingOnTheDisc[] tree = [.. order.Select(old => _onIt.Tree[old])];

        int[] whereEachWent = new int[order.Length];

        for (int now = 0; now < order.Length; now++)
        {
            whereEachWent[order[now]] = now;
        }

        for (int at = 0; at < order.Length; at++)
        {
            _onIt.Games[at] = games[at];
            _onIt.AsFound[at] = asFound[at];

            // Only the rows that moved, so a list of forty redraws two.
            if (!ReferenceEquals(_onIt.Tree[at], tree[at]))
            {
                _onIt.Tree[at] = tree[at];
            }
        }

        Replace(_onIt.AddOnsAsFound, AddOn.AfterTheGamesMoved(_onIt.AddOnsAsFound, whereEachWent));
        Replace(_onIt.AddOns, AddOn.AfterTheGamesMoved(_onIt.AddOns, whereEachWent));

        // The tree lets go of a row that is replaced, so it is picked again
        // here and the window picks it again on its side.
        _onIt.Picked = picked;

        _theyMoved();

        return picked;
    }

    /// <summary>Says again whether the order can change, and how.</summary>
    internal void TellHowItCanChange()
    {
        Tell(nameof(CanMoveTheGameUp));
        Tell(nameof(CanMoveTheGameDown));
        Tell(nameof(CanMoveThePickedUp));
        Tell(nameof(CanMoveThePickedDown));
        Tell(nameof(ThereIsAnOrderToChange));
        Tell(nameof(CanSortTheGames));
        Tell(nameof(TheNamesHeading));
        Tell(nameof(TheSizesHeading));
    }

    /// <summary>
    /// Forgets that the games were put in an order of somebody's own, when
    /// fewer than two are left and there is no order to be anybody's.
    /// </summary>
    internal void TheOrderIsNobodysOwn() => _theOrderIsSomebodysOwn = false;

    /// <summary>
    /// Whose order it is, for Undo to give back with the order itself: a sort
    /// taken back leaves the order somebody made, and the next sort asks
    /// about it again.
    /// </summary>
    internal AsItStood Keep()
    {
        bool somebodysOwn = _theOrderIsSomebodysOwn;

        return new AsItStood([], () => _theOrderIsSomebodysOwn = somebodysOwn);
    }

    /// <summary>
    /// A list kept, rather than swapped, with what it now holds, because the
    /// screen and every area handed the games read it by reference.
    /// </summary>
    private static void Replace<T>(List<T> what, IReadOnlyList<T> with)
    {
        what.Clear();
        what.AddRange(with);
    }

    private static bool TheSameFile(string one, string other) =>
        string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
