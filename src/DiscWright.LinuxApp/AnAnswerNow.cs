using Avalonia.Threading;

namespace DiscWright.LinuxApp;

/// <summary>
/// Waits for a box to be answered without the window standing still, for the
/// shared code that asks through a plain function and needs the answer on the
/// spot.
/// </summary>
/// <remarks>
/// WPF's own dialogs do this inside ShowDialog: they run a loop of their own
/// until the box is gone. Avalonia's are awaited instead, and has the same loop
/// to be asked for. So adding folders and finding a game that moved are the
/// same shared code on both, with the questions in the same places.
/// </remarks>
internal static class AnAnswerNow
{
    internal static T Now<T>(this Task<T> asked)
    {
        ((Task)asked).AndThen();

        return asked.GetAwaiter().GetResult();
    }

    /// <summary>The same for a box that only says something: the next line waits until it is gone.</summary>
    internal static void AndThen(this Task asked)
    {
        if (!asked.IsCompleted)
        {
            DispatcherFrame untilThen = new();

            // Whatever becomes of it, a fault too: then it is thrown below.
            _ = asked.ContinueWith(
                _ => untilThen.Continue = false,
                CancellationToken.None,
                TaskContinuationOptions.None,
                TaskScheduler.FromCurrentSynchronizationContext());

            Dispatcher.UIThread.PushFrame(untilThen);
        }

        asked.GetAwaiter().GetResult();
    }
}
