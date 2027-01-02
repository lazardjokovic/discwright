using System.Runtime.Versioning;

using DiscWright.Core;
using DiscWright.Linux;

namespace DiscWright.Tests;

/// <summary>The folders fonts are installed in on Linux, looked through.</summary>
[SupportedOSPlatform("linux")]
public sealed class TheFontsInstalledOnLinux : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwfont_" + Guid.NewGuid().ToString("N")[..8]);

    public TheFontsInstalledOnLinux() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string AFont(string where, string name)
    {
        string path = Path.Combine(_folder, where);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, TheFontsInstalledHere.AFontCalled((3, 1, 0x0409, 4, name)));

        return path;
    }

    private IReadOnlyList<AnInstalledFont> Listed() =>
        new LinuxInstalledFonts([Path.Combine(_folder, "mine"), Path.Combine(_folder, "not there")], [Path.Combine(_folder, "all")]).List();

    [Fact]
    public void Each_is_offered_by_its_own_name_from_however_deep_and_this_users_first()
    {
        string zebra = AFont("mine/z.ttf", "Zebra"), deep = AFont("all/truetype/some/x-1.TTF", "Deep One"), other = AFont("all/a.otf", "Another");

        Assert.Equal([new("Zebra", zebra, true), new("Another", other, false), new("Deep One", deep, false)], Listed());
    }

    [Fact]
    public void What_is_hidden_damaged_or_no_single_font_is_passed_over()
    {
        AFont("all/good.ttf", "Good");
        AFont("all/.hidden.ttf", "Hidden");
        AFont("all/.trash/gone.ttf", "In a hidden folder");
        AFont("all/several.ttc", "Several");
        AFont("all/web.woff", "For a page");
        File.WriteAllText(Path.Combine(_folder, "all", "broken.ttf"), "no font");
        File.WriteAllBytes(Path.Combine(_folder, "all", "empty.ttf"), []);
        File.CreateSymbolicLink(Path.Combine(_folder, "all", "leads nowhere.ttf"), Path.Combine(_folder, "gone.ttf"));

        Assert.Equal(["Good"], Listed().Select(each => each.Name));
    }

    [Fact]
    public void A_folder_or_a_file_that_is_there_twice_by_a_link_is_offered_once_and_a_ring_of_links_ends()
    {
        string font = AFont("all/one/font.ttf", "Once");
        File.CreateSymbolicLink(Path.Combine(_folder, "all", "again.ttf"), font);
        Directory.CreateSymbolicLink(Path.Combine(_folder, "all", "two"), Path.Combine(_folder, "all", "one"));
        Directory.CreateSymbolicLink(Path.Combine(_folder, "all", "one", "round"), Path.Combine(_folder, "all"));

        Assert.Equal([new("Once", font, false)], Listed());
    }

    [Fact]
    public void What_this_user_may_not_read_is_passed_over_and_the_rest_offered()
    {
        string shut = AFont("all/shut/b.ttf", "Shut"), file = AFont("all/c.ttf", "Shut too");
        AFont("all/d.ttf", "Open");
        File.SetUnixFileMode(Path.GetDirectoryName(shut)!, UnixFileMode.None);
        File.SetUnixFileMode(file, UnixFileMode.None);

        try
        {
            Assert.Equal(["Open"], Listed().Select(each => each.Name));
        }
        finally
        {
            File.SetUnixFileMode(Path.GetDirectoryName(shut)!, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    public void The_folders_are_where_the_system_says_and_where_they_usually_are_when_it_does_not()
    {
        Dictionary<string, string> said = new() { ["HOME"] = "/home/somebody" };

        Assert.Equal(["/home/somebody/.local/share/fonts", "/home/somebody/.fonts"], WhereLinuxKeepsThings.TheFontsOfThisUser(said.GetValueOrDefault));
        Assert.Equal(["/usr/local/share/fonts", "/usr/share/fonts"], WhereLinuxKeepsThings.TheFontsOfEveryone(said.GetValueOrDefault));

        said["XDG_DATA_HOME"] = "/data/mine";
        said["XDG_DATA_DIRS"] = "/usr/share/plasma:/usr/share/:not/whole::/opt/share";

        Assert.Equal(["/data/mine/fonts", "/home/somebody/.fonts"], WhereLinuxKeepsThings.TheFontsOfThisUser(said.GetValueOrDefault));
        Assert.Equal(
            ["/usr/share/plasma/fonts", "/usr/share/fonts", "/opt/share/fonts", "/usr/local/share/fonts"],
            WhereLinuxKeepsThings.TheFontsOfEveryone(said.GetValueOrDefault));

        // Not a whole path counts as not said.
        said["XDG_DATA_HOME"] = "mine";
        Assert.Equal("/home/somebody/.local/share/fonts", WhereLinuxKeepsThings.TheFontsOfThisUser(said.GetValueOrDefault)[0]);
    }
}
