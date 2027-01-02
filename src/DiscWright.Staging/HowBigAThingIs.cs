using DiscWright.Core;

namespace DiscWright.Staging;

/// <summary>
/// How big a file or a folder is, for a screen that asks again on every key.
/// </summary>
public static class HowBigAThingIs
{
    /// <summary>
    /// How big a thing is, a folder answered once and then remembered.
    /// </summary>
    /// <remarks>
    /// The screen asks this again every time anything changes, which on a
    /// folder of extras means walking it on every keystroke. The sizes it asks
    /// about are of things somebody chose, so they do not move while the window
    /// is open, and the one that would be wrong is a file edited underneath us
    /// between choosing it and building: the build reads it again anyway.
    /// <para>
    /// A file is asked every time, which costs nothing. The images of a set
    /// are asked about here too, and one built again under the same name kept
    /// the size it had before: burning it said that a CD-R would do.
    /// </para>
    /// </remarks>
    public static Func<string, long> On(IFileSystem disk)
    {
        // By the name exactly as it is written: on Linux two folders that differ
        // only in their capitals are two. On Windows the worst of it is one
        // folder looked through twice.
        Dictionary<string, long> known = new(StringComparer.Ordinal);

        return path =>
        {
            if (known.TryGetValue(path, out long remembered))
            {
                return remembered;
            }

            long bytes = 0;

            try
            {
                if (OggAsAWave.AskedAbout(path) is string ogg)
                {
                    return SoundsOnDisk.HowBigAsAWave(ogg);
                }

                if (!disk.FolderExists(path))
                {
                    return new FileInfo(path).Length;
                }

                bytes = disk.List(path).Files.Sum(file => file.Bytes);
            }
            catch (IOException)
            {
                // A thing that has gone away since it was chosen counts as
                // nothing. The build will say so properly; a window must not
                // fall over while somebody is still typing.
            }
            catch (UnauthorizedAccessException)
            {
            }

            // Not one that is not there: it may be back.
            if (disk.FolderExists(path))
            {
                known[path] = bytes;
            }

            return bytes;
        };
    }
}
