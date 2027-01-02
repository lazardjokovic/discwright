using DiscWright.Core;
using DiscWright.Linux;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>Nextcloud's and Dropbox's own notes of the folders they watch, as they write them.</summary>
public sealed class WhereASyncClientWatches : IDisposable
{
    private readonly string _home = Directory.CreateTempSubdirectory("dw-synced").FullName;

    public void Dispose() => Directory.Delete(_home, recursive: true);

    private void Note(string file, string text)
    {
        string path = Path.Combine(_home, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private IReadOnlyList<string> Found => FoldersThatAreSynced.Of(_home, Path.Combine(_home, ".config"));

    [Fact]
    public void Neither_there_finds_nothing() => Assert.Empty(Found);

    [Fact]
    public void Both_are_found_and_a_desktop_inside_one_is_not_suggested()
    {
        Note(".config/Nextcloud/nextcloud.cfg", "[General]\nclientVersion=3.13\n\n[Accounts]\n0\\Folders\\1\\localPath=/home/me/Nextcloud/\n0\\Folders\\1\\paused=false\n0\\Folders\\2\\localPath=/home/me/Desktop/\n0\\url=https://cloud.example\n");
        Note(".dropbox/info.json", """{"personal": {"path": "/home/me/Dropbox", "host": 1, "is_team": false}, "business": {"path": "/home/me/Dropbox (Work)"}}""");

        Assert.Equal(["/home/me/Nextcloud", "/home/me/Desktop", "/home/me/Dropbox", "/home/me/Dropbox (Work)"], Found);
        Assert.StartsWith("/home/me/Alpha", new WhereDiscsWouldGo("/home/me/Desktop", "/home/me", Found).ForAGameCalled("Alpha")!.Replace('\\', '/'), StringComparison.Ordinal);
        Assert.StartsWith("/home/me/Desktop", new WhereDiscsWouldGo("/home/me/Desktop", "/home/me", []).ForAGameCalled("Alpha")!.Replace('\\', '/'), StringComparison.Ordinal);
    }

    [Fact]
    public void One_account_written_wrong_does_not_hide_the_other()
    {
        Note(".dropbox/info.json", """{"personal": {"path": 5}, "business": {"path": "/home/me/Dropbox"}}""");

        Assert.Equal(["/home/me/Dropbox"], Found);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("""{"personal": 1}""")]
    [InlineData("""{"personal": {"path": 5}}""")]
    [InlineData("""{"personal": {"path": null}}""")]
    public void A_note_that_is_not_as_they_write_it_counts_as_not_there(string dropbox)
    {
        Note(".dropbox/info.json", dropbox);
        Note(".config/Nextcloud/nextcloud.cfg", "localPath\n=\n0\\Folders\\1\\localPath=\n");

        Assert.Empty(Found);
    }
}
