using System.ComponentModel;

using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Looking, when asked, whether every file the disc would be made of is still
/// where it was added from.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> xniwo, discwright#98: a button to be sure
/// that every file is still there. A list may be weeks old, and a build only
/// finds a file gone when it comes to it.
/// </para>
/// <para>
/// <strong>What it owns.</strong> Whether a look is under way, how far it has
/// got, stopping it, and what the last one found.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The disc as it stands, handed over by the
/// screen when a look begins, and the disk through what it is given.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never changes the list. A game that
/// has gone is made a red row by the screen, which it asks to look once it has
/// finished. And it never holds anything up: the window goes on working.
/// </para>
/// </remarks>
public sealed class CheckingTheFiles : INotifyPropertyChanged
{
    /// <summary>How many files between one word of how far it is and the next.</summary>
    internal const int EverySoMany = 250;

    private readonly Func<DiscProject> _disc;
    private readonly Func<DiscProject, Action<int>, CancellationToken, WhatIsStillThere> _look;
    private readonly Func<bool> _anythingOnIt;
    private readonly Action _somethingHasGone;
    private readonly Action<string> _say;

    private CancellationTokenSource? _stop;
    private int _far;

    /// <summary>Handed the disc, the looking itself, and who to tell.</summary>
    /// <param name="disc">The disc as it stands.</param>
    /// <param name="look">Looks at every file of it, away from the window.</param>
    /// <param name="anythingOnIt">Whether there is anything to look at, and nothing is running.</param>
    /// <param name="somethingHasGone">Asks the screen to look at its games again.</param>
    /// <param name="say">Writes into the log.</param>
    public CheckingTheFiles(
        Func<DiscProject> disc,
        Func<DiscProject, Action<int>, CancellationToken, WhatIsStillThere> look,
        Func<bool> anythingOnIt,
        Action somethingHasGone,
        Action<string> say)
    {
        _disc = disc;
        _look = look;
        _anythingOnIt = anythingOnIt;
        _somethingHasGone = somethingHasGone;
        _say = say;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Whether it is looking now.</summary>
    public bool IsLooking => _stop is not null;

    /// <summary>Whether the link does anything: there is a disc to look at, or a look to stop.</summary>
    public bool CanBePressed => IsLooking || _anythingOnIt();

    /// <summary>What the link says.</summary>
    public string WhatTheLinkSays => IsLooking ? "Stop checking" : "Check the files";

    /// <summary>How far it has got, or what it found; or nothing.</summary>
    public string? Said { get; private set; }

    /// <summary>Whether what it found is something to see to.</summary>
    public bool IsAWorry { get; private set; }

    /// <summary>Looks at every file, or stops the look that is under way.</summary>
    public async Task LookOrStop()
    {
        if (_stop is not null)
        {
            await _stop.CancelAsync().ConfigureAwait(true);
            return;
        }

        if (!_anythingOnIt())
        {
            return;
        }

        using CancellationTokenSource stop = new();
        _stop = stop;
        _far = 0;
        Say("Looking...", worry: false);

        DiscProject disc = _disc();
        Progress<int> far = new(SayHowFar);

        try
        {
            WhatIsStillThere found = await Task.Run(
                () => _look(disc, many =>
                {
                    if (many % EverySoMany == 0)
                    {
                        ((IProgress<int>)far).Report(many);
                    }
                }, stop.Token)).ConfigureAwait(true);

            _stop = null;
            Tell(found);
        }
        catch (OperationCanceledException)
        {
            _stop = null;
            Say(null, worry: false);
        }
        catch (Exception cannot) when (cannot is IOException or UnauthorizedAccessException)
        {
            _stop = null;
            Say("The files could not be looked at: " + cannot.Message, worry: true);
        }
        finally
        {
            _stop = null;
        }
    }

    /// <summary>What was found is no longer about the list as it is, so it goes.</summary>
    public void TheListChanged()
    {
        if (!IsLooking && Said is not null)
        {
            Say(null, worry: false);
        }
        else
        {
            TellAll();
        }
    }

    /// <summary>Something began or ended, which greys the link or gives it back.</summary>
    public void TellWhetherItCanBePressed() => TellAll();

    private void Tell(WhatIsStillThere found)
    {
        string words = found.InWords();

        // Every one of them in the log, since the line names three.
        _say(words);

        foreach (string gone in found.Gone)
        {
            _say("  not there: " + gone);
        }

        foreach (string changed in found.Changed)
        {
            _say("  another size: " + changed);
        }

        // First, because it changes the list, which would take the line away.
        if (found.Gone.Count > 0)
        {
            _somethingHasGone();
        }

        Say(words, worry: !found.IsAllWell);
    }

    /// <summary>A word that comes late, after the look has ended, is not said.</summary>
    private void SayHowFar(int many)
    {
        if (IsLooking && many > _far)
        {
            _far = many;
            Say("Looked at " + many.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " files so far...", worry: false);
        }
    }

    private void Say(string? words, bool worry)
    {
        Said = words;
        IsAWorry = worry;
        TellAll();
    }

    private void TellAll()
    {
        foreach (string each in new[] { nameof(IsLooking), nameof(CanBePressed), nameof(WhatTheLinkSays), nameof(Said), nameof(IsAWorry) })
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(each));
        }
    }
}
