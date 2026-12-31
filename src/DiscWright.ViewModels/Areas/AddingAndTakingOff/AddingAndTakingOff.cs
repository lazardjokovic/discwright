using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Adding games to the list, and taking games and what is in them off: a
/// row's cross, the Delete key, and the link that clears out every row left
/// unticked.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> The list is what goes on the disc. A game
/// arrives with the add-ons found beside it, the same folder added again
/// offers back only what was not on already, and anything taken off goes
/// from every list the games are kept in at once, so an add-on never stays
/// behind pointing at the game that moved into its game's place.
/// </para>
/// <para>
/// <strong>What it owns.</strong> Adding a game and its add-ons, whether a
/// folder is on already and what of it is missing, putting that back, taking
/// one row off or a whole game, taking off everything left unticked, and
/// loose things that go on the disc without belonging to any game.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The games on the disc, shared with the
/// screen, which are the lists it adds to and takes from.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never names the disc or the folder
/// the discs go to: the screen does that when it is handed a game that has
/// arrived. It never works out what the ticks now mean or what changed: it
/// asks the screen, which built both before this was taken out. It never
/// moves, renames or attaches to a game.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 10 December 2026, moved as it was with
/// nothing it does changed.
/// </para>
/// </remarks>
public sealed class AddingAndTakingOff
{
    private readonly TheGamesOnIt _onIt;
    private readonly Action<GameFolder> _arrived;
    private readonly Action _takeTheTicks;
    private readonly Action _whatChanged;
    private readonly Func<IDisposable> _oneStep;
    private readonly IFileFacts? _facts;

    /// <summary>Adding and taking off, handed the games it changes and what it asks of the screen.</summary>
    /// <param name="onIt">The games on the disc, shared with the screen.</param>
    /// <param name="arrived">Names the disc and the folder from a game that has just arrived, when nothing has yet.</param>
    /// <param name="takeTheTicks">Carries the ticks into the games and says what changed. Each row is handed it, to call when its tick changes.</param>
    /// <param name="whatChanged">Says what changed, once a game has come or gone.</param>
    /// <param name="oneStep">Held while one press changes the list several times, so that one Undo takes it all back.</param>
    internal AddingAndTakingOff(
        TheGamesOnIt onIt,
        Action<GameFolder> arrived,
        Action takeTheTicks,
        Action whatChanged,
        Func<IDisposable> oneStep,
        IFileFacts? facts = null)
    {
        _oneStep = oneStep;
        _facts = facts;
        _onIt = onIt;
        _arrived = arrived;
        _takeTheTicks = takeTheTicks;
        _whatChanged = whatChanged;
    }

    /// <summary>Adds a game, and keeps the order they were added in.</summary>
    /// <param name="asAddOns">
    /// Files from the same folder to attach to it: a patch, a DLC, a mod. They
    /// land in the game's Add-ons folder and stay dead until the game is
    /// installed.
    /// </param>
    public void Add(GameFolder game, IEnumerable<LeftBehind>? asAddOns = null)
    {
        _onIt.Games.Add(game);
        _onIt.AsFound.Add(game);

        // Its updates lowest build first, which is the order they are
        // installed in and not the order their file names sort in.
        foreach (AddOn addOn in AddOn.WithUpdatesInTheirOrder(
                     [.. (asAddOns ?? []).Select(each => each.AttachedTo(_onIt.Games.Count - 1, game.Path))]))
        {
            _onIt.AddOns.Add(addOn);
            _onIt.AddOnsAsFound.Add(addOn);
        }

        // Its branch of the tree, over everything that was found.
        _onIt.Tree.Add(TheTreeOfWhatGoesOn.For(
            game,
            _onIt.AddOnsAsFound.Where(addOn => addOn.BelongsTo == _onIt.Games.Count - 1),
            _takeTheTicks));

        _arrived(game);

        _whatChanged();
    }

    /// <summary>Whether that folder is on the list already, by its path.</summary>
    /// <remarks>
    /// By path and nothing else. Two different folders can hold the same game,
    /// and somebody may well want both on one disc, an original and a
    /// re-release. The same folder twice is the thing nobody wants.
    /// </remarks>
    public bool IsOnAlready(string folder) => WhereIs(folder) >= 0;

    /// <summary>
    /// What a folder that is on the list already holds that the disc does
    /// not, or nothing when the folder is not on the list at all.
    /// </summary>
    /// <remarks>
    /// Against what was found when the folder went on, less what has been
    /// taken off since, which is what Remove changes. An unticked row is not
    /// missing: it is still on the window and one click from coming back.
    /// </remarks>
    /// <param name="fresh">The folder as it reads now.</param>
    /// <param name="left">What sat beside the game in it, as it reads now.</param>
    public TheSameFolderAgain? WhatIsMissingFrom(GameFolder fresh, IReadOnlyList<LeftBehind> left)
    {
        int at = WhereIs(fresh.Path);

        if (at < 0)
        {
            return null;
        }

        // With several versions of a game from this one folder on the list,
        // the one its installer was read as, and what any of them holds is
        // not missing.
        GameFolder[] all = [.. _onIt.AsFound.Where(game => TheSamePlace(game.Path, fresh.Path))];
        at = Math.Max(at, _onIt.AsFound.FindIndex(game => TheSamePlace(game.Path, fresh.Path) && game.Installer?.RelativePath == fresh.Installer?.RelativePath));

        GameFolder known = _onIt.AsFound[at];

        ListedFile[] files = known.Installer?.RelativePath == fresh.Installer?.RelativePath
            ? [.. fresh.Files.Where(file => !known.Holds(file.RelativePath))]
            : [];

        if (known.InstallerWasChosen && files.Length == 0 && fresh.Installer is ListedFile heaviest && !all.Any(game => game.Holds(heaviest.RelativePath)))
        {
            // The version the folder is read as was taken off: a version to
            // put back, and not files of another.
            left =
            [
                new LeftBehind(heaviest, LeftBehindKind.LooksLikeAnAddOn, Parts: [.. fresh.ThePartsOfItsInstaller]) { IsTheGameItself = true },
                .. left
            ];
        }

        LeftBehind[] beside =
        [
            .. left.Where(each =>
                !all.Any(game => game.Holds(each.File.RelativePath))
                && !IsItsOwn(known, System.IO.Path.Combine(known.Path, each.File.RelativePath))
                && !_onIt.AddOnsAsFound.Any(addOn =>
                    TheSamePlace(_onIt.AsFound[addOn.BelongsTo].Path, fresh.Path)
                    && string.Equals(
                        addOn.Path,
                        System.IO.Path.Combine(known.Path, each.File.RelativePath),
                        StringComparison.OrdinalIgnoreCase)))
        ];

        return new TheSameFolderAgain(at, known.Name, files, beside);
    }

    /// <summary>
    /// Whether a file is on the disc as the game's own manual or extra, or is
    /// inside a folder that is.
    /// </summary>
    /// <remarks>
    /// A soundtrack taken on as an extra is none of the game's files and no
    /// add-on, so adding the folder again said it was left off, and Put it
    /// back put it on a second time. Found on 29 December 2026.
    /// </remarks>
    private static bool IsItsOwn(GameFolder game, string path) =>
        game.OwnOrNone.Any(own =>
            string.Equals(own.Path, path, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(own.Path.TrimEnd('/', (char)92) + (char)92, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Puts back what a folder holds that the disc does not: the game's own
    /// files as its files, and what sat beside it the way it would have gone
    /// on the first time, an add-on as an add-on and the rest with the game.
    /// </summary>
    /// <remarks>
    /// Exactly what was missing and nothing else, so nothing goes on twice.
    /// The game's branch of the tree is built again from what it now holds,
    /// the same way a row coming off rebuilds it, which is the only way the
    /// tree and the list cannot drift apart.
    /// </remarks>
    public void PutBack(TheSameFolderAgain missing)
    {
        int at = missing.At;

        if (at < 0 || at >= _onIt.AsFound.Count)
        {
            return;
        }

        GameFolder known = _onIt.AsFound[at];

        _onIt.AsFound[at] = WhatWasLeftBehind.Taking(
            known with { Files = [.. known.Files, .. missing.Files] },
            missing.Left.Where(each => each.Kind == LeftBehindKind.LooksLikeSomethingToKeep));

        // On the disc again, so not left off any more: its row arrives ticked.
        _onIt.AsFound[at] = _onIt.AsFound[at] with { LeftOff = [] };

        foreach (LeftBehind each in missing.Left.Where(each => each.Kind == LeftBehindKind.LooksLikeAnAddOn && !each.IsTheGameItself))
        {
            // Under the name its installer gives it, unless an add-on of
            // this game has that name already, when both are called by
            // their files, which tell the two apart. See AnAddOnsName.
            IReadOnlyList<AddOn> withIt = AnAddOnsName.WithOneMore(_onIt.AddOnsAsFound, each.AttachedTo(at, known.Path), _facts);

            Replace(_onIt.AddOnsAsFound, withIt);
        }

        // Remembering what the old rows held, so putting two patches back
        // does not re-tick a row somebody had left off or shut what they
        // had open. What is put back is new, and arrives ticked.
        _onIt.Tree[at] = TheTreeOfWhatGoesOn.For(
            _onIt.AsFound[at],
            _onIt.AddOnsAsFound.Where(addOn => addOn.BelongsTo == at),
            _takeTheTicks).Remembering(_onIt.Tree[at]);

        PutTheVersionsBack(at, [.. missing.Left.Where(each => each.IsTheGameItself)]);

        _takeTheTicks();
    }

    /// <summary>
    /// Other versions of the game out of its own folder, each a game of its
    /// own after everything else, under one button with it.
    /// </summary>
    private void PutTheVersionsBack(int at, LeftBehind[] versions)
    {
        if (versions.Length == 0)
        {
            return;
        }

        using IDisposable one = _oneStep();
        GameFolder known = _onIt.AsFound[at];
        IReadOnlyList<(GameFolder Game, IReadOnlyList<LeftBehind> AddOns)> apart =
            AVersionOfItsOwn.Apart(known with { Name = known.MatchName }, [.. versions.Select(each => each with { AsAVersion = true })], _facts);
        string under = known.Under ?? apart[0].Game.Under!;

        // The one that is on keeps the name it has, which may have been typed.
        _onIt.AsFound[at] = apart[0].Game with { Name = known.Name, Under = under };

        foreach ((GameFolder game, _) in apart.Skip(1))
        {
            Add(game with { Under = under });
        }
    }

    private int WhereIs(string folder) => _onIt.AsFound.FindIndex(game => TheSamePlace(game.Path, folder));

    /// <summary>
    /// Whether two paths name one folder, however they were typed: a trailing
    /// separator and the case of the letters are not a different folder.
    /// </summary>
    private static bool TheSamePlace(string one, string other) =>
        string.Equals(
            one.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar),
            other.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Takes one thing off the list: the one that is picked, and nothing else.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A tick and this button mean different things. Unticked is <em>not on
    /// this disc</em>, still listed, and one click from coming back. Removed
    /// is <em>gone</em>, and comes back by adding the folder again or by Undo.
    /// </para>
    /// <para>
    /// <strong>Nothing picked takes nothing off.</strong> This used to clear
    /// out everything unticked in that case, which made one button two
    /// buttons: which of the two somebody got depended on whether a row
    /// happened to be selected, and the window never said as much. That
    /// gesture is worth keeping and is <see cref="TakeOffWhatIsLeftOff"/>,
    /// which has a button of its own that says what it will take.
    /// </para>
    /// <para>
    /// The first version of this took the whole game whatever was selected,
    /// so clicking a file and pressing Remove emptied the window.
    /// </para>
    /// </remarks>
    public void TakeOff(AThingOnTheDisc? selected)
    {
        if (selected is not null)
        {
            TakeOffJustThis(selected);
            _takeTheTicks();
        }
    }

    /// <summary>
    /// Takes off everything that has been turned off, and nothing that has not.
    /// </summary>
    /// <remarks>
    /// The tidying-up gesture after deciding what is not going on the disc.
    /// Its own thing rather than what Remove falls back to, so that it can be
    /// offered only when there is something for it to do and can say how much
    /// that is before it is pressed.
    /// </remarks>
    public void TakeOffWhatIsLeftOff()
    {
        using IDisposable one = _oneStep();

        // Settled before anything comes off, and by position rather than by
        // row, for the two reasons written down where it is worked out.
        IReadOnlyList<int> wholly = _onIt.Tree.WhichGamesAreWhollyOff();

        // Gathered as a position and a path rather than as a row, for the
        // same reason the games above are gathered as positions.
        //
        // Taking a row off rebuilds the branch it was in, so every row
        // gathered before the first one went belongs to a branch the tree no
        // longer holds, and TakeOffJustThis cannot find a branch that is not
        // there any more: it returns, quietly, having done nothing. So two
        // rows turned off came off one at a time, and the button that says
        // "Remove the 2 things left off" took one of them off and left the
        // other sitting there with its tick still clear.
        //
        // A position and a path survive the rebuild, because that is what the
        // rebuild is built from.
        List<(int At, string Path, bool AnAddOn)> going = [];

        for (int at = 0; at < _onIt.Tree.Count; at++)
        {
            foreach (AThingOnTheDisc thing in _onIt.Tree[at].EveryThing())
            {
                if (thing.IsOn == false)
                {
                    going.Add((at, thing.ItsPath, thing.What == TheTreeOfWhatGoesOn.AnAddOn));
                }
            }
        }

        foreach ((int at, string path, bool anAddOn) in going)
        {
            TakeTheRowOff(at, path, anAddOn);
        }

        // A game with every row unticked is itself unticked, and goes.
        // Highest first, so taking one off does not move the next.
        foreach (int at in wholly.OrderByDescending(each => each))
        {
            if (at < _onIt.Games.Count)
            {
                Remove(_onIt.Games[at]);
            }
        }

        _takeTheTicks();
    }

    private void TakeOffJustThis(AThingOnTheDisc thing)
    {
        int at = _onIt.Tree.IndexOf(thing.TheGameItIsIn);

        // A part of an installer is not taken off by itself, whoever asks:
        // the installer without one of its parts installs nothing.
        if (at < 0 || at >= _onIt.Games.Count || thing.IsOnlyToLookAt)
        {
            return;
        }

        if (thing.IsAWholeGame)
        {
            Remove(_onIt.Games[at]);
            return;
        }

        // A file's cross takes the file, a folder's cross takes everything
        // under it, and a file is a folder of one here: EveryThing on a
        // row with nothing under it yields the row itself.
        //
        // It used to hand the folder's own path to TakeTheRowOff, which
        // removes a file by its exact path, and no file carries a folder's
        // path, so the cross on Add-ons did nothing at all, silently
        // (watching the owner, 2026-11-09).
        //
        // Gathered as paths before the first removal, because taking a row
        // off rebuilds the branch and rows gathered from it die with it,
        // which is the "Remove the 2 things left off" lesson.
        (string Path, bool AnAddOn)[] going =
        [
            .. thing.EveryThing().Select(each =>
                (each.ItsPath, each.What == TheTreeOfWhatGoesOn.AnAddOn))
        ];

        foreach ((string path, bool anAddOn) in going)
        {
            TakeTheRowOff(at, path, anAddOn);
        }

        // A game with nothing left in it is not on the disc, so it does
        // not stay on the list as a name with no files and no size.
        if (_onIt.AsFound[at].Files.Count == 0 && !_onIt.AddOnsAsFound.Any(addOn => addOn.BelongsTo == at))
        {
            Remove(_onIt.Games[at]);
        }
    }

    /// <summary>
    /// Takes one row off the game at that position, by the path the row has
    /// inside it.
    /// </summary>
    /// <remarks>
    /// By position and path rather than by row, so that it can be called
    /// again after the branch has been rebuilt. A row is an object in a tree
    /// that is thrown away and built again every time anything comes off it;
    /// a position and a path are what it is built from.
    /// </remarks>
    /// <remarks>
    /// The bound below cannot be reached from either caller today: the tree
    /// and the list of games are the same length, and the whole games that go
    /// are taken off after the rows and highest first. It stays because a
    /// position is the only thing holding those two lists together, and a
    /// mutation pass will go on reporting its second half as a fault nothing
    /// objects to, which is the honest answer rather than a missing test.
    /// </remarks>
    private void TakeTheRowOff(int at, string path, bool anAddOn)
    {
        if (at < 0 || at >= _onIt.Games.Count)
        {
            return;
        }

        if (anAddOn)
        {
            _onIt.AddOnsAsFound.RemoveAll(addOn =>
                addOn.BelongsTo == at && string.Equals(addOn.Path, path, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            _onIt.AsFound[at] = _onIt.AsFound[at].Without(path);
        }

        // Built again from what is left, which is the only way the tree and
        // the list cannot drift apart, and remembering what the rows it
        // replaces held: which were open, and which were turned off.
        _onIt.Tree[at] = TheTreeOfWhatGoesOn.For(
            _onIt.AsFound[at],
            _onIt.AddOnsAsFound.Where(addOn => addOn.BelongsTo == at),
            _takeTheTicks).Remembering(_onIt.Tree[at]);
    }

    /// <summary>Takes a game back off the list, and its add-ons with it.</summary>
    /// <remarks>
    /// An add-on remembers which game it belongs to by where that game sits in
    /// the list, so taking one out moves every game after it. Without this, a
    /// patch for the game that was removed would quietly become a patch for
    /// the next one along.
    /// </remarks>
    public void Remove(GameFolder game)
    {
        int which = _onIt.Games.IndexOf(game);

        if (which < 0)
        {
            return;
        }

        _onIt.Games.RemoveAt(which);
        _onIt.AsFound.RemoveAt(which);
        _onIt.Tree.RemoveAt(which);
        // Both lists renumbered the same way, by the same sum, which is now
        // one thing that can be asked rather than the same loop written twice.
        Replace(_onIt.AddOnsAsFound, AddOn.AfterTheGameAt(_onIt.AddOnsAsFound, which));
        Replace(_onIt.AddOns, AddOn.AfterTheGameAt(_onIt.AddOns, which));

        _whatChanged();
    }

    /// <summary>
    /// Adds what a drop names, through the same road the Add a game button
    /// takes, and then leaves ticked only the files that were dropped where
    /// only those were meant.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Only a folder that went on as one game of files is narrowed. A GOG
    /// download is its installer, and a disc with that unticked is an entry
    /// that installs nothing; a folder taken apart into several games is not
    /// one row to narrow. Both go on as they always have.
    /// </para>
    /// <para>
    /// A folder on the list already keeps its ticks, and the dropped files
    /// are ticked on top: dropping a second note out of the same folder
    /// means that note as well, not that note instead. It is not handed to
    /// the adding road at all, which would only stop to say the folder is on
    /// already and there is nothing to add, when there is: the note. Seen on
    /// the VM with a real drag, 12 December 2026.
    /// </para>
    /// </remarks>
    /// <param name="drop">What was dropped, as <see cref="WhatWasDropped.Read"/> reads it.</param>
    /// <param name="add">The window's way of adding folders, with its questions.</param>
    public void TakeTheDrop(IReadOnlyList<ADroppedFolder> drop, Action<IReadOnlyList<string>> add)
    {
        using IDisposable one = _oneStep();
        HashSet<string> onBefore = new(
            drop.Where(each => IsOnAlready(each.Folder)).Select(each => each.Folder),
            StringComparer.OrdinalIgnoreCase);

        string[] toAdd =
        [
            .. drop.Where(each => each.OnlyThese is null || !onBefore.Contains(each.Folder)).Select(each => each.Folder)
        ];

        if (toAdd.Length > 0)
        {
            add(toAdd);
        }

        foreach (ADroppedFolder each in drop)
        {
            if (each.OnlyThese is not null)
            {
                TickOnly(each.Folder, each.OnlyThese, andNothingElse: !onBefore.Contains(each.Folder));
            }
        }
    }

    private void TickOnly(string folder, IReadOnlyList<string> names, bool andNothingElse)
    {
        int at = WhereIs(folder);

        if (at < 0 || _onIt.AsFound[at].Kind == GameKind.GogInstaller)
        {
            return;
        }

        AThingOnTheDisc game = _onIt.Tree[at];
        AThingOnTheDisc[] dropped =
        [
            .. game.EveryThing().Where(thing => !thing.HasThingsInside
                && names.Contains(thing.ItsPath, StringComparer.OrdinalIgnoreCase))
        ];

        // Nothing of what was dropped is in there to tick, so unticking the
        // rest would leave a game with nothing on it at all.
        if (dropped.Length == 0)
        {
            return;
        }

        if (andNothingElse)
        {
            game.IsOn = false;
        }

        foreach (AThingOnTheDisc thing in dropped)
        {
            thing.IsOn = true;
        }
    }

    /// <summary>
    /// Things that go on the disc without belonging to any game.
    /// </summary>
    /// <remarks>
    /// A README sitting loose in the folder somebody pointed at belongs to the
    /// disc rather than to one of the games inside it, and would otherwise be
    /// left behind when that folder is taken apart.
    /// </remarks>
    public void AlsoOnTheDisc(IEnumerable<string> paths)
    {
        _onIt.Loose.AddRange(paths);
        _whatChanged();
    }

    /// <summary>Puts a worked out list back into the one the window holds.</summary>
    /// <remarks>
    /// The list itself is kept rather than swapped, because the screen and
    /// the other areas hold it by reference through the games on it, and a
    /// new one would leave them looking at the old.
    /// </remarks>
    private static void Replace<T>(List<T> what, IReadOnlyList<T> with)
    {
        what.Clear();
        what.AddRange(with);
    }
}
