namespace DiscWright.Core;

/// <summary>
/// Writing a disc again, slower, when the drive refused the speed.
/// </summary>
/// <remarks>
/// <para>
/// A drive can offer a speed for the disc in it and then refuse that same speed
/// when the writing starts. Somebody lost discs to that, on a drive that wrote
/// the same kind perfectly well by hand at 2.4x. The drive's own list is not a
/// promise, so a refusal is answered with the next slower speed.
/// </para>
/// <para>
/// <strong>Only while the drive says the disc is still blank.</strong> A disc
/// that has been written to once cannot be started again, and pretending
/// otherwise would waste more of somebody's time on a disc that is gone.
/// </para>
/// </remarks>
public static class OneSpeedAfterAnother
{
    /// <summary>One go at writing the disc.</summary>
    /// <param name="Ended">What came of it.</param>
    /// <param name="TheSpeedWasRefused">Whether the drive gave the speed as its reason.</param>
    public sealed record Attempt(Outcome<BurnedDisc> Ended, bool TheSpeedWasRefused = false);

    /// <summary>
    /// Writes at the speed chosen, and at each slower one while the drive
    /// refuses the speed and the disc is still blank.
    /// </summary>
    /// <param name="onto">The drive, with the speeds it offered.</param>
    /// <param name="write">One go, at a speed or at the drive's own choice.</param>
    /// <param name="stillBlank">Asks the drive about the disc again.</param>
    /// <param name="log">Where each speed is written down.</param>
    public static Outcome<BurnedDisc> Burn(
        Recorder onto,
        Func<int?, Attempt> write,
        Func<bool> stillBlank,
        IKeepALog log)
    {
        IReadOnlyList<int> toTry = WriteSpeeds.ToTry(onto.Speeds, onto.MediaType);

        log.Write($"The {onto.Holding} in {onto.Drive} is offered at {InWords(onto.Speeds)}.");

        if (toTry.Count == 0)
        {
            return write(null).Ended;
        }

        for (int at = 0; ; at++)
        {
            log.Write($"Writing it at {InWords([toTry[at]])}.");

            Attempt attempt = write(toTry[at]);

            if (!attempt.TheSpeedWasRefused)
            {
                return attempt.Ended;
            }

            bool blank = stillBlank();

            log.Write($"The drive refused that speed. The disc is {(blank ? "still blank" : "no longer blank")}.");

            if (!blank)
            {
                return attempt.Ended;
            }

            if (at == toTry.Count - 1)
            {
                return Refusals.TheDriveRefusedEverySpeed(onto.Drive);
            }
        }

        string InWords(IReadOnlyList<int> speeds) => speeds.Count == 0
            ? "no speed it would name"
            : string.Join(", ", speeds.Select(each => WriteSpeeds.InWords(each, onto.MediaType)));
    }
}
