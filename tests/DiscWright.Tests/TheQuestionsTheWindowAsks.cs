using DiscWright.Core;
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
                "Leave this alone")
            {
                IfClosed = AnAnswer.TheOtherWay,
                ThrowsSomethingAway = AnAnswer.TheLikelyOne,
            },
            WhatTheWindowAsks.ToReplaceWhatIsHere());

    [Fact]
    public void Another_look_names_its_file_and_says_what_goes() =>
        Assert.Equal(
            new AQuestion(
                "Put Stone.dwlook on the menu?",
                "The background, the font, the colours and how the menu was arranged are replaced. "
                    + "To be able to go back, keep the look it has now first, under Artwork, music and extras.",
                "Use this look",
                "Leave the menu alone")
            {
                IfClosed = AnAnswer.TheOtherWay,
                ThrowsSomethingAway = AnAnswer.TheLikelyOne,
            },
            WhatTheWindowAsks.ToWearAnotherLook("Stone.dwlook"));

    [Fact]
    public void Starting_a_new_disc_offers_to_keep_what_is_here() =>
        Assert.Equal(
            new AQuestion(
                "Start a new disc?",
                "What is on the screen now goes: the games, the name, the artwork and the manual. "
                    + "Nothing already built or burned is touched. A folder you chose for the discs stays; "
                    + "one that was only suggested from the game goes with it.",
                "Keep what is here",
                "Start a new disc")
            {
                // Closing it used to start a new disc: xniwo, 12 December 2026.
                IfClosed = AnAnswer.TheLikelyOne,
                ThrowsSomethingAway = AnAnswer.TheOtherWay,
            },
            WhatTheWindowAsks.ToStartANewDisc());

    [Fact]
    public void Erasing_names_what_is_in_which_drive() =>
        Assert.Equal(
            new AQuestion(
                "Erase the DVD-RW in D:?",
                "Everything on it goes, and it cannot be got back. A quick erase takes under a minute, and "
                    + "then the disc can be written to again.",
                "Leave it alone",
                "Erase it")
            {
                // Closing it used to erase the disc.
                IfClosed = AnAnswer.TheLikelyOne,
                ThrowsSomethingAway = AnAnswer.TheOtherWay,
            },
            WhatTheWindowAsks.ToErase("DVD-RW", "D:"));

    [Fact]
    public void The_tray_names_its_drive() =>
        Assert.Equal(
            new AQuestion(
                "Push the tray of E: shut",
                "The disc is written, and E: has pushed it out so it can be read back properly. "
                    + "This drive cannot pull its own tray in. Once it is shut, every file on the disc is checked.",
                "The tray is shut",
                "Do not check it")
            {
                IfClosed = AnAnswer.TheOtherWay,
            },
            WhatTheWindowAsks.ToPushTheTrayShut("E:"));

    [Fact]
    public void An_add_on_on_its_own_names_its_installer()
    {
        AQuestion asked = WhatTheWindowAsks.AboutAnAddOnOnItsOwn("setup_some_dlc.exe");

        Assert.Equal("That looks like an add-on, not a game", asked.Headline);
        Assert.StartsWith("setup_some_dlc.exe installs onto a game rather than being one.", asked.Because, StringComparison.Ordinal);
        Assert.Equal(("Leave it for now", "Put it on anyway"), (asked.TheLikelyOne, asked.TheOtherWay));

        // Closed, it is left off: it used to go on anyway.
        Assert.Equal((AnAnswer.TheLikelyOne, (AnAnswer?)null), (asked.IfClosed, asked.ThrowsSomethingAway));
    }

    public static TheoryData<string, AQuestion> EveryQuestionThatCanBeMadeWithoutAScreen => new()
    {
        { "replacing what is on the window", WhatTheWindowAsks.ToReplaceWhatIsHere() },
        { "starting a new disc", WhatTheWindowAsks.ToStartANewDisc() },
        { "wearing another look", WhatTheWindowAsks.ToWearAnotherLook("Stone.dwlook") },
        { "erasing", WhatTheWindowAsks.ToErase("DVD-RW", "D:") },
        { "the tray", WhatTheWindowAsks.ToPushTheTrayShut("D:") },
        { "an add-on", WhatTheWindowAsks.AboutAnAddOnOnItsOwn("setup_dlc.exe") },
        {
            "whether a folder is the missing game", WhatTheWindowAsks.WhetherItIsThatGame(
                new AGameNotFound(new ProjectEntry(@"D:\Duke", "Duke", "Duke", null, false, -1, false), []),
                new GameFolder(@"E:\Sam", GameKind.FilesOnly, "Sam", "Sam", null, [], [], null))
        },
        { "a folder of one game", TakingFoldersOn.AboutTheGamesInside(@"C:\Various", ["Duke"], 1) },
        { "a folder of games", TakingFoldersOn.AboutTheGamesInside(@"C:\Various", ["Duke", "Doom"], 0) },
        { "a folder of games and other things", TakingFoldersOn.AboutTheGamesInside(@"C:\Various", ["Duke", "Doom"], 2, ["Covers", "Zines"]) },
        { "what may be a game", TakingFoldersOn.AboutWhatMayBeAGame(["Paper"]) },
        { "what may be games", TakingFoldersOn.AboutWhatMayBeAGame(["Paper", "Quake"]) },
        { "the next blank", WhatASetAsks.ForTheNextBlank(new WhichDisc.OfASet(2, 3), "D:") },
        { "carrying on a set", WhatASetAsks.WhetherToCarryOn(2, 3) },
        { "a preview of a set", WhatAPreviewAsks.ForASetOf(3)! },
        { "a preview of a shared set", WhatAPreviewAsks.ForASetSeveralGamesShare(3, 2)! },
    };

    [Theory]
    [MemberData(nameof(EveryQuestionThatCanBeMadeWithoutAScreen))]
    public void Closing_a_question_never_throws_anything_away(string which, AQuestion asked)
    {
        Assert.NotNull(which);
        Assert.NotEqual(asked.ThrowsSomethingAway, asked.IfClosed);
    }

    [Theory]
    [InlineData(AnAnswer.TheLikelyOne, "Yes")]
    [InlineData(AnAnswer.TheOtherWay, "No")]
    public void An_answer_has_the_words_on_its_button(AnAnswer answer, string words) =>
        Assert.Equal(words, new AQuestion("?", "", "Yes", "No").Words(answer));

    [Fact]
    public void The_dialog_answers_what_closing_means_and_puts_red_where_the_question_says()
    {
        // Nothing here can build the window, so its code is read off disk,
        // like the other guards over the code behind. What it does on the
        // screen is proved on the test machine, by closing the question.
        string asking = File.ReadAllText(Repository.File("src", "DiscWright.App", "WorthAsking.xaml.cs"));
        string markup = File.ReadAllText(Repository.File("src", "DiscWright.App", "WorthAsking.xaml"));

        // Closed without an answer, it is the one the question names, and
        // never ShowDialog's false, which was the other way.
        Assert.Contains("AnAnswer answer = asking._answered ?? question.IfClosed;", asking, StringComparison.Ordinal);
        Assert.DoesNotContain("ShowDialog() == true", asking, StringComparison.Ordinal);

        // Red on the one that throws something away, plain on the other, and
        // Enter on the one that does not.
        Assert.Contains("TheLikelyOneButton.Style = (Style)FindResource(likelyIsRisky ? \"Risky\" : \"Ordinary\");", asking, StringComparison.Ordinal);
        Assert.Contains("TheOtherWayButton.Style = (Style)FindResource(likelyIsRisky ? \"Ordinary\" : \"Risky\");", asking, StringComparison.Ordinal);
        Assert.Contains("TheLikelyOneButton.IsDefault = !likelyIsRisky;", asking, StringComparison.Ordinal);
        Assert.Contains("TheOtherWayButton.IsDefault = likelyIsRisky;", asking, StringComparison.Ordinal);

        // And Esc closes it, which it did not.
        Assert.Contains("<KeyBinding Key=\"Escape\" Command=\"Close\" />", markup, StringComparison.Ordinal);
        Assert.Contains("<CommandBinding Command=\"Close\" Executed=\"ShutWithoutAnAnswer\" />", markup, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_question_the_window_asks_goes_through_its_one_Ask()
    {
        // So whatever a question has to say about how it is asked, every
        // question says it, and the dialog hears it in one place.
        // The top line, the list and the foot are panels of their own, each
        // with an Ask of its own that is the same one line.
        Dictionary<string, string[]> asked = new(StringComparer.Ordinal)
        {
            ["TheTopLine.xaml.cs"] =
            [
                "Ask(WhatTheWindowAsks.ToReplaceWhatIsHere())",
                "Ask(WhatTheWindowAsks.ToStartANewDisc())"
            ],
            ["MainWindow.xaml.cs"] = ["Ask(crowd)"],
            ["TheListOfGames.xaml.cs"] =
            [
                "Ask(WhatTheWindowAsks.AboutAnAddOnOnItsOwn(game.Installer?.Name))",
                "Ask(TakingFoldersOn.AboutTheGamesInside(folder, inside, loose, noGames))"
            ],
            ["TheFoot.xaml.cs"] =
            [
                "Ask(WhatTheWindowAsks.ToErase(only.Holding, only.Drive))",
                "Ask(WhatTheWindowAsks.ToPushTheTrayShut(drive.Drive))"
            ]
        };

        foreach ((string file, string[] questions) in asked)
        {
            string code = File.ReadAllText(Repository.File("src", "DiscWright.App", file));

            Assert.Single(System.Text.RegularExpressions.Regex.Matches(code, @"WorthAsking\.Ask\("));
            Assert.Contains("private bool Ask(AQuestion question) =>", code, StringComparison.Ordinal);

            Assert.All(questions, question => Assert.Contains(question, code, StringComparison.Ordinal));
        }
    }
}
