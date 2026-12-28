using DiscWright.Core;

namespace DiscWright.Staging;

/// <summary>
/// The size of disc that suits what is going on it, for somebody who would
/// rather not pick one, discwright#98, 12 November: "'What size of disc' in
/// DW2 is missing an 'Automatically Choose' option, so it can suggest what
/// disc it thinks would be a best fit".
/// </summary>
/// <remarks>
/// Planned for real on each size rather than added up, because what a size
/// holds is the whole plan: the menu and the artwork take room, and the
/// extras may be what does not fit.
/// </remarks>
/// <summary>A size chosen out of the blanks somebody has.</summary>
/// <param name="Medium">The size.</param>
/// <param name="Discs">How many of it the disc or the set takes.</param>
/// <param name="Owned">How many of it they have. Of the large one, when it is two sizes.</param>
/// <param name="OfTheSmall">How many of the discs are the small size, when it is two.</param>
/// <param name="OwnedOfTheSmall">And how many of those they have.</param>
public sealed record AChoiceFromTheBlanks(Medium Medium, int Discs, int Owned, int OfTheSmall = 0, int OwnedOfTheSmall = 0)
{
    /// <summary>Why this one, for the line under the size.</summary>
    public string InWords =>
        $"{Discs - OfTheSmall} of your {Owned} {Medium.Key}"
        + (Medium is AMixOfSizes two ? $", then {OfTheSmall} of your {OwnedOfTheSmall} {two.Small.Key}" : string.Empty)
        + ", which wastes the least of the blanks you have.";

    /// <summary>What the discs hold between them. What is not used of it is the waste.</summary>
    internal long Room =>
        ((Discs - OfTheSmall) * Medium.Capacity) + (Medium is AMixOfSizes two ? OfTheSmall * two.Small.Capacity : 0);
}

public static class ChoosingASize
{
    /// <summary>
    /// The smallest size that holds all of it on a single disc, or nothing
    /// when no size does.
    /// </summary>
    public static Medium? TheSmallestThatHoldsItOnOneDisc(DiscProject project, Func<string, long> sizeOf) =>
        Media.All.FirstOrDefault(size =>
            WhatWouldBeMade.For(project, size, sizeOf) is Outcome<PlannedBuild>.Ok(PlannedBuild planned)
            && planned.Discs == 1);

    /// <summary>
    /// The size to aim at: the smallest that holds it on one disc, and when
    /// none does the largest there is, which takes the fewest.
    /// </summary>
    /// <summary>
    /// The size that wastes least out of the blanks somebody has, or nothing
    /// when none of what they have holds it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// discwright#98: "If a game is 800MB, for the app to suggest 2 x CD if
    /// you have them available instead of 1 x DVD." Each size they own any
    /// of is planned, as a build would plan it, and the ones that need more
    /// discs than they have are out. Of the rest, the one whose discs come
    /// to the least room wins, because the room not used is the waste, and
    /// between two that come to the same, the one with fewer discs to swap.
    /// </para>
    /// <para>
    /// Planned and never added up, for the reason the smallest is: a file
    /// too big for a size, or one that has to be cut, is the plan's to say.
    /// </para>
    /// </remarks>
    public static AChoiceFromTheBlanks? FromTheBlanksOwned(
        DiscProject project, Func<string, long> sizeOf, BlanksOwned blanks)
    {
        // Only to save planning a size there are none of. The count
        // below would turn it away just the same.
        (AChoiceFromTheBlanks Choice, long Bytes)[] ofOneSize =
        [
            .. Media.All
                .Where(size => blanks.Of(size) > 0)
                .Select(size => WhatWouldBeMade.For(project, size, sizeOf) is Outcome<PlannedBuild>.Ok(PlannedBuild planned)
                    ? (new AChoiceFromTheBlanks(size, planned.Discs, blanks.Of(size)),
                        planned.Outputs.Sum(output => output.Layout.Discs.Sum(disc => disc.Bytes)))
                    : ((AChoiceFromTheBlanks, long)?)null)
                .OfType<(AChoiceFromTheBlanks, long)>()
        ];

        AChoiceFromTheBlanks? best = ofOneSize
            .Select(each => each.Choice)
            .Where(each => each.Discs <= each.Owned)
            .MinBy(HowGood);

        // Then the pairs, the most promising first, and none planned that
        // could not be better than what there is: a plan of a folder with
        // 40,000 files takes a fifth of a second, there are fifteen pairs,
        // and this runs again on every tick and every game added.
        foreach (AChoiceFromTheBlanks atBest in ofOneSize
            .SelectMany(large => OfTwoSizesAtBest(project, blanks, large.Choice, large.Bytes))
            .OrderBy(HowGood))
        {
            if (best is not null && HowGood(atBest).CompareTo(HowGood(best)) >= 0)
            {
                break;
            }

            if (WhatWouldBeMade.For(project, atBest.Medium, sizeOf) is not Outcome<PlannedBuild>.Ok(PlannedBuild planned))
            {
                continue;
            }

            Medium small = ((AMixOfSizes)atBest.Medium).Small;
            int ofTheSmall = planned.Outputs.Sum(output => output.Layout.Discs.Count(disc => disc.Size == small));
            AChoiceFromTheBlanks really = atBest with { Discs = planned.Discs, OfTheSmall = ofTheSmall };

            if (ofTheSmall <= really.OwnedOfTheSmall && (best is null || HowGood(really).CompareTo(HowGood(best)) < 0))
            {
                best = really;
            }
        }

        return best;
    }

    /// <summary>
    /// What one choice is better than another by, the least being the best:
    /// not a great many discs, then the least room, then the fewest discs.
    /// </summary>
    /// <remarks>
    /// Thirteen CDs waste less than a DVD9 and two CDs, and nobody burns
    /// thirteen when three will do.
    /// </remarks>
    private static (bool Many, long Room, int Discs) HowGood(AChoiceFromTheBlanks choice) =>
        (choice.Discs > ManyDiscs, choice.Room, choice.Discs);

    /// <summary>
    /// The same set with its last large disc on smaller ones, for every
    /// smaller size: see <see cref="AMixOfSizes"/>. With too few large ones
    /// for the whole set, all of those and then small. Each with as few small
    /// ones as its bytes could ever go on, which a plan can only add to.
    /// </summary>
    /// <remarks>
    /// Only the last of them, because every large disc before it is full and
    /// a full disc wastes nothing.
    /// </remarks>
    private static IEnumerable<AChoiceFromTheBlanks> OfTwoSizesAtBest(
        DiscProject project, BlanksOwned blanks, AChoiceFromTheBlanks large, long bytes)
    {
        // Games with a disc each are not a set, and one disc has no last
        // one to put on something smaller.
        if (large.Discs < 2 || (project.Options.ADiscForEachGame && project.Games.Count > 1))
        {
            yield break;
        }

        int howMany = Math.Min(large.Discs - 1, large.Owned);
        long left = Math.Max(1, bytes - (howMany * large.Medium.Capacity));

        foreach (Medium small in Media.All.Where(size => size.Capacity < large.Medium.Capacity))
        {
            long atLeast = (left + small.Capacity - 1) / small.Capacity;

            if (atLeast <= blanks.Of(small))
            {
                yield return new AChoiceFromTheBlanks(
                    new AMixOfSizes(large.Medium, howMany, small), howMany + (int)atLeast, large.Owned, (int)atLeast, blanks.Of(small));
            }
        }
    }

    /// <summary>The most discs nobody is asked about. Ten is a long evening of swapping already.</summary>
    public const int ManyDiscs = 10;

    /// <summary>
    /// What to say when a size takes a great many discs, or nothing: it does
    /// not, or no larger size takes fewer. The smallest larger size that
    /// brings it down to a few is named, and when none does the one that
    /// takes the fewest.
    /// </summary>
    /// <remarks>
    /// A game of 60 GB on CDs is 88 discs, and the window said so in the same
    /// small words it says two in.
    /// </remarks>
    public static Refusal? AGreatManyDiscs(DiscProject project, Medium medium, int discs, Func<string, long> sizeOf)
    {
        if (discs <= ManyDiscs)
        {
            return null;
        }

        (Medium Size, int Discs)? fewest = null;

        foreach (Medium size in Media.All.Where(each => each.Capacity > medium.Capacity))
        {
            if (WhatWouldBeMade.For(project, size, sizeOf) is not Outcome<PlannedBuild>.Ok(PlannedBuild planned)
                || planned.Discs >= (fewest?.Discs ?? discs))
            {
                continue;
            }

            fewest = (size, planned.Discs);

            if (planned.Discs <= ManyDiscs)
            {
                break;
            }
        }

        return fewest is { } it ? Refusals.ThatIsAGreatManyDiscs(discs, medium, it.Size, it.Discs) : null;
    }

    public static Medium For(DiscProject project, Func<string, long> sizeOf) =>
        TheSmallestThatHoldsItOnOneDisc(project, sizeOf) ?? Media.All[^1];
}
