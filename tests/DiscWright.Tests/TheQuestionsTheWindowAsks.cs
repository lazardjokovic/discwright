using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// The questions the window asks of its own accord, and that every question
/// the window asks reaches the one dialog through one place.
/// </summary>
public class TheQuestionsTheWindowAsks
{
    [Fact]
    public void Replacing_what_is_on_the_window_offers_to_open_it_or_leave_this_alone() =>
        Assert.Equal(
            new AQuestion(
                "Replace what is on the window?",
                "Opening a disc puts its games, its name and its settings here, and takes away what is here now. "
                    + "Nothing on disk is touched either way.",
                "Open it",
                "Leave this alone"),
            WhatTheWindowAsks.ToReplaceWhatIsHere());

    [Fact]
    public void Starting_a_new_disc_offers_to_keep_what_is_here() =>
        Assert.Equal(
            new AQuestion(
                "Start a new disc?",
                "What is on the screen now goes: the games, the name, the artwork and the manual. "
                    + "Nothing already built or burned is touched. A folder you chose for the discs stays; "
                    + "one that was only suggested from the game goes with it.",
                "Keep what is here",
                "Start a new disc"),
            WhatTheWindowAsks.ToStartANewDisc());

    [Fact]
    public void Erasing_names_what_is_in_which_drive() =>
        Assert.Equal(
            new AQuestion(
                "Erase the DVD-RW in D:?",
                "Everything on it goes, and it cannot be got back. A quick erase takes under a minute, and "
                    + "then the disc can be written to again.",
                "Leave it alone",
                "Erase it"),
            WhatTheWindowAsks.ToErase("DVD-RW", "D:"));

    [Fact]
    public void The_tray_names_its_drive() =>
        Assert.Equal(
            new AQuestion(
                "Push the tray of E: shut",
                "The disc is written, and E: has pushed it out so it can be read back properly. "
                    + "This drive cannot pull its own tray in. Once it is shut, every file on the disc is checked.",
                "The tray is shut",
                "Do not check it"),
            WhatTheWindowAsks.ToPushTheTrayShut("E:"));

    [Fact]
    public void An_add_on_on_its_own_names_its_installer()
    {
        AQuestion asked = WhatTheWindowAsks.AboutAnAddOnOnItsOwn("setup_some_dlc.exe");

        Assert.Equal("That looks like an add-on, not a game", asked.Headline);
        Assert.StartsWith("setup_some_dlc.exe installs onto a game rather than being one.", asked.Because, StringComparison.Ordinal);
        Assert.Equal(("Leave it for now", "Put it on anyway"), (asked.TheLikelyOne, asked.TheOtherWay));
    }

    [Fact]
    public void Every_question_the_window_asks_goes_through_its_one_Ask()
    {
        // So whatever a question has to say about how it is asked, every
        // question says it, and the dialog hears it in one place.
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "MainWindow.xaml.cs"));

        Assert.Single(System.Text.RegularExpressions.Regex.Matches(code, @"WorthAsking\.Ask\("));
        Assert.Contains("private bool Ask(AQuestion question) =>", code, StringComparison.Ordinal);

        foreach (string asked in new[]
        {
            "Ask(WhatTheWindowAsks.ToReplaceWhatIsHere())",
            "Ask(WhatTheWindowAsks.ToStartANewDisc())",
            "Ask(WhatTheWindowAsks.ToErase(only.Holding, only.Drive))",
            "Ask(WhatTheWindowAsks.ToPushTheTrayShut(drive.Drive))",
            "Ask(WhatTheWindowAsks.AboutAnAddOnOnItsOwn(game.Installer?.Name))",
            "Ask(TakingFoldersOn.AboutTheGamesInside(folder, inside, loose))"
        })
        {
            Assert.Contains(asked, code, StringComparison.Ordinal);
        }
    }
}
