namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Closing the window while something runs: a build, a burn, an erase or a
/// copy to a stick. It asks first, and closes once the run has ended.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Closing the window in the middle of a
/// build left half a disc in the folder, and in the middle of a burn it left
/// a ruined disc in the drive, and neither said a word. Now the window asks.
/// Somebody who says close gets the run ended the way that does no harm, and
/// the window closes by itself after that.
/// </para>
/// <para>
/// <strong>What it owns.</strong> Whether the window is waiting for a run to
/// end so that it can close, which run that is, and whether the question is
/// on the screen now.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The runs there are, each of which says what
/// to ask about it and ends itself when told, and the answer, through whatever
/// puts the question on the screen.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never words a question, never stops
/// anything that somebody did not say to leave, and never asks about a disc
/// that is not saved: that question comes after this one, when the run is over
/// and there is something to save.
/// </para>
/// </remarks>
/// <param name="runs">Everything that can run, of which one runs at a time.</param>
public sealed class ClosingDuringARun(IReadOnlyList<IRunThatCanBeLeft> runs)
{
    // The run the window closes after, or nothing while it is not to close.
    private IRunThatCanBeLeft? _closesAfter;

    private bool _asking;

    /// <summary>Whether somebody has said to close, and the run has still to end.</summary>
    public bool IsWaitingToClose => _closesAfter is not null;

    /// <summary>
    /// Whether the window may close now. Asks when something runs, and
    /// arranges for the window to close later when that is the answer.
    /// </summary>
    /// <param name="staysFor">Puts a question on the screen, and answers true for its likely answer, which is to stay.</param>
    public bool MayCloseNow(Func<AQuestion, bool> staysFor)
    {
        ArgumentNullException.ThrowIfNull(staysFor);

        // Every answer is there when it is asked for, so this never waits.
        return MayCloseOnceAnswered(asked => Task.FromResult(staysFor(asked))).GetAwaiter().GetResult();
    }

    /// <summary>
    /// The same, for a window whose questions are answered later. Without a
    /// run there is nothing to ask, and the answer is there at once.
    /// </summary>
    /// <remarks>
    /// WPF holds the program until a box is answered, and Avalonia goes on
    /// behind it. The judgement is the same one, so it is written once.
    /// </remarks>
    /// <param name="staysFor">Puts a question on the screen, and answers true for its likely answer, which is to stay.</param>
    public async Task<bool> MayCloseOnceAnswered(Func<AQuestion, Task<bool>> staysFor)
    {
        ArgumentNullException.ThrowIfNull(staysFor);

        // Closed again with the question still on the screen. A box put up by
        // the run over the question wakes the window behind it, so this can
        // happen, and one question is enough.
        if (_asking)
        {
            return false;
        }

        _asking = true;

        try
        {
            return await Ask(staysFor);
        }
        finally
        {
            _asking = false;
        }
    }

    /// <summary>
    /// Whether to close the window now that a run is over: somebody said to,
    /// and it ended with nothing they have to know first.
    /// </summary>
    /// <remarks>
    /// Said once the run has shown whatever it had to show. Not while the
    /// question is up again: then the answer to it closes the window.
    /// </remarks>
    public bool ClosesNow()
    {
        if (_asking || _closesAfter is not IRunThatCanBeLeft over)
        {
            return false;
        }

        _closesAfter = null;

        return !over.EndedWithBadNews();
    }

    private async Task<bool> Ask(Func<AQuestion, Task<bool>> staysFor)
    {
        while (true)
        {
            if (runs.FirstOrDefault(each => each.IsEnding()) is IRunThatCanBeLeft ending)
            {
                _closesAfter = ending;
                return false;
            }

            if (WhatRuns() is not (IRunThatCanBeLeft run, AQuestion asked))
            {
                _closesAfter = null;
                return true;
            }

            if (await staysFor(asked))
            {
                _closesAfter = null;
                run.StayAfterAll();
                return false;
            }

            // The run goes on behind the question. If it has moved on, from
            // writing a disc to checking it say, the answer was to something
            // else, so the new question is asked, or none when it is over.
            if (WhatRuns() is (IRunThatCanBeLeft still, AQuestion now) && still == run && now == asked)
            {
                _closesAfter = run;
                run.LeaveIt();
                return false;
            }
        }
    }

    private (IRunThatCanBeLeft Run, AQuestion Asks)? WhatRuns()
    {
        foreach (IRunThatCanBeLeft each in runs)
        {
            if (each.BeforeLeavingIt() is AQuestion asks)
            {
                return (each, asks);
            }
        }

        return null;
    }
}
