using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Folders looked through before anything is asked about them, away from
/// the window, so the window can say how far it has got and offer to stop.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> The owner, 14 December 2026, asked
/// whether pointing at a drive with a great many folders breaks the app. It
/// did not crash, but every file was listed on the window's own thread: the
/// whole of this machine's C: took three minutes, and for those minutes the
/// window did not answer, said nothing and could not be stopped.
/// </para>
/// <para>
/// <strong>What it owns.</strong> How many files have been found so far and
/// in which folder, the words for that, and the listings once they are made.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The disk, through
/// <see cref="IListAFolderWhileSomebodyWaits"/> when the disk can say how far
/// it is, and through <see cref="IFileSystem"/> when it cannot.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never decides what a folder is or
/// what goes on the disc. It hands back a disk that already knows the
/// listings, and everything that took folders on before takes them on from
/// that, unchanged. Stopped, it hands back nothing, and nothing was added.
/// </para>
/// </remarks>
public sealed class LookingThroughAFolder(IFileSystem disk)
{
    private int _filesSoFar;
    private string _folder = string.Empty;

    /// <summary>How many files have been found so far, in every folder looked through.</summary>
    public int FilesSoFar => Volatile.Read(ref _filesSoFar);

    /// <summary>The folder being looked through now.</summary>
    public string Folder => Volatile.Read(ref _folder);

    /// <summary>
    /// Looks through each folder, and answers with a disk that knows what was
    /// found, or with nothing when it was told to stop.
    /// </summary>
    /// <remarks>
    /// Run away from the window. A folder that is not there is left for
    /// whatever takes the folders on to say so, as it always has.
    /// </remarks>
    public IFileSystem? Through(IReadOnlyList<string> folders, CancellationToken stop)
    {
        List<FolderListing> made = [];
        int before = 0;

        try
        {
            foreach (string folder in folders)
            {
                stop.ThrowIfCancellationRequested();

                if (!disk.FolderExists(folder))
                {
                    continue;
                }

                Volatile.Write(ref _folder, folder);

                int counted = before;
                FolderListing listing = disk is IListAFolderWhileSomebodyWaits watched
                    ? watched.List(folder, files => Volatile.Write(ref _filesSoFar, counted + files), stop)
                    : disk.List(folder);

                before += listing.Files.Count;
                Volatile.Write(ref _filesSoFar, before);
                made.Add(listing);
            }
        }
        catch (OperationCanceledException)
        {
            return null;
        }

        return new TheListingsAlreadyMade(disk, made);
    }

    /// <summary>What the window says while somebody waits.</summary>
    public string InWords(int seconds) => InWords(Folder, FilesSoFar, seconds);

    /// <summary>
    /// The folder by its name, or the drive by its letter, how many files so
    /// far, and how long it has been once that is worth saying.
    /// </summary>
    public static string InWords(string folder, int files, int seconds)
    {
        string trimmed = folder.TrimEnd('\\', '/');
        string named = APath.GetFileName(trimmed);

        return "Looking through " + (named.Length > 0 ? named : trimmed.Length > 0 ? trimmed : "the folder") + ". "
            + (files == 1 ? "1 file" : files.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " files")
            + " so far"
            + (seconds < 2 ? "." : seconds < 120 ? ", " + seconds + " seconds." : ", " + (seconds / 60) + " minutes.");
    }
}

/// <summary>
/// A disk that already knows what some folders hold, and asks the real one
/// about everything else.
/// </summary>
/// <remarks>
/// A folder inside one that was looked through is answered from that
/// listing too: taking a folder of games apart asks about each game in it,
/// and walking each again would be the wait all over again.
/// </remarks>
public sealed class TheListingsAlreadyMade(IFileSystem behind, IReadOnlyList<FolderListing> made) : IFileSystem
{
    public bool FolderExists(string path) => behind.FolderExists(path);

    public bool FileExists(string path) => behind.FileExists(path);

    public string? ReadText(string path) => behind.ReadText(path);

    /// <inheritdoc />
    public byte[]? ReadBytes(string path) => behind.ReadBytes(path);

    public long? RoomAt(string folder) => behind.RoomAt(folder);

    public FolderListing ListHere(string path) => behind.ListHere(path);

    public FolderListing List(string path)
    {
        string wanted = APath.InOneForm(path);
        StringComparison asItsSystem = APath.HowNamesAreCompared(wanted);

        foreach (FolderListing listing in made)
        {
            string held = APath.InOneForm(listing.Path);

            if (string.Equals(held, wanted, asItsSystem))
            {
                return listing;
            }

            // A drive's root keeps its separator, so "C:\" holds "C:\Games".
            string above = held[^1] is '/' or '\\' ? held : held + (APath.IsFromLinux(held) ? '/' : '\\');

            if (wanted.StartsWith(above, asItsSystem))
            {
                // What is inside a listing is written one way, whichever
                // system the folder is on.
                string within = wanted[above.Length..].Replace('/', '\\') + '\\';

                return new FolderListing(
                    wanted,
                    [
                        .. listing.Files
                            .Where(file => file.RelativePath.Replace('/', '\\')
                                .StartsWith(within, asItsSystem))
                            .Select(file => file with { RelativePath = file.RelativePath[within.Length..] })
                    ]);
            }
        }

        return behind.List(path);
    }
}
