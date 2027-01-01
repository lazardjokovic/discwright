using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// For a path Windows can hold, <see cref="APath"/> says what Windows says.
/// </summary>
/// <remarks>
/// .NET's own <c>Path</c> is the judge, so this runs on Windows alone. It is
/// what makes it safe that the whole program reads its paths through a class
/// of its own: not one of them may come out another way than before.
/// </remarks>
public class APathAsWindowsReadsIt
{
    private static readonly string[] Pieces = ["C:", "\\", "/", "a", "b.c", ".", "..", " ", ".x", "é_", ":"];

    /// <summary>
    /// Every path that can be made of up to five of those, but the ones from
    /// Linux, which are read another way on purpose, and the ones that name a
    /// device, which nobody keeps a game on.
    /// </summary>
    private static IEnumerable<string> Paths()
    {
        List<string> now = [string.Empty];

        for (int pieces = 0; pieces < 5; pieces++)
        {
            now = [.. now.SelectMany(path => Pieces.Select(piece => path + piece))];

            foreach (string path in now.Where(path => !APath.IsFromLinux(path) && !IsADevice(path)))
            {
                yield return path;
            }
        }
    }

    private static bool IsADevice(string path) =>
        path.Length > 2 && path[0] is '\\' or '/' && path[1] is '\\' or '/' && path[2] is '.' or '?';

    [Fact]
    public void A_path_taken_apart_comes_apart_the_same()
    {
        int asked = 0;

        foreach (string path in Paths())
        {
            asked++;

            string[] windows =
            [
                Path.GetFileName(path), Path.GetFileNameWithoutExtension(path), Path.GetExtension(path),
                Path.GetDirectoryName(path) ?? "nothing", Path.GetPathRoot(path) ?? string.Empty,
                Path.IsPathRooted(path).ToString(), Path.ChangeExtension(path, ".png")
            ];

            string[] ours =
            [
                APath.GetFileName(path), APath.GetFileNameWithoutExtension(path), APath.GetExtension(path),
                APath.GetDirectoryName(path) ?? "nothing", APath.GetPathRoot(path),
                APath.IsPathRooted(path).ToString(), APath.ChangeExtension(path, ".png")
            ];

            Assert.True(
                windows.SequenceEqual(ours),
                $"'{path}' is {string.Join(" | ", windows)} to Windows and {string.Join(" | ", ours)} here.");
        }

        Assert.True(asked > 100_000, $"Only {asked} paths were asked about.");
    }

    [Fact]
    public void Two_put_together_are_put_together_the_same()
    {
        string[] some = [.. Paths().Where(path => path.Length < 5)];
        int asked = 0;

        foreach (string one in some.Append(string.Empty))
        {
            foreach (string other in some.Append(string.Empty))
            {
                asked++;
                string windows = Path.Combine(one, other), ours = APath.Combine(one, other);

                Assert.True(windows == ours, $"'{one}' and '{other}' are '{windows}' to Windows and '{ours}' here.");
            }
        }

        Assert.True(asked > 100_000, $"Only {asked} were put together.");
        Assert.Equal(Path.Combine(@"C:\out", "disc", @"AUTORUN\menu.hta"), APath.Combine(@"C:\out", "disc", @"AUTORUN\menu.hta"));
    }
}
