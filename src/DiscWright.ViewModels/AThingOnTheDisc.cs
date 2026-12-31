using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// One row of the tree of what goes on the disc: a game, a folder inside it,
/// a file, or an add-on.
/// </summary>
/// <remarks>
/// <para>
/// A tick that can be taken off. Everything underneath a row follows it, and a
/// row follows what is underneath it: a folder with some of its files left out
/// is neither on nor off, and saying it is either would be a lie about what
/// will be written.
/// </para>
/// <para>
/// The tree holds <strong>everything that was found</strong> and never forgets
/// a row that was turned off, because turning it back on has to put the same
/// file back. What will actually be written is read off the tree each time it
/// changes, so there is one source of truth and no second list to drift.
/// </para>
/// </remarks>
public sealed class AThingOnTheDisc : INotifyPropertyChanged
{
    private readonly List<AThingOnTheDisc> _inside = [];
    private readonly List<AThingOnTheDisc> _shown = [];
    private readonly Action? _tell;
    private readonly long _own;
    private readonly int _files;
    private readonly string? _aside;
    private AThingOnTheDisc? _above;
    private bool _on = true;
    private bool? _opened;
    private string? _under;

    /// <summary>A row with nothing under it: a file, or an add-on.</summary>
    /// <param name="name">What to show.</param>
    /// <param name="bytes">How big it is.</param>
    /// <param name="what">
    /// What kind of thing it is, where that matters: the installer and an
    /// add-on are both worth naming, an ordinary file is not.
    /// </param>
    /// <param name="itsPath">
    /// Where it is, as the thing that will be built needs to name it. For a
    /// file that is its path relative to the game folder; for an add-on it is
    /// the full path it was found at.
    /// </param>
    /// <param name="tell">Called whenever any tick anywhere below changes.</param>
    /// <param name="aside">
    /// One more line for the hover, when there is something worth saying
    /// that the name and the path do not: for a patch, what it adds against
    /// the disc's installer, so the dialog's reason is not gone at OK.
    /// </param>
    /// <param name="files">
    /// How many files the row stands for: one, except for a folder of a
    /// game's own taken whole, which is one row and every file inside it.
    /// </param>
    public AThingOnTheDisc(
        string name, long bytes, string? what, string itsPath, Action? tell = null, string? aside = null, int files = 1)
    {
        Name = name;
        _own = bytes;
        _files = files;
        What = what;
        ItsPath = itsPath;
        _tell = tell;
        _aside = aside;
        Inside = new ReadOnlyCollection<AThingOnTheDisc>(_inside);
        ShownUnderIt = new ReadOnlyCollection<AThingOnTheDisc>(_shown);
    }

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>What to show for it.</summary>
    public string Name { get; private set; }

    /// <summary>
    /// Whether this row is being renamed right now, which only a game's own
    /// row ever is. The window swaps the name for a box while it is so.
    /// </summary>
    public bool IsBeingRenamed { get; private set; }

    /// <summary>
    /// Opens the row for renaming. Only a game's own row: a file keeps the
    /// name it has on disk, because the disc will carry that name whatever
    /// the list says.
    /// </summary>
    internal void BeginRenaming()
    {
        if (!IsAWholeGame || IsBeingRenamed)
        {
            return;
        }

        IsBeingRenamed = true;
        Announce(nameof(IsBeingRenamed));
    }

    /// <summary>Shuts the row again, whatever happened in it.</summary>
    internal void StopRenaming()
    {
        if (!IsBeingRenamed)
        {
            return;
        }

        IsBeingRenamed = false;
        Announce(nameof(IsBeingRenamed));
    }

    /// <summary>
    /// The new name, said so the row on the window follows. The screen is
    /// the one that calls this, after it has renamed the game the row
    /// stands for, so the two cannot disagree.
    /// </summary>
    internal void AnswerTo(string name)
    {
        Name = name;
        Announce(nameof(Name));

        // And everything that says the name: pointed at after a rename, the
        // row went on saying the old one.
        Announce(nameof(InFull));
        Announce(nameof(OnHover));
    }

    /// <summary>
    /// Whether it shares a menu button with other versions of the game, and
    /// that button's words, or nothing. Said by the area that knows,
    /// Areas/SeveralVersions, whenever the list changes.
    /// </summary>
    internal void StandUnder(string? words)
    {
        if (words == _under)
        {
            return;
        }

        _under = words;
        Announce(nameof(WhatItSays));
        Announce(nameof(OnHover));
    }

    private void Announce(string what) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(what));

    /// <summary>
    /// What kind of thing it is, or nothing for an ordinary file.
    /// </summary>
    public string? What { get; }

    /// <summary>What it is, as its row says it: a game only when it is one of several versions.</summary>
    public string? WhatItSays => _under is null ? What : "version";

    /// <summary>
    /// Whether it is one of its game's own, which one click turns from the
    /// manual into an extra or back.
    /// </summary>
    public bool CanBeEither => What is TheTreeOfWhatGoesOn.TheManual or TheTreeOfWhatGoesOn.AnExtra;

    /// <summary>What clicking what it is would do, said on hover.</summary>
    public string? WhatItCouldBe => What switch
    {
        TheTreeOfWhatGoesOn.TheManual => "Make it one of the game's extras instead",
        TheTreeOfWhatGoesOn.AnExtra => "Make it the game's manual instead",
        _ => null
    };

    /// <summary>
    /// Where it is. A file's path relative to its game folder, or an add-on's
    /// own path.
    /// </summary>
    public string ItsPath { get; }

    /// <summary>
    /// What hovering the row says: its name in full, and where it came from.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The row has a fixed width and trims what will not fit, so a long name
    /// is readable nowhere else. It goes first, because the name is what was
    /// clipped and what somebody is hovering to read.
    /// </para>
    /// <para>
    /// Then where it is, when that says something the name does not. An
    /// add-on is the case that needs it most: the row shows a tidy version of
    /// what the patch calls itself, and the file on disk is called something
    /// else entirely, which is the name somebody looking for it will see.
    /// </para>
    /// <para>
    /// Worked out here rather than by a converter in the window, so a test
    /// with no window in it can ask what the row would say.
    /// </para>
    /// </remarks>
    public string InFull
    {
        get
        {
            string said = ItsPath.Length == 0 || string.Equals(ItsPath, Name, StringComparison.Ordinal)
                ? Name
                : Name + (char)10 + ItsPath;

            return _aside is null ? said : said + (char)10 + _aside;
        }
    }

    /// <summary>
    /// What the row says when pointed at: <see cref="InFull"/>, and on a
    /// game's own row how to rename it.
    /// </summary>
    /// <remarks>
    /// A double click has renamed a game since the first version, and
    /// nothing on the window said so. The owner, 9 December 2026: "option to
    /// rename each game in the menu, does that make sense?"
    /// </remarks>
    public string OnHover => IsAWholeGame ? InFull + UnderWhichButton + (char)10 + (char)10 + HowAGameIsRenamed : InFull;

    private string UnderWhichButton => _under is null
        ? string.Empty
        : (char)10 + "Under one button on the menu, " + _under + ", with its other versions.";

    /// <summary>
    /// The line on a game's hover that says how to rename it, and what a new
    /// name does not touch.
    /// </summary>
    public const string HowAGameIsRenamed =
        "Double-click it, press F2 or right-click it to rename it on the menu. Its files keep their own names.";

    /// <summary>Everything directly under it.</summary>
    public ReadOnlyCollection<AThingOnTheDisc> Inside { get; }

    /// <summary>
    /// How big it is: its own size, or everything under it added up.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Of everything, not of what is ticked. A folder that shrinks as rows are
    /// turned off would make it impossible to see how much is being left
    /// behind, which is the question somebody turning rows off is asking.
    /// </para>
    /// <para>
    /// Worked out rather than added up as rows arrive. A folder is put under
    /// its parent before anything goes in it, so a running total taken at that
    /// moment is a total of nothing.
    /// </para>
    /// </remarks>
    public long Bytes => _inside.Count == 0 ? _own : _inside.Sum(each => each.Bytes);

    /// <summary>
    /// How many files are on the disc for it: its own count for a row with
    /// nothing under it, and the sum of what is under it otherwise.
    /// </summary>
    public int Files => _inside.Count == 0 ? _files : _inside.Sum(each => each.Files);

    /// <summary>How big it is, in words, for the row to show.</summary>
    /// <remarks>
    /// Said here rather than through a converter in the window. A converter
    /// would be a second place for the same decision to live, and this can be
    /// asked a question by a test that has no window in it.
    /// </remarks>
    public string HowBig => ByteSize.Describe(Bytes);

    /// <summary>Whether it has anything under it.</summary>
    public bool HasThingsInside => _inside.Count > 0;

    /// <summary>
    /// What a click on a row's box turns it into: ticked goes off, off goes
    /// on, and a folder with some of it left out goes all on, the useful half
    /// of the gesture.
    /// </summary>
    /// <remarks>
    /// Not left to WPF, whose three-state box goes from ticked to mixed. A
    /// mixed answer reads as "all of it on", so a ticked folder clicked stayed
    /// ticked, and in 2.1.0 no folder could be taken off with the mouse at
    /// all. Found from xniwo's comment on #98, 12 December 2026.
    /// </remarks>
    public static bool WhatAClickMakes(bool? now) => now != true;

    /// <summary>
    /// Rows under it that are only there to be looked at: the numbered
    /// parts of an installer. They are not <see cref="Inside"/> it. Nothing
    /// that reads ticks, sizes or what goes on the disc walks them, because
    /// they have no tick: the installer's one tick is theirs.
    /// </summary>
    /// <remarks>
    /// The owner, 21 November 2026, the day the parts became one row with
    /// their installer: leaving one off would break the installer, so they
    /// must not be tickable, "but the user should still be able to drop
    /// them down if he wants, always collapsed by default".
    /// </remarks>
    public ReadOnlyCollection<AThingOnTheDisc> ShownUnderIt { get; }

    /// <summary>
    /// What the list draws under this row when it is opened: what is inside
    /// it, or for a row with nothing inside, what is only shown under it.
    /// </summary>
    public ReadOnlyCollection<AThingOnTheDisc> WhatOpensUnderIt => _inside.Count > 0 ? Inside : ShownUnderIt;

    /// <summary>Whether there is anything to open it for.</summary>
    public bool CanBeOpened => _inside.Count > 0 || _shown.Count > 0;

    /// <summary>
    /// Whether this row is only there to be looked at: no tick, no cross,
    /// nothing to take hold of. It goes where the row above it goes.
    /// </summary>
    public bool IsOnlyToLookAt { get; private set; }

    /// <summary>Puts a row under it to be looked at and nothing else.</summary>
    public AThingOnTheDisc Showing(AThingOnTheDisc thing)
    {
        thing._above = this;
        thing.IsOnlyToLookAt = true;
        _shown.Add(thing);
        return this;
    }

    /// <summary>
    /// Whether the row is open on the window, showing what is under it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A game starts open and the folders inside it start shut. Every row
    /// used to open, and a folder of game files is three hundred rows of
    /// them, so one such game filled the panel and the game under it was
    /// below the fold.
    /// </para>
    /// <para>
    /// On the row rather than only on the window, because taking a row off
    /// rebuilds the branch it was in, and open state that lived in the
    /// window's own rows died with them: pressing the cross inside an open
    /// folder snapped the folder shut under the mouse. The rebuild carries
    /// this across, in <see cref="TheTreeOfWhatGoesOn.Remembering"/>.
    /// </para>
    /// </remarks>
    public bool IsOpened
    {
        get => _opened ?? IsAWholeGame;
        set
        {
            if (value == IsOpened)
            {
                return;
            }

            _opened = value;
            Announce(nameof(IsOpened));
        }
    }

    /// <summary>How many rows sit above it: nought for a game.</summary>
    public int HowDeep => _above is null ? 0 : _above.HowDeep + 1;

    /// <summary>
    /// How much room the name is given, so that what follows the name starts
    /// at the same place on every row.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A tree indents a row by its depth, and the row is laid out left to
    /// right from wherever it was indented to, so a file three folders down
    /// had its size nearly sixty pixels right of a game's. Four depths on the
    /// window meant four columns of numbers and no way to compare any of them,
    /// which is a list of sizes that cannot be read down.
    /// </para>
    /// <para>
    /// Taking the indent back off the name is what fixes it: the name is the
    /// one thing on the row that can lose a little width without losing
    /// anything, because it already trims and says itself in full on hover.
    /// </para>
    /// <para>
    /// <strong>Pixels, in a view model, on purpose.</strong> Nothing may
    /// reference the window project, so a number that lives in the window is a
    /// number no test can ask about, and this one is the whole of whether the
    /// sizes line up. It is here for the same reason <see cref="HowBig"/> and
    /// <see cref="InFull"/> are.
    /// </para>
    /// </remarks>
    public double HowWideTheNameIs =>
        Math.Max(TheLeastANameGets, TheNameGets - (HowDeep * EachLevelIndentsBy));

    /// <summary>
    /// The same in a list this wide: whatever the list has over what it was
    /// drawn at goes to the names, so the sizes stay in one column at its
    /// right edge and a long name is read without pointing at it.
    /// </summary>
    /// <param name="list">How wide the list is, inside its border.</param>
    public double HowWideTheNameIsIn(double list) => HowWideTheNameIs + Math.Max(0, list - TheListWasDrawnAt);

    /// <summary>How wide the list is, inside its border, in a window of the size it opens at.</summary>
    public const double TheListWasDrawnAt = 478;

    /// <summary>What the name gets on a row that is not indented at all.</summary>
    /// <remarks>
    /// It was 250 until the cross that takes a row off joined the row on
    /// 2026-11-09. The cross's width and margin came out of the name,
    /// because the name is the one thing on the row that can lose a little
    /// width without losing anything, and the row width guard holds the
    /// whole sum to the panel.
    /// <para>
    /// Then 240 until 2026-11-13, when it gave up another 16. xniwo found on
    /// 2.0.1 that with enough games for the list to scroll, the cross was
    /// gone from every row, discwright#98: the row ran 10 pixels past the
    /// visible edge, under the scrollbar. The guard had counted the whole
    /// 920 of the window as the window's inside, when its frame takes 16 of
    /// them, measured on the test machine as a list 480 wide where the guard
    /// worked out 496.
    /// </para>
    /// </remarks>
    private const double TheNameGets = 224;

    /// <summary>
    /// How far a tree pushes a row in for each level it is down, in pixels.
    /// </summary>
    /// <remarks>
    /// Measured rather than remembered. Four rows nested one inside the next,
    /// laid out by WPF with the template it gives a tree row and nothing of
    /// ours, put their headers at 22, 41, 60 and 79: nineteen a level.
    /// </remarks>
    private const double EachLevelIndentsBy = 19;

    /// <summary>
    /// What the name keeps however deep the row is.
    /// </summary>
    /// <remarks>
    /// Thirteen folders down the sum above reaches nothing, and a width of
    /// less than nothing is not a width WPF will take. Past that depth the
    /// sizes stop lining up, which is the small loss, rather than the window
    /// falling over, which is not.
    /// </remarks>
    private const double TheLeastANameGets = 60;

    /// <summary>
    /// Whether it goes on the disc. Nothing, for a folder with some of its
    /// contents left out.
    /// </summary>
    public bool? IsOn
    {
        get
        {
            if (_inside.Count == 0)
            {
                return _on;
            }

            bool all = _inside.TrueForAll(each => each.IsOn == true);
            if (all)
            {
                return true;
            }

            return _inside.TrueForAll(each => each.IsOn == false) ? false : null;
        }

        set
        {
            // A box with no answer is what a mixed folder shows, never
            // something anybody sets; the window's box turns a click into an
            // answer through WhatAClickMakes.
            bool wanted = value ?? true;

            if (_inside.Count == 0)
            {
                if (_on == wanted)
                {
                    return;
                }

                _on = wanted;
            }
            else
            {
                foreach (AThingOnTheDisc each in _inside)
                {
                    each.SetQuietly(wanted);
                }
            }

            Changed();
            TellTheWayUp();
            TheGameItIsIn._tell?.Invoke();
        }
    }

    /// <summary>
    /// The game this row is in, which is itself when it is the game.
    /// </summary>
    /// <remarks>
    /// Remove takes a game off the disc, and the row somebody had selected
    /// when they pressed it may be a file three folders down. Removing that
    /// file instead would be a different thing wearing the same button.
    /// </remarks>
    public AThingOnTheDisc TheGameItIsIn => _above is null ? this : _above.TheGameItIsIn;

    /// <summary>Whether this row is a game rather than something in one.</summary>
    public bool IsAWholeGame => _above is null;

    /// <summary>Puts something under it.</summary>
    public AThingOnTheDisc Holding(AThingOnTheDisc thing)
    {
        thing._above = this;
        _inside.Add(thing);
        return this;
    }

    /// <summary>
    /// Every row under it with nothing under them, itself included when it is
    /// one, whether ticked or not.
    /// </summary>
    /// <remarks>
    /// The <c>yield break</c> below cannot be shown to matter by any test, and
    /// that is the honest answer rather than a missing one: what follows it is
    /// a loop over the rows inside, and there are none, so leaving it out
    /// yields exactly the same nothing. It stays because stopping where the
    /// answer is complete is what the method means.
    /// </remarks>
    public IEnumerable<AThingOnTheDisc> EveryThing()
    {
        if (_inside.Count == 0)
        {
            yield return this;
            yield break;
        }

        foreach (AThingOnTheDisc each in _inside)
        {
            foreach (AThingOnTheDisc deeper in each.EveryThing())
            {
                yield return deeper;
            }
        }
    }

    /// <summary>Everything under it that is ticked.</summary>
    public IEnumerable<AThingOnTheDisc> EverythingOn() => EveryThing().Where(each => each._on);

    /// <summary>
    /// Every row of the branch: itself, every folder and every file.
    /// </summary>
    /// <remarks>
    /// <see cref="EveryThing"/> walks down to the rows with nothing under
    /// them, which is right for everything that reads ticks. The rebuild
    /// wants the folders too, because a folder is where being open means
    /// anything.
    /// </remarks>
    public IEnumerable<AThingOnTheDisc> EveryRow()
    {
        yield return this;

        foreach (AThingOnTheDisc each in _inside)
        {
            foreach (AThingOnTheDisc deeper in each.EveryRow())
            {
                yield return deeper;
            }
        }
    }

    /// <summary>
    /// Sets the tick without telling the game, so a change to many rows is
    /// one announcement rather than one per row. The caller reads the ticks
    /// as the answer once, afterwards.
    /// </summary>
    internal void SetQuietly(bool on)
    {
        if (_inside.Count == 0)
        {
            if (_on != on)
            {
                _on = on;
                Changed();
            }

            return;
        }

        foreach (AThingOnTheDisc each in _inside)
        {
            each.SetQuietly(on);
        }

        Changed();
    }

    /// <summary>
    /// Ticks everything under this row but these, and says so on every row,
    /// the folders between included: a row that is drawn already shows only
    /// what it is told about. For Undo, which has the rows back as they were
    /// ticked.
    /// </summary>
    internal void TickAllBut(IReadOnlySet<AThingOnTheDisc> off)
    {
        if (_inside.Count == 0)
        {
            SetQuietly(!off.Contains(this));
            return;
        }

        foreach (AThingOnTheDisc each in _inside)
        {
            each.TickAllBut(off);
        }

        Changed();
    }

    private void TellTheWayUp()
    {
        for (AThingOnTheDisc? up = _above; up is not null; up = up._above)
        {
            up.Changed();
        }
    }

    private void Changed([CallerMemberName] string? _ = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsOn)));
}
