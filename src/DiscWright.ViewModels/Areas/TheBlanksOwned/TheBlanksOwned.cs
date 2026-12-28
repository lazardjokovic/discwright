using System.ComponentModel;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// How many blank discs of each size somebody has: one small box for each
/// size, and the line under the size chosen saying how many of it there are.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Somebody with a spindle of DVD5 and a
/// few DVD9 says so once, and from then on the size is chosen out of what
/// they have, they are told before building when a set needs more discs
/// than they have counted, and every disc burned takes one off.
/// discwright#98, the first thing asked for in it.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The counts, one per size, the boxes they
/// are typed into, and the line about the size chosen. The counts are kept
/// with the program, through the keeper it is handed, and never in a
/// project.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The counts the program kept last time,
/// once, as it is made. Then, each time the line is read, the size chosen
/// and how many discs what is on the window would take, both asked of the
/// screen.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never chooses the size. The
/// screen does that, reading the counts from here, because the choice also
/// weighs what is on the window and what is in the drives. It never looks
/// at a drive and never burns: the screen says when a blank was used. After
/// a box is typed in it says one thing back, that a count changed, so the
/// size can be chosen again out of the new counts. It never reaches into
/// another area.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 9 December 2026, the first slice of
/// drives, blanks, burning and erasing, moved as it was with nothing it
/// does changed.
/// </para>
/// </remarks>
public sealed class TheBlanksOwned : INotifyPropertyChanged
{
    private readonly IKeepTheBlanks? _keeper;
    private readonly Func<Medium> _theSize;
    private readonly Func<int> _discsItWillTake;
    private readonly Action _aCountChanged;
    private BlanksOwned _blanks;

    /// <summary>The blanks somebody owns, as the program kept them last time.</summary>
    /// <param name="keeper">Where the counts are kept between runs, or nothing in a test that keeps none.</param>
    /// <param name="theSize">The size chosen on the window.</param>
    /// <param name="discsItWillTake">How many discs what is on the window would take, or none without a plan.</param>
    /// <param name="aCountChanged">After a box was typed in: the size may be one chosen out of them.</param>
    internal TheBlanksOwned(IKeepTheBlanks? keeper, Func<Medium> theSize, Func<int> discsItWillTake, Action aCountChanged)
    {
        _keeper = keeper;
        _theSize = theSize;
        _discsItWillTake = discsItWillTake;
        _aCountChanged = aCountChanged;
        _blanks = BlanksOwned.FromText(keeper?.Recalled());
        TheBlanks =
        [
            .. Media.All.Select(medium => new ABlankCount(medium, _blanks.Of(medium), ThereAreNow))
        ];
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The counts as they stand, for the screen to choose a size out of.</summary>
    internal BlanksOwned Owned => _blanks;

    /// <summary>
    /// How many blank discs of each size somebody has, one small box for
    /// each. discwright#98, the first thing asked for in it.
    /// </summary>
    /// <remarks>
    /// With any of them filled in, "Choose the smallest that fits" chooses
    /// out of these and no others, the one that wastes least, and a disc
    /// burned takes one off. Kept with the program and never in a project.
    /// </remarks>
    public IReadOnlyList<ABlankCount> TheBlanks { get; }

    /// <summary>
    /// How many blanks of the size chosen there are, in words, or nothing
    /// while no blanks have been counted at all.
    /// </summary>
    public string WhatThereIsOfThatSize
    {
        get
        {
            if (!_blanks.IsAnything)
            {
                return string.Empty;
            }

            // Two sizes, chosen out of the blanks, so there are enough.
            if (_theSize() is AMixOfSizes two)
            {
                return $"You have {_blanks.Of(two.Large)} blank {two.Large.Key} and {_blanks.Of(two.Small)} blank {two.Small.Key}.";
            }

            int have = _blanks.Of(_theSize());

            // More discs than there are blanks for. discwright#98, 3
            // October: "a yes or no to continue if you were running out of
            // inventory discs to use to complete a backup". Said here,
            // before anything is pressed, where the count already is.
            if (have > 0 && _discsItWillTake() > have)
            {
                return $"This takes {_discsItWillTake()} {_theSize().Key} and you have {have} counted.";
            }

            return have switch
            {
                0 => $"You have no blank {_theSize().Key} counted.",
                _ => $"You have {have} blank {_theSize().Key}.",
            };
        }
    }

    /// <summary>A box was typed in: there are now so many of one size.</summary>
    private void ThereAreNow(Medium medium, int count)
    {
        _blanks = _blanks.With(medium, count);
        _keeper?.Keep(_blanks.AsText());
        Tell(nameof(WhatThereIsOfThatSize));

        // The size may be one chosen out of them.
        _aCountChanged();
    }

    /// <summary>
    /// A disc was written to, so there is one blank fewer of its size.
    /// Written, whether or not it read back well: a disc that
    /// failed its check is not a blank any more either.
    /// </summary>
    /// <remarks>
    /// The size of the disc that was in the drive, when the drive says how
    /// much it holds, and otherwise the size chosen. A set of two sizes has
    /// no other way to tell, and a DVD9 burned with what fits a DVD5 took a
    /// DVD5 off the count.
    /// </remarks>
    /// <param name="onto">The drive as it was, with the blank in it.</param>
    internal void ABlankWasUsed(Recorder onto)
    {
        Medium used = TheDiscsThatAreIn.TheSizeOf(onto) ?? _theSize().ForDisc(1);

        if (_blanks.Of(used) == 0)
        {
            return;
        }

        _blanks = _blanks.Spending(used);
        _keeper?.Keep(_blanks.AsText());

        foreach (ABlankCount box in TheBlanks)
        {
            box.Show(_blanks.Of(box.Medium));
        }

        Tell(nameof(WhatThereIsOfThatSize));
    }

    /// <summary>Says the line about the size chosen again, after the size or the plan moved.</summary>
    internal void TellWhatThereIs() => Tell(nameof(WhatThereIsOfThatSize));

    private void Tell(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
