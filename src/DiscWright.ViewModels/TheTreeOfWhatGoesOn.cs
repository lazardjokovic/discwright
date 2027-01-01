using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// Turns a game and its add-ons into a tree of rows, and reads back what is
/// still ticked.
/// </summary>
/// <remarks>
/// A game's files arrive as a flat list of paths relative to its folder, so
/// <c>Add-ons/setup_patch.exe</c> and <c>data/textures/skin.pak</c> are both
/// one string. Shown flat, an installed game is three hundred rows of nothing;
/// shown as the folders they already describe, it is what somebody put there.
/// </remarks>
public static class TheTreeOfWhatGoesOn
{
    /// <summary>What add-ons are gathered under.</summary>
    public const string AddOnsAreUnder = "Add-ons";

    /// <summary>What the installer row says it is.</summary>
    public const string TheInstaller = "the installer";

    /// <summary>What an add-on row says it is.</summary>
    public const string AnAddOn = "an add-on";

    /// <summary>What a row of one of an installer's numbered parts says it is.</summary>
    public const string APart = "a part of it";

    /// <summary>What a part says when pointed at.</summary>
    public const string WhatAPartIs =
        "A part of the installer, which holds the game itself. It goes on the disc with the installer, or not at all.";

    /// <summary>What a row of the game's own manual says it is.</summary>
    public const string TheManual = "the manual";

    /// <summary>What a row of one of the game's own extras says it is.</summary>
    public const string AnExtra = "an extra";

    /// <summary>
    /// One game, with everything found in it and every add-on of its own.
    /// </summary>
    /// <param name="game">The game as it was found, with every file.</param>
    /// <param name="addOns">Its add-ons, already narrowed to this game.</param>
    /// <param name="tell">Called whenever any tick in this game changes.</param>
    public static AThingOnTheDisc For(GameFolder game, IEnumerable<AddOn> addOns, Action? tell = null)
    {
        AThingOnTheDisc root = new(game.Name, 0, null, game.Path, tell);

        // The installer's numbered parts have no rows of their own. They
        // are the installer: one row, at the size of all of it, with one
        // tick. The owner, on a recording of 21 November 2026, looking at a
        // game that came in parts: "what's the point of all these others,
        // why are they on the disc", the installer itself reading 1.6 MB
        // beside four rows of 4 GB. And each had a tick, so one of them
        // could be left off, which makes a disc whose game cannot install.
        // An add-on's installer and parts have been one row since they were
        // first listed.
        IReadOnlyList<ListedFile> parts = game.ThePartsOfItsInstaller;
        StringComparer asItsFolder = APath.HowNamesAreToldApartIn(game.Path);
        HashSet<string> aPart = new(parts.Select(part => part.RelativePath), asItsFolder);

        foreach (ListedFile file in game.Files)
        {
            if (aPart.Contains(file.RelativePath))
            {
                continue;
            }

            string[] steps = file.RelativePath.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);

            AThingOnTheDisc under = root;
            string sofar = string.Empty;

            for (int at = 0; at < steps.Length - 1; at++)
            {
                // The folder's OWN path, built up as the walk goes down.
                // Every folder used to be handed the game's folder instead, so
                // hovering "data" and hovering "textures" inside it said the
                // same thing, and neither said where it was.
                sofar = sofar.Length == 0 ? steps[at] : sofar + (char)92 + steps[at];
                under = FolderIn(under, steps[at], sofar);
            }

            bool isTheInstaller = game.Installer is not null
                && asItsFolder.Equals(game.Installer.RelativePath, file.RelativePath);

            // A file whose path splits into nothing is a path of separators
            // and nothing else, which no folder on this machine produces and
            // no reader here hands back. The guard stays because the
            // alternative is an index out of range inside a window, and a
            // mutation pass will go on reporting it as a fault nothing
            // objects to.
            if (!isTheInstaller || parts.Count == 0)
            {
                under.Holding(new AThingOnTheDisc(
                    steps.Length == 0 ? file.RelativePath : steps[^1],
                    file.Bytes,
                    isTheInstaller ? TheInstaller : null,
                    file.RelativePath));

                continue;
            }

            AThingOnTheDisc installer = new(
                steps[^1],
                file.Bytes + parts.Sum(part => part.Bytes),
                TheInstaller,
                file.RelativePath,
                aside: WhatItsPartsAre(parts),
                files: 1 + parts.Count);

            // Each part where it can be seen by anybody who opens the row,
            // which is shut until they do, and with nothing to tick.
            //
            // Called by its number and not by its file's name: a part is
            // named as its installer is with a number on the end, the list
            // cuts a long name short, and two parts read exactly alike,
            // seen in the real window. The file's own name is what
            // pointing at the row says.
            for (int at = 0; at < parts.Count; at++)
            {
                installer.Showing(new AThingOnTheDisc(
                    $"Part {at + 1} of {parts.Count}", parts[at].Bytes, APart, parts[at].RelativePath, aside: WhatAPartIs));
            }

            under.Holding(installer);
        }

        // Add-ons are not in the game's own listing. They were left behind in
        // the folder and taken on deliberately, and they are written into a
        // folder of their own, so that is where they are shown.
        AddOn[] its = [.. addOns];
        if (its.Length > 0)
        {
            // Named after where they land rather than where they came from.
            // Add-ons are not in the game's listing at all: they were left
            // beside it and taken on, and each one carries its own full path.
            AThingOnTheDisc under = FolderIn(root, AddOnsAreUnder, AddOnsAreUnder);
            foreach (AddOn addOn in its)
            {
                // The hover keeps the dialog's reason, so what a patch adds
                // against this disc's installer is not gone at OK.
                string? aside = APatchAgainstTheInstaller.For(
                    game.Installer?.Name, APath.GetFileName(addOn.Path)) switch
                {
                    WhatAPatchAdds.NothingTheInstallerLacks => "The installer already includes what this reaches.",
                    WhatAPatchAdds.SomethingPastTheInstaller => "Updates the game past this disc's installer.",
                    _ => null,
                };

                // One row for the installer and its parts, at the size of
                // all of them: they go on together or not at all, and a
                // part with a tick of its own is a way to make a disc whose
                // add-on cannot install.
                // And of a patch made of files, what it does to the game,
                // which is where picking the wrong folder shows.
                aside ??= addOn.IsFiles ? APatchOfFiles.WhatItDoesSays(addOn, game) : addOn.PartsOrNone.Count switch
                {
                    0 => null,
                    1 => "With its 1 part.",
                    _ => $"With its {addOn.PartsOrNone.Count} parts.",
                };

                under.Holding(new AThingOnTheDisc(
                    addOn.Name, addOn.BytesWithItsParts, AnAddOn, addOn.Path, aside: aside,
                    files: (addOn.IsFiles ? 0 : 1) + addOn.PartsOrNone.Count));
            }
        }

        // The game's own manual and extras, each under the folder it lands
        // in on the disc, after its Add-ons, the way the design shows them.
        // By their full path, like an add-on, so no file inside the folder
        // can be mistaken for one.
        foreach ((GameExtraKind kind, string folder, string says) in new[]
        {
            (GameExtraKind.Manual, GameExtra.ManualFolder, TheManual),
            (GameExtraKind.Extra, GameExtra.ExtrasFolder, AnExtra)
        })
        {
            GameExtra[] these = [.. game.OwnOrNone.Where(own => own.Kind == kind)];

            if (these.Length == 0)
            {
                continue;
            }

            AThingOnTheDisc under = FolderIn(root, folder, folder);

            foreach (GameExtra own in these)
            {
                under.Holding(new AThingOnTheDisc(own.Name, own.Bytes, says, own.Path, files: own.Files));
            }
        }

        // What a project file says was left off. Every way of building the
        // branch again that has rows to remember goes by those instead.
        HashSet<string> off = new(game.LeftOff, StringComparer.OrdinalIgnoreCase);

        foreach (AThingOnTheDisc row in root.EveryRow().Where(row => !row.HasThingsInside && off.Contains(row.ItsPath)))
        {
            row.SetQuietly(false);
        }

        return root;
    }

    /// <summary>
    /// What the installer's row says of its parts when pointed at: how many,
    /// and that they are the game itself, so nobody takes the small program
    /// for all of it or the parts for something separate.
    /// </summary>
    public static string WhatItsPartsAre(IReadOnlyList<ListedFile> parts) =>
        parts.Count == 1
            ? "With its 1 part, which holds the game itself. They go on the disc together."
            : $"With its {parts.Count} parts, which hold the game itself. They go on the disc together.";

    /// <summary>
    /// Carries what the rows remember across a rebuild: which of them were
    /// open, and which were turned off.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Taking a row off, and putting a folder's missing pieces back, build
    /// the branch again from what is left, which is the only way the tree
    /// and the list cannot drift apart. But the rebuilt rows are new
    /// objects, born open the way the defaults say and ticked whether or
    /// not they were: the folder the cross was pressed in snapped shut
    /// under the mouse, and every row somebody had turned off in that game
    /// came silently back on.
    /// </para>
    /// <para>
    /// By path, because a position and a path are what the rebuild is built
    /// from and the only things of a row that survive it.
    /// </para>
    /// </remarks>
    public static AThingOnTheDisc Remembering(this AThingOnTheDisc rebuilt, AThingOnTheDisc before) =>
        rebuilt.Remembering(before, path => path);

    /// <summary>
    /// The same, for a game read again from the folder it has moved to: each
    /// row is matched by where it sits inside the game's folder, since every
    /// path in front of that has changed.
    /// </summary>
    /// <remarks>
    /// A game that went while it was on the list and was found again with
    /// Find it was read afresh, so what somebody had unticked in it came back
    /// ticked and went onto the disc without anybody asking. Left open on the
    /// night of 20 December 2026.
    /// </remarks>
    public static AThingOnTheDisc RememberingFrom(this AThingOnTheDisc rebuilt, AThingOnTheDisc before, string was, string now)
    {
        string from = was.TrimEnd('\\', '/');
        string to = now.TrimEnd('\\', '/');

        return rebuilt.Remembering(before, path =>
            path.StartsWith(from + "\\", APath.HowNamesAreCompared(from)) || path.StartsWith(from + "/", APath.HowNamesAreCompared(from))
                ? to + path[from.Length..]
                : path);
    }

    private static AThingOnTheDisc Remembering(this AThingOnTheDisc rebuilt, AThingOnTheDisc before, Func<string, string> whereItIsNow)
    {
        Dictionary<string, AThingOnTheDisc> was = new(APath.HowNamesAreToldApartIn(rebuilt.ItsPath));
        foreach (AThingOnTheDisc row in before.EveryRow())
        {
            was[whereItIsNow(row.ItsPath)] = row;
        }

        foreach (AThingOnTheDisc row in rebuilt.EveryRow())
        {
            if (!was.TryGetValue(row.ItsPath, out AThingOnTheDisc? itWas))
            {
                continue;
            }

            // An installer with its parts under it is both: a row that
            // can be open, and a row with a tick.
            if (row.CanBeOpened)
            {
                row.IsOpened = itWas.IsOpened;
            }

            if (!row.HasThingsInside)
            {
                row.SetQuietly(itWas.IsOn == true);
            }
        }

        return rebuilt;
    }

    /// <summary>
    /// The game again, carrying only the files still ticked.
    /// </summary>
    /// <remarks>
    /// Everything downstream reads <see cref="GameFolder.Files"/>: the size,
    /// the refusals, how many discs it takes, what the builder writes and what
    /// goes in the ISO. So handing back a game with fewer files is the whole
    /// of leaving a file off, and nothing else had to learn about it.
    ///
    /// The installer is cleared when it is not ticked. The menu already copes
    /// with a game that has none, writing no Install button rather than one
    /// that points at a file nobody put on the disc.
    /// </remarks>
    public static GameFolder AsChosen(this AThingOnTheDisc root, GameFolder game)
    {
        // Every path still ticked, add-ons included, which costs nothing:
        // an add-on's path is built onto the game folder and is therefore
        // absolute, while a file's is relative to it, so no add-on can be
        // mistaken for a file here. Filtering them out first was a guard
        // against something that cannot happen, and no test could tell
        // whether it was there.
        StringComparer asItsFolder = APath.HowNamesAreToldApartIn(game.Path);
        HashSet<string> on = new(
            root.EverythingOn().Select(each => each.ItsPath),
            asItsFolder);

        bool theInstallerStayed = game.Installer is not null && on.Contains(game.Installer.RelativePath);

        // The installer's parts have no rows, so no ticks: they stay when
        // the installer stays and go when it goes.
        HashSet<string> aPart = new(
            game.ThePartsOfItsInstaller.Select(part => part.RelativePath),
            asItsFolder);

        ListedFile[] kept =
        [
            .. game.Files.Where(file => aPart.Contains(file.RelativePath)
                ? theInstallerStayed
                : on.Contains(file.RelativePath))
        ];

        HashSet<string> found = new(game.Files.Select(file => file.RelativePath), asItsFolder);

        // The game's own too: a manual unticked stays on the list and off
        // the disc, like any file.
        GameExtra[] own = [.. game.OwnOrNone.Where(each => on.Contains(each.Path))];

        return game with
        {
            Files = kept,
            Installer = theInstallerStayed ? game.Installer : null,

            // Those unticked, and those taken off the list altogether.
            LeftOff =
            [
                .. game.Files.Except(kept).Select(file => file.RelativePath),
                .. game.LeftOff.Where(path => !found.Contains(path))
            ],
            Own = own.Length > 0 ? own : null,

            // The file that starts a game of files, only while it is going
            // on. Unticked, the menu's Play from disc ran a file that was
            // not on the disc. With none left the disc copies the folder and
            // opens it, and the window says so.
            LauncherCandidates = [.. game.LauncherCandidates.Where(file => on.Contains(file.RelativePath))]
        };
    }

    /// <summary>The add-ons of this game that are still ticked.</summary>
    public static IEnumerable<AddOn> AddOnsChosen(this AThingOnTheDisc root, IEnumerable<AddOn> addOns)
    {
        HashSet<string> on = new(
            root.EverythingOn().Where(each => each.What == AnAddOn).Select(each => each.ItsPath),
            StringComparer.OrdinalIgnoreCase);

        return addOns.Where(addOn => on.Contains(addOn.Path));
    }

    /// <summary>
    /// Whether this game's installer has been turned off, which is allowed and
    /// worth saying out loud.
    /// </summary>
    public static bool ItsInstallerIsOff(this AThingOnTheDisc root) =>
        root.EveryThing().Any(each => each.What == TheInstaller && each.IsOn == false);

    private static AThingOnTheDisc FolderIn(AThingOnTheDisc under, string named, string path)
    {
        AThingOnTheDisc? already = under.Inside
            .FirstOrDefault(each => each.HasThingsInside && each.Name == named);

        if (already is not null)
        {
            return already;
        }

        AThingOnTheDisc made = new(named, 0, null, path);

        // Put under its parent before anything goes in it, so the sizes add up
        // the way they are meant to.
        under.Holding(made);
        return made;
    }

    /// <summary>
    /// What the whole list comes to, or nothing when nothing is ticked.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every row of the tree shows its own size and a game shows the sum of
    /// what is under it, and there was nowhere at all that said what the lot
    /// came to. With four games on the window somebody had to add them up by
    /// eye to work out whether it would fit.
    /// </para>
    /// <para>
    /// <strong>It follows the ticks.</strong> What goes on the disc is what is
    /// ticked, and a total that counted rows somebody had just turned off
    /// would be worse than no total at all.
    /// </para>
    /// <para>
    /// The files alone, which is what the tree is a list of. The menu, the
    /// artwork and the extras take their own room on top of this, and what
    /// that comes to is already said where it matters: in the disc count, and
    /// in the refusal when it will not fit.
    /// </para>
    /// <para>
    /// Out of the window because the sentence is about the tree and nothing
    /// else, and because nothing asserted either half of it: a mutation pass
    /// could turn "in one file" into "in 1 files" and the suite went green.
    /// </para>
    /// </remarks>
    public static string WhatItAllComesTo(this IEnumerable<AThingOnTheDisc> tree)
    {
        int things = 0;
        long bytes = 0;

        foreach (AThingOnTheDisc game in tree)
        {
            foreach (AThingOnTheDisc thing in game.EverythingOn())
            {
                things += thing.Files;
                bytes += thing.Bytes;
            }
        }

        if (things == 0)
        {
            // Everything turned off is a thing somebody has just done on
            // purpose, and the line under this one already says so.
            return string.Empty;
        }

        return things == 1
            ? $"{ByteSize.Describe(bytes)} in one file"
            : $"{ByteSize.Describe(bytes)} in {things} files";
    }

    /// <summary>
    /// What has been taken off the disc, said plainly, or nothing when the
    /// answer is everything.
    /// </summary>
    /// <remarks>
    /// Leaving a file off is allowed, because this window refuses by
    /// explaining rather than by greying things out, and somebody making a
    /// disc of just the extras has a reason nobody here can guess. It is said
    /// out loud because a disc that cannot install the game is not what
    /// anybody sets out to make by accident.
    /// </remarks>
    public static string? WhatIsTurnedOff(this IEnumerable<AThingOnTheDisc> tree)
    {
        int left = 0;
        long bytes = 0;

        foreach (AThingOnTheDisc thing in tree.SelectMany(game => game.EveryThing()))
        {
            if (thing.IsOn == false)
            {
                left++;
                bytes += thing.Bytes;
            }
        }

        if (left == 0)
        {
            return null;
        }

        return $"Leaving off {(left == 1 ? "1 thing" : $"{left} things")}, {ByteSize.Describe(bytes)}.";
    }

    /// <summary>
    /// What pressing Build or Burn will go without, said beside those
    /// buttons, or nothing when nothing is left off.
    /// </summary>
    /// <remarks>
    /// The sentence that counts the unticked rows sits under the list, and
    /// in the second watching session the owner pressed Build not knowing
    /// whether the unticked row was going along: nothing at the button
    /// connected it to that sentence. This is the connection, at the exact
    /// moment the question is asked, without a dialog interrupting every
    /// build.
    /// </remarks>
    public static string? WhatBuildingGoesWithout(this IEnumerable<AThingOnTheDisc> tree)
    {
        int left = tree.SelectMany(game => game.EveryThing()).Count(each => each.IsOn == false);

        return left switch
        {
            0 => null,
            1 => "Building without the 1 thing left off.",
            _ => $"Building without the {left} things left off."
        };
    }

    /// <summary>
    /// What the link that clears out the turned off rows says, or nothing
    /// when there are none and there is no such link.
    /// </summary>
    /// <remarks>
    /// It used to be a toolbar button carrying its own count, "Remove the 2
    /// things left off", because a button stands alone and has to say what it
    /// will do. It is a link at the end of the sentence that counts them now,
    /// "Leaving off 2 things, 25 MB.", so saying the count again an inch away
    /// would be the same number twice on one line. The words still know one
    /// from many, because "take them off" about one thing reads as a slip.
    /// </remarks>
    public static string? WhatTakingThoseOffWouldSay(this IEnumerable<AThingOnTheDisc> tree) =>
        tree.SelectMany(game => game.EveryThing()).Count(each => each.IsOn == false) switch
        {
            0 => null,
            1 => "Take it off the list",
            _ => "Take them off the list"
        };


    /// <summary>
    /// Where the games sit that are wholly turned off, counting from nought.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Positions rather than the rows themselves, and worked out before
    /// anything comes off, because two things made the obvious loop find
    /// nothing every time and leave a game with every row unticked sitting on
    /// the list as a name with no files and no size.
    /// </para>
    /// <para>
    /// <see cref="AThingOnTheDisc.EveryThing"/> walks down to the rows and
    /// never yields the branch itself, so taking the last row out of a game
    /// leaves an empty branch, and an empty branch has nothing to be all off
    /// about and answers that it is on. And taking a row off rebuilds that
    /// branch as a new object, so a branch remembered from before is no longer
    /// the one in the tree and cannot be found in it.
    /// </para>
    /// <para>
    /// A position survives both.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<int> WhichGamesAreWhollyOff(this IEnumerable<AThingOnTheDisc> tree) =>
    [
        .. tree
            .Select((branch, at) => (branch, at))
            .Where(both => both.branch.IsOn == false)
            .Select(both => both.at)
    ];

}
