using DiscWright.Core.Video;

namespace DiscWright.Core;

/// <summary>What a look at every file of a disc found.</summary>
/// <param name="Looked">How many files and folders were looked at.</param>
/// <param name="Gone">What is not where it was, each in words, in the order of the window.</param>
/// <param name="Changed">What is there and is another size than when it was added.</param>
public sealed record WhatIsStillThere(int Looked, IReadOnlyList<string> Gone, IReadOnlyList<string> Changed)
{
    /// <summary>How many are named before the rest are only counted.</summary>
    public const int Named = 3;

    /// <summary>
    /// Looks at everything a disc would be made of, one file at a time.
    /// </summary>
    /// <remarks>
    /// <para>
    /// xniwo, discwright#98, asked for a way to be sure, before a long build,
    /// that nothing has been moved or deleted since it was added. A build
    /// finds that out as well, and only when it comes to the file, which on a
    /// full disc is an hour in.
    /// </para>
    /// <para>
    /// A game whose folder has gone is one thing that has gone, and not each
    /// of its ten thousand files.
    /// </para>
    /// </remarks>
    /// <param name="project">The disc as it stands.</param>
    /// <param name="fileThere">Whether a file is there.</param>
    /// <param name="folderThere">Whether a folder is.</param>
    /// <param name="howBig">The size of a file that is there.</param>
    /// <param name="far">Told how many have been looked at, after each.</param>
    /// <param name="stop">Stops it.</param>
    public static WhatIsStillThere On(
        DiscProject project,
        Func<string, bool> fileThere,
        Func<string, bool> folderThere,
        Func<string, long> howBig,
        Action<int>? far = null,
        CancellationToken stop = default)
    {
        List<string> gone = [];
        List<string> changed = [];
        int looked = 0;

        foreach ((GameFolder game, int at) in project.Games.Select((game, at) => (game, at)))
        {
            if (!folderThere(game.Path))
            {
                gone.Add("all of " + game.Name);
                Another();
            }
            else
            {
                foreach (ListedFile file in game.Files)
                {
                    See(file.Name + " of " + game.Name, APath.Combine(game.Path, file.RelativePath.Replace('/', '\\')), file.Bytes);
                }
            }

            foreach (AddOn addOn in (project.AddOns ?? []).Where(addOn => addOn.BelongsTo == at))
            {
                string called = addOn.Name + " for " + game.Name;

                // With parts, what it weighs is all of them together, so its
                // own size is not known and only the parts' are compared.
                See(called, addOn.Path, addOn.PartsOrNone.Count == 0 ? addOn.Bytes : null);

                foreach (AddOnPart part in addOn.PartsOrNone.Where(part => !part.Path.Equals(addOn.Path, StringComparison.OrdinalIgnoreCase)))
                {
                    See(NameOf(part.Path) + " of " + called, part.Path, part.Bytes);
                }
            }

            foreach (GameExtra own in game.OwnOrNone)
            {
                See(NameOf(own.Path) + " of " + game.Name, own.Path, null);
            }
        }

        foreach ((string what, string? path) in OfTheDisc(project))
        {
            if (!string.IsNullOrEmpty(path))
            {
                See("the " + what + ", " + NameOf(path), path, null);
            }
        }

        return new WhatIsStillThere(looked, gone, changed);

        void See(string what, string path, long? bytes)
        {
            if (fileThere(path))
            {
                if (bytes is long was && howBig(path) != was)
                {
                    changed.Add(what);
                }
            }
            else if (!folderThere(path))
            {
                gone.Add(what);
            }

            Another();
        }

        void Another()
        {
            looked++;
            far?.Invoke(looked);
            stop.ThrowIfCancellationRequested();
        }
    }

    /// <summary>What was chosen for the disc itself, in the order the window lists it.</summary>
    private static IEnumerable<(string What, string? Path)> OfTheDisc(DiscProject project) =>
    [
        ("disc icon", project.Artwork?.IconPath),
        ("menu background", project.Artwork?.BackgroundPath),
        ("menu font", project.Artwork?.MenuFontPath),
        .. (project.Options.Design?.Tidied().Files ?? []).Select(file => (AVideoForTheMenu.IsOne(file) ? "menu's video" : "menu's picture", (string?)file)),
        ("music", project.Extras?.MusicPath),
        ("menu's moving sound", project.Extras?.MoveSoundPath),
        ("menu's pressing sound", project.Extras?.PressSoundPath),
        ("manual", project.Extras?.ManualPath),
        ("extras folder", project.Extras?.ExtrasFolderPath),
        .. (project.Extras?.Loose ?? []).Select(loose => ("extra", (string?)loose)),
        ("cover", project.Artwork?.CoverPath),
        ("disc face", project.Artwork?.DiscFacePath)
    ];

    private static string NameOf(string path) => APath.GetFileName(path.TrimEnd('\\', '/'));

    /// <summary>Whether everything is there as it was.</summary>
    public bool IsAllWell => Gone.Count == 0 && Changed.Count == 0;

    /// <summary>What was found, in a sentence or two.</summary>
    public string InWords() =>
        IsAllWell
            ? "Everything is still there. " + Many(Looked, "file") + (Looked == 1 ? " was" : " were") + " looked at."
            : string.Join(" ", new[]
            {
                Gone.Count == 0 ? null : Many(Gone.Count, "thing") + (Gone.Count == 1 ? " is" : " are") + " not there any more: " + TheFirstOf(Gone) + ".",
                Changed.Count == 0 ? null : Many(Changed.Count, "file") + (Changed.Count == 1 ? " is" : " are")
                    + " another size than when added: " + TheFirstOf(Changed) + ". Take the game off and add it again, so the disc is planned for what is there now.",
                Gone.Count > Named || Changed.Count > Named ? "The log names them all." : null
            }.Where(each => each is not null));

    private static string Many(int many, string what) =>
        many.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " " + what + (many == 1 ? "" : "s");

    private static string TheFirstOf(IReadOnlyList<string> all) =>
        all.Count <= Named
            ? all.Count == 1 ? all[0] : string.Join(", ", all.Take(all.Count - 1)) + " and " + all[^1]
            : string.Join(", ", all.Take(Named)) + " and " + (all.Count - Named).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " more";
}
