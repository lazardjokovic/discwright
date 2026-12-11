namespace DiscWright.Core;

/// <summary>
/// Reads a burned disc and compares every file on it with the folder it was
/// built from.
/// </summary>
/// <remarks>
/// <para>
/// <strong>Written is not the same as readable.</strong> A write that reports
/// success can still produce a disc with a file that will not come back off it,
/// and the only way to know is to read the disc, not a copy of it and not the
/// image it came from.
/// </para>
/// <para>
/// Hashed rather than compared byte by byte, because the hash is the same
/// answer the disc's own checksum list gives and somebody can repeat it by hand
/// with sha256sum.
/// </para>
/// </remarks>
public static class TheDiscAgainstWhatWasBuilt
{
    public static Task<DiscCheck> Check(
        string discRoot,
        string staged,
        IFileSystem files,
        IHasher hasher,
        IProgress<CheckProgress>? progress,
        CancellationToken ct,
        TimeSpan? sayAWaitAfter = null)
    {
        return Task.Run(() => Reading(discRoot, staged, files, hasher, progress, sayAWaitAfter ?? TheWaitForAFile.SaidAfter, ct), ct);
    }

    private static DiscCheck Reading(
        string discRoot,
        string staged,
        IFileSystem files,
        IHasher hasher,
        IProgress<CheckProgress>? progress,
        TimeSpan sayAWaitAfter,
        CancellationToken ct)
    {
        if (!files.FolderExists(discRoot))
        {
            return new DiscCheck(0, [discRoot], [], [], [], "The disc could not be read at all.");
        }

        FolderListing shouldBe = files.List(staged);
        FolderListing isThere = files.List(discRoot);

        Dictionary<string, ListedFile> onTheDisc = new(StringComparer.OrdinalIgnoreCase);

        foreach (ListedFile file in isThere.Files)
        {
            onTheDisc[Tidied(file.RelativePath)] = file;
        }

        List<string> missing = [];
        List<string> wrongSize = [];
        List<string> wrongContents = [];
        List<string> unreadable = [];

        int done = 0;
        int matched = 0;

        // Counted in bytes, because one file can be most of a disc: the owner
        // watched "checking the disc, 5 of 41" sit still for two and a half
        // minutes on a 600 MB piece on 2026-11-10 and took it for stuck.
        long bytesInAll = shouldBe.Files.Sum(file => file.Bytes);
        long bytesBefore = 0;

        foreach (ListedFile wanted in shouldBe.Files)
        {
            ct.ThrowIfCancellationRequested();

            string where = Tidied(wanted.RelativePath);
            int number = ++done;
            long before = bytesBefore;
            bytesBefore += wanted.Bytes;
            progress?.Report(new CheckProgress(number, shouldBe.Files.Count, wanted.RelativePath, before, bytesInAll));

            if (!onTheDisc.TryGetValue(where, out ListedFile? found))
            {
                missing.Add(wanted.RelativePath);
                continue;
            }

            // Checked before hashing, because a wrong size is the same answer
            // for none of the reading time.
            if (found.Bytes != wanted.Bytes)
            {
                wrongSize.Add(wanted.RelativePath);
                continue;
            }

            try
            {
                // The disc's copy is the slow read, so it is the one that says
                // how far it has got. Read twice before it counts as
                // unreadable: a worn rewritable can fail one pass and give
                // the bytes on the next, the drive's own retries having had
                // another go at the same sectors.
                string onDisc;

                using (TheWaitForAFile? wait = progress is null ? null : new TheWaitForAFile(
                    progress,
                    seconds => new CheckProgress(number, shouldBe.Files.Count, wanted.RelativePath, before, bytesInAll, seconds),
                    sayAWaitAfter,
                    TheWaitForAFile.SaidEvery))
                {
                    onDisc = HashedTwiceIfNeeded(() => hasher.Sha256(
                        System.IO.Path.Combine(discRoot, found.RelativePath),
                        progress is null
                            ? null
                            : new AsItReads(read =>
                            {
                                wait?.Arrived();
                                progress.Report(new CheckProgress(
                                    number, shouldBe.Files.Count, wanted.RelativePath, before + read, bytesInAll));
                            }),
                        ct));
                }
                string built = hasher.Sha256(System.IO.Path.Combine(staged, wanted.RelativePath), ct);

                if (string.Equals(onDisc, built, StringComparison.OrdinalIgnoreCase))
                {
                    matched++;
                }
                else
                {
                    wrongContents.Add(wanted.RelativePath);
                }
            }
            catch (Exception wrong) when (wrong is System.IO.IOException or UnauthorizedAccessException)
            {
                // The one failure this exists to catch: the file is on the disc,
                // it is the right size, and the drive cannot read it back.
                unreadable.Add(wanted.RelativePath);
            }
        }

        // Anything on the disc that nobody put there. Not a failure on its own,
        // but worth saying: it means the disc was not blank, or something else
        // wrote to it.
        List<string> unexpected =
        [
            .. onTheDisc.Keys
                .Except(shouldBe.Files.Select(file => Tidied(file.RelativePath)), StringComparer.OrdinalIgnoreCase)
        ];

        return new DiscCheck(matched, unreadable, missing, unexpected, wrongSize.Concat(wrongContents).ToList(), null)
        {
            ReadIn = TheDriveOf(discRoot)
        };
    }

    /// <summary>A read of the disc, and one more when the first will not come back.</summary>
    private static string HashedTwiceIfNeeded(Func<string> reading)
    {
        try
        {
            return reading();
        }
        catch (Exception wrong) when (wrong is System.IO.IOException or UnauthorizedAccessException)
        {
            return reading();
        }
    }

    /// <summary>"D:" out of "D:\", or the folder as it is when it is not a drive.</summary>
    public static string TheDriveOf(string discRoot)
    {
        string root = System.IO.Path.GetPathRoot(discRoot) ?? string.Empty;

        return root.Length > 0 && string.Equals(root.TrimEnd((char)92), discRoot.TrimEnd((char)92), StringComparison.OrdinalIgnoreCase)
            ? root.TrimEnd((char)92)
            : discRoot;
    }

    /// <summary>
    /// A path written the one way, since a disc gives them back with whichever
    /// separator its file system uses.
    /// </summary>
    private static string Tidied(string relativePath) =>
        relativePath.Replace('/', (char)92).TrimStart((char)92);
}

/// <summary>What reading the disc back found.</summary>
/// <param name="Matched">How many files came back exactly as built.</param>
/// <param name="Unreadable">On the disc, the right size, and will not read.</param>
/// <param name="Missing">Built, and not on the disc at all.</param>
/// <param name="Unexpected">On the disc, and nobody put them there.</param>
/// <param name="Wrong">On the disc, and not what was built.</param>
/// <param name="WhyNot">Why nothing could be checked, when nothing could.</param>
public sealed record DiscCheck(
    int Matched,
    IReadOnlyList<string> Unreadable,
    IReadOnlyList<string> Missing,
    IReadOnlyList<string> Unexpected,
    IReadOnlyList<string> Wrong,
    string? WhyNot)
{
    /// <summary>
    /// The drive the disc was read in, when it is known, so a disc one drive
    /// cannot read is said to be that, and not simply bad.
    /// </summary>
    public string? ReadIn { get; init; }

    /// <summary>
    /// Whether the disc is the disc.
    /// </summary>
    /// <remarks>
    /// Something extra on it does not make it wrong. Everything that was meant
    /// to be there being there, readable, and the same, does make it right.
    /// </remarks>
    public bool Good =>
        WhyNot is null && Unreadable.Count == 0 && Missing.Count == 0 && Wrong.Count == 0 && Matched > 0;

    /// <summary>What to say about it, in one line.</summary>
    public string InWords
    {
        get
        {
            if (WhyNot is not null)
            {
                return WhyNot;
            }

            if (Good)
            {
                return Unexpected.Count == 0
                    ? $"All {Matched} files on the disc are exactly what was built."
                    : $"All {Matched} files are exactly what was built. {Unexpected.Count} more were already on the disc.";
            }

            // ONLY UNREADABLE, the case the owner met on 2026-11-10: D: could
            // not read one file of a worn CD-RW, Windows logged seven bad
            // blocks on it, and VSO Inspector then read the same disc as good
            // in E:. Both were right, about different drives. "Not the disc it
            // was meant to be" was wrong about a disc another drive reads.
            if (Unreadable.Count > 0 && Missing.Count == 0 && Wrong.Count == 0)
            {
                return $"{ReadIn ?? "The drive"} could not read {Files(Unreadable.Count)} back, "
                    + $"even on a second try:{Naming()} A worn rewritable can read in one drive and not another, "
                    + "so this disc may work elsewhere, but do not rely on it. Burn it again, ideally on a fresh disc.";
            }

            List<string> wrong = [];

            if (Unreadable.Count > 0)
            {
                wrong.Add($"{Files(Unreadable.Count)} could not be read off it");
            }

            if (Missing.Count > 0)
            {
                wrong.Add($"{Files(Missing.Count)} did not reach it");
            }

            if (Wrong.Count > 0)
            {
                wrong.Add($"{Files(Wrong.Count)} came back different");
            }

            // Named, and not only counted. "2 could not be read off the disc"
            // is a figure somebody can do nothing with: it does not even say
            // 2 of what, and it reads as a disc number. Which files they are
            // is the difference between a disc to throw away and a game that
            // was going to fail to install.
            return "This disc is not the disc it was meant to be: "
                + string.Join(", ", wrong) + "." + Naming();
        }
    }

    /// <summary>Which files, up to a few of them.</summary>
    /// <remarks>
    /// Three, because this goes in a box somebody reads rather than a log
    /// somebody searches, and a disc that went wrong usually went wrong in
    /// hundreds of files at once.
    /// </remarks>
    private string Naming()
    {
        string[] named = [.. Unreadable.Concat(Missing).Concat(Wrong).Take(3)];

        if (named.Length == 0)
        {
            return string.Empty;
        }

        int more = Unreadable.Count + Missing.Count + Wrong.Count - named.Length;

        return " " + string.Join(", ", named) + (more > 0 ? $", and {more} more." : ".");
    }

    /// <summary>A count of files, with the word on it.</summary>
    private static string Files(int how) => how == 1 ? "1 file" : $"{how} files";
}

/// <summary>How far through reading the disc back.</summary>
/// <param name="BytesDone">Read so far, the file being read included, or 0 when not counted.</param>
/// <param name="BytesInAll">What the whole check reads, or 0 when not counted.</param>
/// <param name="Waited">Whole seconds this file has given nothing at all, or 0. See <see cref="TheWaitForAFile"/>.</param>
public sealed record CheckProgress(int Done, int OfFiles, string File, long BytesDone = 0, long BytesInAll = 0, int Waited = 0)
{
    /// <summary>By the bytes when they are counted, by the files when not.</summary>
    public double HowFar => BytesInAll > 0
        ? Math.Min(1.0, (double)BytesDone / BytesInAll)
        : OfFiles == 0 ? 0 : (double)Done / OfFiles;

    /// <summary>The bytes as a whole percentage, never 100 until it is finished.</summary>
    public int Percent => (int)Math.Min(99, Math.Floor(HowFar * 100));

    public override string ToString() => (BytesInAll > 0
        ? $"checking the disc, {Percent}%, file {Done} of {OfFiles}: {File}"
        : $"checking the disc, {Done} of {OfFiles}: {File}")
        + (Waited > 0
            ? $", waiting {Waited} s for Windows to let it be read. A program is checked for viruses first, which can take a minute or two for a big one."
            : string.Empty);
}

/// <summary>
/// Bytes read, said straight away on the thread that read them.
/// </summary>
/// <remarks>
/// Not a <c>Progress&lt;T&gt;</c>, which would post each report to another
/// thread and could land it after the check had moved to the next file.
/// </remarks>
internal sealed class AsItReads(Action<long> said) : IProgress<long>
{
    public void Report(long value) => said(value);
}
