using System.ComponentModel;

using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>How the question about what else was in a folder was put away.</summary>
public enum HowItWasAnswered
{
    /// <summary>The ticked ones go on the disc with the game.</summary>
    PutTheseOnToo,

    /// <summary>A decision to leave every one of them off, taken by somebody who read the list.</summary>
    NoneOfThem,

    /// <summary>
    /// The window was shut, which is neither answer: somebody wanting out of
    /// the question. The folder is left alone and can be pointed at again.
    /// </summary>
    ShutWithoutAnswering,
}

/// <summary>
/// What else was in the folder a game came out of, and what somebody wants
/// done with each thing: all the question knows, with no window in it.
/// </summary>
/// <remarks>
/// It was in the Windows dialog's own code, where a test could only read the
/// text of it. Linux has a window of its own, and would have had to type it
/// all out a second time.
/// </remarks>
public sealed class WhatElseWasInThere : INotifyPropertyChanged
{
    private readonly GameFolder _game;

    /// <param name="game">The game the folder turned out to be.</param>
    /// <param name="left">What the folder held beyond it.</param>
    /// <param name="after">How many more folders are still to be asked about after this one.</param>
    public WhatElseWasInThere(GameFolder game, IReadOnlyList<LeftBehind> left, int after)
    {
        _game = game;
        string? installer = game.Installer?.Name;

        TheSameForTheRestSays = WhatWasLeftBehind.TheSameForTheRest(after);

        // A folder is one row, not one per file inside it: an artbook is one
        // answer, not forty.
        IReadOnlyList<LeftBehind> rows = WhatWasLeftBehind.Gathered(left);

        Files = [.. rows.Select(each => new OneOfThem(each, installer))];

        Headline = WhatWasLeftBehind.Headline(rows);

        AboutPatches = WhatWasLeftBehind.AboutThePatches(installer, left);

        // The two lines that follow the ticks follow every tick: the big
        // button greys when nothing is wanted, and the tick-them-all link
        // turns into untick-them-all once there is nothing left to tick.
        foreach (OneOfThem each in Files)
        {
            each.PropertyChanged += (_, what) =>
            {
                if (what.PropertyName == nameof(OneOfThem.Wanted))
                {
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AnyWanted)));
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TickingThemAllSays)));
                }
            };
        }
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>What the tick for the games after this one says, or nothing when none follow.</summary>
    public string? TheSameForTheRestSays { get; }

    /// <summary>Whether the games after this one are to be answered the same way.</summary>
    public bool TheSameForTheRest { get; set; }

    /// <summary>
    /// Whether anything is ticked at all. With nothing ticked, "Put these
    /// on too" would put nothing on, which is the other button's job, so
    /// it greys instead of lying.
    /// </summary>
    public bool AnyWanted => Files.Any(one => one.Wanted);

    /// <summary>What the tick-them-all link says, which is what it will do.</summary>
    public string TickingThemAllSays =>
        WhatWasLeftBehind.TickingThemAllSays(WhatWasLeftBehind.TickingThemAllTicks(Files.Select(one => one.Wanted)));

    /// <summary>
    /// Every row ticked at once, for the person keeping everything: the
    /// patch defaults untick what the installer covers, and an archive
    /// disc wants it anyway. Or every row unticked, once all are, for the
    /// person who wants three things out of thirty.
    /// </summary>
    public void TickThemAll()
    {
        bool ticks = WhatWasLeftBehind.TickingThemAllTicks(Files.Select(one => one.Wanted));

        foreach (OneOfThem each in Files)
        {
            each.Wanted = ticks;
        }
    }

    /// <summary>The files, each with what somebody wants done with it.</summary>
    public IReadOnlyList<OneOfThem> Files { get; }

    /// <summary>The line at the top.</summary>
    public string Headline { get; }

    /// <summary>
    /// What a patch is and what this disc's installer already carries, said
    /// once above the rows, or nothing when no patch is among the files.
    /// </summary>
    public string? AboutPatches { get; }

    /// <summary>
    /// The game as it should now be and whatever is to be attached to it, or
    /// nothing when the question was shut rather than answered.
    /// </summary>
    /// <remarks>
    /// "None of them" and the cross both put nothing on, and they are not the
    /// same thing. The first is a decision, taken by somebody who read the
    /// list. Treating the cross as one dropped every file in silence, which
    /// is the one thing this question exists to prevent.
    /// </remarks>
    public (GameFolder Game, IReadOnlyList<LeftBehind> AddOns, TheSameAnswers? ForTheRest)? Answered(HowItWasAnswered how)
    {
        // The folder is left alone and can be pointed at again.
        if (how == HowItWasAnswered.ShutWithoutAnswering)
        {
            return null;
        }

        bool taking = how == HowItWasAnswered.PutTheseOnToo;

        // The same answers for the games after this one: None of them
        // included, which is an answer too.
        TheSameAnswers? forTheRest = TheSameForTheRest && TheSameForTheRestSays is not null
            ? TheSameAnswers.From(Files.Select(one => (one.What, one.Wanted && taking, (WhatBecomesOfIt)one.Treatment)), _game.Installer?.Name)
            : null;

        if (!taking)
        {
            return (_game, [], forTheRest);
        }

        (GameFolder taken, IReadOnlyList<LeftBehind> addOns) = WhatWasLeftBehind.Answered(
            _game,
            Files.Where(one => one.Wanted).Select(one => (one.What, (WhatBecomesOfIt)one.Treatment)));

        return (taken, addOns, forTheRest);
    }
}

/// <summary>One file in the list, and what is to become of it.</summary>
public sealed class OneOfThem : INotifyPropertyChanged
{
    private readonly string? _installer;
    private bool _wanted;
    private int _treatment;

    internal OneOfThem(LeftBehind what, string? installer)
    {
        What = what;
        _installer = installer;

        // Ticked to begin with, because somebody pointed at the folder these
        // came from, and the surprise worth avoiding is losing a file rather
        // than gaining one. The one exception is a patch the installer
        // provably already covers, which starts off with its reason on its
        // line, the owner's design on 2026-11-09.
        _wanted = what.WantedAgainst(installer);
        _treatment = (int)what.Suggested;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    internal LeftBehind What { get; }

    public string Name => What.Name;

    public string Size => ByteSize.Describe(What.Bytes);

    /// <summary>
    /// What the row's dropdown answers to, which has to differ per row.
    /// </summary>
    /// <remarks>
    /// Every row in this list is the same template, so an id written into it
    /// would be the same id on all of them, and a test finding the first would
    /// pass while saying nothing about the rest.
    /// </remarks>
    public string WhatToDoWithIt => Name + ": what to do with it";

    /// <summary>
    /// The line under the name: what the file looks like, and for a patch
    /// the names can judge, what it adds against this disc's installer.
    /// </summary>
    public string Explains => What.ExplainedAgainst(_installer);

    public bool Wanted
    {
        get => _wanted;
        set
        {
            _wanted = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Wanted)));
        }
    }

    /// <summary>Whether it may be taken as another version of the game, which only an installer may.</summary>
    public bool CanBeAVersion => What.CanBeAVersion;

    /// <summary>Which of the five answers, by <see cref="WhatBecomesOfIt"/>, in the dropdown's order.</summary>
    public int Treatment
    {
        get => _treatment;
        set
        {
            _treatment = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Treatment)));
        }
    }
}
