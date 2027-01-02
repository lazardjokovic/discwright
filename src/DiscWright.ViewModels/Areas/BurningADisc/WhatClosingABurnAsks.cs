namespace DiscWright.ViewModels.Areas;

/// <summary>How far a burn is, as far as closing the window cares.</summary>
internal enum HowFarABurnIs
{
    /// <summary>A drive is being found, or the next blank is waited for.</summary>
    NotWriting,

    /// <summary>The disc in the way is being erased first.</summary>
    Erasing,

    /// <summary>The disc is being written.</summary>
    Writing,

    /// <summary>The disc is written and is being read back.</summary>
    Checking,
}

/// <summary>
/// What closing the window asks while a disc is burned, which is another
/// question at each moment because closing does something else to the disc.
/// </summary>
/// <remarks>
/// A drive that writes or erases cannot be stopped without ruining the disc,
/// so those two offer to wait and never to stop.
/// </remarks>
internal static class WhatClosingABurnAsks
{
    /// <summary>The question for this moment.</summary>
    /// <param name="howFar">How far the burn is.</param>
    /// <param name="at">Which disc of a set it is at, or nothing for a disc on its own.</param>
    /// <param name="done">How many discs of the set are written and checked.</param>
    internal static AQuestion At(HowFarABurnIs howFar, WhichDisc.OfASet? at, int done) => howFar switch
    {
        HowFarABurnIs.Erasing => ToWait(
            "Close when the disc is blank?",
            "The disc is being erased first, and that cannot be stopped part way. It usually takes under a minute. "
                + "DiscWright closes by itself once it is blank, and nothing is burned."),

        HowFarABurnIs.Writing => ToWait(
            "Close when the disc is done?",
            $"{TheDisc(at)} is being written, and that cannot be stopped part way. Cutting it short would ruin the "
                + "disc, and only a rewritable one can be erased and used again. DiscWright closes by itself once "
                + (at is null ? "the" : "this") + " disc is written and checked. "
                + (at is not null && at.Number < at.OfThem
                    ? $"Another time it can carry on from disc {at.Number + 1}. "
                    : string.Empty)
                + "If something is wrong with it, the window stays open and says so."),

        HowFarABurnIs.Checking => ToStop(
            "Stop the check and close?",
            $"{TheDisc(at)} is written, and DiscWright is reading it back to be sure of it. Closing stops that. It "
                + "does the disc no harm, but "
                + (at is null
                    ? "nobody will know whether every file on it is right."
                    : $"it does not count as done, so burning the set another time starts at disc {at.Number} again."),
            "Keep checking"),

        _ => ToStop(
            "Stop the burn and close?",
            at is null || done == 0
                ? "Nothing has been written to a disc yet."
                : (done == 1 ? "Disc 1 is" : $"Discs 1 to {done} are")
                    + $" written and checked, and nothing has been written to disc {at.Number} yet. "
                    + $"Another time DiscWright can carry on from disc {at.Number}.",
            "Keep burning"),
    };

    private static string TheDisc(WhichDisc.OfASet? at) =>
        at is null ? "The disc" : $"Disc {at.Number} of {at.OfThem}";

    private static AQuestion ToWait(string headline, string because) =>
        new(headline, because, "Stay open", "Close when it is done") { IfClosed = AnAnswer.TheLikelyOne };

    private static AQuestion ToStop(string headline, string because, string stay) =>
        new(headline, because, stay, "Stop and close")
        {
            IfClosed = AnAnswer.TheLikelyOne,
            ThrowsSomethingAway = AnAnswer.TheOtherWay,
        };
}
