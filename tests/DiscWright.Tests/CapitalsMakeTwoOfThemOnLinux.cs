using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// To Linux <c>Duke</c> and <c>duke</c> are two folders, and to Windows one.
/// Each test asks it of a path from each system, because what Windows says
/// must stay as it was.
/// </summary>
public sealed class CapitalsMakeTwoOfThemOnLinux
{
    [Theory]
    [InlineData("/games/Duke", "/games/duke", false)]
    [InlineData(@"C:\games\Duke", @"c:\GAMES\duke", true)]
    public void A_set_of_paths_keeps_both_or_one(string one, string other, bool same)
    {
        Assert.Equal(same, APath.Comparer.Equals(one, other));
        Assert.Equal(same ? 1 : 2, new HashSet<string>([one, other], APath.Comparer).Count);

        // Two that are one have to be found in the same place of a set.
        Assert.Equal(APath.Comparer.GetHashCode(one), APath.Comparer.GetHashCode(other));
        Assert.False(APath.Comparer.Equals(null, one));
        Assert.True(APath.Comparer.Equals(null, null));
    }

    [Theory]
    [InlineData("/games/Duke", false)]
    [InlineData(@"C:\games\Duke", true)]
    public void A_file_taken_off_takes_the_other_one_only_on_Windows(string folder, bool same)
    {
        GameFolder game = AGame(folder, "Readme.txt", "README.TXT", "game.exe");

        Assert.Equal(
            same ? ["game.exe"] : ["README.TXT", "game.exe"],
            game.Without("Readme.txt").Files.Select(file => file.RelativePath));
        Assert.Equal(same, game.Holds("GAME.EXE"));
        Assert.True(game.Holds("game.exe"));
    }

    [Theory]
    [InlineData("/games/Duke", false)]
    [InlineData(@"C:\games\Duke", true)]
    public void A_row_not_ticked_leaves_off_its_own_file(string folder, bool same)
    {
        GameFolder game = AGame(folder, "Readme.txt", "README.TXT", "game.exe");
        AThingOnTheDisc branch = TheTreeOfWhatGoesOn.For(game, []);

        branch.EveryThing().First(each => each.ItsPath == "Readme.txt").IsOn = false;
        string[] kept = [.. branch.AsChosen(game).Files.Select(file => file.RelativePath)];

        // On Windows the two cannot stand in one folder. One row still ticked
        // says the name stays, as it always did.
        Assert.Equal(same ? ["Readme.txt", "README.TXT", "game.exe"] : ["README.TXT", "game.exe"], kept);
    }

    [Theory]
    [InlineData("/a/Patch.exe", "/a/patch.exe", false)]
    [InlineData(@"C:\a\Patch.exe", @"C:\a\patch.exe", true)]
    public void An_add_on_is_moved_by_its_own_name(string one, string asked, bool found)
    {
        AddOn[] two = [new(0, one, "One", 1), new(0, "/a/Other.exe", "Other", 1)];

        Assert.Equal(found, AddOn.WithOneMoved(two, 0, asked, "/a/Other.exe", after: true) is not null);
    }

    [Theory]
    [InlineData("/games/Duke", "/games/duke", false)]
    [InlineData(@"C:\games\Duke", @"C:\games\duke", true)]
    public void What_was_kept_for_a_game_belongs_to_that_folder(string kept, string folder, bool same)
    {
        Assert.Equal(same, new KeptThoughGone(kept, Beside: "a.txt").IsOf(AGame(folder, "game.exe")));
        Assert.True(new KeptThoughGone(kept + (kept[0] == '/' ? "/" : "\\"), Beside: "a.txt").IsOf(AGame(kept, "game.exe")));
    }

    [Theory]
    [InlineData("/games/Duke", "/games/duke", false)]
    [InlineData(@"C:\games\Duke", @"C:\games\duke", true)]
    public void A_game_beside_the_other_goes_on_the_list_on_its_own(string one, string other, bool same)
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.Adding.Add(AGame(one, "game.exe"));

        Assert.Equal(same, screen.Adding.IsOnAlready(other));
        Assert.True(screen.Adding.IsOnAlready(one));
    }

    [Fact]
    public void A_tick_is_remembered_for_the_file_it_was_on()
    {
        GameFolder game = AGame("/games/Duke", "Readme.txt", "README.TXT", "game.exe");
        AThingOnTheDisc before = TheTreeOfWhatGoesOn.For(game, []);
        before.EveryThing().First(each => each.ItsPath == "Readme.txt").IsOn = false;

        AThingOnTheDisc again = TheTreeOfWhatGoesOn.For(game, []).Remembering(before);

        Assert.Equal(["Readme.txt"], again.EveryThing().Where(each => each.IsOn == false).Select(each => each.ItsPath));
    }

    [Theory]
    [InlineData("/games/Duke", new[] { "README.TXT" })]
    [InlineData(@"C:\games\Duke", new string[0])]
    public void What_was_left_behind_is_what_the_game_did_not_take(string folder, string[] left)
    {
        GameFolder game = AGame(folder, "Readme.txt", "game.exe");
        FolderListing listing = new(folder, [.. game.Files, new ListedFile("README.TXT", 1)]);

        Assert.Equal(left, WhatWasLeftBehind.In(listing, game, null).Select(each => each.File.RelativePath));
    }

    private static GameFolder AGame(string folder, params string[] files) => new(
        folder, GameKind.FilesOnly, "Duke", "Duke", null, [.. files.Select(name => new ListedFile(name, 1))], [], null);
}
