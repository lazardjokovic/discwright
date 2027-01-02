using System.Runtime.InteropServices;

namespace DiscWright.Linux;

/// <summary>A drive, asked through the system's own calls for disc drives.</summary>
/// <remarks>
/// The numbers are the kernel's, out of <c>linux/cdrom.h</c>, and have been
/// the same since the last century.
/// </remarks>
public sealed class AskingADrive : IAskADrive
{
    private const nuint WhatIsTheState = 0x5326;
    private const nuint PutItOut = 0x5309;
    private const nuint PullItIn = 0x5319;

    /// <summary>The disc in the drive now, for the changers that held several.</summary>
    private const nint TheOneThatIsIn = int.MaxValue;

    // Without waiting for a disc: an empty drive cannot be opened otherwise.
    private const int ReadingWithoutWaiting = 0x800;

    public (WhatIsIn Inside, string? Why) WhatIsInIt(string device)
    {
        int said = Ask(device, WhatIsTheState, TheOneThatIsIn, out string why);

        return said switch
        {
            1 => (WhatIsIn.Nothing, null),
            2 => (WhatIsIn.TheTrayIsOpen, null),
            3 => (WhatIsIn.ADiscBeingRead, null),
            4 => (WhatIsIn.ADisc, null),
            < 0 => (WhatIsIn.NobodyKnows, why),

            // Nought is a drive that does not know. xorriso may still find out.
            _ => (WhatIsIn.NobodyKnows, null)
        };
    }

    public bool Shut(string device) => Ask(device, PullItIn, 0, out _) >= 0;

    public bool Eject(string device) => Ask(device, PutItOut, 0, out _) >= 0;

    private static int Ask(string device, nuint what, nint with, out string why)
    {
        why = string.Empty;
        int drive = Open(device, ReadingWithoutWaiting);

        if (drive < 0)
        {
            why = Marshal.GetLastPInvokeErrorMessage();
            return -1;
        }

        try
        {
            int said = Control(drive, what, with);

            if (said < 0)
            {
                why = Marshal.GetLastPInvokeErrorMessage();
            }

            return said;
        }
        finally
        {
            _ = Close(drive);
        }
    }

    [DllImport("libc", EntryPoint = "open", SetLastError = true, CharSet = CharSet.Ansi, BestFitMapping = false, ThrowOnUnmappableChar = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int Open(string path, int how);

    [DllImport("libc", EntryPoint = "ioctl", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int Control(int file, nuint what, nint with);

    [DllImport("libc", EntryPoint = "close")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int Close(int file);
}
