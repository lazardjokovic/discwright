using System.Runtime.Versioning;

using DiscWright.Linux;
using DiscWright.Tests;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>A temporary folder nobody else has, and that another program is not sent into.</summary>
[UnsupportedOSPlatform("windows")]
[Collection(nameof(OnItsOwn))]
public sealed class ItsOwnTemporaryFolder : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("dw-own").FullName;
    private readonly string? _was = Environment.GetEnvironmentVariable("TMPDIR");
    private readonly string? _cache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("TMPDIR", _was);
        Environment.SetEnvironmentVariable("XDG_CACHE_HOME", _cache);
        Directory.Delete(_home, recursive: true);
    }

    [Fact]
    public void It_is_for_this_person_only_and_everything_written_goes_there()
    {
        Environment.SetEnvironmentVariable("XDG_CACHE_HOME", _home);
        ATemporaryFolderOfItsOwn.Take();

        string own = Path.Combine(_home, "DiscWright", "temporary");
        Assert.Equal(own, Path.GetTempPath().TrimEnd('/'));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(own));

        // Somebody's browser, started from here, keeps the one it had.
        Dictionary<string, string?> others = new() { ["TMPDIR"] = own, ["HOME"] = "/home/me" };
        ATemporaryFolderOfItsOwn.IsNotFor(others);
        Assert.Equal(_was, others.GetValueOrDefault("TMPDIR"));
        Assert.Equal(_was is not null, others.ContainsKey("TMPDIR"));
    }

    [Fact]
    public void Where_it_cannot_be_made_everything_stays_as_it_was()
    {
        string file = Path.Combine(_home, "a file");
        File.WriteAllText(file, "x");
        Environment.SetEnvironmentVariable("XDG_CACHE_HOME", file);
        string before = Path.GetTempPath();

        ATemporaryFolderOfItsOwn.Take();

        Assert.Equal(before, Path.GetTempPath());
    }
}
