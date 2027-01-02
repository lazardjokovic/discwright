using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;

using DiscWright.Machine;

namespace DiscWright.Platform;

/// <summary>The name of the one DiscWright that is open, as Windows keeps it.</summary>
public sealed class NamesWindowsKeeps : IKeepANameForOne
{
    /// <summary>What this person's is called, on this desktop.</summary>
    public static string ForThisUser()
    {
        using WindowsIdentity who = WindowsIdentity.GetCurrent();
        using Process here = Process.GetCurrentProcess();

        return $"DiscWright-{here.SessionId}-{who.User?.Value ?? who.Name.Replace('\\', '-')}";
    }

    public IDisposable? Claim(string called)
    {
        try
        {
            Mutex name = new(initiallyOwned: false, @"Local\" + called, out bool isNew);

            if (isNew)
            {
                return name;
            }

            name.Dispose();
        }
        catch (Exception kept) when (kept is UnauthorizedAccessException or IOException or WaitHandleCannotBeOpenedException)
        {
            // Another's, made by somebody this one may not ask: it is open.
        }

        return null;
    }

    public void LetItComeForward(NamedPipeClientStream saying)
    {
        ArgumentNullException.ThrowIfNull(saying);

        // Windows lets a program come to the front only when somebody has
        // just used it. That is this one, so this one passes it on.
        if (GetNamedPipeServerProcessId(saying.SafePipeHandle.DangerousGetHandle(), out uint open))
        {
            _ = AllowSetForegroundWindow(open);
        }
    }

    public void BeforeHangingUp(NamedPipeServerStream hearing)
    {
        ArgumentNullException.ThrowIfNull(hearing);
        hearing.WaitForPipeDrain();
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeServerProcessId(nint pipe, out uint process);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint process);
}
