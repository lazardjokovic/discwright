using System.Text.Json;
using System.Text.RegularExpressions;

using DiscWright.Core.Video;

namespace DiscWright.Core;

/// <summary>
/// A whole arrangement of a menu kept as a file of its own, its pictures
/// beside it, read by the app with the same rules the arranging page reads it
/// with.
/// </summary>
/// <remarks>
/// <para>
/// Until now only the arranging page read a part of a menu: the app took
/// whatever design the page had saved. A menu's look kept as a file of its own
/// (a <c>.dwlook</c>) carries a template inside it and is opened by the app,
/// not the page, so the app has to hold a stranger's template to the same
/// rules: a file the page would not take, the app does not take either (the
/// open item of the write-up of 6 December 2026, "the app does not read
/// parts").
/// </para>
/// <para>
/// A template is somebody else's work. Every picture it names must be a bare
/// name of one of the five kinds of picture a menu draws, looked for beside the
/// file and nowhere else: never a folder, a drive, a server, an address or a
/// way up. Where the page leaves out a picture so named, the app refuses the
/// whole file, because the app is opening a look somebody chose to use and
/// half of one is not what they chose. Every number comes back on the stage
/// through <see cref="MenuDesign.Read(JsonElement)"/>, as a project's design
/// does.
/// </para>
/// <para>
/// It reads text and asks how big a file is; it opens no picture. Whatever
/// uses the design writes every picture again before a page or a disc is
/// handed it.
/// </para>
/// </remarks>
public static class ATemplateFile
{
    /// <summary>What the arranging page calls a template's file when it keeps one.</summary>
    public const string FileName = "template.json";

    /// <summary>The newest way of writing a template this app knows. See <see cref="MenuDesign.TheFormatItNeeds"/>.</summary>
    public const int Format = MenuDesign.TheNewestFormat;

    /// <summary>The most a template's picture may weigh, as the page's MOST_A_PARTS_PICTURE_WEIGHS.</summary>
    public const long MostAPictureWeighs = ALookFile.MostABackgroundWeighs;

    /// <summary>The page's own rule for a picture's name beside a part (aPictureBesideAPart in editor.js), word for word.</summary>
    private static readonly Regex APictureBeside = new(
        "^[^\\\\/:*?\"<>|'\\r\\n]{1,120}\\.(png|jpe?g|gif|bmp|webp)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Whether a name is one a template may give a picture: bare, one of the
    /// kinds a menu draws, and going nowhere.
    /// </summary>
    public static bool IsAPictureBesideIt(string? name) =>
        name is not null && APictureBeside.IsMatch(name) && !name.Contains("..", StringComparison.Ordinal);

    /// <summary>Whether a name is one a template may give its video, by the same rule.</summary>
    public static bool IsAVideoBesideIt(string? name) =>
        name is not null && AVideoForTheMenu.IsOne(name) && IsAPictureBesideIt(APath.ChangeExtension(name, ".png"));

    /// <summary>
    /// The design a template's file describes, every picture named where it
    /// is beside the file, or why it will not be used.
    /// </summary>
    /// <param name="text">What the file holds.</param>
    /// <param name="folder">The folder it is in, where its pictures must be.</param>
    /// <param name="sizeOf">How big a file is, or null when it is not there.</param>
    public static Outcome<MenuDesign> Read(string text, string folder, Func<string, long?> sizeOf)
    {
        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(text.TrimStart((char)0xFEFF));
        }
        catch (JsonException)
        {
            return NotATemplate("It could not be read.");
        }

        using (document)
        {
            return Read(document.RootElement, folder, sizeOf);
        }
    }

    /// <summary>The same from a part of a file already read, as a look kept as a file holds one.</summary>
    public static Outcome<MenuDesign> Read(JsonElement root, string folder, Func<string, long?> sizeOf)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return NotATemplate("It holds no arrangement.");
        }

        if (root.TryGetProperty("format", out JsonElement format)
            && (format.ValueKind != JsonValueKind.Number || !format.TryGetDouble(out double version) || version > Format))
        {
            return new Refusal(
                "That menu was made by a newer DiscWright",
                "It was written in a way this DiscWright does not know yet. A newer DiscWright opens it.");
        }

        string kind = root.TryGetProperty("kind", out JsonElement said) && said.ValueKind == JsonValueKind.String
            ? said.GetString()!.ToLowerInvariant()
            : string.Empty;

        if (kind != "template")
        {
            return NotATemplate(kind.Length == 0
                ? "It does not say what it is."
                : "It is one part of a menu, a " + kind + ", and a look is a whole menu.");
        }

        MenuDesign design = MenuDesign.Read(root) ?? new MenuDesign();

        foreach (string name in design.Files)
        {
            bool video = name == design.Video;

            if (video ? !IsAVideoBesideIt(name) : !IsAPictureBesideIt(name))
            {
                return new Refusal(
                    "That menu names a file it may not",
                    "A menu's picture has to be a PNG, a JPEG, a GIF, a BMP or a WebP beside its file, and it names \""
                        + name + "\". Nothing was taken from it.");
            }

            string beside = APath.Combine(folder, name);

            switch (sizeOf(beside))
            {
                case null:
                    return new Refusal(
                        "A picture of that menu is not there",
                        "It names " + name + ", and there is no file of that name beside it.");

                case long weighs when video:
                    if (weighs > AVideoForTheMenu.MostBytes)
                    {
                        return new Refusal("The video of that menu is too big", name + " is bigger than a menu's video may be.");
                    }

                    break;

                case > MostAPictureWeighs:
                    return new Refusal(
                        "A picture of that menu is too big",
                        name + " is bigger than any picture a menu needs.");
            }
        }

        return design.Naming(name => APath.Combine(folder, name));
    }

    private static Refusal NotATemplate(string because) =>
        new("That is not a whole menu", because);
}
