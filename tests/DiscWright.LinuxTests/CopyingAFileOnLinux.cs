using System.Runtime.Versioning;

using DiscWright.Linux;

namespace DiscWright.Tests;

/// <summary>
/// One file copied onto the disc folder on Linux, where nothing of the
/// system's own can be told to stop.
/// </summary>
/// <remarks>
/// What holds on both systems is in <c>StoppingABuild</c>. This is what only
/// Linux can get wrong.
/// </remarks>
[SupportedOSPlatform("linux")]
public sealed class CopyingAFileOnLinux : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dwcopy_" + Guid.NewGuid().ToString("N")[..8]);

    public CopyingAFileOnLinux() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string In(string name) => Path.Combine(_root, name);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(1024 * 1024)]
    [InlineData((3 * 1024 * 1024) + 7)]
    public void It_is_the_same_bytes_and_the_same_date_over_what_was_there(int bytes)
    {
        byte[] game = new byte[bytes];
        new Random(5).NextBytes(game);
        File.WriteAllBytes(In("a"), game);
        DateTime written = new(2019, 3, 4, 5, 6, 8, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(In("a"), written);
        File.WriteAllBytes(In("b"), new byte[5 * 1024 * 1024]);

        new LinuxStageWriter().Copy(In("a"), In("b"));

        Assert.Equal(game, File.ReadAllBytes(In("b")));
        Assert.Equal(written, File.GetLastWriteTimeUtc(In("b")));
    }

    [Fact]
    public void One_that_may_only_be_read_leaves_a_copy_that_can_be_written()
    {
        File.WriteAllText(In("a"), "a game");
        File.SetUnixFileMode(In("a"), UnixFileMode.UserRead);

        new LinuxStageWriter().Copy(In("a"), In("b"));

        Assert.True(File.GetUnixFileMode(In("b")).HasFlag(UnixFileMode.UserWrite));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void One_copied_onto_itself_is_refused_and_not_emptied(bool throughALink)
    {
        File.WriteAllText(In("a"), "a game");
        File.CreateSymbolicLink(In("link"), In("a"));

        Assert.Throws<IOException>(() => new LinuxStageWriter().Copy(In("a"), In(throughALink ? "link" : "a")));

        Assert.Equal("a game", File.ReadAllText(In("a")));
    }

    [Fact]
    public async Task Stopped_part_way_it_is_not_finished_and_leaves_nothing_of_the_file()
    {
        // Eight gigabytes that take no room here. Stopped only once some of
        // it is there, so it is always part way.
        using (FileStream big = File.Create(In("a")))
        {
            big.SetLength(8L << 30);
        }

        using CancellationTokenSource stop = new();
        LinuxStageWriter writer = new();
        writer.StopWhen(stop.Token);
        Task copying = Task.Run(() => writer.Copy(In("a"), In("b")));

        while (!copying.IsCompleted && !(File.Exists(In("b")) && new FileInfo(In("b")).Length > 0))
        {
            await Task.Delay(1);
        }

        await stop.CancelAsync();

        // That it ends as stopped and not as done is what is asked. How long
        // is the system's: it lets go of gigabytes it was still writing, and
        // on a busy disk that took five seconds, and more than ten on GitHub.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => copying.WaitAsync(TimeSpan.FromMinutes(2)));
        Assert.False(File.Exists(In("b")));
    }

    [Fact]
    public void One_that_is_not_there_makes_nothing()
    {
        Assert.Throws<FileNotFoundException>(() => new LinuxStageWriter().Copy(In("a"), In("b")));

        Assert.False(File.Exists(In("b")));
    }
}
