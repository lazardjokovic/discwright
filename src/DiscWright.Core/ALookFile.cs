using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DiscWright.Core;

/// <summary>
/// Everything a menu looks like, in one piece somebody can keep and use again
/// on another disc or another machine.
/// </summary>
/// <param name="Look">The choices of the window: list, heading, face, ink, sizes, loudness.</param>
/// <param name="Design">Where the parts were put, or nothing for the menu as it comes.</param>
/// <param name="Background">The background picture or animation, or nothing.</param>
/// <param name="Fit">How the background covers the menu.</param>
/// <param name="BackgroundColour">A colour instead of a picture, or nothing.</param>
/// <param name="FontFile">A font file of somebody's own, or nothing.</param>
/// <param name="InstalledFont">
/// A font this machine has installed, by its name alone: the file is somebody
/// else's to give away, and another machine either has it or does not.
/// </param>
/// <param name="Kept">
/// How a filled background picture is framed, zoomed and moved, or nothing
/// for as it comes. Carried since 11 December 2026: a look made around one
/// part of a picture lost it on the way to the next disc.
/// </param>
/// <param name="Flipped">Which way the background picture is turned over.</param>
/// <param name="Sounds">The music and the menu's sounds it brings, or nothing for none.</param>
public sealed record AKeptLook(
    MenuLook? Look = null,
    MenuDesign? Design = null,
    string? Background = null,
    BackgroundFit Fit = BackgroundFit.Fill,
    string? BackgroundColour = null,
    string? FontFile = null,
    string? InstalledFont = null,
    KeptPart? Kept = null,
    BackgroundFlip Flipped = BackgroundFlip.None,
    ALooksSounds? Sounds = null);

/// <summary>
/// What a look's file brings to be heard: music for behind the menu, and the
/// sounds of moving to a button and of pressing one, each a file or nothing.
/// </summary>
public sealed record ALooksSounds(string? Music = null, string? Moving = null, string? Pressing = null)
{
    /// <summary>The ones there are.</summary>
    public IEnumerable<string> Files => new[] { Music, Moving, Pressing }.Where(each => each is not null).Select(each => each!);
}

/// <summary>
/// The text at the heart of a look kept as a file (a <c>.dwlook</c>), and the
/// files that go beside it, each under a bare name.
/// </summary>
/// <remarks>
/// <para>
/// The file itself is a zip, and only DiscWright opens it: never Windows,
/// which would unpack whatever a stranger put inside. Everything here is about
/// what is inside, and none of it touches a disk, so the rules for what a
/// stranger's look may name are proved without one.
/// </para>
/// <para>
/// What travels from a disc is decided once, 10 December 2026: the look, the
/// arrangement, the background and a font file of somebody's own. Its music
/// and sounds stay out, because they are a game's and not a look's, though how
/// loud they play is part of the look and travels. An installed font travels
/// by name only.
/// </para>
/// <para>
/// A file somebody made as a menu of its own, as the website's maker makes
/// one, may bring a heading, music and sounds, and lost them without a word
/// until 28 December 2026. They are read here, and what is done with them is
/// <c>KeepingALook</c>'s: they fill what a disc has none of.
/// </para>
/// </remarks>
public static class ALookFile
{
    /// <summary>The ending of a look kept as a file.</summary>
    public const string Ending = ".dwlook";

    /// <summary>The text inside, beside the pictures and the font.</summary>
    public const string TextName = "look.json";

    /// <summary>
    /// The newest way of writing a look this app knows. A look says more than 1 only
    /// when its arrangement needs it: see <see cref="MenuDesign.TheFormatItNeeds"/>.
    /// </summary>
    public const int Format = MenuDesign.TheNewestFormat;

    /// <summary>
    /// What a look says it is. The arrangement's own, and 3 at the least for
    /// what came with 2.3.0 and belongs to no arrangement: a background turned
    /// over, and the letters of the games' names. 2.2.0 reads 2, and opened
    /// such a look without them and without a word.
    /// </summary>
    private static int TheFormatItNeeds(AKeptLook kept) =>
        (kept.Background is not null && kept.Fit == BackgroundFit.Fill && kept.Kept?.Tidied().Turned > 0)
            || kept.Sounds?.Files.Any(OggAsAWave.IsOne) == true
            ? 6
        : (kept.Background is not null && FlipsInWords.Written(kept.Flipped) is not null)
            || (kept.Look?.Names ?? MenuNames.AsListed) != MenuNames.AsListed
                ? Math.Max(3, kept.Design?.TheFormatItNeeds ?? 1)
                : kept.Design?.TheFormatItNeeds ?? 1;

    /// <summary>The most files a look holds: a template's pictures, a background and a font, with room to spare.</summary>
    public const int MostFiles = 128;

    /// <summary>The most a background may weigh inside a look, the same as anywhere else a menu takes one.</summary>
    public const long MostABackgroundWeighs = 200L * 1024 * 1024;

    /// <summary>The most a font file may weigh inside a look.</summary>
    public const long MostAFontWeighs = 30L * 1024 * 1024;

    /// <summary>The most music may weigh inside a look: an album's longest track with nothing left out of it.</summary>
    public const long MostMusicWeighs = 200L * 1024 * 1024;

    /// <summary>The most a sound of a button may weigh inside a look.</summary>
    public const long MostASoundWeighs = 20L * 1024 * 1024;

    /// <summary>
    /// The kinds of sound a look may bring. The menu plays one more, Windows
    /// Media's own, which somebody may choose on their own machine: such a
    /// file can hold addresses the player opens by itself, so a stranger's
    /// look may not bring one.
    /// </summary>
    public static readonly IReadOnlyList<string> SoundEndings = [".mp3", ".flac", ".wav", ".m4a", OggAsAWave.Ending];

    /// <summary>
    /// The text of a look and the files to put beside it, each from where it
    /// is on this machine to the bare name it has inside.
    /// </summary>
    public static (string Text, IReadOnlyList<(string Inside, string From)> Files) Write(AKeptLook kept)
    {
        List<(string Inside, string From)> files = [];
        HashSet<string> taken = new(StringComparer.OrdinalIgnoreCase) { TextName };

        string Beside(string from, string? called = null)
        {
            (string Inside, string From) already = files.FirstOrDefault(each => string.Equals(each.From, from, StringComparison.OrdinalIgnoreCase));

            if (already.Inside is not null)
            {
                return already.Inside;
            }

            string name = called ?? ABareName(APath.GetFileName(from));
            string stem = APath.GetFileNameWithoutExtension(name), ending = APath.GetExtension(name).ToLowerInvariant();
            string inside = stem + ending;

            for (int count = 2; !taken.Add(inside); count++)
            {
                inside = stem + "-" + count + ending;
            }

            files.Add((inside, from));

            return inside;
        }

        using MemoryStream text = new();

        using (Utf8JsonWriter writing = new(text, new JsonWriterOptions { Indented = true, NewLine = "\r\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writing.WriteStartObject();
            writing.WriteNumber("format", TheFormatItNeeds(kept));
            writing.WriteString("kind", "look");

            TheLookAsJson.Write(writing, kept.Look ?? MenuLook.Plain);

            if (kept.Background is string background)
            {
                writing.WriteString("background", Beside(background, "background" + APath.GetExtension(background)));
            }

            writing.WriteString("backgroundFit", kept.Fit.ToString());

            // Only for a picture turned over, so any other look is the file
            // it always was.
            if (kept.Background is not null && FlipsInWords.Written(kept.Flipped) is string flipped)
            {
                writing.WriteString("backgroundFlip", flipped);
            }

            // Only for a picture filled and framed somewhere but the middle:
            // a look as it comes stays the file it always was.
            if (kept.Background is not null && kept.Fit == BackgroundFit.Fill
                && kept.Kept is KeptPart framed && !framed.Tidied().IsTheMiddle)
            {
                TheBackgroundWhole.Write(writing, framed);
            }

            if (SolidColour.Tidied(kept.BackgroundColour) is string colour)
            {
                writing.WriteString("backgroundColour", colour);
            }

            if (kept.FontFile is string font)
            {
                writing.WriteString("fontFile", Beside(font, "font" + APath.GetExtension(font)));
            }
            else if (!string.IsNullOrWhiteSpace(kept.InstalledFont))
            {
                writing.WriteString("installedFont", kept.InstalledFont);
            }

            foreach ((string called, string? sound) in new[] { ("music", kept.Sounds?.Music), ("moveSound", kept.Sounds?.Moving), ("pressSound", kept.Sounds?.Pressing) })
            {
                if (sound is not null)
                {
                    writing.WriteString(called, Beside(sound));
                }
            }

            if (kept.Design is MenuDesign design)
            {
                writing.WritePropertyName("design");

                // A template as the arranging page keeps one, so the same
                // reader takes it, its pictures named beside it.
                using MemoryStream inner = new();
                using (Utf8JsonWriter part = new(inner))
                {
                    design.Naming(from => Beside(from)).WriteTo(part);
                }

                using JsonDocument written = JsonDocument.Parse(inner.ToArray());

                writing.WriteStartObject();
                writing.WriteNumber("format", design.TheFormatItNeeds);
                writing.WriteString("kind", "template");

                foreach (JsonProperty each in written.RootElement.EnumerateObject())
                {
                    if (each.Name is not ("format" or "kind"))
                    {
                        each.WriteTo(writing);
                    }
                }

                writing.WriteEndObject();
            }

            writing.WriteEndObject();
        }

        return (Encoding.UTF8.GetString(text.ToArray()), files);
    }

    /// <summary>
    /// The look a file's text describes, every file named where it is in the
    /// folder it was unpacked into, or why it will not be used.
    /// </summary>
    /// <param name="text">What <see cref="TextName"/> holds.</param>
    /// <param name="folder">Where the look was unpacked.</param>
    /// <param name="sizeOf">How big a file is, or null when it is not there.</param>
    public static Outcome<AKeptLook> Read(string text, string folder, Func<string, long?> sizeOf)
    {
        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(text.TrimStart((char)0xFEFF));
        }
        catch (JsonException)
        {
            return NotALook("It could not be read.");
        }

        using (document)
        {
            JsonElement root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("kind", out JsonElement kind)
                || kind.ValueKind != JsonValueKind.String
                || !string.Equals(kind.GetString(), "look", StringComparison.OrdinalIgnoreCase))
            {
                return NotALook("It does not say it is one.");
            }

            if (root.TryGetProperty("format", out JsonElement format)
                && (format.ValueKind != JsonValueKind.Number || !format.TryGetDouble(out double version) || version > Format))
            {
                return new Refusal(
                    "That look was made by a newer DiscWright",
                    "It was written in a way this DiscWright does not know yet. A newer DiscWright opens it.");
            }

            MenuDesign? design = null;

            if (root.TryGetProperty("design", out JsonElement arranged) && arranged.ValueKind != JsonValueKind.Null)
            {
                switch (ATemplateFile.Read(arranged, folder, sizeOf))
                {
                    case Outcome<MenuDesign>.No no:
                        return no.Refusal;

                    case Outcome<MenuDesign>.Ok ok:
                        design = ok.Value.OrNothingWhenPlain();
                        break;
                }
            }

            string? background = null, font = null;

            if (Text(root, "background") is string picture)
            {
                if (!MovingBackgroundOrPicture(picture))
                {
                    return NamesWhatItMayNot(picture);
                }

                if (TooBigOrGone(folder, picture, MostABackgroundWeighs, sizeOf) is Refusal refused)
                {
                    return refused;
                }

                background = APath.Combine(folder, picture);
            }

            if (Text(root, "fontFile") is string fontFile)
            {
                if (!AFontBeside(fontFile))
                {
                    return NamesWhatItMayNot(fontFile);
                }

                if (TooBigOrGone(folder, fontFile, MostAFontWeighs, sizeOf) is Refusal refused)
                {
                    return refused;
                }

                font = APath.Combine(folder, fontFile);
            }

            string?[] sounds = new string?[3];

            foreach ((int which, string called, long most) in new[] { (0, "music", MostMusicWeighs), (1, "moveSound", MostASoundWeighs), (2, "pressSound", MostASoundWeighs) })
            {
                if (Text(root, called) is not string sound)
                {
                    continue;
                }

                if (!IsABareName(sound) || !SoundEndings.Contains(APath.GetExtension(sound).ToLowerInvariant()))
                {
                    return NamesWhatItMayNot(sound);
                }

                if (TooBigOrGone(folder, sound, most, sizeOf) is Refusal refused)
                {
                    return refused;
                }

                sounds[which] = APath.Combine(folder, sound);
            }

            string? installed = font is null && Text(root, "installedFont") is string name
                && name.Length is > 0 and <= 120 && name.IndexOfAny(['\\', '/', ':', '"', '<', '>', '\r', '\n']) < 0
                    ? name.Trim()
                    : null;

            return new AKeptLook(
                TheLookAsJson.Read(root),
                design,
                background,
                WaysToFit.Named(Text(root, "backgroundFit")) ?? BackgroundFit.Fill,
                background is null ? SolidColour.Tidied(Text(root, "backgroundColour")) : null,
                font,
                installed,
                background is null ? null : TheBackgroundWhole.FramedIn(root),
                background is null ? BackgroundFlip.None : FlipsInWords.Read(Text(root, "backgroundFlip")),
                sounds.Any(each => each is not null) ? new ALooksSounds(sounds[0], sounds[1], sounds[2]) : null);
        }
    }

    /// <summary>A name inside a look as a file may hold it: bare, and one the arranging page would take.</summary>
    public static bool IsABareName(string name) =>
        name.Length is > 0 and <= 124
        && name.IndexOfAny(['\\', '/', ':', '*', '?', '"', '<', '>', '|', '\'', '\r', '\n']) < 0
        && !name.Contains("..", StringComparison.Ordinal)
        && name.Trim() == name
        && name.TrimEnd('.') == name;

    /// <summary>The kinds of picture the window takes for a background, still or moving: its picker's own list.</summary>
    public static readonly IReadOnlyList<string> BackgroundEndings = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp"];

    private static bool MovingBackgroundOrPicture(string name) =>
        IsABareName(name) && BackgroundEndings.Contains(APath.GetExtension(name).ToLowerInvariant());

    private static bool AFontBeside(string name) =>
        IsABareName(name)
        && (name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".otf", StringComparison.OrdinalIgnoreCase));

    /// <summary>A file's own name, made one a look may hold.</summary>
    private static string ABareName(string name)
    {
        StringBuilder bare = new();

        foreach (char each in name)
        {
            bare.Append("\\/:*?\"<>|'\r\n".Contains(each, StringComparison.Ordinal) ? '_' : each);
        }

        string tidy = bare.ToString().Replace("..", "_", StringComparison.Ordinal).Trim();
        string ending = APath.GetExtension(tidy);
        string stem = APath.GetFileNameWithoutExtension(tidy);

        if (stem.Length == 0)
        {
            stem = "picture";
        }

        return (stem.Length > 100 ? stem[..100] : stem) + ending;
    }

    private static Refusal? TooBigOrGone(string folder, string name, long most, Func<string, long?> sizeOf) =>
        sizeOf(APath.Combine(folder, name)) switch
        {
            null => new Refusal("Part of that look is not there", "It names " + name + ", and it holds no file of that name."),
            long size when size > most => new Refusal("Part of that look is too big", name + " is bigger than a menu ever needs."),
            _ => null,
        };

    private static Refusal NamesWhatItMayNot(string name) =>
        new("That look names a file it may not",
            "Everything a look uses has to be inside it, and it names \"" + name + "\". Nothing was taken from it.");

    private static Refusal NotALook(string because) =>
        new("That is not a DiscWright look", because);

    private static string? Text(JsonElement holder, string name) =>
        holder.TryGetProperty(name, out JsonElement found) && found.ValueKind == JsonValueKind.String
            ? found.GetString()
            : null;
}
