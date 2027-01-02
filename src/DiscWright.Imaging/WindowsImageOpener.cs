using System.Runtime.InteropServices;

using DiscWright.Core;

using Microsoft.Win32.SafeHandles;

namespace DiscWright.Imaging;

/// <summary>
/// Opens an image the way Explorer's Mount does, without giving it a letter.
/// </summary>
/// <remarks>
/// <para>
/// A letter would put a drive in This PC for as long as the copy runs, and
/// Windows would offer to run what is on it. Without one it is read through
/// the device's own name. It needs no rights, and Windows shuts it by itself
/// when the handle goes, however this program ends.
/// </para>
/// </remarks>
public sealed class WindowsImageOpener(TimeSpan? atMost = null) : IOpenImages
{
    private readonly TimeSpan _atMost = atMost ?? TimeSpan.FromSeconds(20);

    public Outcome<IOpenedImage> Open(string image)
    {
        VirtualStorageType iso = new(1, new Guid("EC984AEC-A0F9-47E9-901F-71415A66345B"));
        int wrong = OpenVirtualDisk(ref iso, image, 0x000D0000, 0, 0, out SafeFileHandle disk);

        if (wrong != 0)
        {
            disk.Dispose();
            return Refusals.TheImageWouldNotOpen(Path.GetFileName(image), Marshal.GetPInvokeErrorMessage(wrong));
        }

        // Read only, and no letter.
        wrong = AttachVirtualDisk(disk, 0, 0x1 | 0x2, 0, 0, 0);

        if (wrong != 0)
        {
            disk.Dispose();
            return Refusals.TheImageWouldNotOpen(Path.GetFileName(image), Marshal.GetPInvokeErrorMessage(wrong));
        }

        char[] name = new char[260];
        int size = name.Length * 2;
        wrong = GetVirtualDiskPhysicalPath(disk, ref size, name);

        // "\\.\CDROM3" is the drive. What is on it is listed through the name
        // Windows gives the volume, because .NET drops the last separator of a
        // device's own name and then asks the drive for a folder.
        string device = $@"\\?\GLOBALROOT\Device\CdRom{new string(name).TrimEnd('\0').ToUpperInvariant().Replace(@"\\.\CDROM", string.Empty, StringComparison.Ordinal)}\";
        DateTime until = DateTime.UtcNow + _atMost;

        while (wrong == 0)
        {
            try
            {
                string root = TheVolumeOn(device);

                return new Outcome<IOpenedImage>.Ok(new AnOpenedImage(disk, root, FilesUnder(root)));
            }
            catch (Exception notYet) when (notYet is IOException or UnauthorizedAccessException)
            {
                // Windows takes a moment to see what is on it.
                if (DateTime.UtcNow > until)
                {
                    disk.Dispose();
                    return Refusals.TheImageWouldNotOpen(Path.GetFileName(image), notYet.Message);
                }

                Thread.Sleep(100);
            }
        }

        disk.Dispose();
        return Refusals.TheImageWouldNotOpen(Path.GetFileName(image), Marshal.GetPInvokeErrorMessage(wrong));
    }

    private static string TheVolumeOn(string device)
    {
        char[] name = new char[64];

        return GetVolumeNameForVolumeMountPointW(device, name, name.Length)
            ? new string(name).TrimEnd('\0')
            : throw new IOException(Marshal.GetLastPInvokeErrorMessage());
    }

    private static FileOnADisc[] FilesUnder(string root) =>
    [
        .. new DirectoryInfo(root).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 })
            .Select(file => new FileOnADisc(file.FullName[root.Length..], file.Length))
            .OrderBy(file => file.RelativePath, StringComparer.Ordinal)
    ];

    private sealed class AnOpenedImage(SafeFileHandle disk, string root, IReadOnlyList<FileOnADisc> files) : IOpenedImage
    {
        public IReadOnlyList<FileOnADisc> Files { get; } = files;

        public Stream Read(FileOnADisc file) =>
            new FileStream(root + file.RelativePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1, FileOptions.SequentialScan);

        public void Dispose() => disk.Dispose();
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct VirtualStorageType(int Device, Guid Vendor);

    [DllImport("virtdisk.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int OpenVirtualDisk(ref VirtualStorageType kind, string path, uint access, uint flags, nint how, out SafeFileHandle disk);

    [DllImport("virtdisk.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int AttachVirtualDisk(SafeFileHandle disk, nint security, uint flags, uint own, nint how, nint overlapped);

    [DllImport("virtdisk.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetVirtualDiskPhysicalPath(SafeFileHandle disk, ref int bytes, [Out] char[] path);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetVolumeNameForVolumeMountPointW(string where, [Out] char[] name, int length);
}
