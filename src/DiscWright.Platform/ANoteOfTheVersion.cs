namespace DiscWright.Platform;

/// <summary>
/// Which version of this program was opened last on this PC.
/// </summary>
/// <remarks>
/// By the rules <see cref="ANoteAboutTheLook"/> set: one file per fact, under
/// the one DiscWright folder in local application data, nothing here throws,
/// and losing the file loses nothing but having been told once.
/// </remarks>
public sealed class ANoteOfTheVersion(string folder)
{
    /// <summary>What the file is called.</summary>
    public const string FileName = "version-opened.txt";

    /// <summary>Where the real program keeps it.</summary>
    public static ANoteOfTheVersion ForThisUser() =>
        new(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DiscWright"));

    /// <summary>
    /// Whether this program left anything here before: a note of its own, or
    /// a log. Asked before the first line of today's log is written, because
    /// that line makes the folder.
    /// </summary>
    /// <param name="logs">Where this copy keeps its logs.</param>
    public bool AnythingWasHere(string logs) => Directory.Exists(folder) || Directory.Exists(logs);

    /// <summary>What was kept, or nothing at all.</summary>
    public string? Recalled()
    {
        try
        {
            string where = Path.Combine(folder, FileName);

            return File.Exists(where) ? File.ReadAllText(where) : null;
        }
        catch (Exception cannotRead) when (cannotRead is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Keeps this one, replacing the last.</summary>
    public void Keep(string version)
    {
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, FileName), version);
        }
        catch (Exception cannotWrite) when (cannotWrite is IOException or UnauthorizedAccessException)
        {
            // It is said again the next time, which harms nobody.
        }
    }
}
