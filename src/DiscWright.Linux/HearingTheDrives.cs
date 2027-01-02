using System.Runtime.InteropServices;
using System.Text;

namespace DiscWright.Linux;

/// <summary>
/// Hearing that a disc went in or came out, or that a drive or a stick was
/// plugged in or pulled out, the moment it happens.
/// </summary>
/// <remarks>
/// <para>
/// The twin of the message Windows sends every window. Asking the drives over
/// and over instead would spin them up, and keep somebody's drive awake all
/// day to answer a question nobody asked. The system watches them anyway and
/// tells whoever listens.
/// </para>
/// <para>
/// <strong>Only what really moved is passed on.</strong> Looking at a drive
/// makes the system say that it changed as well. Answering that with another
/// look would go round for ever.
/// </para>
/// </remarks>
public sealed class HearingTheDrives : IDisposable
{
    // The system's own numbers for a line to udev, which speaks once it is
    // done with a new drive and this person may use it. The kernel speaks
    // sooner, and then a new drive says "permission denied".
    private const int ANetlinkLine = 16;
    private const int RawAndNotHandedOn = 3 | 0x80000;
    private const int AboutDevices = 15;
    private const uint FromUdev = 2;
    private const short SomethingToRead = 1;

    private readonly int _line;
    private readonly Action _somethingMoved;
    private readonly ManualResetEventSlim _gone = new();
    private volatile bool _over;

    private HearingTheDrives(int line, Action somethingMoved)
    {
        _line = line;
        _somethingMoved = somethingMoved;

        new Thread(Listen) { IsBackground = true, Name = "hearing the drives" }.Start();
    }

    /// <summary>
    /// Starts listening, or answers nothing where the system will not let it.
    /// The drives are then looked at as the window opens and whenever one is used.
    /// </summary>
    /// <param name="somethingMoved">Called on a thread of its own, never the window's.</param>
    public static HearingTheDrives? Start(Action somethingMoved)
    {
        try
        {
            int line = Socket(ANetlinkLine, RawAndNotHandedOn, AboutDevices);

            if (line < 0)
            {
                return null;
            }

            TheAddress everybody = new() { Family = ANetlinkLine, Groups = FromUdev };

            if (Bind(line, in everybody, Marshal.SizeOf<TheAddress>()) == 0)
            {
                return new HearingTheDrives(line, somethingMoved);
            }

            _ = Close(line);
            return null;
        }
        catch (Exception notHere) when (notHere is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    public void Dispose()
    {
        _over = true;

        // The number is not given back while the other thread may still read
        // from it: the next file opened would get the same one.
        if (_gone.Wait(TimeSpan.FromSeconds(2)))
        {
            _gone.Dispose();
        }
    }

    private void Listen()
    {
        byte[] heard = new byte[64 * 1024];

        while (!_over)
        {
            ToWaitFor waiting = new() { File = _line, For = SomethingToRead };

            if (Poll(ref waiting, 1, 500) <= 0)
            {
                continue;
            }

            nint length = Receive(_line, heard, heard.Length, 0);

            // Fewer than nothing is a line that overflowed: something moved,
            // and nobody knows what, which is worth a look.
            if (!_over && (length < 0 || SomethingMoved(heard.AsSpan(0, (int)length))))
            {
                _somethingMoved();
            }
        }

        _ = Close(_line);
        _gone.Set();
    }

    /// <summary>Whether a message is about a disc or a drive that moved.</summary>
    /// <remarks>
    /// It is a list of names and values with a nought after each, behind a
    /// few bytes of udev's own.
    /// </remarks>
    public static bool SomethingMoved(ReadOnlySpan<byte> message)
    {
        string[] says = Encoding.UTF8.GetString(message).Split('\0');

        bool Says(string what) => says.Contains(what, StringComparer.Ordinal);

        if (!Says("SUBSYSTEM=block"))
        {
            return false;
        }

        return Says("ACTION=add") || Says("ACTION=remove")
            || Says("DISK_MEDIA_CHANGE=1") || Says("DISK_EJECT_REQUEST=1");
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TheAddress
    {
        public ushort Family;
        public ushort Nothing;
        public uint Program;
        public uint Groups;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ToWaitFor
    {
        public int File;
        public short For;
        public short Came;
    }

    [DllImport("libc", EntryPoint = "socket")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int Socket(int family, int kind, int about);

    [DllImport("libc", EntryPoint = "bind")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int Bind(int line, in TheAddress address, int length);

    [DllImport("libc", EntryPoint = "poll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int Poll(ref ToWaitFor files, nuint many, int milliseconds);

    [DllImport("libc", EntryPoint = "recv")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern nint Receive(int line, [Out] byte[] into, nint length, int how);

    [DllImport("libc", EntryPoint = "close")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    private static extern int Close(int line);
}
