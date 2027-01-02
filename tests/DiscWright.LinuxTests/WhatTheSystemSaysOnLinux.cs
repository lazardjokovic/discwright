using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The same sentences on Linux, where nobody is told that Windows did it.
/// What speaks of the computer that reads the disc still says Windows.
/// </summary>
/// <remarks>
/// On its own, because which system this is is one answer for the whole
/// program, and every other test expects the one it starts with.
/// </remarks>
[Collection(nameof(OnItsOwn))]
public sealed class WhatTheSystemSaysOnLinux : IDisposable
{
    public WhatTheSystemSaysOnLinux() => TheSystemHere.RunsOn(TheSystemHere.Linux);

    public void Dispose() => TheSystemHere.RunsOn(TheSystemHere.Windows);

    [Fact]
    public void Nothing_that_happened_here_is_put_down_to_Windows()
    {
        Refusal[] here =
        [
            Refusals.TheOldImageWillNotMoveAside("x.iso", "no"), Refusals.WindowsCouldNotMakeTheImage("no"),
            Refusals.TheImageCouldNotBeWritten("x.iso", "no"), Refusals.ThatDriveSaidNothing("/dev/sr0", "no"),
            Refusals.WindowsLetGoOfTheDrive("/dev/sr0", "no"), Refusals.TheDriveCouldNotWriteIt("/dev/sr0", "no"),
            Refusals.TheImageWouldNotOpen("x.iso", "no"), Refusals.TheCopyDidNotFinish("/media/s", "no", tidied: true)
        ];

        Assert.All(here, each =>
        {
            string whole = each.Headline + " " + each.Because;
            Assert.DoesNotContain("Windows", whole, StringComparison.Ordinal);
            Assert.DoesNotContain("This PC", whole, StringComparison.Ordinal);
            Assert.EndsWith("Linux said: no", whole, StringComparison.Ordinal);
        });
        Assert.DoesNotContain("Windows", Refusals.AFileIsTooBigForFat("/media/s", "a.bin", 1).Because, StringComparison.Ordinal);
        Assert.Equal("Drives: Linux listed none.", TheDrivesWrittenDown.InWords([]));
        Assert.Equal("Appearance: following the system", new ChoosingTheLook(null, _ => { }).InWords);
        Assert.EndsWith(
            "waiting 45 s for Linux to let it be read.",
            new CheckProgress(4, 100, "a.exe", Waited: 45).ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_folder_on_the_disc_has_no_semicolon_because_the_image_would_lose_it()
    {
        Assert.Equal("Steins Gate", OnTheDisc.Tidied("Steins;Gate"));
        Assert.Equal("02 - Steins Gate", OnTheDisc.FolderFor(2, "Steins;Gate", 2, []));
    }

    [Fact]
    public void What_will_read_the_disc_is_still_Windows()
    {
        Assert.Equal("Windows cannot show that name on a disc", Refusals.ThatNameWillNotSurviveOnTheDisc("a", "b").Headline);
        Assert.StartsWith("Windows cannot play an OGG", Refusals.ThatOggCannotBeRead("a.ogg", "No.").Because, StringComparison.Ordinal);
    }
}

[CollectionDefinition(nameof(OnItsOwn), DisableParallelization = true)]
public sealed class OnItsOwn;
