using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// What a drop onto the list of games means, as folders.
/// </summary>
/// <remarks>
/// <para>
/// Asked for in discwright#98 as dragging GOG exes into the list. A game
/// here is a folder, so a dropped file means the folder it is in, which is
/// also the right reading of the likeliest drag of all: the setup exe
/// itself, pulled out of a Downloads window. A dropped folder means itself.
/// </para>
/// <para>
/// Pure, and in this project rather than behind the window, so the one
/// piece of judgement in a drop can be tested without one. Everything after
/// this list is the same road the Add a game button takes.
/// </para>
/// </remarks>
public static class WhatWasDropped
{
    /// <summary>
    /// The look among what was dropped, and everything else. A look is a file
    /// for the menu and never a game, so it does not stand for the folder it
    /// lies in, which is most often somebody's Downloads.
    /// </summary>
    /// <remarks>
    /// A menu wears one look, so of several the first is the one. The others
    /// are left out of the rest as well: they are no more games than it is.
    /// </remarks>
    /// <param name="dropped">Whatever Windows handed over, files and folders mixed.</param>
    /// <param name="isFolder">Whether a path is a folder, answered by the real disk.</param>
    public static (string? Look, IReadOnlyList<string> TheRest) ALookApart(IEnumerable<string> dropped, Func<string, bool> isFolder)
    {
        ILookup<bool, string> parts = dropped.ToLookup(each => IsALook(each) && !isFolder(each));

        return (parts[true].FirstOrDefault(), [.. parts[false]]);
    }

    /// <summary>
    /// Of what DiscWright was opened with, what the one that is open already
    /// is handed: folders and looks that are there, and no switch or stray file.
    /// </summary>
    public static IEnumerable<string> WorthHandingOver(IEnumerable<string> arguments, Func<string, bool> isFolder, Func<string, bool> isFile) =>
        arguments.Where(each => isFolder(each) || (IsALook(each) && isFile(each)));

    /// <summary>Whether a path has the ending a look kept as a file has.</summary>
    public static bool IsALook(string path) =>
        string.Equals(APath.GetExtension(path), ALookFile.Ending, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The folders a drop names, in the order dropped, each once. Two files
    /// out of the same folder are one folder, because they are one game and
    /// adding it twice is the mistake the list already refuses politely.
    /// </summary>
    /// <param name="dropped">Whatever Windows handed over, files and folders mixed.</param>
    /// <param name="isFolder">Whether a path is a folder, answered by the real disk.</param>
    public static IReadOnlyList<string> AsFolders(IEnumerable<string> dropped, Func<string, bool> isFolder) =>
        [.. Read(dropped, isFolder).Select(each => each.Folder)];

    /// <summary>
    /// The folders a drop names, as <see cref="AsFolders"/> does, each with
    /// the files in it that were dropped when only those were meant.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>A program means its game; anything else means itself.</strong>
    /// A setup exe, a bin part of one or the exe that starts a game of files
    /// all need the folder around them, so they still mean the folder, whole.
    /// A text file, a picture or a PDF does not. Dragging one note off the
    /// desktop put the whole desktop on, hundreds of files ticked, and the
    /// window slowed to a crawl under them. xniwo, discwright#98, 12 December
    /// 2026. Now the folder still arrives, so the file has somewhere to be
    /// and everything else in it is one tick away, but only what was dropped
    /// is ticked.
    /// </para>
    /// <para>
    /// A folder dropped as itself is whole, even when files out of it were
    /// dropped beside it: the folder is the bigger ask.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<ADroppedFolder> Read(IEnumerable<string> dropped, Func<string, bool> isFolder)
    {
        List<string> folders = [];
        HashSet<string> once = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> whole = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, List<string>> onlyThese = new(StringComparer.OrdinalIgnoreCase);

        foreach (string each in dropped)
        {
            bool aFolder = isFolder(each);
            string folder = aFolder
                ? each
                : APath.GetDirectoryName(each) ?? string.Empty;

            // A file with no folder part is a name like "setup.exe" alone,
            // which points nowhere a game could be.
            if (folder.Length == 0)
            {
                continue;
            }

            if (once.Add(folder))
            {
                folders.Add(folder);
            }

            if (aFolder || MeansItsGame(each))
            {
                whole.Add(folder);
            }
            else
            {
                if (!onlyThese.TryGetValue(folder, out List<string>? files))
                {
                    onlyThese[folder] = files = [];
                }

                files.Add(APath.GetFileName(each));
            }
        }

        return
        [
            .. folders.Select(folder => new ADroppedFolder(
                folder,
                whole.Contains(folder) ? null : onlyThese[folder]))
        ];
    }

    /// <summary>
    /// Whether a dropped file is a way of pointing at the game around it:
    /// something that runs, or a part of a GOG installer.
    /// </summary>
    private static bool MeansItsGame(string file)
    {
        string name = APath.GetFileName(file);

        return name.StartsWith("setup_", StringComparison.OrdinalIgnoreCase)
            || Programs.Contains(APath.GetExtension(name));
    }

    private static readonly HashSet<string> Programs = new(
        [".exe", ".msi", ".com", ".bat", ".cmd"],
        StringComparer.OrdinalIgnoreCase);
}

/// <summary>A folder a drop names.</summary>
/// <param name="Folder">The folder, as dropped or as the dropped files' own.</param>
/// <param name="OnlyThese">
/// The names of the files in it that were dropped, when only they were meant,
/// or nothing when the folder is meant whole.
/// </param>
public sealed record ADroppedFolder(string Folder, IReadOnlyList<string>? OnlyThese);
