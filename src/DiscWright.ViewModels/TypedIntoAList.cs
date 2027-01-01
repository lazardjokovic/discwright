namespace DiscWright.ViewModels;

/// <summary>
/// Where the keys take somebody in a long list of names that is closed: a
/// letter to the next name beginning with it, several letters to the name
/// they begin, and an arrow to the next row.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 8 December 2026, of the fonts installed on a PC: "I
/// can keep pressing the same keyboard letter to cycle through fonts ... but
/// it doesn't always seem to work. So that's one for you to test, although
/// it might be my keyboard or the os". It was neither. The list's own way
/// with a letter counted one pressed after a second's pause as a search
/// begun again from the top, so C pressed at the pace of somebody looking at
/// each font went to the first font under C seventy times running, and from
/// Comic Sans went back to Calibri. Pressed four times a second it walked
/// on. Measured in the real window on 8 December 2026.
/// </para>
/// <para>
/// Here a letter by itself always goes on to the next name that begins with
/// it, however long the pause, and round to the first after the last.
/// Different letters typed without a pause are the beginning of one name.
/// </para>
/// <para>
/// A row that will not be taken is stepped over, the same way on: a font
/// that cannot be the menu's would otherwise be a wall the keys never get
/// past, since the list goes back to the font the menu wears.
/// </para>
/// </remarks>
public sealed class TypedIntoAList
{
    /// <summary>How long between two keys makes the second the start of something new.</summary>
    public static readonly TimeSpan APause = TimeSpan.FromSeconds(1);

    private string _soFar = string.Empty;

    /// <summary>
    /// Something was typed. Says the row it came to, or -1 when no name
    /// answers to it or none of those would be taken.
    /// </summary>
    /// <param name="names">Every row's name, in the order shown.</param>
    /// <param name="from">The row chosen now, or -1 for none.</param>
    /// <param name="typed">What the key wrote.</param>
    /// <param name="afterAPause">Whether longer than <see cref="APause"/> went by since the last key.</param>
    /// <param name="taken">Chooses a row, and says whether it stayed chosen.</param>
    public int Typed(IReadOnlyList<string> names, int from, string typed, bool afterAPause, Func<int, bool> taken)
    {
        if (names.Count == 0 || string.IsNullOrEmpty(typed))
        {
            return -1;
        }

        if (afterAPause)
        {
            _soFar = string.Empty;
        }

        _soFar += typed;

        if (!IsOneLetterOver(_soFar))
        {
            // The beginning of a name: the row chosen will do if it is
            // called that, so a second letter does not leave a name the
            // first one found.
            if (TheNext(names, Math.Max(from, 0) - 1, _soFar, taken) is int found and >= 0)
            {
                return found;
            }

            // Nothing is called that. The last key begins again.
            _soFar = typed;

            if (!IsOneLetterOver(_soFar))
            {
                return TheNext(names, Math.Max(from, 0) - 1, _soFar, taken);
            }
        }

        return TheNext(names, from, _soFar[..1], taken);
    }

    /// <summary>
    /// An arrow was pressed. Says the row it came to: the next one that way
    /// that would be taken, or the one it was on when there is none.
    /// </summary>
    public static int Stepped(int rows, int from, int by, Func<int, bool> taken)
    {
        // No way at all is no step, and would otherwise never end.
        if (by == 0)
        {
            return from;
        }

        for (int to = from + by; to >= 0 && to < rows; to += by)
        {
            if (taken(to))
            {
                return to;
            }
        }

        return from;
    }

    /// <summary>The first row after one that begins with these letters and is taken, going round once.</summary>
    private static int TheNext(IReadOnlyList<string> names, int after, string begins, Func<int, bool> taken)
    {
        for (int step = 1; step <= names.Count; step++)
        {
            int to = (((after + step) % names.Count) + names.Count) % names.Count;

            // Both, because in Turkish the capital of i is not I, and a font
            // called Impact was not found by somebody typing in capitals.
            if ((names[to].StartsWith(begins, StringComparison.CurrentCultureIgnoreCase)
                    || names[to].StartsWith(begins, StringComparison.OrdinalIgnoreCase))
                && taken(to))
            {
                return to;
            }
        }

        return -1;
    }

    private static bool IsOneLetterOver(string typed) =>
        typed.All(each => char.ToUpperInvariant(each) == char.ToUpperInvariant(typed[0]));
}
