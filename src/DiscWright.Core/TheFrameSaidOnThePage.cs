namespace DiscWright.Core;

/// <summary>
/// Whether the menu's window has a frame, as the page a menu is arranged in
/// has it. Chosen there since 28 December 2026, where a border's shape and
/// round corners, which only a menu with no frame can have, are chosen.
/// </summary>
/// <remarks>
/// Saved beside the design as <c>menuFrame</c>. Like the heading it is the
/// window's and not the design's, whose reader passes over it: see
/// <see cref="TheHeadingTypedOnThePage"/>.
/// </remarks>
public static class TheFrameSaidOnThePage
{
    /// <summary>What the field is called in what the page saves.</summary>
    public const string FieldName = "menuFrame";

    /// <summary>True for no frame, false for a frame, or nothing when the page says neither.</summary>
    public static bool? IsLeftOutIn(string? saved) =>
        TheHeadingTypedOnThePage.TheWords(saved, FieldName) switch
        {
            "none" => true,
            "window" => false,
            _ => null,
        };
}
