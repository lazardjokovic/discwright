namespace DiscWright.Core;

/// <summary>One font installed on this machine, as the list of them offers it.</summary>
/// <param name="Name">What Windows calls it, without "(TrueType)" after it.</param>
/// <param name="Path">The file it is in.</param>
/// <param name="ForThisUserOnly">
/// Installed by this user for themselves, rather than for everyone, which is
/// where a font somebody went and got for themselves usually is.
/// </param>
public sealed record AnInstalledFont(string Name, string Path, bool ForThisUserOnly)
{
    /// <summary>What a list shows when it is given no template.</summary>
    public override string ToString() => Name;
}

/// <summary>The fonts installed on this machine.</summary>
/// <remarks>
/// A port, because the list is the machine's. What is done with what it
/// says is <see cref="InstalledFonts"/>'s, which a test can hold without one.
/// </remarks>
public interface IInstalledFonts
{
    /// <summary>The fonts a menu can wear, for the list.</summary>
    IReadOnlyList<AnInstalledFont> List();
}

/// <summary>
/// The fonts installed on this machine that a disc's menu can wear.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, discwright#98, 26 November 2026: "When choosing font ... perhaps
/// this list or next to it could have an option to select from installed
/// system fonts. This would prevent someone who has a system font they wish
/// to use having to download and select it externally."
/// </para>
/// <para>
/// What Windows lists is a name for each font and the file it is in: the
/// file alone for one installed for everyone, which is in Windows' own
/// Fonts folder, and the whole path for one installed for one user. Only a
/// TrueType or OpenType file holding one font is offered, which is what
/// <see cref="AFontForTheMenu"/> can put on a disc. A collection holds
/// several fonts in one file, and the screen fonts of Windows 3.1 are
/// pictures of letters at a few sizes; neither is.
/// </para>
/// <para>
/// The fonts this user installed for themselves come first: Windows' own
/// fill the list after them, and are the ones least likely to be anybody's
/// to give away on a disc.
/// </para>
/// <para>
/// Only a font whose file is there is offered. xniwo, discwright#98, 8
/// December 2026: "I received a font related error in settings, to one
/// which I don't seem to have installed in the control panel". Windows went
/// on listing codicon-0.0.36.ttf after the file had gone, the list offered
/// it, and choosing it could only ever say that it could not be read.
/// </para>
/// </remarks>
public static class InstalledFonts
{
    private static readonly string[] WhatWindowsAddsToAName = ["(TrueType)", "(OpenType)"];

    /// <summary>The fonts a menu can wear, from what Windows lists of them.</summary>
    /// <param name="forThisUser">This user's own, as name and file.</param>
    /// <param name="forEveryone">Everyone's, as name and file.</param>
    /// <param name="windowsFonts">The folder a file named without one is in.</param>
    /// <param name="isThere">Whether a file is there, or nothing to take Windows' word for it.</param>
    public static IReadOnlyList<AnInstalledFont> From(
        IEnumerable<(string Name, string File)> forThisUser,
        IEnumerable<(string Name, string File)> forEveryone,
        string windowsFonts,
        Func<string, bool>? isThere = null)
    {
        List<AnInstalledFont> fonts = [];
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);

        foreach ((IEnumerable<(string Name, string File)> listed, bool own) in new[] { (forThisUser, true), (forEveryone, false) })
        {
            List<AnInstalledFont> these = [];

            foreach ((string name, string file) in listed)
            {
                string tidied = Tidied(name);
                string where = (file ?? string.Empty).Trim();

                if (tidied.Length == 0 || !OneFontInAFile(where))
                {
                    continue;
                }

                string path = APath.IsPathRooted(where) ? where : APath.Combine(windowsFonts, where);

                if (isThere is not null && !isThere(path))
                {
                    continue;
                }

                // The same file listed twice is offered once, as the user's
                // own when it is listed there.
                if (seen.Add(path))
                {
                    these.Add(new AnInstalledFont(tidied, path, own));
                }
            }

            fonts.AddRange(these.OrderBy(each => each.Name, StringComparer.OrdinalIgnoreCase));
        }

        return fonts;
    }

    /// <summary>A name as the list shows it: without what Windows adds to it.</summary>
    private static string Tidied(string? name)
    {
        string tidied = (name ?? string.Empty).Trim();

        foreach (string added in WhatWindowsAddsToAName)
        {
            if (tidied.EndsWith(added, StringComparison.OrdinalIgnoreCase))
            {
                tidied = tidied[..^added.Length].TrimEnd();
            }
        }

        return tidied;
    }

    private static bool OneFontInAFile(string file) =>
        file.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)
        || file.EndsWith(".otf", StringComparison.OrdinalIgnoreCase);
}
