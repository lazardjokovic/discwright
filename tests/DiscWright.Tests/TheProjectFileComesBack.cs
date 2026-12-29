using DiscWright.Core;
using DiscWright.Core.Staging;

namespace DiscWright.Tests;

/// <summary>
/// Writing <c>discproject.json</c>, and getting the same project back.
/// </summary>
/// <remarks>
/// The round trip is the only guard worth having here. A writer tested against
/// a list of expected field names agrees with whatever the test author believed
/// the reader wanted, which is how a file that nothing can open gets written
/// with full confidence. This writes a project and reads it back with the real
/// reader, so the two cannot drift apart without a test noticing.
/// </remarks>
public class TheProjectFileComesBack
{
    [Fact]
    public void What_was_written_reads_back_as_the_same_project()
    {
        DiscProject was = AProject();

        OpenedProject back = Written(was);

        Assert.Equal("A BIG GAME", back.Label);
        Assert.Equal(TheProjectAsJson.Version, back.Version);
        Assert.Equal("2.0.0", back.MadeBy);
        Assert.Equal("CD", back.MediaKey);
        Assert.Equal(@"F:\out", back.OutputFolder);
    }

    [Fact]
    public void Every_option_comes_back_the_way_it_went_in()
    {
        DiscProject was = AProject() with
        {
            Options = new DiscOptions(
                Checksums: false,
                LegacyFileSystems: true,
                CutFiles: true,
                StartHere: false)
        };

        DiscOptions back = Written(was).Options;

        // Written even when they carry a default, because the reader treats a
        // missing field as "what the version that lacked it did". A writer
        // that leaves out whatever happens to be false is writing a file that
        // means something else.
        Assert.False(back.Checksums);
        Assert.True(back.LegacyFileSystems);
        Assert.True(back.CutFiles);
        Assert.False(back.StartHere);
    }

    [Fact]
    public void The_menus_sounds_come_back_and_a_silent_menu_writes_nothing_for_them()
    {
        DiscProject was = AProject() with
        {
            Extras = new DiscExtras(MoveSoundPath: @"F:\sounds\move.wav", PressSoundPath: @"F:\sounds\press.mp3")
        };

        string json = TheProjectAsJson.Of(was, "2.0.7", "CD", @"F:\out", DateTimeOffset.UtcNow);
        OpenedProject back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value;

        Assert.Equal(@"F:\sounds\move.wav", back.MoveSoundPath);
        Assert.Equal(@"F:\sounds\press.mp3", back.PressSoundPath);

        // Silent, the file says nothing about them, so it is the file 2.0.6
        // would have written, and that one opens as silent.
        string silent = TheProjectAsJson.Of(AProject(), "2.0.7", "CD", @"F:\out", DateTimeOffset.UtcNow);
        Assert.DoesNotContain("SoundFile", silent, StringComparison.Ordinal);

        OpenedProject quiet = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(silent)).Value;
        Assert.Null(quiet.MoveSoundPath);
        Assert.Null(quiet.PressSoundPath);
    }

    [Fact]
    public void Still_tells_older_versions_the_disc_has_a_menu()
    {
        // The PowerShell app and every 2.0 before 2.0.7 read "Menu", and with
        // it missing they would build a disc with none. Every disc has one
        // since 2.0.7, so it is always written true. "OpensByItself" was only
        // ever read by 2.0.7's own first draft, and is not written at all.
        string json = TheProjectAsJson.Of(AProject(), "2.0.7", "CD", @"F:\out", DateTimeOffset.UtcNow);

        using System.Text.Json.JsonDocument written = System.Text.Json.JsonDocument.Parse(json);

        Assert.True(written.RootElement.GetProperty("Menu").GetBoolean());
        Assert.False(written.RootElement.TryGetProperty("OpensByItself", out _));
    }

    [Fact]
    public void Still_tells_v1_the_artwork_goes_on_the_disc()
    {
        string json = TheProjectAsJson.Of(AProject(), "0.12.0", "CD", @"F:\out", DateTimeOffset.UnixEpoch);

        // The option is gone here and the artwork always goes on, but v1
        // still reads this field, and a file saying false would open there as
        // a disc without artwork.
        Assert.Contains("\"ArtworkOnDisc\": true", json, StringComparison.Ordinal);
    }

    [Fact]
    public void A_game_comes_back_with_its_folder_its_name_and_its_installer()
    {
        OpenedProject back = Written(AProject());

        ProjectEntry game = back.Entries.Single(each => !each.IsAnAddOn);

        Assert.Equal(@"C:\games\A Big Game", game.Folder);
        Assert.Equal("A Big Game", game.Name);
        Assert.Equal("A Big Game", game.MatchName);

        // A full path, not a folder. An add-on shares a folder with the game
        // it patches, so re-reading from the folder alone would find the game
        // again and turn the patch into a second copy of it.
        Assert.Equal(@"C:\games\A Big Game\setup_a_big_game.exe", game.Installer);
        Assert.True(game.WasAGogDownload);
    }

    [Fact]
    public void A_folder_of_files_comes_back_as_files_whether_or_not_anything_in_it_runs()
    {
        GameFolder nothingToRun = new(
            @"C:\games\Just Data", GameKind.FilesOnly, "Just Data", "Just Data", null,
            [new ListedFile(@"data\things.pak", 900)], [], null);
        GameFolder somethingToRun = nothingToRun with
        {
            Kind = GameKind.FilesWithLauncher,
            LauncherCandidates = [new ListedFile("game.exe", 100)]
        };

        // Only a folder with something to run was written as Files, so a
        // folder with nothing to run came back as a GOG download, and v1
        // reading it went looking for a setup exe that was never there.
        Assert.False(Written(AProject() with { Games = [nothingToRun] }).Games.Single().WasAGogDownload);
        Assert.False(Written(AProject() with { Games = [somethingToRun] }).Games.Single().WasAGogDownload);
    }

    [Fact]
    public void An_add_on_comes_back_pointing_at_the_game_it_belongs_to()
    {
        OpenedProject back = Written(AProject());

        ProjectEntry addOn = back.Entries.Single(each => each.IsAnAddOn);

        // By where the game sits in the list, never by name. Two GOG folders
        // can report the same name, and a name would bind the patch to the
        // wrong game.
        Assert.Equal(0, addOn.BelongsTo);
        Assert.Equal("A Patch", addOn.Name);
        Assert.Equal(@"C:\games\A Big Game\patch.exe", addOn.Installer);
    }

    [Fact]
    public void The_pictures_and_the_extras_come_back()
    {
        DiscProject was = AProject() with
        {
            Artwork = new DiscArtwork(
                IconPath: @"C:\art\disc.ico",
                BackgroundPath: @"C:\art\bg.png",
                BackgroundAsIs: true,
                CoverPath: @"C:\art\cover.png",
                DiscFacePath: @"C:\art\face.png"),
            Extras = new DiscExtras(
                ManualPath: @"C:\extras\manual.pdf",
                ExtrasFolderPath: @"C:\extras\more",
                LooseItems: [@"C:\extras\map.png"],
                MusicPath: @"C:\extras\theme.mp3")
        };

        OpenedProject back = Written(was);

        Assert.Equal(@"C:\art\disc.ico", back.Artwork.IconPath);
        Assert.True(back.Artwork.IconIsAlreadyAnIcon);
        Assert.Equal(@"C:\art\bg.png", back.Artwork.BackgroundPath);
        Assert.True(back.Artwork.BackgroundAsItIs);
        Assert.Equal(@"C:\art\cover.png", back.Artwork.CoverPath);
        Assert.Equal(@"C:\art\face.png", back.Artwork.DiscFacePath);

        Assert.Equal(@"C:\extras\manual.pdf", back.ManualPath);
        Assert.Equal(@"C:\extras\more", back.ExtrasFolderPath);
        Assert.Equal([@"C:\extras\map.png"], back.LooseExtras);
        Assert.Equal(@"C:\extras\theme.mp3", back.MusicPath);
    }

    [Fact]
    public void A_project_with_no_pictures_still_reads_back()
    {
        OpenedProject back = Written(AProject() with { Artwork = null, Extras = null });

        // Nothing chosen is an ordinary disc, not a broken file.
        Assert.Null(back.Artwork.IconPath);
        Assert.Null(back.ManualPath);
        Assert.Empty(back.LooseExtras);
    }

    // ------------------------------------------------------------------ helpers

    [Fact]
    public void A_set_on_two_sizes_of_disc_comes_back_as_both_and_an_older_version_reads_the_large_one()
    {
        AMixOfSizes two = new(Media.Dvd5, 1, Media.Cd);
        string json = TheProjectAsJson.Of(AProject(), "2.5.0", two.Key, @"F:\out", DateTimeOffset.UnixEpoch, two);

        OpenedProject back = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value;

        Assert.Equal(two, back.Medium);
        Assert.Equal("DVD5", back.MediaKey);

        // And a set on one size writes neither, so its file is the one it always was.
        string plain = TheProjectAsJson.Of(AProject(), "2.5.0", "DVD5", @"F:\out", DateTimeOffset.UnixEpoch);

        Assert.DoesNotContain("ThenMediaKey", plain, StringComparison.Ordinal);
        Assert.DoesNotContain("DiscsOfTheFirstSize", plain, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("CD", 0)]
    [InlineData("CD", -3)]
    [InlineData("DVD5", 1)]
    [InlineData("BD25", 1)]
    [InlineData("A size nobody makes", 1)]
    [InlineData("", 1)]
    [InlineData(null, 1)]
    public void Two_sizes_that_make_no_sense_open_at_the_first_one(string? then, int howMany)
    {
        OpenedProject back = Written(AProject()) with { MediaKey = "DVD5", ThenMediaKey = then, DiscsOfTheFirstSize = howMany };

        Assert.Equal(Media.Dvd5, back.Medium);
    }

    private static OpenedProject Written(DiscProject project)
    {
        string json = TheProjectAsJson.Of(project, "2.0.0", "CD", @"F:\out", DateTimeOffset.UnixEpoch);

        return Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(json)).Value;
    }

    private static DiscProject AProject() => new(
        Label: "A BIG GAME",
        Games:
        [
            new GameFolder(
                Path: @"C:\games\A Big Game",
                Kind: GameKind.GogInstaller,
                Name: "A Big Game",
                MatchName: "A Big Game",
                Installer: new ListedFile("setup_a_big_game.exe", 900),
                Files: [new ListedFile("setup_a_big_game.exe", 900)],
                LauncherCandidates: [],
                Warning: null)
        ],
        Options: new DiscOptions(Checksums: true),
        AddOns: [new AddOn(0, @"C:\games\A Big Game\patch.exe", "A Patch", 70)]);
}
