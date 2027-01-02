using System.Runtime.Versioning;

using DiscWright.Linux;
using DiscWright.Machine;

namespace DiscWright.Tests;

/// <summary>Alone, because what it says of the home folder is said to the whole program.</summary>
[CollectionDefinition(nameof(TheNotesOfANewAccount), DisableParallelization = true)]
public sealed class Alone;

/// <summary>A home folder with nothing in it yet, which is what a new account has.</summary>
[Collection(nameof(TheNotesOfANewAccount))]
[SupportedOSPlatform("linux")]
public sealed class TheNotesOfANewAccount : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("dwhome_").FullName;
    private readonly (string Name, string? Was)[] _before =
        [.. new[] { "HOME", "XDG_DATA_HOME", "XDG_STATE_HOME" }.Select(each => (each, Environment.GetEnvironmentVariable(each)))];

    public TheNotesOfANewAccount()
    {
        Environment.SetEnvironmentVariable("HOME", _home);
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", null);
        Environment.SetEnvironmentVariable("XDG_STATE_HOME", null);
    }

    public void Dispose()
    {
        foreach ((string name, string? was) in _before)
        {
            Environment.SetEnvironmentVariable(name, was);
        }

        File.SetUnixFileMode(_home, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Directory.Delete(_home, recursive: true);
    }

    [Fact]
    public void Are_kept_in_its_own_folder_and_come_back()
    {
        ANoteAboutTheLook.ForThisUser().Keep("dark");

        Assert.Equal("dark", File.ReadAllText(Path.Combine(_home, ".local/share/DiscWright/appearance.txt")));
        Assert.Equal("dark", ANoteAboutTheLook.ForThisUser().Recalled());
    }

    [Fact]
    public void Go_where_the_system_says_when_it_says()
    {
        Environment.SetEnvironmentVariable("XDG_DATA_HOME", Path.Combine(_home, "moved"));
        Environment.SetEnvironmentVariable("XDG_STATE_HOME", Path.Combine(_home, "running"));

        ANoteOfTheGuide.ForThisUser().Keep("answered");

        Assert.True(File.Exists(Path.Combine(_home, "moved/DiscWright/guide.txt")));
        Assert.Equal(Path.Combine(_home, "running/DiscWright/logs"), WhereLinuxKeepsThings.TheLog(Environment.GetEnvironmentVariable));
    }

    [Fact]
    public void And_the_log_is_apart_from_them()
    {
        TheLogOnDisk log = new(WhereLinuxKeepsThings.TheLog(Environment.GetEnvironmentVariable));
        log.Write("a line");

        Assert.Equal(Path.Combine(_home, ".local/state/DiscWright/logs"), log.Folder);
        Assert.EndsWith("a line", File.ReadAllText(log.Today).TrimEnd(), StringComparison.Ordinal);
    }

    [Fact]
    public void Are_only_forgotten_where_the_home_folder_cannot_be_written()
    {
        File.SetUnixFileMode(_home, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        ANoteAboutTheLook.ForThisUser().Keep("dark");
        new TheLogOnDisk(WhereLinuxKeepsThings.TheLog(Environment.GetEnvironmentVariable)).Write("a line");

        Assert.Null(ANoteAboutTheLook.ForThisUser().Recalled());
        Assert.Empty(Directory.GetFileSystemEntries(_home));
    }
}
