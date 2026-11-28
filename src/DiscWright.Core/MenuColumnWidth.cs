namespace DiscWright.Core;

/// <summary>
/// How wide the menu's column is: the panel its heading and buttons stand
/// in, on every screen of the menu.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 26 November 2026: "Being able to choose column
/// width on the disc menu (eg with a numerical value) would be useful to
/// suit the change in font size. The change in column width could affect
/// the whole menu to be consistent."
/// </para>
/// <para>
/// Four steps rather than a number, as the text size is, so nothing a
/// project file says can reach the page's style as anything but a width
/// this program chose. Every screen draws in the one panel, so the main
/// menu, a game's own screen and every page of a copy are the same width.
/// </para>
/// </remarks>
public enum MenuColumnWidth
{
    AsItIs,

    Narrower,

    Wider,

    Widest,
}

/// <summary>One step of the width, in words and in pixels.</summary>
/// <param name="Which">The step.</param>
/// <param name="InWords">What the list in the dialog says.</param>
/// <param name="Pixels">
/// The panel's width on the 760 wide stage, its padding of 22 each side
/// included. 240 is the menu as it always was.
/// </param>
public sealed record AMenuColumnWidth(MenuColumnWidth Which, string InWords, int Pixels)
{
    /// <summary>The panel's padding on each side, which a button does not reach into.</summary>
    public const int Padding = 22;

    /// <summary>How wide a button is: the panel less its padding. 196 as it always was.</summary>
    public int ButtonPixels => Pixels - (2 * Padding);

    public override string ToString() => InWords;
}

public static class MenuColumnWidths
{
    /// <summary>
    /// In the order the list shows them. The narrowest still holds a dozen
    /// capitals at the menu's own size before a word is drawn closer, and
    /// the widest leaves more than half the stage to the picture, and room
    /// beside it for a row of five small buttons on either side.
    /// </summary>
    public static IReadOnlyList<AMenuColumnWidth> All { get; } =
    [
        new(MenuColumnWidth.Narrower, "Narrower", 210),
        new(MenuColumnWidth.AsItIs, "As it is", 240),
        new(MenuColumnWidth.Wider, "Wider", 280),
        new(MenuColumnWidth.Widest, "Widest", 320),
    ];

    public static AMenuColumnWidth For(MenuColumnWidth which) => All.First(each => each.Which == which);

    /// <summary>
    /// The step a word names, by the list's words or the step's own name,
    /// or nothing for any other word.
    /// </summary>
    public static MenuColumnWidth? Named(string? word)
    {
        string wanted = (word ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Trim();

        foreach (AMenuColumnWidth each in All)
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
