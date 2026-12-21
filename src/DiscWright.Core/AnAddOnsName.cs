namespace DiscWright.Core;

/// <summary>
/// What an add-on is called: what its installer calls itself, when that
/// says which add-on it is, and otherwise the name made from its file.
/// </summary>
/// <remarks>
/// <para>
/// The owner, 21 December 2026, on the two DLC of Metro Exodus, whose
/// buttons read "sams story" and "the two colonels": the files are
/// <c>setup_metro_exodus_-_sams_story_...</c>, a name that has lost its
/// capitals and its apostrophe, and the installers report "Metro Exodus -
/// Sam's Story" and "Metro Exodus - The Two Colonels". The menu takes the
/// game's name off the front, so the buttons read "Sam's Story".
/// </para>
/// <para>
/// <strong>Narrow on purpose</strong>, because what a file reports of itself
/// is often no use. The rule before this was never to look inside at all,
/// see <see cref="AddOn.NameFor"/>, and it stands for everything but this:
/// </para>
/// <list type="bullet">
/// <item><description>
/// Only a file named <c>setup_...</c>. Every GOG patch reports the name of
/// the game it patches, and its file name is what says which update it is.
/// </description></item>
/// <item><description>
/// Not when it reports the game's own name, the one on the list or the one
/// it registers under: that tells nobody which add-on it is.
/// </description></item>
/// <item><description>
/// Not when two add-ons of one game would have the same name. A folder with
/// two builds of one DLC holds two files reporting the same words, and two
/// buttons that read alike cannot be told apart. Their file names differ,
/// by the version, which the menu keeps where two would read alike, so both
/// are called by their files: see <see cref="WithOneMore"/>.
/// </description></item>
/// </list>
/// <para>
/// A project saved before keeps the names it has: this is asked when an
/// add-on is put on the list, not when a project is opened.
/// </para>
/// </remarks>
public static class AnAddOnsName
{
    /// <summary>What to call the add-on this file is.</summary>
    /// <param name="path">The installer, where it is.</param>
    /// <param name="game">The game it goes with.</param>
    /// <param name="facts">What reads a file's own account of itself, or nothing.</param>
    public static string For(string path, GameFolder game, IFileFacts? facts)
    {
        ArgumentNullException.ThrowIfNull(game);

        string file = System.IO.Path.GetFileName(path);
        string fromItsFile = AddOn.NameFor(file);

        if (facts is null || !file.StartsWith("setup_", StringComparison.OrdinalIgnoreCase))
        {
            return fromItsFile;
        }

        string? reported = facts.ProductNameOf(path)?.Trim();

        if (string.IsNullOrEmpty(reported)
            || string.Equals(reported, game.Name.Trim(), StringComparison.OrdinalIgnoreCase)
            || string.Equals(reported, game.MatchName.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return fromItsFile;
        }

        return reported;
    }

    /// <summary>
    /// What a folder held beside its game, each installer told what it would
    /// be called as an add-on. Two that would be called the same are both
    /// left to their files' names.
    /// </summary>
    public static IReadOnlyList<LeftBehind> Among(IReadOnlyList<LeftBehind> left, GameFolder game, IFileFacts facts)
    {
        string?[] called =
        [
            .. left.Select(each =>
                each.Inside is null && each.File.Name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                && For(System.IO.Path.Combine(game.Path, each.File.RelativePath), game, facts) is string name
                && name != AddOn.NameFor(each.File.Name)
                    ? name
                    : null)
        ];

        return
        [
            .. left.Select((each, at) =>
                called[at] is string name && called.Count(other => string.Equals(other, name, StringComparison.OrdinalIgnoreCase)) == 1
                    ? each with { Called = name }
                    : each)
        ];
    }

    /// <summary>
    /// The add-ons on the list with one more, which keeps the name it came
    /// with unless an add-on of its game has that name already. Then both
    /// are called by their files, as two in one folder are.
    /// </summary>
    /// <remarks>
    /// The one already there goes back to its file's name only when the name
    /// it has is the one its installer reports: a name somebody typed is
    /// theirs, and stays.
    /// </remarks>
    public static IReadOnlyList<AddOn> WithOneMore(IReadOnlyList<AddOn> addOns, AddOn joining, IFileFacts? facts)
    {
        bool Clashes(AddOn other) =>
            other.BelongsTo == joining.BelongsTo
            && string.Equals(other.Name, joining.Name, StringComparison.OrdinalIgnoreCase);

        if (!addOns.Any(Clashes))
        {
            return [.. addOns, joining];
        }

        return
        [
            .. addOns.Select(other =>
                Clashes(other) && string.Equals(facts?.ProductNameOf(other.Path)?.Trim(), other.Name, StringComparison.Ordinal)
                    ? other with { Name = AddOn.NameFor(other.Path) }
                    : other),
            joining with { Name = AddOn.NameFor(joining.Path) }
        ];
    }
}
