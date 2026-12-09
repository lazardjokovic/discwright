using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// The work: whether something is running, what it says it is doing, how far
/// it has got, and what went wrong. The one thing every part that runs
/// anything shares.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> A build, a burn, a set and an erase each
/// run for a while, say what they are doing as they go, and end well or with
/// a reason. The window shows one of them at a time, in one bar and one line,
/// and lets nothing else start while one runs. This holds that one bar and
/// that one line, so the parts that run things can each be their own area and
/// still share it.
/// </para>
/// <para>
/// <strong>What it is not.</strong> It is not an area. Areas never reach into
/// one another; every area that runs something reaches into this, so it lives
/// beside the screen rather than among the areas, and the rule in
/// <c>ARCHITECTURE.md</c> names it as the one thing they share besides the
/// disc being made. It decides nothing: it holds what the running part told
/// it, and says so to the window.
/// </para>
/// <para>
/// <strong>Who writes it.</strong> Only the part that is running, under
/// <see cref="OneAtATime"/>, because a drive reports its progress from another
/// thread and a report landing as the run ends must not bring the bar back.
/// What is said about a change is said by the writer, at the point it was
/// said before this existed, so the window hears things in the same order.
/// </para>
/// <para>
/// Made on 9 December 2026 out of <c>MakeADisc</c>, moved as it was with
/// nothing it does changed, so that drives and burning, building and sets,
/// and the preview can each become an area.
/// </para>
/// </remarks>
public sealed class TheWork : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Held while a build starts or stops, and while a report lands.</summary>
    internal Lock OneAtATime { get; } = new();

    /// <summary>Whether a build is running right now.</summary>
    public bool IsWorking { get; internal set; }

    /// <summary>
    /// What the build is doing, in the words the build itself used.
    /// </summary>
    /// <remarks>
    /// Passed straight through rather than reworded here. The step knows what
    /// it is doing and this does not, and a window that invents its own account
    /// of somebody else's work is a window that will one day be wrong about it.
    /// </remarks>
    public string Doing { get; internal set; } = string.Empty;

    /// <summary>How far along, from nothing to one.</summary>
    public double HowFar { get; internal set; }

    /// <summary>Why the last build stopped, or null when it did not.</summary>
    public Refusal? ItWentWrong { get; internal set; }

    /// <summary>Says one of these changed, for whoever is listening.</summary>
    internal void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
