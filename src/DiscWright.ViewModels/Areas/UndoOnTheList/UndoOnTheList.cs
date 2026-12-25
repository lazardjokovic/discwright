using System.Collections.ObjectModel;
using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Undo and Redo on the list of games: whatever changed the list last is
/// taken back, and can be done again.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> A game added, taken off, moved, renamed
/// or found in the wrong folder, a file taken out of one, a tick. Each could
/// only be put right by doing it over, and a game taken off by mistake came
/// back without its ticks, its name and its place. xniwo, discwright#98, 25
/// December 2026: "If someone moves a file and points to the wrong folder, I
/// don't think there's a Ctrl+Z option to reverse the action."
/// </para>
/// <para>
/// <strong>What it owns.</strong> The steps taken so far, each as how the
/// list stood before it and after it, the steps taken back, and what each is
/// called.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The shared <see cref="TheGamesOnIt"/>,
/// which it also puts back; whether something is running; and what the other
/// parts hand it of theirs to keep, as <see cref="AsItStood"/>.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It is never told that something is a
/// step. It is shown the list after every change and compares it with the
/// last time, so no way of changing the list can be forgotten here, and one
/// that changed nothing is no step. It never touches the artwork, the music,
/// the menu or the options, and never the disc's name or folder, except for
/// the ones a game gave by being the first, while they are still those.
/// </para>
/// </remarks>
public sealed class UndoOnTheList : INotifyPropertyChanged
{
    /// <summary>More than anybody goes back, and not for ever: each holds a list.</summary>
    internal const int TheMostSteps = 100;

    private readonly TheGamesOnIt _onIt;
    private readonly TheWork _work;
    private readonly Func<IReadOnlyList<AGameNotFound>> _notFound;
    private readonly IReadOnlyList<Func<AsItStood>> _others;
    private readonly Func<(string Label, string Folder)> _called;
    private readonly Action<string, string> _callIt;
    private readonly Action _takeTheTicks;
    private readonly Action _seeWhichAreGone;
    private readonly Action<AThingOnTheDisc?> _pick;

    // The newest last. How the list stood before each step, and after it.
    private readonly List<(HowTheListStood Before, HowTheListStood After)> _done = [];
    private readonly List<(HowTheListStood Before, HowTheListStood After)> _takenBack = [];

    // How the list stood when it was last looked at, or nothing when what is
    // looked at next is where things start: a project just opened.
    private HowTheListStood? _last;

    private int _within;
    private bool _puttingBack;

    internal UndoOnTheList(
        TheGamesOnIt onIt,
        TheWork work,
        Func<IReadOnlyList<AGameNotFound>> notFound,
        IReadOnlyList<Func<AsItStood>> others,
        Func<(string Label, string Folder)> called,
        Action<string, string> callIt,
        Action takeTheTicks,
        Action seeWhichAreGone,
        Action<AThingOnTheDisc?> pick)
    {
        _onIt = onIt;
        _work = work;
        _notFound = notFound;
        _others = others;
        _called = called;
        _callIt = callIt;
        _takeTheTicks = takeTheTicks;
        _seeWhichAreGone = seeWhichAreGone;
        _pick = pick;

        // The list is not changed under a build, so neither is it back.
        _work.PropertyChanged += (_, said) =>
        {
            if (said.PropertyName == nameof(TheWork.IsWorking))
            {
                TellWhatItCan();
            }
        };
    }

    /// <summary>For the window, which binds to all of this by name.</summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Whether there is a change to take back, and nothing running.</summary>
    public bool CanUndo => CanPress(_done);

    /// <summary>Whether there is one to do again, and nothing running.</summary>
    public bool CanRedo => CanPress(_takenBack);

    /// <summary>What Undo would take back, said when it is pointed at.</summary>
    public string WhatUndoDoes => _done.Count > 0
        ? $"Undo {WhatAStepWas.InWords(_done[^1].Before, _done[^1].After)} (Ctrl+Z)"
        : "Nothing to undo. Undo takes back the last change to this list. (Ctrl+Z)";

    /// <summary>What Redo would do again.</summary>
    public string WhatRedoDoes => _takenBack.Count > 0
        ? $"Redo {WhatAStepWas.InWords(_takenBack[^1].Before, _takenBack[^1].After)} (Ctrl+Y)"
        : "Nothing to redo. Redo does again what Undo took back. (Ctrl+Y)";

    /// <summary>Takes the last change back.</summary>
    /// <returns>The row to look at now, or nothing when none stands out.</returns>
    public AThingOnTheDisc? Undo() => CanUndo ? Step(_done, _takenBack, step => (step.After, step.Before)) : null;

    /// <summary>Does again what was taken back last.</summary>
    /// <returns>The row to look at now, or nothing when none stands out.</returns>
    public AThingOnTheDisc? Redo() => CanRedo ? Step(_takenBack, _done, step => (step.Before, step.After)) : null;

    /// <summary>
    /// Everything done before this is let go of is one step, however many
    /// times the list changes: a folder of five games is added by one press
    /// and is taken back by one.
    /// </summary>
    public IDisposable OneStep()
    {
        _within++;
        return new UntilLetGo(() =>
        {
            _within--;
            Look();
        });
    }

    /// <summary>
    /// Looks at the list after something may have changed it. Cheap when
    /// nothing did: it is asked for every letter typed into the disc's name.
    /// </summary>
    internal void Look()
    {
        if (_within > 0 || _puttingBack)
        {
            return;
        }

        HowTheListStood now = AsItStandsNow();

        if (_last is HowTheListStood before && !before.IsTheSameAs(now) && !before.AGameWentBefore(now))
        {
            _done.Add((before, now));
            _takenBack.Clear();

            if (_done.Count > TheMostSteps)
            {
                _done.RemoveAt(0);
            }
        }

        _last = now;
        TellWhatItCan();
    }

    /// <summary>
    /// Another disc: a project opened, or a new one started. How the list
    /// stands the next time it is looked at is where things begin.
    /// </summary>
    internal void Forget()
    {
        _done.Clear();
        _takenBack.Clear();
        _last = null;
    }

    private bool CanPress(List<(HowTheListStood Before, HowTheListStood After)> steps) =>
        steps.Count > 0 && _within == 0 && !_work.IsWorking;

    private AThingOnTheDisc? Step(
        List<(HowTheListStood Before, HowTheListStood After)> from,
        List<(HowTheListStood Before, HowTheListStood After)> onto,
        Func<(HowTheListStood Before, HowTheListStood After), (HowTheListStood From, HowTheListStood To)> way)
    {
        (HowTheListStood Before, HowTheListStood After) step = from[^1];
        (HowTheListStood was, HowTheListStood to) = way(step);

        from.RemoveAt(from.Count - 1);
        onto.Add(step);

        _puttingBack = true;

        try
        {
            StandAs(to, was);
        }
        finally
        {
            _puttingBack = false;
            _last = AsItStandsNow();
        }

        AThingOnTheDisc? row = TheRowToLookAt(was, to);

        if (row is not null)
        {
            _pick(row);
        }

        TellWhatItCan();

        return row;
    }

    private void StandAs(HowTheListStood to, HowTheListStood was)
    {
        bool anyComesBack = to.Games.Any(each => !_onIt.AsFound.Any(on =>
            string.Equals(on.Path, each.Game.Path, StringComparison.OrdinalIgnoreCase)));

        Replace(_onIt.AsFound, [.. to.Games.Select(each => each.Game)]);
        Replace(_onIt.AddOnsAsFound, to.AddOns);
        Replace(_onIt.Loose, to.Loose);
        Put(_onIt.Games, [.. to.Games.Select(each => each.Game)]);
        Put(_onIt.Tree, [.. to.Games.Select(each => each.Row)]);

        foreach (AGameAsItStood game in to.Games)
        {
            if (game.Row.Name != game.Game.Name)
            {
                game.Row.AnswerTo(game.Game.Name);
            }

            game.Row.TickAllBut(game.Off);
        }

        foreach (AsItStood other in to.Others)
        {
            other.PutBack();
        }

        // Only what a game gave the disc by being the first on it, and only
        // while it is still that: a name typed since is somebody's own.
        (string label, string folder) = _called();
        _callIt(label == was.Label ? to.Label : label, folder == was.Folder ? to.Folder : folder);

        // Which carries the ticks into the games, and says what changed.
        _takeTheTicks();

        // A game may come back whose folder has gone meanwhile. It is red
        // then, as it would be had it been on the list all along.
        if (anyComesBack)
        {
            _seeWhichAreGone();
        }
    }

    // The game that is not as it was, so that it is seen what happened, and
    // otherwise the one that was picked.
    private AThingOnTheDisc? TheRowToLookAt(HowTheListStood was, HowTheListStood now)
    {
        AGameAsItStood? other = now.Games.FirstOrDefault(each => !was.Games.Any(each.IsTheSameAs));

        return other is not null && _onIt.Tree.Contains(other.Row) ? other.Row
            : _onIt.GameOf(_onIt.Picked) >= 0 ? _onIt.Picked
            : null;
    }

    private HowTheListStood AsItStandsNow()
    {
        (string label, string folder) = _called();

        return new HowTheListStood(
            [.. _onIt.AsFound.Zip(_onIt.Tree).Select(each => new AGameAsItStood(each.First, each.Second, WhatIsOff(each.Second)))],
            [.. _onIt.AddOnsAsFound],
            [.. _onIt.Loose],
            [.. _notFound()],
            [.. _others.Select(each => each())],
            label,
            folder);
    }

    private static HashSet<AThingOnTheDisc> WhatIsOff(AThingOnTheDisc row) =>
        row.IsOn == true ? [] : [.. row.EveryThing().Where(each => each.IsOn == false)];

    // Only the rows that are not where they should be, so that putting one
    // back into a list of forty draws one.
    private static void Put<T>(ObservableCollection<T> there, IReadOnlyList<T> wanted)
        where T : class
    {
        HashSet<object> staying = new(wanted, ReferenceEqualityComparer.Instance);

        for (int at = there.Count - 1; at >= 0; at--)
        {
            if (!staying.Contains(there[at]))
            {
                there.RemoveAt(at);
            }
        }

        for (int at = 0; at < wanted.Count; at++)
        {
            int now = at;

            while (now < there.Count && !ReferenceEquals(there[now], wanted[at]))
            {
                now++;
            }

            if (now == there.Count)
            {
                there.Insert(at, wanted[at]);
            }
            else if (now != at)
            {
                there.Move(now, at);
            }
        }
    }

    private static void Replace<T>(List<T> what, IReadOnlyList<T> with)
    {
        what.Clear();
        what.AddRange(with);
    }

    private void TellWhatItCan()
    {
        Tell(nameof(CanUndo));
        Tell(nameof(CanRedo));
        Tell(nameof(WhatUndoDoes));
        Tell(nameof(WhatRedoDoes));
    }

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private sealed class UntilLetGo(Action letGo) : IDisposable
    {
        private Action? _letGo = letGo;

        public void Dispose()
        {
            Action? now = _letGo;
            _letGo = null;
            now?.Invoke();
        }
    }
}
