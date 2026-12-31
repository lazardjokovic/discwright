using System.Runtime.InteropServices;

namespace DiscWright.Platform;

/// <summary>
/// Windows' own box that asks which program should open a file, and opens it
/// with that one.
/// </summary>
/// <remarks>
/// <para>
/// For somebody who burns with a program of their own, discwright#98. The
/// first DiscWright made its own list out of the registry, and every fault
/// anybody found in it was that list: a program chosen for one user was not
/// found, one that did not own <c>.iso</c> was not on it, and one kept in a
/// folder was in no registry at all. Windows' box knows all three, has
/// "Choose an app on your PC" for the rest, remembers what was chosen, and
/// starts each program the way that program asked to be started.
/// </para>
/// <para>
/// Asked to run what is chosen and to register nothing, so it offers "Just
/// once" and no "Always": which program opens an image when it is double
/// clicked stays as it was. Looked at on Windows 11.
/// </para>
/// <para>
/// Asked on a thread of its own. Windows waits inside its box without letting
/// the window that asked draw itself, and one that does not answer for five
/// seconds is greyed and called "not responding" while somebody is choosing.
/// </para>
/// </remarks>
public static class OpeningWith
{
    // OAIF_EXEC and OAIF_HIDE_REGISTRATION.
    private const int RunIt = 0x4;
    private const int NoAlways = 0x20;

    // The box shut without choosing, ERROR_CANCELLED as an HRESULT.
    private const int Cancelled = unchecked((int)0x800704C7);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WhatToOpen
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string File;
        [MarshalAs(UnmanagedType.LPWStr)] public string? Class;
        public int Flags;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHOpenWithDialog(nint owner, ref WhatToOpen what);

    /// <summary>Asks, and opens it.</summary>
    /// <param name="owner">The window it is asked over.</param>
    /// <param name="file">The file.</param>
    /// <returns>What went wrong in Windows' own words, or nothing: chosen, or shut without choosing.</returns>
    public static Task<string?> AProgramOfTheirs(nint owner, string file)
    {
        TaskCompletionSource<string?> answered = new(TaskCreationOptions.RunContinuationsAsynchronously);

        Thread asking = new(() =>
        {
            try
            {
                answered.SetResult(Ask(owner, file));
            }
            catch (Exception wrong)
            {
                answered.SetResult(wrong.Message);
            }
        }) { IsBackground = true };

        // What the shell's boxes are made for.
        asking.SetApartmentState(ApartmentState.STA);
        asking.Start();

        return answered.Task;
    }

    private static string? Ask(nint owner, string file)
    {
        WhatToOpen what = new() { File = file, Flags = RunIt | NoAlways };
        int answer = SHOpenWithDialog(owner, ref what);

        return answer is >= 0 or Cancelled ? null : Marshal.GetExceptionForHR(answer)?.Message ?? "Windows would not ask.";
    }
}
