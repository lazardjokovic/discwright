using DiscWright.Machine;

namespace DiscWright.Linux;

/// <summary>
/// The stage writer with a copy that can be stopped on Linux.
/// </summary>
/// <remarks>
/// <c>File.Copy</c> cannot be told to stop, and one file of a game can take
/// minutes. So it is read and written a piece at a time. Who may read or
/// write a file is not carried over: a game out of a read only folder made a
/// disc folder that the next build could not take away again.
/// </remarks>
public sealed class LinuxStageWriter : StageWriterOnDisk
{
    private const int Piece = 1024 * 1024;

    public override void Copy(string source, string destination)
    {
        CancellationToken stop = WhatToWatch();
        stop.ThrowIfCancellationRequested();

        using FileStream from = new(source, FileMode.Open, FileAccess.Read, FileShare.Read, 0, FileOptions.SequentialScan);

        // For nobody else while it is written. That is also what refuses a
        // file copied onto itself, through a link too, before it is emptied.
        using FileStream to = new(destination, FileMode.Create, FileAccess.Write, FileShare.None, 0);

        try
        {
            byte[] piece = new byte[Piece];

            for (int read; (read = from.Read(piece)) > 0;)
            {
                stop.ThrowIfCancellationRequested();
                to.Write(piece, 0, read);
            }
        }
        catch
        {
            // Half a file is worse than none: it has the right name.
            File.Delete(destination);
            throw;
        }

        // The time it was written, as Windows carries it over. The menu does
        // not ask, and somebody looking at the disc does.
        try
        {
            File.SetLastWriteTimeUtc(to.SafeFileHandle, File.GetLastWriteTimeUtc(from.SafeFileHandle));
        }
        catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
        {
            // Some drives let a file be written and not dated. The file is
            // whole, and no disc fails for its date.
        }
    }
}
