using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// DiscWright opened while it is open: this window comes to the front, and
/// takes the folders the other was opened with.
/// </summary>
/// <remarks>
/// It decides nothing. Whether another is open is <see cref="OnlyOneOpen"/>'s,
/// and when folders can be added is <see cref="OpenedAgain"/>'s; this joins
/// them to the window.
/// </remarks>
internal static class WhenItIsOpenedAgain
{
    private static readonly TimeSpan NowAndThen = TimeSpan.FromMilliseconds(300);

    internal static void Watch(MainWindow window, MakeADisc screen, OnlyOneOpen only)
    {
        nint handle = new WindowInteropHelper(window).Handle;
        OpenedAgain again = new(
            () => screen.NothingIsRunning && ComingToTheFront.TakesClicks(handle),
            window.TheListOfGames.AddWhatWeWereOpenedWith);

        DispatcherTimer looking = new(NowAndThen, DispatcherPriority.Background, (sender, _) =>
        {
            again.TakeThem();

            if (!again.AnyWaiting)
            {
                ((DispatcherTimer)sender!).Stop();
            }
        }, window.Dispatcher);

        bool closed = false;
        window.Closed += (_, _) => closed = true;

        only.Listen(async folders =>
        {
            try
            {
                // Answered once it is in front and has them, and not once
                // they are added: that can wait on a question.
                return await window.Dispatcher.InvokeAsync(() =>
                {
                    if (closed)
                    {
                        return false;
                    }

                    ComingToTheFront.Bring(handle);
                    again.With(folders);
                    looking.Start();

                    return true;
                });
            }
            catch (OperationCanceledException)
            {
                // On its way out, and nothing it is handed will be looked at.
                return false;
            }
        });
    }
}
