namespace DiscWright.Core;

/// <summary>
/// The names in a folder that Windows could not open, or could not tell apart.
/// </summary>
/// <remarks>
/// <para>
/// A disc is read on Windows, whoever built it. A Linux folder can hold names
/// that do not open there: a question mark, a file called <c>con.txt</c>, and
/// <c>Readme.txt</c> beside <c>README.TXT</c>. The disc would build and burn,
/// and the file would be missing when somebody wanted it.
/// </para>
/// <para>
/// So they are said before anything is written. Nothing is renamed by itself:
/// a game asks for its files by the names they have.
/// </para>
/// </remarks>
public static class NamesWindowsCannotOpen
{
    /// <summary>
    /// Names Windows keeps for devices, with or without an extension: a file
    /// called CON.txt is a file on Linux and the console on Windows.
    /// </summary>
    private static readonly HashSet<string> Devices = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    /// <summary>
    /// Everything wrong with the names of these files and of the folders they
    /// sit in, each as a sentence naming the file.
    /// </summary>
    /// <remarks>
    /// Paths are relative to one folder, with either slash. A folder is looked
    /// at once however many files are under it, and the answer comes back in
    /// the order of the paths, so two runs say the same thing.
    /// </remarks>
    /// <param name="relativePaths">The files, as they lie in the folder.</param>
    /// <param name="alsoWrong">What else is wrong with one name, for an image that does not hold them all.</param>
    public static IReadOnlyList<ANameThatWillNotDo> In(IEnumerable<string> relativePaths, Func<string, string?>? alsoWrong = null)
    {
        List<ANameThatWillNotDo> wrong = [];
        HashSet<string> looked = new(StringComparer.Ordinal);

        // Every path met, as Windows compares them, with the way it was
        // spelled first. A second spelling is a second file on Linux only.
        Dictionary<string, string> spelled = new(StringComparer.OrdinalIgnoreCase);

        foreach (string path in relativePaths.Order(StringComparer.Ordinal))
        {
            string here = string.Empty;

            foreach (string name in path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries))
            {
                string within = here;
                here = within.Length == 0 ? name : within + '\\' + name;

                if (!looked.Add(here))
                {
                    continue;
                }

                wrong.AddRange(WrongWith(name).Select(why => new ANameThatWillNotDo(here, why)));

                if (alsoWrong?.Invoke(name) is string also)
                {
                    wrong.Add(new ANameThatWillNotDo(here, also));
                }

                // Told once, at the piece that differs: what is inside two
                // folders called Data and DATA differs because they do.
                if (!spelled.TryAdd(here, here)
                    && spelled[here] is string other
                    && APath.GetFileName(other) != name)
                {
                    wrong.Add(new ANameThatWillNotDo(
                        here,
                        $"differs from {APath.GetFileName(other)} only in capitals, and to Windows they are one"));
                }
            }
        }

        return wrong;
    }

    private static IEnumerable<string> WrongWith(string name)
    {
        string[] forbidden =
        [
            .. name.Where(WindowsFileNames.WillNotHave.Contains)
                .Order()
                .Select(each => each < ' ' ? "a control character" : each.ToString())
                .Distinct()
        ];

        if (forbidden.Length > 0)
        {
            yield return $"has {string.Join(" ", forbidden)} in its name, which Windows does not allow";
        }

        string beforeTheDot = name.Split('.')[0].TrimEnd(' ');

        if (Devices.Contains(beforeTheDot))
        {
            yield return $"is a name Windows keeps for a device, {beforeTheDot.ToUpperInvariant()}";
        }

        if (name[^1] is '.' or ' ')
        {
            yield return $"ends with a {(name[^1] == '.' ? "dot" : "space")}, which Windows drops";
        }
    }
}

/// <summary>One name that would not do on a disc, and why.</summary>
public sealed record ANameThatWillNotDo(string RelativePath, string Why)
{
    public override string ToString() => RelativePath + " " + Why + ".";
}
