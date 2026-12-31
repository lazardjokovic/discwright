namespace DiscWright.Core;

/// <summary>
/// The colour of the menu's letters as the page a menu is arranged in has it.
/// Start again there brings the menu's own dark panel back, and dark letters
/// chosen for a pale one could not be read on it.
/// </summary>
/// <remarks>
/// Saved beside the design as <c>menuInk</c>, and empty for the letters' own.
/// Chosen there too since 31 December 2026, under the heading. Like the heading it is the window's and not
/// the design's, whose reader passes over it: see
/// <see cref="TheHeadingTypedOnThePage"/>.
/// </remarks>
public static class TheInkSaidOnThePage
{
    /// <summary>What the field is called in what the page saves.</summary>
    public const string FieldName = "menuInk";

    /// <summary>
    /// The colour as the page has it, empty for the letters' own, or nothing
    /// when it says neither.
    /// </summary>
    public static string? In(string? saved) =>
        TheHeadingTypedOnThePage.TheWords(saved, FieldName) is string said
            ? said.Length == 0 ? said : SolidColour.Tidied(said)
            : null;
}
