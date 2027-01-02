using System.Diagnostics;

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

using DiscWright.Core;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// The wait while folders are looked through: said, counted, and able to be
/// stopped. The looking is <see cref="LookingThroughAFolder"/>'s.
/// </summary>
public partial class LookingThrough : Window
{
    /// <summary>
    /// How long a folder may take before anything is shown. A window that
    /// flashes up and away for every game would be worse than the wait.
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
            TimeSpan.FromMilliseconds(150), DispatcherPriority.Normal, (_, _) => SayHowFar());
        _everySoOften.Start();

        SayHowFar();
    }

    /// <summary>
    /// Looks through the folders away from the window, showing how far it has
    /// got once that takes long enough to notice. Answers with a disk that
    /// knows what was found, or nothing when somebody stopped it.
    /// </summary>
    internal static async Task<IFileSystem?> Through(Window owner, IFileSystem disk, IReadOnlyList<string> folders)
    {
        LookingThroughAFolder looking = new(disk);

        using CancellationTokenSource stop = new();

        Task<IFileSystem?> going = Task.Run(() => looking.Through(folders, stop.Token));

        if (await Task.WhenAny(going, Task.Delay(TheWaitNobodyNotices)) != going)
        {
            WorthAsking.Log.Write("Looking through " + string.Join("; ", folders) + " is taking a while, so the wait is shown.");

            await new LookingThrough(looking, going, stop).ShowDialog(owner);

            WorthAsking.Log.Write(stop.IsCancellationRequested
                ? "Stopped after " + looking.FilesSoFar + " files. Nothing was added."
                : "Looked through " + looking.FilesSoFar + " files.");
        }

        // Finished, or told to stop and letting go, which it does before its next file.
        return await going;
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

    private void Stop(object? sender, RoutedEventArgs e) => _stop.Cancel();

    // The cross is Stop as well: there is no closing this and leaving the
    // looking to go on behind a window that answers again.
    private void StopIfItIsStillLooking(object? sender, WindowClosingEventArgs e)
    {
        if (!_going.IsCompleted)
        {
            _stop.Cancel();
        }

        _everySoOften.Stop();
    }
}
