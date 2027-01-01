using System.Runtime.InteropServices;

using DiscWright.Machine;

namespace DiscWright.Platform;

/// <summary>
/// The stage writer with Windows' own copying.
/// </summary>
public sealed class WindowsStageWriter : StageWriterOnDisk
{
    /// <summary>
    /// Copies one file, and gives it up part way when the build is stopped.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The copy is Windows' own, the one <c>File.Copy</c> makes, asked for
    /// directly so that it can be told to stop: it calls back as it goes,
    /// and the answer to the call is whether to carry on. Stopped, Windows
    /// deletes what it had written of the file itself.
    /// </para>
    /// <para>
    /// Nothing else about the copy is different. The file's times and
    /// attributes come across as they always did, an existing file is
    /// written over, and a file that is not there is the same exception.
    /// </para>
    /// </remarks>
    public override void Copy(string source, string destination)
    {
        CancellationToken stop = WhatToWatch();
        stop.ThrowIfCancellationRequested();

        int cancel = 0;

        // Kept in a local for the length of the call, so the collector does
        // not take the delegate while Windows still holds a pointer to it.
        CopyProgressRoutine watching = (_, _, _, _, _, _, _, _, _) => stop.IsCancellationRequested ? Cancel : Continue;

        bool copied = CopyFileEx(AsWindowsWantsIt(source), AsWindowsWantsIt(destination), watching, IntPtr.Zero, ref cancel, 0);
        int why = copied ? 0 : Marshal.GetLastWin32Error();

        GC.KeepAlive(watching);

        if (copied)
        {
            return;
        }

        if (why == RequestAborted || stop.IsCancellationRequested)
        {
            throw new OperationCanceledException(stop);
        }

        throw why switch
        {
            FileNotFound => new FileNotFoundException($"Could not find file '{source}'.", source),
            PathNotFound => new DirectoryNotFoundException($"Could not find a part of the path '{source}' or '{destination}'."),
            AccessDenied => new UnauthorizedAccessException($"Access to the path '{destination}' is denied."),
            _ => new IOException(
                new System.ComponentModel.Win32Exception(why).Message + $" : '{destination}'",
                unchecked((int)0x80070000) | why),
        };
    }

    private const uint Continue = 0;
    private const uint Cancel = 1;
    private const int FileNotFound = 2;
    private const int PathNotFound = 3;
    private const int AccessDenied = 5;
    private const int RequestAborted = 1235;

    /// <summary>
    /// A path Windows will take whatever its length. The framework does this
    /// for every path it is handed; a call made directly has to do it itself,
    /// or a file 260 characters deep copies through <c>File.Copy</c> and not
    /// through here.
    /// </summary>
    private static string AsWindowsWantsIt(string path)
    {
        string full = Path.GetFullPath(path);

        if (full.Length < 248 || full.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            return full;
        }

        return full.StartsWith(@"\\", StringComparison.Ordinal)
            ? @"\\?\UNC\" + full[2..]
            : @"\\?\" + full;
    }

    private delegate uint CopyProgressRoutine(
        long total, long done, long streamTotal, long streamDone, uint stream, uint reason, IntPtr from, IntPtr to, IntPtr data);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "CopyFileExW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CopyFileEx(
        string existing, string made, CopyProgressRoutine? watching, IntPtr data, ref int cancel, uint flags);
}
