using DiscWright.Core;
using DiscWright.Core.Recognisers;

namespace DiscWright.Tests;

/// <summary>
/// A game and its remaster, or another edition of it, in one folder, which is
/// how GOG saves Darksiders and Stronghold Crusader.
/// </summary>
/// <remarks>
/// The remaster was taken for a DLC of the old game and ticked, because its
/// name is the old game's with more behind it, so pressing OK made a disc of
/// 40 GB on which the remaster waited for the old game to be installed. Found
/// on the owner's own folders on 2 January 2027. The names and sizes of the
/// first two tests are theirs.
/// </remarks>
public sealed class AnEditionInOneFolder : IDisposable
{
    private const string Darksiders = "setup_darksiders_2.2.0.9.exe";
    private const string Warmastered = "setup_darksiders_warmastered_edition_cs2679_(13251).exe";
    private const string Crusader = "setup_stronghold_crusader_2.0.0.2.exe";
    private const string CrusaderHd = "setup_stronghold_crusader_extreme_hd_1.41(a)_(45299).exe";

    private const string Old = "setup_harbour_tales_1.0_(600).exe";
    private const string Remastered = "setup_harbour_tales_remastered_2.0_(700).exe";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwedition_" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    // ------------------------------------------------------ the real folders

    [Fact]
    public void Darksiders_is_its_remaster_and_the_old_game_is_a_version_left_off()
    {
        FolderListing folder = Listing(
            (Darksiders, 32_386_072), (Part(Darksiders, 1), 16_953_439_471),
            (Warmastered, 783_264), (Part(Warmastered, 1), 23_505_198_745),
            ("darksiders_manual.zip", 21_195_324));
        GameFolder game = Read(folder);

        Assert.Equal(Warmastered, game.Installer!.Name);
        Assert.Equal($"2 installers in this folder, using the largest, {Warmastered}.", game.Warning);

        LeftBehind old = Row(folder, game, Darksiders);
        Assert.Equal(WhatBecomesOfIt.AVersion, old.Suggested);
        Assert.False(old.WantedAgainst(Warmastered));
        Assert.Equal(
            "Another version of the game itself, 2.2.0.9. It starts left off."
                + " With it on, the menu has one button for the game and a button behind it for each version."
                + " Its 1 part goes with it.",
            old.ExplainedAgainst(Warmastered));
        Assert.Equal(WhatBecomesOfIt.Manual, Row(folder, game, "darksiders_manual.zip").Suggested);
    }

    [Fact]
    public void Stronghold_Crusader_is_the_HD_one_and_its_patch_is_judged_against_it()
    {
        const string patch = "patch_stronghold_crusader_extreme_hd_1.4_(14769)_to_1.41_(20410).exe";
        FolderListing folder = Listing((Crusader, 550_709_320), (CrusaderHd, 700_371_816), (patch, 12_958_152));
        GameFolder game = Read(folder);

        Assert.Equal(CrusaderHd, game.Installer!.Name);
        Assert.Equal(WhatBecomesOfIt.AVersion, Row(folder, game, Crusader).Suggested);
        Assert.StartsWith("Reaches 1.41, which the installer already includes", Row(folder, game, patch).ExplainedAgainst(CrusaderHd), StringComparison.Ordinal);
    }

    // ------------------------------------------- what is an edition, and what not

    /// <summary>
    /// The endings GOG was seen to write, on the owner's folders and in the
    /// tests before this, and the few everybody knows an edition by.
    /// </summary>
    [Theory]
    [InlineData("setup_harbour_tales_warmastered_edition_cs2679_(700).exe")]
    [InlineData("setup_harbour_tales_remastered_1.0.122872_(700).exe")]
    [InlineData("setup_harbour_tales_remaster_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_enhanced_edition_2.7.3.0-s_(64bit)_(700).exe")]
    [InlineData("setup_harbour_tales_enhanced_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_enhanced_edition_directors_cut_1.5_(cs)_gog_0.2_(700).exe")]
    [InlineData("setup_harbour_tales_special_edition_0.1.3905696_(64bit)_(700).exe")]
    [InlineData("setup_harbour_tales_bfg_edition_1.14_(700).exe")]
    [InlineData("setup_harbour_tales_goty_1.6.0.1820_gog_0.1_(700).exe")]
    [InlineData("setup_harbour_tales_goty_deluxe_1.2.0416_gog_v4_(700).exe")]
    [InlineData("setup_harbour_tales_game_of_the_year_edition_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_extreme_hd_1.41(a)_(700).exe")]
    [InlineData("setup_harbour_tales_hd_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_definitive_edition_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_anniversary_edition_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_classic_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_redux_1.0_(700).exe")]
    public void An_edition_is_a_version_whichever_of_the_two_is_the_larger(string edition)
    {
        FolderListing larger = Listing((Old, 5000), (edition, 9000));
        GameFolder game = Read(larger);
        Assert.Equal(edition, game.Installer!.Name);
        Assert.Equal(WhatBecomesOfIt.AVersion, Row(larger, game, Old).Suggested);
        Assert.False(Row(larger, game, Old).WantedAgainst(edition));

        FolderListing smaller = Listing((Old, 9000), (edition, 5000));
        game = Read(smaller);
        Assert.Equal(Old, game.Installer!.Name);
        Assert.Equal(WhatBecomesOfIt.AVersion, Row(smaller, game, edition).Suggested);
        Assert.False(Row(smaller, game, edition).WantedAgainst(Old));
    }

    /// <summary>
    /// A DLC, an extra and a sequel, and words that could be either: all as
    /// they were, added to the game, ticked, however large they are.
    /// </summary>
    [Theory]
    [InlineData("setup_harbour_tales_-_the_isles_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_-_enhanced_edition_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_-_the_isles_remastered_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_bonus_2.0.0.1.exe")]
    [InlineData("setup_harbour_tales_remastered_soundtrack_2.0.0.9_(700).exe")]
    [InlineData("setup_harbour_tales_hd_textures_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_enhanced_edition_upgrade_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_deluxe_edition_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_special_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_siege_of_the_bay_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_2_1.5.0.019_(700).exe")]
    [InlineData("setup_harbour_tales_2_remastered_1.0_(700).exe")]
    [InlineData("setup_harbour_tales_ii_enhanced_edition_1.0_(700).exe")]
    public void What_is_not_clearly_an_edition_stays_an_add_on(string other)
    {
        FolderListing folder = Listing((Old, 5000), (other, 9000));
        GameFolder game = Read(folder);

        Assert.Equal(Old, game.Installer!.Name);

        LeftBehind row = Row(folder, game, other);
        Assert.Equal(WhatBecomesOfIt.AddOn, row.Suggested);
        Assert.False(row.IsTheGameItself);
        Assert.True(row.WantedAgainst(Old));
    }

    [Fact]
    public void The_words_of_an_edition_count_only_at_the_end_of_the_name()
    {
        AGogInstallerName one = AGogInstallerName.Of("setup_harbour_tales_classic_adventures_1.0_(700).exe")!;
        AGogInstallerName other = AGogInstallerName.Of("setup_harbour_tales_adventures_1.0_(600).exe")!;

        Assert.False(one.IsAnEditionOf(other));
        Assert.False(other.IsAnEditionOf(one));
    }

    [Fact]
    public void An_expansion_beside_the_enhanced_edition_alone_stays_its_add_on()
    {
        const string enhanced = "setup_baldurs_gate_enhanced_edition_2.7.3.0-s_(64bit)_(91863).exe";
        const string siege = "setup_baldurs_gate_siege_of_dragonspear_2.7.3.0-s_(64bit)_(91863).exe";
        FolderListing folder = Listing((enhanced, 9000), (siege, 5000));

        LeftBehind row = Row(folder, Read(folder), siege);
        Assert.Equal(WhatBecomesOfIt.AddOn, row.Suggested);
        Assert.True(row.WantedAgainst(enhanced));

        // With the old game there as well, its build still says which it is for.
        const string first = "setup_baldurs_gate_1.0_(100).exe";
        folder = Listing((enhanced, 9000), (siege, 5000), (first, 3000));
        GameFolder game = Read(folder);
        Assert.Equal(enhanced, game.Installer!.Name);
        Assert.True(Row(folder, game, siege).WantedAgainst(enhanced));
        Assert.Equal([enhanced, siege], Together(folder, game, first).First(each => each.Count > 1));
    }

    // ------------------------------------------------- what the note says

    [Fact]
    public void The_note_says_the_largest_only_of_the_largest()
    {
        const string dlc = "setup_harbour_tales_-_the_isles_1.0_(600).exe";

        Assert.Equal($"2 installers in this folder, using the largest, {Old}.", Read(Listing((Old, 9000), (dlc, 5000))).Warning);

        // The parts count: the DLC's own file is the smaller one here.
        Assert.Equal(
            $"2 installers in this folder, using {Old}. {dlc} is larger, but its name says it goes with a game.",
            Read(Listing((Old, 5000), (dlc, 100), (Part(dlc, 1), 9000))).Warning);
    }

    // ------------------------------------------- what goes with which of them

    [Fact]
    public void A_DLC_and_a_patch_of_the_edition_that_is_not_on_the_disc_start_left_off()
    {
        const string oldDlc = "setup_harbour_tales_-_the_isles_1.1_(610).exe";
        const string newDlc = "setup_harbour_tales_remastered_-_the_isles_2.1_(710).exe";
        const string oldPatch = "patch_harbour_tales_1.0_(600)_to_1.2_(900).exe";
        const string newPatch = "patch_harbour_tales_remastered_2.0_(700)_to_2.2_(900).exe";
        const string music = "setup_harbour_tales_soundtrack_1.0_(610).exe";
        FolderListing folder = Listing((Remastered, 9000), (Old, 5000), (oldDlc, 50), (newDlc, 60), (oldPatch, 5), (newPatch, 5), (music, 70));
        GameFolder game = Read(folder);

        Assert.Equal(Remastered, game.Installer!.Name);
        Assert.Equal(
            [newDlc, newPatch, music],
            WhatWasLeftBehind.In(folder, game).Where(each => each.WantedAgainst(Remastered)).Select(each => each.Name).OrderByDescending(name => name == newDlc).ThenBy(name => name, StringComparer.Ordinal));
        Assert.Equal(
            "Goes with another version of this game, 1.0, whose installer is in this folder too, so it starts left off.",
            Row(folder, game, oldDlc).ExplainedAgainst(Remastered));

        // And taken all the same, each goes with the one it was made for.
        Assert.Equal(
            [[Remastered, newDlc, newPatch], [Old, oldDlc, oldPatch, music]],
            Together(folder, game, Old));

        // The other way round, with the old game the larger.
        folder = Listing((Remastered, 5000), (Old, 9000), (oldDlc, 50), (newDlc, 60), (oldPatch, 5), (newPatch, 5));
        game = Read(folder);
        Assert.Equal(Old, game.Installer!.Name);
        Assert.Equal(
            [oldPatch, oldDlc],
            WhatWasLeftBehind.In(folder, game).Where(each => each.WantedAgainst(Old)).Select(each => each.Name).Order(StringComparer.Ordinal));
        Assert.Equal(
            [[Old, oldDlc, oldPatch], [Remastered, newDlc, newPatch]],
            Together(folder, game, Remastered));
    }

    // ------------------------------------------------- projects saved earlier

    [Fact]
    public void A_project_saved_before_keeps_the_old_game_with_the_remaster_as_its_add_on()
    {
        Reopened back = Reopen(AsItWasSaved(Old, Remastered));

        Assert.True(back.WholeAgain);
        GameFolder game = Assert.Single(back.Project.Games);
        Assert.Equal(Old, game.Installer!.Name);
        Assert.Equal([Old, Part(Old, 1)], game.Files.Select(file => file.Name));
        Assert.Equal(Remastered, Path.GetFileName(Assert.Single(back.Project.AddOnsOrNone).Path));

        // And saved and opened once more.
        back = Reopen(TheProjectAsJson.Of(back.Project, "2.6.0", "DVD5", string.Empty, DateTimeOffset.UnixEpoch));
        Assert.Equal(Old, Assert.Single(back.Project.Games).Installer!.Name);
        Assert.Single(back.Project.AddOnsOrNone);
    }

    [Fact]
    public void A_project_saved_before_takes_a_newer_download_of_the_old_game_and_not_the_remaster()
    {
        string saved = AsItWasSaved(Old, null);
        const string newer = "setup_harbour_tales_1.3_(650).exe";
        File.Move(Path.Combine(_folder, Old), Path.Combine(_folder, newer));
        File.Move(Path.Combine(_folder, Part(Old, 1)), Path.Combine(_folder, Part(newer, 1)));

        Assert.Equal(newer, Assert.Single(Reopen(saved).Project.Games).Installer!.Name);

        // With no download of the old game left, the folder's own game, as before.
        File.Delete(Path.Combine(_folder, newer));
        Assert.Equal(Remastered, Assert.Single(Reopen(saved).Project.Games).Installer!.Name);
    }

    [Fact]
    public void A_project_that_took_a_DLC_for_the_game_is_still_put_right()
    {
        const string dlc = "setup_harbour_tales_-_the_isles_1.0_(600).exe";
        Directory.CreateDirectory(_folder);
        File.WriteAllBytes(Path.Combine(_folder, dlc), new byte[9000]);
        string saved = AsItWasSaved(dlc, Old);

        Reopened back = Reopen(saved);
        Assert.NotEqual(dlc, Assert.Single(back.Project.Games).Installer!.Name);
    }

    // --------------------------------------------------------------- helpers

    /// <summary>
    /// A project as 2.6.0 wrote it over a folder with the old game and its
    /// larger remaster: no word of which installer was chosen.
    /// </summary>
    private string AsItWasSaved(string installer, string? addOn)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllBytes(Path.Combine(_folder, Old), new byte[2000]);
        File.WriteAllBytes(Path.Combine(_folder, Part(Old, 1)), new byte[900]);
        File.WriteAllBytes(Path.Combine(_folder, Remastered), new byte[5000]);

        ListedFile itself = new(installer, 2000);
        GameFolder game = new(_folder, GameKind.GogInstaller, "Harbour Tales", "Harbour Tales", itself, [itself], [], null);
        AddOn[] addOns = addOn is null ? [] : [new AddOn(0, Path.Combine(_folder, addOn), "Its add-on", 5000)];

        string saved = TheProjectAsJson.Of(
            new DiscProject("HARBOUR TALES", [game], new DiscOptions(), AddOns: addOns), "2.6.0", "DVD5", string.Empty, DateTimeOffset.UnixEpoch);
        Assert.DoesNotContain("InstallerChosen", saved, StringComparison.Ordinal);
        return saved;
    }

    private static Reopened Reopen(string saved) =>
        ReopenAProject.From(
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value,
            GameFolderReader.InTheUsualOrder(new NothingToSay()),
            new Platform.WindowsFileSystem(),
            path => new FileInfo(path).Length);

    /// <summary>Everything in the folder taken as suggested, that version too: each game's installer and what goes with it.</summary>
    private static List<List<string>> Together(FolderListing folder, GameFolder game, string version)
    {
        (GameFolder taken, IReadOnlyList<LeftBehind> attached) = WhatWasLeftBehind.Answered(
            game, WhatWasLeftBehind.In(folder, game).Select(each => (each, each.Suggested)));
        Assert.Equal(version, Assert.Single(attached, each => each.AsAVersion).Name);

        return [.. AVersionOfItsOwn.Apart(taken, attached, null).Select(each =>
            (List<string>)[each.Game.Installer!.Name, .. each.AddOns.Select(addOn => addOn.Name)])];
    }

    private static string Part(string installer, int number) =>
        installer.Replace(".exe", $"-{number}.bin", StringComparison.Ordinal);

    private static LeftBehind Row(FolderListing folder, GameFolder game, string name) =>
        WhatWasLeftBehind.In(folder, game).Single(each => each.Name == name);

    private static FolderListing Listing(params (string Name, long Bytes)[] files) =>
        new(@"C:\g\Harbour", [.. files.Select(file => new ListedFile(file.Name, file.Bytes))]);

    private static GameFolder Read(FolderListing folder) =>
        Assert.IsType<Outcome<GameFolder>.Ok>(new GogDownloadRecogniser(new NothingToSay()).Recognise(folder)).Value;

    private sealed class NothingToSay : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }
}
