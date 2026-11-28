using System.Globalization;

namespace DiscWright.Core;

/// <summary>
/// The shape of the menu's small buttons: the ones in the corner, and the
/// cross and the dash of a menu with no frame.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 26 November 2026: "I may not notice as much with
/// alignment if a user could customise - and x or any other small button,
/// with optional rounded corners or custom transparency." Steps, as the
/// text size is, so nothing a project file says reaches the page's style
/// as anything but a shape this program wrote.
/// </remarks>
public enum MenuButtonShape
{
    /// <summary>As every small button has been.</summary>
    Square,

    Rounded,

    /// <summary>A circle on the corner buttons, which are square boxes.</summary>
    Round,
}

/// <summary>How much of the picture shows through behind the small buttons.</summary>
/// <remarks>
/// Nearly solid as it comes, for the reason the page's style gives: on a pale
/// picture, pale ink on a box that let the picture through was a faint square
/// with nothing in it (discwright#98, 15 November). The lighter steps are for
/// a picture dark enough to take them.
/// </remarks>
public enum MenuButtonBacking
{
    AsItIs,

    Lighter,

    SeeThrough,

    /// <summary>No box behind the symbol at all: only its edge.</summary>
    None,
}

/// <summary>One shape, in words and as the page's style has it.</summary>
/// <param name="Which">The step.</param>
/// <param name="InWords">What the list in the dialog says.</param>
/// <param name="CornerRadius">
/// How round a corner button's corners are, in the page's own words. The
/// cross and the dash are a little smaller and get their own: see
/// <see cref="WindowButtonRadius"/>.
/// </param>
/// <param name="WindowButtonRadius">The same for the cross and the dash.</param>
public sealed record AMenuButtonShape(MenuButtonShape Which, string InWords, string CornerRadius, string WindowButtonRadius)
{
    public override string ToString() => InWords;
}

/// <summary>One backing, in words and as how much of the box is drawn.</summary>
/// <param name="Which">The step.</param>
/// <param name="InWords">What the list in the dialog says.</param>
/// <param name="Opacity">
/// How much of the box is drawn over the picture, from 0 for none to 1 for
/// all of it. 0.85 is the menu as it always was.
/// </param>
public sealed record AMenuButtonBacking(MenuButtonBacking Which, string InWords, double Opacity)
{
    /// <summary>
    /// The box's background as the page's style writes it: the solid colour
    /// first, for an engine that knows no rgba, then the colour letting the
    /// picture through. With no box, neither.
    /// </summary>
    public string AsTheStyleHasIt => Opacity <= 0
        ? "background: transparent;"
        : "background: #060E11; background: rgba(6, 14, 17, "
            + Opacity.ToString("0.##", CultureInfo.InvariantCulture) + ");";

    public override string ToString() => InWords;
}

public static class MenuButtonShapes
{
    /// <summary>
    /// In the order the list shows them. A corner button is 30 across with
    /// its edge and the cross 24, so the same 6 and 5 look as round on
    /// both, and half of each is a circle.
    /// </summary>
    public static IReadOnlyList<AMenuButtonShape> All { get; } =
    [
        new(MenuButtonShape.Square, "Square", "0", "0"),
        new(MenuButtonShape.Rounded, "Rounded", "6px", "5px"),
        new(MenuButtonShape.Round, "Round", "50%", "50%"),
    ];

    public static AMenuButtonShape For(MenuButtonShape which) => All.First(each => each.Which == which);

    /// <summary>The step a word names, by the list's words or its own name, or nothing.</summary>
    public static MenuButtonShape? Named(string? word) =>
        All.FirstOrDefault(each => Names(each.InWords, each.Which.ToString(), word))?.Which;

    internal static bool Names(string inWords, string own, string? word)
    {
        string wanted = (word ?? string.Empty).Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal).Trim();

        return wanted.Length > 0
            && (string.Equals(inWords.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal), wanted, StringComparison.OrdinalIgnoreCase)
                || string.Equals(own, wanted, StringComparison.OrdinalIgnoreCase));
    }
}

public static class MenuButtonBackings
{
    /// <summary>In the order the list shows them, most of the box first.</summary>
    public static IReadOnlyList<AMenuButtonBacking> All { get; } =
    [
        new(MenuButtonBacking.AsItIs, "As it is", 0.85),
        new(MenuButtonBacking.Lighter, "Lighter", 0.55),
        new(MenuButtonBacking.SeeThrough, "See-through", 0.25),
        new(MenuButtonBacking.None, "None", 0),
    ];

    public static AMenuButtonBacking For(MenuButtonBacking which) => All.First(each => each.Which == which);

    /// <summary>The step a word names, by the list's words or its own name, or nothing.</summary>
    public static MenuButtonBacking? Named(string? word) =>
        All.FirstOrDefault(each => MenuButtonShapes.Names(each.InWords, each.Which.ToString(), word))?.Which;
}
