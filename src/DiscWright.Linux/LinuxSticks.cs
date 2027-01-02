using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

using DiscWright.Core;
using DiscWright.Machine;

using Microsoft.Win32.SafeHandles;

namespace DiscWright.Linux;

/// <summary>
/// The USB sticks, memory cards and USB drives on a Linux computer, and a copy
/// onto one. The twin of <c>WindowsSticks</c>.
/// </summary>
/// <remarks>
/// <para>
/// <strong>Only what Windows can read is offered</strong>, because the disc on
/// it is for Windows: FAT32, exFAT and NTFS. Windows would not show a stick in
/// Linux's own format either. It is written in the log, so that somebody who
/// wonders can find out.
/// </para>
/// <para>
/// A stick here is used through the folder it is open in. One desktop opens it
/// as it goes in and another waits to be asked, so one that is not open is
/// opened, the way the file managers do it. It is left open: whoever put it in
/// takes it out.
/// </para>
/// </remarks>
/// <param name="programs">Starts <c>lsblk</c>, which every Linux has and which knows every drive.</param>
/// <param name="opened">Where a stick is open, and what opens it.</param>
/// <param name="log">Where a stick that is passed over is written down.</param>
public sealed class LinuxSticks(IRunPrograms programs, WhereADiscIsOpened opened, IKeepALog? log = null) : ISticks
{
    private const string TheEfiPartition = "c12a7328-f81f-11d2-ba4b-00a0c93ec93b";

    private readonly IKeepALog _log = log ?? new NothingIsLogged();

    /// <summary>Which device is behind each folder that was offered, to tell when one is pulled out.</summary>
    private readonly Dictionary<string, string> _behind = new(StringComparer.Ordinal);

    public IReadOnlyList<Stick> All()
    {
        List<string> said = [];

        try
        {
            // With the name among them, or the parts of a drive are not said to
            // be the drive's.
            int ended = programs.Run(
                "lsblk", ["--json", "--output", "NAME,PATH,TYPE,RM,HOTPLUG,TRAN,FSTYPE,FSVER,LABEL,PARTTYPE"],
                said.Add, CancellationToken.None).GetAwaiter().GetResult();

            if (ended != 0)
            {
                _log.Write($"The sticks could not be looked for: {string.Join(' ', said)}");
                return [];
            }

            using JsonDocument all = JsonDocument.Parse(string.Join('\n', said));
            List<Stick> found = [];

            foreach (JsonElement drive in all.RootElement.GetProperty("blockdevices").EnumerateArray())
            {
                Look(drive, found);
            }

            return found;
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or IOException or JsonException)
        {
            _log.Write($"The sticks could not be looked for: {wrong.Message}");
            return [];
        }
    }

    /// <remarks>
    /// Without minding capitals, as Windows compares. Some of Linux' ways of
    /// opening a stick do mind, and a disc copied beside a folder whose name
    /// differs only in that would be two names Windows cannot tell apart.
    /// </remarks>
    public bool IsThere(string path)
    {
        string bare = path.TrimEnd('/');

        // The stick itself. Its folder can stand there for a moment after it
        // was pulled out, so the stick is asked for and not the folder.
        if (_behind.TryGetValue(bare, out string? device))
        {
            return File.Exists(device) && opened.Folder(device) == bare;
        }

        string? folder = Path.GetDirectoryName(bare);

        return folder is not null && Directory.Exists(folder)
            && Directory.EnumerateFileSystemEntries(folder)
                .Any(each => Path.GetFileName(each).Equals(Path.GetFileName(bare), StringComparison.OrdinalIgnoreCase));
    }

    public string Copy(Func<Stream> from, string onto, Action<long> read, CancellationToken ct) =>
        WritingOnAStick.Copy(from, onto, read, ct);

    public void Write(string path, string text) => WritingOnAStick.Write(path, text);

    public string ReadBack(string path, Action<long> read, CancellationToken ct)
    {
        using IncrementalHash sum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using SafeFileHandle file = File.OpenHandle(path);

        // Linux is told to forget the file. It is all on the stick by now, so
        // it can, and what is read next has to come from there.
        int kept = Forget(file, 0, 0, NotNeededAgain);

        if (kept != 0)
        {
            _log.Write($"{path} may be read back out of memory, and not off the stick: {Marshal.GetPInvokeErrorMessage(kept)}");
        }

        byte[] bite = new byte[WritingOnAStick.Bite];
        long at = 0;
        int got;

        while ((got = RandomAccess.Read(file, bite, at)) > 0)
        {
            ct.ThrowIfCancellationRequested();
            sum.AppendData(bite, 0, got);
            read(got);
            at += got;
        }

        return Convert.ToHexStringLower(sum.GetHashAndReset());
    }

    public void TakeAway(IReadOnlyList<string> files, IReadOnlyList<string> folders) => WritingOnAStick.TakeAway(files, folders);

    private void Look(JsonElement drive, List<Stick> found)
    {
        bool one = Said(drive, "type") == "disk"
            && (Is(drive, "rm") || Is(drive, "hotplug") || Said(drive, "tran") == "usb");

        if (!one)
        {
            return;
        }

        JsonElement[] parts = [.. WithWhatIsIn(drive)];

        // A Linux that runs from a stick is on one. That one is never offered,
        // and neither is anything beside it.
        if (parts.Any(part => opened.Folder(Said(part, "path")) is "/" or "/boot" or "/boot/efi" or "/home"))
        {
            return;
        }

        foreach (JsonElement part in parts)
        {
            string format = Said(part, "fstype");

            if (format.Length == 0 || Said(part, "parttype") == TheEfiPartition)
            {
                continue;
            }

            string device = Said(part, "path");

            if (AsWindowsSaysIt(format, Said(part, "fsver")) is not string named)
            {
                _log.Write($"{device} is passed over, because Windows cannot read {format}.");
            }
            else if (opened.Open(device) is string folder && HowMuchRoom(folder, out SystemsNumbers room) == 0)
            {
                _behind[folder] = device;
                found.Add(new Stick(
                    folder, Said(part, "label"), named, (long)(room.Blocks * room.Size),
                    (long)(room.Available * room.Size), (int)Math.Min(room.Size, int.MaxValue)));
            }
        }
    }

    private static IEnumerable<JsonElement> WithWhatIsIn(JsonElement drive) =>
        drive.TryGetProperty("children", out JsonElement parts) && parts.ValueKind == JsonValueKind.Array
            ? parts.EnumerateArray().SelectMany(WithWhatIsIn).Prepend(drive)
            : [drive];

    private static string? AsWindowsSaysIt(string format, string version) => format switch
    {
        "vfat" => version.StartsWith("FAT", StringComparison.Ordinal) ? version : "FAT32",
        "exfat" => "exFAT",
        "ntfs" => "NTFS",
        _ => null
    };

    private static string Said(JsonElement about, string what) =>
        about.TryGetProperty(what, out JsonElement said) && said.ValueKind == JsonValueKind.String ? said.GetString()! : string.Empty;

    /// <summary>A yes, which older ones write as "1".</summary>
    private static bool Is(JsonElement about, string what) =>
        about.TryGetProperty(what, out JsonElement said) && (said.ValueKind == JsonValueKind.True || Said(about, what) == "1");

    private const int NotNeededAgain = 4;

    /// <summary>The beginning of the kernel's <c>statvfs</c>, with room for the rest of it.</summary>
    [StructLayout(LayoutKind.Sequential, Size = 256)]
    private struct SystemsNumbers
    {
        public ulong Likes;
        public ulong Size;
        public ulong Blocks;
        public ulong Free;
        public ulong Available;
    }

    [DllImport("libc", EntryPoint = "statvfs", SetLastError = true, CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int HowMuchRoom(string folder, out SystemsNumbers room);

    [DllImport("libc", EntryPoint = "posix_fadvise")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int Forget(SafeFileHandle file, nint from, nint bytes, int how);
}
