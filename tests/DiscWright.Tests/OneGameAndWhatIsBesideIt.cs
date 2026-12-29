using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// What sits beside the one game folder in a folder, as that game's extras,
/// and how the question about it is worded.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 12 December 2026: a GOG download in a folder of its
/// own with other things beside it went on as one Copy and Play entry, and the
/// mock-up had the game as the entry and the rest as its extras.
/// </remarks>
public class OneGameAndWhatIsBesideIt
{
    [Fact]
    public void Leaves_out_the_game_s_own_files_and_gathers_a_folder_as_one()
    {
        FolderListing outer = new(@"C:\Various",
        [
            new ListedFile(@"Duke\setup_duke.exe", 15_000),
            new ListedFile(@"Duke\readme_duke.txt", 10),
            new ListedFile(@"Boxshelf\a.png", 100),
            new ListedFile(@"Boxshelf\b\c.png", 200),
            new ListedFile("notes.txt", 5)
        ]);

        IReadOnlyList<GameExtra> beside = WhatWasLeftBehind.BesideTheGame(outer, "Duke");

        Assert.Equal(
            [(@"C:\Various\Boxshelf", 2, 300L), (@"C:\Various\notes.txt", 1, 5L)],
            beside.Select(own => (own.Path, own.Files, own.Bytes)).OrderBy(own => own.Path, StringComparer.Ordinal));
    }

    [Fact]
    public void A_folder_that_only_starts_like_the_game_s_is_not_the_game_s()
    {
        // "Duke Extras" begins with "Duke", and is still beside it.
        FolderListing outer = new(@"C:\Various",
        [
            new ListedFile(@"Duke\setup_duke.exe", 15_000),
            new ListedFile(@"Duke Extras\poster.png", 100)
        ]);

        Assert.Equal(@"C:\Various\Duke Extras", Assert.Single(WhatWasLeftBehind.BesideTheGame(outer, "Duke")).Path);
    }

    [Fact]
    public void A_manual_is_the_manual_and_anything_else_an_extra_even_a_program()
    {
        FolderListing outer = new(@"C:\Various",
        [
            new ListedFile(@"Duke\setup_duke.exe", 15_000),
            new ListedFile("Duke Manual.pdf", 300),
            new ListedFile("tool.exe", 300)
        ]);

        Assert.Equal(
            [(@"C:\Various\Duke Manual.pdf", GameExtraKind.Manual), (@"C:\Various\tool.exe", GameExtraKind.Extra)],
            WhatWasLeftBehind.BesideTheGame(outer, "Duke").Select(own => (own.Path, own.Kind)).OrderBy(own => own.Path, StringComparer.Ordinal));
    }

    [Fact]
    public void A_game_further_down_leaves_what_is_beside_it_on_the_way()
    {
        FolderListing outer = new(@"C:\Various",
        [
            new ListedFile(@"games\Duke\setup_duke.exe", 15_000),
            new ListedFile(@"games\list.txt", 10)
        ]);

        Assert.Equal(@"C:\Various\games", Assert.Single(WhatWasLeftBehind.BesideTheGame(outer, @"games\Duke")).Path);
    }

    [Theory]
    [InlineData(1, "1 other thing sits", "that thing goes")]
    [InlineData(4, "4 other things sit", "those go")]
    public void The_question_for_one_game_names_it_and_counts_what_is_beside_it(int loose, string sits, string goes)
    {
        AQuestion asked = TakingFoldersOn.AboutTheGamesInside(@"C:\Various\", ["Duke"], loose);

        Assert.Equal("That folder holds one game", asked.Headline);
        Assert.Contains("Various is not a game itself. Duke inside it is, and " + sits + " beside it.", asked.Because, StringComparison.Ordinal);
        Assert.Contains(goes + " on as its extras", asked.Because, StringComparison.Ordinal);
        Assert.Equal("Add Duke, the rest as its extras", asked.TheLikelyOne);
        Assert.Equal("Add it as one game", asked.TheOtherWay);
        // Closing it means the likely one; nothing wears red.
        Assert.Equal((AnAnswer.TheLikelyOne, (AnAnswer?)null), (asked.IfClosed, asked.ThrowsSomethingAway));
    }

    [Fact]
    public void The_question_for_several_games_says_what_it_always_said()
    {
        AQuestion asked = TakingFoldersOn.AboutTheGamesInside(@"C:\downloads", ["Celeste", "Hades"], 2);

        Assert.Equal("That folder holds 2 games", asked.Headline);
        Assert.Equal(
            "downloads is not a game itself, it is where these are kept. Added separately they each get their own "
                + "entry on the disc and its menu. Added as one, the disc holds a single entry named after the "
                + "folder, with everything inside it. The 2 files sitting loose in it go on the disc either way.",
            asked.Because);
        Assert.Equal("Add all 2 separately", asked.TheLikelyOne);
        Assert.Equal("Add it as one game", asked.TheOtherWay);
    }

    [Fact]
    public void The_window_asks_in_those_words()
    {
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml.cs"));

        Assert.Contains("Ask(TakingFoldersOn.AboutTheGamesInside(folder, inside, loose, noGames))", code, StringComparison.Ordinal);
    }
}
