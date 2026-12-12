using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// A drop, carried through to the ticks: only what was dropped goes on when
/// only that was meant, and a game that needs its folder keeps all of it.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 12 December 2026: one note dragged off the desktop
/// put the whole desktop on.
/// </remarks>
public class TakingADrop
{
    private const string Desktop = @"C:\Users\x\Desktop";

    [Fact]
    public void A_dropped_note_goes_on_alone_with_the_rest_of_its_folder_unticked()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();

        Drop(window, AFolderOfFiles(Desktop, "note.txt", "game.exe", "photo.jpg"), [@"C:\Users\x\Desktop\note.txt"]);

        Assert.Equal(["note.txt"], Ticked(window));
    }

    [Fact]
    public void A_second_note_from_the_same_folder_is_ticked_as_well_not_instead()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        GameFolder desktop = AFolderOfFiles(Desktop, "note.txt", "game.exe", "photo.jpg");

        Drop(window, desktop, [@"C:\Users\x\Desktop\note.txt"]);
        Drop(window, desktop, [@"C:\Users\x\Desktop\photo.jpg"]);

        Assert.Equal(["note.txt", "photo.jpg"], Ticked(window));
    }

    [Fact]
    public void A_note_from_a_folder_on_already_is_not_handed_to_the_adding_road()
    {
        // Which stops to say the folder is on already and there is nothing
        // to add, when there is. Seen with a real drag on the VM.
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        GameFolder desktop = AFolderOfFiles(Desktop, "note.txt", "game.exe", "photo.jpg");
        Drop(window, desktop, [@"C:\Users\x\Desktop\note.txt"]);
        bool asked = false;

        window.Adding.TakeTheDrop(WhatWasDropped.Read([@"C:\Users\x\Desktop\photo.jpg"], _ => false), _ => asked = true);

        Assert.False(asked);
        Assert.Equal(["note.txt", "photo.jpg"], Ticked(window));
    }

    [Fact]
    public void A_dropped_program_keeps_its_whole_folder()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();

        Drop(window, AFolderOfFiles(Desktop, "note.txt", "game.exe"), [@"C:\Users\x\Desktop\game.exe"]);

        Assert.Equal(["game.exe", "note.txt"], Ticked(window));
    }

    [Fact]
    public void A_note_out_of_a_GOG_download_leaves_the_download_whole()
    {
        // Its installer unticked, the entry would install nothing.
        MakeADisc window = TheMainWindowWithoutAWindow.New();
        ListedFile installer = new("setup_duke.exe", 1000);
        ListedFile readme = new("readme.txt", 10);
        GameFolder duke = new(@"C:\games\Duke", GameKind.GogInstaller, "Duke", "Duke", installer, [installer, readme], [], null);

        Drop(window, duke, [@"C:\games\Duke\readme.txt"]);

        Assert.Equal(["readme.txt", "setup_duke.exe"], Ticked(window));
    }

    [Fact]
    public void A_note_the_folder_turns_out_not_to_hold_unticks_nothing()
    {
        // Gone between the drag and the reading, say. Unticking everything
        // else would leave a game with nothing on it.
        MakeADisc window = TheMainWindowWithoutAWindow.New();

        Drop(window, AFolderOfFiles(Desktop, "game.exe", "photo.jpg"), [@"C:\Users\x\Desktop\note.txt"]);

        Assert.Equal(["game.exe", "photo.jpg"], Ticked(window));
    }

    [Fact]
    public void The_game_left_on_the_disc_has_only_the_note_and_no_program_to_play()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New();

        Drop(window, AFolderOfFiles(Desktop, "note.txt", "game.exe", "photo.jpg"), [@"C:\Users\x\Desktop\note.txt"]);

        GameFolder chosen = Assert.Single(window.Games);
        Assert.Equal(["note.txt"], chosen.Files.Select(file => file.RelativePath));
        Assert.Empty(chosen.LauncherCandidates);
    }

    private static void Drop(MakeADisc window, GameFolder game, string[] dropped) =>
        window.Adding.TakeTheDrop(
            WhatWasDropped.Read(dropped, _ => false),
            folders =>
            {
                Assert.Equal([game.Path], folders);
                Assert.False(window.Adding.IsOnAlready(game.Path));

                window.Adding.Add(game);
            });

    private static string[] Ticked(MakeADisc window) =>
    [
        .. window.WhatGoesOnIt
            .SelectMany(game => game.EveryThing())
            .Where(thing => thing.IsOn == true)
            .Select(thing => thing.ItsPath)
            .Order(StringComparer.Ordinal)
    ];

    private static GameFolder AFolderOfFiles(string path, params string[] names)
    {
        ListedFile[] files = [.. names.Select(name => new ListedFile(name, 100))];
        ListedFile[] programs = [.. files.Where(file => file.Name.EndsWith(".exe", StringComparison.Ordinal))];

        return new GameFolder(
            path,
            programs.Length > 0 ? GameKind.FilesWithLauncher : GameKind.FilesOnly,
            "Desktop",
            "Desktop",
            null,
            files,
            programs,
            null);
    }
}
