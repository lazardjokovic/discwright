namespace DiscWright.Core;

/// <summary>
/// Everything in one folder somebody points at, asked where in it a game is
/// that is not where a project left it.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, on discwright#98, 25 December 2026. Find it... took whatever folder
/// it was given: the empty one the games had been moved out of, because
/// Windows keeps a hidden desktop.ini in it, and the one that holds all the
/// games, which then went on the disc whole as the one that was missing. And
/// with many games moved, each had to be pointed at by itself: "Being able to
/// point to the base of multiple game folders and for DW finding everything
/// that's missing would help".
/// </para>
/// <para>
/// So a folder is looked through once, and every missing game is asked for
/// in it. A GOG download is known by its installer, the same file or another
/// version of the same game, wherever it is and whatever its folder is called
/// now. Anything else is known by the name of the folder it was in, which is
/// all a project keeps of it.
/// </para>
/// </remarks>
public sealed class WhereTheGamesAreNow
{
    private readonly List<(string Folder, string File, AGogInstallerName Named)> _installers = [];
    private readonly Dictionary<string, List<string>> _foldersCalled = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _downloads;
    private readonly StringComparer _asItsFolder;

    /// <param name="folder">Everything in the folder that was pointed at.</param>
    public WhereTheGamesAreNow(FolderListing folder)
    {
        ArgumentNullException.ThrowIfNull(folder);

        _asItsFolder = APath.HowNamesAreToldApartIn(folder.Path);
        _downloads = new(_asItsFolder);

        HashSet<string> seen = new(_asItsFolder);
        string? last = null;

        foreach (ListedFile file in folder.Files.Where(file => !file.IsWindowsOwn))
        {
            string within = FolderPartOf(file.RelativePath);

            if (AGogInstallerName.Of(file.Name) is AGogInstallerName named)
            {
                _installers.Add((within, file.Name, named));
                _downloads.Add(within);
            }

            // A folder's files come one after another, so most are in the
            // folder the last one was in, and a drive holds a great many.
            if (within != last)
            {
                last = within;
                Remember(within, seen);
            }
        }

        // And the folder itself, by the name it has now.
        string own = NameOf(folder.Path);

        if (seen.Count > 0 && own.Length > 0)
        {
            Called(own).Add(string.Empty);
        }
    }

    /// <summary>
    /// Where in the folder a game is, each as a path relative to it, the
    /// likeliest first. The folder itself is an empty path. Nothing when the
    /// game is not in there.
    /// </summary>
    /// <remarks>
    /// The nearest to the top first, because a copy of a game further down is
    /// a backup of it. Never one in a disc DiscWright built: that folder is
    /// emptied when the disc is built again, and the game would be gone from
    /// under the project that names it.
    /// </remarks>
    public IReadOnlyList<string> PlacesFor(AGameNotFound missing)
    {
        ArgumentNullException.ThrowIfNull(missing);

        IEnumerable<(string Folder, bool TheVeryOne)> could = TheInstallerOf(missing) is (string file, AGogInstallerName named)
            ? _installers
                .Where(each => IsTheSame(each.File, each.Named, file, named))
                .Select(each => (each.Folder, string.Equals(each.File, file, StringComparison.OrdinalIgnoreCase)))
            : _foldersCalled.GetValueOrDefault(NameOf(missing.Folder), [])
                .Where(each => missing.Game.WasAGogDownload || !_downloads.Any(download => IsTheSameOrInside(each, download)))
                .Select(each => (each, true));

        return
        [
            .. could
                .Where(each => !each.Folder.Split('\\').Any(Recognisers.GogDownloadRecogniser.IsAFolderDiscsAreBuiltIn))
                .OrderByDescending(each => each.TheVeryOne)
                .ThenBy(each => each.Folder.Length == 0 ? 0 : 1 + each.Folder.Count(letter => letter == '\\'))
                .ThenBy(each => each.Folder, StringComparer.OrdinalIgnoreCase)
                .Select(each => each.Folder)
                .Distinct(_asItsFolder)
        ];
    }

    /// <summary>
    /// Whether a game, as it was read from a folder, is the one that is
    /// missing.
    /// </summary>
    /// <remarks>
    /// Asked after the folder is read, because several installers kept in one
    /// folder are read as one game, the heaviest, and the one that is missing
    /// can be another of them.
    /// </remarks>
    public static bool IsIt(AGameNotFound missing, GameFolder read)
    {
        ArgumentNullException.ThrowIfNull(missing);
        ArgumentNullException.ThrowIfNull(read);

        if (TheInstallerOf(missing) is (string file, AGogInstallerName named))
        {
            return read.Installer is ListedFile installer
                && AGogInstallerName.Of(installer.Name) is AGogInstallerName other
                && IsTheSame(installer.Name, other, file, named);
        }

        return string.Equals(NameOf(read.Path), NameOf(missing.Folder), StringComparison.OrdinalIgnoreCase)
            && (missing.Game.WasAGogDownload || read.Kind != GameKind.GogInstaller);
    }

    /// <summary>
    /// Where the games beside one that was found would be now, had they moved
    /// the way it did.
    /// </summary>
    /// <remarks>
    /// D:\Games\Duke found at E:\Games\Duke says that D:\ is E:\ now, so
    /// D:\Games\Ion is looked for at E:\Games\Ion. What the two paths end
    /// with alike is what did not change; a folder that was renamed as well
    /// has nothing alike, and then it is the folders around the two that say.
    /// </remarks>
    /// <param name="was">Where the found one was.</param>
    /// <param name="now">Where it is now.</param>
    /// <param name="other">Where another missing game was.</param>
    /// <returns>Where that one would be, or nothing when it was not beside it.</returns>
    public static string? HadItMovedTheSame(string was, string now, string other)
    {
        string[] before = Parts(was), after = Parts(now), its = Parts(other);
        int alike = 0;

        while (alike < before.Length - 1
            && alike < after.Length - 1
            && string.Equals(before[^(alike + 1)], after[^(alike + 1)], StringComparison.OrdinalIgnoreCase))
        {
            alike++;
        }

        int kept = before.Length - Math.Max(1, alike);

        if (after.Length < 2
            || its.Length <= kept
            || !its.Take(kept).SequenceEqual(before.Take(kept), StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        // Written as the system it is on now writes it: a project from Windows
        // is opened on Linux too, and the other way round.
        return string.Join(APath.IsFromLinux(now) ? '/' : '\\', [.. after.Take(after.Length - Math.Max(1, alike)), .. its.Skip(kept)]);
    }

    /// <summary>The name of the installer a missing game had, when it was GOG's.</summary>
    private static (string File, AGogInstallerName Named)? TheInstallerOf(AGameNotFound missing) =>
        missing.Game.WasAGogDownload
            && missing.Game.Installer is { Length: > 0 } installer
            && AGogInstallerName.Of(NameOf(installer)) is AGogInstallerName named
            ? (NameOf(installer), named)
            : null;

    /// <summary>The same file, or the same game in another version of its installer.</summary>
    private static bool IsTheSame(string file, AGogInstallerName named, string wanted, AGogInstallerName wantedNamed) =>
        string.Equals(file, wanted, StringComparison.OrdinalIgnoreCase)
            || string.Equals(named.Product, wantedNamed.Product, StringComparison.OrdinalIgnoreCase);

    /// <summary>A folder that holds something, and each one around it, by its name.</summary>
    private void Remember(string within, HashSet<string> seen)
    {
        while (seen.Add(within) && within.Length > 0)
        {
            Called(NameOf(within)).Add(within);
            within = FolderPartOf(within);
        }
    }

    private List<string> Called(string name)
    {
        if (!_foldersCalled.TryGetValue(name, out List<string>? folders))
        {
            _foldersCalled[name] = folders = [];
        }

        return folders;
    }

    private static string[] Parts(string path) =>
        APath.IsFromLinux(path) ? path.TrimEnd('/').Split('/') : path.Replace('/', '\\').TrimEnd('\\').Split('\\');

    private static string NameOf(string path)
    {
        string trimmed = path.TrimEnd('\\', '/');
        string name = trimmed[(trimmed.LastIndexOfAny(['/', '\\']) + 1)..];

        // A drive is not a name a game's folder could have had.
        return name.EndsWith(':') ? string.Empty : name;
    }

    private static string FolderPartOf(string relativePath)
    {
        int slash = relativePath.LastIndexOfAny(['/', '\\']);

        return slash < 0 ? string.Empty : relativePath[..slash].Replace('/', '\\');
    }

    private bool IsTheSameOrInside(string folder, string outer) =>
        outer.Length == 0
            || _asItsFolder.Equals(folder, outer)
            || (folder.Length > outer.Length && folder[outer.Length] == '\\' && _asItsFolder.Equals(folder[..outer.Length], outer));
}
