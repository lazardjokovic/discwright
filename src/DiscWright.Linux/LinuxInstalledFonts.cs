using DiscWright.Core;

namespace DiscWright.Linux;

/// <summary>
/// The fonts installed on this computer, for everyone and for this user.
/// </summary>
/// <remarks>
/// <para>
/// Windows keeps a list of its fonts. On Linux a font is installed by being
/// in one of a few folders, so those are looked through and each file is
/// asked its name. Which of them a menu can wear, and in what order, is
/// <see cref="InstalledFonts"/>'s, as on Windows.
/// </para>
/// <para>
/// The folders are the ones every Linux desktop looks in. Somebody can add
/// others to the settings of their fonts, and a font there is chosen as a
/// file of one's own.
/// </para>
/// </remarks>
public sealed class LinuxInstalledFonts(IReadOnlyList<string> forThisUser, IReadOnlyList<string> forEveryone) : IInstalledFonts
{
    public LinuxInstalledFonts()
        : this(
            WhereLinuxKeepsThings.TheFontsOfThisUser(Environment.GetEnvironmentVariable),
            WhereLinuxKeepsThings.TheFontsOfEveryone(Environment.GetEnvironmentVariable))
    {
    }

    public IReadOnlyList<AnInstalledFont> List()
    {
        // A link to a folder that was looked through already is not looked
        // through again, or one that points back at its own folder would go
        // round and round.
        HashSet<string> lookedThrough = new(StringComparer.Ordinal);

        return InstalledFonts.From(
            [.. forThisUser.SelectMany(folder => In(folder, lookedThrough))],
            [.. forEveryone.SelectMany(folder => In(folder, lookedThrough))],
            "/");
    }

    private static List<(string Name, string File)> In(string folder, HashSet<string> lookedThrough)
    {
        List<(string Name, string File)> found = [];

        try
        {
            DirectoryInfo here = new(folder);

            if (!here.Exists || !lookedThrough.Add(ReallyAt(here)))
            {
                return found;
            }

            // One whose name begins with a dot is hidden, and the system
            // passes it over too.
            foreach (FileSystemInfo each in here.EnumerateFileSystemInfos().Where(each => each.Name[0] != '.').OrderBy(each => each.Name, StringComparer.Ordinal))
            {
                if (each is DirectoryInfo)
                {
                    found.AddRange(In(each.FullName, lookedThrough));
                }
                else if (each.Extension.ToUpperInvariant() is ".TTF" or ".OTF" && NameOf(each.FullName) is string name)
                {
                    found.Add((name, ReallyAt(each)));
                }
            }
        }
        catch (Exception cannotRead) when (cannotRead is IOException or UnauthorizedAccessException)
        {
            // A folder that cannot be read offers what was found before it
            // stopped, and the window still has a file of one's own.
        }

        return found;
    }

    /// <summary>Where a link leads, or where it is when it is none.</summary>
    private static string ReallyAt(FileSystemInfo each) =>
        each.ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? each.FullName;

    private static string? NameOf(string file)
    {
        try
        {
            using FileStream opened = File.OpenRead(file);

            return AFontForTheMenu.NameOf(opened);
        }
        catch (Exception cannotRead) when (cannotRead is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
