using System.Diagnostics;
using System.Runtime.Versioning;
using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.Machine;
using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>
/// Folders that hold what no Windows one does: links, pipes, devices and
/// names that are not text.
/// </summary>
[UnsupportedOSPlatform("windows")]
public sealed class AFolderWithOddThingsInIt : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-odd").FullName;
    private readonly LinuxFileSystem _disk = new();

    public void Dispose()
    {
        // By the system's own, because a name that is not text is not found
        // by this program to be deleted.
        Shell("chmod -R u+rwX . ; rm -rf ./* ");
        Directory.Delete(_folder, recursive: true);
    }

    private void Shell(string commands)
    {
        using Process shell = Process.Start(new ProcessStartInfo("bash", ["-c", commands]) { WorkingDirectory = _folder })!;
        shell.WaitForExit();
        Assert.Equal(0, shell.ExitCode);
    }

    private string[] Listed(string folder = "g") =>
        [.. _disk.List(Path.Combine(_folder, folder)).Files.Select(each => $"{each.RelativePath}={each.Bytes}")];

    [Fact]
    public void A_file_that_is_a_link_goes_on_as_the_file_it_leads_to()
    {
        Shell("mkdir g out; echo outside > out/big; ln -s ../out/big g/data.bin; ln -s data.bin g/again.bin; ln -s gone g/nowhere");

        Assert.Equal(["again.bin=8", "data.bin=8"], Listed());

        // And it is that file which is copied.
        new LinuxStageWriter().Copy(Path.Combine(_folder, "g", "again.bin"), Path.Combine(_folder, "copy"));
        Assert.Equal("outside\n", File.ReadAllText(Path.Combine(_folder, "copy")));
    }

    [Fact]
    public void A_folder_that_is_a_link_goes_on_when_it_stays_inside()
    {
        Shell("mkdir -p g/v1 out; echo x > g/v1/x; echo no > out/secret; ln -s v1 g/current; ln -s ../out g/out; ln -s / g/z:");

        Assert.Equal([@"current\x=2", @"v1\x=2"], Listed());
    }

    [Fact]
    public void A_folder_beside_it_with_a_longer_name_is_not_inside()
    {
        Shell("mkdir -p g g-other; echo x > g-other/x; ln -s ../g-other g/o");

        Assert.Empty(Listed());
    }

    [Fact]
    public async Task Links_that_go_round_in_a_circle_come_to_an_end()
    {
        Shell("mkdir -p g/a/deep g/b; echo 1 > g/a/1; echo 2 > g/b/2; ln -s .. g/a/up; ln -s ../.. g/a/deep/top; ln -s . g/self; ln -s ../b g/a/b; ln -s ../a g/b/a");

        string[] listed = await Task.Run(() => Listed()).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal([@"a\1=2", @"a\b\2=2", @"b\2=2", @"b\a\1=2"], listed.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Added_through_a_link_itself_it_is_the_same_folder()
    {
        Shell("mkdir -p real/v1; echo x > real/v1/x; ln -s v1 real/current; ln -s real g");

        Assert.Equal([@"current\x=2", @"v1\x=2"], Listed());
    }

    [Fact]
    public void A_pipe_and_a_device_are_no_files_and_nobody_waits_for_them()
    {
        Shell("mkdir g; echo four > g/real; mkfifo g/pipe; ln -s pipe g/to-the-pipe; ln -s /dev/null g/null");

        Assert.Equal(["real=5"], Listed());
    }

    [Fact]
    public void A_name_that_is_not_text_is_listed_so_that_a_build_can_say_it_cannot_be_read()
    {
        Shell("mkdir g; echo 1 > g/$'bad\\xff'; echo 1 > 'g/back\\slash'");

        Assert.Equal(["back\\slash=2", "bad\uFFFD=0"], Listed().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Hidden_files_come_too_and_a_corner_nobody_may_read_costs_only_itself()
    {
        Shell("mkdir -p g/shut g/.h; echo 1 > g/.hidden; echo 1 > g/.h/x; echo 1 > g/shut/x; chmod 000 g/shut");

        Assert.Equal([@".h\x=2", ".hidden=2"], Listed().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Only_what_lies_in_the_folder_itself_when_that_is_asked()
    {
        Shell("mkdir -p g/a; echo 1 > g/x; echo 1 > g/a/y; ln -s a g/b");

        Assert.Equal(["x"], _disk.ListHere(Path.Combine(_folder, "g") + "/").Files.Select(each => each.RelativePath));
    }

    [Fact]
    public void It_says_how_far_it_is_and_lets_go_when_it_is_told_to()
    {
        Shell("mkdir g; touch g/{1..50}");
        using CancellationTokenSource stop = new();
        List<int> sofar = [];

        Assert.Throws<OperationCanceledException>(() => _disk.List(Path.Combine(_folder, "g"), count =>
        {
            sofar.Add(count);

            if (count == 7)
            {
                stop.Cancel();
            }
        }, stop.Token));

        Assert.Equal(Enumerable.Range(1, 7), sofar);
    }

    /// <remarks>Places made up by the system, which change while they are read.</remarks>
    [Theory]
    [InlineData("/proc/self")]
    [InlineData("/sys/class")]
    [InlineData("/dev")]
    public async Task A_place_that_is_no_disk_comes_to_an_end(string place) =>
        await Task.Run(() => _disk.List(place)).WaitAsync(TimeSpan.FromSeconds(30));

    /// <remarks>So that what is different is only what was meant to be.</remarks>
    [Theory]
    [InlineData("/usr/share/doc")]
    [InlineData("/etc")]
    public void Where_there_is_nothing_odd_it_finds_what_the_other_one_finds(string place)
    {
        string[] theOthers = [.. new WindowsFileSystem().List(place).Files.Select(each => each.ToString())];
        string[] here = [.. _disk.List(place).Files.Select(each => each.ToString())];

        Assert.NotEmpty(theOthers);
        Assert.Empty(theOthers.Except(here));
    }
}
