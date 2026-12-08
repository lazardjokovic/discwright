namespace DiscWright.Core;

/// <summary>
/// Which font the menu wears, in a line, when there are three places a font
/// can be chosen and two of them fill the third.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 8 December 2026: "it might not always be clear to a
/// user what one has been chosen from a menu, since more than one font type
/// and a font path can show on screen at the same time", and he asked for
/// "a way to show what font is active (or with a message somewhere stating
/// the exact font in use ...)".
/// </para>
/// <para>
/// A font of one's own, picked as a file or from the installed ones, is
/// what the menu wears, and the face from the list is what a PC too old to
/// load the file wears in its place. With no file it is the face from the
/// list and nothing else. The line says which, by name: the installed
/// font's name where the file is one of them, the file's own name where it
/// is not.
/// </para>
/// </remarks>
public static class WhichFontTheMenuWears
{
    /// <summary>The line.</summary>
    /// <param name="fromTheList">The face chosen in the list, as the list words it.</param>
    /// <param name="file">The font file of one's own, or nothing.</param>
    /// <param name="installedAs">What the installed font in that file is called, or nothing when it is not one of them.</param>
    public static string InWords(string fromTheList, string? file, string? installedAs)
    {
        if (string.IsNullOrWhiteSpace(file))
        {
            return $"The menu wears {fromTheList}.";
        }

        string name = string.IsNullOrWhiteSpace(installedAs) ? TheFilesName(file) : installedAs.Trim();

        return $"The menu wears {name}, the font of your own. A PC too old to load it wears {fromTheList}.";
    }

    /// <summary>The last part of a path, whichever way its strokes lean, and the whole of it when there is no such part.</summary>
    private static string TheFilesName(string file)
    {
        string tidied = file.Trim().TrimEnd('\\', '/');
        int at = tidied.LastIndexOfAny(['\\', '/']);
        string name = at >= 0 ? tidied[(at + 1)..] : tidied;

        return name.Length > 0 ? name : file.Trim();
    }
}
