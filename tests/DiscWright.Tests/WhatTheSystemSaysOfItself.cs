using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// The sentences that speak of the computer DiscWright runs on, letter for
/// letter as they are on Windows.
/// </summary>
public sealed class WhatTheSystemSaysOfItself
{
    [Fact]
    public void On_Windows_not_one_letter_is_different()
    {
        Assert.Equal(
            "AutoRun reads a disc's name in this machine's codepage and has no Unicode at all, so this is what "
                + "This PC will show. The menu, the cover and the files are unaffected: it is only the name on the disc.",
            Refusals.ThatNameWillNotSurviveOnTheDisc("a", "b").Because);
        Assert.Equal(
            "Something is still using x.iso. If it was mounted to look inside, eject it first: right-click the drive in This PC "
                + "and choose Eject, then build again." + Environment.NewLine + Environment.NewLine + "Windows said: no",
            Refusals.TheOldImageWillNotMoveAside("x.iso", "no").Because);
        Assert.Equal("Windows could not make the image", Refusals.WindowsCouldNotMakeTheImage("no").Headline);
        Assert.Equal("Windows said: no", Refusals.WindowsCouldNotMakeTheImage("no").Because);
        Assert.EndsWith("The disc folder is whole. Windows said: no", Refusals.TheImageCouldNotBeWritten("x.iso", "no").Because, StringComparison.Ordinal);
        Assert.Equal(
            "Usually that means the tray is empty or the disc is still being read. Windows said: no",
            Refusals.ThatDriveSaidNothing("E:", "no").Because);
        Assert.Equal("Windows let go of E: part way through", Refusals.WindowsLetGoOfTheDrive("E:", "no").Headline);
        Assert.EndsWith("reopening DiscWright clears it. Windows said: no", Refusals.WindowsLetGoOfTheDrive("E:", "no").Because, StringComparison.Ordinal);
        Assert.Equal("The disc in it may now be unusable. Windows said: no", Refusals.TheDriveCouldNotWriteIt("E:", "no").Because);
        Assert.EndsWith(
            "and so does this one once Windows has formatted it as one of those, which erases everything on it.",
            Refusals.AFileIsTooBigForFat("E:", "a.bin", 1).Because, StringComparison.Ordinal);
        Assert.Equal(
            "It is read to copy what is on it, and Windows would not open it. Building the disc again makes a new one. Windows said: no",
            Refusals.TheImageWouldNotOpen("x.iso", "no").Because);
        Assert.EndsWith("as it was. Windows said: no", Refusals.TheCopyDidNotFinish("E:", "no", tidied: true).Because, StringComparison.Ordinal);
        Assert.EndsWith("taken off again. Windows said: no", Refusals.TheCopyDidNotFinish("E:", "no", tidied: false).Because, StringComparison.Ordinal);
        Assert.Equal("Drives: Windows listed none.", TheDrivesWrittenDown.InWords([]));
    }
}
