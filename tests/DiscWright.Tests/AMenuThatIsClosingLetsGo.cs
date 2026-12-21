using System.Diagnostics;
using DiscWright.Core;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// A folder held for a moment longer by a menu that is being closed is
/// waited for, and one held for good is still refused whole.
/// </summary>
/// <remarks>
/// Seen on 21 December 2026 with a menu really playing its tune: Arrange the
/// menu pressed again while the page and a menu from Try it were open. The
/// app closed both, and the fourth time said "A menu opened before is still
/// open" with no menu open at all. The page is waited for when it is closed,
/// and the menus it opened are not: one of them still held the tune for a
/// moment when the folder was moved aside.
/// </remarks>
public sealed class AMenuThatIsClosingLetsGo : IDisposable
{
    private readonly string _folder = Path.Combine(
        Path.GetTempPath(), "dwletgo_" + Guid.NewGuid().ToString("N")[..8]);

    public AMenuThatIsClosingLetsGo() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private string ADiscFolderWithATune()
    {
        string disc = Path.Combine(_folder, "disc");
        Directory.CreateDirectory(Path.Combine(disc, "AUTORUN"));
        File.WriteAllText(Path.Combine(disc, "AUTORUN", "music.wav"), "a tune");
        File.WriteAllText(Path.Combine(disc, "AUTORUN", "menu.hta"), "a menu");
        return disc;
    }

    /// <summary>The tune held open, and let go of after so many milliseconds.</summary>
    private static Task HeldFor(string disc, int milliseconds, TaskCompletionSource holding) =>
        Task.Run(async () =>
        {
            using FileStream tune = File.Open(Path.Combine(disc, "AUTORUN", "music.wav"), FileMode.Open, FileAccess.Read, FileShare.None);
            holding.SetResult();
            await Task.Delay(milliseconds);
        });

    [Fact]
    public async Task Emptying_waits_for_a_tune_let_go_of_a_moment_later()
    {
        string disc = ADiscFolderWithATune();
        TaskCompletionSource holding = new();
        Task letGo = HeldFor(disc, 700, holding);
        await holding.Task;

        new WindowsStageWriter().EmptyTheFolder(disc);
        await letGo;

        Assert.True(Directory.Exists(disc));
        Assert.Empty(Directory.GetFileSystemEntries(disc));
        Assert.Single(Directory.GetDirectories(_folder));
    }

    [Fact]
    public async Task Removing_waits_for_a_tune_let_go_of_a_moment_later()
    {
        string disc = ADiscFolderWithATune();
        TaskCompletionSource holding = new();
        Task letGo = HeldFor(disc, 700, holding);
        await holding.Task;

        new WindowsStageWriter().Remove(disc);
        await letGo;

        Assert.Empty(Directory.GetDirectories(_folder));
    }

    [Fact]
    public void A_tune_held_for_good_is_still_refused_whole_after_a_few_seconds()
    {
        string disc = ADiscFolderWithATune();
        Stopwatch waited = Stopwatch.StartNew();

        using (File.Open(Path.Combine(disc, "AUTORUN", "music.wav"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            TheFolderIsInUse held = Assert.Throws<TheFolderIsInUse>(() => new WindowsStageWriter().EmptyTheFolder(disc));
            Assert.Equal(disc, held.Folder);
        }

        // Long enough for a closing menu, and not so long that a menu
        // really left open keeps somebody waiting.
        Assert.InRange(waited.Elapsed, WindowsStageWriter.HowLongAClosingMenuTakes, TimeSpan.FromSeconds(8));

        // Nothing in it lost.
        Assert.Equal("a tune", File.ReadAllText(Path.Combine(disc, "AUTORUN", "music.wav")));
        Assert.Equal("a menu", File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta")));
        Assert.Single(Directory.GetDirectories(_folder));
    }
}
