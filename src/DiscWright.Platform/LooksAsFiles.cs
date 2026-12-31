using System.IO.Compression;
using System.Text;

using DiscWright.Core;
using DiscWright.Core.Video;

namespace DiscWright.Platform;

/// <summary>
/// A look kept as a file, a zip only DiscWright opens: written from a look,
/// and unpacked into a folder of the app's own to be used.
/// </summary>
/// <remarks>
/// <para>
/// A look is made to be passed around, so the one being opened is likely a
/// stranger's. Nothing in it is taken as it comes: only files its text names
/// are unpacked, only under bare names, only up to the size each may be, and
/// every picture is written again from its pixels before anything shows it.
/// A moving background is the one picture kept as it is, because writing it
/// again would keep one picture of it; it is still only taken when this app's
/// own reader finds it moves, and the menu is only ever given the still
/// pictures the build writes from it.
/// </para>
/// <para>
/// Windows never unpacks it. Its ending is not .zip, and nothing registers
/// it with Explorer, so a double-click does not open it in anything that
/// would run what is inside.
/// </para>
/// </remarks>
public sealed class LooksAsFiles(IImages pictures) : ILooksAsFiles
{
    /// <summary>
    /// Where each look used is unpacked, one folder per use, beside the app's
    /// other notes. It stays, because a project wearing the look names its
    /// files there.
    /// </summary>
    public static string WhereLooksAreUsed =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiscWright", "Looks");

    /// <summary>The most the text of a look may weigh: far more than any look writes.</summary>
    public const long MostTheTextWeighs = 1024 * 1024;

    /// <summary>
    /// The look written to a file, or why it was not: a picture of it that
    /// will not open as one is said rather than carried.
    /// </summary>
    public Refusal? Keep(AKeptLook look, string file)
    {
        (string text, IReadOnlyList<(string Inside, string From)> files) = ALookFile.Write(look);
        string writing = file + ".writing";

        try
        {
            using (FileStream stream = new(writing, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            using (ZipArchive zip = new(stream, ZipArchiveMode.Create))
            {
                using (Stream entry = zip.CreateEntry(ALookFile.TextName).Open())
                {
                    entry.Write(new UTF8Encoding(false).GetBytes(text));
                }

                string scratch = Directory.CreateTempSubdirectory("dwlook").FullName;

                try
                {
                    foreach ((string inside, string from) in files)
                    {
                        if (!File.Exists(from))
                        {
                            return new Refusal("A file of that look is not there any more", from + " has gone, so the look was not kept.");
                        }

                        string carried = Path.Combine(scratch, inside);

                        if (IsAFont(inside) || IsASound(inside) || (MayMove(inside, IsTheBackground(inside)) && pictures.MotionOf(from) is not null))
                        {
                            File.Copy(from, carried);
                        }
                        else if (AVideoForTheMenu.IsOne(inside))
                        {
                            if (WhyNotThisVideo(from, carried) is string why)
                            {
                                return new Refusal("The video of that look cannot be played by the menu", why + ", so the look was not kept.");
                            }
                        }
                        else if (!pictures.WriteAgain(from, carried) || !File.Exists(carried))
                        {
                            return new Refusal("A picture of that look would not open", from + " could not be read as a picture, so the look was not kept.");
                        }

                        zip.CreateEntryFromFile(carried, inside, CompressionLevel.Optimal);
                    }
                }
                finally
                {
                    Directory.Delete(scratch, recursive: true);
                }
            }

            File.Move(writing, file, overwrite: true);

            return null;
        }
        finally
        {
            if (File.Exists(writing))
            {
                File.Delete(writing);
            }
        }
    }

    /// <summary>
    /// The look a file holds, unpacked into a folder that did not exist and
    /// named where it is there, or why it will not be used. Nothing is left in
    /// the folder when it is refused.
    /// </summary>
    public Outcome<AKeptLook> Use(string file, string into)
    {
        try
        {
            using ZipArchive zip = ZipFile.OpenRead(file);

            return Unpacked(zip, into);
        }
        catch (InvalidDataException)
        {
            return NotALook();
        }
        catch (Exception cannot) when (cannot is IOException or UnauthorizedAccessException)
        {
            // Held by another program, not this person's to read, or no room
            // left to unpack it in. A look opens with a double click now, and
            // this was the box that says DiscWright stopped.
            return new Refusal("That look could not be opened", cannot.Message);
        }
    }

    private Outcome<AKeptLook> Unpacked(ZipArchive zip, string into)
    {
        if (zip.Entries.Count > ALookFile.MostFiles + 1)
        {
            return new Refusal("That look holds far more than a look does", "It holds " + zip.Entries.Count + " files, and a look needs a handful.");
        }

        // Only what sits at the top under a bare name is anything at all; a
        // file in a folder inside, or under a name that goes somewhere, is not
        // there as far as the look is concerned.
        Dictionary<string, ZipArchiveEntry> named = new(StringComparer.OrdinalIgnoreCase);

        foreach (ZipArchiveEntry entry in zip.Entries)
        {
            if (entry.FullName == entry.Name && ALookFile.IsABareName(entry.Name))
            {
                named.TryAdd(entry.Name, entry);
            }
        }

        if (!named.TryGetValue(ALookFile.TextName, out ZipArchiveEntry? heart) || heart.Length > MostTheTextWeighs)
        {
            return NotALook();
        }

        string text;

        using (StreamReader reader = new(heart.Open(), Encoding.UTF8))
        {
            text = reader.ReadToEnd();
        }

        Outcome<AKeptLook> read = ALookFile.Read(
            text, into, path => named.TryGetValue(Path.GetFileName(path), out ZipArchiveEntry? entry) ? entry.Length : null);

        if (read is not Outcome<AKeptLook>.Ok { Value: AKeptLook look })
        {
            return read;
        }

        Directory.CreateDirectory(into);

        try
        {
            foreach (string path in TheFilesOf(look))
            {
                ZipArchiveEntry entry = named[Path.GetFileName(path)];
                string unpacked = path + ".unpacked";

                if (!APartInAZip.TakeOut(entry, unpacked))
                {
                    return Refused(into, new Refusal("Part of that look is not what it says", entry.Name + " is bigger inside than it says it is."));
                }

                if (IsASound(path) && !IsTheSoundItSays(unpacked))
                {
                    return Refused(into, new Refusal("A sound of that look is not one", entry.Name + " is not the kind of sound its name says, so nothing of the look was used."));
                }

                if (IsAFont(path) || IsASound(path) || (MayMove(path, path == look.Background) && pictures.MotionOf(unpacked) is not null))
                {
                    File.Move(unpacked, path);
                }
                else if (AVideoForTheMenu.IsOne(path))
                {
                    string? why = WhyNotThisVideo(unpacked, path);

                    File.Delete(unpacked);

                    if (why is not null)
                    {
                        return Refused(into, new Refusal("The video of that look cannot be played by the menu", why + ", so nothing of the look was used."));
                    }
                }
                else
                {
                    bool written = pictures.WriteAgain(unpacked, path) && File.Exists(path);

                    File.Delete(unpacked);

                    if (!written)
                    {
                        return Refused(into, new Refusal("A picture of that look would not open", entry.Name + " could not be read as a picture, so nothing of the look was used."));
                    }
                }
            }
        }
        catch
        {
            APartInAZip.TakeAway(into);
            throw;
        }

        return look;
    }

    /// <summary>Every file a look uses, each once.</summary>
    private static IEnumerable<string> TheFilesOf(AKeptLook look) =>
        new[] { look.Background, look.FontFile }
            .Concat(look.Sounds?.Files ?? [])
            .Concat(look.Design?.Files ?? [])
            .Where(path => path is not null)
            .Select(path => path!)
            .Distinct(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// A video written again with its pictures and nothing else, or why the
    /// menu could not play it. The file may be a stranger's, as a picture is.
    /// </summary>
    internal static string? WhyNotThisVideo(string video, string onto)
    {
        try
        {
            using FileStream held = File.OpenRead(video);
            using FileStream written = new(onto, FileMode.Create, FileAccess.Write, FileShare.None);

            AVideoForTheMenu.Write(held, written);

            return null;
        }
        catch (InvalidDataException no)
        {
            File.Delete(onto);

            return no.Message;
        }
    }

    private static bool IsASound(string name) =>
        ALookFile.SoundEndings.Contains(Path.GetExtension(name).ToLowerInvariant());

    /// <summary>
    /// Whether a sound begins as one of the kinds a look may bring. The menu's
    /// player goes by what a file holds and not by its name, so a Windows
    /// Media file called .mp3, which may hold addresses it opens by itself,
    /// would be played as what it is.
    /// </summary>
    private static bool IsTheSoundItSays(string path)
    {
        Span<byte> head = stackalloc byte[35];
        head.Clear();

        using (FileStream held = File.OpenRead(path))
        {
            held.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
        }

        return head.StartsWith("ID3"u8)
            || head.StartsWith("fLaC"u8)
            || (head.StartsWith("RIFF"u8) && head[8..].StartsWith("WAVE"u8))
            || head[4..].StartsWith("ftyp"u8)
            || (head.StartsWith("OggS"u8) && head[28..].SequenceEqual("\u0001vorbis"u8))
            || (head[0] == 0xFF && (head[1] & 0xE0) == 0xE0);
    }

    private static bool IsAFont(string name) =>
        name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".otf", StringComparison.OrdinalIgnoreCase);

    private static bool IsTheBackground(string inside) =>
        inside.StartsWith("background.", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether a file of a look is carried as it is when it moves, rather
    /// than written again, which keeps only its first picture: the
    /// background, and any WebP of the menu's design. Each is written again
    /// before any engine shows it, a background as the disc is made and a
    /// design's picture by the page's check and the step that puts it on.
    /// </summary>
    /// <remarks>
    /// A design's animated GIF is written again whole already. Its WebP
    /// cannot be, since nothing here writes WebP: xniwo, discwright#98,
    /// 20 December 2026, who asked for WebP in Add a picture.
    /// </remarks>
    private static bool MayMove(string file, bool isTheBackground) =>
        isTheBackground || file.EndsWith(".webp", StringComparison.OrdinalIgnoreCase);

    private static Outcome<AKeptLook> Refused(string into, Refusal why)
    {
        APartInAZip.TakeAway(into);

        return why;
    }

    private static Refusal NotALook() =>
        new("That is not a DiscWright look", "It could not be opened as one.");
}
