namespace DiscWright.Core;

/// <summary>
/// Another installer of the same game, kept in the same folder, made into a
/// game of its own beside the first: both under one button of the menu.
/// </summary>
/// <remarks>
/// <para>
/// GOG saves a 32-bit and a 64-bit installer, or an edition and its remaster,
/// into one folder. The folder is read as one game, the heaviest installer,
/// and the others could only be left off or attached as add-ons, which they
/// are not. ShaMana999, 30 December 2026.
/// </para>
/// <para>
/// Each is a <see cref="GameFolder"/> of that same folder with the installer
/// it was chosen for and that installer's parts, so everything that copies,
/// installs or checks a game does it to each as it always did.
/// </para>
/// </remarks>
public static class AVersionOfItsOwn
{
    /// <summary>
    /// The game and each version taken with it, in that order, with what is
    /// attached to each: a DLC built for one version goes with that version.
    /// The game alone, as it came, when no version was taken.
    /// </summary>
    /// <param name="game">The game the folder was read as.</param>
    /// <param name="attached">Everything attached, the versions among it.</param>
    /// <param name="facts">What a file says of itself, for its name.</param>
    public static IReadOnlyList<(GameFolder Game, IReadOnlyList<LeftBehind> AddOns)> Apart(
        GameFolder game, IReadOnlyList<LeftBehind> attached, IFileFacts? facts)
    {
        LeftBehind[] versions = [.. attached.Where(each => each.AsAVersion)];

        if (versions.Length == 0 || game.Installer is not ListedFile installer)
        {
            return [(game, attached)];
        }

        List<GameFolder> all = [game with { InstallerWasChosen = true, Warning = WhatIsMissingOf(installer, game.Files) }];
        all.AddRange(versions.Select(each => Of(game.Path, each.File, each.Parts ?? [], facts)));

        string under = WhatNamesShare.Of([.. all.Select(each => each.Name)]);
        string[] names = NamedApart(all);

        List<LeftBehind>[] theirs = [.. all.Select(_ => new List<LeftBehind>())];

        foreach (LeftBehind each in attached.Where(each => !each.AsAVersion))
        {
            theirs[WhichItGoesWith(each, all)].Add(each);
        }

        return
        [
            .. all.Select((each, at) => (each with { Name = names[at], Under = under }, (IReadOnlyList<LeftBehind>)theirs[at]))
        ];
    }

    /// <summary>
    /// The game a folder is read as when a project remembers which of its
    /// installers was chosen, or nothing when that one is not there.
    /// </summary>
    public static GameFolder? Remembered(GameFolder read, FolderListing folder, string installer, IFileFacts? facts) =>
        folder.AtTheTop.FirstOrDefault(file =>
            string.Equals(System.IO.Path.Combine(folder.Path, file.RelativePath), installer, StringComparison.OrdinalIgnoreCase)
            || string.Equals(file.Name, System.IO.Path.GetFileName(installer), StringComparison.OrdinalIgnoreCase)) is not ListedFile chosen
            ? null
            : string.Equals(chosen.RelativePath, read.Installer?.RelativePath, StringComparison.OrdinalIgnoreCase)
                ? read with { InstallerWasChosen = true, Warning = WhatIsMissingOf(chosen, read.Files) }
                : Of(folder.Path, chosen, AddOn.PartsOf(chosen, folder.AtTheTop), facts);

    private static GameFolder Of(string folder, ListedFile installer, IReadOnlyList<ListedFile> parts, IFileFacts? facts)
    {
        string name = Recognisers.GogDownloadRecogniser.NameOf(facts, folder, installer);

        return new GameFolder(
            folder, GameKind.GogInstaller, name, name, installer, [installer, .. parts], [], WhatIsMissingOf(installer, parts))
        {
            InstallerWasChosen = true
        };
    }

    // The only warning left once somebody has said which installer is which.
    private static string? WhatIsMissingOf(ListedFile installer, IReadOnlyList<ListedFile> files) =>
        Recognisers.GogDownloadRecogniser.WhatIsMissing(AddOn.PartsOf(installer, files));

    private static int WhichItGoesWith(LeftBehind what, List<GameFolder> versions)
    {
        if (AGogInstallerName.Of(what.File.Name) is not { Build: string build } named)
        {
            return 0;
        }

        int at = versions.FindIndex(each =>
            AGogInstallerName.Of(each.Installer!.Name) is AGogInstallerName its
            && string.Equals(its.Build, build, StringComparison.Ordinal)
            && named.IsBuiltOn(its));

        return Math.Max(at, 0);
    }

    /// <summary>
    /// The names, with what tells the installers apart written after any two
    /// that are alike: what is in brackets in the file's name, or the
    /// version, or the build.
    /// </summary>
    private static string[] NamedApart(List<GameFolder> games)
    {
        string[] names = [.. games.Select(each => each.Name)];

        if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count() == names.Length)
        {
            return names;
        }

        AGogInstallerName?[] says = [.. games.Select(each => AGogInstallerName.Of(each.Installer!.Name))];

        foreach (string?[] tells in new string?[][]
        {
            [.. games.Select(each => AGogInstallerName.InTheBracketsOf(each.Installer!.Name) is string inside ? $"({inside})" : null)],
            [.. says.Select(each => each?.Version is string version ? $"(version {version.TrimStart('v')})" : null)],
            [.. says.Select(each => each?.Build is string build ? $"(build {build})" : null)],
        })
        {
            string[] said = [.. names.Select((name, at) => tells[at] is string tell ? $"{name} {tell}" : name)];

            if (said.Distinct(StringComparer.OrdinalIgnoreCase).Count() == said.Length)
            {
                return said;
            }
        }

        return [.. names.Select((name, at) => at == 0 ? name : $"{name} (version {at + 1})")];
    }
}
