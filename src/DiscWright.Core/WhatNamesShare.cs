namespace DiscWright.Core;

/// <summary>
/// The words several games' names begin with, for the one button their
/// versions share: "Harbour Tales" for Harbour Tales and Harbour Tales
/// (Remastered).
/// </summary>
public static class WhatNamesShare
{
    /// <summary>
    /// The words every name begins with, whatever dash or colon comes after
    /// them, or the first name when they begin with none.
    /// </summary>
    public static string Of(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
        {
            return string.Empty;
        }

        string[] words = names[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int same = words.Length;

        foreach (string name in names.Skip(1))
        {
            string[] others = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int at = 0;

            while (at < same && at < others.Length && string.Equals(Bare(words[at]), Bare(others[at]), StringComparison.OrdinalIgnoreCase))
            {
                at++;
            }

            same = at;
        }

        // What is left hanging at the end is what stood between the two.
        string shared = string.Join(' ', words.Take(same)).TrimEnd(' ', '-', ':', ',', '(', '[', (char)0x2013, (char)0x2014);

        return shared.Length > 0 ? shared : names[0];
    }

    private static string Bare(string word) => word.TrimEnd(':', ',', '-');
}
