using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace DiscWright.Platform;

/// <summary>
/// One DiscWright open at a time: opened again, it hands what it was opened
/// with to the one that is open, which comes to the front.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 25 December 2026: "I've noticed I can open more than
/// one DW main window from a shortcut, with multiple instances in the taskbar.
/// maybe this can be limited to one if it prevents issues." It does. Two of
/// them on discs of one name write their previews into one folder, so the menu
/// one of them has open for arranging is emptied by the other. The owner, the
/// same day: only one.
/// </para>
/// <para>
/// <strong>Whether one is open</strong> is a name Windows keeps for as long as
/// the program that made it runs, however it ends: a crash leaves nothing
/// behind that would say one is open when none is.
/// </para>
/// <para>
/// <strong>The one that is open has to answer.</strong> One that is on its way
/// out has the name still and will never show anything, so without an answer
/// this looks whether the name is free by now, and opens. One that is stuck
/// and never answers does not keep DiscWright from being opened at all: after
/// a while another opens beside it.
/// </para>
/// <para>
/// Each person signed in has their own, and one run as an administrator is
/// not reached from one that is not, which opens at once, as it always did.
/// </para>
/// </remarks>
public sealed class OnlyOneOpen : IDisposable
{
    /// <summary>The most folders and letters it takes, since whatever is sent is somebody else's writing.</summary>
    private const int MostItIsHanded = 1024 * 1024;

    private readonly Mutex _name;
    private readonly string _called;
    private readonly CancellationTokenSource _listening = new();

    private OnlyOneOpen(Mutex name, string called)
    {
        _name = name;
        _called = called;
    }

    /// <summary>What this person's is called, on this desktop.</summary>
    public static string ForThisUser()
    {
        using WindowsIdentity who = WindowsIdentity.GetCurrent();
        using Process here = Process.GetCurrentProcess();

        return $"DiscWright-{here.SessionId}-{who.User?.Value ?? who.Name.Replace('\\', '-')}";
    }

    /// <summary>
    /// The right to be the one that is open, or nothing when another is, has
    /// come to the front and has been handed the folders.
    /// </summary>
    /// <param name="called">What the one that is open is called.</param>
    /// <param name="folders">What this one was opened with.</param>
    /// <param name="patience">How long to wait for one that does not answer before opening beside it.</param>
    /// <param name="log">Told what came of it.</param>
    public static OnlyOneOpen? OrHandOver(string called, IReadOnlyList<string> folders, TimeSpan patience, Action<string> log)
    {
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(log);

        Stopwatch waited = Stopwatch.StartNew();

        while (true)
        {
            if (Claim(called) is OnlyOneOpen mine)
            {
                return mine;
            }

            switch (HandOver(called, folders, patience - waited.Elapsed))
            {
                case TheAnswer.ItTookThem:
                    log("DiscWright was open already. It has come to the front"
                        + (folders.Count == 0 ? "." : $", and was handed {string.Join("; ", folders)}."));
                    return null;

                case TheAnswer.ItMayNotBeAsked:
                    log("DiscWright is open as an administrator, whom this one may not ask, so another is opened beside it.");
                    return Beside(called);

                default:
                    if (waited.Elapsed < patience)
                    {
                        break;
                    }

                    log("DiscWright was open already and did not answer, so another is opened beside it.");
                    return Beside(called);
            }

            Thread.Sleep(100);
        }
    }

    /// <summary>One opened though another is, under a name nobody will ask for.</summary>
    private static OnlyOneOpen Beside(string called) => new(new Mutex(), called + "-" + Guid.NewGuid().ToString("N"));

    private static OnlyOneOpen? Claim(string called)
    {
        try
        {
            Mutex name = new(initiallyOwned: false, @"Local\" + called, out bool isNew);

            if (isNew)
            {
                return new OnlyOneOpen(name, called);
            }

            name.Dispose();
        }
        catch (Exception kept) when (kept is UnauthorizedAccessException or IOException or WaitHandleCannotBeOpenedException)
        {
            // Another's, made by somebody this one may not ask: it is open.
        }

        return null;
    }

    /// <summary>
    /// Listens for DiscWright being opened again, for as long as this one is
    /// open.
    /// </summary>
    /// <param name="openedAgain">
    /// Handed the folders it was opened with. Answers whether anybody took
    /// it, which one that is closing does not.
    /// </param>
    public void Listen(Func<IReadOnlyList<string>, Task<bool>> openedAgain)
    {
        ArgumentNullException.ThrowIfNull(openedAgain);

        CancellationToken stop = _listening.Token;

        _ = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    await HearOne(openedAgain, stop).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception gone) when (gone is IOException or UnauthorizedAccessException or ObjectDisposedException or DecoderFallbackException)
                {
                    // It went before it had said everything, or the name is
                    // still held by the last one: the next is waited for.
                    await Task.Delay(100, CancellationToken.None).ConfigureAwait(false);
                }
            }
        }, CancellationToken.None);
    }

    private async Task HearOne(Func<IReadOnlyList<string>, Task<bool>> openedAgain, CancellationToken stop)
    {
        using NamedPipeServerStream hearing = new(
            _called, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

        await hearing.WaitForConnectionAsync(stop).ConfigureAwait(false);

        // One that connects and then says nothing would keep every other out.
        using CancellationTokenSource patience = CancellationTokenSource.CreateLinkedTokenSource(stop);
        patience.CancelAfter(TimeSpan.FromSeconds(5));

        IReadOnlyList<string> folders;

        try
        {
            folders = await WhatItWasOpenedWith(hearing, patience.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!stop.IsCancellationRequested)
        {
            return;
        }

        if (await openedAgain(folders).ConfigureAwait(false))
        {
            hearing.WriteByte(Taken);
            await hearing.FlushAsync(stop).ConfigureAwait(false);
            hearing.WaitForPipeDrain();
        }
    }

    private const byte Taken = 1;

    /// <summary>How long it is, then a folder to a line. A line end is the one thing no path has in it.</summary>
    private static async Task<IReadOnlyList<string>> WhatItWasOpenedWith(Stream hearing, CancellationToken stop)
    {
        byte[] size = new byte[4];
        await hearing.ReadExactlyAsync(size, stop).ConfigureAwait(false);
        int long_ = BitConverter.ToInt32(size);

        if (long_ is < 0 or > MostItIsHanded)
        {
            throw new IOException("That is not a list of folders.");
        }

        byte[] said = new byte[long_];
        await hearing.ReadExactlyAsync(said, stop).ConfigureAwait(false);

        return Encoding.UTF8.GetString(said).Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>What came of handing the folders to the one that is open.</summary>
    private enum TheAnswer
    {
        /// <summary>It is starting, or closing, or somebody else is speaking to it.</summary>
        NoneYet,
        ItTookThem,
        ItMayNotBeAsked
    }

    private static TheAnswer HandOver(string called, IReadOnlyList<string> folders, TimeSpan patience)
    {
        if (patience <= TimeSpan.Zero)
        {
            return TheAnswer.NoneYet;
        }

        try
        {
            using NamedPipeClientStream saying = new(".", called, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            using CancellationTokenSource stop = new(patience);

            // A moment at a time, so that one on its way out, which has the
            // name and no longer listens, is noticed when it has gone.
            saying.Connect(TimeSpan.FromMilliseconds(Math.Min(500, patience.TotalMilliseconds)));

            // Windows lets a program come to the front only when somebody has
            // just used it. That is this one, so this one passes it on.
            if (GetNamedPipeServerProcessId(saying.SafePipeHandle.DangerousGetHandle(), out uint open))
            {
                _ = AllowSetForegroundWindow(open);
            }

            byte[] said = Encoding.UTF8.GetBytes(string.Join('\n', folders));
            byte[] answer = new byte[1];

            saying.Write(BitConverter.GetBytes(said.Length));
            saying.Write(said);

            return saying.ReadAsync(answer, stop.Token).AsTask().GetAwaiter().GetResult() == 1 && answer[0] == Taken
                ? TheAnswer.ItTookThem
                : TheAnswer.NoneYet;
        }
        catch (UnauthorizedAccessException)
        {
            return TheAnswer.ItMayNotBeAsked;
        }
        catch (Exception unanswered) when (unanswered is IOException or TimeoutException or OperationCanceledException)
        {
            return TheAnswer.NoneYet;
        }
    }

    /// <summary>Lets go of the name, so the next one opened is the one that is open.</summary>
    public void Dispose()
    {
        _listening.Cancel();
        _name.Dispose();
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetNamedPipeServerProcessId(nint pipe, out uint process);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint process);
}
