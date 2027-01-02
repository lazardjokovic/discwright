using System.IO.Compression;

using DiscWright.Core;

namespace DiscWright.Machine;

/// <summary>
/// A part of a menu, or a whole one, that came as a ZIP: taken out into a
/// folder of the app's own, so the arranging page can use it as it uses a
/// part's file, without anybody unpacking it first.
/// </summary>
/// <remarks>
/// <para>
/// A part is a folder, one small file and its pictures, and a folder cannot
/// be sent to anybody or taken from a website as it is. So it arrives as a
/// ZIP, and "unpack it first, then find the file inside" was two more steps
/// than somebody who only wants the border should need.
/// </para>
/// <para>
/// It is a stranger's. Nothing in it is taken as it comes: only the one file
/// that says what the part is, and pictures lying beside that file under bare
/// names, each no bigger than a picture may be and no bigger than it says it
/// is. No name inside chooses where anything goes. The pictures are kept as
/// they were given, exactly as a part unpacked by hand has them, because
/// neither the page nor a disc ever shows one before it is written again: see
/// <see cref="PicturesThePageAsksFor"/>.
/// </para>
/// <para>
/// The folder stays, because the project that wears the part names its
/// pictures there.
/// </para>
/// </remarks>
public static class APartInAZip
{
    /// <summary>The ending such a file has.</summary>
    public const string Ending = ".zip";

    /// <summary>The most the file that says what the part is may weigh: far more than any writes.</summary>
    private const long MostTheTextWeighs = 1024 * 1024;

    /// <summary>The most all of a part's pictures may weigh together.</summary>
    private const long MostItWeighs = 400L * 1024 * 1024;

    /// <summary>The part's own file, taken out beside the looks that were, or why it was not.</summary>
    public static Outcome<string> Unpacked(string zip) =>
        Unpack(zip, Path.Combine(LooksAsFiles.WhereLooksAreUsed, Guid.NewGuid().ToString("N")[..12]));

    /// <summary>The same into a folder that is not there yet. Nothing is left of it when the ZIP is refused.</summary>
    public static Outcome<string> Unpack(string zip, string into)
    {
        try
        {
            using ZipArchive holds = ZipFile.OpenRead(zip);

            return TakenOutOf(holds, into);
        }
        catch (Exception damaged) when (damaged is InvalidDataException or NotSupportedException)
        {
            TakeAway(into);

            return new Refusal("That ZIP would not open", "It is damaged, or packed in a way DiscWright does not read.");
        }
        catch
        {
            TakeAway(into);
            throw;
        }
    }

    private static Outcome<string> TakenOutOf(ZipArchive holds, string into)
    {
        ZipArchiveEntry[] says = [.. holds.Entries.Where(each => IsBare(each, ".json"))];

        if (says.Length != 1)
        {
            return says.Length == 0
                ? new Refusal("There is no part of a menu in that ZIP", "A part has a small .json file that says what it is.")
                : new Refusal("That ZIP holds more than one part of a menu", "Unpack it and choose the one you want.");
        }

        string folder = FolderOf(says[0]);
        ZipArchiveEntry[] pictures =
        [
            .. holds.Entries
                .Where(each => FolderOf(each) == folder && IsBare(each) && ATemplateFile.IsAPictureBesideIt(NameOf(each)))
                .DistinctBy(NameOf, StringComparer.OrdinalIgnoreCase)
        ];

        if (says[0].Length > MostTheTextWeighs)
        {
            return new Refusal("There is no part of a menu in that ZIP", "The file that should say what it is weighs far too much.");
        }

        if (pictures.Length > ALookFile.MostFiles || pictures.Sum(each => each.Length) > MostItWeighs)
        {
            return new Refusal("That ZIP holds far more than a part of a menu does", "A part is a handful of pictures.");
        }

        if (pictures.FirstOrDefault(each => each.Length > ATemplateFile.MostAPictureWeighs) is ZipArchiveEntry big)
        {
            return new Refusal("A picture in that ZIP is too big for a menu", NameOf(big) + " weighs more than 200 MB.");
        }

        Directory.CreateDirectory(into);

        foreach (ZipArchiveEntry each in pictures.Prepend(says[0]))
        {
            if (!TakeOut(each, Path.Combine(into, NameOf(each))))
            {
                TakeAway(into);

                return new Refusal("Part of that ZIP is not what it says", NameOf(each) + " is bigger inside than it says it is.");
            }
        }

        return Path.Combine(into, NameOf(says[0]));
    }

    /// <summary>
    /// Whether an entry sits at the top or in one folder, under a name that
    /// goes nowhere. What a Mac adds to every ZIP it makes is in a folder of
    /// its own and starts with a dot, and is not there as far as this goes.
    /// </summary>
    private static bool IsBare(ZipArchiveEntry each, string? ending = null) =>
        ALookFile.IsABareName(NameOf(each))
        && NameOf(each)[0] != '.'
        && !FolderOf(each).Contains('/', StringComparison.Ordinal)
        && FolderOf(each) != "__MACOSX"
        && (ending is null || NameOf(each).EndsWith(ending, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Its name without the folder it is in. Some programs on Windows divide
    /// the two with a backslash, and .NET tells them apart only where the ZIP
    /// says that Windows made it.
    /// </summary>
    private static string NameOf(ZipArchiveEntry each) => each.Name[(each.Name.LastIndexOf('\\') + 1)..];

    private static string FolderOf(ZipArchiveEntry each)
    {
        string whole = each.FullName.Replace('\\', '/');
        int cut = whole.LastIndexOf('/');

        return cut < 0 ? string.Empty : whole[..cut];
    }

    /// <summary>One file out of the ZIP, and false as soon as it holds more than it says.</summary>
    public static bool TakeOut(ZipArchiveEntry entry, string to)
    {
        using Stream from = entry.Open();
        using FileStream writing = new(to, FileMode.CreateNew, FileAccess.Write);

        byte[] buffer = new byte[81920];
        long left = entry.Length;
        int read;

        while ((read = from.Read(buffer, 0, buffer.Length)) > 0)
        {
            left -= read;

            if (left < 0)
            {
                return false;
            }

            writing.Write(buffer, 0, read);
        }

        return true;
    }

    public static void TakeAway(string into)
    {
        try
        {
            if (Directory.Exists(into))
            {
                Directory.Delete(into, recursive: true);
            }
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }
}
