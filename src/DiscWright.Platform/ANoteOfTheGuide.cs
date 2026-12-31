namespace DiscWright.Platform;

/// <summary>
/// How far the offer of the short guide got: made, or answered.
/// </summary>
/// <remarks>
/// By the rules <see cref="ANoteAboutTheLook"/> set: one file per fact, under
/// the one DiscWright folder in local application data, nothing here throws,
/// and losing the file only means it is not offered.
/// </remarks>
public sealed class ANoteOfTheGuide(string folder)
{
    /// <summary>What the file is called.</summary>
    public const string FileName = "guide.txt";

    /// <summary>Where the real program keeps it.</summary>
    public static ANoteOfTheGuide ForThisUser() =>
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
            // The line is gone until the program closes. Without a note
            // there is nothing to offer it by the next time.
        }
    }
}
