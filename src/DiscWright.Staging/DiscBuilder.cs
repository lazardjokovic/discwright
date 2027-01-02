using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Menu;

namespace DiscWright.Staging;

/// <summary>
/// Turns a project into disc folders you could burn, or into a refusal.
/// </summary>
/// <remarks>
/// <para>
/// The piece that was missing while every part of it existed. It decides how
/// many discs there are, makes each staging folder, and runs the steps over it
/// in the order they have to happen.
/// </para>
/// <para>
/// It makes <strong>folders</strong>, not images. Turning a folder into an ISO
/// is a separate job with separate failures, and a folder is the thing somebody
/// can open and click before any of that exists.
/// </para>
/// </remarks>
public sealed class DiscBuilder(
    IFileSystem files,
    IStageWriter writer,
    IImages images,
    IHasher hasher,
    string madeBy = "",
    Func<DateTimeOffset>? now = null,
    IFonts? fonts = null,
    bool anyNameMayBeInAFolder = false,
    Func<string, string?>? whatTheImageLoses = null)
    : IBuildDiscs
{
    /// <summary>
    /// The one time every file of a build is stamped with.
    /// </summary>
    /// <remarks>
    /// <para>
    /// One clock for both files that carry a time, so that a test which fixes
    /// it fixes both. Until December 2026 the set file read the wall clock
    /// itself, and no test could pin down what a set comes out with.
    /// </para>
    /// <para>
    /// The machine's own time is right for both. The set file prints it as
    /// given, because a person reads it; the project file turns it into UTC
    /// itself, whatever it is handed.
    /// </para>
    /// </remarks>
    private DateTimeOffset Now() => (now ?? (() => DateTimeOffset.Now))();

    /// <summary>
    /// The steps, in the order they have to run.
    /// </summary>
    /// <remarks>
    /// The order is not arrangement, it is correctness. The checksum step
    /// hashes what every other step wrote, so it goes last; run earlier it
    /// would hash a half-made disc and still look like it worked. The rest
    /// could be in any order and are in the order somebody would describe them.
    /// </remarks>
    /// <summary>
    /// The first bytes of a file, as many as asked for or all there are. Read
    /// to tell what kind of installer a game's is: see AGogInstallersKind.
    /// </summary>
    private static byte[] TheFrontOfAFile(string path, int howMany)
    {
        using System.IO.FileStream file = new(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
        byte[] front = new byte[(int)Math.Min(howMany, file.Length)];

        file.ReadExactly(front);

        return front;
    }

    /// <summary>
    /// Bytes from a place in a file, as many as asked for or all there are
    /// after it. Read to tell what a game takes once installed, which its
    /// installer keeps near its end: see TheSizeAGogGameTakes.
    /// </summary>
    private static byte[] APieceOfAFile(string path, long from, int howMany)
    {
        using System.IO.FileStream file = new(path, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
        byte[] piece = new byte[(int)Math.Max(0, Math.Min(howMany, file.Length - from))];

        file.Seek(Math.Min(from, file.Length), System.IO.SeekOrigin.Begin);
        file.ReadExactly(piece);

        return piece;
    }

    private IReadOnlyList<IBuildStep> StepsFor() =>
    [
        new CopyTheFilesStep(),
        new CopyTheExtrasStep(files),
        new CopyEachGamesOwnStep(files),
        new CopyTheMusicStep(),
        new CopyTheMenusSoundsStep(),
        new WriteTheAutorunStep(),
        new CopyTheArtworkStep(images, fonts),
        new CopyTheDesignStep(System.IO.File.Exists, images),
        new WriteTheMenuStep(fonts: fonts, pictures: images, theFrontOfAFile: TheFrontOfAFile, aPieceOfAFile: APieceOfAFile),

        // After both steps that can put an icon on the disc, because it reads
        // whichever one did, and before the list of what every file should be.
        new WriteTheLinuxNameStep(files),
        new WriteTheChecksumsStep(files, hasher)
    ];

    /// <summary>
    /// Builds everything the project describes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>Games that do not all fit on one disc get a disc each.</strong>
    /// A numbered set is a promise that disc 2 continues disc 1, which is true
    /// for one game split across discs and a lie for four unrelated games, so
    /// unrelated games are not called a set at all. Several games that DO fit
    /// share one disc, which is the ordinary compilation.
    /// </para>
    /// </remarks>
    public async Task<Outcome<BuiltDiscs>> Build(
        DiscProject project,
        Medium medium,
        string outputFolder,
        IProgress<BuildProgress>? progress,
        CancellationToken ct)
    {
        // What to make is not decided here. The window has to answer the same
        // question before anybody presses anything, so it is answered in one
        // place and this builds whatever that says.
        Outcome<PlannedBuild> planned = WhatWouldBeMade.For(project, medium, SizeOf);

        if (planned is Outcome<PlannedBuild>.No refused)
        {
            return refused.Refusal;
        }

        // Before anything is written: a game that has gone since it was
        // added used to be found half way through the copying.
        if (WhatHasGoneSinceItWasAdded.From(project, files) is Refusal gone)
        {
            return gone;
        }

        // Only where folders hold names Windows cannot open. Windows 11 makes
        // a file called aux.txt itself, so there nobody is stopped over one.
        if (anyNameMayBeInAFolder && WhetherWindowsCanOpenTheNames.WhyNot(project, files, whatTheImageLoses) is Refusal unreadable)
        {
            return unreadable;
        }

        if (SoundsOnDisk.WhatIsWrong(project) is Refusal silent)
        {
            return silent;
        }

        PlannedBuild build = ((Outcome<PlannedBuild>.Ok)planned).Value;
        List<BuiltDisc> made = [];

        // Every disc folder this build has begun, in the order it began
        // them, and every folder it made for one game's discs. What a stop
        // takes away again, and nothing else: a folder this build never
        // reached may hold an earlier build, which is not its to touch.
        List<string> begun = [];
        List<string> ofTheirOwn = [];

        // The writer hears the stop too, so one file of several gigabytes
        // is given up part way and not at its end.
        (writer as IListenForAStop)?.StopWhen(ct);

        try
        {
            foreach (PlannedOutput output in build.Outputs)
            {
                ct.ThrowIfCancellationRequested();

                string where = output.InItsOwnFolder
                    ? APath.Combine(outputFolder, OnTheDisc.Tidied(output.Label))
                    : outputFolder;

                if (output.InItsOwnFolder)
                {
                    ofTheirOwn.Add(where);
                }

                // Narrowed with its add-ons, not only its games. Cut down to the
                // games alone, every disc of a disc-each build offered the first
                // game's add-ons on its menu and none of its own.
                // Which game it is at, said with every step, when the games
                // get discs of their own: "disc 1 of 2" twice over told nobody
                // which game was being built.
                IProgress<BuildProgress>? saying = build.Outputs.Count > 1 && progress is not null
                    ? new NamingTheGame(progress, output.Label)
                    : progress;

                Outcome<BuiltDiscs> one = await Make(
                    project.KeepingOnly(output.Games, output.Label), output.Layout, medium, where, saying, begun, ct);

                if (one is Outcome<BuiltDiscs>.No stopped)
                {
                    return stopped.Refusal;
                }

                made.AddRange(((Outcome<BuiltDiscs>.Ok)one).Value.Discs);
            }

            WriteTheProjectFile(project, medium, outputFolder);

            return new BuiltDiscs(made);
        }
        catch (OperationCanceledException)
        {
            throw new ABuildThatWasStopped(TakeAway(begun, ofTheirOwn));
        }
        finally
        {
            // The writer is kept for the next build and for every preview,
            // and must not go on listening to a stop that has been heard.
            (writer as IListenForAStop)?.StopWhen(CancellationToken.None);
        }
    }

    private sealed class NamingTheGame(IProgress<BuildProgress> heard, string game) : IProgress<BuildProgress>
    {
        public void Report(BuildProgress value) => heard.Report(value with { Of = game });
    }

    /// <summary>
    /// Deletes the disc folders a stopped build had begun, and the folders
    /// it made for one game's discs if nothing is left in them. Says which
    /// it could not, because something has them open.
    /// </summary>
    /// <remarks>
    /// A disc folder stopped part way is no disc: some of the files, no
    /// menu, no list of what should be there. It looks like one all the
    /// same, and is named like one.
    /// </remarks>
    private List<string> TakeAway(List<string> begun, List<string> ofTheirOwn)
    {
        List<string> stayed = [];

        if (writer is not IRemoveADiscFolder remover)
        {
            return begun;
        }

        foreach (string folder in begun)
        {
            try
            {
                remover.Remove(folder);
            }
            catch (Exception held) when (held is System.IO.IOException or UnauthorizedAccessException)
            {
                stayed.Add(folder);
            }
        }

        foreach (string folder in ofTheirOwn)
        {
            remover.RemoveIfEmpty(folder);
        }

        return stayed;
    }

    /// <summary>
    /// Writes <c>discproject.json</c> beside the discs, so what was built can
    /// be opened again.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Once per build and for the whole project, at the top of the output
    /// folder, which is where v1 put it and therefore where "Open one you
    /// built" looks. It was a step in each disc's pipeline, so a build of
    /// several games that each got a disc wrote one into every game's own
    /// folder, each describing that one game, and nothing at the top: the
    /// compilation could not be opened again, and each of those files carried
    /// every add-on pointed at the wrong game.
    /// </para>
    /// <para>
    /// Beside the discs and not on one. A disc is a copy of a game; the
    /// project is the recipe, and a recipe on the disc is a file on every copy
    /// nobody asked for. After the discs, because nothing written before this
    /// point can be opened again without it, and a build that stops part way
    /// leaves no recipe for discs that were never made.
    /// </para>
    /// </remarks>
    /// <summary>
    /// The recipe alone, with nothing built. Asked for in discwright#98 as a
    /// Save Project button that does not first spend minutes building an ISO
    /// nobody wanted yet.
    /// </summary>
    /// <remarks>
    /// The same file, written the same way to the same place, so "Open one
    /// you built" finds a saved project exactly as it finds a built one. The
    /// folder is made first because a build has made it long before this
    /// point, and a save is the one path where nothing has.
    /// </remarks>
    public void SaveTheRecipe(DiscProject project, Medium medium, string outputFolder)
    {
        if (outputFolder.Length == 0)
        {
            return;
        }

        writer.MakeFolder(outputFolder);
        WriteTheProjectFile(project, medium, outputFolder);
    }

    private void WriteTheProjectFile(DiscProject project, Medium medium, string outputFolder)
    {
        if (outputFolder.Length == 0)
        {
            return;
        }

        writer.WriteText(
            APath.Combine(outputFolder, TheProjectAsJson.FileName),
            TheProjectAsJson.Of(project, madeBy, medium.Key, outputFolder, Now(), medium as AMixOfSizes));
    }

    private async Task<Outcome<BuiltDiscs>> Make(
        DiscProject forThisDisc,
        DiscLayout layout,
        Medium medium,
        string outputFolder,
        IProgress<BuildProgress>? progress,
        List<string> begun,
        CancellationToken ct)
    {
        string label = forThisDisc.Label;
        BuildPipeline pipeline = new(StepsFor());
        List<BuiltDisc> made = [];

        foreach (PlannedDisc disc in layout.Discs)
        {
            ct.ThrowIfCancellationRequested();

            // "disc" on its own, "disc D1" in a set, which is what v1 writes and
            // what anybody who has one of these folders already expects.
            string folder = APath.Combine(
                outputFolder,
                layout.Discs.Count > 1 ? $"disc D{disc.Number}" : "disc");

            // Begun, from here on: whatever was in it is about to go, and
            // what goes into it is this build's.
            begun.Add(folder);

            // Emptied, not just made. Built twice, a file left from the first
            // run is hashed into the second run's checksum list and burned,
            // where it is now correct and permanent.
            try
            {
                writer.EmptyTheFolder(folder);
            }
            catch (TheFolderIsInUse held)
            {
                return Refusals.TheLastBuildIsStillOpen(held.Folder);
            }

            // A folder typed wrong, a stick that is read only, one that was
            // pulled out, a folder of somebody else's: all ordinary, and all
            // of them were said to be a fault worth reporting. Here and not
            // over the whole build, because a file that fails later is
            // another matter and has to name that file.
            catch (Exception wrong) when (wrong is System.IO.IOException or UnauthorizedAccessException or NotSupportedException)
            {
                return Refusals.ThatFolderCannotBeWrittenTo(outputFolder, wrong.Message);
            }

            await pipeline.Run(new BuildContext(forThisDisc, layout, disc, folder, writer), progress, ct);

            made.Add(new BuiltDisc(label, disc.Number, layout.Discs.Count, folder, disc.Bytes));
        }

        WriteTheSetFile(forThisDisc, made, layout, medium, ct);

        return new BuiltDiscs(made);
    }

    /// <summary>
    /// Writes the set file to every disc of a set, after all of them are made.
    /// </summary>
    /// <remarks>
    /// <para>
    /// After, and not as a step, because it describes every file on EVERY disc
    /// and so it cannot be written until every disc has been hashed. It costs
    /// nothing to do it this way: the hashes are read back out of the checksum
    /// lists that were just written, so nothing is hashed twice.
    /// </para>
    /// <para>
    /// The same file on every disc, so any one disc can answer every question
    /// about the set. Somebody who finds disc 2 in a drawer gets a disc that
    /// knows what it belongs to.
    /// </para>
    /// </remarks>
    private void WriteTheSetFile(
        DiscProject project, List<BuiltDisc> made, DiscLayout layout, Medium medium, CancellationToken ct)
    {
        if (made.Count <= 1)
        {
            // A disc on its own is not a set, and telling somebody that one
            // disc of one is all there is would be noise on every disc that
            // never needed it.
            return;
        }

        List<SetEntry> entries = [];

        foreach (BuiltDisc disc in made)
        {
            ct.ThrowIfCancellationRequested();

            string listed = APath.Combine(disc.Folder, ChecksumList.FileName);

            if (!System.IO.File.Exists(listed))
            {
                // No checksum list means nothing to describe the set with, and
                // a set file with no files in it is worse than none.
                return;
            }

            foreach (ReadEntry entry in ChecksumList.Read(System.IO.File.ReadAllText(listed)))
            {
                entries.Add(new SetEntry(
                    disc.Number,
                    entry.RelativePath,
                    entry.Sha256,
                    SizeOf(APath.Combine(disc.Folder, WithBackslashes(entry.RelativePath)))));
            }
        }

        IReadOnlyList<SetJoin> joins = TheFilesThatWereCut(layout, ct);

        foreach (BuiltDisc disc in made)
        {
            writer.WriteText(
                APath.Combine(disc.Folder, SetManifest.FileName),
                SetManifest.For(
                    project.Label, entries, disc.Number, made.Count, medium.Name, Now(), joins,
                    WhatWouldBeMade.TheGamesOnASet(project, layout)));
        }
    }

    /// <summary>
    /// Every file that was cut across discs, with the pieces it goes back
    /// together from and the hash of the whole.
    /// </summary>
    /// <remarks>
    /// The whole file is hashed here, off the source, because nothing on any
    /// disc holds it whole: the checksum lists carry the pieces. It is the
    /// one hash in the set file that proves a join rather than a piece, and
    /// it costs a pass over the file, which on a four gigabyte installer is a
    /// minute. A set with nothing cut costs nothing.
    /// </remarks>
    private IReadOnlyList<SetJoin> TheFilesThatWereCut(DiscLayout layout, CancellationToken ct) =>
    [
        .. layout.Discs
            .SelectMany(disc => disc.Files)
            .Where(file => file.Part is not null)
            .GroupBy(file => file.Source, APath.Comparer)
            .Select(pieces =>
            {
                ct.ThrowIfCancellationRequested();

                PlannedFile[] inOrder = [.. pieces.OrderBy(piece => piece.Part!.Index)];
                string whole = DiscPlanner.TheWholeFileOf(inOrder[0].RelativePath).Replace((char)92, '/');

                return new SetJoin(
                    whole,
                    hasher.Sha256(inOrder[0].Source, ct),
                    inOrder[0].Part!.WholeBytes,
                    [.. inOrder.Select(piece => piece.RelativePath.Replace((char)92, '/'))]);
            })
    ];

    /// <summary>
    /// A path from the checksum list, which writes forward slashes, back as
    /// Windows wants it in order to open the file again.
    /// </summary>
    private static string WithBackslashes(string path) =>
        path.Replace('/', '\\');

    private long SizeOf(string path)
    {
        try
        {
            if (OggAsAWave.AskedAbout(path) is string ogg)
            {
                return SoundsOnDisk.HowBigAsAWave(ogg);
            }

            return files.FolderExists(path) ? files.List(path).Bytes : new System.IO.FileInfo(path).Length;
        }
        catch (System.IO.IOException)
        {
            return 0;
        }
    }
}

/// <summary>Everything a build produced.</summary>
public sealed record BuiltDiscs(IReadOnlyList<BuiltDisc> Discs);

/// <summary>One disc folder, ready to be turned into an image or opened by hand.</summary>
/// <param name="Label">What the disc is called.</param>
/// <param name="Number">From one.</param>
/// <param name="OfDiscs">How many discs this one belongs with. One when it stands alone.</param>
/// <param name="Folder">Where it is.</param>
/// <param name="Bytes">What the game's files on it come to, not counting the menu.</param>
public sealed record BuiltDisc(string Label, int Number, int OfDiscs, string Folder, long Bytes);
