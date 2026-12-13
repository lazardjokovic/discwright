using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// Turning what a project file says back into a disc that could be built.
/// </summary>
public class ReopeningAProject : IDisposable
{
    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "dw-reopen-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void Reads_the_games_again_rather_than_trusting_the_file()
    {
        string game = AGameFolder("Hollow Knight", "setup_hollow_knight.exe");

        Reopened back = Reopen(AProjectNaming(game));

        Assert.True(back.WholeAgain);
        GameFolder found = Assert.Single(back.Project.Games);

        // Read off the disk, not out of the file: the file holds a path and
        // nothing else about what is in it.
        Assert.NotEmpty(found.Files);
        Assert.Equal(game, found.Path);
    }

    [Fact]
    public void Keeps_the_name_somebody_typed()
    {
        string game = AGameFolder("Hollow Knight", "setup_hollow_knight.exe");

        Reopened back = Reopen(AProjectWhoseGameIsCalled(game, "My Favourite Game"));

        Assert.Equal("My Favourite Game", Assert.Single(back.Project.Games).Name);
    }

    [Fact]
    public void Says_which_game_is_not_where_it_was_and_opens_the_rest()
    {
        string here = AGameFolder("Still Here", "setup_still_here.exe");
        string moved = Path.Combine(_root, "gone away");

        Reopened back = Reopen(AProjectNaming(here, moved));

        // The commonest thing that happens to a project a year later, and
        // refusing the whole disc over one game somebody moved would be a poor
        // answer to it.
        Assert.False(back.WholeAgain);
        Assert.True(back.AnythingLeft);
        Assert.Single(back.Project.Games);
        Assert.Equal([moved], back.Gone);
        Assert.Contains("not where it was", back.InWords, StringComparison.Ordinal);
    }

    [Fact]
    public void Says_when_none_of_it_is_there_any_more()
    {
        Reopened back = Reopen(AProjectNaming(Path.Combine(_root, "one"), Path.Combine(_root, "two")));

        Assert.False(back.AnythingLeft);
        Assert.Contains("None of the 2", back.InWords, StringComparison.Ordinal);

        // But both are kept, to be found: the window opens with them in red
        // rather than refusing, since 13 December 2026.
        Assert.True(back.AnythingToShow);
        Assert.Equal(2, back.NotFound.Count);
    }

    [Fact]
    public void Keeps_a_game_not_found_whole_with_its_add_ons()
    {
        string here = AGameFolder("Still Here", "setup_still_here.exe");
        string moved = Path.Combine(_root, "gone away");
        string patch = Path.Combine(moved, "patch_gone_1_to_2.exe");

        OpenedProject opened = Open($$"""
            {
              "Label": "A SET",
              "Games": [
                { "Folder": {{Json(moved)}}, "GameName": "Typed Name", "MatchName": "Gone", "OwnExtras": [{{Json(Path.Combine(moved, "maps"))}}] },
                { "Folder": {{Json(here)}} },
                { "Folder": {{Json(moved)}}, "Kind": "AddOn", "Parent": 0, "Setup": {{Json(patch)}} }
              ]
            }
            """);

        Reopened back = Reopen(opened);

        AGameNotFound missing = Assert.Single(back.NotFound);
        Assert.Equal("Typed Name", missing.Name);
        Assert.Equal("Gone", missing.Game.MatchName);
        Assert.Equal(Path.Combine(moved, "maps"), Assert.Single(missing.Game.OwnOrNone).Path);
        Assert.Equal(patch, Assert.Single(missing.AddOns).Installer);

        // Still named as gone, for anything that counts what is gone.
        Assert.Equal([moved, patch], back.Gone);
    }

    [Fact]
    public void A_game_not_found_is_written_back_as_it_was_after_the_games_that_came_back()
    {
        string here = AGameFolder("Still Here", "setup_still_here.exe");
        string moved = Path.Combine(_root, "gone away");
        string patch = Path.Combine(moved, "patch_gone_1_to_2.exe");
        Reopened back = Reopen(Open($$"""
            {
              "Label": "A SET",
              "Games": [
                { "Folder": {{Json(moved)}}, "GameName": "Typed Name", "Source": "Files", "OwnManuals": [{{Json(Path.Combine(moved, "m.pdf"))}}] },
                { "Folder": {{Json(here)}} },
                { "Folder": {{Json(moved)}}, "Kind": "AddOn", "Parent": 0, "Setup": {{Json(patch)}} }
              ]
            }
            """));

        OpenedProject again = Open(TheProjectAsJson.Of(
            back.Project with { NotFound = back.NotFound }, "test", "", "", DateTimeOffset.UnixEpoch));

        ProjectEntry game = again.Entries[1];
        Assert.Equal(moved, game.Folder);
        Assert.Equal("Typed Name", game.Name);
        Assert.False(game.WasAGogDownload);
        Assert.Equal(Path.Combine(moved, "m.pdf"), Assert.Single(game.OwnOrNone).Path);

        ProjectEntry addOn = Assert.Single(again.Entries, entry => entry.IsAnAddOn);
        Assert.Equal(1, addOn.BelongsTo);
        Assert.Equal(patch, addOn.Installer);
    }

    [Fact]
    public void Found_again_looks_inside_the_new_folder_for_what_was_inside_the_old_one()
    {
        string moved = Path.Combine(_root, "old place", "Game");
        string elsewhere = Path.Combine(_root, "kept apart", "manual.pdf");
        Reopened back = Reopen(Open($$"""
            {
              "Label": "A DISC",
              "Games": [
                { "Folder": {{Json(moved)}}, "GameName": "Typed Name", "OwnManuals": [{{Json(Path.Combine(moved, "docs", "m.pdf"))}}, {{Json(elsewhere)}}] },
                { "Folder": {{Json(moved)}}, "Kind": "AddOn", "Parent": 0, "Setup": {{Json(Path.Combine(moved, "patch_game_1_to_2.exe"))}} }
              ]
            }
            """));

        string now = AGameFolder("new place", "setup_game.exe");
        Directory.CreateDirectory(Path.Combine(now, "docs"));
        File.WriteAllText(Path.Combine(now, "docs", "m.pdf"), "a manual");
        File.WriteAllText(Path.Combine(now, "patch_game_1_to_2.exe"), "a patch");

        AGameFoundAgain found = Assert.IsType<Outcome<AGameFoundAgain>.Ok>(ReopenAProject.FoundAgain(
            Assert.Single(back.NotFound), now, GameFolderReader.InTheUsualOrder(new NoFacts()),
            new Platform.WindowsFileSystem(), path => File.Exists(path) ? new FileInfo(path).Length : 0)).Value;

        Assert.Equal("Typed Name", found.Game.Name);
        Assert.Equal(now, found.Game.Path);
        Assert.Equal(Path.Combine(now, "docs", "m.pdf"), Assert.Single(found.Game.OwnOrNone).Path);
        Assert.Equal(Path.Combine(now, "patch_game_1_to_2.exe"), Assert.Single(found.AddOns).Path);
        Assert.Equal(0, found.AddOns[0].BelongsTo);

        // Kept outside the game's folder, so looked for where it was, and
        // named rather than refused when it is not there either.
        Assert.Equal([elsewhere], found.StillGone);
    }

    [Fact]
    public void Found_again_refuses_a_folder_that_is_not_a_game()
    {
        string moved = Path.Combine(_root, "old place");
        Reopened back = Reopen(AProjectNaming(moved));
        string empty = Path.Combine(_root, "nothing here");
        Directory.CreateDirectory(empty);

        Outcome<AGameFoundAgain> found = ReopenAProject.FoundAgain(
            Assert.Single(back.NotFound), empty, GameFolderReader.InTheUsualOrder(new NoFacts()),
            new Platform.WindowsFileSystem(), _ => 0);

        Assert.IsType<Outcome<AGameFoundAgain>.No>(found);
    }

    [Fact]
    public void Points_an_add_on_at_the_game_it_belonged_to()
    {
        string first = AGameFolder("First", "setup_first.exe");
        string second = AGameFolder("Second", "setup_second.exe");
        string patch = Path.Combine(second, "patch_second_1_to_2.exe");
        File.WriteAllText(patch, "a patch");

        // The add-on sits in the MIDDLE of the entries, which is where the two
        // ways of counting come apart: the file counts entries and a disc
        // counts games.
        OpenedProject opened = Open($$"""
            {
              "Label": "A SET",
              "Games": [
                { "Folder": {{Json(first)}}, "GameName": "First" },
                { "Folder": {{Json(second)}}, "Kind": "AddOn", "Parent": 2, "Setup": {{Json(patch)}} },
                { "Folder": {{Json(second)}}, "GameName": "Second" }
              ]
            }
            """);

        Reopened back = Reopen(opened);

        Assert.Equal(2, back.Project.Games.Count);

        AddOn attached = Assert.Single(back.Project.AddOnsOrNone);
        Assert.Equal(patch, attached.Path);

        // Entry 2 is game 1. Taking the entry number as the game number would
        // have attached it to nothing.
        Assert.Equal(1, attached.BelongsTo);
        Assert.Equal("Second", back.Project.Games[attached.BelongsTo].Name);
    }

    [Fact]
    public void Drops_an_add_on_whose_game_did_not_come_back()
    {
        string patch = Path.Combine(_root, "patch_gone_1_to_2.exe");
        Directory.CreateDirectory(_root);
        File.WriteAllText(patch, "a patch");

        OpenedProject opened = Open($$"""
            {
              "Games": [
                { "Folder": {{Json(Path.Combine(_root, "not here"))}}, "GameName": "Gone" },
                { "Folder": {{Json(_root)}}, "Kind": "AddOn", "Parent": 0, "Setup": {{Json(patch)}} }
              ]
            }
            """);

        Reopened back = Reopen(opened);

        // An add-on with no game is a button that does nothing.
        Assert.Empty(back.Project.AddOnsOrNone);
        Assert.Contains(patch, back.Gone);
    }

    [Fact]
    public void Names_an_add_on_whose_installer_has_gone_rather_than_attaching_nothing()
    {
        // Found on 13 December 2026 while building Find it...: the game came
        // back, its patch did not, and the patch was attached anyway at 0
        // bytes, a button on the disc with nothing behind it.
        string game = AGameFolder("A Game", "setup_a_game.exe");
        string here = Path.Combine(game, "patch_a_game_1_to_2.exe");
        string gone = Path.Combine(game, "patch_a_game_2_to_3.exe");
        File.WriteAllText(here, "a patch");

        Reopened back = Reopen(AProjectWithAddOns(game, here, gone));

        Assert.Equal(here, Assert.Single(back.Project.AddOnsOrNone).Path);
        Assert.Equal([gone], back.Gone);
        Assert.False(back.WholeAgain);
    }

    [Fact]
    public void Finds_the_parts_beside_an_add_on_s_installer_on_the_real_disk()
    {
        string game = AGameFolder("A Game", "setup_a_game.exe");
        string dlc = Path.Combine(game, "setup_a_game_dlc.exe");
        File.WriteAllText(dlc, "a dlc");
        File.WriteAllText(Path.Combine(game, "setup_a_game_dlc-1.bin"), "part one");
        File.WriteAllText(Path.Combine(game, "setup_a_game_dlc-2.bin"), "the second");
        File.WriteAllText(Path.Combine(game, "setup_a_game_dlc_two-1.bin"), "somebody else's");

        // The game is the installer with the most behind it, so the game
        // has to be the heavier of the two here as it is in life.
        File.WriteAllText(Path.Combine(game, "setup_a_game-1.bin"), new string('x', 100));

        Reopened back = Reopen(AProjectWithAddOns(game, dlc));

        // The file says nothing about parts and never has. They are read
        // off the disk, the way the game's own are.
        Assert.Equal(
            [
                new AddOnPart(Path.Combine(game, "setup_a_game_dlc-1.bin"), 8),
                new AddOnPart(Path.Combine(game, "setup_a_game_dlc-2.bin"), 10)
            ],
            Assert.Single(back.Project.AddOnsOrNone).PartsOrNone);
        Assert.True(back.WholeAgain);
    }

    [Fact]
    public void Folds_a_part_saved_as_an_add_on_of_its_own_into_its_installer()
    {
        string game = AGameFolder("A Game", "setup_a_game.exe");
        string dlc = Path.Combine(game, "setup_a_game_dlc.exe");
        string part = Path.Combine(game, "setup_a_game_dlc-1.bin");
        File.WriteAllText(dlc, "a dlc");
        File.WriteAllText(part, "part one");

        Reopened back = Reopen(AProjectWithAddOns(game, part, dlc));

        // 2.0.4 let a part be attached by hand, which was the only way to
        // get it into Add-ons at all. Twice now would be two files wanting
        // one name.
        AddOn only = Assert.Single(back.Project.AddOnsOrNone);
        Assert.Equal(dlc, only.Path);
        Assert.Equal([part], only.PartsOrNone.Select(each => each.Path));
    }

    [Fact]
    public void Leaves_another_game_s_add_on_alone_even_when_it_is_somebody_s_part()
    {
        string one = AGameFolder("One", "setup_one.exe");
        string two = AGameFolder("Two", "setup_two.exe");
        string dlc = Path.Combine(one, "setup_one_dlc.exe");
        string part = Path.Combine(one, "setup_one_dlc-1.bin");
        File.WriteAllText(dlc, "a dlc");
        File.WriteAllText(part, "part one");

        string another = Path.Combine(one, "setup_one_dlc-2.bin");
        File.WriteAllText(another, "two");

        OpenedProject opened = Open($$"""
            {
              "Games": [
                { "Folder": {{Json(one)}}, "GameName": "One" },
                { "Folder": {{Json(two)}}, "GameName": "Two", "OwnExtras": [{{Json(another)}}] },
                { "Folder": {{Json(one)}}, "Kind": "AddOn", "Parent": 0, "Setup": {{Json(dlc)}} },
                { "Folder": {{Json(one)}}, "Kind": "AddOn", "Parent": 1, "Setup": {{Json(part)}} }
              ]
            }
            """);

        Reopened back = Reopen(opened);

        // Carried by game one's DLC, and that says nothing about game two,
        // whose Add-ons folder is another folder.
        Assert.Equal([(0, dlc), (1, part)], back.Project.AddOnsOrNone.Select(each => (each.BelongsTo, each.Path)));

        // The same for an extra: game two keeps what it was given, and
        // game one's DLC still has both of its parts.
        Assert.Equal([another], back.Project.Games[1].OwnOrNone.Select(each => each.Path));
        Assert.Equal([part, another], back.Project.AddOnsOrNone[0].PartsOrNone.Select(each => each.Path));
    }

    [Fact]
    public void An_add_on_that_is_its_own_game_s_installer_is_the_game_and_not_an_add_on()
    {
        string game = AGameFolder("A Game", "setup_a_game.exe");
        string itself = Path.Combine(game, "setup_a_game.exe");
        string patch = Path.Combine(game, "patch_a_game_1_to_2.exe");
        File.WriteAllText(patch, "a patch");

        Reopened back = Reopen(AProjectWithAddOns(game, itself, patch));

        // 2.0.4 could take a DLC for the game and save the real installer
        // as its add-on. Read again, the folder gives the real game, and
        // attaching it to itself would put it on its own disc twice.
        Assert.Equal([patch], back.Project.AddOnsOrNone.Select(each => each.Path));
    }

    [Fact]
    public void An_add_on_whose_folder_has_gone_comes_back_without_parts_rather_than_failing()
    {
        string game = AGameFolder("A Game", "setup_a_game.exe");
        string elsewhere = Path.Combine(_root, "moved away", "setup_a_game_dlc.exe");

        // Looking for its parts in a folder that is not there used to be the
        // danger, and opening still does not fail over it. Since 13 December
        // 2026 the add-on itself is named as gone rather than attached with
        // no parts and no installer behind it.
        Reopened back = Reopen(AProjectWithAddOns(game, elsewhere));

        Assert.Empty(back.Project.AddOnsOrNone);
        Assert.Equal([elsewhere], back.Gone);
        Assert.Single(back.Project.Games);
    }

    [Theory]
    [InlineData("\"BgAsIs\": false, \"BgFit\": \"Tile\"", BackgroundFit.Tile, false)]
    [InlineData("\"BgAsIs\": false, \"BgFit\": \"Fit\"", BackgroundFit.Fit, false)]
    [InlineData("\"BgAsIs\": true, \"BgFit\": \"Stretch\"", BackgroundFit.Stretch, true)]
    [InlineData("\"BgAsIs\": false, \"BgFit\": \"Fill\"", BackgroundFit.Fill, false)]
    // A file somebody edited into saying two things: the word wins, and
    // the yes or no that comes back agrees with it.
    [InlineData("\"BgAsIs\": true, \"BgFit\": \"Tile\"", BackgroundFit.Tile, false)]
    // And one from before there was a word.
    [InlineData("\"BgAsIs\": true", BackgroundFit.Stretch, true)]
    public void Brings_back_the_way_the_background_fits(string saved, BackgroundFit how, bool asIs)
    {
        string game = AGameFolder("A Game", "setup_a_game.exe");

        Reopened back = Reopen(Open($$"""
            {
              "Label": "A GAME",
              "Games": [{ "Folder": {{Json(game)}} }],
              "Menu": true, "BgPath": "D:\\art\\bg.png", {{saved}}
            }
            """));

        Assert.Equal(how, back.Project.Artwork?.HowItFits);
        Assert.Equal(asIs, back.Project.Artwork?.BackgroundAsIs);
        Assert.Equal(how is BackgroundFit.Fit or BackgroundFit.Tile ? how : null, back.Project.Artwork?.Shape);
    }

    [Fact]
    public void Brings_back_the_part_of_the_background_that_was_framed()
    {
        string game = AGameFolder("A Game", "setup_a_game.exe");

        Reopened back = Reopen(Open($$"""
            {
              "Label": "A GAME",
              "Games": [{ "Folder": {{Json(game)}} }],
              "Menu": true, "BgPath": "D:\\art\\bg.png", "BgAsIs": false,
              "BgKept": { "Across": 0.25, "Down": 1, "Zoom": 3 }
            }
            """));

        Assert.Equal(new KeptPart(0.25, 1, 3), back.Project.Artwork?.Kept);
    }

    [Fact]
    public void A_part_framed_with_no_picture_to_frame_is_dropped()
    {
        // A file somebody edited: a colour, and a part of a picture that is
        // not there. Kept, it would wait for whichever picture came next.
        string game = AGameFolder("A Game", "setup_a_game.exe");

        Reopened back = Reopen(Open($$"""
            {
              "Label": "A GAME",
              "Games": [{ "Folder": {{Json(game)}} }],
              "Menu": true, "BgColour": "#1B3A4B",
              "BgKept": { "Across": 0.25, "Down": 1, "Zoom": 3 }
            }
            """));

        Assert.Equal("#1b3a4b", back.Project.Artwork?.BackgroundColour, ignoreCase: true);
        Assert.Null(back.Project.Artwork?.Kept);
    }

    [Fact]
    public void Brings_back_the_options_and_the_artwork_and_where_it_was_built()
    {
        string game = AGameFolder("A Game", "setup_a_game.exe");

        OpenedProject opened = Open($$"""
            {
              "Label": "A GAME",
              "Games": [{ "Folder": {{Json(game)}} }],
              "Menu": true, "Checksums": true, "LegacyFs": true, "CutFiles": true,
              "IconPath": "D:\\art\\icon.png", "BgPath": "D:\\art\\bg.png", "BgAsIs": true,
              "ManualPath": "D:\\manual.pdf", "ExtraItems": ["D:\\read me.txt"],
              "MusicFile": "D:\\tune.mp3",
              "MoveSoundFile": "D:\\sounds\\move.wav", "PressSoundFile": "D:\\sounds\\press.mp3",
              "MediaKey": "DVD9", "OutDir": "D:\\out"
            }
            """);

        Reopened back = Reopen(opened);

        Assert.Equal("A GAME", back.Project.Label);
        Assert.True(back.Project.Options.CutFiles);
        Assert.Equal(@"D:\art\icon.png", back.Project.Artwork?.IconPath);
        Assert.True(back.Project.Artwork?.BackgroundAsIs);
        Assert.Equal(BackgroundFit.Stretch, back.Project.Artwork?.HowItFits);
        Assert.Equal(@"D:\manual.pdf", back.Project.Extras?.ManualPath);
        Assert.Equal([@"D:\read me.txt"], back.Project.Extras?.Loose);
        Assert.Equal(@"D:\tune.mp3", back.Project.Extras?.MusicPath);
        Assert.Equal(@"D:\sounds\move.wav", back.Project.Extras?.MoveSoundPath);
        Assert.Equal(@"D:\sounds\press.mp3", back.Project.Extras?.PressSoundPath);
        Assert.Equal(Media.Dvd9, back.Medium);
        Assert.Equal(@"D:\out", back.OutputFolder);
    }

    // ------------------------------------------------------------------ helpers

    private static OpenedProject Open(string json) =>
        Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value;

    private static string Json(string path) => System.Text.Json.JsonSerializer.Serialize(path);

    private static OpenedProject AProjectNaming(params string[] folders) =>
        Open($$"""
            { "Label": "A DISC", "Games": [{{string.Join(", ", folders.Select(f => $$"""{ "Folder": {{Json(f)}} }"""))}}] }
            """);

    private static OpenedProject AProjectWithAddOns(string game, params string[] addOns) =>
        Open($$"""
            {
              "Label": "A DISC",
              "Games": [
                { "Folder": {{Json(game)}} }{{string.Concat(addOns.Select(each =>
                    $$""", { "Folder": {{Json(game)}}, "Kind": "AddOn", "Parent": 0, "Setup": {{Json(each)}} }"""))}}
              ]
            }
            """);

    private static OpenedProject AProjectWhoseGameIsCalled(string folder, string called) =>
        Open($$"""
            { "Label": "A DISC", "Games": [{ "Folder": {{Json(folder)}}, "GameName": {{Json(called)}} }] }
            """);

    private static Reopened Reopen(OpenedProject opened) =>
        ReopenAProject.From(
            opened,
            GameFolderReader.InTheUsualOrder(new NoFacts()),
            new Platform.WindowsFileSystem(),
            path => File.Exists(path) ? new FileInfo(path).Length : 0);

    private string AGameFolder(string name, string installer)
    {
        string folder = Path.Combine(_root, name);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, installer), "an installer");
        File.WriteAllText(Path.Combine(folder, installer.Replace(".exe", "-1.bin")), "its parts");

        return folder;
    }

    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }
}
