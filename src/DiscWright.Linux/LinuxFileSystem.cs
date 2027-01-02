using System.Runtime.InteropServices;
using DiscWright.Core;
using DiscWright.Machine;

namespace DiscWright.Linux;

/// <summary>
/// The folders and files of this computer, as Linux has them.
/// </summary>
/// <remarks>
/// <para>
/// Everything but walking through a folder is the same as on Windows, and is
/// asked of the same class. A folder here can hold what no Windows one does,
/// and each was measured on 2 January 2027:
/// </para>
/// <list type="bullet">
/// <item>A file that is a link to another is common, and was left off the disc
/// without a word. It goes on as the file it leads to.</item>
/// <item>A folder that is a link goes on when it leads somewhere in the same
/// folder, and never round in a circle. One that leads out does not: a game
/// kept by Wine has a link called <c>z:</c> to the whole computer.</item>
/// <item>A pipe, a socket or a device has a name and is no file. Reading a
/// pipe waits for ever for somebody to write, and so did a build.</item>
/// <item>A name that is not text cannot be opened by it. It is listed, with
/// nothing in it, so that a build says it is not there, and does not leave it
/// out.</item>
/// </list>
/// </remarks>
public sealed class LinuxFileSystem : IFileSystem, IListAFolderWhileSomebodyWaits
{
    private static readonly EnumerationOptions _everythingHere = new()
    {
        RecurseSubdirectories = false,
        AttributesToSkip = 0,

        // As on Windows: a folder with one corner nobody may read still gives
        // the rest of the game.
        IgnoreInaccessible = true,
    };

    private readonly WindowsFileSystem _same = new();

    public bool FolderExists(string path) => _same.FolderExists(path);

    public bool FileExists(string path) => _same.FileExists(path);

    public string? ReadText(string path) => _same.ReadText(path);

    /// <inheritdoc />
    public byte[]? ReadBytes(string path) => _same.ReadBytes(path);

    public long? RoomAt(string folder) => _same.RoomAt(folder);

    public FolderListing List(string path) => Walk(path, goingDown: true, null, CancellationToken.None);

    public FolderListing List(string path, Action<int> filesSoFar, CancellationToken whenToStop) =>
        Walk(path, goingDown: true, filesSoFar, whenToStop);

    public FolderListing ListHere(string path) => Walk(path, goingDown: false, null, CancellationToken.None);

    private static FolderListing Walk(string path, bool goingDown, Action<int>? filesSoFar, CancellationToken stop)
    {
        string root = Path.GetFullPath(path);
        List<ListedFile> found = [];

        Into(root, [WhereItReallyIs(root)]);

        // Windows' slashes, because this is what a file is called on the disc.
        found.Sort(InWindowsOrder.Comparer);

        return new FolderListing(Path.TrimEndingDirectorySeparator(root), found);

        // The folders above are where they really are, each of them, so that a
        // link to one of them is known for the circle it is.
        void Into(string folder, IReadOnlyList<string> above)
        {
            foreach (string each in Directory.EnumerateFileSystemEntries(folder, "*", _everythingHere))
            {
                // Asked at every one, so a drive somebody pointed at by
                // mistake is let go of at once.
                stop.ThrowIfCancellationRequested();

                WhatItIs what = Look(each, out long bytes);

                if (what is WhatItIs.AFile or WhatItIs.CannotBeOpenedByItsName)
                {
                    found.Add(new ListedFile(Path.GetRelativePath(root, each).Replace('/', '\\'), bytes));
                    filesSoFar?.Invoke(found.Count);
                }
                else if (what is WhatItIs.AFolder && goingDown)
                {
                    bool isALink = new DirectoryInfo(each).LinkTarget is not null;
                    string really = isALink ? WhereItReallyIs(each) : Path.Combine(above[^1], Path.GetFileName(each));

                    if (!isALink || (IsIn(above[0], really) && !above.Any(one => one == really || IsIn(really, one))))
                    {
                        Into(each, [.. above, really]);
                    }
                }
            }
        }
    }

    private static bool IsIn(string folder, string path) =>
        path.StartsWith(folder.TrimEnd('/') + "/", StringComparison.Ordinal);

    private static WhatItIs Look(string path, out long bytes)
    {
        bytes = 0;

        // Through links, to what they lead to.
        if (Statx(AtTheWholePath, path, 0, TheKindAndTheSize, out Stat said) != 0)
        {
            // A name that is not text comes with this letter in the place of
            // what could not be read. Anything else here leads nowhere, or has
            // gone in this moment.
            return path.Contains('\uFFFD', StringComparison.Ordinal) ? WhatItIs.CannotBeOpenedByItsName : WhatItIs.NothingToRead;
        }

        bytes = (long)said.Size;

        return (said.Mode & TheKinds) switch
        {
            AFileOfBytes => WhatItIs.AFile,
            AFolderOfFiles => WhatItIs.AFolder,
            _ => WhatItIs.NothingToRead,
        };
    }

    /// <summary>The place with every link on the way to it followed.</summary>
    private static string WhereItReallyIs(string path)
    {
        nint said = RealPath(path, 0);

        try
        {
            return Marshal.PtrToStringUTF8(said) ?? path;
        }
        finally
        {
            Free(said);
        }
    }

    private enum WhatItIs
    {
        NothingToRead,
        AFile,
        AFolder,
        CannotBeOpenedByItsName,
    }

    private const int AtTheWholePath = -100;
    private const uint TheKindAndTheSize = 0x1 | 0x200;
    private const int TheKinds = 0xF000;
    private const int AFileOfBytes = 0x8000;
    private const int AFolderOfFiles = 0x4000;

    /// <summary>What the system says of a file, the two parts used here, in the room it wants for the rest.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct Stat
    {
        [FieldOffset(28)]
        public ushort Mode;

        [FieldOffset(40)]
        public ulong Size;
    }

    [DllImport("libc", EntryPoint = "statx", CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    private static extern int Statx(int from, string path, int how, uint what, out Stat said);

    [DllImport("libc", EntryPoint = "realpath", CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    private static extern nint RealPath(string path, nint into);

    [DllImport("libc", EntryPoint = "free")]
    private static extern void Free(nint what);
}
