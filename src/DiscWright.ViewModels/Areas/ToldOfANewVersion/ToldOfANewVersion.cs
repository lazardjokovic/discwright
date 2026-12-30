namespace DiscWright.ViewModels.Areas;

/// <summary>
/// The tick that has DiscWright look for a newer version by itself as it opens.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> The owner, 30 December 2026: somebody who
/// never presses Check for new version never hears of one. It is off until
/// somebody turns it on, because it is the only time DiscWright would use the
/// internet without a press.
/// </para>
/// <para>
/// <strong>What it owns.</strong> Whether it is on, and writing that down.
/// </para>
/// <para>
/// <strong>What it reads.</strong> What was written down the last time, and
/// the looking itself, which it is handed and which belongs to
/// <c>UpdatingThisCopy</c>.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never looks while it is off, never
/// looks more than once a start, and never downloads or installs anything.
/// </para>
/// </remarks>
public sealed class ToldOfANewVersion
{
    private const string On = "yes";
    private const string Off = "no";

    private readonly Action<string> _keep;
    private readonly Func<Task> _look;
    private bool _isOn;

    /// <summary>The tick, as it was left.</summary>
    /// <param name="recalled">What was written down the last time, or nothing.</param>
    /// <param name="keep">Writes it down.</param>
    /// <param name="look">Asks whether there is a newer one, and says so only when there is.</param>
    public ToldOfANewVersion(string? recalled, Action<string> keep, Func<Task> look)
    {
        _keep = keep;
        _look = look;

        // Anything but a plain yes is off: a note that got damaged must not
        // turn on something that uses the internet.
        _isOn = recalled?.Trim() == On;
    }

    /// <summary>Whether it looks by itself as it opens.</summary>
    public bool IsOn
    {
        get => _isOn;
        set
        {
            if (value != _isOn)
            {
                _isOn = value;
                _keep(value ? On : Off);
            }
        }
    }

    /// <summary>Called once, when the window is on the screen.</summary>
    public Task LookAsItOpens() => _isOn ? _look() : Task.CompletedTask;
}
