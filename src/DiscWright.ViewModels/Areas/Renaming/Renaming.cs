using System.Diagnostics.CodeAnalysis;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Renaming a game in place on the list: F2, a double click or the right
/// click's Rename open its row, and what is typed becomes its name.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> A game's name is the button in the menu,
/// and the name a download arrives with is not always the one wanted. When
/// two games came in with the same name, the only way to change one was to
/// take it off and add it again (discwright#98).
/// </para>
/// <para>
/// <strong>What it owns.</strong> Whether a row may be renamed, opening and
/// shutting it, and taking what was typed as the game's name in both lists
/// the games are kept in, so the next tick cannot put the old name back.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The games on the disc, shared with the
/// screen, and whether anything is running, which the screen answers.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never renames a file, an add-on
/// or the disc, and never touches the name GOG registered: only the menu's
/// name for the game changes. What a new name changes elsewhere, the
/// duplicate name notice and the plan among them, the screen works out
/// again when told.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 10 December 2026, moved as it was with
/// nothing it does changed.
/// </para>
/// </remarks>
public sealed class Renaming
{
    private readonly TheGamesOnIt _onIt;
    private readonly Func<bool> _nothingIsRunning;
    private readonly Action _whatChanged;

    /// <summary>Renaming, handed the games it renames and what it asks of the screen.</summary>
    /// <param name="onIt">The games on the disc, shared with the screen.</param>
    /// <param name="nothingIsRunning">Whether nothing is running, as the screen says.</param>
    /// <param name="whatChanged">Says what changed, once a game has a new name.</param>
    internal Renaming(TheGamesOnIt onIt, Func<bool> nothingIsRunning, Action whatChanged)
    {
        _onIt = onIt;
        _nothingIsRunning = nothingIsRunning;
        _whatChanged = whatChanged;
    }

    // --------------------------------------------- renaming a game in place
    //
    // v1 lets a double click rename any row, and discwright#98 leaned on
    // that when the duplicate name notice was asked for: a notice is only
    // half an answer while the way to act on it is to take the game off and
    // add it again. Only a game's own row renames, because a file keeps the
    // name it has on disk whatever the list says, and the registered
    // MatchName is never touched, because what GOG wrote in the registry
    // does not change when somebody retitles a menu button.

    /// <summary>
    /// Whether a row may be opened for renaming: there is nothing running and
    /// the row really is a game of this disc.
    /// </summary>
    /// <remarks>
    /// Asked by F2 before it claims the key, so F2 pressed on a file's row is
    /// left for whatever else wants it, and asked again by
    /// <see cref="BeginRenaming"/> itself. The right click needs no asking:
    /// the list is grey while anything runs, and a file's row has no menu.
    /// </remarks>
    public bool CanRename([NotNullWhen(true)] AThingOnTheDisc? row) =>
        row is not null && _nothingIsRunning() && _onIt.Tree.IndexOf(row) >= 0;

    /// <summary>
    /// Opens a game's row for renaming, when <see cref="CanRename"/> says it
    /// may be.
    /// </summary>
    public void BeginRenaming(AThingOnTheDisc? row)
    {
        if (!CanRename(row))
        {
            return;
        }

        row.BeginRenaming();
    }

    /// <summary>Shuts the row with its old name kept.</summary>
    public void CancelRenaming(AThingOnTheDisc row)
    {
        if (_onIt.Tree.IndexOf(row) < 0)
        {
            return;
        }

        row.StopRenaming();
    }

    /// <summary>
    /// Takes what was typed as the game's name, everywhere at once: the row,
    /// the list the disc is built from, and the list the ticks rebuild it
    /// from, so the next tick cannot quietly put the old name back.
    /// </summary>
    /// <remarks>
    /// Nothing typed, or only spaces, keeps the old name rather than making
    /// a nameless menu button. The disc's label is left alone: it was named
    /// once, when the first game arrived, and renaming a game afterwards is
    /// a decision about the game.
    /// </remarks>
    public void FinishRenaming(AThingOnTheDisc row, string typed)
    {
        row.StopRenaming();

        int at = _onIt.Tree.IndexOf(row);
        string name = typed?.Trim() ?? string.Empty;

        if (at < 0 || name.Length == 0 || name == _onIt.AsFound[at].Name)
        {
            return;
        }

        _onIt.AsFound[at] = _onIt.AsFound[at] with { Name = name };
        _onIt.Games[at] = _onIt.Games[at] with { Name = name };
        row.AnswerTo(name);

        // Which is where the duplicate name notice, the plan and everything
        // else that reads a game's name catches up.
        _whatChanged();
    }
}
