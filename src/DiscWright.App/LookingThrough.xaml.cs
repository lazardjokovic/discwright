using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using DiscWright.Core;
using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The wait while folders are looked through: said, counted, and able to be
/// stopped.
/// </summary>
/// <remarks>
/// It decides nothing. The looking is <see cref="LookingThroughAFolder"/>'s,
/// on a thread of its own; this shows how far it is and passes on a Stop.
/// </remarks>
public partial class LookingThrough : Window
{
    /// <summary>
    /// How long a folder may take before anything is shown. A game's folder
    /// is listed well inside this, and a window that flashes up and away
    /// again for every game would be worse than the wait.
    /// </summary>
    internal static readonly TimeSpan TheWaitNobodyNotices = TimeSpan.FromMilliseconds(600);

    private readonly LookingThroughAFolder _looking;
    private readonly Task _going;
    private readonly CancellationTokenSource _stop;
    private readonly Stopwatch _since = Stopwatch.StartNew();
    private readonly DispatcherTimer _everySoOften;

    private LookingThrough(LookingThroughAFolder looking, Task going, CancellationTokenSource stop)
    {
        _looking = looking;
        _going = going;
        _stop = stop;

        InitializeComponent();

        _everySoOften = new DispatcherTimer(
            TimeSpan.FromMilliseconds(150), DispatcherPriority.Normal, (_, _) => SayHowFar(), Dispatcher);

        SayHowFar();
    }

    /// <summary>
    /// Looks through the folders away from the window, showing how far it
    /// has got once that takes long enough to notice. Answers with a disk
    /// that knows what was found, or nothing when somebody stopped it.
    /// </summary>
    internal static IFileSystem? Through(Window owner, IFileSystem disk, IReadOnlyList<string> folders)
    {
        LookingThroughAFolder looking = new(disk);

        using CancellationTokenSource stop = new();

        Task<IFileSystem?> going = Task.Run(() => looking.Through(folders, stop.Token));

        if (!going.Wait(TheWaitNobodyNotices))
        {
            WorthAsking.Log.Write("Looking through " + string.Join("; ", folders) + " is taking a while, so the wait is shown.");

            // A window not shown yet cannot own another, and the program can
            // be opened with a folder before it has shown anything.
            LookingThrough waiting = new(looking, going, stop);

            if (owner.IsVisible)
            {
                waiting.Owner = owner;
            }
            else
            {
                waiting.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            waiting.ShowDialog();

            WorthAsking.Log.Write(stop.IsCancellationRequested
                ? "Stopped after " + looking.FilesSoFar + " files. Nothing was added."
                : "Looked through " + looking.FilesSoFar + " files.");
        }

        // Finished, or told to stop and letting go, which it does before its next file.
        return going.GetAwaiter().GetResult();
    }

    private void SayHowFar()
    {
        if (_going.IsCompleted)
        {
            _everySoOften.Stop();
            Close();
            return;
        }

        HowFar.Text = _looking.InWords((int)_since.Elapsed.TotalSeconds);
    }

    private void Stop(object sender, RoutedEventArgs e) => _stop.Cancel();

    // The cross and Alt+F4 are Stop as well: there is no closing this and
    // leaving the looking to go on behind a window that answers again.
    private void StopIfItIsStillLooking(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_going.IsCompleted)
        {
            _stop.Cancel();
        }

        _everySoOften.Stop();
    }
}
