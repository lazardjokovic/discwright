namespace DiscWright.Linux;

/// <summary>What can be found out about a folder only by trying.</summary>
internal static class AFolder
{
    /// <summary>
    /// Whether a file can be put there. Tried, because the rights alone do
    /// not say it: a whole drive can be read only.
    /// </summary>
    internal static bool TakesAFile(string folder)
    {
        try
        {
            using FileStream tried = new(
                Path.Combine(folder, ".DiscWright-" + Path.GetRandomFileName()),
                FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);

            return true;
        }
        catch (Exception cannot) when (cannot is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
