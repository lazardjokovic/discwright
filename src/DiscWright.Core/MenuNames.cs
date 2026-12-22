namespace DiscWright.Core;

/// <summary>The letters every game's name is written in on the menu.</summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "For a long list there could be an
/// auto lower case / higher case / mixed case (first word a capital) option."
/// The list in the window is never changed by it, and neither is a folder's
/// name: only how the menu writes a name.
/// </remarks>
public enum MenuNames
{
    /// <summary>Each as the list in the window has it.</summary>
    AsListed,

    Capitals,

    SmallLetters,

    /// <summary>The words of a name begun with a capital: menu.js, inFirstCapitals.</summary>
    FirstCapitals,
}

/// <summary>One way of writing the names, in words and as the page is told it.</summary>
/// <param name="Which">The choice.</param>
/// <param name="InWords">What the list in the dialog says.</param>
/// <param name="ForThePage">The word menu.js knows it by.</param>
public sealed record AMenuNames(MenuNames Which, string InWords, string ForThePage)
{
    public override string ToString() => InWords;
}

public static class MenuNamesChoices
{
    /// <summary>In the order the list shows them, the menu as it comes first.</summary>
    public static IReadOnlyList<AMenuNames> All { get; } =
    [
        new(MenuNames.AsListed, "As on the list", "listed"),
        new(MenuNames.Capitals, "All capitals", "capitals"),
        new(MenuNames.SmallLetters, "All small letters", "small"),
        new(MenuNames.FirstCapitals, "First letters capital", "first"),
    ];

    public static AMenuNames For(MenuNames which) => All.First(each => each.Which == which);

    /// <summary>The choice a word names, by the list's words or its own name, or nothing.</summary>
    public static MenuNames? Named(string? word) =>
        All.FirstOrDefault(each => MenuButtonShapes.Names(each.InWords, each.Which.ToString(), word))?.Which;
}
