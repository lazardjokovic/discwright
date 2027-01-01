using System.Collections.ObjectModel;
using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// What a project opened again named that did not come back: the games not
/// found, each a red row under the list with Find it... and Leave it off, and
/// the amber line about anything else.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Asked for in discwright#98, about files
/// "more prone to being moved around": being told, after loading a project,
/// that something it lists is missing. Then xniwo, 12 December 2026: keep a
/// game that has moved on the window, in red, with a way to say where it is
/// now, and do not build until that is settled. The owner chose a panel under
/// the list and refusing the build, the same day.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The games not found, finding one again or
/// leaving it off, the refusal to build while any are left, the line about
/// the rest of what did not come back, and, since 14 December 2026, the
/// manuals, extras and add-ons that have gone, kept for the save until
/// somebody leaves them off.
/// </para>
/// <para>
/// <strong>What it reads.</strong> What opening the project found, handed to
/// it by the screen as it opens one; the games on the disc, which a game
/// found again joins; and the reader and the disk, to read it there.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never opens a project, and never
/// builds or saves: the save asks it which games to write back, and the
/// build asks it whether any are left. A game found again goes back in the
/// place it had on the list, and the screen says what that changed.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 13 December 2026, moved first with
/// nothing it did changed, then given the games not found.
/// </para>
/// </remarks>
public sealed class WhatOpeningFound : INotifyPropertyChanged
{
    private readonly TheGamesOnIt _onIt;
    private readonly TheWork _work;
    private readonly GameFolderReader? _reader;
    private readonly IFileSystem _disk;
    private readonly Func<string, long> _howBigIs;
    private readonly Action _takeTheTicks;
    private readonly Action<GameFolder> _arrived;
    private readonly Action<string> _said;
    private readonly Action _whatChanged;
    private readonly Func<IDisposable> _oneStep;

    /// <summary>What did not come back, for the line about it.</summary>
    private Reopened? _back;

    /// <summary>What belonged to a game found again and was not beside it.</summary>
    private readonly List<string> _stillGone = [];

    /// <summary>What has gone and is kept for the save, of games on the list.</summary>
    private readonly List<KeptThoughGone> _kept = [];

    /// <summary>What somebody chose to leave off, so the line stops naming it.</summary>
    private readonly HashSet<string> _leftOff = new(StringComparer.OrdinalIgnoreCase);

    // The rows of a game that went while it was on the list, as they were
    // ticked, so finding it again brings the ticks back with it.
    private readonly Dictionary<AGameNotFound, AThingOnTheDisc> _rowsOfTheGone = new(ReferenceEqualityComparer.Instance);

    /// <summary>For each game found again, by where it is now, where the project had left it.</summary>
    private readonly Dictionary<string, string> _wasAt = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Whether a game that came back brought its ticks with it.</summary>
    private bool _takeTheTicksAgain;

    /// <summary>Reopening, handed the games on the disc and what it reads them with.</summary>
    /// <param name="onIt">The games on the disc, which a game found again joins.</param>
    /// <param name="work">Where a refusal to read a folder is said.</param>
    /// <param name="reader">Reads a folder as a game; none means nothing can be found again.</param>
    /// <param name="disk">Where the folders are.</param>
    /// <param name="howBigIs">The size of a file, for an add-on.</param>
    /// <param name="takeTheTicks">Makes the ticks the answer again, for a game's new branch.</param>
    /// <param name="arrived">A game has joined, which may name the disc.</param>
    /// <param name="said">Told the name of what changed, so the amber lines look again.</param>
    /// <param name="whatChanged">The games on the disc changed.</param>
    /// <param name="oneStep">Held while several games are found, so that one Undo takes them all back.</param>
    internal WhatOpeningFound(
        TheGamesOnIt onIt,
        TheWork work,
        GameFolderReader? reader,
        IFileSystem disk,
        Func<string, long> howBigIs,
        Action takeTheTicks,
        Action<GameFolder> arrived,
        Action<string> said,
        Action whatChanged,
        Func<IDisposable> oneStep)
    {
        _onIt = onIt;
        _work = work;
        _reader = reader;
        _disk = disk;
        _howBigIs = howBigIs;
        _takeTheTicks = takeTheTicks;
        _arrived = arrived;
        _said = said;
        _whatChanged = whatChanged;
        _oneStep = oneStep;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// The games the last opened project named and did not find, each still
    /// waiting to be found or left off.
    /// </summary>
    /// <remarks>
    /// Kept whole, so that a save writes them back. Before they were kept, a
    /// save after opening wrote the project without them, for good, while
    /// the line under the list said the saved file still named them.
    /// </remarks>
    public ObservableCollection<AGameNotFound> NotFound { get; } = [];

    /// <summary>Whether any game is still not found, for the red panel.</summary>
    public bool AnyNotFound => NotFound.Count > 0;

    /// <summary>Whether more than one is, for Find them all.</summary>
    public bool SeveralNotFound => NotFound.Count > 1;

    /// <summary>
    /// How many came back with the last one found, while others are still
    /// missing, or nothing. Said in the red panel, which goes when it is
    /// empty: then the list shows them all.
    /// </summary>
    public string? WhatFindingDid { get; private set; }

    /// <summary>
    /// The manuals, extras and add-ons the last opened project named and did
    /// not find, of games it did, for a save to write back.
    /// </summary>
    /// <remarks>
    /// Before 14 December 2026 these were only paths in the line, and a save
    /// wrote the project without them: a manual on a drive unplugged for an
    /// afternoon was out of the project for good at the next save.
    /// </remarks>
    public IReadOnlyList<KeptThoughGone> Kept => _kept;

    /// <summary>Whether a save is keeping anything that has gone, for Leave them off.</summary>
    public bool AnyKept => _kept.Count > 0;

    /// <summary>
    /// What the last opened project named that could not be brought back,
    /// apart from the games in red, or nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A manual or an extra of a game that came back, a folder that is there
    /// and is not a game, and whatever a game found again did not have beside
    /// it. The games not found have their own rows, so they are not said
    /// twice.
    /// </para>
    /// <para>
    /// It stays through builds, because a disc built while something is
    /// missing is a disc built without it, which is exactly when the line is
    /// worth reading again. A new disc, or another project opened, is a new
    /// story, and each starts the line over.
    /// </para>
    /// </remarks>
    public string? WhatDidNotComeBack { get; private set; }

    /// <summary>What opening a project found, said.</summary>
    internal void TakeTheNewsOf(Reopened back)
    {
        _back = back;
        _stillGone.Clear();
        _leftOff.Clear();
        _kept.Clear();
        _kept.AddRange(back.Kept);
        NotFound.Clear();
        _rowsOfTheGone.Clear();
        _wasAt.Clear();
        WhatFindingDid = null;

        foreach (AGameNotFound missing in back.NotFound)
        {
            NotFound.Add(missing);
        }

        SayItAgain();
    }

    /// <summary>The line and the rows gone, for a new disc. Said with the rest, by <see cref="TellWhatDidNotComeBack"/>.</summary>
    internal void Forget()
    {
        _back = null;
        _stillGone.Clear();
        _leftOff.Clear();
        _kept.Clear();
        NotFound.Clear();
        _rowsOfTheGone.Clear();
        _wasAt.Clear();
        WhatFindingDid = null;
        WhatDidNotComeBack = null;
    }

    /// <summary>
    /// The red rows and what is behind them, for Undo to give back: which
    /// games were not found, what was kept for them, and the ticks each had
    /// when it went.
    /// </summary>
    internal AsItStood Keep()
    {
        Reopened? back = _back;
        string[] stillGone = [.. _stillGone];
        KeptThoughGone[] kept = [.. _kept];
        string[] leftOff = [.. _leftOff];
        AGameNotFound[] notFound = [.. NotFound];
        KeyValuePair<AGameNotFound, AThingOnTheDisc>[] rows = [.. _rowsOfTheGone];
        KeyValuePair<string, string>[] wasAt = [.. _wasAt];

        return new AsItStood([.. notFound, .. kept], () =>
        {
            Refusal? before = AGameIsNotFound();

            Forget();
            _back = back;
            _stillGone.AddRange(stillGone);
            _kept.AddRange(kept);
            _leftOff.UnionWith(leftOff);

            foreach (AGameNotFound each in notFound)
            {
                NotFound.Add(each);
            }

            foreach ((AGameNotFound game, AThingOnTheDisc row) in rows)
            {
                _rowsOfTheGone[game] = row;
            }

            foreach ((string now, string was) in wasAt)
            {
                _wasAt[now] = was;
            }

            AnswerTheRefusal(before);
            SayItAgain();
        });
    }

    internal void TellWhatDidNotComeBack()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WhatDidNotComeBack)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AnyNotFound)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SeveralNotFound)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WhatFindingDid)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AnyKept)));
        _said(nameof(WhatDidNotComeBack));
    }

    /// <summary>
    /// Why a build cannot start yet, naming the games not found, or nothing.
    /// </summary>
    /// <remarks>
    /// A disc built now would be a disc without them, and nobody chose that.
    /// Leave it off is how somebody does. Saving is never refused for it: a
    /// save writes them back.
    /// </remarks>
    public Refusal? AGameIsNotFound() =>
        NotFound.Count == 0 ? null
            : NotFound.Any(each => each.CannotBeRead is not null) ? Refusals.TheseGamesDidNotComeBack([.. NotFound.Select(each => each.Name)])
            : Refusals.TheseGamesAreNotFound([.. NotFound.Select(each => each.Name)]);

    /// <summary>
    /// Looks whether every game on the list is still where it was added
    /// from, moves any that is not to the games not found, and says why a
    /// build, a preview or arranging cannot start yet, or nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// xniwo, 20 December 2026, on 2.2.0: with a game removed while it is on
    /// the list, Preview and Arrange did nothing and said nothing, and Make
    /// the disc showed an error that did not say which game. The build has
    /// named it since, and stopped before writing. This is the other half:
    /// the game gets the red row a project's missing game gets, so there is
    /// something to do about it, Find it... or Leave it off, and the same
    /// before a preview and before arranging.
    /// </para>
    /// <para>
    /// Looked at when one of the three is asked for, not on a clock: that is
    /// when a game that is not there matters, and a drive unplugged for a
    /// minute while nothing is being made should not take a game off the
    /// list. Only a folder that is not there at all: a single file gone from
    /// a game that is still there is the build's to name.
    /// </para>
    /// <para>
    /// What it had ticked is not kept: found again it is read again, as one
    /// found again after opening is.
    /// </para>
    /// </remarks>
    public Refusal? AGameHasGone()
    {
        bool any = false;

        for (int at = _onIt.Games.Count - 1; at >= 0 && _onIt.Tree.Count == _onIt.Games.Count; at--)
        {
            GameFolder game = _onIt.Games[at];

            if (_disk.FolderExists(game.Path))
            {
                continue;
            }

            int which = at;
            KeptThoughGone[] keptForIt = [.. _kept.Where(each => each.IsOf(game))];

            // First of the red rows, since the list is walked from its end:
            // they come out in the order they were on the list.
            AGameNotFound gone = AGameNotFound.Of(game, _onIt.AddOnsAsFound.Where(addOn => addOn.BelongsTo == which), keptForIt)
                with { After = [.. _onIt.Games.Take(at).Select(WhereItWas)] };
            NotFound.Insert(0, gone);
            _rowsOfTheGone[gone] = _onIt.Tree[at];
            _kept.RemoveAll(each => each.IsOf(game));

            // Off the list as taking it off does, so a patch of a game after
            // it stays with its own game.
            _onIt.Games.RemoveAt(at);
            _onIt.AsFound.RemoveAt(at);
            _onIt.Tree.RemoveAt(at);
            IReadOnlyList<AddOn> asFound = AddOn.AfterTheGameAt(_onIt.AddOnsAsFound, at);
            IReadOnlyList<AddOn> going = AddOn.AfterTheGameAt(_onIt.AddOns, at);
            _onIt.AddOnsAsFound.Clear();
            _onIt.AddOnsAsFound.AddRange(asFound);
            _onIt.AddOns.Clear();
            _onIt.AddOns.AddRange(going);
            any = true;
        }

        if (any)
        {
            SayItAgain();
            _whatChanged();
        }

        return AGameIsNotFound();
    }

    /// <summary>
    /// Takes a game off the not found, so the disc is made without it and a
    /// save no longer names it.
    /// </summary>
    public void LeaveItOff(AGameNotFound missing)
    {
        Refusal? before = AGameIsNotFound();

        if (!NotFound.Remove(missing))
        {
            return;
        }

        _rowsOfTheGone.Remove(missing);
        WhatFindingDid = null;
        AnswerTheRefusal(before);
        SayItAgain();
        _whatChanged();
    }

    /// <summary>
    /// Stops keeping the manuals, extras and add-ons that have gone, so a
    /// save no longer names them and the line no longer says them.
    /// </summary>
    /// <remarks>
    /// Without it, a manual deleted on purpose would be named every time the
    /// project is opened, for ever, with no way to say it was meant. The same
    /// choice as Leave it off on a game in red.
    /// </remarks>
    public void LeaveTheRestOff()
    {
        if (_kept.Count == 0)
        {
            return;
        }

        foreach (KeptThoughGone each in _kept)
        {
            _leftOff.Add(each.Path);
        }

        _kept.Clear();
        SayItAgain();
        _whatChanged();
    }

    /// <summary>
    /// Finds a game again in the folder somebody points at, or in one inside
    /// it, and every other missing game that is in there with it.
    /// </summary>
    /// <returns>
    /// Why it was not found there, for the window to say in a box as it does
    /// for a game added that cannot be read; or nothing, when it was, or when
    /// somebody was asked and said no.
    /// </returns>
    /// <remarks>
    /// <para>
    /// xniwo, 25 December 2026. It took any folder it was given as that game:
    /// the empty one with a hidden desktop.ini, and the one that holds all
    /// the games. And each missing game had to be pointed at by itself. Now
    /// the folder is looked through for all of them, by what they are, see
    /// <see cref="WhereTheGamesAreNow"/>, and somebody is asked only when
    /// there is a game in it that nothing says is this one.
    /// </para>
    /// <para>
    /// The same folder already on the list is refused rather than taken
    /// twice, as adding it again would be.
    /// </para>
    /// </remarks>
    /// <param name="missing">The game whose Find it... was pressed.</param>
    /// <param name="folder">Where somebody says it is.</param>
    /// <param name="looking">
    /// Looks through folders while somebody waits, and answers with a disk
    /// that knows what they hold, or nothing when it was stopped. The disk
    /// itself is read when nothing is given.
    /// </param>
    /// <param name="ask">Puts a question; with nobody to ask, the answer is no.</param>
    public Refusal? FindIt(
        AGameNotFound missing,
        string folder,
        Func<IFileSystem, IReadOnlyList<string>, IFileSystem?>? looking = null,
        Func<AQuestion, bool>? ask = null)
    {
        if (_reader is null || !NotFound.Contains(missing))
        {
            return null;
        }

        if (IsOnTheList(folder, missing))
        {
            return Refusals.ThatFolderIsOnTheListAlready(folder);
        }

        if (!_disk.FolderExists(folder))
        {
            return Refusals.ThatFolderIsNotThere(folder);
        }

        if (LookThrough([folder], looking) is not IFileSystem looked)
        {
            return null;
        }

        // One step to undo, however many games it finds.
        using IDisposable one = _oneStep();
        FolderListing listing = looked.List(folder);
        Refusal? before = AGameIsNotFound();

        // The one that was asked about first, so that a folder two of them
        // could be is that one's.
        List<(AGameNotFound Game, string At)> found = TakeBackFrom(listing, looked, [missing, .. NotFound.Where(each => each != missing)]);
        List<AGameNotFound> back = [.. found.Select(each => each.Game)];
        Refusal? refused = null;

        if (back.Contains(missing))
        {
            back.AddRange(TakeBackThoseBeside(missing, found.First(each => each.Game == missing).At, looking));
        }
        else if (back.Count > 0)
        {
            refused = Refusals.ThatGameIsNotInThere(missing, folder, [.. back.Select(each => each.Name)]);
        }
        else
        {
            refused = AskWhetherThatIsIt(missing, listing, looked, ask, back);
        }

        TheyAreBack(back, before, missing);
        return refused;
    }

    /// <summary>
    /// Finds every missing game that is in the folder somebody points at,
    /// however deep.
    /// </summary>
    /// <returns>Why none was, for the window to say; or nothing.</returns>
    /// <remarks>
    /// xniwo, 25 December 2026: "This would take a long time for long lists
    /// that have many but not all files moved." Nothing is asked: what is not
    /// surely one of them stays in red.
    /// </remarks>
    /// <param name="folder">The folder the games are in now.</param>
    /// <param name="looking">As <see cref="FindIt"/>'s.</param>
    public Refusal? FindThemAll(string folder, Func<IFileSystem, IReadOnlyList<string>, IFileSystem?>? looking = null)
    {
        if (_reader is null || NotFound.Count == 0)
        {
            return null;
        }

        if (!_disk.FolderExists(folder))
        {
            return Refusals.ThatFolderIsNotThere(folder);
        }

        if (LookThrough([folder], looking) is not IFileSystem looked)
        {
            return null;
        }

        using IDisposable one = _oneStep();
        Refusal? before = AGameIsNotFound();
        List<AGameNotFound> back = [.. TakeBackFrom(looked.List(folder), looked, [.. NotFound]).Select(each => each.Game)];

        TheyAreBack(back, before, null);
        return back.Count == 0 ? Refusals.NoneOfTheMissingGamesIsInThere(folder) : null;
    }

    private IFileSystem? LookThrough(
        IReadOnlyList<string> folders, Func<IFileSystem, IReadOnlyList<string>, IFileSystem?>? looking) =>
        looking is null ? _disk : looking(_disk, folders);

    // One of several versions kept in one folder is there only when that very
    // installer is on the list.
    private bool IsOnTheList(string folder, AGameNotFound wanted) =>
        _onIt.Games.Any(game =>
            string.Equals(game.Path, folder, StringComparison.OrdinalIgnoreCase)
            && !(wanted.Game.InstallerWasChosen && game.InstallerWasChosen
                && !string.Equals(game.Installer?.Name, APath.GetFileName(wanted.Game.Installer), StringComparison.OrdinalIgnoreCase)));

    /// <summary>Puts back each of these games that is surely in a folder, and says which were.</summary>
    private List<(AGameNotFound Game, string At)> TakeBackFrom(
        FolderListing listing, IFileSystem looked, IReadOnlyList<AGameNotFound> wanted)
    {
        WhereTheGamesAreNow there = new(listing);
        List<(AGameNotFound Game, string At)> back = [];

        foreach (AGameNotFound each in wanted)
        {
            foreach (string place in there.PlacesFor(each))
            {
                string at = place.Length == 0 ? listing.Path : APath.Combine(listing.Path, place);

                if (!IsOnTheList(at, each)
                    && ReadFrom(each, at, looked) is Outcome<AGameFoundAgain>.Ok(AGameFoundAgain found)
                    && WhereTheGamesAreNow.IsIt(each, found.Game))
                {
                    PutItBack(each, found);
                    back.Add((each, at));
                    break;
                }
            }
        }

        return back;
    }

    /// <summary>
    /// The other missing games that were beside one just found, taken back
    /// from beside where it is now.
    /// </summary>
    private List<AGameNotFound> TakeBackThoseBeside(
        AGameNotFound found, string now, Func<IFileSystem, IReadOnlyList<string>, IFileSystem?>? looking)
    {
        (AGameNotFound Game, string At)[] could =
        [
            .. NotFound
                .Select(each => (Game: each, At: WhereTheGamesAreNow.HadItMovedTheSame(found.Folder, now, each.Folder)))
                .Where(each => each.At is not null && _disk.FolderExists(each.At) && !IsOnTheList(each.At, each.Game))
                .Select(each => (each.Game, each.At!))
        ];

        if (could.Length == 0 || LookThrough([.. could.Select(each => each.At)], looking) is not IFileSystem looked)
        {
            return [];
        }

        List<AGameNotFound> back = [];

        foreach ((AGameNotFound game, string at) in could)
        {
            back.AddRange(TakeBackFrom(looked.List(at), looked, [game]).Select(each => each.Game));
        }

        return back;
    }

    /// <summary>
    /// The folder holds a game, perhaps, and nothing says it is this one:
    /// asked, or refused when it cannot be.
    /// </summary>
    private Refusal? AskWhetherThatIsIt(
        AGameNotFound missing, FolderListing listing, IFileSystem looked, Func<AQuestion, bool>? ask, List<AGameNotFound> back)
    {
        switch (ReadFrom(missing, listing.Path, looked))
        {
            // The folder may hold another version of it, which is not it.
            case Outcome<AGameFoundAgain>.No when missing.Game.InstallerWasChosen:
                return Refusals.ThatGameIsNotInThere(missing, listing.Path, []);

            case Outcome<AGameFoundAgain>.No refused:
                return refused.Refusal;

            // A GOG download is never a folder without an installer at its
            // top, and a folder of several downloads is where games are kept.
            // Asked about, each would go on the disc whole as this one.
            case Outcome<AGameFoundAgain>.Ok(AGameFoundAgain found)
                when (missing.Game.WasAGogDownload && found.Game.Kind != GameKind.GogInstaller)
                    || GamesInside.Of(listing).Count > 1:
                return Refusals.ThatGameIsNotInThere(missing, listing.Path, []);

            case Outcome<AGameFoundAgain>.Ok(AGameFoundAgain found):
                if (ask is null)
                {
                    return Refusals.ThatGameIsNotInThere(missing, listing.Path, []);
                }

                if (ask(WhatTheWindowAsks.WhetherItIsThatGame(missing, found.Game)))
                {
                    PutItBack(missing, found);
                    back.Add(missing);
                }

                return null;
        }

        return null;
    }

    private Outcome<AGameFoundAgain> ReadFrom(AGameNotFound missing, string folder, IFileSystem looked) =>
        ReopenAProject.FoundAgain(missing, folder, _reader!, looked, _howBigIs);

    /// <summary>
    /// Puts a game that was found on the disc again, under the name the
    /// project kept, with its own manual, extras and add-ons, in the place it
    /// had among the others.
    /// </summary>
    /// <remarks>
    /// It went at the end until 25 December 2026, when one press of an arrow
    /// put it right. With thirty of them found at once it does not.
    /// </remarks>
    private void PutItBack(AGameNotFound missing, AGameFoundAgain found)
    {
        int at = ItsPlace(missing);

        // Through every place it has been, for one that goes more than once.
        _wasAt[found.Game.Path] = _wasAt.GetValueOrDefault(missing.Folder, missing.Folder);
        _onIt.Games.Insert(at, found.Game);
        _onIt.AsFound.Insert(at, found.Game);
        MakeRoomAt(at, _onIt.AddOns, found.AddOns);
        MakeRoomAt(at, _onIt.AddOnsAsFound, found.AddOns);

        AThingOnTheDisc row = TheTreeOfWhatGoesOn.For(
            found.Game,
            _onIt.AddOnsAsFound.Where(addOn => addOn.BelongsTo == at),
            _takeTheTicks);

        // Ticked as it was when it went, if it went while on the list; a game
        // a project did not find has no ticks to keep.
        if (_rowsOfTheGone.Remove(missing, out AThingOnTheDisc? itWas))
        {
            row = row.RememberingFrom(itWas, missing.Folder, found.Game.Path);
            _takeTheTicksAgain = true;
        }

        // Nor does what its project said was left off go on the disc.
        _takeTheTicksAgain |= found.Game.LeftOff.Count > 0;

        _onIt.Tree.Insert(at, row);
        NotFound.Remove(missing);
        _stillGone.AddRange(found.StillGone);
        _kept.AddRange(found.Kept);
        _arrived(found.Game);
    }

    /// <summary>After the last game on the list that was before it, or at the end when nobody knows.</summary>
    private int ItsPlace(AGameNotFound missing)
    {
        if (missing.After is not IReadOnlyList<string> before)
        {
            return _onIt.Games.Count;
        }

        for (int at = _onIt.Games.Count - 1; at >= 0; at--)
        {
            if (before.Contains(WhereItWas(_onIt.Games[at]), StringComparer.OrdinalIgnoreCase))
            {
                return at + 1;
            }
        }

        return 0;
    }

    /// <summary>The folder a game on the list was in when the project was opened.</summary>
    private string WhereItWas(GameFolder game) => _wasAt.GetValueOrDefault(game.Path, game.Path);

    /// <summary>Every add-on of a game at or after a place told that its game is one further down, and that place's own put in.</summary>
    private static void MakeRoomAt(int at, List<AddOn> addOns, IReadOnlyList<AddOn> itsOwn)
    {
        AddOn[] now =
        [
            .. addOns
                .Select(addOn => addOn.BelongsTo >= at ? addOn with { BelongsTo = addOn.BelongsTo + 1 } : addOn)
                .Concat(itsOwn.Select(addOn => addOn with { BelongsTo = at }))
                .OrderBy(addOn => addOn.BelongsTo)
        ];

        addOns.Clear();
        addOns.AddRange(now);
    }

    /// <summary>What changed said once, however many came back.</summary>
    private void TheyAreBack(List<AGameNotFound> back, Refusal? before, AGameNotFound? asked)
    {
        if (back.Count == 0)
        {
            return;
        }

        // Which carries the ticks into the games and their add-ons.
        if (_takeTheTicksAgain)
        {
            _takeTheTicksAgain = false;
            _takeTheTicks();
        }

        int others = back.Count(each => each != asked);

        WhatFindingDid = others == 0 || NotFound.Count == 0
            ? null
            : (asked is not null && back.Contains(asked)
                    ? others == 1 ? "1 other was found there too, and is" : $"{others} others were found there too, and are"
                    : others == 1 ? "1 was found there, and is" : $"{others} were found there, and are")
                + " back on the list.";

        AnswerTheRefusal(before);
        SayItAgain();
        _whatChanged();
    }

    /// <summary>
    /// The build's refusal over the games not found, said again for the ones
    /// still left, or gone once there are none. Only when it is the line
    /// showing: anything else somebody was told stays.
    /// </summary>
    private void AnswerTheRefusal(Refusal? before)
    {
        if (before is not null
            && _work.ItWentWrong is Refusal showing
            && showing.Headline == before.Headline
            && showing.Because == before.Because)
        {
            Say(AGameIsNotFound());
        }
    }

    private void Say(Refusal? refusal)
    {
        _work.ItWentWrong = refusal;
        _work.Tell(nameof(TheWork.ItWentWrong));
    }

    /// <summary>The line worked out again from what is still missing, and said.</summary>
    private void SayItAgain()
    {
        WhatDidNotComeBack = _back is null ? null : TheNewsAbout(_back, _stillGone, _kept, _leftOff);
        TellWhatDidNotComeBack();
    }

    /// <summary>The line about it, or nothing when all of it is in red or came back.</summary>
    private static string? TheNewsAbout(
        Reopened back,
        IReadOnlyList<string> stillGone,
        IReadOnlyList<KeptThoughGone> kept,
        HashSet<string> leftOff)
    {
        // The games not found are rows of their own, red, with their add-ons,
        // and are not said twice. Every one of them, found or left off since:
        // a game found is not missing, and one left off was a choice.
        HashSet<string> inRed = new(
            back.NotFound.SelectMany(each => (IEnumerable<string?>)[each.Folder, .. each.AddOns.Select(addOn => addOn.Installer)]).OfType<string>(),
            StringComparer.OrdinalIgnoreCase);

        // Nor is what somebody left off: that was a choice too.
        string[] gone = [.. new[] { back.Gone.Where(each => !inRed.Contains(each)), stillGone }
            .SelectMany(each => each)
            .Where(each => !leftOff.Contains(each))];

        // How many of them a save writes back. Not all need be: an add-on of
        // a folder that could not be read has no game on the list to go with.
        int saved = gone.Count(each => kept.Any(one => string.Equals(one.Path, each, StringComparison.OrdinalIgnoreCase)));

        // A game that could not be read is a red row too, and says why there.
        Refusal[] trouble = [.. back.Trouble.Where(each => !back.NotFound.Any(red => ReferenceEquals(red.CannotBeRead, each)))];

        if (gone.Length == 0 && trouble.Length == 0)
        {
            return null;
        }

        List<string> said = [];

        if (gone.Length > 0)
        {
            string named = gone.Length <= 5
                ? string.Join(", ", gone)
                : string.Join(", ", gone.Take(5)) + $" and {gone.Length - 5} more";

            said.Add(gone.Length == 1
                ? $"1 thing this project points at is not where it left it: {named}."
                : $"{gone.Length} things this project points at are not where it left them: {named}.");
        }

        if (trouble.Length > 0)
        {
            said.Add(trouble.Length == 1
                ? $"1 folder is still there but could not be read as a game: {trouble[0].Headline}."
                : $"{trouble.Length} folders are still there but could not be read as games: "
                    + string.Join("; ", trouble.Select(each => each.Headline)) + ".");
        }

        // What a save does with them, said of each kind as it is. The line
        // said "Saving before then leaves it out of the file" of all of it
        // until 14 December 2026, and it was true, which was the trouble.
        if (saved > 0 && saved == gone.Length && trouble.Length == 0)
        {
            said.Add(saved == 1
                ? "Saving keeps it in the project, and opening the project again once it is back brings it back."
                : "Saving keeps them in the project, and opening the project again once they are back brings them back.");
        }
        else if (saved > 0)
        {
            said.Add("Saving keeps the manuals, extras and add-ons among them in the project, and opening it again once they are back brings them back. The rest a save leaves out.");
        }
        else
        {
            said.Add("Putting it back and opening the project again brings it back. Saving before then leaves it out of the file.");
        }

        return string.Join(" ", said);
    }
}
