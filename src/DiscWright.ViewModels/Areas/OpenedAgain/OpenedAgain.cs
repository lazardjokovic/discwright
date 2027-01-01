using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Folders DiscWright was opened with while it was open already, kept until
/// they can be added.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Only one DiscWright is open at a time,
/// since 25 December 2026: see <c>OnlyOneOpen</c>. A folder dropped on its
/// icon goes to the one that is open, and that one may be in the middle of
/// something: a disc being made, or a question waiting for an answer. A game
/// added then would change the disc under it, or ask a second question on top
/// of the first.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The folders that are waiting, each once and
/// in the order they came.
/// </para>
/// <para>
/// <strong>What it reads.</strong> Whether they can be added now, which the
/// window answers, and it hands them to whatever adds folders.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never adds a game itself, never
/// looks at a folder, and never decides when to look again: the window asks
/// it now and then while anything waits.
/// </para>
/// </remarks>
/// <param name="canTakeThem">Whether nothing is being made and no question is open.</param>
/// <param name="add">Adds folders, asking what it asks.</param>
public sealed class OpenedAgain(Func<bool> canTakeThem, Action<IReadOnlyList<string>> add)
{
    private readonly List<string> _waiting = [];

    /// <summary>Whether any folder is waiting still.</summary>
    public bool AnyWaiting => _waiting.Count > 0;

    /// <summary>Keeps these until they can be added. One that is waiting already is not kept twice.</summary>
    public void With(IEnumerable<string> folders)
    {
        ArgumentNullException.ThrowIfNull(folders);

        foreach (string folder in folders)
        {
            if (!_waiting.Contains(folder, APath.Comparer))
            {
                _waiting.Add(folder);
            }
        }
    }

    /// <summary>Adds what waits, all together, when it can.</summary>
    /// <remarks>
    /// Let go of before they are added, because adding asks questions, and
    /// while one is open this is asked again.
    /// </remarks>
    public void TakeThem()
    {
        if (!AnyWaiting || !canTakeThem())
        {
            return;
        }

        string[] now = [.. _waiting];
        _waiting.Clear();
        add(now);
    }
}
