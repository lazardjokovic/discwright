namespace DiscWright.Core;

/// <summary>
/// A set on discs of two sizes: so many of a large one, and then a smaller
/// one for all the rest.
/// </summary>
/// <remarks>
/// <para>
/// A game of 9 GB is one DVD9 with a little left over, and on DVD9s that
/// little takes a second one and wastes nearly all of it. Somebody with CDs
/// on the shelf puts it on one of those. Agreed with the owner on 27
/// December 2026, for discwright#98's "so that a match relating to what you
/// have is given which wastes less space".
/// </para>
/// <para>
/// It is a <see cref="Medium"/>, so everything that is handed the size goes
/// on being handed one thing. Its key and what it holds are the large one's:
/// a project saved with it says the large size, which every version reads.
/// </para>
/// <para>
/// Two sizes and never more, the large ones first. Three would waste a
/// little less and be a set nobody can keep in their head while they burn it.
/// </para>
/// </remarks>
public sealed record AMixOfSizes : Medium
{
    /// <param name="large">The size of the first discs.</param>
    /// <param name="howMany">How many of those.</param>
    /// <param name="small">The size of every disc after them.</param>
    public AMixOfSizes(Medium large, int howMany, Medium small)
        : base(large.Key, $"{large.Name}, then {small.Name}", large.Capacity)
    {
        Large = large;
        HowMany = howMany;
        Small = small;
    }

    /// <summary>The size of the first discs.</summary>
    public Medium Large { get; }

    /// <summary>How many of the large size.</summary>
    public int HowMany { get; }

    /// <summary>The size of every disc after them.</summary>
    public Medium Small { get; }

    /// <inheritdoc />
    public override Medium ForDisc(int number) => number <= HowMany ? Large : Small;

    /// <inheritdoc />
    public override string AsAPlan => FormattableString.Invariant($"{HowMany} {Large.Key}+{Small.Key}");

    /// <inheritdoc />
    public override bool Takes(Medium size) => size == Large || size == Small;
}
