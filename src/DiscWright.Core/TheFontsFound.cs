namespace DiscWright.Core;

/// <summary>
/// Which of the installed fonts a few typed letters find.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 8 December 2026: "A font search box would help
/// finding a specific font without scrolling a large list". Typing in the
/// list itself goes to a name that begins with what was typed, which finds
/// Comic Sans by its C and not by its Sans. This finds a font by any part of
/// its name, and by several parts in any order.
/// </remarks>
public static class TheFontsFound
{
    /// <summary>
    /// The fonts whose names have every word of what was typed somewhere in
    /// them, capitals or not, in the order the list had them. With nothing
    /// typed that is all of them, and the same list that was given, so a
    /// window that shows it is not handed a new one for nothing.
    /// </summary>
    public static IReadOnlyList<AnInstalledFont> Among(IReadOnlyList<AnInstalledFont> all, string? sought)
    {
        ArgumentNullException.ThrowIfNull(all);

        string[] words = TheWordsOf(sought);

        if (words.Length == 0)
        {
            return all;
        }

        List<AnInstalledFont> found = [];

        foreach (AnInstalledFont each in all)
        {
            if (HasEvery(each.Name, words))
            {
                found.Add(each);
            }
        }

        return found;
    }

    /// <summary>Whether one name is found by what was typed.</summary>
    public static bool Finds(string name, string? sought)
    {
        ArgumentNullException.ThrowIfNull(name);

        return HasEvery(name, TheWordsOf(sought));
    }

    /// <summary>
    /// How many were found, for beside the box: nothing while nothing is
    /// typed, since a count of everything tells nobody anything.
    /// </summary>
    public static string InWords(int found, int ofAll, string? sought)
    {
        if (TheWordsOf(sought).Length == 0)
        {
            return string.Empty;
        }

        return found switch
        {
            0 => "None by that name.",
            1 => $"1 of {ofAll}, in the list.",
            _ => $"{found} of {ofAll}, in the list.",
        };
    }

    private static string[] TheWordsOf(string? sought) =>
        (sought ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static bool HasEvery(string name, string[] words)
    {
        foreach (string word in words)
        {
            if (!name.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }
}
