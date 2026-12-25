using System.Globalization;
using System.Text.RegularExpressions;

namespace DiscWright.Core;

/// <summary>
/// A patch with no installer: a folder of files copied over a game that is a
/// folder of files itself, which is how a patch comes for a game that is not
/// from GOG.
/// </summary>
/// <remarks>
/// <para>
/// It is an add-on like any other, so it is ticked, moved, renamed, saved and
/// opened again as one. What is different is that its <see cref="AddOn.Path"/>
/// is a folder and its parts are every file under it, each keeping its place.
/// </para>
/// <para>
/// <strong>Where the files belong is found and not assumed.</strong> A patch
/// is often packed inside a folder named after the game, and copied over as it
/// stood that made a second game inside the first and changed nothing. So the
/// folder whose files match the most of the game's own is the one that is
/// taken.
/// </para>
/// </remarks>
public static partial class APatchOfFiles
{
    /// <summary>
    /// Whether a game can take one: it is a folder of files, which the menu
    /// copies onto the machine itself and so knows where it went and may
    /// write there.
    /// </summary>
    public static bool CanGoOn(GameFolder game)
    {
        ArgumentNullException.ThrowIfNull(game);

        return game.Kind is GameKind.FilesWithLauncher or GameKind.FilesOnly;
    }

    /// <summary>The patch in a folder, or why there is none in it.</summary>
    /// <param name="at">Which game it is for, from nought.</param>
    public static Outcome<AddOn> From(string folder, int at, GameFolder game, IFileSystem files)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(files);

        string whole = folder.TrimEnd('\\', '/');

        // The game's own folder, or one with the game somewhere inside it,
        // would copy the game over itself and call that an update.
        if (IsTheSameOrInside(game.Path, whole))
        {
            return new Outcome<AddOn>.No(Refusals.APatchThatIsTheGame(whole, game.Name));
        }

        AddOn? found = Read(whole, at, game, files);

        return found is null
            ? new Outcome<AddOn>.No(Refusals.APatchWithNoFiles(whole))
            : new Outcome<AddOn>.Ok(found);
    }

    /// <summary>
    /// The patch in a folder a project file names, under the name it was
    /// given, or nothing when no file is in it any more.
    /// </summary>
    public static AddOn? Again(string folder, string? name, int at, GameFolder game, IFileSystem files)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(files);

        AddOn? found = Read(folder, at, game, files);

        return found is not null && !string.IsNullOrEmpty(name) ? found with { Name = name } : found;
    }

    private static AddOn? Read(string folder, int at, GameFolder game, IFileSystem files)
    {
        ListedFile[] all = [.. files.List(folder).Files.Where(file => !IsWindowsOwn(file.Name))];

        if (all.Length == 0)
        {
            return null;
        }

        string from = WhereItsFilesBegin(all, game);

        return new AddOn(
            at,
            folder,
            NameFor(folder),
            0,
            [
                .. all
                    .Where(file => from.Length == 0 || file.RelativePath.StartsWith(from, StringComparison.OrdinalIgnoreCase))
                    .Select(file => new AddOnPart(System.IO.Path.Combine(folder, file.RelativePath), file.Bytes)
                    {
                        GoesTo = file.RelativePath[from.Length..]
                    })
            ])
        {
            IsFiles = true
        };
    }

    /// <summary>
    /// The folder inside a patch whose files are laid out as the game's are:
    /// nothing for the patch's own folder, or a path ending in a separator.
    /// </summary>
    /// <remarks>
    /// The one with the most files the game has too, and the outermost of
    /// those that tie. When no file is the game's anywhere, a patch that adds
    /// and replaces nothing, the patch's own folder: nothing says better.
    /// </remarks>
    public static string WhereItsFilesBegin(IReadOnlyCollection<ListedFile> patch, GameFolder game)
    {
        ArgumentNullException.ThrowIfNull(patch);
        ArgumentNullException.ThrowIfNull(game);

        HashSet<string> its = new(game.Files.Select(file => Plainly(file.RelativePath)), StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> replaces = new(StringComparer.OrdinalIgnoreCase);

        foreach (ListedFile file in patch)
        {
            string path = Plainly(file.RelativePath);

            for (int from = 0; from >= 0;)
            {
                if (its.Contains(path[from..]))
                {
                    replaces[path[..from]] = replaces.GetValueOrDefault(path[..from]) + 1;
                }

                int next = path.IndexOf('\\', from);
                from = next < 0 ? -1 : next + 1;
            }
        }

        return replaces
            .OrderByDescending(each => each.Value)
            .ThenBy(each => each.Key.Length)
            .Select(each => each.Key)
            .FirstOrDefault(string.Empty);
    }

    /// <summary>How many of its files the game has already, and how many it adds.</summary>
    public static (int Replaces, int Adds) WhatItDoes(AddOn patch, GameFolder game)
    {
        ArgumentNullException.ThrowIfNull(patch);
        ArgumentNullException.ThrowIfNull(game);

        HashSet<string> its = new(game.Files.Select(file => Plainly(file.RelativePath)), StringComparer.OrdinalIgnoreCase);
        int replaces = patch.PartsOrNone.Count(part => part.GoesTo is string to && its.Contains(Plainly(to)));

        return (replaces, patch.PartsOrNone.Count - replaces);
    }

    /// <summary>What it does, in the words its row says when pointed at.</summary>
    public static string WhatItDoesSays(AddOn patch, GameFolder game)
    {
        (int replaces, int adds) = WhatItDoes(patch, game);

        return (replaces, adds) switch
        {
            (0, _) => $"Adds {Files(adds)} to the game and replaces none. Is this the folder with the patch's files?",
            (_, 0) => $"Replaces {Files(replaces)} of the game.",
            _ => $"Replaces {Files(replaces)} of the game and adds {adds.ToString("N0", CultureInfo.CurrentCulture)}."
        };
    }

    private static string Files(int many) =>
        many == 1 ? "1 file" : many.ToString("N0", CultureInfo.CurrentCulture) + " files";

    /// <summary>
    /// What to call it: its folder's name whole. A folder has no extension,
    /// and read as a file's the ".2" of "Patch 1.2" was one.
    /// </summary>
    public static string NameFor(string folder)
    {
        string name = RunsOfSpace().Replace(
            System.IO.Path.GetFileName(folder.TrimEnd('\\', '/')).Replace('_', ' '), " ").Trim();

        return name.Length == 0 ? "Patch" : name;
    }

    /// <summary>
    /// The game's add-ons with one more patch of files, put before the first
    /// one that goes to a later version, so that they run in their order
    /// whatever order they were added in. After the rest where the names do
    /// not say, and nothing that is there already moves.
    /// </summary>
    public static IReadOnlyList<AddOn> WithOneMore(IReadOnlyList<AddOn> addOns, AddOn patch)
    {
        ArgumentNullException.ThrowIfNull(addOns);
        ArgumentNullException.ThrowIfNull(patch);

        List<AddOn> now = [.. addOns];
        int[] its = TheVersionIn(patch.Name);
        int before = its.Length == 0
            ? -1
            : now.FindIndex(other => other.IsFiles
                && other.BelongsTo == patch.BelongsTo
                && TheVersionIn(other.Name) is { Length: > 0 } theirs
                && IsEarlier(its, theirs));

        if (before < 0)
        {
            now.Add(patch);
        }
        else
        {
            now.Insert(before, patch);
        }

        return now;
    }

    /// <summary>
    /// The version a patch goes to, out of its name: the last number with a
    /// dot in it, "1.2" of "Patch 1.1 to 1.2". None when there is none.
    /// </summary>
    private static int[] TheVersionIn(string name) =>
        AVersion().Matches(name).LastOrDefault() is Match last
            ? [.. last.Value.Split('.').Select(part => int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : int.MaxValue)]
            : [];

    private static bool IsEarlier(int[] one, int[] other)
    {
        for (int at = 0; at < Math.Max(one.Length, other.Length); at++)
        {
            int a = at < one.Length ? one[at] : 0;
            int b = at < other.Length ? other[at] : 0;

            if (a != b)
            {
                return a < b;
            }
        }

        return false;
    }

    /// <summary>
    /// The folder each of a game's patches goes in on the disc, inside its
    /// Add-ons: its place among them and its name.
    /// </summary>
    /// <remarks>
    /// The number keeps two folders both called "patch" apart, which is what
    /// patches unpacked one beside the other are called, and says the order to
    /// somebody copying them by hand.
    /// </remarks>
    public static string FolderFor(IEnumerable<AddOn> itsGames, AddOn patch)
    {
        ArgumentNullException.ThrowIfNull(itsGames);
        ArgumentNullException.ThrowIfNull(patch);

        int place = 1 + itsGames.Where(addOn => addOn.IsFiles).TakeWhile(addOn => !ReferenceEquals(addOn, patch) && addOn != patch).Count();

        return place.ToString(CultureInfo.InvariantCulture) + " - " + OnTheDisc.AsAFolder(patch.Name);
    }

    /// <summary>What Windows and the Mac leave in a folder, which is no part of any patch.</summary>
    private static bool IsWindowsOwn(string name) =>
        name.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase)
        || name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)
        || name.Equals(".DS_Store", StringComparison.OrdinalIgnoreCase);

    private static string Plainly(string path) => path.Replace('/', '\\');

    private static bool IsTheSameOrInside(string path, string folder)
    {
        string here = Plainly(path).TrimEnd('\\') + "\\";

        return here.StartsWith(Plainly(folder) + "\\", StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(@"\d+(\.\d+)+")]
    private static partial Regex AVersion();

    [GeneratedRegex(@"\s+")]
    private static partial Regex RunsOfSpace();
}
