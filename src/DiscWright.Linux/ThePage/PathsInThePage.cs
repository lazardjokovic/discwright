using System.Text.RegularExpressions;

namespace DiscWright.Linux.ThePage;

/// <summary>
/// What a file of this computer is called in the page a menu is arranged in,
/// and back again.
/// </summary>
/// <remarks>
/// <para>
/// The page is the same one Windows gets, and it knows a file of somebody's
/// own by its drive or by the computer it is on. So <c>/home/me/a.png</c>
/// goes in as <c>\\linux\home\me\a.png</c>, a file on a computer called
/// linux, and everything the page does with names holds as it is.
/// </para>
/// <para>
/// Not a drive letter, though that would do as well: a design that came from
/// Windows may name a real Z:, and would then be written back as a file of
/// this computer.
/// </para>
/// </remarks>
public static partial class PathsInThePage
{
    private const string ThisComputer = @"\\linux\";

    /// <summary>The same inside quotes, where each stroke is written twice.</summary>
    private const string ThisComputerWritten = @"\\\\linux\\";

    /// <summary>A path of this computer as the page knows it. Anything else as it is.</summary>
    public static string Into(string path) =>
        path.StartsWith('/') ? ThisComputer + path[1..].Replace('/', '\\') : path;

    /// <summary>And back. Anything the page did not get from here as it is.</summary>
    public static string OutOf(string said) =>
        said.StartsWith(ThisComputer, StringComparison.OrdinalIgnoreCase)
            ? '/' + said[ThisComputer.Length..].Replace('\\', '/')
            : said;

    /// <summary>
    /// A text on its way into the page: a design, the page itself, or a note
    /// that is nothing but a path, with or without the end of its line.
    /// </summary>
    /// <remarks>
    /// Only the names a design has for a file, because a menu's own words may
    /// begin with a stroke as well.
    /// </remarks>
    public static string TextInto(string text) =>
        IsNothingButAPath(text.TrimEnd('\r', '\n'), "/")
            ? Into(text)
            : AFileNamed().Replace(text, found => found.Groups[1].Value + ThisComputerWritten + found.Groups[2].Value[1..].Replace("/", @"\\", StringComparison.Ordinal));

    /// <summary>A text the page wrote, with this computer's own paths in it again.</summary>
    public static string TextOutOf(string text) =>
        IsNothingButAPath(text.TrimEnd('\r', '\n'), ThisComputer)
            ? OutOf(text)
            : ALinuxFile().Replace(text, found => '/' + found.Groups[1].Value.Replace(@"\\", "/", StringComparison.Ordinal));

    private static bool IsNothingButAPath(string text, string begins) =>
        text.StartsWith(begins, StringComparison.OrdinalIgnoreCase) && !text.Contains('\n') && !text.StartsWith("//", StringComparison.Ordinal);

    // Quoted in a file, and not in the page, which the app writes as a script.
    // A backslash in it writes a letter, as in "a \x26 b.png", and stays as it
    // is: only what parts the folders is turned.
    [GeneratedRegex("""(\b(?:border|video|picture|pictureLit|pictureOff|file)"?\s*:\s*")(/(?:[^"\\]|\\.)*)(?=")""")]
    private static partial Regex AFileNamed();

    [GeneratedRegex("""(?<=")\\\\\\\\linux\\\\((?:[^"\\]|\\.)*)(?=")""", RegexOptions.IgnoreCase)]
    private static partial Regex ALinuxFile();
}
