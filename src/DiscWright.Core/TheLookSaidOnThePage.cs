using System.Text.Json;

namespace DiscWright.Core;

/// <summary>
/// The rest of the menu's look as the page a menu is arranged in has it: how
/// big the letters are, how the games' names are written, whether the main
/// menu has a heading, and the small buttons' shape and corner.
/// </summary>
/// <remarks>
/// Saved beside the design as <c>menuLook</c>, chosen there since 31 December
/// 2026 under the part each belongs to. Like the heading they are the
/// window's and not the design's, whose reader passes over them: see
/// <see cref="TheHeadingTypedOnThePage"/>. Only this program's own words are
/// taken, and a setting with any other is left as it was.
/// </remarks>
public static class TheLookSaidOnThePage
{
    /// <summary>What the field is called in what the page saves.</summary>
    public const string FieldName = "menuLook";

    /// <summary>The five settings of a look, each by its name on the page and in the page's word.</summary>
    public static IReadOnlyList<(string Name, string Word)> InWords(MenuLook look) =>
    [
        ("TextSize", look.TextSize.ToString()),
        ("GameNames", look.Names.ToString()),
        ("TheHeading", look.HeadingHidden ? "Hidden" : "Shown"),
        ("ButtonShape", look.ButtonShape.ToString()),
        ("Corner", look.CornerAtTheBottom ? "Bottom" : "Top"),
    ];

    /// <summary>
    /// The look with whatever the page says of those five, or nothing when
    /// it says nothing of them at all.
    /// </summary>
    public static MenuLook? In(string? saved, MenuLook look)
    {
        if (string.IsNullOrWhiteSpace(saved))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(saved);

            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty(FieldName, out JsonElement says)
                || says.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            string Word(string name) => says.TryGetProperty(name, out JsonElement word) && word.ValueKind == JsonValueKind.String ? word.GetString() ?? string.Empty : string.Empty;

            return look with
            {
                TextSize = Enum.GetValues<MenuTextSize>().Cast<MenuTextSize?>().FirstOrDefault(each => each.ToString() == Word("TextSize")) ?? look.TextSize,
                Names = Enum.GetValues<MenuNames>().Cast<MenuNames?>().FirstOrDefault(each => each.ToString() == Word("GameNames")) ?? look.Names,
                HeadingHidden = Word("TheHeading") switch { "Hidden" => true, "Shown" => false, _ => look.HeadingHidden },
                ButtonShape = Enum.GetValues<MenuButtonShape>().Cast<MenuButtonShape?>().FirstOrDefault(each => each.ToString() == Word("ButtonShape")) ?? look.ButtonShape,
                CornerAtTheBottom = Word("Corner") switch { "Bottom" => true, "Top" => false, _ => look.CornerAtTheBottom },
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// The look with each of the five settings the page itself changed put
    /// back as the page was opened with it. One the window has since given
    /// something else is left, which the page cannot show.
    /// </summary>
    public static MenuLook CountedAsItWasOpened(MenuLook now, MenuLook says, MenuLook opened) => now with
    {
        TextSize = now.TextSize == says.TextSize ? opened.TextSize : now.TextSize,
        Names = now.Names == says.Names ? opened.Names : now.Names,
        HeadingHidden = now.HeadingHidden == says.HeadingHidden ? opened.HeadingHidden : now.HeadingHidden,
        ButtonShape = now.ButtonShape == says.ButtonShape ? opened.ButtonShape : now.ButtonShape,
        CornerAtTheBottom = now.CornerAtTheBottom == says.CornerAtTheBottom ? opened.CornerAtTheBottom : now.CornerAtTheBottom,
    };

    /// <summary>
    /// The window's look once the page has changed from one thing to
    /// another: only what the page changed, and not where the window has been
    /// given something else since.
    /// </summary>
    public static MenuLook Taken(MenuLook now, MenuLook said, MenuLook says) => now with
    {
        TextSize = said.TextSize != says.TextSize && now.TextSize == said.TextSize ? says.TextSize : now.TextSize,
        Names = said.Names != says.Names && now.Names == said.Names ? says.Names : now.Names,
        HeadingHidden = said.HeadingHidden != says.HeadingHidden && now.HeadingHidden == said.HeadingHidden ? says.HeadingHidden : now.HeadingHidden,
        ButtonShape = said.ButtonShape != says.ButtonShape && now.ButtonShape == said.ButtonShape ? says.ButtonShape : now.ButtonShape,
        CornerAtTheBottom = said.CornerAtTheBottom != says.CornerAtTheBottom && now.CornerAtTheBottom == said.CornerAtTheBottom ? says.CornerAtTheBottom : now.CornerAtTheBottom,
    };
}
