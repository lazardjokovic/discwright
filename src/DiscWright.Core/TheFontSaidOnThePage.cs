using System.Text.Json;

namespace DiscWright.Core;

/// <summary>
/// The font of the menu's letters as the page a menu is arranged in has it,
/// chosen there and shown at once.
/// </summary>
/// <remarks>
/// Saved beside the design as <c>menuFont</c>. Like the heading and the
/// letters' colour it is the window's and not the design's, whose reader
/// passes over it: see <see cref="TheHeadingTypedOnThePage"/>. Only a name is
/// taken, and only one of this program's own six.
/// </remarks>
public static class TheFontSaidOnThePage
{
    /// <summary>What the field is called in what the page saves.</summary>
    public const string FieldName = "menuFont";

    /// <summary>
    /// The font's name as the list has it, empty for the file of somebody's
    /// own the page was opened in, or nothing when it says none it could.
    /// </summary>
    public static string? In(string? saved)
    {
        if (string.IsNullOrWhiteSpace(saved))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(saved);

            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty(FieldName, out JsonElement font)
                || font.ValueKind != JsonValueKind.Object
                || !font.TryGetProperty("says", out JsonElement says)
                || says.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            string name = says.GetString() ?? string.Empty;

            return name.Length == 0 ? name
                : MenuFonts.Named(name) is MenuFont which ? MenuFonts.For(which).InWords : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
