using System.Text.Json;

namespace DiscWright.Core;

/// <summary>
/// A menu's look as a file writes it and reads it back, under one name,
/// MenuLook, in a project file and in a look kept as a file of its own.
/// </summary>
/// <remarks>
/// Moved out of the project file unchanged on 10 December 2026, so that a
/// look kept as a file cannot come to write the same look differently from a
/// project: two copies of this would drift, and a look kept and opened again
/// would not be the look that was kept.
/// </remarks>
public static class TheLookAsJson
{
    /// <summary>The look, always written, plain or not, so a file says what the disc will look like rather than leaving it to a default.</summary>
    public static void Write(Utf8JsonWriter writing, MenuLook look)
    {
        writing.WriteStartObject("MenuLook");
        writing.WriteString("ListOn", look.ListOn == MenuSide.Left ? "Left" : "Right");
        writing.WriteString("Corner", look.CornerAtTheBottom ? "Bottom" : "Top");
        writing.WriteString("DiscsOwn", look.TheDiscsOwnInAWord);
        writing.WriteBoolean("OpenTheDisc", look.OpenTheDiscButton);
        WriteOrNull(writing, "Heading", MenuLook.TidiedHeading(look.Heading));
        writing.WriteBoolean("HeadingHidden", look.HeadingHidden);

        // By the face's own name, which is what somebody reading the
        // file would look for.
        writing.WriteString("Font", MenuFonts.For(look.Font).InWords);
        writing.WriteString("Frame", look.NoFrame ? "None" : "Window");
        WriteOrNull(writing, "Ink", SolidColour.Tidied(look.Ink));

        // By the step's own name, since 2.0.6. A file from before has
        // none, and is the menu's size as it always was.
        writing.WriteString("TextSize", look.TextSize.ToString());

        // By name too, since 2.0.7, and last, after everything an older
        // version reads.
        writing.WriteString("ColumnWidth", look.ColumnWidth.ToString());
        writing.WriteString("ButtonShape", look.ButtonShape.ToString());
        writing.WriteString("ButtonBacking", look.ButtonBacking.ToString());

        // How loud, by the step's name, since 2.0.8, and after
        // everything an older version reads.
        writing.WriteString("MusicLoudness", look.MusicLoudness.ToString());
        writing.WriteString("SoundsLoudness", look.SoundsLoudness.ToString());

        // The letters of the games' names, by name, since 2.3.0, and last.
        // A file from before says nothing, and is names as the list has
        // them.
        writing.WriteString("GameNames", look.Names.ToString());
        writing.WriteEndObject();
    }

    /// <summary>The look a file names under MenuLook, or nothing when it names none or the menu as it comes.</summary>
    public static MenuLook? Read(JsonElement root)
    {
        if (!root.TryGetProperty("MenuLook", out JsonElement look) || look.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new MenuLook(
            string.Equals(Text(look, "ListOn"), "Left", StringComparison.OrdinalIgnoreCase)
                ? MenuSide.Left
                : MenuSide.Right,
            string.Equals(Text(look, "Corner"), "Bottom", StringComparison.OrdinalIgnoreCase),
            // One word for which of the disc's own are small buttons, and
            // any other word is neither.
            TheWord(look, "DiscsOwn") is "smallbuttons" or "manual",
            TheWord(look, "DiscsOwn") is "smallbuttons" or "extras",
            Yes(look, "OpenTheDisc"),

            // Tidied on the way in, so a file somebody edited yields a
            // heading the box could have held, or none.
            MenuLook.TidiedHeading(Text(look, "Heading")),
            Yes(look, "HeadingHidden"),

            // A word that names no face on the list, or no word at all, is
            // the face the menu has always worn. A file can only ever ask
            // for one of the six, so nothing it says reaches the page.
            MenuFonts.Named(Text(look, "Font")) ?? MenuFont.Tahoma,

            // The one word, and anything else is the window as it comes.
            string.Equals(Text(look, "Frame"), "None", StringComparison.OrdinalIgnoreCase),

            // Tidied, so a file somebody edited yields a colour or nothing:
            // it is written into the page's style.
            SolidColour.Tidied(Text(look, "Ink")),

            // A word that names no step, or none, is the size as it was.
            MenuTextSizes.Named(Text(look, "TextSize")) ?? MenuTextSize.AsItIs,

            // The same for the width: none, or a word no step has, or a
            // number, is the column as it always was.
            MenuColumnWidths.Named(Text(look, "ColumnWidth")) ?? MenuColumnWidth.AsItIs,

            // And the small buttons' shape and backing, the same way.
            MenuButtonShapes.Named(Text(look, "ButtonShape")) ?? MenuButtonShape.Square,
            MenuButtonBackings.Named(Text(look, "ButtonBacking")) ?? MenuButtonBacking.AsItIs,

            // And how loud, the same way: a word no step has, a number, or
            // nothing at all, is the menu as loud as it always was.
            MenuLoudnesses.Named(Text(look, "MusicLoudness")) ?? MenuLoudness.AsItIs,
            MenuLoudnesses.Named(Text(look, "SoundsLoudness")) ?? MenuLoudness.AsItIs,

            // And the letters of the names: any other word is as the list
            // has them.
            MenuNamesChoices.Named(Text(look, "GameNames")) ?? MenuNames.AsListed)
            .OrNothingWhenPlain();
    }

    /// <summary>
    /// The part of the background a file says is kept, or nothing when it
    /// says none or says it in a way that is not three numbers.
    /// </summary>
    private static void WriteOrNull(Utf8JsonWriter writing, string name, string? value)
    {
        if (value is null)
        {
            writing.WriteNull(name);
        }
        else
        {
            writing.WriteString(name, value);
        }
    }

    private static string TheWord(JsonElement holder, string name) =>
        (Text(holder, name) ?? string.Empty).Trim().ToLowerInvariant();

    private static string? Text(JsonElement holder, string name) =>
        holder.TryGetProperty(name, out JsonElement found) && found.ValueKind == JsonValueKind.String
            ? found.GetString()
            : null;

    private static bool Yes(JsonElement holder, string name) =>
        holder.TryGetProperty(name, out JsonElement found) && found.ValueKind == JsonValueKind.True;
}
