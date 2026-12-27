using System.Text.Json;

namespace DiscWright.Core;

/// <summary>
/// The menu's heading as somebody typed it on the page a menu is arranged
/// in, double clicking it there. Asked for by the owner on 11 December 2026:
/// "and what about renaming buttons and title on double click? It just tried
/// it naturally".
/// </summary>
/// <remarks>
/// The page saves it beside the design, as <c>menuHeading</c>, every time it
/// saves, starting from the heading the window gave it. It is the window's
/// Heading and not part of the design: the design's reader passes over it,
/// and a template or a part never carries it, so it goes only to the one
/// box the heading is typed in, in Artwork, music and extras.
/// </remarks>
public static class TheHeadingTypedOnThePage
{
    /// <summary>What the field is called in what the page saves.</summary>
    public const string FieldName = "menuHeading";

    /// <summary>The heading as the page has it, empty for the disc's own name, or nothing when it says nothing.</summary>
    public static string? In(string? saved) => TheWords(saved, FieldName);

    /// <summary>Words the page saved beside the design under a name, or nothing when it says none.</summary>
    internal static string? TheWords(string? saved, string field)
    {
        if (string.IsNullOrWhiteSpace(saved))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(saved);

            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty(field, out JsonElement typed)
                && typed.ValueKind == JsonValueKind.String
                    ? typed.GetString()
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
