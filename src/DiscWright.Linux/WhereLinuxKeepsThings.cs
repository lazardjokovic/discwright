namespace DiscWright.Linux;

/// <summary>
/// The folders Linux has agreed on for a user's things and for everyone's:
/// the XDG base directories. Each can be moved by a variable, and has a place
/// of its own when none is set.
/// </summary>
/// <remarks>What a variable says is handed in, so that a test can say it.</remarks>
public static class WhereLinuxKeepsThings
{
    public static IReadOnlyList<string> TheFontsOfThisUser(Func<string, string?> variable)
    {
        string home = Home(variable);

        // The second is the old place, which every desktop still looks in.
        return [Path.Combine(Said(variable, "XDG_DATA_HOME") ?? Path.Combine(home, ".local", "share"), "fonts"), Path.Combine(home, ".fonts")];
    }

    public static IReadOnlyList<string> TheFontsOfEveryone(Func<string, string?> variable) =>
    [
        // The two usual ones always. A desktop often names folders of its own
        // in the variable, and the fonts are looked for in these two anyway.
        .. (variable("XDG_DATA_DIRS") ?? string.Empty)
            .Split(':', StringSplitOptions.RemoveEmptyEntries)
            .Where(IsWhole)
            .Concat(["/usr/local/share", "/usr/share"])
            .Select(folder => Path.Combine(folder.TrimEnd('/'), "fonts"))
            .Distinct(StringComparer.Ordinal),
    ];

    /// <summary>
    /// The log's folder. Linux keeps what a program writes down about its own
    /// running apart from what somebody made with it, so that one is saved
    /// with the rest of a home folder and the other need not be.
    /// </summary>
    public static string TheLog(Func<string, string?> variable) =>
        Path.Combine(Said(variable, "XDG_STATE_HOME") ?? Path.Combine(Home(variable), ".local", "state"), "DiscWright", "logs");

    /// <summary>What a program can make again at any time.</summary>
    public static string WhatCanBeMadeAgain(Func<string, string?> variable) =>
        Path.Combine(Said(variable, "XDG_CACHE_HOME") ?? Path.Combine(Home(variable), ".cache"), "DiscWright");

    /// <summary>An entry of this person's own in the application menu.</summary>
    public static string InTheMenu(Func<string, string?> variable, string entry) =>
        Path.Combine(Said(variable, "XDG_DATA_HOME") ?? Path.Combine(Home(variable), ".local", "share"), "applications", entry);

    private static string Home(Func<string, string?> variable) =>
        Said(variable, "HOME") ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>A folder a variable names. One that is not whole counts as not set, which is what was agreed.</summary>
    private static string? Said(Func<string, string?> variable, string name) =>
        variable(name) is string folder && IsWhole(folder) ? folder : null;

    private static bool IsWhole(string folder) => folder.StartsWith('/');
}
