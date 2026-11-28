namespace DiscWright.Core;

/// <summary>
/// How large the menu's heading and buttons are written.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 23 November 2026: some fonts of his own came out
/// "quite small", and he asked to adjust the size "slightly", "up to the
/// limit of its confined space". So four steps and no free number: the
/// largest is as large as a button's height and the list's width allow, and
/// a word too long for it is squeezed as any long word is.
/// </remarks>
public enum MenuTextSize
{
    AsItIs,

    Smaller,

    Larger,

    Largest,
}

/// <summary>One step of the size, in words and in pixels.</summary>
/// <param name="Which">The step.</param>
/// <param name="InWords">What the list in the dialog says.</param>
/// <param name="ButtonPixels">A button's words. 11 is the menu as it always was.</param>
/// <param name="HeadingPixels">The heading's. 15 is the menu as it always was.</param>
public sealed record AMenuTextSize(MenuTextSize Which, string InWords, int ButtonPixels, int HeadingPixels)
{
    /// <summary>
    /// The height of a line of the heading: 20 as it always was, and room
    /// for the letters when they are larger, so a heading of two lines does
    /// not write over itself.
    /// </summary>
    public int HeadingLinePixels => Math.Max(20, HeadingPixels + 5);

    public override string ToString() => InWords;
}

public static class MenuTextSizes
{
    /// <summary>
    /// In the order the list shows them. The largest is 14 because a button
    /// is 38 high and its list 196 wide: at 14, bold and in capitals, a
    /// button still holds a word of a dozen letters before it is squeezed.
    /// </summary>
    public static IReadOnlyList<AMenuTextSize> All { get; } =
    [
        new(MenuTextSize.Smaller, "Smaller", 10, 13),
        new(MenuTextSize.AsItIs, "As it is", 11, 15),
        new(MenuTextSize.Larger, "Larger", 13, 17),
        new(MenuTextSize.Largest, "Largest", 14, 19),
    ];

    public static AMenuTextSize For(MenuTextSize which) => All.First(each => each.Which == which);

    /// <summary>
    /// How tall Tahoma's capitals are, as a share of its size: the face
    /// every step's pixels were chosen in.
    /// </summary>
    public const double TahomasCapHeight = 1489 / 2048.0;

    /// <summary>The most a face's own letters can move a step, either way.</summary>
    public const double AtTheMostSmaller = 0.8;

    /// <inheritdoc cref="AtTheMostSmaller"/>
    public const double AtTheMostLarger = 1.4;

    /// <summary>
    /// A step as it is written in the face it is written in: as many pixels
    /// as give that face capitals as tall as Tahoma's at the step.
    /// </summary>
    /// <remarks>
    /// <para>
    /// xniwo, discwright#98, 26 November 2026, with a picture: the same step
    /// came out at different heights in different fonts. A size in pixels is
    /// the height of a box the letters are drawn in, and every face fills its
    /// box differently: at the same size Courier New's bold capitals are
    /// four fifths of Tahoma's. So a step is the height of a capital, and
    /// the pixels follow from the face.
    /// </para>
    /// <para>
    /// For a font file of somebody's own, its own figure when the file gives
    /// one. One that gives none is written at the step as it is, which is
    /// what every disc did before this. However odd the figure, it moves a
    /// step by no more than <see cref="AtTheMostSmaller"/> and
    /// <see cref="AtTheMostLarger"/>, so the largest still fits a button.
    /// </para>
    /// </remarks>
    /// <param name="look">The step and the face from the list.</param>
    /// <param name="ownFontsCapHeight">
    /// The capitals of a font file the disc carries, or nothing: none, or
    /// one that does not say.
    /// </param>
    public static AMenuTextSize ForTheLetters(MenuLook look, double? ownFontsCapHeight = null)
    {
        AMenuTextSize step = For(look.TextSize);
        double capitals = ownFontsCapHeight ?? MenuFonts.For(look.Font).CapHeight;
        double by = capitals > 0
            ? Math.Clamp(TahomasCapHeight / capitals, AtTheMostSmaller, AtTheMostLarger)
            : 1;

        return step with { ButtonPixels = Scaled(step.ButtonPixels, by), HeadingPixels = Scaled(step.HeadingPixels, by) };
    }

    private static int Scaled(int pixels, double by) => (int)Math.Round(pixels * by, MidpointRounding.AwayFromZero);

    /// <summary>
    /// The step a word names, by the list's words or the step's own name,
    /// or nothing for any other word.
    /// </summary>
    public static MenuTextSize? Named(string? word)
    {
        string wanted = (word ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Trim();

        foreach (AMenuTextSize each in All)
        {
            if (string.Equals(each.InWords.Replace(" ", string.Empty, StringComparison.Ordinal), wanted, StringComparison.OrdinalIgnoreCase)
                || string.Equals(each.Which.ToString(), wanted, StringComparison.OrdinalIgnoreCase))
            {
                return each.Which;
            }
        }

        return null;
    }
}
