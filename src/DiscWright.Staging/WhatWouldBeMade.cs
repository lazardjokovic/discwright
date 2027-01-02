using DiscWright.Core;

namespace DiscWright.Staging;

/// <summary>
/// Works out what a project would produce, without producing any of it.
/// </summary>
/// <remarks>
/// <para>
/// Pulled out of the builder because two things need the same answer and have
/// to agree exactly: the builder, which makes the discs, and the window, which
/// has to say <em>"this will make 3 discs"</em> before anybody presses
/// anything. Answered twice they would agree until somebody changed one of
/// them, and then the window would promise a disc count the build does not
/// produce.
/// </para>
/// <para>
/// It touches nothing. Sizes come from a function the caller supplies, so the
/// window can ask this question on every keystroke without reading a disk.
/// </para>
/// </remarks>
public static class WhatWouldBeMade
{
    public static Outcome<PlannedBuild> For(DiscProject project, Medium medium, Func<string, long> sizeOf)
    {
        if (project.Games.Count == 0)
        {
            return Refusals.ThereIsNothingToPutOnADisc();
        }

        // A loose extra whose name belongs to the disc would replace part of
        // what makes the disc work, so it is refused before anything is
        // planned rather than noticed afterwards.
        foreach (string item in project.Extras?.Loose ?? [])
        {
            string name = APath.GetFileName(item.TrimEnd(
                '\\', '/'));

            // The same icon as a PNG is the disc's as well, on a disc that carries one.
            if (ReservedDiscNames.Claims(name, project.Label)
                || (project.Options.LinuxNameAndIcon && TheLinuxIcon.Claims(name, project.Label)))
            {
                return Refusals.ThatNameBelongsToTheDisc(name);
            }
        }

        long overhead = DiscOverhead.For(project, sizeOf);

        // Everything together first, because several games on one disc is the
        // ordinary answer and the only one that needs no explaining. Unless a
        // disc for each game was asked for: since that is offered for games
        // that would share one disc (xniwo, discwright#98, 20 December 2026),
        // asking for it gives each its own even then.
        PlanRequest all = RequestFor(project, project.Games, medium, overhead, sizeOf);
        Outcome<DiscLayout> together = DiscPlanner.Plan(all);
        bool aDiscEach = project.Options.ADiscForEachGame && project.Games.Count > 1;

        if (!aDiscEach && together is Outcome<DiscLayout>.Ok(DiscLayout shared) && shared.Discs.Count == 1)
        {
            return new PlannedBuild([new PlannedOutput(project.Label, project.Games, shared, false, OnEveryDisc(all, shared))]);
        }

        // One game that needs more than one disc: a real set, where the discs
        // genuinely do continue one another.
        if (project.Games.Count == 1)
        {
            return together switch
            {
                Outcome<DiscLayout>.No refused => refused.Refusal,
                Outcome<DiscLayout>.Ok(DiscLayout set) =>
                    new PlannedBuild([new PlannedOutput(project.Label, project.Games, set, false, OnEveryDisc(all, set))]),
                _ => Refusals.ThereIsNothingToPutOnADisc()
            };
        }

        // Several games that will not share one disc share a set: laid down
        // in the order of the list, a disc filled before the next is begun,
        // so three games that come to two and a half discs take three.
        //
        // Until 2026-11-21 each game got a disc or a set of its own, always.
        // The owner, with three games of 18.9 GB and a disc of 8.5: "it says
        // it needs 5 discs, it should be 3", and no menu listed them all.
        // That way is still there for whoever asks for it.
        if (!project.Options.ADiscForEachGame)
        {
            PlanRequest sharing = RequestForASet(project, medium, overhead, sizeOf);

            return DiscPlanner.Plan(sharing) switch
            {
                Outcome<DiscLayout>.No refused => refused.Refusal,
                Outcome<DiscLayout>.Ok(DiscLayout set) =>
                    new PlannedBuild([new PlannedOutput(project.Label, project.Games, set, false, OnEveryDisc(sharing, set))]),
                _ => Refusals.ThereIsNothingToPutOnADisc()
            };
        }

        // A disc each, each named after its own game, and none of them
        // numbered across games, because none of them continues another.
        List<PlannedOutput> outputs = [];
        List<string> names = OneNameEach(project.Games);

        foreach ((GameFolder game, string name) in project.Games.Zip(names))
        {
            PlanRequest itsOwn = RequestFor(project, [game], medium, overhead, sizeOf);
            Outcome<DiscLayout> alone = DiscPlanner.Plan(itsOwn);

            if (alone is Outcome<DiscLayout>.No refused)
            {
                return refused.Refusal;
            }

            DiscLayout layout = ((Outcome<DiscLayout>.Ok)alone).Value;

            outputs.Add(new PlannedOutput(name, [game], layout, true, OnEveryDisc(itsOwn, layout)));
        }

        return new PlannedBuild(outputs);
    }

    /// <summary>
    /// A name for each game's own disc that no other game's disc has, as a
    /// folder sees it. Two games of one name otherwise went into one folder,
    /// the second over the first, while the build said every disc was ready:
    /// found on the test machine on 21 December 2026 with two games both
    /// called Duke Nukem. The second of a name gets "(2)" after it, or the
    /// next number no game is already called.
    /// </summary>
    private static List<string> OneNameEach(IReadOnlyList<GameFolder> games)
    {
        static string AsAFolder(string name) => OnTheDisc.Tidied(name).ToUpperInvariant();

        HashSet<string> taken = [.. games.Select(game => AsAFolder(game.Name))];
        HashSet<string> given = [];
        List<string> names = [];

        foreach (GameFolder game in games)
        {
            string name = game.Name;

            if (!given.Add(AsAFolder(name)))
            {
                int number = 2;

                while (taken.Contains(AsAFolder($"{game.Name} ({number})")) || given.Contains(AsAFolder($"{game.Name} ({number})")))
                {
                    number++;
                }

                name = $"{game.Name} ({number})";
                given.Add(AsAFolder(name));
            }

            names.Add(name);
        }

        return names;
    }

    /// <summary>
    /// What every disc of a layout carries besides its share of the files:
    /// the menu and what belongs to it, and the manual and extras when they
    /// ride every disc.
    /// </summary>
    private static long OnEveryDisc(PlanRequest asked, DiscLayout layout) =>
        asked.OverheadPerDisc + (layout.ExtrasOnEveryDisc ? Math.Max(0, asked.BytesForTheExtras) : 0);

    internal static PlanRequest RequestFor(
        DiscProject project,
        IReadOnlyList<GameFolder> games,
        Medium medium,
        long overhead,
        Func<string, long> sizeOf) =>
        new(
            [
                .. games.SelectMany(game => FilesOf(games, game)),

                // Add-ons travel with their game and are planned beside it, so
                // they are never cut away onto a disc the game is not on. A
                // soundtrack on disc 3 of a game that finishes on disc 2 is a
                // button somebody can press and nothing else.
                .. AddOnsOf(project, games).Select(each =>
                    new PlanFile(each.RelativePath, each.Source, each.Bytes))
            ],
            medium,
            overhead,
            ExtrasBytes(project, games, sizeOf),
            project.Options.CutFiles);

    /// <summary>
    /// What a set that several games share is planned from: every game in the
    /// order of the list, and each with everything of its own directly after
    /// it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>A game's files, then its add-ons, then its own manual and
    /// extras, and then the next game.</strong> So an add-on is never on a
    /// disc its game has finished before, and what a game brought with it
    /// is on the disc the game ends on or the one after.
    /// </para>
    /// <para>
    /// <strong>A game's own manual and extras go on once.</strong> On one
    /// disc, and on a set of one game, they ride every disc, so that the
    /// buttons for them work whichever disc is in. On a set several games
    /// share that would put every game's artbook on every disc: the owner's
    /// three games carry 1.2 GB of extras between them, and three copies of
    /// that are a fourth disc. They are whole things, a folder as often as
    /// a file, so they are never cut. Only the disc's own manual and extras
    /// still ride every disc.
    /// </para>
    /// </remarks>
    public static PlanRequest RequestForASet(
        DiscProject project, Medium medium, long overhead, Func<string, long> sizeOf)
    {
        IReadOnlyList<GameFolder> games = project.Games;
        List<PlanFile> files = [];

        for (int at = 0; at < games.Count; at++)
        {
            GameFolder game = games[at];
            string folder = OnTheDisc.FolderFor(at + 1, game, games.Count);

            files.AddRange(FilesOf(games, game));

            files.AddRange(AddOnsOf(project, games, at).Select(each =>
                new PlanFile(each.RelativePath, each.Source, each.Bytes)));

            // Its own manual and extras, whole, after its files as they always
            // were, and then moved to disc 1 when there is room: disc 1 is
            // where somebody goes through the games and wants to read about
            // one before choosing it. Until 25 November 2026 they stayed here,
            // which put Dead Space's manual on the last disc of the owner's
            // set, and the menu on disc 1 asked for disc 3 to open it. See
            // PlanFile.EarlierWhenThereIsRoom.
            files.AddRange(game.OwnOrNone.Select(own => new PlanFile(
                own.OnTheDisc(folder), own.Path, sizeOf(own.Path), KeepWhole: true, EarlierWhenThereIsRoom: true, Near: folder)));
        }

        return new PlanRequest(
            files,
            medium,
            overhead,
            TheDiscsOwnExtras(project, sizeOf),
            project.Options.CutFiles,
            EachGamesOwnIsPlaced: true);
    }

    /// <summary>
    /// The games of a set several of them share, for the list every disc of
    /// it carries, or nothing for any other set: one game has the set to
    /// itself and the list says so in the words it always used.
    /// </summary>
    public static IReadOnlyList<SetGame>? TheGamesOnASet(DiscProject project, DiscLayout layout)
    {
        if (!layout.EachGamesOwnIsPlaced || project.Games.Count < 2)
        {
            return null;
        }

        return
        [
            .. project.Games.Select((game, at) =>
            {
                string folder = OnTheDisc.FolderFor(at + 1, game, project.Games.Count);

                return new SetGame(game.Name, folder, [.. game.OwnOrNone.Select(own => own.OnTheDisc(folder))]);
            })
        ];
    }

    /// <summary>One game's files, each where it goes on the disc.</summary>
    /// <remarks>
    /// The game's folder is worked out once, and every file goes inside it.
    /// It was worked out again for every file, and working it out reads
    /// every file of the game, so a folder of n files cost n times n: a
    /// desktop of 1,000 small files took 0.15 seconds to plan, 4,000 took
    /// 2.3 and 16,000 took 36, and the plan is made again on every tick and
    /// every change of setting. xniwo, discwright#98, 12 December 2026: the
    /// window hung for seconds with hundreds of files on it.
    /// </remarks>
    private static IEnumerable<PlanFile> FilesOf(IReadOnlyList<GameFolder> games, GameFolder game)
    {
        string folder = OnTheDisc.FolderFor(games.ToList().IndexOf(game) + 1, game, games.Count);

        return game.Files.Select(file => new PlanFile(
            folder.Length == 0 ? file.RelativePath : APath.Combine(folder, file.RelativePath),
            APath.Combine(game.Path, file.RelativePath),
            file.Bytes));
    }

    private static IEnumerable<(string RelativePath, string Source, long Bytes)> AddOnsOf(
        DiscProject project, IReadOnlyList<GameFolder> games) =>
        Enumerable.Range(0, games.Count).SelectMany(at => AddOnsOf(project, games, at));

    /// <summary>One game's add-ons, each with its parts beside it.</summary>
    private static IEnumerable<(string RelativePath, string Source, long Bytes)> AddOnsOf(
        DiscProject project, IReadOnlyList<GameFolder> games, int at)
    {
        string folder = OnTheDisc.FolderFor(at + 1, games[at], games.Count);
        int which = project.Games.ToList().IndexOf(games[at]);

        AddOn[] its = [.. project.AddOnsFor(which)];

        foreach (AddOn addOn in its)
        {
            // A patch made of files goes in a folder of its own, each file in
            // its place, which is what the menu copies over the game.
            if (addOn.IsFiles)
            {
                string into = APath.Combine(folder, AddOn.Folder, APatchOfFiles.FolderFor(its, addOn));

                foreach (AddOnPart file in addOn.PartsOrNone)
                {
                    yield return (APath.Combine(into, file.GoesTo!), file.Path, file.Bytes);
                }

                continue;
            }

            yield return (
                APath.Combine(folder, AddOn.Folder, APath.GetFileName(addOn.Path)),
                addOn.Path,
                addOn.Bytes);

            // Its parts beside it, under their own names, because the
            // installer looks for them by name in the folder it runs
            // from and nowhere else.
            foreach (AddOnPart part in addOn.PartsOrNone)
            {
                yield return (
                    APath.Combine(folder, AddOn.Folder, APath.GetFileName(part.Path)),
                    part.Path,
                    part.Bytes);
            }
        }
    }

    /// <summary>
    /// What rides every disc: the disc's own manual, extras and loose files,
    /// and each game's own manual and extras.
    /// </summary>
    /// <remarks>
    /// A game's own count only for the games going on these discs. When the
    /// games get a disc each, one game's artbook must not take room from
    /// another game's disc it is not on.
    /// </remarks>
    private static long ExtrasBytes(DiscProject project, IReadOnlyList<GameFolder> games, Func<string, long> sizeOf) =>
        games.Sum(game => game.OwnOrNone.Sum(own => sizeOf(own.Path))) + TheDiscsOwnExtras(project, sizeOf);

    /// <summary>The disc's own manual, extras and loose files, which ride every disc whatever the set.</summary>
    private static long TheDiscsOwnExtras(DiscProject project, Func<string, long> sizeOf)
    {
        long bytes = 0;

        DiscExtras? extras = project.Extras;

        if (extras is null)
        {
            return bytes;
        }

        if (extras.ManualPath is not null)
        {
            bytes += sizeOf(extras.ManualPath);
        }

        if (extras.ExtrasFolderPath is not null)
        {
            bytes += sizeOf(extras.ExtrasFolderPath);
        }

        foreach (string item in extras.Loose)
        {
            bytes += sizeOf(item);
        }

        return bytes;
    }
}

/// <summary>Everything a build would produce.</summary>
/// <remarks>
/// Usually one output. Several when the games will not share a disc and each
/// gets one of its own, which is the only time a single project makes more than
/// one independent thing.
/// </remarks>
public sealed record PlannedBuild(IReadOnlyList<PlannedOutput> Outputs)
{
    /// <summary>How many discs in all, across everything this would make.</summary>
    public int Discs => Outputs.Sum(output => output.Layout.Discs.Count);

    /// <summary>
    /// Everything that goes onto the discs, the games' files and all the
    /// rest: the menu, its music and pictures, the manual and the extras,
    /// counted once for every disc that carries them.
    /// </summary>
    public long Bytes => Outputs.Sum(output => output.Bytes);

    /// <summary>
    /// How much goes on in all, for the line under what it will make.
    /// </summary>
    /// <remarks>
    /// <para>
    /// xniwo, discwright#98, 8 December 2026: "it would be good to be able
    /// to always view the true disc data total (which takes in all menu
    /// extras) and not only the game data total ... It may just say 'one
    /// disc' and show the game list total, but not the true total that
    /// includes all the menu extras (checked by adding 5 GB wav audio)."
    /// </para>
    /// <para>
    /// The figure under the list is the games' files alone, and everything
    /// else was counted in the plan and said only when it would not fit.
    /// So 3 GB of games with 5 GB of music read "one disc" on a disc of 25
    /// and nothing anywhere said 8.
    /// </para>
    /// <para>
    /// About, because part of it is room kept to be wrong in: a picture is
    /// counted at twice its file, since it is drawn again for the disc.
    /// Against what the disc holds when it is one disc, which is the
    /// question somebody with one blank is asking.
    /// </para>
    /// </remarks>
    public string HowMuchInWords(Medium medium) =>
        Discs == 1
            ? $"About {ByteSize.Describe(Bytes)} with the menu and all the rest, of the {ByteSize.Describe(medium.Capacity)} the disc holds."
            : $"About {ByteSize.Describe(Bytes)} in all, with the menu and all the rest on every disc.";

    /// <summary>
    /// What it would make, in words, for the line somebody reads before
    /// pressing anything.
    /// </summary>
    public string InWords
    {
        get
        {
            if (Outputs.Count > 1)
            {
                // "A disc each" only when it is true. One of them can need a
                // set of its own, and then four games are five discs.
                return Outputs.All(output => output.Layout.Discs.Count == 1)
                    ? $"{Outputs.Count} games, a disc each"
                    : $"{Outputs.Count} games on {Discs} discs";
            }

            int discs = Outputs[0].Layout.Discs.Count;
            int games = Outputs[0].Games.Count;

            // "one disc" rather than "1 disc", because this is a sentence
            // somebody reads rather than a figure they compare. And how
            // many games, when several share the set: "a set of 3 discs"
            // under three games left it open whether that was one of them.
            return discs == 1 ? "one disc"
                : games > 1 ? $"{games} games on a set of {discs} discs"
                : $"a set of {discs} discs";
        }
    }

    /// <summary>
    /// What cutting files is actually going to do here, or nothing when it
    /// would do nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The option used to be called "Split a file across two discs", which is
    /// a promise about two and was never what the planner does: it cuts a file
    /// into as many pieces as the file and the chosen disc between them come
    /// to, and ten is as ordinary as two. The wording said otherwise and that
    /// is all that was wrong, so this says the real number for the real
    /// project instead of a number baked into a label.
    /// </para>
    /// <para>
    /// A piece is found by being the first of its file. Every piece of one
    /// file carries the same part count and the same source, so the first of
    /// each is one per cut file and nothing has to be counted twice.
    /// </para>
    /// </remarks>
    public string WhatGetsCut
    {
        get
        {
            PlannedFile[] cut =
            [
                .. Outputs
                    .SelectMany(output => output.Layout.Discs)
                    .SelectMany(disc => disc.Files)
                    .Where(file => file.Part is { Index: 1 })
            ];

            if (cut.Length == 0)
            {
                return string.Empty;
            }

            if (cut.Length == 1)
            {
                FilePart part = cut[0].Part!;

                // Named, because which file is about to be cut in half is the
                // thing somebody wants to know, and the name is taken from
                // where it came from rather than from the piece, which is
                // called something with dwpart01 on the end.
                return $"{APath.GetFileName(cut[0].Source)} is "
                    + $"{ByteSize.Describe(part.WholeBytes)} and will be cut into "
                    + $"{part.Count} pieces, a disc each.";
            }

            int pieces = cut.Sum(file => file.Part!.Count);

            return $"{cut.Length} files will be cut, into {pieces} pieces between them.";
        }
    }

    /// <summary>
    /// The line under Split a file too big for one disc: how many discs this
    /// comes to and whether anything is cut to get there, or nothing when
    /// there is nothing worth saying.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>More than one disc is always said, ticked or not.</strong> On
    /// 2026-11-12 the owner put Dead Space on a DVD5: 8.13 GB with no file over
    /// 3.91 GB, so a set of two with whole files on each. Ticked, this said
    /// "Nothing here is bigger than one disc, so nothing will be cut", which is
    /// true and read, right under the size, as "it fits". Unticked it said
    /// nothing at all, and the only sign of a second disc was the strip by the
    /// buttons. Needing more discs is not a mistake, so it is not a refusal,
    /// but it is said where the size was chosen.
    /// </para>
    /// <para>
    /// One disc says something only when the box is ticked, because then the
    /// question was asked. Unticked, a file too big for any disc is a refusal
    /// with words of its own and never reaches here.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Which games land on which disc, for a set several games share, in a
    /// sentence a disc. Empty for anything else, where there is nothing to
    /// say: one disc holds them all, or one game is all there is.
    /// </summary>
    /// <remarks>
    /// Said before anything is built, because which games share a disc is
    /// the person's to decide and a packer working from byte counts decides
    /// it without a word. That is why several games were taken off sets
    /// once. They go on in the order of the list, so somebody who does not
    /// like what this says moves a game and reads it again.
    /// </remarks>
    public string WhereEachGameGoes
    {
        get
        {
            if (Outputs.Count != 1 || Outputs[0].Games.Count < 2 || Outputs[0].Layout.Discs.Count < 2)
            {
                return string.Empty;
            }

            PlannedOutput set = Outputs[0];

            return string.Join(" ", set.Layout.Discs.Select(disc =>
                $"Disc {disc.Number}: {string.Join(", ", set.GamesOn(disc).Select(game => game.Name))}."));
        }
    }

    /// <summary>How many of each size, when the set is on two: ": 2 DVD9, then 1 CD". Otherwise nothing.</summary>
    private string OfWhichSizes
    {
        get
        {
            // In the order they are burned, which is the large ones first.
            IGrouping<string, PlannedDisc>[] sizes =
            [
                .. Outputs
                    .SelectMany(output => output.Layout.Discs)
                    .Where(disc => disc.Size is not null)
                    .GroupBy(disc => disc.Size!.Key)
            ];

            return sizes.Length < 2
                ? string.Empty
                : ": " + string.Join(", then ", sizes.Select(each => $"{each.Count()} {each.Key}"));
        }
    }

    public string WhatCuttingComesTo(bool cuttingIsOn)
    {
        if (Discs > 1)
        {
            string cut = WhatGetsCut;

            return cut.Length > 0
                ? $"Needs {Discs} discs{OfWhichSizes}. {cut}"
                : $"Needs {Discs} discs{OfWhichSizes}. Every file fits on one, so each disc gets whole files and nothing is cut.";
        }

        return cuttingIsOn ? "Fits on one disc, so nothing will be cut." : string.Empty;
    }
}

/// <summary>One independent thing a build would produce: a disc, or a set.</summary>
/// <param name="Label">What it is called.</param>
/// <param name="Games">What goes on it.</param>
/// <param name="Layout">How it falls across discs.</param>
/// <param name="InItsOwnFolder">
/// Whether it needs a folder of its own under the output folder, which is true
/// only when several games each got a disc and would otherwise land on top of
/// one another.
/// </param>
/// <param name="OnEveryDisc">
/// What each of its discs carries besides its share of the files: the menu
/// and what belongs to it, and the manual and extras when they ride every
/// disc.
/// </param>
public sealed record PlannedOutput(
    string Label,
    IReadOnlyList<GameFolder> Games,
    DiscLayout Layout,
    bool InItsOwnFolder,
    long OnEveryDisc = 0)
{
    /// <summary>Everything that goes onto its discs: the files, and what every disc carries.</summary>
    public long Bytes => Layout.Discs.Sum(disc => disc.Bytes) + (Layout.Discs.Count * OnEveryDisc);

    /// <summary>
    /// The games with anything of theirs on that disc, in the order of the
    /// list: a file, an add-on, or a manual or extras of their own.
    /// </summary>
    public IReadOnlyList<GameFolder> GamesOn(PlannedDisc disc)
    {
        List<GameFolder> there = [];

        for (int at = 0; at < Games.Count; at++)
        {
            string folder = OnTheDisc.FolderFor(at + 1, Games[at], Games.Count);

            // One game is the disc: everything on it is that game's. With
            // several, a game is on a disc when something of it that installs
            // is there: its own manual and extras may sit on disc 1 for
            // reading, and a game whose installer is all on disc 3 is not on
            // disc 1 for that.
            if (folder.Length == 0
                || disc.Files.Any(file => !file.GoesWhole
                    && file.RelativePath.StartsWith(folder + (char)92, StringComparison.OrdinalIgnoreCase)))
            {
                there.Add(Games[at]);
            }
        }

        return there;
    }

    /// <summary>The numbers of the discs with anything of that game's on them, in order.</summary>
    public IReadOnlyList<int> DiscsOf(GameFolder game) =>
        [.. Layout.Discs.Where(disc => GamesOn(disc).Contains(game)).Select(disc => disc.Number)];
}
