using System.Globalization;
using System.Text.Json;

namespace DiscWright.Core;

/// <summary>
/// A filled background as the arranging page is given it: the whole picture,
/// uncropped, at the size that just covers the menu, so the page can zoom and
/// move it live and frame it exactly as the build will.
/// </summary>
/// <remarks>
/// <para>
/// What it is for. The background was framed (zoomed and moved, see
/// <see cref="KeptPart"/>) only in Artwork, music and extras, on a small
/// picture of it. On 11 December 2026 the owner asked for it on the arranging
/// page too: Ctrl and the wheel to zoom, a percentage and number boxes. One
/// setting, not two: the page frames the same <see cref="KeptPart"/> the
/// window does.
/// </para>
/// <para>
/// Why whole. A disc's background is cropped when the disc is built, to the
/// 760 by 480 the menu is. Zooming that would zoom a picture already cut, so
/// the page is given the picture whole and frames it itself, with the same
/// arithmetic as <see cref="KeptPart.In"/>: drawn at its covering size times
/// the zoom, and moved by what is left over times how far across and down.
/// </para>
/// <para>
/// What it never does: decide anything for a disc. A disc's pictures are
/// cropped when it is built, as they always were, and its menu frames nothing.
/// </para>
/// </remarks>
/// <param name="Width">How wide the whole picture is drawn when it just covers the menu.</param>
/// <param name="Height">How tall, likewise. One of the two is the menu's own.</param>
/// <param name="SoftPast">
/// The zoom past which the menu is drawn bigger than the picture has pixels
/// for, so it softens: 1 for a picture no bigger than the menu.
/// </param>
public sealed record TheBackgroundWhole(int Width, int Height, double SoftPast)
{
    /// <summary>
    /// How much bigger than its covering size a still background is written
    /// for the page, so zooming in stays sharp a while. A moving one is
    /// written at its covering size: ninety pictures twice as big would make
    /// the page slow to open, and it is only the page's picture of it that
    /// softens, never the disc's.
    /// </summary>
    public const int AStillIsWrittenThisMuchBigger = 2;

    /// <summary>
    /// The whole of a picture this big, as it covers a menu this big, or
    /// nothing for a picture that could not be read.
    /// </summary>
    public static TheBackgroundWhole? Of(int pictureWidth, int pictureHeight, int menuWidth, int menuHeight)
    {
        if (pictureWidth <= 0 || pictureHeight <= 0 || menuWidth <= 0 || menuHeight <= 0)
        {
            return null;
        }

        // The same scale as KeptPart.In at a zoom of one, rounded up so the
        // picture never falls a hair short of an edge.
        double scale = Math.Max((double)menuWidth / pictureWidth, (double)menuHeight / pictureHeight);

        return new TheBackgroundWhole(
            Math.Max(menuWidth, (int)Math.Ceiling((pictureWidth * scale) - 0.001)),
            Math.Max(menuHeight, (int)Math.Ceiling((pictureHeight * scale) - 0.001)),
            Math.Max(1.0, 1.0 / scale));
    }

    /// <summary>
    /// The whole of a disc's background as it covers the menu, or nothing
    /// when there is nothing to frame: no picture, one that is fitted some
    /// other way than filled (each of those shows all of it or repeats it, so
    /// there is no part to choose), or one that cannot be read.
    /// </summary>
    /// <remarks>
    /// The one place this is decided, for the step that writes the picture
    /// and the one that tells the page its size: a page told to frame a
    /// picture written cropped would frame it twice.
    /// </remarks>
    public static TheBackgroundWhole? Of(IImages images, DiscArtwork? artwork, int menuWidth, int menuHeight)
    {
        if (artwork?.BackgroundPath is not string path || artwork.HowItFits != BackgroundFit.Fill)
        {
            return null;
        }

        ImageFacts facts = images.Read(path);

        return facts.Readable ? Of(facts.Width, facts.Height, menuWidth, menuHeight) : null;
    }

    /// <summary>
    /// What the arranging page framed, from the file it saves its design
    /// into, or nothing when it framed nothing or said it so that it cannot
    /// be read. Tidied: a page can be written by hand.
    /// </summary>
    /// <remarks>
    /// Beside the design and not in it: the design is the menu's arrangement,
    /// which a template carries to any disc, and the framing is this
    /// background's, which belongs to the artwork. The design's own reader
    /// passes over it.
    /// </remarks>
    public static KeptPart? FramedIn(string? saved)
    {
        if (string.IsNullOrWhiteSpace(saved))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(saved);

            return FramedIn(document.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The same, from what holds it: the page's file, or a look file.</summary>
    public static KeptPart? FramedIn(JsonElement holder)
    {
        if (holder.ValueKind != JsonValueKind.Object
            || !holder.TryGetProperty(FieldName, out JsonElement framed)
            || framed.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new KeptPart(
            Number(framed, "across", 0.5),
            Number(framed, "down", 0.5),
            Number(framed, "zoom", 1.0),
            TheTurn(framed, "turned")).Tidied();
    }

    /// <summary>A framing written where a writer is, as the page writes it.</summary>
    public static void Write(Utf8JsonWriter writing, KeptPart kept)
    {
        KeptPart tidy = kept.Tidied();

        writing.WriteStartObject(FieldName);
        writing.WriteNumber("across", Math.Round(tidy.Across, 4));
        writing.WriteNumber("down", Math.Round(tidy.Down, 4));
        writing.WriteNumber("zoom", Math.Round(tidy.Zoom, 4));

        // Only of one that is turned, so any other is written as it was.
        if (tidy.Turned != 0)
        {
            writing.WriteNumber("turned", tidy.Turned);
        }

        writing.WriteEndObject();
    }

    /// <summary>What the page calls it in the file it saves.</summary>
    public const string FieldName = "backgroundKept";

    /// <summary>A framing as the page and a look file write it.</summary>
    public static string AsText(KeptPart kept)
    {
        KeptPart tidy = kept.Tidied();

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{{ \"across\": {tidy.Across:0.####}, \"down\": {tidy.Down:0.####}, \"zoom\": {tidy.Zoom:0.####}{(tidy.Turned == 0 ? string.Empty : ", \"turned\": " + tidy.Turned.ToString(CultureInfo.InvariantCulture))} }}");
    }

    /// <summary>The whole degrees a file says, or none for anything that is no whole number of them.</summary>
    public static int TheTurn(JsonElement from, string name)
    {
        double said = Number(from, name, 0);

        return double.IsFinite(said) && Math.Abs(said) <= 36000 ? (int)Math.Round(said) : 0;
    }

    private static double Number(JsonElement from, string name, double otherwise) =>
        from.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDouble()
            : otherwise;
}
