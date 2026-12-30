namespace DiscWright.Platform;

/// <summary>
/// Whether somebody ticked to be told of a new version as DiscWright opens.
/// </summary>
/// <remarks>
/// By the rules <see cref="ANoteAboutTheLook"/> set: one file per fact, under
/// the one DiscWright folder in local application data, nothing here throws,
/// and losing the file only turns the tick off again.
/// </remarks>
public sealed class ANoteOfBeingTold(string folder)
{
    /// <summary>What the file is called.</summary>
    public const string FileName = "tell-of-a-new-version.txt";

    /// <summary>Where the real program keeps it.</summary>
    public static ANoteOfBeingTold ForThisUser() =>
        new(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DiscWright"));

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
    public void Keep(string answer)
    {
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, FileName), answer);
        }
        catch (Exception cannotWrite) when (cannotWrite is IOException or UnauthorizedAccessException)
        {
            // The tick holds until the program closes, and is off the next
            // time, which is the quieter of the two ways to be wrong.
        }
    }
}
