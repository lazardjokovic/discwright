using DiscWright.LinuxApp;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// Whether something really opened, asked of the desktop's own opener: that it
/// started is not enough, because it starts and then finds nothing to open with.
/// </summary>
public sealed class WhatTheDesktopOpens : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-opens").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string AnOpenerThat(string does)
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "A script with a first line that names its shell runs only on Linux.");

        string path = Path.Combine(_folder, "opener");
        File.WriteAllText(path, $"#!/bin/sh\n{does}\n");
#pragma warning disable CA1416 // Skipped on Windows, just above.
        File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
#pragma warning restore CA1416

        return path;
    }

    [Theory]
    [InlineData("exit 0", true)]
    [InlineData("exit 3", false)]
    [InlineData("exec sleep 4", true)]
    public async Task It_opened_when_the_opener_says_so_or_is_still_busy(string does, bool opened) =>
        Assert.Equal(opened, await new TheDesktop(AnOpenerThat(does)).Open("anything"));

    [Fact]
    public async Task It_is_given_what_to_open_as_one_thing_however_it_is_written()
    {
        string told = Path.Combine(_folder, "told");
        string what = "/home/x/My \"games\" $HOME;ls/a b.txt";

        Assert.True(await new TheDesktop(AnOpenerThat($"printf '%s|' \"$#\" \"$1\" > '{told}'")).Open(what));
        Assert.Equal($"1|{what}|", await File.ReadAllTextAsync(told, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task No_opener_on_the_computer_is_a_no_and_not_a_fault() =>
        Assert.False(await new TheDesktop(Path.Combine(_folder, "not-there")).Open("anything"));
}
