using DiscWright.Core;

namespace DiscWright.Platform;

/// <summary>
/// Where the sixteen colours kept in Windows' colour dialog are written
/// down, so they are there the next time the program is started.
/// </summary>
/// <remarks>
/// <para>
/// By the rules <see cref="ANoteAboutTheLook"/> set: one file per fact,
/// under the one DiscWright folder in local application data, and losing
/// the file loses nothing but a preference. See
/// <see cref="TheColoursSomebodyKept"/> for what is in it and who asked.
/// </para>
/// <para>
/// Nothing here throws. A machine where the folder cannot be written still
/// gets a colour dialog that works and forgets, as it did before.
/// </para>
/// </remarks>
public sealed class ANoteOfTheColoursKept(string folder)
{
    /// <summary>What the file is called.</summary>
    public const string FileName = "colours-kept.txt";

    /// <summary>Where the real program keeps it.</summary>
    public static ANoteOfTheColoursKept ForThisUser() =>
        new(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DiscWright"));

    /// <summary>The sixteen that were kept, or sixteen whites.</summary>
    public IReadOnlyList<int> Recalled()
    {
        try
        {
            string where = Path.Combine(folder, FileName);

            return TheColoursSomebodyKept.Read(File.Exists(where) ? File.ReadAllText(where) : null);
        }
        catch (Exception cannotRead) when (cannotRead is IOException or UnauthorizedAccessException)
        {
            return TheColoursSomebodyKept.NoneYet;
        }
    }

    /// <summary>Keeps these sixteen, replacing the last.</summary>
    public void Keep(IReadOnlyList<int> colours)
    {
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, FileName), TheColoursSomebodyKept.Written(colours));
        }
        catch (Exception cannotWrite) when (cannotWrite is IOException or UnauthorizedAccessException)
        {
            // Colours that cannot be written down are still there until the
            // program closes. Nothing else turns on it.
        }
    }
}
