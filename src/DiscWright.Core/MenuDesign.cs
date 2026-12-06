using System.Globalization;
using System.Text;
using System.Text.Json;

namespace DiscWright.Core;

/// <summary>Which way words sit in the space they have.</summary>
public enum DesignAlign
{
    /// <summary>Against the left, as the menu comes.</summary>
    Left,

    /// <summary>In the middle.</summary>
    Center,

    /// <summary>Against the right.</summary>
    Right,
}

/// <summary>Where the menu's panel was put, how big, and what is behind its words.</summary>
/// <param name="Opacity">How much of the colour, in parts of a hundred.</param>
public sealed record DesignPanel(
    int Left, int Top, int Width, int Height, string Colour = DesignPanel.TheColourItComesIn, int Opacity = 58)
{
    /// <summary>The panel's own colour, which a design keeps until it is given another.</summary>
    // In small letters, which is how tidying leaves a colour: in capitals, a
    // panel nobody recoloured was a different panel after one save.
    public const string TheColourItComesIn = "#060e11";
}

/// <summary>What the buttons of the list wear.</summary>
/// <param name="Picture">A picture stretched to each button, or nothing for a colour and an edge.</param>
/// <param name="PictureLit">The picture a button wears under the pointer and the keys.</param>
/// <param name="Edge">The colour of the line round a button, or nothing for no line.</param>
public sealed record DesignButtons(
    int Height = 38,
    int Gap = 9,
    DesignAlign Align = DesignAlign.Left,
    string? Picture = null,
    string? PictureLit = null,
    string Colour = "#122026",
    int Opacity = 22,
    string? Edge = "#27353b");

/// <summary>Where the first of the small buttons was put, and which way the rest run from it.</summary>
public sealed record DesignCorner(int Left, int Top, bool Column = false);

/// <summary>Where something that only moves was put.</summary>
public sealed record DesignPlace(int Left, int Top);

/// <summary>A picture placed on the menu, over the background and under the border.</summary>
public sealed record DesignPicture(string File, int Left, int Top, int Width, int Height);

/// <summary>
/// Where the parts of a menu sit and what they wear, when somebody arranged
/// them in the preview rather than choosing from the lists.
/// </summary>
/// <remarks>
/// <para>
/// The prototype of December 2026. xniwo, discwright#98, asked for the
/// preview as an editor; the owner's plan for it, 5 December: "start from
/// the parts every menu is made of, the border, the background, the menu,
/// its items and the icons, and make each one something you can change
/// right there in the preview".
/// </para>
/// <para>
/// <strong>Every part is nothing until somebody moved it.</strong> A part
/// that is nothing is drawn as the menu comes, by the same rules as before
/// there was any of this, so a project nobody arranged has no design at all
/// and builds the disc it always built.
/// </para>
/// <para>
/// <strong>Nothing here is trusted on its way to a page.</strong> A design
/// arrives from a file: the project's, a template somebody else made, or the
/// one the preview saves. <see cref="Tidied"/> keeps every number on the
/// stage and every colour to six figures, and the page tidies it again
/// (<c>theDesignOf</c> in menu.js), because a design is the first thing in a
/// project that somebody may have downloaded.
/// </para>
/// </remarks>
/// <param name="Border">
/// A picture the size of the menu, drawn over the background and under
/// everything that is pressed, see-through where the background shows.
/// </param>
/// <param name="Shaped">
/// Whether the window is cut to the outline of the border, the way an old
/// installer's menu was. Only a menu with no frame can be.
/// </param>
public sealed record MenuDesign(
    string? Border = null,
    bool Shaped = false,
    DesignPanel? Panel = null,
    DesignAlign HeadingAlign = DesignAlign.Left,
    DesignButtons? Buttons = null,
    DesignCorner? Corner = null,
    DesignPlace? WindowButtons = null,
    IReadOnlyList<DesignPicture>? Pictures = null)
{
    /// <summary>How wide the menu is, which every number of a design is inside.</summary>
    public const int StageWidth = 760;

    /// <summary>And how tall.</summary>
    public const int StageHeight = 480;

    /// <summary>The most pictures a design keeps, as the page keeps.</summary>
    public const int MostPictures = 20;

    /// <summary>What the file a preview saves its design in is called, beside the page.</summary>
    public const string FileName = "design.json";

    /// <summary>The folder a design's pictures are in on a disc, beside the page.</summary>
    public const string FolderOnTheDisc = "design";

    /// <summary>The pictures placed about the menu, or none.</summary>
    public IReadOnlyList<DesignPicture> PicturesOrNone => Pictures ?? [];

    /// <summary>
    /// Two designs are the same when their pictures are, one by one. Left to
    /// the compiler, two lists holding the same pictures are different lists,
    /// and a project opened and saved untouched would count as changed.
    /// </summary>
    public bool Equals(MenuDesign? other) =>
        other is not null
        && Border == other.Border
        && Shaped == other.Shaped
        && Panel == other.Panel
        && HeadingAlign == other.HeadingAlign
        && Buttons == other.Buttons
        && Corner == other.Corner
        && WindowButtons == other.WindowButtons
        && PicturesOrNone.SequenceEqual(other.PicturesOrNone);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(Border, Shaped, Panel, HeadingAlign, Buttons, Corner, WindowButtons, PicturesOrNone.Count);

    /// <summary>
    /// This design, or nothing when no part of it was arranged, which is how
    /// a project that never touched it stays equal to one never asked.
    /// </summary>
    public MenuDesign? OrNothingWhenPlain() => Equals(new MenuDesign()) ? null : this;

    /// <summary>
    /// Every file the design draws with, each once, in the order they are
    /// numbered on a disc: the border, the buttons' two, then the pictures.
    /// </summary>
    public IReadOnlyList<string> Files =>
    [
        .. new[] { Border, Buttons?.Picture, Buttons?.PictureLit }
            .Concat(PicturesOrNone.Select(picture => (string?)picture.File))
            .Where(file => !string.IsNullOrEmpty(file))
            .Select(file => file!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
    ];

    /// <summary>The same design with every file called something else.</summary>
    public MenuDesign Naming(Func<string, string> rename) => this with
    {
        Border = Border is null ? null : rename(Border),
        Buttons = Buttons is null
            ? null
            : Buttons with
            {
                Picture = Buttons.Picture is null ? null : rename(Buttons.Picture),
                PictureLit = Buttons.PictureLit is null ? null : rename(Buttons.PictureLit),
            },
        Pictures = Pictures is null ? null : [.. Pictures.Select(picture => picture with { File = rename(picture.File) })],
    };

    /// <summary>
    /// The design as a disc carries it: every file under the name it has
    /// there, which is a number and the kind of picture it is, and nothing of
    /// where it came from on somebody's machine.
    /// </summary>
    public MenuDesign AsADiscCarriesIt()
    {
        IReadOnlyList<string> files = Files;

        return Naming(file => NameOnTheDisc(files, file));
    }

    /// <summary>What one of the design's files is called on a disc, from beside the page.</summary>
    public static string NameOnTheDisc(IReadOnlyList<string> files, string file)
    {
        int at = 0;

        while (at < files.Count && !string.Equals(files[at], file, StringComparison.OrdinalIgnoreCase))
        {
            at++;
        }

        return FolderOnTheDisc + "/" + (at + 1).ToString(CultureInfo.InvariantCulture) + KindOf(file);
    }

    /// <summary>
    /// The ending a picture keeps on a disc: one of the four the menu's
    /// engine draws, and .png for anything else, which then shows as a
    /// picture that is missing rather than as a name nobody chose.
    /// </summary>
    private static string KindOf(string file)
    {
        string ending = Path.GetExtension(file).ToLowerInvariant();

        return ending is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" ? ending : ".png";
    }

    /// <summary>
    /// The design with every number on the stage, every colour six figures,
    /// and no more pictures than a menu keeps. The same rules as the page's.
    /// </summary>
    public MenuDesign Tidied()
    {
        DesignPanel? panel = null;

        if (Panel is not null)
        {
            (int left, int top, int width, int height) = OnTheStage(Panel.Left, Panel.Top, Panel.Width, Panel.Height, 150, 120);

            panel = new DesignPanel(
                left, top, width, height,
                SolidColour.Tidied(Panel.Colour) ?? DesignPanel.TheColourItComesIn,
                Math.Clamp(Panel.Opacity, 0, 100));
        }

        DesignButtons? buttons = Buttons is null
            ? null
            : new DesignButtons(
                Math.Clamp(Buttons.Height, 24, 64),
                Math.Clamp(Buttons.Gap, 0, 30),
                Buttons.Align,
                AFile(Buttons.Picture),
                AFile(Buttons.Picture) is null ? null : AFile(Buttons.PictureLit),
                SolidColour.Tidied(Buttons.Colour) ?? "#122026",
                Math.Clamp(Buttons.Opacity, 0, 100),
                Buttons.Edge is null ? null : SolidColour.Tidied(Buttons.Edge) ?? "#27353b");

        List<DesignPicture> pictures = [];

        foreach (DesignPicture picture in PicturesOrNone)
        {
            if (pictures.Count == MostPictures)
            {
                break;
            }

            if (AFile(picture.File) is string file)
            {
                (int left, int top, int width, int height) = OnTheStage(picture.Left, picture.Top, picture.Width, picture.Height, 8, 8);
                pictures.Add(new DesignPicture(file, left, top, width, height));
            }
        }

        string? border = AFile(Border);

        return new MenuDesign(
            border,
            Shaped && border is not null,
            panel,
            HeadingAlign,
            buttons,
            Corner is null
                ? null
                : new DesignCorner(Math.Clamp(Corner.Left, 0, StageWidth - 30), Math.Clamp(Corner.Top, 0, StageHeight - 30), Corner.Column),
            WindowButtons is null
                ? null
                : new DesignPlace(Math.Clamp(WindowButtons.Left, 0, StageWidth - 52), Math.Clamp(WindowButtons.Top, 0, StageHeight - 23)),
            pictures.Count == 0 ? null : pictures);
    }

    /// <summary>A box kept on the stage: no smaller than it may be, no bigger than the stage, never off its edge.</summary>
    private static (int Left, int Top, int Width, int Height) OnTheStage(
        int left, int top, int width, int height, int leastWide, int leastHigh)
    {
        int wide = Math.Clamp(width, leastWide, StageWidth);
        int high = Math.Clamp(height, leastHigh, StageHeight);

        return (Math.Clamp(left, 0, StageWidth - wide), Math.Clamp(top, 0, StageHeight - high), wide, high);
    }

    /// <summary>
    /// A file's name, or nothing: nothing when it is empty, and nothing when
    /// it holds what would end the quotes a page writes it in.
    /// </summary>
    private static string? AFile(string? name) =>
        string.IsNullOrWhiteSpace(name) || name.Length > 400 || name.IndexOfAny(['"', '\'', '<', '>', '\r', '\n']) >= 0
            ? null
            : name;

    /// <summary>
    /// A design read from the text of a file, tidied, or nothing when the
    /// text is not a design or arranges nothing.
    /// </summary>
    /// <remarks>
    /// Whatever is wrong with the file, the answer is a menu as it comes
    /// rather than a refusal: a design is decoration, and a disc is not worth
    /// losing to a border.
    /// </remarks>
    public static MenuDesign? Read(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(
                text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });

            return Read(document.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The same from a part of a file already read, as a project file holds one.</summary>
    public static MenuDesign? Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        DesignPanel? panel = Part(root, "panel") is JsonElement p
            ? new DesignPanel(
                Whole(p, "left", 0), Whole(p, "top", 0), Whole(p, "width", 240), Whole(p, "height", StageHeight),
                Text(p, "colour") ?? DesignPanel.TheColourItComesIn,
                Whole(p, "opacity", 58))
            : null;

        DesignButtons? buttons = Part(root, "buttons") is JsonElement b
            ? new DesignButtons(
                Whole(b, "height", 38),
                Whole(b, "gap", 9),
                Align(Text(b, "align")),
                Text(b, "picture"),
                Text(b, "pictureLit"),
                Text(b, "colour") ?? "#122026",
                Whole(b, "opacity", 22),

                // No word about the edge is the edge the buttons come with;
                // "none", or anything that is not a colour's text, is no edge.
                !b.TryGetProperty("edge", out _) ? "#27353b" : Text(b, "edge") is string edge && edge != "none" ? edge : null)
            : null;

        DesignCorner? corner = Part(root, "corner") is JsonElement c
            ? new DesignCorner(Whole(c, "left", 16), Whole(c, "top", 16), Yes(c, "column"))
            : null;

        DesignPlace? windowButtons = Part(root, "windowButtons") is JsonElement w
            ? new DesignPlace(Whole(w, "left", StageWidth - 58), Whole(w, "top", 6))
            : null;

        List<DesignPicture> pictures = [];

        if (root.TryGetProperty("pictures", out JsonElement list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement each in list.EnumerateArray())
            {
                if (each.ValueKind == JsonValueKind.Object && Text(each, "file") is string file)
                {
                    pictures.Add(new DesignPicture(
                        file, Whole(each, "left", 0), Whole(each, "top", 0), Whole(each, "width", 100), Whole(each, "height", 100)));
                }
            }
        }

        return new MenuDesign(
            Text(root, "border"),
            Yes(root, "shaped"),
            panel,
            Align(Text(root, "headingAlign")),
            buttons,
            corner,
            windowButtons,
            pictures.Count == 0 ? null : pictures).Tidied().OrNothingWhenPlain();
    }

    /// <summary>
    /// The design as a file holds it, in the words the page reads: only the
    /// parts somebody arranged, so a design of nothing is a file that says so.
    /// </summary>
    public string Written()
    {
        using MemoryStream held = new();

        using (Utf8JsonWriter writing = new(held, new JsonWriterOptions { Indented = true }))
        {
            WriteTo(writing);
        }

        return Encoding.UTF8.GetString(held.ToArray());
    }

    /// <summary>The same into a file being written, as one of its parts.</summary>
    public void WriteTo(Utf8JsonWriter writing)
    {
        writing.WriteStartObject();
        writing.WriteNumber("format", 1);

        if (Border is not null)
        {
            writing.WriteString("border", Border);
        }

        if (Shaped)
        {
            writing.WriteBoolean("shaped", true);
        }

        if (Panel is not null)
        {
            writing.WriteStartObject("panel");
            writing.WriteNumber("left", Panel.Left);
            writing.WriteNumber("top", Panel.Top);
            writing.WriteNumber("width", Panel.Width);
            writing.WriteNumber("height", Panel.Height);
            writing.WriteString("colour", Panel.Colour);
            writing.WriteNumber("opacity", Panel.Opacity);
            writing.WriteEndObject();
        }

        if (HeadingAlign != DesignAlign.Left)
        {
            writing.WriteString("headingAlign", InAWord(HeadingAlign));
        }

        if (Buttons is not null)
        {
            writing.WriteStartObject("buttons");
            writing.WriteNumber("height", Buttons.Height);
            writing.WriteNumber("gap", Buttons.Gap);
            writing.WriteString("align", InAWord(Buttons.Align));
            writing.WriteString("picture", Buttons.Picture ?? string.Empty);
            writing.WriteString("pictureLit", Buttons.PictureLit ?? string.Empty);
            writing.WriteString("colour", Buttons.Colour);
            writing.WriteNumber("opacity", Buttons.Opacity);
            writing.WriteString("edge", Buttons.Edge ?? "none");
            writing.WriteEndObject();
        }

        if (Corner is not null)
        {
            writing.WriteStartObject("corner");
            writing.WriteNumber("left", Corner.Left);
            writing.WriteNumber("top", Corner.Top);
            writing.WriteBoolean("column", Corner.Column);
            writing.WriteEndObject();
        }

        if (WindowButtons is not null)
        {
            writing.WriteStartObject("windowButtons");
            writing.WriteNumber("left", WindowButtons.Left);
            writing.WriteNumber("top", WindowButtons.Top);
            writing.WriteEndObject();
        }

        if (PicturesOrNone.Count > 0)
        {
            writing.WriteStartArray("pictures");

            foreach (DesignPicture picture in PicturesOrNone)
            {
                writing.WriteStartObject();
                writing.WriteString("file", picture.File);
                writing.WriteNumber("left", picture.Left);
                writing.WriteNumber("top", picture.Top);
                writing.WriteNumber("width", picture.Width);
                writing.WriteNumber("height", picture.Height);
                writing.WriteEndObject();
            }

            writing.WriteEndArray();
        }

        writing.WriteEndObject();
    }

    /// <summary>An alignment as a design's file and a page's style both say it.</summary>
    public static string InAWord(DesignAlign how) => how switch
    {
        DesignAlign.Center => "center",
        DesignAlign.Right => "right",
        _ => "left",
    };

    private static DesignAlign Align(string? word) => word?.Trim().ToLowerInvariant() switch
    {
        "center" or "centre" or "middle" => DesignAlign.Center,
        "right" => DesignAlign.Right,
        _ => DesignAlign.Left,
    };

    private static JsonElement? Part(JsonElement of, string name) =>
        of.TryGetProperty(name, out JsonElement part) && part.ValueKind == JsonValueKind.Object ? part : null;

    private static string? Text(JsonElement of, string name) =>
        of.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text
            ? text
            : null;

    private static bool Yes(JsonElement of, string name) =>
        of.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.True;

    /// <summary>A whole number, rounded when the file has a fraction, or what it is otherwise.</summary>
    private static int Whole(JsonElement of, string name, int otherwise) =>
        of.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetDouble(out double number)
        && number is > -100000 and < 100000
            ? (int)Math.Round(number)
            : otherwise;
}
