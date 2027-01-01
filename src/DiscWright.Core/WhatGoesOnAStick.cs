namespace DiscWright.Core;

/// <summary>One file to copy: which disc it is read from, and where it goes.</summary>
/// <param name="Disc">Which of the discs, from nought.</param>
/// <param name="File">The file on it.</param>
public sealed record OntoTheStick(int Disc, FileOnADisc File);

/// <summary>
/// What a copy to a USB stick puts on it, and why it may not be started.
/// </summary>
/// <remarks>
/// <para>
/// A set goes onto one stick, every disc into the same place, and its menu
/// finds them there. The discs of a set each carry the menu, the autorun and
/// the list of the set, and those of the first disc are taken: they belong
/// together, and a menu from one disc with a list from another would say it is
/// a disc it is not.
/// </para>
/// <para>
/// Everything that can stop a copy is asked before the first byte is written.
/// </para>
/// </remarks>
public static class WhatGoesOnAStick
{
    /// <summary>The most one file may be on FAT32: one byte under 4 GB.</summary>
    public const long TheMostOnFat32 = 4L * 1024 * 1024 * 1024 - 1;

    /// <summary>
    /// The files to copy, each once, in the order the discs hold them.
    /// </summary>
    /// <param name="discs">What each disc holds, in the order of the set.</param>
    /// <remarks>
    /// The list of checksums is left out of a set, because each disc's names
    /// its own files alone: see <see cref="TheListOf"/>.
    /// </remarks>
    public static IReadOnlyList<OntoTheStick> From(IReadOnlyList<IReadOnlyList<FileOnADisc>> discs)
    {
        HashSet<string> already = new(StringComparer.OrdinalIgnoreCase);
        List<OntoTheStick> all = [];

        for (int disc = 0; disc < discs.Count; disc++)
        {
            foreach (FileOnADisc file in discs[disc])
            {
                bool theList = discs.Count > 1
                    && file.RelativePath.Equals(ChecksumList.FileName, StringComparison.OrdinalIgnoreCase);

                if (!theList && already.Add(file.RelativePath.Replace('\\', '/')))
                {
                    all.Add(new OntoTheStick(disc, file));
                }
            }
        }

        return all;
    }

    /// <summary>
    /// The one list of checksums a set on a stick carries, put together from
    /// the discs' own, or null when a disc has none or names a file short.
    /// </summary>
    /// <param name="label">What the set is called.</param>
    /// <param name="files">What goes on the stick.</param>
    /// <param name="lists">The text of each disc's own list, or null where there is none.</param>
    public static string? TheListOf(string label, IReadOnlyList<OntoTheStick> files, IReadOnlyList<string?> lists)
    {
        if (lists.Count < 2 || lists.Any(list => list is null))
        {
            return null;
        }

        Dictionary<string, string>[] known =
        [
            .. lists.Select(list => ChecksumList.Read(list!)
                .GroupBy(entry => entry.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(same => same.Key, same => same.First().Sha256, StringComparer.OrdinalIgnoreCase))
        ];

        List<ChecksumEntry> all = [];

        foreach (OntoTheStick each in files)
        {
            string path = each.File.RelativePath.Replace('\\', '/');

            // Written after the lists it is about, so no disc's own names it.
            if (path.Equals(SetManifest.FileName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!known[each.Disc].TryGetValue(path, out string? sum))
            {
                return null;
            }

            all.Add(new ChecksumEntry(path, sum, each.File.Bytes));
        }

        return ChecksumList.For(label, all);
    }

    /// <summary>What sits at the top of the stick once it is done: files and folders, each once.</summary>
    public static IReadOnlyList<string> TheTopOf(IReadOnlyList<OntoTheStick> files) =>
        [.. files
            .Select(each => each.File.RelativePath.Split('/', '\\')[0])
            .Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>How much room those files take on that stick, each rounded up to what it gives a file.</summary>
    public static long RoomOn(Stick stick, IReadOnlyList<OntoTheStick> files)
    {
        long least = Math.Max(1, stick.Cluster);

        return files.Sum(each => (each.File.Bytes + least - 1) / least * least);
    }

    /// <summary>Why the copy may not be started, or null when it may.</summary>
    /// <param name="stick">Where it would go.</param>
    /// <param name="files">What would be copied.</param>
    /// <param name="alreadyThere">Which of <see cref="TheTopOf"/> are on the stick now.</param>
    public static Refusal? WhyNot(Stick stick, IReadOnlyList<OntoTheStick> files, IReadOnlyList<string> alreadyThere)
    {
        // First, because room does not matter on a stick that is in use.
        if (alreadyThere.Count > 0)
        {
            return Refusals.TheStickHasThatAlready(stick.Drive, alreadyThere);
        }

        if (stick.Format.StartsWith("FAT", StringComparison.OrdinalIgnoreCase)
            && files.Where(each => each.File.Bytes > TheMostOnFat32).MaxBy(each => each.File.Bytes) is OntoTheStick big)
        {
            return Refusals.AFileIsTooBigForFat(stick.Drive, APath.GetFileName(big.File.RelativePath), big.File.Bytes);
        }

        long needs = RoomOn(stick, files);

        return needs > stick.Free ? Refusals.TheStickIsTooFull(stick.Drive, needs, stick.Free) : null;
    }
}
