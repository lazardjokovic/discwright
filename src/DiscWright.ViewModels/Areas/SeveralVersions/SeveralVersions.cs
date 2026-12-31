using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Several versions of a game under one button of the menu: which games share
/// one, and what it says.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> A game kept in two builds, or a remaster
/// beside the original, was a button each on the main menu, as if they were
/// two games. ShaMana999, 30 December 2026: "the option for separate buttons
/// under a single game sub-category, rather than making different game
/// categories for the different installers".
/// </para>
/// <para>
/// <strong>What it owns.</strong> Putting games under one button, taking them
/// out from under it, and saying on each one's row that it is a version.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The games on the disc, shared with the
/// screen, and whether anything is running, which the screen answers.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never adds, takes off, renames or
/// moves a game. Each version stays a game of its own, with its own folder,
/// installer, add-ons and buttons: all that is shared is the words of the
/// button they are under. The words shown on each version's own button are the
/// menu's to work out.
/// </para>
/// </remarks>
public sealed class SeveralVersions : INotifyPropertyChanged
{
    private readonly TheGamesOnIt _onIt;
    private readonly Func<bool> _nothingIsRunning;
    private readonly Action _takeTheTicks;

    /// <summary>The versions, handed the games they are among and what it asks of the screen.</summary>
    /// <param name="onIt">The games on the disc, shared with the screen.</param>
    /// <param name="nothingIsRunning">Whether nothing is running, as the screen says.</param>
    /// <param name="takeTheTicks">Reads what goes on the disc off the list again, and says what changed.</param>
    internal SeveralVersions(TheGamesOnIt onIt, Func<bool> nothingIsRunning, Action takeTheTicks)
    {
        _onIt = onIt;
        _nothingIsRunning = nothingIsRunning;
        _takeTheTicks = takeTheTicks;

        // Every way of changing the list ends in one of these two: a game
        // added or taken off, a project opened, an Undo.
        _onIt.Games.CollectionChanged += (_, _) => SayItOnTheRows();
        _onIt.Tree.CollectionChanged += (_, _) =>
        {
            SayItOnTheRows();
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ThereAreOthers)));
        };
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Whether there is more than one game on the list, so that one can be a version of another.</summary>
    public bool ThereAreOthers => _onIt.Tree.Count > 1;

    /// <summary>Whether that row is a game that could share a button with another one.</summary>
    public bool CanAskAbout(AThingOnTheDisc? row) =>
        row is not null && _nothingIsRunning() && _onIt.Tree.Count > 1 && _onIt.GameOf(row) >= 0;

    /// <summary>
    /// The question about that game: which others share its button, as it is
    /// now, or nothing when it cannot be asked.
    /// </summary>
    public OneButtonForSeveral? AskAbout(AThingOnTheDisc? row) =>
        CanAskAbout(row) ? new OneButtonForSeveral(_onIt.AsFound, _onIt.GameOf(row)) : null;

    /// <summary>
    /// Does what was answered: the ticked games under one button, and any
    /// that were under it and are not ticked any more with a button of their
    /// own again. Fewer than two ticked is no button to share.
    /// </summary>
    public void Take(OneButtonForSeveral answered)
    {
        ArgumentNullException.ThrowIfNull(answered);

        for (int at = 0; at < answered.Games.Count && at < _onIt.AsFound.Count; at++)
        {
            AVersionToTick one = answered.Games[at];

            if (one.IsTicked || one.WasTicked)
            {
                _onIt.AsFound[at] = _onIt.AsFound[at] with { Under = one.IsTicked && answered.SharesOne ? answered.WordsOfTheButton : null };
            }
        }

        // A button left with one game is no button to share either.
        for (int at = 0; at < _onIt.AsFound.Count; at++)
        {
            if (_onIt.AsFound[at].Under is string words && HowManyUnder(_onIt.AsFound, words) < 2)
            {
                _onIt.AsFound[at] = _onIt.AsFound[at] with { Under = null };
            }
        }

        _takeTheTicks();
    }

    /// <summary>
    /// Says on each game's row whether it is one of several versions, which
    /// it is only while another of them is on the list.
    /// </summary>
    private void SayItOnTheRows()
    {
        for (int at = 0; at < _onIt.Tree.Count && at < _onIt.AsFound.Count; at++)
        {
            string? words = _onIt.AsFound[at].Under;

            _onIt.Tree[at].StandUnder(words is not null && HowManyUnder(_onIt.AsFound, words) > 1 ? words : null);
        }
    }

    private static int HowManyUnder(IEnumerable<GameFolder> games, string words) =>
        games.Count(game => string.Equals(game.Under, words, StringComparison.Ordinal));
}
