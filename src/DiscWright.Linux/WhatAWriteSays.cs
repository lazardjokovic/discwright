using System.Globalization;
using System.Text.RegularExpressions;

using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>What xorriso says while it writes, in the words both systems use for it.</summary>
/// <remarks>
/// <para>
/// A drive on Windows says how long it thinks the rest takes. xorriso passes
/// nothing like that on, so it is reckoned here from how far the write came in
/// the time it has had. Not before the first part of it is done: a drive
/// spends its first seconds speeding up, and an hour said then would be wrong.
/// </para>
/// <para>
/// A drive that takes its time before the first of the data says it in the
/// same words as one that does after the last of it: "Thank you for being
/// patient". Which of the two it is, only what was written so far can tell. A
/// CD said it was finishing in its first second.
/// </para>
/// <para>
/// Closing the disc comes after the last of the data, can take minutes and has
/// no measure, so it is said as nothing left, which the window words as taking
/// a little longer.
/// </para>
/// </remarks>
public sealed partial class WhatAWriteSays(IProgress<BurnProgress>? say)
{
    private const double EnoughToGoBy = 0.02;

    private static readonly TimeSpan LongEnoughToGoBy = TimeSpan.FromSeconds(5);

    private double _written;

    /// <summary>How many times it said anything.</summary>
    public int Reports { get; private set; }

    /// <summary>Takes one line, and says whether it was about how the write is going.</summary>
    public bool Heard(string line, TimeSpan soFar)
    {
        Match written = SoMuchOfSoMuch().Match(line);

        if (written.Success)
        {
            double of = double.Parse(written.Groups[2].Value, CultureInfo.InvariantCulture);
            double far = of > 0 ? Math.Clamp(double.Parse(written.Groups[1].Value, CultureInfo.InvariantCulture) / of, 0, 1) : 0;

            _written = far;

            // The last of it is in the drive's own memory and not on the disc.
            int? left = far >= EnoughToGoBy && soFar >= LongEnoughToGoBy
                ? (int)Math.Ceiling(soFar.TotalSeconds * (1 - far) / far)
                : null;

            Report(new BurnProgress(WhatTheDriveIsDoing.InWords(4), far, left));
            return true;
        }

        if (Closing().IsMatch(line))
        {
            Report(_written > 0
                ? new BurnProgress(WhatTheDriveIsDoing.InWords(5), 1, 0)
                : new BurnProgress(WhatTheDriveIsDoing.InWords(2), null, null));
            return true;
        }

        if (Formatting().IsMatch(line))
        {
            Report(new BurnProgress(WhatTheDriveIsDoing.InWords(1), null, null));
            return true;
        }

        return line.Contains(": UPDATE :", StringComparison.Ordinal);
    }

    private void Report(BurnProgress step)
    {
        Reports++;
        say?.Report(step);
    }

    [GeneratedRegex(@": UPDATE :\s*([0-9]+) of\s+([0-9]+) MB written")]
    private static partial Regex SoMuchOfSoMuch();

    [GeneratedRegex(@": UPDATE : (Closing track|Thank you for being patient)")]
    private static partial Regex Closing();

    [GeneratedRegex(@": UPDATE : Formatting")]
    private static partial Regex Formatting();
}
