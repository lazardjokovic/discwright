using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Erasing a disc on its own: no image, no burn, no set. The Erase a disc
/// button, and what it does.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Somebody with a drawer of used
/// rewritables wants them blank again, without being half way through a burn
/// to be asked. They press Erase a disc, name the disc, and it is erased,
/// with the bar and the line saying so as it goes.
/// </para>
/// <para>
/// <strong>What it owns.</strong> Whether the button is live, and the erase
/// itself from the press to the look at the drives that follows it. Nothing
/// is kept between erases.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The drives found at the last look, to know
/// whether any holds a disc erasing would help, and the work, to know whether
/// something else is running. The erase goes through the same settling a
/// burn uses, handed to both by the screen, because it is the same act with
/// the same words in front of it.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never chooses the disc: whoever
/// asks names it, because which disc gets wiped is never a choice to make on
/// somebody's behalf. It never builds, never burns and never looks at the
/// drives itself; it asks for a look once it is done. It writes what it is
/// doing and what went wrong into the work, and when it starts and stops it
/// says one thing back to the screen, that the run changed, so every button
/// a run holds back is judged again. It never reaches into another area.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 9 December 2026, the third slice of
/// drives, blanks, burning and erasing, moved as it was with nothing it does
/// changed.
/// </para>
/// </remarks>
public sealed class ErasingADisc : INotifyPropertyChanged, IRunThatCanBeLeft
{
    private readonly TheWork _work;
    private readonly SettlingOnADrive _settling;
    private readonly Func<IReadOnlyList<Recorder>> _drives;
    private readonly Action<string, double> _say;
    private readonly Action _theRunChanged;
    private readonly Func<Task> _lookAgain;

    // What gives up an erase that has not begun, or nothing while none runs.
    private CancellationTokenSource? _stopping;

    /// <summary>Erasing, handed the work, the settling it shares with a burn, and what to say back.</summary>
    /// <param name="work">Whether something is running, and where what it is doing and what went wrong are written.</param>
    /// <param name="settling">What finds the discs that could be erased and erases one.</param>
    /// <param name="drives">The drives found at the last look.</param>
    /// <param name="say">One line about what is happening, and how far through it is.</param>
    /// <param name="theRunChanged">As the erase starts and stops: every button a run holds back is judged again.</param>
    /// <param name="lookAgain">Once the erase is over: the drives are looked at again.</param>
    internal ErasingADisc(
        TheWork work,
        SettlingOnADrive settling,
        Func<IReadOnlyList<Recorder>> drives,
        Action<string, double> say,
        Action theRunChanged,
        Func<Task> lookAgain)
    {
        _work = work;
        _settling = settling;
        _drives = drives;
        _say = say;
        _theRunChanged = theRunChanged;
        _lookAgain = lookAgain;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Whether there is a disc that erasing would make usable, and nothing
    /// else going on.
    /// </summary>
    /// <remarks>
    /// Nothing to do with having a disc to write. Somebody with a drawer of
    /// used rewritables wants them blank again, and until now the only way to
    /// erase one was to be half way through a burn and be asked.
    /// </remarks>
    public bool CanErase => !_work.IsWorking && _drives().Any(each => each.ErasingWouldHelp);

    /// <summary>
    /// Erases a disc, and nothing else. No image, no burn, no set.
    /// </summary>
    /// <remarks>
    /// The disc is named by whoever asks, because which disc gets wiped is
    /// never a choice to make on somebody's behalf.
    /// </remarks>
    public async Task EraseADisc(
        Func<IReadOnlyList<Recorder>, Task<Recorder?>> whichToErase,
        CancellationToken ct = default)
    {
        _work.ItWentWrong = null;
        _work.Tell(nameof(TheWork.ItWentWrong));

        using CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _stopping = stopping;
        CancellationToken whoeverCalled = ct;
        ct = stopping.Token;

        try
        {
            // Inside the catch-all, and that is the fix rather than a tidy-up.
            //
            // Asking the drives what they are holding is a pile of COM calls,
            // and it sat out here where nothing caught anything. So the box
            // reading "Attempt has been made to use a COM object that does not
            // have a backing class factory" arrived before a single thing had
            // been erased, from the sentence below rather than from the erase
            // the catch-all was written for.
            // BEFORE THE ASKING, NOT AFTER THE CHOOSING, and that is two
            // faults rather than tidiness.
            //
            // Say drops anything said while this is false, so the
            // "waiting for the drive" that the settling says on the line below was
            // thrown away every time: the one sentence written for this moment,
            // never once shown. And CanErase is !IsWorking, so the button stayed
            // live through the whole wait and a second press started a second
            // run of all of it.
            _work.IsWorking = true;
            _work.Tell(nameof(TheWork.IsWorking));
            _theRunChanged();
            Tell(nameof(CanErase));

            Outcome<IReadOnlyList<Recorder>> couldBe = await _settling.WhichCouldBeErased(ct);

            if (couldBe is Outcome<IReadOnlyList<Recorder>>.No nothingToErase)
            {
                _work.ItWentWrong = nothingToErase.Refusal;
                _work.Tell(nameof(TheWork.ItWentWrong));
                return;
            }

            // Either there was nothing to choose between, which cannot happen
            // past the refusal above, or somebody closed the question, which
            // erases nothing. Closing it is an answer and not a fault, so
            // there is nothing to say about it.
            if (couldBe is not Outcome<IReadOnlyList<Recorder>>.Ok(IReadOnlyList<Recorder> could)
                || await whichToErase(could) is not Recorder chosen)
            {
                return;
            }

            // The same erase a burn offers, with the same words in front of
            // it, because it is the same act.
            if (await _settling.Erase(chosen, ct) is Refusal why)
            {
                _work.ItWentWrong = why;
                _work.Tell(nameof(TheWork.ItWentWrong));
                return;
            }

            _say($"{chosen.Drive} is blank again", 1);
        }
        catch (OperationCanceledException) when (!whoeverCalled.IsCancellationRequested)
        {
            // The window is closing and nothing had been erased yet, which is
            // what was asked for and nothing to say anything about.
        }
        catch (Exception nobodyExpected) when (nobodyExpected is not OperationCanceledException)
        {
            // Anything that gets this far is something nobody wrote a
            // sentence for, and it still has to reach the window as an
            // answer. Letting it out turns into raw exception text in a
            // message box, which reads as a crash: that is how
            // "Attempt has been made to use a COM object that does not have
            // a backing class factory" reached Lazar.
            _work.ItWentWrong = Refusals.SomethingNobodyExpected("erasing the disc", nobodyExpected.Message);
            _work.Tell(nameof(TheWork.ItWentWrong));
        }
        finally
        {
            _stopping = null;
            _work.IsWorking = false;
            _work.Tell(nameof(TheWork.IsWorking));
            _theRunChanged();
            Tell(nameof(CanErase));
            await _lookAgain();
        }
    }

    /// <summary>Says again whether the button is live, after the drives or a run changed it.</summary>
    internal void TellCanErase() => Tell(nameof(CanErase));

    /// <inheritdoc />
    /// <remarks>
    /// A drive that is erasing cannot be told to stop, so nothing offers that:
    /// the window can wait for it, which is under a minute. Before it begins
    /// there is nothing to lose.
    /// </remarks>
    public AQuestion? BeforeLeavingIt()
    {
        if (_stopping is null or { IsCancellationRequested: true })
        {
            return null;
        }

        return _settling.IsErasing
            ? new AQuestion(
                "Close when the disc is blank?",
                "The disc is being erased, and that cannot be stopped part way. It usually takes under a minute. "
                    + "DiscWright closes by itself once it is blank. If something goes wrong, the window stays open "
                    + "and says so.",
                "Stay open",
                "Close when it is done")
            {
                IfClosed = AnAnswer.TheLikelyOne,
            }
            : new AQuestion("Close without erasing?", "Nothing has been erased yet.", "Stay open", "Close")
            {
                IfClosed = AnAnswer.TheLikelyOne,
            };
    }

    /// <inheritdoc />
    public bool IsEnding() => _stopping is { IsCancellationRequested: true };

    /// <inheritdoc />
    public void LeaveIt()
    {
        if (!_settling.IsErasing)
        {
            _stopping?.Cancel();
        }
    }

    /// <inheritdoc />
    /// <remarks>Nothing to take back: an erase under way ends by itself.</remarks>
    public void StayAfterAll()
    {
    }

    /// <inheritdoc />
    public bool EndedWithBadNews() => _work.ItWentWrong is not null;

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
