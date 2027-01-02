using Avalonia.Threading;

using DiscWright.Machine;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// DiscWright opened while it is open: this window comes to the front, and
/// takes the folders the other was opened with. The twin of the one in the
/// Windows app, and it decides nothing either.
/// </summary>
internal static class WhenItIsOpenedAgain
{
    private static readonly TimeSpan NowAndThen = TimeSpan.FromMilliseconds(300);

    internal static void Watch(MainWindow window, MakeADisc screen, OnlyOneOpen only)
    {
        OpenedAgain again = new(
            () => screen.NothingIsRunning && ComingToTheFront.TakesClicks(window),
            window.TheListOfGames.AddWhatWeWereOpenedWith);

        DispatcherTimer looking = new(NowAndThen, DispatcherPriority.Background, (sender, _) =>
        {
            again.TakeThem();

            if (!again.AnyWaiting)
            {
                ((DispatcherTimer)sender!).Stop();
            }
        });

        bool closed = false;
        window.Closed += (_, _) => closed = true;

        // Answered once it is in front and has them, and not once they are
        // added: that can wait on a question.
        only.Listen(async folders => await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (closed)
            {
                return false;
            }

            ComingToTheFront.Bring(window);
            again.With(folders);
            looking.Start();

            return true;
        }));
    }
}
