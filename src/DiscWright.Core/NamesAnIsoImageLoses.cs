namespace DiscWright.Core;

/// <summary>
/// The names an image does not keep when it is ISO 9660 with Joliet, which is
/// what a disc made on Linux is. Windows makes UDF, which holds any name.
/// </summary>
/// <remarks>
/// <para>
/// The program that writes the image cuts or changes such a name and says
/// nothing. A game that asks for the file by its name does not find it, and
/// that is met by somebody who has burned the disc already.
/// </para>
/// <para>
/// Both rules were measured on 2 January 2027 with images read in Windows 11.
/// Everything else Windows allows came back whole, emoji too.
/// </para>
/// </remarks>
public static class NamesAnIsoImageLoses
{
    /// <summary>
    /// The longest name that comes back whole. Files came back with one more,
    /// and one figure for files and folders is easier to act on.
    /// </summary>
    public const int Longest = 103;

    /// <summary>
    /// What stands before the number of a version in the names of ISO 9660.
    /// It is written as an underscore, and where it is written as it is,
    /// Windows leaves off what follows it.
    /// </summary>
    public const char BeforeAVersion = ';';

    /// <summary>What becomes of a name, for after it in a sentence, or nothing when it is kept.</summary>
    public static string? Why(string name) =>
        name.Contains(BeforeAVersion)
            ? $"has {BeforeAVersion} in its name, which an image made on this system cannot hold"
        : name.Length > Longest
            ? $"is {name.Length} characters long, and an image made on this system holds {Longest}"
        : null;
}
