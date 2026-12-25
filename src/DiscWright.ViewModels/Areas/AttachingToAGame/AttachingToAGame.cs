using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Attaching things to the picked game by hand: manuals and extras of its
/// own, add-on installers, and turning one of its own from a manual into an
/// extra or back.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> What belongs to a game is not always in
/// the game's folder. The owner's test kit keeps each game's manual and
/// extras in folders of their own, and add-ons kept apart from the game
/// could not be put under its Install button (reported against 2.0.4 on
/// Reddit). The links under the list attach them to the picked game.
/// </para>
/// <para>
/// <strong>What it owns.</strong> Adding a game's own manuals and extras,
/// once each; attaching installers as its add-ons with the numbered parts
/// beside them, never twice, never one of the game's own files and never a
/// part another add-on already carries; and swapping one of its own between
/// manual and extra.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The games on the disc, shared with the
/// screen, whose picked game it attaches to and whose lists as found it adds
/// to. The work, to attach nothing while something is running. How big a
/// file or folder is and what a folder holds, from the machine.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never adds or takes off a game,
/// never moves an add-on, and never builds a game's branch of the tree
/// itself: the screen builds it again from the lists as found, which also
/// carries the ticks into what goes on the disc.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 10 December 2026, moved as it was with
/// nothing it does changed.
/// </para>
/// </remarks>
public sealed class AttachingToAGame : INotifyPropertyChanged
{
    private readonly TheGamesOnIt _onIt;
    private readonly TheWork _work;
    private readonly Func<string, long> _howBigIs;
    private readonly IFileSystem _disk;
    private readonly IFileFacts? _facts;
    private readonly Action<int> _buildTheBranchAgain;

    /// <summary>Attaching, handed the games it attaches to and what it asks of the screen and the machine.</summary>
    /// <param name="onIt">The games on the disc, shared with the screen.</param>
    /// <param name="work">Whether something is running.</param>
    /// <param name="howBigIs">How big a file or folder is.</param>
    /// <param name="disk">Whether a path is a folder, and what it holds.</param>
    /// <param name="buildTheBranchAgain">Builds a game's branch of the tree again from what it now holds, by the game's place.</param>
    internal AttachingToAGame(
        TheGamesOnIt onIt,
        TheWork work,
        Func<string, long> howBigIs,
        IFileSystem disk,
        Action<int> buildTheBranchAgain,
        IFileFacts? facts = null)
    {
        _facts = facts;
        _onIt = onIt;
        _work = work;
        _howBigIs = howBigIs;
        _disk = disk;
        _buildTheBranchAgain = buildTheBranchAgain;
        _onIt.AnotherIsPicked += SayWhetherItCanTakeOne;

        // Another project opened takes the picked game away and picks nothing.
        _onIt.Tree.CollectionChanged += (_, _) => SayWhetherItCanTakeOne();
    }

    private void SayWhetherItCanTakeOne() =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanTakeAPatchOfFiles)));

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Whether the picked game is one a patch made of files can go on: a
    /// folder of files itself. The link that adds one is there only then.
    /// </summary>
    public bool CanTakeAPatchOfFiles =>
        _onIt.GameOf(_onIt.Picked) is int at and >= 0 && at < _onIt.AsFound.Count && APatchOfFiles.CanGoOn(_onIt.AsFound[at]);

    /// <summary>
    /// Adds a folder of files to the picked game as a patch, copied over the
    /// game by the disc's menu, in its place among the others by the version
    /// it goes to.
    /// </summary>
    /// <returns>Why it was not added, or nothing when it was, or is on already.</returns>
    public Refusal? AddAPatchOfFiles(string folder)
    {
        int at = _onIt.GameOf(_onIt.Picked);

        if (at < 0 || _work.IsWorking)
        {
            return null;
        }

        GameFolder game = _onIt.AsFound[at];

        if (!APatchOfFiles.CanGoOn(game))
        {
            return Refusals.APatchNeedsAGameThatIsFiles(game.Name);
        }

        if (_onIt.AddOnsAsFound.Any(addOn => addOn.BelongsTo == at && TheSameFile(addOn.Path, folder.TrimEnd('\\', '/'))))
        {
            return null;
        }

        switch (APatchOfFiles.From(folder, at, game, _disk))
        {
            case Outcome<AddOn>.No refused:
                return refused.Refusal;

            case Outcome<AddOn>.Ok(AddOn patch):
                IReadOnlyList<AddOn> withIt = APatchOfFiles.WithOneMore(_onIt.AddOnsAsFound, patch);

                _onIt.AddOnsAsFound.Clear();
                _onIt.AddOnsAsFound.AddRange(withIt);
                _buildTheBranchAgain(at);
                break;
        }

        return null;
    }

    /// <summary>
    /// Gives the picked game manuals or extras of its own, from anywhere on
    /// the machine.
    /// </summary>
    /// <remarks>
    /// For goodies kept apart from the installer, the way the owner's test
    /// kit keeps each game's manual and extras in folders of their own. One
    /// already its own is not added twice.
    /// </remarks>
    public void AddTheGamesOwn(IEnumerable<string> paths, GameExtraKind kind)
    {
        int at = _onIt.GameOf(_onIt.Picked);

        if (at < 0 || _work.IsWorking)
        {
            return;
        }

        List<GameExtra> own = [.. _onIt.AsFound[at].OwnOrNone];

        foreach (string path in paths)
        {
            if (!own.Any(each => string.Equals(each.Path, path, StringComparison.OrdinalIgnoreCase)))
            {
                own.Add(new GameExtra(
                    path,
                    kind,
                    _howBigIs(path),
                    _disk.FolderExists(path) ? _disk.List(path).Files.Count : 1));
            }
        }

        _onIt.AsFound[at] = _onIt.AsFound[at] with { Own = own.Count > 0 ? own : null };
        _buildTheBranchAgain(at);
    }

    /// <summary>
    /// Attaches installers to the picked game as its add-ons, from anywhere
    /// on the machine: a DLC, a patch, a mod.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Reported against 2.0.4 on Reddit: add-ons kept in a folder apart from
    /// the game could not be put under the game's Install button. Adding the
    /// folder made a game of it, and the question that stops that said to
    /// "add the game first and attach this to it" when nothing in the window
    /// attached anything. This is that.
    /// </para>
    /// <para>
    /// Each brings the numbered parts sitting beside it. One already on the
    /// game is not attached twice, nor is one of the game's own files, which
    /// is the game, nor a part some add-on of the game already carries.
    /// </para>
    /// </remarks>
    public void AttachToThePickedGame(IEnumerable<string> installers)
    {
        int at = _onIt.GameOf(_onIt.Picked);

        if (at < 0 || _work.IsWorking)
        {
            return;
        }

        GameFolder game = _onIt.AsFound[at];

        foreach (string path in installers)
        {
            bool onAlready = _onIt.AddOnsAsFound.Any(addOn =>
                addOn.BelongsTo == at
                && (TheSameFile(addOn.Path, path) || addOn.PartsOrNone.Any(part => TheSameFile(part.Path, path))));

            bool theGameItself = game.Files.Any(file =>
                TheSameFile(System.IO.Path.Combine(game.Path, file.RelativePath), path));

            if (onAlready || theGameItself)
            {
                continue;
            }

            // Called what its installer calls itself, when that says which
            // add-on it is, and by its file when another of this game's is
            // called the same: see AnAddOnsName.
            IReadOnlyList<AddOn> withIt = AnAddOnsName.WithOneMore(
                _onIt.AddOnsAsFound,
                new AddOn(at, path, AnAddOnsName.For(path, game, _facts), _howBigIs(path), AddOn.PartsBeside(path, _disk)),
                _facts);

            _onIt.AddOnsAsFound.Clear();
            _onIt.AddOnsAsFound.AddRange(withIt);
        }

        _buildTheBranchAgain(at);
    }

    private static bool TheSameFile(string one, string other) =>
        string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Turns one of a game's own from its manual into one of its extras, or
    /// back, which is a click on what the row says it is.
    /// </summary>
    public void SwapWhatItIs(AThingOnTheDisc row)
    {
        int at = _onIt.GameOf(row);

        if (at < 0 || _work.IsWorking || !row.CanBeEither)
        {
            return;
        }

        _onIt.AsFound[at] = _onIt.AsFound[at] with
        {
            Own =
            [
                .. _onIt.AsFound[at].OwnOrNone.Select(each =>
                    string.Equals(each.Path, row.ItsPath, StringComparison.OrdinalIgnoreCase)
                        ? each with { Kind = each.Kind == GameExtraKind.Manual ? GameExtraKind.Extra : GameExtraKind.Manual }
                        : each)
            ]
        };

        _buildTheBranchAgain(at);
    }
}
