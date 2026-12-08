namespace DiscWright.Core;

/// <summary>
/// How loud the menu plays: its music, and its sounds for moving to a
/// button and pressing one, each chosen by itself.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 8 December 2026: "Volume control for music/menu
/// effects within settings, or an editor with a live test, would be useful
/// so external volume editing isn't necessary." Until then the music
/// played at 55 of Windows Media Player's 100 and the sounds at 80,
/// whatever the file, and a tune mastered loud could only be turned down
/// in another program before it was chosen.
/// </para>
/// <para>
/// Five steps rather than a number, as the text size and the column width
/// are, so nothing a project file says reaches the page as anything but a
/// figure this program chose. As it is, is the menu as it always was. The
/// live test is the preview, which plays the menu as the disc will.
/// </para>
/// </remarks>
public enum MenuLoudness
{
    AsItIs,

    Quietest,

    Quieter,

    Louder,

    Loudest,
}

/// <summary>One step of the loudness, in words and as the player counts it.</summary>
/// <param name="Which">The step.</param>
/// <param name="InWords">What the list in the dialog says.</param>
/// <param name="ForMusic">Out of 100, for what plays behind the menu. 55 is the menu as it always was.</param>
/// <param name="ForSounds">Out of 100, for the menu's own sounds. 80 is the menu as it always was.</param>
public sealed record AMenuLoudness(MenuLoudness Which, string InWords, int ForMusic, int ForSounds)
{
    public override string ToString() => InWords;
}

public static class MenuLoudnesses
{
    /// <summary>What the music played at before there was a choice.</summary>
    public const int TheMusicAsItWas = 55;

    /// <summary>What the sounds played at before there was a choice.</summary>
    public const int TheSoundsAsTheyWere = 80;

    /// <summary>
    /// In the order the list shows them, quietest first. The quietest can
    /// still be heard and the loudest is all the player has. The sounds
    /// stay above the music at every step, as they always were, so a press
    /// is heard over the tune when both are set alike.
    /// </summary>
    public static IReadOnlyList<AMenuLoudness> All { get; } =
    [
        new(MenuLoudness.Quietest, "Quietest", 15, 30),
        new(MenuLoudness.Quieter, "Quieter", 35, 55),
        new(MenuLoudness.AsItIs, "As it is", TheMusicAsItWas, TheSoundsAsTheyWere),
        new(MenuLoudness.Louder, "Louder", 75, 90),
        new(MenuLoudness.Loudest, "Loudest", 100, 100),
    ];

    public static AMenuLoudness For(MenuLoudness which) => All.First(each => each.Which == which);

    /// <summary>
    /// The step a word names, by the list's words or the step's own name,
    /// or nothing for any other word.
    /// </summary>
    public static MenuLoudness? Named(string? word)
    {
        string wanted = (word ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Trim();

        foreach (AMenuLoudness each in All)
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
