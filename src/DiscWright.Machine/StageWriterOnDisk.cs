using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Core.Video;

namespace DiscWright.Machine;

/// <summary>
/// Puts things into the folder that becomes a disc, on the real disk.
/// </summary>
public abstract class StageWriterOnDisk : IStageWriter, IRemoveADiscFolder, IListenForAStop
{
    // What a copy watches while it runs. Written from the thread that starts
    // a build and read from the one that copies.
    private CancellationToken _stop;
    private readonly object _guard = new();

    public void StopWhen(CancellationToken stopped)
    {
        lock (_guard)
        {
            _stop = stopped;
        }
    }

    /// <summary>The stop to listen for while something is copied.</summary>
    protected CancellationToken WhatToWatch()
    {
        lock (_guard)
        {
            return _stop;
        }
    }

    /// <summary>
    /// The same bite the hasher reads in, for the same reason: larger stopped
    /// helping and starts costing memory on a machine doing something else.
    /// </summary>
    private const int Bite = 1024 * 1024;

    /// <summary>
    /// UTF-8 with no byte order mark. A mark turns up as three characters in
    /// front of the first line of anything not expecting one, and the checksum
    /// list is read by tools that are not.
    /// </summary>
    private static readonly UTF8Encoding Utf8WithoutAMark = new(false);

    public void MakeFolder(string path) => Directory.CreateDirectory(path);

    /// <summary>
    /// How long a folder something holds is tried again before it is said to
    /// be in use.
    /// </summary>
    public static readonly TimeSpan HowLongAClosingMenuTakes = TimeSpan.FromSeconds(3);

    /// <summary>
    /// The only destructive thing this program does, so it is deliberately
    /// narrow: it refuses anything that is not a staging folder this program
    /// named.
    /// </summary>
    /// <remarks>
    /// A guard rather than trust. The path comes from inside this program
    /// today, and the day somebody wires an output folder straight through to
    /// it by mistake, the mistake is a thrown exception rather than somebody's
    /// documents.
    /// </remarks>
    public void EmptyTheFolder(string path)
    {
        // The rule itself is in Core, so the fake the tests use obeys the
        // same one. It did not once, and a preview that wrote nothing at
        // all passed eighteen tests.
        if (!WhatMayBeEmptied.Allows(path, Path.GetTempPath()))
        {
            throw new ArgumentException(
                $"Refusing to empty {path}: only a staging folder called \"disc\" or \"disc DN\", or a preview "
                    + "folder under the temporary folder, may be emptied.",
                nameof(path));
        }

        if (Directory.Exists(path))
        {
            // Moved aside first, and only then deleted. Windows refuses to
            // move a folder that anything holds open, the working folder of a
            // menu started from it included, and a refused move has changed
            // nothing. A recursive delete took every file it could and then
            // failed on the folder, leaving the last build half gone behind a
            // "Something went wrong" (xniwo, discwright#98, 15 November).
            string aside = path.TrimEnd('\\', '/') + ".going-" + Guid.NewGuid().ToString("N")[..8];
            MoveAside(path, aside);
            Directory.Delete(aside, recursive: true);
        }

        Directory.CreateDirectory(path);
    }

    /// <summary>
    /// Deletes a disc folder outright, for a build that keeps only its image.
    /// </summary>
    /// <remarks>
    /// The same guard as emptying one and the same way of going about it:
    /// moved aside first, so a folder something has open is refused whole
    /// and not half deleted.
    /// </remarks>
    public void Remove(string discFolder)
    {
        if (!WhatMayBeEmptied.Allows(discFolder, Path.GetTempPath()))
        {
            throw new ArgumentException(
                $"Refusing to delete {discFolder}: only a staging folder called \"disc\" or \"disc DN\" may be deleted.",
                nameof(discFolder));
        }

        if (!Directory.Exists(discFolder))
        {
            return;
        }

        string aside = discFolder.TrimEnd('\\', '/') + ".going-" + Guid.NewGuid().ToString("N")[..8];
        MoveAside(discFolder, aside);
        Directory.Delete(aside, recursive: true);
    }

    /// <summary>
    /// Moves a folder aside, trying again for a few seconds while something
    /// still holds it, and only then says it is in use.
    /// </summary>
    /// <remarks>
    /// Seen on 21 December 2026 with a menu really playing its tune, which the
    /// test machine cannot do: Arrange the menu pressed again with the page
    /// and a menu from Try it open. Both were closed first, and the fourth
    /// time still said "A menu opened before is still open" with none open.
    /// The page is waited for when it is closed; the menus it opened end a
    /// moment after it, and one of them still held the tune when the folder
    /// was moved. A menu really left open holds it for good and is still
    /// refused, a few seconds later.
    /// </remarks>
    private static void MoveAside(string path, string aside)
    {
        Stopwatch trying = Stopwatch.StartNew();

        while (true)
        {
            try
            {
                Directory.Move(path, aside);
                return;
            }
            catch (Exception held) when (held is IOException or UnauthorizedAccessException)
            {
                if (trying.Elapsed >= HowLongAClosingMenuTakes)
                {
                    throw new TheFolderIsInUse(path, held.Message, held);
                }

                Thread.Sleep(150);
            }
        }
    }

    /// <summary>
    /// Copies one file, with its times, and gives it up part way when the
    /// build is stopped: that is an <see cref="OperationCanceledException"/>,
    /// and nothing of the file is left.
    /// </summary>
    /// <remarks>
    /// The one thing each system does its own way. An existing file is
    /// written over, and a file that is not there is a
    /// <see cref="FileNotFoundException"/>.
    /// </remarks>
    public abstract void Copy(string source, string destination);

    public void RemoveIfEmpty(string folder)
    {
        try
        {
            if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder, recursive: false);
            }
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
            // Then it stays. An empty folder left behind is nothing to
            // stop anybody for.
        }
    }

    public void RemoveTheImage(string imagePath)
    {
        if (!string.Equals(Path.GetExtension(imagePath), ".iso", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Refusing to delete {imagePath}: only a disc image, a file whose name ends in .iso, may be deleted.",
                nameof(imagePath));
        }

        if (File.Exists(imagePath))
        {
            File.Delete(imagePath);
        }
    }

    public void CopyPart(string source, long offset, long bytes, string destination)
    {
        using FileStream from = new(source, FileMode.Open, FileAccess.Read, FileShare.Read, Bite, FileOptions.SequentialScan);
        using FileStream to = new(destination, FileMode.Create, FileAccess.Write, FileShare.None, Bite);

        from.Seek(offset, SeekOrigin.Begin);

        byte[] buffer = new byte[Bite];
        long left = bytes;
        CancellationToken stop = WhatToWatch();

        while (left > 0)
        {
            // Between one bite and the next, so a stop is heard within a
            // megabyte and not at the end of a piece that may be gigabytes.
            // What was written of the piece goes with its disc folder.
            stop.ThrowIfCancellationRequested();

            // Trimmed to what is left, not to the buffer. Reading a whole
            // megabyte when 300 KB was asked for is how a part that copied
            // perfectly comes back as damaged.
            int want = (int)Math.Min(buffer.Length, left);
            int read = from.Read(buffer, 0, want);

            if (read <= 0)
            {
                throw new IOException($"{source} ended {left} bytes before the part did.");
            }

            to.Write(buffer, 0, read);
            left -= read;
        }
    }

    /// <inheritdoc />
    /// <summary>Unpacks an OGG straight into the file, and gives it up when the build is stopped.</summary>
    public void WriteAsAWave(string ogg, string destination)
    {
        using FileStream held = new(ogg, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 65536);
        using FileStream wave = new(destination, FileMode.Create, FileAccess.Write, FileShare.None, Bite);
        OggAsAWave.Write(held, wave, WhatToWatch());
    }

    /// <inheritdoc />
    /// <summary>The video's pictures and nothing else of it, given up when the build is stopped.</summary>
    public bool WriteAVideo(string video, string destination)
    {
        try
        {
            using FileStream held = new(video, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 65536);
            using FileStream written = new(destination, FileMode.Create, FileAccess.Write, FileShare.None, Bite);

            AVideoForTheMenu.Write(held, written, WhatToWatch());

            return true;
        }
        catch (InvalidDataException)
        {
            File.Delete(destination);

            return false;
        }
    }

    public void WriteBytes(string path, byte[] bytes) => File.WriteAllBytes(path, bytes);

    public void WriteText(string path, string text) =>
        File.WriteAllText(path, text, Utf8WithoutAMark);

    /// <summary>
    /// The one file written in the system ANSI codepage, because AutoRun reads
    /// it that way and has no Unicode mode at all.
    /// </summary>
    public void WriteAutorunText(string path, string text) =>
        File.WriteAllText(path, text, WindowsAutorunEncoding.ForAutorunFiles);
}
