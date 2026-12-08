namespace DiscWright.Core;

/// <summary>
/// The sixteen colours somebody can keep in the row at the bottom of
/// Windows' colour dialog, as the text they are kept in between one run of
/// the program and the next, and back.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 8 December 2026: "Maybe it isn't possible to
/// change, but I noticed custom colours don't remain for the next startup
/// of DW." They were kept for as long as the program ran and no longer, so
/// a colour mixed for one disc had to be mixed again for the next.
/// </para>
/// <para>
/// One colour to a line, as six hex figures with a <c>#</c>, the way every
/// colour in this program is written, so the file can be read and can be
/// mended by hand. Always sixteen come back: a line that is not a colour,
/// and a line that is not there, is white, which is what Windows begins
/// them as. Nothing here throws at a file somebody spoiled.
/// </para>
/// </remarks>
public static class TheColoursSomebodyKept
{
    /// <summary>How many the dialog has room for.</summary>
    public const int HowMany = 16;

    /// <summary>What a place nobody has filled holds, as Windows counts a colour.</summary>
    public const int White = 0xFFFFFF;

    /// <summary>Sixteen places nobody has filled.</summary>
    public static IReadOnlyList<int> NoneYet { get; } = [.. Enumerable.Repeat(White, HowMany)];

    /// <summary>The colours as text, one to a line, sixteen lines whatever was given.</summary>
    public static string Written(IReadOnlyList<int>? colours) =>
        string.Join("\r\n", Sixteen(colours).Select(SolidColour.FromWindows)) + "\r\n";

    /// <summary>The colours a text holds, as Windows counts them: sixteen, whatever the text.</summary>
    public static IReadOnlyList<int> Read(string? text)
    {
        string[] lines = (text ?? string.Empty).Split('\n');
        int[] colours = new int[HowMany];

        for (int at = 0; at < HowMany; at++)
        {
            string? line = at < lines.Length ? lines[at] : null;

            colours[at] = SolidColour.Fits(line) ? SolidColour.ToWindows(line) : White;
        }

        return colours;
    }

    /// <summary>Whether two rows hold the same colours in the same places.</summary>
    public static bool AreTheSame(IReadOnlyList<int>? one, IReadOnlyList<int>? other) =>
        Sixteen(one).SequenceEqual(Sixteen(other));

    /// <summary>
    /// Exactly sixteen, each with only a colour in it: what is missing is
    /// white, what is past the sixteenth is dropped, and the top byte
    /// Windows does not use is cleared.
    /// </summary>
    public static IReadOnlyList<int> Sixteen(IReadOnlyList<int>? colours)
    {
        int[] sixteen = new int[HowMany];

        for (int at = 0; at < HowMany; at++)
        {
            sixteen[at] = colours is not null && at < colours.Count ? colours[at] & 0xFFFFFF : White;
        }

        return sixteen;
    }
}
