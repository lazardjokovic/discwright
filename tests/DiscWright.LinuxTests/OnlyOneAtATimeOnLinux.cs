using System.Diagnostics;

using DiscWright.Linux;
using DiscWright.Machine;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>What only Linux has of <c>OnlyOneAtATime</c>: where the name is, and a program that ended with no goodbye.</summary>
public sealed class OnlyOneAtATimeOnLinux : IDisposable
{
    private readonly string _room = Directory.CreateTempSubdirectory("dw-one").FullName;

    public void Dispose() => Directory.Delete(_room, recursive: true);

    [Theory]
    [InlineData("/run/user/1000", "wayland-0", ":1", "/run/user/1000/DiscWright-wayland-0")]
    [InlineData("/run/user/1000", null, ":1.0", "/run/user/1000/DiscWright--1-0")]
    [InlineData(null, null, ":0", "/tmp/DiscWright-me--0")]
    [InlineData("not/whole", null, null, "/tmp/DiscWright-me-")]
    public void Everybody_has_one_to_a_desktop(string? own, string? wayland, string? x, string called) =>
        Assert.Equal(called, NamesLinuxKeeps.ForThisUser(name => name switch
        {
            "XDG_RUNTIME_DIR" => own,
            "WAYLAND_DISPLAY" => wayland,
            "DISPLAY" => x,
            "USER" => "me",
            _ => null
        }));

    /// <summary>A program that was killed leaves its files behind, and the next one opens at once all the same.</summary>
    [Fact]
    public async Task What_a_program_that_was_killed_left_behind_is_in_nobodys_way()
    {
        string called = Path.Combine(_room, "DiscWright-0");

        using (Process other = Process.Start(new ProcessStartInfo("flock", [called + ".lock", "sleep", "60"]))!)
        {
            Stopwatch waited = Stopwatch.StartNew();

            while (new NamesLinuxKeeps().Claim(called) is IDisposable free)
            {
                free.Dispose();
                Assert.True(waited.Elapsed < TimeSpan.FromSeconds(30), "The other never took it.");
                await Task.Delay(20);
            }

            other.Kill(entireProcessTree: true);
            await other.WaitForExitAsync();
        }

        // Where the two would talk, left standing by the one that was killed.
        using (System.Net.Sockets.Socket left = new(System.Net.Sockets.AddressFamily.Unix, System.Net.Sockets.SocketType.Stream, 0))
        {
            left.Bind(new System.Net.Sockets.UnixDomainSocketEndPoint(Path.Combine(_room, "left")));
            File.Move(Path.Combine(_room, "left"), called);
        }

        Assert.True(File.Exists(called));
        List<string> handed = [], log = [];
        using OnlyOneOpen? first = OnlyOneOpen.OrHandOver(new NamesLinuxKeeps(), called, [], TimeSpan.FromSeconds(30), log.Add);
        first!.Listen(folders =>
        {
            handed.AddRange(folders);
            return Task.FromResult(true);
        });

        Assert.Null(OnlyOneOpen.OrHandOver(new NamesLinuxKeeps(), called, ["/home/me/Games/Ion"], TimeSpan.FromSeconds(30), log.Add));
        Assert.Equal(["/home/me/Games/Ion"], handed);
        Assert.Single(log);
    }
}
