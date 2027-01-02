using DiscWright.Core;

namespace DiscWright.Machine;

/// <summary>
/// Reads folders off the real disk.
/// </summary>
public sealed class WindowsFileSystem : IFileSystem, IListAFolderWhileSomebodyWaits
{
    public bool FolderExists(string path) => Directory.Exists(path);

    public bool FileExists(string path) => File.Exists(path);

    /// <inheritdoc />
    public byte[]? ReadBytes(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            // An icon that will not be read is a disc with a plain icon on
            // Linux, which is an answer rather than a crash.
            return null;
        }
    }

    /// <inheritdoc />
    public string? ReadText(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException)
        {
            // A disc that will not give up its checksum list is a disc that
            // cannot be checked, which is an answer rather than a crash.
            return null;
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// What is free to whoever is asking, which on a drive with quotas is
    /// less than what is free on it, and is the figure that matters.
    /// </remarks>
    public long? RoomAt(string folder)
    {
        try
        {
            // A whole path from the other system, out of a project made there,
            // is not a place on this one. Nor is nothing at all.
            if (string.IsNullOrWhiteSpace(folder) || (APath.IsPathRooted(folder) && !Path.IsPathRooted(folder)))
            {
                return null;
            }

            // On Windows a drive is known by its letter, whatever comes after
            // it. On Linux any folder can be a drive of its own, so the one
            // that counts is the nearest that is there.
            string? there = Path.GetFullPath(folder);
            DriveInfo drive = new(there);

            while (!drive.IsReady && (there = Path.GetDirectoryName(there)) is not null)
            {
                drive = new DriveInfo(there);
            }

            return drive.IsReady ? drive.AvailableFreeSpace : null;
        }
        catch (Exception wrong) when (wrong is IOException or UnauthorizedAccessException
                                          or ArgumentException or NotSupportedException)
        {
            // A share, a drive that has gone, a path that is no path: the
            // answer is that it cannot be told, and that stops nobody.
            return null;
        }
    }

    public FolderListing List(string path) => Walk(path, goingDown: true);

    /// <inheritdoc />
    public FolderListing List(string path, Action<int> filesSoFar, CancellationToken whenToStop) =>
        Walk(path, goingDown: true, filesSoFar, whenToStop);

    /// <inheritdoc />
    public FolderListing ListHere(string path) => Walk(path, goingDown: false);

    private static FolderListing Walk(
        string path, bool goingDown, Action<int>? filesSoFar = null, CancellationToken stop = default)
    {
        // NOT trimmed of its trailing separator. A drive root trimmed to "E:"
        // is not the root of E: at all, it is "wherever the process last was on
        // drive E", and Windows hands back paths with no separator in them. The
        // old arithmetic then sliced one character too many off every name, so
        // a disc read back held "utorun.inf" and nothing matched anything. It
        // only ever showed up at a root, which is the one place a disc is read.
        string root = Path.GetFullPath(path);

        EnumerationOptions howToWalk = new()
        {
            RecurseSubdirectories = goingDown,

            // Two decisions in one setting, because this is the only knob there
            // is. The default skips hidden and system files; those are INCLUDED
            // here, because a game folder has them and a disc missing them is a
            // disc missing part of the game, which is why v1 walks with -Force.
            //
            // Reparse points are skipped instead: junctions and directory
            // symlinks. A folder linking back to its own parent would otherwise
            // be walked until the path ran out of room, and one linking
            // somewhere else would quietly put that somewhere else on the disc.
            AttributesToSkip = FileAttributes.ReparsePoint,

            // A folder we cannot open is skipped rather than thrown over.
            // Somebody picking a folder with one unreadable corner should get
            // the rest of their game, not a dialog about an access denial they
            // can do nothing about.
            IgnoreInaccessible = true
        };

        List<ListedFile> found = [];

        foreach (string file in Directory.EnumerateFiles(root, "*", howToWalk))
        {
            // Asked before every file, so a drive somebody pointed at by
            // mistake is let go of at once and not when it has been walked.
            stop.ThrowIfCancellationRequested();

            long bytes;

            try
            {
                bytes = new FileInfo(file).Length;
            }
            catch (IOException)
            {
                // It was there a moment ago and is not now. Left out rather
                // than guessed at: a file of unknown size cannot be planned.
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }

            // Worked out rather than sliced, because the length of the root
            // is not the same as where the name starts.
            //
            // Written with Windows' slashes on every system. This is what a
            // file will be called on the disc, and what a project file says,
            // and both have to read the same wherever they were made.
            found.Add(new ListedFile(
                Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '\\'), bytes));
            filesSoFar?.Invoke(found.Count);
        }

        // What a Windows disk does by itself and a Linux one does not. On
        // Windows this finds the list in order already.
        found.Sort(InWindowsOrder.Comparer);

        // Reported without its trailing separator, which is what the rest of
        // the program has always been given, except on a root, where there is
        // nothing to take off.
        return new FolderListing(Path.TrimEndingDirectorySeparator(root), found);
    }
}
