using DiscWright.Core.Recognisers;

namespace DiscWright.Core;

/// <summary>
/// What a folder of GOG downloads holds besides them, so that none of it is
/// left out without a word.
/// </summary>
/// <remarks>
/// <para>
/// A folder where somebody keeps their games was taken apart by its GOG
/// installers alone. "That folder holds 3 games", it said, added three, and
/// never mentioned the fourth beside them, a game that is only files. Found on
/// 25 December 2026, while going through xniwo's comment on discwright#98.
/// </para>
/// <para>
/// <strong>It names, and guesses nothing.</strong> A folder with a program in
/// it can be a game, a tool or somebody's printer driver, and nothing in it
/// says which, so the window asks about those. One without a program is no
/// game, and is only named.
/// </para>
/// </remarks>
/// <param name="WithAProgram">
/// The folders with a program in them that could be a game's, relative to the
/// folder, in its own order.
/// </param>
/// <param name="NoGames">
/// Everything else beside the games, in the words the window says it: a folder
/// by its name, and files that sit with games further down by how many there
/// are. What sits loose in the folder itself is not here: that goes on the disc.
/// </param>
public sealed record WhatIsBesideTheGames(IReadOnlyList<string> WithAProgram, IReadOnlyList<string> NoGames)
{
    /// <summary>
    /// What Windows keeps at the top of a drive. Somebody who keeps their games
    /// there points at the drive, and none of these is theirs to be told about.
    /// </summary>
    private static readonly HashSet<string> OfTheDrive = new(StringComparer.OrdinalIgnoreCase)
    {
        "$RECYCLE.BIN", "$WinREAgent", "$SysReset", "$GetCurrent", "$Windows.~BT", "$Windows.~WS", "Config.Msi",
        "Documents and Settings", "MSOCache", "PerfLogs", "Program Files", "Program Files (x86)", "ProgramData",
        "Recovery", "RECYCLER", "System Volume Information", "Users", "Windows", "Windows.old"
    };

    /// <param name="folder">Everything in the folder somebody pointed at.</param>
    /// <param name="games">The GOG downloads in it, from <see cref="GamesInside.Of"/>.</param>
    public static WhatIsBesideTheGames In(FolderListing folder, IReadOnlyList<string> games)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(games);

        HashSet<string> downloads = new(games.Select(Backwards), StringComparer.OrdinalIgnoreCase);
        HashSet<string> around = new(StringComparer.OrdinalIgnoreCase) { string.Empty };

        foreach (string game in downloads)
        {
            for (int slash = game.IndexOf('\\', StringComparison.Ordinal); slash > 0; slash = game.IndexOf('\\', slash + 1))
            {
                around.Add(game[..slash]);
            }
        }

        bool isADrive = APath.GetPathRoot(folder.Path) is { Length: > 0 } root
            && string.Equals(root.TrimEnd('\\', '/'), folder.Path.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);

        Dictionary<string, bool> folders = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> loose = new(StringComparer.OrdinalIgnoreCase);
        string? last = null;
        string? its = null;

        foreach (ListedFile file in folder.Files.Where(file => !file.IsWindowsOwn))
        {
            string path = Backwards(file.RelativePath);
            int end = path.LastIndexOf('\\');
            string within = end < 0 ? string.Empty : path[..end];

            // A folder's files come one after another, and a drive holds a
            // great many of them.
            if (within != last)
            {
                last = within;
                its = TheFolderBeside(within, around, downloads);
            }

            if (its is null)
            {
                if (within.Length > 0 && around.Contains(within))
                {
                    loose[within] = loose.GetValueOrDefault(within) + 1;
                }

                continue;
            }

            if (isADrive && OfTheDrive.Contains(its))
            {
                continue;
            }

            folders[its] = folders.GetValueOrDefault(its) || CouldBeAGame(file, path[its.Length..]);
        }

        return new WhatIsBesideTheGames(
            [.. folders.Where(each => each.Value).Select(each => each.Key).Order(TheOrderOfAFolder.Same)],
            [
                .. Called([.. folders.Where(each => !each.Value).Select(each => each.Key).Order(TheOrderOfAFolder.Same)]),
                .. loose
                    .OrderBy(each => each.Key, TheOrderOfAFolder.Same)
                    .Select(each => (each.Value == 1 ? "the file" : $"the {each.Value} files") + " in " + each.Key)
            ]);
    }

    /// <summary>
    /// What to call folders inside another: each by its own name, or by the
    /// way to it as well when two of them have the same one.
    /// </summary>
    public static IReadOnlyList<string> Called(IReadOnlyList<string> folders)
    {
        ILookup<string, string> named = folders.ToLookup(LastOf, StringComparer.OrdinalIgnoreCase);

        return [.. folders.Select(each => named[LastOf(each)].Skip(1).Any() ? each : LastOf(each))];

        static string LastOf(string folder) => folder[(folder.LastIndexOf('\\') + 1)..];
    }

    /// <summary>
    /// The outermost folder a file is in that neither holds a download nor is
    /// in one, or nothing when there is none.
    /// </summary>
    private static string? TheFolderBeside(string within, HashSet<string> around, HashSet<string> downloads)
    {
        for (int slash = within.IndexOf('\\', StringComparison.Ordinal); within.Length > 0; slash = within.IndexOf('\\', slash + 1))
        {
            string outer = slash < 0 ? within : within[..slash];

            if (downloads.Contains(outer))
            {
                return null;
            }

            if (!around.Contains(outer))
            {
                return outer;
            }

            if (slash < 0)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// A program, and not one that is known to be something else: a patch, a
    /// soundtrack's installer, or a game on a disc DiscWright built, which is
    /// a copy, in a folder that is emptied when the disc is built again.
    /// </summary>
    private static bool CouldBeAGame(ListedFile file, string path) =>
        (file.Extension == ".exe" && GameFilesRecogniser.IsPlausiblyTheGame(file) || AnInstallerFromAnotherShop.IsAWindowsInstaller(file))
            && !AddOn.LooksLikeOne(file.Name)
            && !path.Split('\\')[..^1].Any(GogDownloadRecogniser.IsAFolderDiscsAreBuiltIn);

    private static string Backwards(string path) => path.Replace('/', '\\');
}

/// <summary>
/// The order folders inside another are named and added in: the nearest to the
/// top first, and by name.
/// </summary>
public sealed class TheOrderOfAFolder : IComparer<string>
{
    public static TheOrderOfAFolder Same { get; } = new();

    public int Compare(string? x, string? y)
    {
        int nearer = Depth(x).CompareTo(Depth(y));

        return nearer != 0 ? nearer : StringComparer.OrdinalIgnoreCase.Compare(x, y);
    }

    private static int Depth(string? folder) => folder?.Count(character => character is '/' or '\\') ?? 0;
}
