using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// What a command said is waited for while something else holds it, and not
/// taken for a failure: a file copied whole was said not to copy.
/// </summary>
/// <remarks>
/// Found on 31 December 2026, behind set tests that failed now and then on a
/// busy machine. The holding is done for real here, by this program.
/// </remarks>
public sealed class AResultHeldBySomethingElse : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwheld_" + Guid.NewGuid().ToString("N")[..8]);

    public AResultHeldBySomethingElse()
    {
        Directory.CreateDirectory(_folder);
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("8", 8)]
    public void It_is_read_once_it_is_let_go_of(string said, int code)
    {
        // Seen held at least once, and then read.
        string went = WhileItIsHeld(said, "while (!jobIsDone(job)) { looks++; files.CreateTextFile('seen', true).Close(); WScript.Sleep(20); } WScript.Echo((looks > 0) + ' ' + jobCode(job) + ' ' + files.FileExists(job.flag));", true);

        Assert.Equal("true " + code + " false", went);
    }

    // Held for good it is a failure in the end, and nobody waits for ever.
    [Fact]
    public void Held_for_good_it_is_a_failure()
    {
        Assert.Equal(
            "true 8",
            WhileItIsHeld("1", "A_RESULT_MAY_BE_HELD = 400; while (!jobIsDone(job)) { looks++; WScript.Sleep(20); } WScript.Echo((looks > 0) + ' ' + jobCode(job));", false));
    }

    // Read once as it is seen to be done, so one held again just after is no matter.
    [Fact]
    public void What_was_read_is_kept()
    {
        File.WriteAllText(Path.Combine(_folder, "job.done"), "1 \r\n");

        Assert.Equal(
            "true 1",
            Said("var done = jobIsDone(job); files.DeleteFile(job.flag); WScript.Echo(done + ' ' + jobCode(job));", null));
    }

    [Theory]
    [InlineData(null, "false")]
    [InlineData("", "false")]
    [InlineData("0", "true")]
    public void Not_there_or_empty_it_is_not_done(string? said, string done)
    {
        if (said is not null)
        {
            File.WriteAllText(Path.Combine(_folder, "job.done"), said);
        }

        Assert.Equal(done, Said("WScript.Echo(String(jobIsDone(job)));", null));
    }

    private string WhileItIsHeld(string said, string script, bool letGo)
    {
        string flag = Path.Combine(_folder, "job.done");
        File.WriteAllText(flag, said);

        using FileStream held = new(flag, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        return Said(script, letGo ? held : null);
    }

    // The held file is let go of once the script has been refused it.
    private string Said(string script, FileStream? until)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n"
                + "var files = new ActiveXObject('Scripting.FileSystemObject'), job = { flag: files.GetAbsolutePathName('job.done') }, looks = 0;\n"
                + script + "\n</script>\n</job>\n",
            new UTF8Encoding(false));

        ProcessStartInfo how = new()
        {
            FileName = "cscript.exe",
            WorkingDirectory = _folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(job);

        using Process? running = Process.Start(how);
        Assert.NotNull(running);

        if (until is not null)
        {
            SpinWait.SpinUntil(() => running.HasExited || File.Exists(Path.Combine(_folder, "seen")), 20_000);
            until.Dispose();
        }

        string output = WaitingForAScript.WhatItSaid(running, 30_000);

        Assert.True(running.ExitCode == 0, "cscript failed:\n" + output);

        return output.Trim();
    }
}
