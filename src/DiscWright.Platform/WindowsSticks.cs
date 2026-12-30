using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

using DiscWright.Core;

using Microsoft.Win32.SafeHandles;

namespace DiscWright.Platform;

/// <summary>
/// The USB sticks, memory cards and USB drives on this machine, and a copy
/// onto one.
/// </summary>
/// <remarks>
/// <para>
/// A stick calls itself removable. A USB hard drive calls itself fixed, the
/// same as the drive Windows is on, so a fixed one is asked which bus it is
/// on, and only one on USB is offered. The drive Windows is on never is.
/// </para>
/// <para>
/// <strong>Written through, a few megabytes at a time.</strong> Left to
/// itself Windows takes a file into memory in a moment and writes it to the
/// stick for minutes afterwards, so a bar would run to the end and then stand
/// there. And read back past that memory, or the check would compare the file
/// with what was just handed over and never look at the stick.
/// </para>
/// </remarks>
public sealed class WindowsSticks : ISticks
{
    private const int Bite = 4 * 1024 * 1024;

    private const int Sector = 4096;

    /// <summary>Past Windows' own memory of a file. .NET takes it and has no name for it.</summary>
    private const FileOptions FromTheStickItself = (FileOptions)0x20000000;

    public IReadOnlyList<Stick> All()
    {
        string windows = Path.GetPathRoot(Environment.SystemDirectory) ?? string.Empty;
        List<Stick> found = [];

        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                bool one = drive.DriveType == DriveType.Removable
                    || (drive.DriveType == DriveType.Fixed && IsOnUsb(drive.Name[0]));

                if (one && drive.IsReady && !drive.Name.Equals(windows, StringComparison.OrdinalIgnoreCase))
                {
                    found.Add(new Stick(
                        drive.Name[..2], drive.VolumeLabel, drive.DriveFormat, drive.TotalSize,
                        drive.AvailableFreeSpace, ClusterOf(drive.Name)));
                }
            }
            catch (Exception wentAway) when (wentAway is IOException or UnauthorizedAccessException)
            {
                // Pulled out while it was being asked, or locked. It is not
                // one to copy to, and the others still are.
            }
        }

        return found;
    }

    public bool IsThere(string path) => File.Exists(path) || Directory.Exists(path);

    public string Copy(string from, string onto, Action<long> read, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(onto)!);

        using IncrementalHash sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using FileStream source = new(from, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.SequentialScan);

        // CreateNew, which fails when a file is there. Nothing on a stick is
        // ever written over.
        using FileStream stick = new(onto, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.WriteThrough);

        byte[] bite = new byte[(int)Math.Min(Bite, Math.Max(1, source.Length))];
        int got;

        while ((got = source.Read(bite)) > 0)
        {
            ct.ThrowIfCancellationRequested();
            sum.AppendData(bite, 0, got);
            stick.Write(bite, 0, got);
            read(got);
        }

        stick.Flush(flushToDisk: true);

        return Convert.ToHexStringLower(sum.GetHashAndReset());
    }

    public void Write(string path, string text)
    {
        using FileStream onto = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        onto.Write(new UTF8Encoding(false).GetBytes(text));
        onto.Flush(flushToDisk: true);
    }

    public string ReadBack(string path, Action<long> read, CancellationToken ct)
    {
        using IncrementalHash sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using SafeFileHandle file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.Read, FromTheStickItself);

        // Read this way, memory and lengths have to be whole sectors, so the
        // bite begins at the first whole one of a slightly larger array.
        byte[] room = GC.AllocateUninitializedArray<byte>(Bite + Sector, pinned: true);
        int begins = (int)((Sector - (Marshal.UnsafeAddrOfPinnedArrayElement(room, 0) % Sector)) % Sector);
        Memory<byte> bite = room.AsMemory(begins, Bite);
        long at = 0;
        int got;

        while ((got = RandomAccess.Read(file, bite.Span, at)) > 0)
        {
            ct.ThrowIfCancellationRequested();
            sum.AppendData(bite.Span[..got]);
            read(got);
            at += got;

            // The end of a file is the one read that is not full, and the
            // next would begin in the middle of a sector.
            if (got < Bite)
            {
                break;
            }
        }

        return Convert.ToHexStringLower(sum.GetHashAndReset());
    }

    public void TakeAway(IReadOnlyList<string> files, IReadOnlyList<string> folders)
    {
        foreach (string file in files)
        {
            File.Delete(file);
        }

        // The deepest first, and only when empty: what somebody else put in
        // one meanwhile keeps it.
        foreach (string folder in folders.OrderByDescending(each => each.Length))
        {
            if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
            }
        }
    }

    private static int ClusterOf(string root) =>
        GetDiskFreeSpaceW(root, out uint sectors, out uint bytes, out _, out _) ? (int)Math.Min(sectors * bytes, int.MaxValue) : 32768;

    /// <summary>Whether that letter is a drive on USB. Asked of the volume, which needs no rights.</summary>
    private static bool IsOnUsb(char letter)
    {
        using SafeFileHandle volume = CreateFileW($@"\\.\{letter}:", 0, 3, 0, 3, 0, 0);

        if (volume.IsInvalid)
        {
            return false;
        }

        // Which device it is, the ordinary question: STORAGE_PROPERTY_QUERY,
        // all noughts, and the bus is the number 28 bytes into the answer.
        byte[] ask = new byte[12];
        byte[] answer = new byte[1024];

        return DeviceIoControl(volume, 0x002D1400, ask, ask.Length, answer, answer.Length, out int came, 0)
            && came >= 32
            && BitConverter.ToInt32(answer, 28) == 7;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, nint security, uint how, uint flags, nint like);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, byte[] ask, int askBytes, byte[] answer, int answerBytes, out int came, nint overlapped);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetDiskFreeSpaceW(string root, out uint sectorsPerCluster, out uint bytesPerSector, out uint free, out uint all);
}
