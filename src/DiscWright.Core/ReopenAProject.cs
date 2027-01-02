namespace DiscWright.Core;

/// <summary>
/// Turns what a project file says back into a disc that could be built.
/// </summary>
/// <remarks>
/// <para>
/// The file holds paths. The games behind them are read again, which is the
/// only way to know they are still there, still the same size, and still the
/// same game. <strong>It is also how a project repairs itself</strong>: a name
/// that was wrong in an older file is replaced by the one the folder gives now.
/// </para>
/// <para>
/// A folder that has gone is not a failure. It is the commonest thing that
/// happens to a project a year later, and the answer is to say which ones and
/// open the rest, rather than refuse the whole disc over one game somebody
/// moved.
/// </para>
/// </remarks>
public static class ReopenAProject
{
    public static Reopened From(
        OpenedProject opened,
        GameFolderReader reader,
        IFileSystem files,
        Func<string, long> howBigIs)
    {
        List<GameFolder> games = [];
        List<AddOn> addOns = [];
        List<string> gone = [];
        List<Refusal> trouble = [];

        // What belongs to a game that came back and was not there itself,
        // kept so a save can write it back.
        List<KeptThoughGone> stillNamed = [];

        // The games whose folders were not there, by the entry they were,
        // kept whole with their add-ons so a save can write them back.
        SortedDictionary<int, (ProjectEntry Game, List<ProjectEntry> AddOns, Refusal? CannotBeRead)> notFound = [];

        // Which game each entry became, so that an add-on can be pointed back
        // at it. The file counts entries, including the add-ons themselves;
        // a disc counts games. They are not the same number as soon as an
        // add-on sits anywhere but last.
        Dictionary<int, int> whichGame = [];

        for (int at = 0; at < opened.Entries.Count; at++)
        {
            ProjectEntry entry = opened.Entries[at];

            if (entry.IsAnAddOn)
            {
                continue;
            }

            if (!files.FolderExists(entry.Folder))
            {
                gone.Add(entry.Folder);
                notFound[at] = (entry, [], null);
                continue;
            }

            FolderListing listing = files.List(entry.Folder);

            switch (reader.Read(listing))
            {
                case Outcome<GameFolder>.Ok(GameFolder found):
                    // One of several installers in its folder: that one, and
                    // not the heaviest, which is another version of it. Gone
                    // from there, the game is, whatever else the folder holds.
                    if (entry.InstallerWasChosen && entry.Installer is string chosen)
                    {
                        if (AVersionOfItsOwn.Remembered(found, listing, chosen, reader.Facts) is not GameFolder remembered)
                        {
                            gone.Add(chosen);
                            notFound[at] = (entry, [], null);
                            break;
                        }

                        found = remembered;
                    }
                    else if (entry.Installer is string was
                        && AVersionOfItsOwn.TheEditionItWas(found, listing, was, reader.Facts) is GameFolder before)
                    {
                        found = before;
                    }

                    whichGame[at] = games.Count;

                    // The name the file remembers wins, because somebody may
                    // have typed it. The match name does not: an older file
                    // has none, and the one found by reading the folder is the
                    // registered one.
                    // Its own manual and extras come back if they are still
                    // where they were, and are named as gone if not, the same
                    // as a game folder that moved.
                    List<GameExtra> own = [];

                    foreach (GameExtra each in entry.OwnOrNone)
                    {
                        if (files.FolderExists(each.Path))
                        {
                            FolderListing inside = files.List(each.Path);

                            own.Add(each with
                            {
                                Bytes = inside.Files.Sum(file => file.Bytes),
                                Files = inside.Files.Count
                            });
                        }
                        else if (files.FileExists(each.Path))
                        {
                            own.Add(each with { Bytes = howBigIs(each.Path) });
                        }
                        else
                        {
                            gone.Add(each.Path);
                            stillNamed.Add(new KeptThoughGone(found.Path, Own: each).For(found));
                        }
                    }

                    found = found with { Own = own.Count > 0 ? own : null, Under = entry.Under };

                    // Reading the folder never finds another shop's installer:
                    // somebody said which file it is, and the file remembers.
                    if (AnInstallerFromAnotherShop.TheOneRemembered(entry, found) is ListedFile installs)
                    {
                        found = found.InstalledBy(installs);
                    }

                    found = WithWhatWasOnAndOff(found, entry, listing, gone, stillNamed);

                    // Only one that could still start it. Without it the
                    // window says nobody has said which, as it does for a new
                    // game.
                    if (found.LauncherCandidates.FirstOrDefault(file => string.Equals(
                            file.RelativePath, entry.StartedBy, StringComparison.OrdinalIgnoreCase)) is ListedFile starts)
                    {
                        found = found with { LauncherCandidates = [starts] };
                    }

                    games.Add(entry.Name is string named && named.Length > 0
                        ? found with { Name = named }
                        : found);
                    break;

                // Kept as one that is not there is, and for the same reason:
                // counted in a sentence alone, it was gone from the project
                // at the next save, over a folder that may only have been
                // emptied for a moment or be one Windows will not open.
                case Outcome<GameFolder>.No refused:
                    trouble.Add(refused.Refusal);
                    notFound[at] = (entry, [], refused.Refusal);
                    break;
            }
        }

        foreach (ProjectEntry entry in opened.Entries.Where(each => each.IsAnAddOn))
        {
            if (entry.Installer is not string installer || installer.Length == 0)
            {
                continue;
            }

            if (!whichGame.TryGetValue(entry.BelongsTo, out int belongsTo))
            {
                // The game it was attached to did not come back, so neither
                // does it. An add-on with no game is a button that does
                // nothing, which is the thing the window asks about. It stays
                // with its game, if that game is kept as not found, and comes
                // back with it.
                gone.Add(installer);

                if (notFound.TryGetValue(entry.BelongsTo, out var itsGame))
                {
                    itsGame.AddOns.Add(entry);
                }

                continue;
            }

            // A patch made of files is a folder, read again as it is now.
            if (files.FolderExists(installer)
                && APatchOfFiles.CanGoOn(games[belongsTo])
                && APatchOfFiles.Again(installer, entry.Name, belongsTo, games[belongsTo], files) is AddOn patch)
            {
                addOns.Add(patch);
                continue;
            }

            // Its game came back and it did not: named as gone, the same as a
            // game's own manual that moved. Attached, it was a button on the
            // disc with nothing behind it, sized at nothing, found on
            // 13 December 2026 while building Find it....
            if (!files.FileExists(installer))
            {
                gone.Add(installer);
                stillNamed.Add(new KeptThoughGone(games[belongsTo].Path, AddOn: entry).For(games[belongsTo]));
                continue;
            }

            addOns.Add(new AddOn(
                belongsTo,
                installer,
                entry.Name is string named && named.Length > 0 ? named : AddOn.NameFor(installer),
                howBigIs(installer),
                AddOn.PartsBeside(installer, files)));
        }

        // A project saved by 2.0.4 or older could hold an installer's parts
        // as add-ons of their own, or as the game's extras, because that is
        // what its dialog offered. The installer carries them now, and a part
        // written twice is two files wanting one name in Add-ons.
        addOns = [.. addOns.Where(addOn => !addOns.Any(other =>
            other.BelongsTo == addOn.BelongsTo && Carries(other, addOn.Path)))];

        // And one that is a file of its own game is the game. 2.0.4 could
        // take a DLC for the game and save the real installer as its add-on;
        // the folder read again finds the real one, and attaching it to
        // itself would put the game on its own disc twice.
        addOns = [.. addOns.Where(addOn => !games[addOn.BelongsTo].Files.Any(file => string.Equals(
            System.IO.Path.Combine(games[addOn.BelongsTo].Path, file.RelativePath),
            addOn.Path,
            StringComparison.OrdinalIgnoreCase)))];

        for (int at = 0; at < games.Count; at++)
        {
            if (games[at].Own is not { } own)
            {
                continue;
            }

            GameExtra[] kept =
            [
                .. own.Where(each => !addOns.Any(addOn => addOn.BelongsTo == at && Carries(addOn, each.Path)))
            ];

            if (kept.Length != own.Count)
            {
                games[at] = games[at] with { Own = kept.Length > 0 ? kept : null };
            }
        }

        DiscProject project = new(
            opened.Label,
            games,
            opened.Options,
            Artwork: new DiscArtwork(
                opened.Artwork.IconPath,
                opened.Artwork.BackgroundPath,
                opened.Artwork.BackgroundAsItIs,
                opened.Artwork.CoverPath,
                opened.Artwork.DiscFacePath,
                opened.Artwork.BackgroundColour)
                .Fitting(opened.Artwork.HowItFits)
                .Keeping(opened.Artwork.BackgroundPath is null ? null : opened.Artwork.BackgroundKept)
                with
                {
                    MenuFontPath = string.IsNullOrWhiteSpace(opened.Artwork.MenuFontPath) ? null : opened.Artwork.MenuFontPath,
                    Flipped = opened.Artwork.BackgroundPath is null ? BackgroundFlip.None : opened.Artwork.BackgroundFlipped,
                },
            Extras: new DiscExtras(
                opened.ManualPath,
                opened.ExtrasFolderPath,
                opened.LooseExtras,
                opened.MusicPath,
                opened.MoveSoundPath,
                opened.PressSoundPath),
            AddOns: addOns);

        return new Reopened(project, opened.Medium, opened.OutputFolder, gone, trouble)
        {
            NotFound =
            [
                .. notFound.Select(each => new AGameNotFound(each.Value.Game, each.Value.AddOns)
                {
                    CannotBeRead = each.Value.CannotBeRead,
                    After = [.. opened.Entries.Take(each.Key).Where(entry => !entry.IsAnAddOn).Select(entry => entry.Folder)]
                })
            ],
            Kept = stillNamed
        };
    }

    /// <summary>
    /// A game that was not found, read again from the folder somebody says it
    /// is in now.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The answer to Find it... under the list. Read the same way as opening
    /// reads every game, so a folder found again is exactly what opening the
    /// project would have made of it there: the name the file kept, its own
    /// manual and extras, and its add-ons.
    /// </para>
    /// <para>
    /// <strong>What was inside the old folder is looked for inside the new
    /// one</strong>, because a game folder moves whole: a patch at
    /// <c>D:\Games\X\patch.exe</c> is looked for at <c>E:\X\patch.exe</c>
    /// once X is found at <c>E:\X</c>. Anything kept outside it is looked
    /// for where it was. What is still not there is named, not refused, the
    /// same as opening does.
    /// </para>
    /// </remarks>
    public static Outcome<AGameFoundAgain> FoundAgain(
        AGameNotFound missing,
        string folder,
        GameFolderReader reader,
        IFileSystem files,
        Func<string, long> howBigIs)
    {
        ArgumentNullException.ThrowIfNull(missing);

        string was = missing.Folder.TrimEnd('\\', '/');

        string Moved(string path) =>
            path.StartsWith(was + "\\", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(was + "/", StringComparison.OrdinalIgnoreCase)
                ? System.IO.Path.Combine(folder, path[(was.Length + 1)..])
                : path;

        ProjectEntry game = missing.Game with
        {
            Folder = folder,
            Installer = missing.Game.Installer is string installer ? Moved(installer) : null,
            Own = missing.Game.Own is { } own ? [.. own.Select(each => each with { Path = Moved(each.Path) })] : null
        };

        ProjectEntry[] addOns =
        [
            .. missing.AddOns.Select(addOn => addOn with
            {
                Folder = Moved(addOn.Folder),
                Installer = addOn.Installer is string installer ? Moved(installer) : null,
                BelongsTo = 0
            })
        ];

        // An add-on whose installer is not beside the game either is named in
        // what is still gone, by opening itself, rather than attached.
        OpenedProject one = new(
            TheProjectAsJson.Version,
            null,
            "",
            [game, .. addOns],
            new DiscOptions(),
            "",
            null,
            null,
            null,
            [],
            null,
            new ProjectArtwork(null, false, null, false, null, null));

        Reopened back = From(one, reader, files, howBigIs);

        if (back.Trouble.Count > 0)
        {
            return new Outcome<AGameFoundAgain>.No(back.Trouble[0]);
        }

        if (back.Project.Games.Count == 0)
        {
            return new Outcome<AGameFoundAgain>.No(Refusals.ThatFolderIsNotThere(folder));
        }

        return new Outcome<AGameFoundAgain>.Ok(
            new AGameFoundAgain(back.Project.Games[0], back.Project.AddOnsOrNone, back.Gone) { Kept = back.Kept });
    }

    /// <summary>
    /// The game with what was kept beside its installer on it again, and with
    /// the names of what was left off, for its rows to arrive unticked.
    /// </summary>
    /// <remarks>
    /// Only names the folder still holds count as left off. One that is not
    /// there cannot go on the disc, and one kept beside that is not there is
    /// named as gone, like a manual that moved.
    /// </remarks>
    private static GameFolder WithWhatWasOnAndOff(GameFolder found, ProjectEntry entry, FolderListing listing, List<string> gone, List<KeptThoughGone> stillNamed)
    {
        if (entry.BesideOrNone.Count == 0 && entry.LeftOffOrNone.Count == 0)
        {
            return found;
        }

        // Sets, because a game of files can be tens of thousands of them.
        HashSet<string> has = new(found.Files.Select(file => file.RelativePath), StringComparer.OrdinalIgnoreCase);
        HashSet<string> off = new(entry.LeftOffOrNone, StringComparer.OrdinalIgnoreCase);
        HashSet<string> asked = new(entry.BesideOrNone, StringComparer.OrdinalIgnoreCase);
        HashSet<string> there = new(listing.Files.Select(file => file.RelativePath), StringComparer.OrdinalIgnoreCase);

        KeptThoughGone[] away = [.. asked.Where(name => !there.Contains(name)).Select(name => new KeptThoughGone(found.Path, Beside: name).For(found))];

        gone.AddRange(away.Select(each => each.Path));
        stillNamed.AddRange(away);

        return found with
        {
            // One left off that sat beside the installer comes too, so that
            // its row is there to be ticked again.
            Files =
            [
                .. found.Files,
                .. listing.Files.Where(file =>
                    !has.Contains(file.RelativePath) && (asked.Contains(file.RelativePath) || off.Contains(file.RelativePath)))
            ],
            LeftOff = [.. off.Where(there.Contains)]
        };
    }

    private static bool Carries(AddOn addOn, string path) =>
        addOn.PartsOrNone.Any(part => string.Equals(part.Path, path, StringComparison.OrdinalIgnoreCase));
}

/// <summary>A project file, read and looked up again.</summary>
/// <param name="Project">What could be built from it now.</param>
/// <param name="Medium">The size of disc it was made for, or none.</param>
/// <param name="OutputFolder">Where it was built last time.</param>
/// <param name="Gone">What it named that is no longer there.</param>
/// <param name="Trouble">What is still there and could not be read.</param>
public sealed record Reopened(
    DiscProject Project,
    Medium? Medium,
    string? OutputFolder,
    IReadOnlyList<string> Gone,
    IReadOnlyList<Refusal> Trouble)
{
    /// <summary>
    /// The games whose folders were not there, kept whole so a save writes
    /// them back and Find it... can read them again. Each one's folder is in
    /// <see cref="Gone"/> as well.
    /// </summary>
    public IReadOnlyList<AGameNotFound> NotFound { get; init; } = [];

    /// <summary>
    /// The manuals, extras and add-ons that were not there, of games that
    /// were, kept so a save writes them back. Each one's path is in
    /// <see cref="Gone"/> as well.
    /// </summary>
    public IReadOnlyList<KeptThoughGone> Kept { get; init; } = [];

    /// <summary>
    /// Whether there is anything to put on the window: a game that came back,
    /// or one that did not and can be found.
    /// </summary>
    public bool AnythingToShow => AnythingLeft || NotFound.Count > 0;

    /// <summary>Whether everything the file described came back.</summary>
    public bool WholeAgain => Gone.Count == 0 && Trouble.Count == 0;

    /// <summary>Whether there is anything left to build.</summary>
    public bool AnythingLeft => Project.Games.Count > 0;

    /// <summary>What to say about it, in one line.</summary>
    public string InWords
    {
        get
        {
            if (WholeAgain)
            {
                return Project.Games.Count == 1
                    ? "Opened, with its game where it was left."
                    : $"Opened, with all {Project.Games.Count} games where they were left.";
            }

            if (!AnythingLeft)
            {
                return Gone.Count == 1
                    ? "Nothing on that disc is where it was: " + Gone[0]
                    : $"None of the {Gone.Count} things on that disc are where they were.";
            }

            List<string> missing = [];

            if (Gone.Count > 0)
            {
                missing.Add($"{Gone.Count} not where {(Gone.Count == 1 ? "it was" : "they were")}");
            }

            if (Trouble.Count > 0)
            {
                missing.Add($"{Trouble.Count} that could not be read");
            }

            return $"Opened with {Project.Games.Count} game(s), " + string.Join(" and ", missing) + ".";
        }
    }
}
