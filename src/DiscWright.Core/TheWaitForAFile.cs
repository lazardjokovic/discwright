namespace DiscWright.Core;

/// <summary>
/// Says, once a second, how long a file on the disc has been waited for when
/// none of it has come off yet.
/// </summary>
/// <remarks>
/// <para>
/// <strong>The check sat at 0% for 103 seconds on a disc that was fine.</strong>
/// Hollow Knight on a DVD-R, 11 December 2026: "checking the disc, 0%, file 4
/// of 100" and then, all at once, 48%. Measured afterwards with the tray
/// reloaded: OPENING the 1.2 GB installer took 103 seconds and reading it took
/// under one, because Windows Defender read the whole file off the disc first,
/// 11 GB through its own process while it looked inside, before letting
/// anybody open it. Nothing the check does can shorten that, and a bar that
/// does not move for two minutes reads as a hang.
/// </para>
/// <para>
/// So the line counts while it waits, and the bar still moves only for what
/// has really been read. A file that has started to come off is not waited
/// for here: from then on the bytes speak for themselves.
/// </para>
/// </remarks>
public sealed class TheWaitForAFile : IDisposable
{
    /// <summary>How long a file may give nothing before the wait is said.</summary>
    /// <remarks>
    /// Long enough that an ordinary file never mentions it, short enough that
    /// nobody has started to wonder. A CD spinning up has taken eleven seconds
    /// for its first megabyte on the owner's drive.
    /// </remarks>
    public static readonly TimeSpan SaidAfter = TimeSpan.FromSeconds(3);

    /// <summary>How often the count goes up once it is said.</summary>
    public static readonly TimeSpan SaidEvery = TimeSpan.FromSeconds(1);

    private readonly object _gate = new();
    private readonly IProgress<CheckProgress> _progress;
    private readonly Func<int, CheckProgress> _waiting;
    private readonly System.Diagnostics.Stopwatch _since = System.Diagnostics.Stopwatch.StartNew();
    private readonly Timer _tick;
    private bool _arrived;
    private bool _said;
    private bool _over;

    /// <param name="progress">Where the check says how it is going.</param>
    /// <param name="waiting">The line for this file, waited for that many whole seconds.</param>
    /// <param name="after">When the wait is first said.</param>
    /// <param name="every">How often after that.</param>
    public TheWaitForAFile(IProgress<CheckProgress> progress, Func<int, CheckProgress> waiting, TimeSpan after, TimeSpan every)
    {
        _progress = progress;
        _waiting = waiting;
        _tick = new Timer(_ => Tick(), null, after, every);
    }

    /// <summary>The first of the file has come off: nothing more is said about waiting for it.</summary>
    /// <remarks>
    /// And when a wait was said, the plain line is said again at once. A check
    /// counted in files says nothing else until the next file, so a file that
    /// was slow to open would otherwise go on "waiting" all the while it was
    /// being read. Caught by its test before it shipped.
    /// </remarks>
    public void Arrived()
    {
        lock (_gate)
        {
            if (_arrived)
            {
                return;
            }

            _arrived = true;

            if (_said && !_over)
            {
                _progress.Report(_waiting(0));
            }
        }
    }

    // Under the lock, so a tick that fires as the file arrives, or as the
    // check moves on, can never say "waiting" about a file that is done.
    private void Tick()
    {
        lock (_gate)
        {
            if (_arrived || _over)
            {
                return;
            }

            _said = true;
            _progress.Report(_waiting(Math.Max(1, (int)_since.Elapsed.TotalSeconds)));
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _over = true;
        }

        _tick.Dispose();
    }
}
