using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// DiscWright opened while it is open: the one that is open is told, and no
/// second one is.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 25 December 2026: "I've noticed I can open more than
/// one DW main window from a shortcut". Every name here is a test's own, so a
/// DiscWright open on this PC is never spoken to. Two programs, one started
/// after the other, are for the test machine.
/// </remarks>
public sealed class OnlyOneAtATime
{
    // Long, because it is never waited out by one that works: with the whole
    // suite on every core, a thread to answer on was once 21 seconds away.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(120);

    private readonly string _called = "DiscWright-test-" + Guid.NewGuid().ToString("N");
    private readonly List<string> _log = [];

    private OnlyOneOpen? Open(params string[] folders) => OpenWithin(Patience, folders);

    private OnlyOneOpen? OpenWithin(TimeSpan patience, params string[] folders) =>
        OnlyOneOpen.OrHandOver(new NamesWindowsKeeps(), _called, folders, patience, line =>
        {
            lock (_log)
            {
                _log.Add(line);
            }
        });

    private static Func<IReadOnlyList<string>, Task<bool>> Keeping(List<string> handed, bool taken = true) => folders =>
    {
        lock (handed)
        {
            handed.Add(string.Join('|', folders));
        }

        return Task.FromResult(taken);
    };

    [Theory]
    [InlineData("")]
    [InlineData(@"C:\Games\Duke")]
    [InlineData(@"C:\Games\Duke|D:\Igre\Đavo i Šuma; 100% [1]|\\server\ゲーム\二")]
    [InlineData("a folder with a name of 20,000 letters")]
    public void The_second_hands_its_folders_to_the_first_and_does_not_open(string openedWith)
    {
        string[] folders = openedWith.StartsWith("a folder", StringComparison.Ordinal)
            ? [@"C:\" + new string('d', 20_000)]
            : openedWith.Split('|', StringSplitOptions.RemoveEmptyEntries);
        List<string> handed = [];
        using OnlyOneOpen? first = Open();
        Assert.NotNull(first);
        first.Listen(Keeping(handed));

        Assert.Null(Open(folders));
        Assert.Null(Open(folders));

        Assert.Equal([string.Join('|', folders), string.Join('|', folders)], handed);
        Assert.Equal(2, _log.Count);
        Assert.All(_log, line => Assert.StartsWith("DiscWright was open already. It has come to the front", line, StringComparison.Ordinal));
        Assert.All(folders, folder => Assert.Contains(folder, _log[0], StringComparison.Ordinal));
    }

    [Fact]
    public void Once_the_first_has_closed_the_next_one_opens()
    {
        OnlyOneOpen? first = Open();
        first!.Listen(Keeping([]));
        first.Dispose();

        using OnlyOneOpen? second = Open();

        Assert.NotNull(second);
        Assert.Empty(_log);
    }

    // The shortcut pressed twice in a hurry: the first has the name and is
    // still getting ready.
    [Fact]
    public async Task One_that_is_still_starting_is_waited_for()
    {
        List<string> handed = [];
        using OnlyOneOpen? first = Open();
        Task<OnlyOneOpen?> second = Task.Run(() => Open(@"C:\Games\Duke"));

        await Task.Delay(700);
        Assert.False(second.IsCompleted);
        first!.Listen(Keeping(handed));

        Assert.Null(await second);
        Assert.Equal([@"C:\Games\Duke"], handed);
    }

    // Closed and opened again at once: it has the name still, and says it
    // will not be taking anything.
    [Fact]
    public async Task One_that_is_closing_is_waited_out_and_the_next_one_opens()
    {
        List<string> handed = [];
        OnlyOneOpen? first = Open();
        first!.Listen(Keeping(handed, taken: false));
        Task<OnlyOneOpen?> second = Task.Run(() => Open(@"C:\Games\Duke"));

        System.Diagnostics.Stopwatch waited = System.Diagnostics.Stopwatch.StartNew();

        while (!Asked())
        {
            Assert.True(waited.Elapsed < Patience, "The one that is open was never asked.");
            await Task.Delay(20);
        }

        Assert.False(second.IsCompleted);
        first.Dispose();

        using OnlyOneOpen? opened = await second;
        Assert.NotNull(opened);
        Assert.Empty(_log);

        bool Asked()
        {
            lock (handed)
            {
                return handed.Count > 0;
            }
        }
    }

    [Fact]
    public void One_that_never_answers_does_not_keep_the_next_one_out_for_ever()
    {
        using OnlyOneOpen? stuck = Open();

        System.Diagnostics.Stopwatch waited = System.Diagnostics.Stopwatch.StartNew();
        using OnlyOneOpen? beside = OpenWithin(TimeSpan.FromSeconds(1), @"C:\Games\Duke");

        Assert.NotNull(beside);
        Assert.InRange(waited.Elapsed, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(60));
        Assert.Equal(["DiscWright was open already and did not answer, so another is opened beside it."], _log);

        // And listens where it is out of the way of the first.
        beside.Listen(Keeping([]));
        List<string> handed = [];
        stuck!.Listen(Keeping(handed));
        Assert.Null(Open(@"C:\Games\Ion"));
        Assert.Equal([@"C:\Games\Ion"], handed);
    }

    // One run as an administrator cannot be spoken to, and waiting will not
    // change that. Windows says the same of a pipe nobody may write to.
    [Fact]
    public void One_that_may_not_be_asked_is_not_waited_for()
    {
        using OnlyOneOpen? first = Open();
        SecurityIdentifier me = WindowsIdentity.GetCurrent().User!;
        PipeSecurity nobody = new();
        nobody.AddAccessRule(new PipeAccessRule(me, PipeAccessRights.ReadWrite, AccessControlType.Deny));
        nobody.AddAccessRule(new PipeAccessRule(me, PipeAccessRights.CreateNewInstance, AccessControlType.Allow));
        using NamedPipeServerStream kept = NamedPipeServerStreamAcl.Create(
            _called, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, nobody);
        System.Diagnostics.Stopwatch waited = System.Diagnostics.Stopwatch.StartNew();

        using OnlyOneOpen? beside = Open(@"C:\Games\Duke");

        Assert.NotNull(beside);
        Assert.Equal(["DiscWright is open as an administrator, whom this one may not ask, so another is opened beside it."], _log);
        Assert.True(waited.Elapsed < TimeSpan.FromSeconds(60), $"It waited {waited.Elapsed}.");
    }

    [Fact]
    public async Task Of_many_opened_at_the_same_moment_one_opens_and_has_everything_the_others_were_given()
    {
        List<string> handed = [];
        string[] all = [.. Enumerable.Range(0, 8).Select(each => @"C:\Games\" + each)];

        OnlyOneOpen?[] opened = await Task.WhenAll(all.Select(each => Task.Factory.StartNew(
            () =>
            {
                OnlyOneOpen? mine = Open(each);
                mine?.Listen(Keeping(handed));
                return mine;
            },
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default)));

        using OnlyOneOpen only = Assert.Single(opened.OfType<OnlyOneOpen>());

        // All but its own, which it was opened with and nobody handed it.
        string its = all[Array.IndexOf(opened, only)];
        Assert.Equal(all.Where(each => each != its), handed.Order(StringComparer.Ordinal));
    }

    // Anything this person runs can speak to it, so what is not a list of
    // folders is let go of and the next is heard.
    [Theory]
    [InlineData(new byte[] { })]
    [InlineData(new byte[] { 9 })]
    [InlineData(new byte[] { 255, 255, 255, 255 })]
    [InlineData(new byte[] { 255, 255, 255, 127, 1, 2, 3 })]
    [InlineData(new byte[] { 8, 0, 0, 0, 1, 2 })]
    public void Something_that_is_not_a_list_of_folders_does_not_stop_it_listening(byte[] nonsense)
    {
        List<string> handed = [];
        using OnlyOneOpen? first = Open();
        first!.Listen(Keeping(handed));

        using (NamedPipeClientStream other = new(".", _called, PipeDirection.InOut))
        {
            other.Connect(Patience);

            try
            {
                other.Write(nonsense);
            }
            catch (IOException)
            {
                // Let go of before it was all said, which is the point.
            }
        }

        Assert.Null(Open(@"C:\Games\Duke"));
        Assert.Equal([@"C:\Games\Duke"], handed);
    }

    [Fact]
    public void Everybody_signed_in_has_a_name_of_their_own_and_always_the_same()
    {
        string name = NamesWindowsKeeps.ForThisUser();

        Assert.Equal(name, NamesWindowsKeeps.ForThisUser());
        Assert.Matches(@"^DiscWright-\d+-S-1-[\d-]+$", name);
    }

    // ------------------------------------------ what it was opened with

    [Fact]
    public void Folders_wait_while_a_disc_is_made_or_a_question_is_open_and_then_go_on_together()
    {
        bool free = false;
        List<string> added = [];
        OpenedAgain? again = null;
        again = new OpenedAgain(() => free, folders =>
        {
            added.Add(string.Join('|', folders));

            // Adding asks a question, and while it is open this is asked
            // again: what is being added is not added twice.
            again!.TakeThem();
        });

        again.TakeThem();
        Assert.False(again.AnyWaiting);

        again.With([@"C:\Games\Duke"]);
        again.With([@"C:\Games\Ion", @"c:\games\duke"]);
        again.TakeThem();
        Assert.True(again.AnyWaiting);
        Assert.Empty(added);

        free = true;
        again.TakeThem();
        again.TakeThem();

        Assert.Equal([@"C:\Games\Duke|C:\Games\Ion"], added);
        Assert.False(again.AnyWaiting);

        // The same folder once more is somebody asking once more.
        again.With([@"C:\Games\Duke"]);
        again.TakeThem();
        Assert.Equal(2, added.Count);
    }

    // The window cannot be opened here, so how it is joined is read.
    [Fact]
    public void It_is_settled_before_anything_is_made_and_the_other_is_told_before_anything_is_asked()
    {
        string start = File.ReadAllText(Repository.File("src", "DiscWright.App", "App.xaml.cs")).Replace("\r\n", "\n", StringComparison.Ordinal);
        int settled = start.IndexOf("_only = OnlyOneOpen.OrHandOver(", StringComparison.Ordinal);

        Assert.True(settled > 0);
        Assert.Contains("        if (_only is null)\n        {\n            Shutdown();\n            return;\n        }\n", start, StringComparison.Ordinal);
        Assert.True(settled < start.IndexOf("WindowsFileSystem disk = new();", StringComparison.Ordinal));
        Assert.True(settled < start.IndexOf("TidyingOldPreviews.In(", StringComparison.Ordinal));
        Assert.True(settled < start.IndexOf("ClearWhatAnEarlierUpdateLeft()", StringComparison.Ordinal));
        Assert.Contains("_only?.Dispose();", start, StringComparison.Ordinal);

        // Paths are whole before they leave: the other one is in a folder of
        // its own, where a short one would mean another place.
        Assert.Contains("WhatWasDropped.WorthHandingOver(e.Args, Directory.Exists, File.Exists).Select(Path.GetFullPath)", start, StringComparison.Ordinal);

        string joined = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhenItIsOpenedAgain.cs"));
        Assert.Contains("screen.NothingIsRunning && ComingToTheFront.TakesClicks(handle)", joined, StringComparison.Ordinal);
        Assert.Contains("window.Closed += (_, _) => closed = true;", joined, StringComparison.Ordinal);
    }
}
