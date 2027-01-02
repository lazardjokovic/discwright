using System.Globalization;
using System.Text.RegularExpressions;

namespace DiscWright.Linux;

/// <summary>
/// Reading what xorriso prints. Text in, an answer out, and no program near it.
/// </summary>
/// <remarks>
/// Everything DiscWright knows about a run of xorriso is in the lines it
/// printed, so reading them is kept apart from running it. A line xorriso
/// turns out to print differently on somebody's machine becomes one more case
/// in a test here, not an afternoon with a debugger and a disc.
/// </remarks>
public static partial class WhatXorrisoSaid
{
    /// <summary>
    /// How far along a line says the writing is, from nought to one, or null
    /// when the line is not about that.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The line is <c>xorriso : UPDATE :  35.19% done</c>, with an estimate of
    /// the time left after it on a long write. Measured with xorriso 1.5.6.
    /// </para>
    /// <para>
    /// A small disc never prints one: it says how many files it added and then
    /// that it finished. So no percentage is not a failure, and the maker says
    /// "done" itself when xorriso ends well.
    /// </para>
    /// <para>
    /// Read in the invariant culture, because xorriso prints a full stop
    /// whatever the machine's language, and a Serbian machine would read 35.19
    /// as three thousand five hundred and nineteen.
    /// </para>
    /// </remarks>
    public static double? HowFar(string line)
    {
        Match found = Percentage().Match(line);

        if (!found.Success
            || !double.TryParse(found.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double percent))
        {
            return null;
        }

        return Math.Clamp(percent / 100, 0, 1);
    }

    /// <summary>Whether what it said comes to a drive that is full.</summary>
    /// <remarks>
    /// Asked before it writes, it says "exceeds free space". A drive that
    /// something else fills meanwhile is the system's own sentence.
    /// </remarks>
    public static bool IsAboutRoom(string said) =>
        said.Contains("exceeds free space", StringComparison.Ordinal)
        || said.Contains("No space left on device", StringComparison.Ordinal);

    /// <summary>Why it failed, out of everything it said.</summary>
    /// <remarks>
    /// Its own marks say which lines those are. The rest is a greeting, a
    /// table of the file it writes to and a note about its own exit. Where no
    /// line is marked, the last few are all there is to go by.
    /// </remarks>
    public static string WhatWentWrong(IReadOnlyList<string> lines)
    {
        string[] marked = [.. lines.Where(line => Trouble().IsMatch(line))];

        return string.Join(Environment.NewLine, marked.Length > 0 ? marked.Take(Shown) : lines.TakeLast(Shown));
    }

    private const int Shown = 5;

    [GeneratedRegex(@": (SORRY|MISHAP|FAILURE|FATAL) :")]
    private static partial Regex Trouble();

    [GeneratedRegex(@"UPDATE\s*:\s*([0-9]+(?:\.[0-9]+)?)% done")]
    private static partial Regex Percentage();
}
