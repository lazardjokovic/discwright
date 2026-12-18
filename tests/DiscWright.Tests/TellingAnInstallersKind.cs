using System.Text;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Which games a disc's menu is told it can install without GOG's window:
/// only an installer that is GOG's, of a kind that was really run that way.
/// </summary>
/// <remarks>
/// Being wrong here is a game that will not install from its own disc, so
/// each of these is a kind that must not be marked, beside the three that are.
/// The marks and where they sit are the ones read off real installers on
/// 17 December 2026.
/// </remarks>
public class TellingAnInstallersKind
{
    // ------------------------------------------------- the mark in the file

    [Theory]
    [InlineData("5.6.2", 71_692, "5.6.2")]
    [InlineData("5.5.0", 146_480, "5.5.0")]
    [InlineData("6.2.1", 500, "6.2.1")]
    public void The_version_Inno_Setup_wrote_is_read_from_the_front_of_the_file(string wrote, int at, string read)
    {
        Assert.Equal(read, AGogInstallersKind.TheVersionOfInnoSetupIn(AFrontThatSays(wrote, at)));
    }

    [Fact]
    public void A_file_that_is_not_one_of_Inno_Setups_has_no_version()
    {
        Assert.Null(AGogInstallersKind.TheVersionOfInnoSetupIn(new byte[200_000]));
        Assert.Null(AGogInstallersKind.TheVersionOfInnoSetupIn([]));
        Assert.Null(AGogInstallersKind.TheVersionOfInnoSetupIn(Encoding.ASCII.GetBytes("MZ and then a game, not an installer")));
    }

    [Theory]
    // Text that only begins the same way.
    [InlineData("Inno Setup Setup Data (see the manual for the format of this block)")]
    [InlineData("Inno Setup Setup Data (5.6.2")]
    [InlineData("Inno Setup Setup Data ()")]
    [InlineData("Inno Setup Setup Data (v5)")]
    public void Words_that_only_begin_like_the_mark_are_not_a_version(string text)
    {
        Assert.Null(AGogInstallersKind.TheVersionOfInnoSetupIn(Encoding.ASCII.GetBytes(text)));
    }

    // ---------------------------------------------------- which are marked

    [Fact]
    public void GOGs_current_kind_in_one_file_installs_quietly_and_reads_2_9_times_itself()
    {
        // Hollow Knight, as measured.
        Assert.Equal(
            new AQuietInstall(1_241_037_720, 290),
            AGogInstallersKind.HowItInstallsQuietly(AGame(GameKind.GogInstaller, 1_241_037_720), AFrontThatSays("5.6.2")));
    }

    [Fact]
    public void GOGs_older_kind_installs_quietly_and_reads_1_2_times_all_of_itself_parts_included()
    {
        // Dead Space: a 28 MB .exe and three .bin files, 8.1 GB between them.
        Assert.Equal(
            new AQuietInstall(29_391_968 + 3 * 2_900_000_000L, 120, Parts: 3),
            AGogInstallersKind.HowItInstallsQuietly(
                AGame(GameKind.GogInstaller, 29_391_968, 2_900_000_000, 2_900_000_000, 2_900_000_000),
                AFrontThatSays("5.5.0")));
    }

    [Fact]
    public void GOGs_current_kind_in_parts_installs_quietly_and_reads_3_1_times_all_of_itself()
    {
        // How a big modern game arrives. Alan Wake, as measured: an .exe of
        // under 1 MB and two .bin files.
        Assert.Equal(
            new AQuietInstall(935_008L + 4_294_040_574 + 4_065_445_263, 310, Parts: 2),
            AGogInstallersKind.HowItInstallsQuietly(
                AGame(GameKind.GogInstaller, 935_008, 4_294_040_574, 4_065_445_263), AFrontThatSays("5.6.2")));
    }

    [Theory]
    [InlineData("5.6.2")]
    [InlineData("5.5.0")]
    public void A_setup_made_the_same_way_that_does_not_say_it_is_GOGs_keeps_its_own_window(string version)
    {
        // Any program's installer can be called setup_something.exe and be
        // made with the same Inno Setup. Silenced, it would install and the
        // menu, looking where GOG's write, would never see that it had.
        Assert.Null(
            AGogInstallersKind.HowItInstallsQuietly(
                AGame(GameKind.GogInstaller, 50_000_000), AFrontThatSays(version, gogs: false)));
    }

    [Fact]
    public void GOGs_name_counts_only_the_way_Windows_keeps_a_files_company()
    {
        byte[] front = AFrontThatSays("5.6.2", gogs: false);

        // In one-byte letters it is any text that mentions GOG: a web
        // address in a licence, a readme packed inside.
        Encoding.ASCII.GetBytes("https://www.GOG.com/support").CopyTo(front, 1_000);

        Assert.False(AGogInstallersKind.SaysItIsGogs(front));
        Assert.Null(AGogInstallersKind.HowItInstallsQuietly(AGame(GameKind.GogInstaller, 50_000_000), front));
    }

    [Theory]
    [InlineData(189_740)]
    [InlineData(240_020)]
    public void GOGs_name_is_found_where_GOGs_installers_carry_it(int at)
    {
        byte[] front = new byte[at + 64];

        Encoding.Unicode.GetBytes("GOG.com").CopyTo(front, at);

        Assert.True(AGogInstallersKind.SaysItIsGogs(front));
        Assert.False(AGogInstallersKind.SaysItIsGogs(new byte[at + 64]));
        Assert.False(AGogInstallersKind.SaysItIsGogs([]));
    }

    [Theory]
    [InlineData("6.2.1")]
    [InlineData("5.4.3")]
    [InlineData("5.60.1")]
    [InlineData("15.6.2")]
    public void A_version_nobody_tried_keeps_GOGs_own_window(string version)
    {
        Assert.Null(AGogInstallersKind.HowItInstallsQuietly(AGame(GameKind.GogInstaller, 50_000_000), AFrontThatSays(version)));
    }

    [Fact]
    public void An_installer_with_no_mark_keeps_its_own_window()
    {
        Assert.Null(AGogInstallersKind.HowItInstallsQuietly(AGame(GameKind.GogInstaller, 50_000_000), new byte[100_000]));
    }

    [Fact]
    public void A_setup_that_is_not_GOGs_is_never_run_with_GOGs_switches_whatever_made_it()
    {
        // Inno Setup makes many programs' installers. The switches silence
        // GOG's because of what GOG built on top of it.
        foreach (GameKind kind in Enum.GetValues<GameKind>().Where(each => each != GameKind.GogInstaller))
        {
            Assert.Null(AGogInstallersKind.HowItInstallsQuietly(AGame(kind, 50_000_000), AFrontThatSays("5.6.2")));
        }
    }

    [Fact]
    public void A_game_with_nothing_to_install_is_not_marked()
    {
        GameFolder files = new(@"C:\games\Files", GameKind.GogInstaller, "Files", "Files", null, [], [], null);

        Assert.Null(AGogInstallersKind.HowItInstallsQuietly(files, AFrontThatSays("5.6.2")));
    }

    // ------------------------------------------------ onto the disc's menu

    [Fact]
    public async Task The_menu_a_disc_carries_is_told_of_a_game_that_installs_quietly()
    {
        List<(string Path, int HowMany)> read = [];

        string page = await TheMenuWrittenFor(
            AGame(GameKind.GogInstaller, 1_241_037_720),
            (path, howMany) =>
            {
                read.Add((path, howMany));

                return AFrontThatSays("5.6.2");
            });

        Assert.Contains("quiet: 1, reads: 290, bytes: 1241037720}", page, StringComparison.Ordinal);

        // The installer where it was found, and only its front.
        Assert.Equal([(@"C:\games\Hollow Knight\setup_hollow_knight.exe", 1024 * 1024)], read);
    }

    [Fact]
    public async Task A_menu_written_with_nothing_to_read_files_with_marks_no_game()
    {
        // The menu somebody tries from the window, and every test that
        // builds a menu without a disk under it.
        Assert.DoesNotContain("quiet: 1", await TheMenuWrittenFor(AGame(GameKind.GogInstaller, 1_241_037_720), null), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_installer_that_cannot_be_read_leaves_its_game_unmarked_and_the_disc_still_made()
    {
        string page = await TheMenuWrittenFor(
            AGame(GameKind.GogInstaller, 1_241_037_720),
            (_, _) => throw new IOException("The file is in use."));

        Assert.DoesNotContain("quiet: 1", page, StringComparison.Ordinal);
        Assert.Contains("setup_hollow_knight.exe", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_game_that_is_not_GOGs_has_no_file_read_for_it_at_all()
    {
        int read = 0;

        foreach (GameKind kind in Enum.GetValues<GameKind>().Where(each => each != GameKind.GogInstaller))
        {
            await TheMenuWrittenFor(
                AGame(kind, 50_000_000),
                (_, _) =>
                {
                    read++;

                    return AFrontThatSays("5.6.2");
                });
        }

        Assert.Equal(0, read);
    }

    // ------------------------------------------------------------ an add-on

    private static AddOn AnAddOn(string file, long bytes, params long[] parts) =>
        new(
            0,
            @"C:\downloads\" + file,
            "The Two Colonels",
            bytes,
            parts.Length == 0
                ? null
                : [.. parts.Select((each, at) => new AddOnPart(@"C:\downloads\" + Path.GetFileNameWithoutExtension(file) + $"-{at + 1}.bin", each))]);

    [Fact]
    public void An_add_on_that_is_an_installer_of_GOGs_installs_quietly_as_a_game_does()
    {
        // Measured on Metro Exodus's two: one file read 2.98 times itself.
        Assert.Equal(
            new AQuietInstall(1_244_369_488, AQuietInstall.TheCurrentKindReads),
            AGogInstallersKind.HowAnAddOnInstallsQuietly(
                AnAddOn("setup_metro_exodus_-_the_two_colonels_1.0.8.39_(64bit)_(62346).exe", 1_244_369_488), AFrontThatSays("5.6.2")));

        // And one in parts is counted with its parts, and says how many.
        Assert.Equal(
            new AQuietInstall(900_000L + 4_000_000_000 + 2_000_000_000, AQuietInstall.TheCurrentKindInPartsReads, Parts: 2),
            AGogInstallersKind.HowAnAddOnInstallsQuietly(
                AnAddOn("SETUP_metro_exodus_-_sams_story.EXE", 900_000, 4_000_000_000, 2_000_000_000), AFrontThatSays("5.6.2")));
    }

    [Theory]
    // A patch: what one does with something to change was never seen.
    [InlineData("patch_hollow_knight_1.5.12618_(89712)_to_1.5.12620_(89718).exe", "5.6.2", true)]
    // Something else somebody added, though it is made the same way.
    [InlineData("Soundtrack Installer.exe", "5.6.2", true)]
    [InlineData("setup_bonus.msi", "5.6.2", true)]
    // Named like GOG's and not saying it is.
    [InlineData("setup_some_mod.exe", "5.6.2", false)]
    // A version nobody tried, and no mark at all.
    [InlineData("setup_dlc.exe", "6.2.0", true)]
    [InlineData("setup_dlc.exe", "", true)]
    public void Any_other_add_on_keeps_its_own_window(string file, string version, bool gogs)
    {
        byte[] front = version.Length == 0 ? new byte[400_000] : AFrontThatSays(version, gogs: gogs);

        Assert.Null(AGogInstallersKind.HowAnAddOnInstallsQuietly(AnAddOn(file, 50_000_000), front));
    }

    [Fact]
    public async Task The_menu_a_disc_carries_is_told_of_an_add_on_that_installs_quietly_and_of_one_that_does_not()
    {
        List<string> read = [];
        AddOn colonels = AnAddOn("setup_metro_exodus_-_the_two_colonels.exe", 1_244_369_488);
        AddOn sam = AnAddOn("setup_metro_exodus_-_sams_story.exe", 900_000, 4_000_000_000) with { Name = "Sam's Story" };
        AddOn other = AnAddOn("Soundtrack Installer.exe", 5_000_000) with { Name = "Soundtrack" };

        string page = await TheMenuWrittenFor(
            AGame(GameKind.GogInstaller, 1_241_037_720),
            (path, _) =>
            {
                read.Add(path);

                return AFrontThatSays("5.6.2");
            },
            [colonels, sam, other]);

        Assert.Contains(
            "{name: \"The Two Colonels\", runs: \"Add-ons/setup_metro_exodus_-_the_two_colonels.exe\", quiet: 1, reads: 290, bytes: 1244369488, bins: 0}",
            page,
            StringComparison.Ordinal);

        // Its parts as where each is, which a set needs, and how many beside.
        Assert.Contains(
            "{name: \"Sam's Story\", runs: \"Add-ons/setup_metro_exodus_-_sams_story.exe\", parts: [\"Add-ons/setup_metro_exodus_-_sams_story-1.bin\"], quiet: 1, reads: 310, bytes: 4000900000, bins: 1}",
            page,
            StringComparison.Ordinal);
        Assert.Contains("{name: \"Soundtrack\", runs: \"Add-ons/Soundtrack Installer.exe\"}", page, StringComparison.Ordinal);

        // Each from the front of its own file, where it was added from.
        Assert.Contains(@"C:\downloads\setup_metro_exodus_-_the_two_colonels.exe", read);
        Assert.Contains(@"C:\downloads\setup_metro_exodus_-_sams_story.exe", read);
    }

    [Fact]
    public async Task An_add_on_whose_file_cannot_be_read_keeps_its_own_window_and_the_disc_is_still_made()
    {
        string page = await TheMenuWrittenFor(
            AGame(GameKind.GogInstaller, 1_241_037_720),
            (path, _) => path.Contains("colonels", StringComparison.Ordinal) ? throw new IOException("The file is in use.") : AFrontThatSays("5.6.2"),
            [AnAddOn("setup_metro_exodus_-_the_two_colonels.exe", 1_244_369_488)]);

        Assert.Contains("{name: \"The Two Colonels\", runs: \"Add-ons/setup_metro_exodus_-_the_two_colonels.exe\"}", page, StringComparison.Ordinal);

        // And with nothing to read files with, none is marked.
        Assert.DoesNotContain(
            "bins:",
            await TheMenuWrittenFor(AGame(GameKind.GogInstaller, 1_241_037_720), null, [AnAddOn("setup_dlc.exe", 5_000_000)]),
            StringComparison.Ordinal);
    }

    private static async Task<string> TheMenuWrittenFor(GameFolder game, Func<string, int, byte[]>? theFrontOfAFile, IReadOnlyList<AddOn>? addOns = null)
    {
        RecordingWriter wrote = new();
        PlannedDisc disc = new(1, [], 0);

        await new WriteTheMenuStep(theFrontOfAFile: theFrontOfAFile).Run(
            new BuildContext(
                new DiscProject("HOLLOW KNIGHT", [game], new DiscOptions(), Artwork: null, Extras: null, AddOns: addOns ?? []),
                new DiscLayout([disc], 1_000_000, true),
                disc,
                @"C:\stage",
                wrote),
            CancellationToken.None);

        return wrote.Texts.Single(text => text.Path.EndsWith("menu.hta", StringComparison.Ordinal)).Text;
    }

    private static GameFolder AGame(GameKind kind, long installer, params long[] parts)
    {
        ListedFile setup = new("setup_hollow_knight.exe", installer);

        return new GameFolder(
            @"C:\games\Hollow Knight",
            kind,
            "Hollow Knight",
            "Hollow Knight",
            setup,
            [setup, .. parts.Select((bytes, at) => new ListedFile($"setup_hollow_knight-{at + 1}.bin", bytes))],
            [],
            null);
    }

    private static byte[] AFrontThatSays(string version, int at = 71_692, bool gogs = true)
    {
        const int WhereGogsNameIs = 189_740;

        byte[] front = new byte[Math.Max(at, WhereGogsNameIs) + 64];

        Encoding.ASCII.GetBytes($"Inno Setup Setup Data ({version})").CopyTo(front, at);

        if (gogs)
        {
            Encoding.Unicode.GetBytes("GOG.com").CopyTo(front, WhereGogsNameIs);
        }

        return front;
    }
}
