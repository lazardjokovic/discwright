using System.Text.RegularExpressions;

namespace DiscWright.Core.Recognisers;

/// <summary>
/// A GOG download: one <c>setup_*.exe</c> at the top of the folder, and the
/// numbered <c>.bin</c> parts that belong to it.
/// </summary>
public sealed partial class GogDownloadRecogniser(IFileFacts facts) : IGameFolderRecogniser
{
    public string Describes => "a GOG download";

    public Outcome<GameFolder>? Recognise(FolderListing folder)
    {
        List<ListedFile> installers =
        [
            .. folder.AtTheTop
                .Where(file => file.Extension == ".exe"
                               && file.Name.StartsWith("setup_", StringComparison.OrdinalIgnoreCase))

                // The game is the installer with the most behind it, and an
                // installer's own size says nearly nothing about that. A big
                // game keeps its data in the numbered parts and its .exe is
                // small, while a DLC with no parts is all .exe, so going by
                // the .exe alone put the DLC on the disc as the game and the
                // game under it as something left behind. Reported against
                // 2.0.4. Anything GOG names as not being the game, a
                // soundtrack or an artbook, goes after everything else
                // however big it is.
                .OrderBy(file => AddOn.LooksLikeOne(file.Name))
                // And after those, anything whose name is another
                // installer's name with more on the end, which is how GOG
                // names a DLC: metro_exodus_-_sams_story beside
                // metro_exodus. Weight alone took a DLC bigger than its
                // game for the game, and nothing else on the files tells
                // the two apart. Not a remaster or another edition, which
                // is a game of its own: of those the larger is the game.
                .ThenBy(file => InstallsOntoAnotherIn(folder, file))
                .ThenByDescending(file => WithItsParts(folder, file))
        ];

        if (installers.Count == 0)
        {
            // Two folders in a project look alike and sit beside each other: the
            // GOG download, and the folder DiscWright writes discs into. The
            // second holds a disc subfolder with the installer one level down.
            // This is claimed rather than passed on, because the next recogniser
            // would accept it as an ordinary folder of game files and put a disc
            // inside a disc.
            // Written out rather than as a ternary: the conversion from Refusal
            // to an Outcome cannot take a null, so a ternary with a null branch
            // makes the compiler pick the conversion and then complain about it.
            if (LooksLikeADiscWeBuilt(folder))
            {
                return Refusals.ThatIsADiscRatherThanADownload(folder);
            }

            return null;
        }

        ListedFile installer = installers[0];

        List<ListedFile> parts = PartsOf(folder, installer);

        string name = NameOf(facts, folder.Path, installer);

        return new GameFolder(
            folder.Path,
            GameKind.GogInstaller,
            ANameCutShort.Whole(name, installer.Name),
            name,
            installer,
            [installer, .. parts],
            [],
            WarningAbout(folder, installers, installer, parts));
    }

    /// <summary>
    /// Whether an installer is named as something built on another installer
    /// in the same folder.
    /// </summary>
    private static bool InstallsOntoAnotherIn(FolderListing folder, ListedFile installer)
    {
        if (AGogInstallerName.Of(installer.Name) is not AGogInstallerName named)
        {
            return false;
        }

        return folder.AtTheTop.Any(other =>
            !ReferenceEquals(other, installer)
            && AGogInstallerName.Of(other.Name) is AGogInstallerName base_
            && named.IsBuiltOn(base_)
            && !named.IsAnEditionOf(base_));
    }

    /// <summary>How much an installer is, with its numbered parts.</summary>
    private static long WithItsParts(FolderListing folder, ListedFile installer) =>
        installer.Bytes + PartsOf(folder, installer).Sum(part => part.Bytes);

    /// <summary>
    /// The numbered parts that belong to one installer, in name order.
    /// </summary>
    /// <remarks>
    /// Parts belong to ONE installer and are named "&lt;installer&gt;-1.bin".
    /// Taking every .bin in the folder swept in the parts of a DLC or of a
    /// second game stored alongside. Matched as plain strings and never as
    /// wildcards, because GOG names are full of brackets and dots that a
    /// pattern would read as syntax.
    /// </remarks>
    private static List<ListedFile> PartsOf(FolderListing folder, ListedFile installer) =>
        AddOn.PartsOf(installer, folder.AtTheTop);

    /// <summary>
    /// Whether an installer sits one level down in a folder this program
    /// names its staging folders: <c>disc</c> for a disc on its own, and
    /// <c>disc D1</c>, <c>disc D2</c> for the discs of a set.
    /// </summary>
    /// <remarks>
    /// Both shapes, because it knew only the first. An output folder holding
    /// a set slipped past to the next recogniser, which took the lot as a
    /// folder of game files, and the window then offered to add every disc
    /// of the set as a game of its own.
    /// </remarks>
    private static bool LooksLikeADiscWeBuilt(FolderListing folder) =>
        folder.Files.Any(file =>
            file.Extension == ".exe"
            && file.Name.StartsWith("setup_", StringComparison.OrdinalIgnoreCase)
            && IsAFolderDiscsAreBuiltIn(FirstPartOf(file.RelativePath)));

    /// <summary>Whether a folder has the name of one DiscWright builds a disc in, and empties to build it again.</summary>
    internal static bool IsAFolderDiscsAreBuiltIn(string name) => AStagingFolder().IsMatch(name);

    private static string FirstPartOf(string relativePath)
    {
        int slash = relativePath.IndexOfAny(['/', (char)92]);

        // No folder at all is not a folder this program named.
        return slash < 0 ? string.Empty : relativePath[..slash];
    }

    /// <summary>
    /// What to call it. The installer's own product name where it has one, and
    /// otherwise the file name tidied up.
    /// </summary>
    internal static string NameOf(IFileFacts? facts, string folder, ListedFile installer)
    {
        string? reported = facts?.ProductNameOf(System.IO.Path.Combine(folder, installer.RelativePath));

        // Inno pads its version strings with trailing spaces, and untrimmed they
        // leak into folder names: "...Edition                    Disc".
        if (!string.IsNullOrWhiteSpace(reported))
        {
            // And with the one encoding mistake undone that other people's
            // installers carry: Windows' own Character Map reports itself as
            // "MicrosoftÂ® WindowsÂ®", and so did the first real set.
            // Then tidied for the menu: "Elder Scrolls - Arena, The" is
            // "The Elder Scrolls - Arena". See NameOnTheMenu.
            return NameOnTheMenu.Tidied(Mojibake.Undone(reported.Trim()));
        }

        // setup_hollow_knight_1.5.12620_(64bit)_(89718) -> Hollow Knight.
        // Cutting at the first number takes the version, the architecture and
        // the build with it. A game with a numeral in its name loses it too,
        // which is why the reported name is preferred when there is one.
        string tidied = installer.NameWithoutExtension;

        if (tidied.StartsWith("setup_", StringComparison.OrdinalIgnoreCase))
        {
            tidied = tidied["setup_".Length..];
        }

        tidied = tidied.Replace('_', ' ');
        tidied = FromTheFirstNumberOnwards().Replace(tidied, string.Empty);

        // Capitalised, because this name is what somebody reads on the menu and
        // on the printed cover, and a file name is all lowercase. v1 leaves it
        // as it finds it, and a disc built from an installer with no version
        // information in it came out saying "hollow knight". Only the fallback
        // is touched: a name the installer reported about itself is its own and
        // is never recapitalised, or "STAR WARS" would come back as "Star Wars".
        return Capitalised(tidied.Trim());
    }

    /// <summary>
    /// First letter of each word up, and nothing else touched.
    /// </summary>
    /// <remarks>
    /// Not <c>ToTitleCase</c>, which also pulls down anything already in
    /// capitals: it turns "II" into "Ii" and "HD" into "Hd", and half the games
    /// worth putting on a disc have a numeral or an initialism in the title.
    /// </remarks>
    private static string Capitalised(string name)
    {
        char[] letters = [.. name];
        bool startOfAWord = true;

        for (int at = 0; at < letters.Length; at++)
        {
            if (startOfAWord && char.IsLower(letters[at]))
            {
                letters[at] = char.ToUpperInvariant(letters[at]);
            }

            startOfAWord = letters[at] is ' ' or '-' or '(' or ':';
        }

        return new string(letters);
    }

    private static string? WarningAbout(
        FolderListing folder,
        List<ListedFile> installers,
        ListedFile chosen,
        List<ListedFile> parts)
    {
        // Several installers in one folder is normal, a base game beside its
        // DLC. Say which was picked, so a wrong guess is visible before a disc
        // is burned rather than after.
        if (WhatIsMissing(parts) is string missing)
        {
            return missing;
        }

        if (installers.Count == 1)
        {
            return null;
        }

        // The largest only when it is. A DLC or a soundtrack can be larger
        // than the game, and was passed over for its name.
        ListedFile largest = installers.MaxBy(file => WithItsParts(folder, file))!;

        return WithItsParts(folder, largest) > WithItsParts(folder, chosen)
            ? $"{installers.Count} installers in this folder, using {chosen.Name}. {largest.Name} is larger, but its name says it goes with a game."
            : $"{installers.Count} installers in this folder, using the largest, {chosen.Name}.";
    }

    /// <summary>What to say of an installer one of whose parts is not there, or nothing.</summary>
    internal static string? WhatIsMissing(IReadOnlyList<ListedFile> parts)
    {
        // A download that stopped early leaves a gap in the numbering. Built, it
        // produces a clean looking ISO that fails only when somebody runs the
        // installer off the burned disc, by which time the disc is spent. Games
        // with no parts at all are normal; only a gap in a sequence is wrong.
        List<int> numbered =
        [
            .. parts
                .Select(part => TrailingNumber().Match(part.NameWithoutExtension))
                .Where(match => match.Success)
                .Select(match => int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture))
                .Distinct()
                .Order()
        ];

        if (numbered.Count > 0)
        {
            int[] missing = [.. Enumerable.Range(1, numbered[^1]).Except(numbered)];

            if (missing.Length > 0)
            {
                return "INCOMPLETE: installer part(s) "
                    + string.Join(", ", missing.Select(number => "-" + number.ToString(System.Globalization.CultureInfo.InvariantCulture)))
                    + " are missing, so the download looks unfinished.";
            }
        }

        return null;
    }

    [GeneratedRegex(@"\s*\d.*$")]
    private static partial Regex FromTheFirstNumberOnwards();

    [GeneratedRegex(@"-(\d+)$")]
    private static partial Regex TrailingNumber();

    /// <summary>
    /// Exactly what the builder calls a staging folder, the same rule
    /// <c>WhatMayBeEmptied</c> keeps for what it may empty.
    /// </summary>
    [GeneratedRegex("^disc( D[0-9]+)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AStagingFolder();
}
