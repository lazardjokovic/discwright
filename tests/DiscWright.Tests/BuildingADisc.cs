using System.Diagnostics;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// Whole builds, from a folder of files to a disc folder you could open.
/// </summary>
/// <remarks>
/// These run against real folders on a real disk, because the thing being
/// tested is the assembly of every part: planning, recognising, copying,
/// naming, the menu, the artwork and the checksums, in an order where several
/// of them depend on the one before. A written listing cannot say whether the
/// disc that came out is a disc.
/// </remarks>
public sealed class BuildingADisc : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "dwbuild_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _out;

    public BuildingADisc()
    {
        _out = APath.Combine(_root, "out");
        Directory.CreateDirectory(_out);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    // ---------------------------------------------------------------- one disc

    [Fact]
    public async Task Makes_one_disc_that_has_everything_on_it()
    {
        GameFolder game = AGogDownload("Hollow Knight", 4000);

        BuiltDisc disc = Assert.Single((await Build(Project(game))).Discs);

        Assert.Equal(1, disc.OfDiscs);
        Assert.Equal(APath.Combine(_out, "disc"), disc.Folder);

        // Everything a disc is: the game, its name, its menu, its proof.
        Assert.True(File.Exists(On(disc, "setup_hollow_knight.exe")));
        Assert.True(File.Exists(On(disc, "autorun.inf")));
        Assert.True(File.Exists(On(disc, @"AUTORUN\menu.hta")));
        Assert.True(File.Exists(On(disc, @"AUTORUN\menu.js")));
        Assert.True(File.Exists(On(disc, "checksums.sha256")));
    }

    [Fact]
    public async Task Writes_a_checksum_list_that_covers_every_file_it_wrote()
    {
        GameFolder game = AGogDownload("Hollow Knight", 2000);

        BuiltDisc disc = Assert.Single((await Build(Project(game))).Discs);

        string[] listed =
        [
            .. File.ReadAllLines(On(disc, "checksums.sha256"))
                .Where(line => !line.StartsWith('#'))
                .Select(line => line[(line.IndexOf(" *", StringComparison.Ordinal) + 2)..])
        ];

        string[] onTheDisc =
        [
            .. Directory.EnumerateFiles(disc.Folder, "*", SearchOption.AllDirectories)
                .Select(file => file[(disc.Folder.Length + 1)..].Replace('\\', '/'))
                .Where(file => file != "checksums.sha256")
        ];

        // The step runs last for this reason: everything every other step wrote
        // has to be in here, or the disc carries proof of only part of itself.
        Assert.Equal(onTheDisc.OrderBy(name => name, StringComparer.Ordinal), listed.OrderBy(name => name, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Writes_hashes_that_are_actually_right()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game))).Discs);

        Sha256Hasher hasher = new();

        foreach (string line in File.ReadAllLines(On(disc, "checksums.sha256")).Where(line => !line.StartsWith('#')))
        {
            string[] halves = line.Split(" *", 2);
            string file = APath.Combine(disc.Folder, halves[1].Replace('/', '\\'));

            Assert.Equal(halves[0], hasher.Sha256(file, CancellationToken.None));
        }
    }

    // ---------------------------------------------------------------- a set

    [Fact]
    public async Task Makes_a_numbered_set_when_one_game_needs_more_than_one_disc()
    {
        GameFolder game = AGogDownload("Big Game", 4000, parts: 3);

        BuiltDiscs built = await Build(Project(game), capacity: Overhead + 6000);

        Assert.True(built.Discs.Count > 1);
        Assert.All(built.Discs, disc => Assert.Equal(built.Discs.Count, disc.OfDiscs));

        // "disc D1", "disc D2", which is what v1 writes and what anybody who
        // has one of these folders already expects.
        Assert.Equal(APath.Combine(_out, "disc D1"), built.Discs[0].Folder);
        Assert.Equal(APath.Combine(_out, "disc D2"), built.Discs[1].Folder);
    }

    [Fact]
    public async Task Gives_every_disc_of_a_set_its_own_menu_and_proof()
    {
        GameFolder game = AGogDownload("Big Game", 4000, parts: 3);

        BuiltDiscs built = await Build(Project(game), capacity: Overhead + 6000);

        // Any disc of a set can answer for itself. Somebody who finds disc 2 in
        // a drawer gets a disc, not a fragment.
        Assert.All(built.Discs, disc =>
        {
            Assert.True(File.Exists(On(disc, "autorun.inf")));
            Assert.True(File.Exists(On(disc, @"AUTORUN\menu.hta")));
            Assert.True(File.Exists(On(disc, "checksums.sha256")));
        });
    }

    [Fact]
    public async Task Numbers_the_discs_of_a_set_in_their_names()
    {
        GameFolder game = AGogDownload("Big Game", 4000, parts: 3);

        BuiltDiscs built = await Build(Project(game), capacity: Overhead + 6000);

        Assert.Contains("label=HOLLOW KNIGHT 1", File.ReadAllText(On(built.Discs[0], "autorun.inf")), StringComparison.Ordinal);
        Assert.Contains("label=HOLLOW KNIGHT 2", File.ReadAllText(On(built.Discs[1], "autorun.inf")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Names_an_icon_in_autorun_inf_that_is_really_on_the_disc()
    {
        // The name in icon= and the name of the file used to be the same
        // constant said twice, so they could not disagree. They are worked
        // out now, by two different steps, and a disc whose autorun.inf
        // points at a file that is not there shows nothing and says nothing.
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game) with
        {
            Artwork = new DiscArtwork(IconPath: APicture("icon", 256, 256))
        })).Discs);

        Assert.Contains(
            "icon=HOLLOWKNIGHT.ico", File.ReadAllText(On(disc, "autorun.inf")), StringComparison.Ordinal);

        Assert.True(File.Exists(On(disc, "HOLLOWKNIGHT.ico")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Never_names_an_icon_that_is_not_on_the_disc(bool chosen)
    {
        // The guard the one above was missing. It checks the case where
        // somebody chose an icon, which is the case that worked. Nothing
        // checked the other three, and in two of them autorun.inf named a
        // file no step ever wrote: a kit sweep found it on seventeen discs
        // out of seventeen, every one pointing Windows at nothing.
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game) with
        {
            Artwork = chosen ? new DiscArtwork(IconPath: APicture("icon", 256, 256)) : null
        })).Discs);

        // Every disc carries an icon since 2.0.7, when every disc got its
        // menu: the one chosen, or the menu's own. So autorun.inf always
        // names one, and it has to be there.
        string named = IconNamedIn(File.ReadAllText(On(disc, "autorun.inf")));

        Assert.NotEqual(string.Empty, named);

        Assert.True(
            File.Exists(On(disc, named)),
            $"autorun.inf says icon={named} and there is no such file on the disc.");
    }

    [Fact]
    public async Task Wears_our_own_icon_when_nobody_chose_one()
    {
        // The menu already fell back to ours and autorun.inf did not, so the
        // two disagreed about what the disc wears. They are both ours now.
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game))).Discs);

        Assert.Contains(
            @"icon=AUTORUN\menu.ico", File.ReadAllText(On(disc, "autorun.inf")), StringComparison.Ordinal);

        Assert.True(File.Exists(On(disc, @"AUTORUN\menu.ico")));
    }

    [Fact]
    public async Task Gives_each_disc_of_a_set_an_icon_of_its_own()
    {
        // Two discs of one set go into the same drive letter one after the
        // other, and Explorer caches an icon by its path. Share the name and
        // the second disc wears the first disc's picture until somebody
        // clears a cache they have never heard of.
        GameFolder game = AGogDownload("Big Game", 4000, parts: 3);

        BuiltDiscs built = await Build(
            Project(game) with { Artwork = new DiscArtwork(IconPath: APicture("icon", 256, 256)) },
            capacity: Overhead + 6000);

        Assert.True(File.Exists(On(built.Discs[0], "HOLLOWKNIGHT1.ico")));
        Assert.True(File.Exists(On(built.Discs[1], "HOLLOWKNIGHT2.ico")));

        Assert.Contains(
            "icon=HOLLOWKNIGHT1.ico", File.ReadAllText(On(built.Discs[0], "autorun.inf")), StringComparison.Ordinal);

        Assert.Contains(
            "icon=HOLLOWKNIGHT2.ico", File.ReadAllText(On(built.Discs[1], "autorun.inf")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gives_every_disc_of_a_set_the_same_file_describing_the_whole_set()
    {
        GameFolder game = AGogDownload("Big Game", 4000, parts: 3);

        BuiltDiscs built = await Build(Project(game), capacity: Overhead + 6000);

        Assert.True(built.Discs.Count > 1);

        string[] written =
        [
            .. built.Discs.Select(disc => File.ReadAllText(On(disc, "Disc set.txt")))
        ];

        // Every disc carries one, and every one of them lists every file on
        // every disc, so any single disc can say what the whole set should be.
        Assert.All(written, file => Assert.Contains("DiscWright disc set", file, StringComparison.Ordinal));
        Assert.All(written, file => Assert.Contains("setup_big_game.exe", file, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Tells_the_set_file_how_a_cut_file_goes_back_together_and_what_it_should_hash_to()
    {
        GameFolder game = AGogDownload("Huge", 9000);

        BuiltDiscs built = await Build(Project(game, cut: true), capacity: Overhead + 5000);

        Assert.Equal(2, built.Discs.Count);
        string file = File.ReadAllText(On(built.Discs[0], "Disc set.txt"));

        // The hash of the WHOLE file, off the source, because no disc holds
        // it whole and the pieces being right does not prove the join was.
        string whole = Convert.ToHexStringLower(
            System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(APath.Combine(game.Path, "setup_huge.exe"))));

        Assert.Contains($"JOIN {whole} 9000          *setup_huge.exe", file, StringComparison.Ordinal);
        Assert.Contains("PART 1   *setup_huge.exe.dwpart01", file, StringComparison.Ordinal);
        Assert.Contains("PART 2   *setup_huge.exe.dwpart02", file, StringComparison.Ordinal);
        Assert.Contains("copy /b \"setup_huge.exe.dwpart01\"+\"setup_huge.exe.dwpart02\" \"setup_huge.exe\"", file, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gives_every_disc_of_a_set_the_same_set_id()
    {
        GameFolder game = AGogDownload("Big Game", 4000, parts: 3);

        BuiltDiscs built = await Build(Project(game), capacity: Overhead + 6000);

        string[] ids =
        [
            .. built.Discs
                .Select(disc => File.ReadAllLines(On(disc, "Disc set.txt"))
                    .First(line => line.Contains("Set id", StringComparison.Ordinal)))
        ];

        // Two discs that disagree about it were built from different sources,
        // which is the one thing a failed join cannot tell you.
        Assert.Single(ids.Distinct());
    }

    [Fact]
    public async Task Writes_no_set_file_for_a_disc_that_is_not_part_of_a_set()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game))).Discs);

        // Telling somebody that one disc of one is all there is would be noise
        // on every disc that never needed it.
        Assert.False(File.Exists(On(disc, "Disc set.txt")));
    }

    [Fact]
    public async Task Cuts_a_file_too_big_for_any_disc_when_it_is_allowed_to()
    {
        GameFolder game = AGogDownload("Huge", 9000);

        BuiltDiscs built = await Build(Project(game, cut: true), capacity: Overhead + 5000);

        Assert.True(built.Discs.Count > 1);
        Assert.True(File.Exists(On(built.Discs[0], "setup_huge.exe.dwpart01")));
        Assert.True(File.Exists(On(built.Discs[1], "setup_huge.exe.dwpart02")));
    }

    [Fact]
    public async Task Says_so_and_touches_nothing_when_the_last_build_is_still_open()
    {
        // xniwo, discwright#98, 15 November: Start Here opened from the disc
        // folder, then a second build into the same place. The menu had the
        // folder as its working folder, the delete took every file it could
        // and failed on the folder, and the window said "Something went
        // wrong". Held here the same way, by a process whose working folder
        // is the disc folder.
        GameFolder game = AGogDownload("Hollow Knight", 4000);
        BuiltDisc first = Assert.Single((await Build(Project(game))).Discs);
        string[] before = [.. Directory.EnumerateFiles(first.Folder, "*", SearchOption.AllDirectories).Order()];

        // The stand-in says when it is running, outside the folder, and only
        // then is the folder tried. cmd takes its working folder as it starts,
        // after Process.Start has returned, and a folder tried before that was
        // moved away and back while cmd looked for it: on a busy machine cmd
        // then never held it, and the test failed saying so.
        string running = APath.Combine(_out + ".started", "running");
        Directory.CreateDirectory(Path.GetDirectoryName(running)!);

        using (Process holding = Process.Start(new ProcessStartInfo("cmd.exe", "/c echo held>\"" + running + "\" & ping -n 120 127.0.0.1 >nul")
        {
            WorkingDirectory = first.Folder,
            UseShellExecute = false,
            CreateNoWindow = true
        })!)
        {
            try
            {
                DateTime until = DateTime.UtcNow + TimeSpan.FromSeconds(60);

                while (!File.Exists(running) && DateTime.UtcNow < until)
                {
                    Thread.Sleep(50);
                }

                Assert.True(File.Exists(running), "The stand-in never started.");
                Assert.True(HeldWithin(first.Folder, TimeSpan.FromSeconds(10)), "The stand-in never took hold of the folder.");

                Refusal refused = await Refuse(Project(game));

                Assert.Equal("The disc built there last time is still open", refused.Headline);
                Assert.Contains(first.Folder, refused.Because, StringComparison.Ordinal);
                Assert.Contains("Nothing has been changed.", refused.Because, StringComparison.Ordinal);

                // And it is true: every file of the last build is still there,
                // and nothing was left beside it.
                Assert.Equal(before, Directory.EnumerateFiles(first.Folder, "*", SearchOption.AllDirectories).Order());
                Assert.Equal([first.Folder], Directory.EnumerateDirectories(_out));
            }
            finally
            {
                holding.Kill(entireProcessTree: true);
                holding.WaitForExit();
            }
        }

        // Let go of, it builds over the last one as it always did, and leaves
        // nothing of the move aside behind.
        Assert.True(FreeWithin(first.Folder, TimeSpan.FromSeconds(10)), "The stand-in never let go of the folder.");
        BuiltDisc again = Assert.Single((await Build(Project(game))).Discs);
        Assert.True(File.Exists(On(again, "setup_hollow_knight.exe")));
        Assert.Equal([again.Folder], Directory.EnumerateDirectories(_out));
    }

    [Fact]
    public async Task Refuses_a_file_too_big_for_any_disc_and_writes_nothing()
    {
        GameFolder game = AGogDownload("Huge", 9000);

        Refusal refused = await Refuse(Project(game), capacity: Overhead + 5000);

        Assert.Contains("setup_huge.exe", refused.Because, StringComparison.Ordinal);

        // Nothing half made, left where somebody might burn it.
        Assert.Empty(Directory.EnumerateFileSystemEntries(_out));
    }

    // ---------------------------------------------------------------- games

    [Fact]
    public async Task Puts_several_games_on_one_disc_when_they_fit()
    {
        BuiltDiscs built = await Build(Project(AGogDownload("One", 500), AGogDownload("Two", 500)));

        BuiltDisc disc = Assert.Single(built.Discs);

        // Numbered folders, because two games are perfectly entitled to both
        // contain a Data folder.
        Assert.True(File.Exists(On(disc, @"01 - One\setup_one.exe")));
        Assert.True(File.Exists(On(disc, @"02 - Two\setup_two.exe")));
    }

    [Fact]
    public async Task Gives_several_games_a_disc_each_when_they_do_not_fit()
    {
        // 6000 bytes of game into 5000 bytes of room, while either game alone
        // fits comfortably. The first version of this asked for 6000 bytes of
        // room, which the two games fit EXACTLY, so one disc was the right
        // answer and the test was the thing that was wrong.
        BuiltDiscs built = await Build(
            Project(AGogDownload("One", 3000), AGogDownload("Two", 3000)) with { Options = new DiscOptions(ADiscForEachGame: true) },
            capacity: Overhead + 5000);

        // A numbered set is a promise that disc 2 continues disc 1, and that is
        // a lie for two unrelated games. A disc each, each named after its own
        // game, and neither of them numbered.
        Assert.Equal(2, built.Discs.Count);
        Assert.All(built.Discs, disc => Assert.Equal(1, disc.OfDiscs));
        Assert.Equal(["One", "Two"], built.Discs.Select(disc => disc.Label));
        Assert.Equal(APath.Combine(_out, "One", "disc"), built.Discs[0].Folder);
    }

    // xniwo, 20 December 2026: "A really long game title can crash DW with
    // a system error." Built for real, because the refusal was Windows' own:
    // on the test machine 251 letters stopped the build with "The filename,
    // directory name, or volume label syntax is incorrect".
    [Theory]
    [InlineData(251)]
    [InlineData(400)]
    public async Task Builds_a_game_with_a_very_long_name_into_a_short_folder_and_keeps_its_name_whole_on_the_menu(int letters)
    {
        string name = new('a', letters);

        BuiltDiscs built = await Build(Project(AGogDownload("One", 500) with { Name = name }, AGogDownload("Two", 500)));

        BuiltDisc disc = Assert.Single(built.Discs);
        string folder = "01 - " + new string('a', 60);
        string menu = File.ReadAllText(On(disc, @"AUTORUN\menu.hta"));

        Assert.True(File.Exists(On(disc, folder + @"\setup_one.exe")));
        Assert.Contains("name: \"" + name + "\"", menu, StringComparison.Ordinal);
        Assert.Contains(folder + "/setup_one.exe", menu, StringComparison.Ordinal);
        Assert.True(File.Exists(On(disc, @"02 - Two\setup_two.exe")));
    }

    // xniwo, 20 December 2026, on 2.2.0: "Deleting a game folder ... after
    // adding it to DW and then clicking 'build it' will error." On the test
    // machine the box said "Something went wrong while building the discs
    // ... Could not find a part of the path", named no game, and left a
    // disc folder with the three games before it copied.
    [Fact]
    public async Task Says_which_game_has_gone_since_it_was_added_and_writes_nothing()
    {
        GameFolder gone = AGogDownload("Two", 500);
        DiscProject project = Project(AGogDownload("One", 500), gone, AGogDownload("Three", 500));
        Directory.Delete(gone.Path, recursive: true);

        Refusal refused = await Refuse(project);

        Assert.Equal("Two is not where it was added from", refused.Headline);
        Assert.Contains(gone.Path, refused.Because, StringComparison.Ordinal);
        Assert.Contains("Nothing has been built", refused.Because, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFileSystemEntries(_out));
    }

    [Fact]
    public async Task Says_which_file_of_a_game_has_gone_since_it_was_added_and_writes_nothing()
    {
        GameFolder game = AGogDownload("Two", 500, parts: 2);
        string part = APath.Combine(game.Path, "setup_two-2.bin");
        File.Delete(part);

        Refusal refused = await Refuse(Project(AGogDownload("One", 500), game));

        Assert.Equal("A file of Two is not where it was", refused.Headline);
        Assert.Contains(part, refused.Because, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFileSystemEntries(_out));
    }

    [Fact]
    public async Task Says_which_add_on_has_gone_since_it_was_added_and_writes_nothing()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);
        string dlc = APatch("setup_hollow_knight_dlc.exe", 200);
        string part = APatch("setup_hollow_knight_dlc-1.bin", 300);
        DiscProject project = Project(game) with { AddOns = [new AddOn(0, dlc, AddOn.NameFor(dlc), 200, [new AddOnPart(part, 300)])] };

        File.Delete(part);
        Refusal aPart = await Refuse(project);
        File.Delete(dlc);
        Refusal all = await Refuse(project);

        Assert.Equal("An add-on of Hollow Knight is not where it was", aPart.Headline);
        Assert.Contains(part, aPart.Because, StringComparison.Ordinal);
        Assert.Contains(dlc, all.Because, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFileSystemEntries(_out));
    }

    [Fact]
    public async Task Names_a_compilation_after_the_disc_and_not_after_one_game()
    {
        BuiltDiscs built = await Build(Project(AGogDownload("One", 500), AGogDownload("Two", 500)));

        string menu = File.ReadAllText(On(built.Discs[0], @"AUTORUN\menu.hta"));

        // Somebody looking at a compilation called "One" would reasonably
        // conclude the other game was not on it.
        Assert.Contains("HOLLOW KNIGHT", menu, StringComparison.Ordinal);

        // Each game is an object now, not just a name, because the chooser has
        // to know what to run as well as what to call it.
        Assert.Contains("name: \"One\"", menu, StringComparison.Ordinal);
        Assert.Contains("name: \"Two\"", menu, StringComparison.Ordinal);
        Assert.Contains("01 - One/setup_one.exe", menu, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Puts_an_add_on_beside_the_game_it_belongs_to()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);
        string patch = APatch("patch_hollow_knight_1.5.12620_to_1.5.12700.exe", 200);

        DiscProject project = Project(game) with
        {
            AddOns = [new AddOn(0, patch, AddOn.NameFor(patch), 200)]
        };

        BuiltDisc disc = Assert.Single((await Build(project)).Discs);

        Assert.True(File.Exists(On(disc, @"Add-ons\patch_hollow_knight_1.5.12620_to_1.5.12700.exe")));
    }

    [Fact]
    public async Task Puts_an_add_on_s_parts_beside_it_byte_for_byte()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);
        string dlc = APatch("setup_hollow_knight_dlc.exe", 200);
        string first = APatch("setup_hollow_knight_dlc-1.bin", 300);
        string second = APatch("setup_hollow_knight_dlc-2.bin", 150);

        DiscProject project = Project(game) with
        {
            AddOns =
            [
                new AddOn(0, dlc, AddOn.NameFor(dlc), 200, [new AddOnPart(first, 300), new AddOnPart(second, 150)])
            ]
        };

        BuiltDisc disc = Assert.Single((await Build(project)).Discs);

        // A real build onto a real folder. The installer looks for its
        // parts by name in the folder it runs from, so that is where they
        // have to be and what they have to be called.
        Assert.Equal(File.ReadAllBytes(dlc), File.ReadAllBytes(On(disc, @"Add-ons\setup_hollow_knight_dlc.exe")));
        Assert.Equal(File.ReadAllBytes(first), File.ReadAllBytes(On(disc, @"Add-ons\setup_hollow_knight_dlc-1.bin")));
        Assert.Equal(File.ReadAllBytes(second), File.ReadAllBytes(On(disc, @"Add-ons\setup_hollow_knight_dlc-2.bin")));
        Assert.Equal(3, Directory.GetFiles(On(disc, "Add-ons")).Length);
    }

    [Fact]
    public async Task Keeps_each_game_s_add_ons_with_that_game()
    {
        GameFolder one = AGogDownload("One", 400);
        GameFolder two = AGogDownload("Two", 400);
        string forOne = APatch("patch_one_1_to_2.exe", 100);
        string forTwo = APatch("setup_two_soundtrack.exe", 100);

        DiscProject project = Project(one, two) with
        {
            AddOns = [new AddOn(0, forOne, AddOn.NameFor(forOne), 100), new AddOn(1, forTwo, AddOn.NameFor(forTwo), 100)]
        };

        BuiltDisc disc = Assert.Single((await Build(project)).Discs);

        // A disc holding four games keeps each one's patches with it, rather
        // than in one pile at the root where nobody can tell which belongs to
        // what.
        Assert.True(File.Exists(On(disc, @"01 - One\Add-ons\patch_one_1_to_2.exe")));
        Assert.True(File.Exists(On(disc, @"02 - Two\Add-ons\setup_two_soundtrack.exe")));
    }

    [Fact]
    public async Task Offers_an_add_on_under_its_game_and_dead_until_the_game_is_there()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);
        string patch = APatch("patch_hollow_knight_1.5.12620_to_1.5.12700.exe", 200);

        DiscProject project = Project(game) with
        {
            AddOns = [new AddOn(0, patch, AddOn.NameFor(patch), 200)]
        };

        BuiltDisc disc = Assert.Single((await Build(project)).Discs);
        string menu = File.ReadAllText(On(disc, @"AUTORUN\menu.hta"));

        // Named after the version it moves to, pointed at where it landed, and
        // the menu knows it cannot be pressed until the game is installed.
        Assert.Contains("name: \"Update 1.5.12700\"", menu, StringComparison.Ordinal);
        Assert.Contains("Add-ons/patch_hollow_knight", menu, StringComparison.Ordinal);
        // The gate the page asks: the game installed, and no add-on's
        // installer already running. It asks canRunAddOnYet inside.
        Assert.Contains("anAddOnMayStart(installed, anAddOnHasToWait())", menu, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gives_each_disc_of_a_disc_each_build_its_own_add_ons_and_nobody_elses()
    {
        GameFolder one = AGogDownload("One", 3000);
        GameFolder two = AGogDownload("Two", 3000);
        string forOne = APatch("patch_one_1_to_2.exe", 100);
        string forTwo = APatch("patch_two_1_to_2.exe", 100);

        DiscProject project = Project(one, two) with
        {
            Options = new DiscOptions(ADiscForEachGame: true),
            AddOns = [new AddOn(0, forOne, "Update 2 (one)", 100), new AddOn(1, forTwo, "Update 2 (two)", 100)]
        };

        BuiltDiscs built = await Build(project, capacity: Overhead + 5000);
        string menuOfTwo = File.ReadAllText(On(built.Discs[1], @"AUTORUN\menu.hta"));

        // The files always landed right. The menu did not: the project was
        // cut down to one game with the add-on list left whole, so every disc
        // offered the first game's add-ons and its own were on no button.
        Assert.True(File.Exists(On(built.Discs[1], @"Add-ons\patch_two_1_to_2.exe")));
        Assert.Contains("Update 2 (two)", menuOfTwo, StringComparison.Ordinal);
        Assert.DoesNotContain("Update 2 (one)", menuOfTwo, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Writes_one_project_file_at_the_top_for_a_disc_each_build()
    {
        DiscProject project = Project(AGogDownload("One", 3000), AGogDownload("Two", 3000));

        await Build(project, capacity: Overhead + 5000);

        // One recipe for the whole compilation, where "Open one you built"
        // looks. It was a step in each disc's pipeline, so each game's folder
        // got one describing that game alone and the top got none, and the
        // compilation could not be opened again.
        string[] written = Directory.GetFiles(_out, TheProjectAsJson.FileName, SearchOption.AllDirectories);
        Assert.Equal([APath.Combine(_out, TheProjectAsJson.FileName)], written);

        OpenedProject back = Assert.IsType<Outcome<OpenedProject>.Ok>(
            AProjectFile.Read(File.ReadAllText(written[0]))).Value;
        Assert.Equal(["One", "Two"], back.Games.Select(game => game.Name));
        Assert.Equal("HOLLOW KNIGHT", back.Label);
    }

    [Fact]
    public async Task Writes_the_project_file_beside_the_discs_of_a_set_and_only_once()
    {
        BuiltDiscs built = await Build(Project(AGogDownload("Hollow Knight", 4000, parts: 2), cut: false), capacity: Overhead + 5000);

        // A set, so three disc folders beside one recipe, and not one in each.
        Assert.Equal(3, built.Discs.Count);
        Assert.Equal(
            [APath.Combine(_out, TheProjectAsJson.FileName)],
            Directory.GetFiles(_out, TheProjectAsJson.FileName, SearchOption.AllDirectories));
    }

    [Fact]
    public void Writes_both_sizes_of_a_set_on_two()
    {
        AMixOfSizes two = new(Media.Dvd5, 1, Media.Cd);
        DiscBuilder builder = new(
            new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher(),
            "2.5.0", () => DateTimeOffset.UnixEpoch);

        builder.SaveTheRecipe(Project(AGogDownload("Hollow Knight", 400)), two, _out);

        OpenedProject back = Assert.IsType<Outcome<OpenedProject>.Ok>(
            AProjectFile.Read(File.ReadAllText(APath.Combine(_out, TheProjectAsJson.FileName)))).Value;
        Assert.Equal(two, back.Medium);
    }

    [Fact]
    public async Task Says_in_the_project_file_which_build_wrote_it_and_when()
    {
        DiscBuilder builder = new(
            new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher(),
            "2.0.0+abc123", () => DateTimeOffset.UnixEpoch);

        Outcome<BuiltDiscs> built = await builder.Build(
            Project(AGogDownload("Hollow Knight", 400)), new Medium("TEST", "a test disc", Overhead + 1_000_000),
            _out, null, CancellationToken.None);

        Assert.IsType<Outcome<BuiltDiscs>.Ok>(built);
        string json = File.ReadAllText(APath.Combine(_out, TheProjectAsJson.FileName));

        Assert.Contains("2.0.0+abc123", json, StringComparison.Ordinal);
        Assert.Contains("1970-01-01T00:00:00", json, StringComparison.Ordinal);
        Assert.Contains("\"MediaKey\": \"TEST\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Keeps_the_whole_shape_of_a_folder_of_game_files()
    {
        GameFolder game = AFolderOfGameFiles("Gothic");

        BuiltDisc disc = Assert.Single((await Build(Project(game))).Discs);

        Assert.True(File.Exists(On(disc, "Gothic.exe")));
        Assert.True(File.Exists(On(disc, @"Data\anims.vdf")));
    }

    // ---------------------------------------------------------------- options

    [Fact]
    public async Task Puts_a_way_in_at_the_top_of_the_disc_beside_the_files()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game))).Discs);

        // Where somebody looking at the disc in Explorer will actually see it.
        Assert.True(File.Exists(On(disc, "Start Here.hta")));
    }

    /// <summary>
    /// xniwo, discwright#98, 30 November 2026: the menu's own sounds. Beside
    /// the menu, renamed so a download's own name never reaches its script,
    /// and named to it.
    /// </summary>
    [Fact]
    public async Task Carries_the_menus_sounds_beside_it_and_tells_it_their_names()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);
        string move = APath.Combine(_root, "Click (soft).WAV");
        string press = APath.Combine(_root, "select.mp3");
        File.WriteAllBytes(move, [1, 2, 3]);
        File.WriteAllBytes(press, [4, 5, 6, 7]);

        BuiltDisc disc = Assert.Single((await Build(Project(game) with
        {
            Extras = new DiscExtras(MoveSoundPath: move, PressSoundPath: press)
        })).Discs);

        Assert.Equal([1, 2, 3], File.ReadAllBytes(On(disc, @"AUTORUN\move.wav")));
        Assert.Equal([4, 5, 6, 7], File.ReadAllBytes(On(disc, @"AUTORUN\press.mp3")));

        string page = File.ReadAllText(On(disc, @"AUTORUN\menu.hta"));
        Assert.Contains("moveSound: \"AUTORUN/move.wav\"", page, StringComparison.Ordinal);
        Assert.Contains("pressSound: \"AUTORUN/press.mp3\"", page, StringComparison.Ordinal);
        Assert.DoesNotContain("Click (soft)", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task Carries_one_sound_without_the_other(bool moving, bool pressing)
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);
        string sound = APath.Combine(_root, "one.wav");
        File.WriteAllBytes(sound, [9]);

        BuiltDisc disc = Assert.Single((await Build(Project(game) with
        {
            Extras = new DiscExtras(MoveSoundPath: moving ? sound : null, PressSoundPath: pressing ? sound : null)
        })).Discs);

        Assert.Equal(moving, File.Exists(On(disc, @"AUTORUN\move.wav")));
        Assert.Equal(pressing, File.Exists(On(disc, @"AUTORUN\press.wav")));

        string page = File.ReadAllText(On(disc, @"AUTORUN\menu.hta"));
        Assert.Contains(moving ? "moveSound: \"AUTORUN/move.wav\"" : "moveSound: \"\"", page, StringComparison.Ordinal);
        Assert.Contains(pressing ? "pressSound: \"AUTORUN/press.wav\"" : "pressSound: \"\"", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_menu_with_no_sounds_chosen_is_silent_as_every_menu_was()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game))).Discs);

        Assert.Empty(Directory.GetFiles(On(disc, "AUTORUN"), "move.*"));
        Assert.Empty(Directory.GetFiles(On(disc, "AUTORUN"), "press.*"));

        string page = File.ReadAllText(On(disc, @"AUTORUN\menu.hta"));
        Assert.Contains("moveSound: \"\"", page, StringComparison.Ordinal);
        Assert.Contains("pressSound: \"\"", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Always_has_its_menu_and_asks_Windows_to_open_it(bool startHere)
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game) with { Options = new DiscOptions(StartHere: startHere) })).Discs);

        // Neither is a choice since 2.0.7: the owner, 29 November 2026, "no
        // need to have these three ticks". Start Here is the one that stayed
        // a choice, and leaving it off takes nothing else with it.
        Assert.True(File.Exists(On(disc, @"AUTORUN\menu.hta")));
        Assert.True(File.Exists(On(disc, @"AUTORUN\menu.js")));
        Assert.Equal(startHere, File.Exists(On(disc, "Start Here.hta")));

        string autorun = File.ReadAllText(On(disc, "autorun.inf"));
        Assert.Contains(@"shellexecute=AUTORUN\menu.hta", autorun, StringComparison.Ordinal);
        Assert.Contains("action=Run HOLLOW KNIGHT", autorun, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leaves_the_checksums_off_when_they_were_not_asked_for()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game) with { Options = new DiscOptions(Checksums: false) })).Discs);

        Assert.False(File.Exists(On(disc, "checksums.sha256")));
    }

    [Fact]
    public async Task Puts_the_printable_artwork_on_without_being_asked()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);
        DiscArtwork artwork = new(IconPath: APicture("icon", 256, 256), BackgroundPath: APicture("bg", 1920, 1080),
            CoverPath: APicture("cover", 1200, 1700));

        BuiltDisc disc = Assert.Single((await Build(Project(game) with
        {
            Artwork = artwork,
            Options = new DiscOptions()
        }, WithRoomForABackground)).Discs);

        // The cover and the disc face are there to be PRINTED, and they are
        // carried on the disc as well, always. There used to be a setting for
        // it and the usual answer was no, because the usual answer to a
        // setting nobody understands is to leave it alone. A disc that has
        // them is one somebody can reprint the sleeve from in ten years.
        Assert.True(Directory.Exists(On(disc, "ARTWORK")));

        // The icon and the background are not that. They are what the disc
        // wears and what the menu is drawn on, so they go on regardless.
        //
        // Named after the disc, and written twice: once at the root for
        // autorun.inf and once beside the menu, which cannot reach out of
        // its own folder for it.
        Assert.True(File.Exists(On(disc, "HOLLOWKNIGHT.ico")));
        Assert.False(File.Exists(On(disc, "disc.ico")));
        Assert.True(File.Exists(On(disc, @"AUTORUN\background.png")));
    }

    [Fact]
    public async Task Names_everything_of_its_own_at_the_root_in_the_list_the_menu_copies_by()
    {
        // THE DRIFT GUARD. The menu is told what at the root belongs to the disc
        // rather than to the game, so that copying a game off its own disc does
        // not carry the menu, the autorun and the icon into somebody's game
        // folder. That list and the build that writes those files are two
        // separate pieces of code, and they drifted: the icon started being named
        // after the disc and the list went on saying "disc.ico".
        //
        // So rather than checking the list against a second list, this builds a
        // disc and checks it against what really landed. Anything the build puts
        // at the root from now on fails here until the list knows about it.
        GameFolder game = AGogDownload("Hollow Knight", 500);

        BuiltDisc disc = Assert.Single((await Build(Project(game) with
        {
            Artwork = new DiscArtwork(IconPath: APicture("icon", 256, 256))
        })).Discs);

        string line = Assert.Single(
            await File.ReadAllLinesAsync(On(disc, @"AUTORUN\\menu.hta")),
            each => each.Contains("oursNotTheGame: ", StringComparison.Ordinal));

        // The game is the installer, and an installer is the thing being copied
        // rather than something of ours. Everything else at the root is ours.
        string[] ours = [.. Directory
            .GetFileSystemEntries(disc.Folder)
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(each => !each.StartsWith("setup_", StringComparison.OrdinalIgnoreCase))];

        // A disc with nothing of its own on it would pass this vacuously.
        Assert.True(ours.Length >= 5, "expected the disc's own files at the root, found " + ours.Length);

        foreach (string each in ours)
        {
            Assert.Contains('"' + each + '"', line, StringComparison.Ordinal);
        }
    }
    [Fact]
    public async Task Puts_the_artwork_on_when_there_is_any()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);
        DiscArtwork artwork = new(IconPath: APicture("icon", 256, 256), BackgroundPath: APicture("bg", 1920, 1080),
            CoverPath: APicture("cover", 1200, 1700));

        BuiltDisc disc = Assert.Single((await Build(Project(game) with { Artwork = artwork }, WithRoomForABackground)).Discs);

        Assert.True(File.Exists(On(disc, "HOLLOWKNIGHT.ico")));
        Assert.True(File.Exists(On(disc, @"AUTORUN\background.png")));
        Assert.True(File.Exists(On(disc, @"AUTORUN\background-large.png")));
        Assert.True(File.Exists(On(disc, @"ARTWORK\cover.png")));
        Assert.True(File.Exists(On(disc, @"ARTWORK\READ ME.txt")));
    }

    // ---------------------------------------------------------------- building twice

    [Fact]
    public async Task Clears_out_what_a_previous_build_left_behind()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);

        await Build(Project(game));

        string stale = APath.Combine(_out, "disc", "left over from last time.bin");
        File.WriteAllText(stale, "x");

        BuiltDisc disc = Assert.Single((await Build(Project(game))).Discs);

        // Left there, it would be hashed into this build's checksum list and
        // burned onto the disc, where it is now correct and permanent.
        Assert.False(File.Exists(stale));
        Assert.DoesNotContain("left over", File.ReadAllText(On(disc, "checksums.sha256")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_which_disc_and_which_step_as_it_goes()
    {
        GameFolder game = AGogDownload("Big Game", 4000, parts: 3);
        List<string> said = [];

        await Build(Project(game), capacity: Overhead + 6000, progress: new Watching(said.Add));

        Assert.Contains(said, line => line.StartsWith("disc 1 of ", StringComparison.Ordinal));
        Assert.Contains(said, line => line.StartsWith("disc 2 of ", StringComparison.Ordinal));
        Assert.Contains(said, line => line.Contains("copying the files", StringComparison.Ordinal));
        Assert.Contains(said, line => line.Contains("checking every file", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Says_nothing_about_discs_when_there_is_only_one()
    {
        GameFolder game = AGogDownload("Hollow Knight", 500);
        List<string> said = [];

        await Build(Project(game), progress: new Watching(said.Add));

        // Saying "disc 1 of 1" to somebody making one disc is noise, and noise
        // in a progress line is what makes people stop reading it.
        Assert.All(said, line => Assert.DoesNotContain("disc 1 of 1", line, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Refuses_a_project_with_no_games_at_all()
    {
        Refusal refused = await Refuse(new DiscProject("EMPTY", [], new DiscOptions()));

        Assert.Contains("nothing", refused.Headline, StringComparison.OrdinalIgnoreCase);
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>
    /// What the menu, the autorun and the checksum list take off every disc
    /// before any of the game goes on it.
    /// </summary>
    /// <remarks>
    /// Written out here rather than hidden in a round number, because the first
    /// version of these tests asked for a disc of a megabyte, which is SMALLER
    /// THAN THE OVERHEAD, and every one of them was correctly refused. A test
    /// capacity now says what it is: room for the game, plus what the disc
    /// spends on being a disc.
    /// </remarks>
    private const long Overhead = 2L * 1024 * 1024;

    private static DiscProject Project(params GameFolder[] games) =>
        new("HOLLOW KNIGHT", games, new DiscOptions());

    private static DiscProject Project(GameFolder game, bool cut) =>
        new("HOLLOW KNIGHT", [game], new DiscOptions(CutFiles: cut));

    // A disc of these tests, and what every plan sets aside for a sharper background.
    private const long WithRoomForABackground = Overhead + 1_000_000 + TheBackgroundSharp.MostBytes;

    private async Task<BuiltDiscs> Build(
        DiscProject project,
        long capacity = Overhead + 1_000_000,
        IProgress<BuildProgress>? progress = null)
    {
        Outcome<BuiltDiscs> built = await Builder().Build(
            project, new Medium("TEST", "a test disc", capacity), _out, progress, CancellationToken.None);

        return Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value;
    }

    private async Task<Refusal> Refuse(DiscProject project, long capacity = Overhead + 1_000_000)
    {
        Outcome<BuiltDiscs> built = await Builder().Build(
            project, new Medium("TEST", "a test disc", capacity), _out, null, CancellationToken.None);

        return Assert.IsType<Outcome<BuiltDiscs>.No>(built).Refusal;
    }

    /// <summary>
    /// Whether Windows refuses to move this folder within the time given,
    /// which is what "held open" means to the writer. A process is in its
    /// working folder a moment after it starts, not when Start returns.
    /// </summary>
    private static bool HeldWithin(string folder, TimeSpan time)
    {
        string probe = folder + ".probe";
        DateTime until = DateTime.UtcNow + time;

        while (DateTime.UtcNow < until)
        {
            try
            {
                Directory.Move(folder, probe);
                Directory.Move(probe, folder);
            }
            catch (IOException)
            {
                return true;
            }

            Thread.Sleep(100);
        }

        return false;
    }

    /// <summary>
    /// Whether Windows lets go of this folder within the time given. A killed
    /// process has not let go when the wait for it returns: its child can
    /// still be on its way out, which is how this test first failed on the
    /// runner, building again into a folder that was still held.
    /// </summary>
    private static bool FreeWithin(string folder, TimeSpan time)
    {
        string probe = folder + ".probe";
        DateTime until = DateTime.UtcNow + time;

        while (DateTime.UtcNow < until)
        {
            try
            {
                Directory.Move(folder, probe);
                Directory.Move(probe, folder);

                return true;
            }
            catch (IOException)
            {
                Thread.Sleep(100);
            }
        }

        return false;
    }

    private static DiscBuilder Builder() =>
        new(new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher());

    private static string On(BuiltDisc disc, string relative) => APath.Combine(disc.Folder, relative);

    /// <summary>
    /// What <c>autorun.inf</c> says its icon is, or empty when it says
    /// nothing. Read off the file rather than asked of the code that wrote
    /// it, because the thing being checked is what ends up on the disc.
    /// </summary>
    private static string IconNamedIn(string autorun) =>
        autorun.Split((char)10)
            .Select(line => line.TrimEnd((char)13))
            .FirstOrDefault(line => line.StartsWith("icon=", StringComparison.OrdinalIgnoreCase))
            ?["icon=".Length..] ?? string.Empty;

    /// <summary>A GOG download: one installer, and its numbered parts.</summary>
    private GameFolder AGogDownload(string name, int bytes, int parts = 0)
    {
        string tidied = name.ToLowerInvariant().Replace(' ', '_');
        string folder = APath.Combine(_root, "src", tidied);
        Directory.CreateDirectory(folder);

        List<ListedFile> listed = [];

        Make(folder, $"setup_{tidied}.exe", bytes);
        listed.Add(new ListedFile($"setup_{tidied}.exe", bytes));

        for (int part = 1; part <= parts; part++)
        {
            Make(folder, $"setup_{tidied}-{part}.bin", bytes);
            listed.Add(new ListedFile($"setup_{tidied}-{part}.bin", bytes));
        }

        return new GameFolder(folder, GameKind.GogInstaller, name, name, listed[0], listed, [], null);
    }

    private GameFolder AFolderOfGameFiles(string name)
    {
        string folder = APath.Combine(_root, "src", name);
        Directory.CreateDirectory(folder);
        Make(folder, $"{name}.exe", 300);
        Make(folder, @"Data\anims.vdf", 200);

        ListedFile[] listed = [new($"{name}.exe", 300), new(@"Data\anims.vdf", 200)];

        return new GameFolder(folder, GameKind.FilesWithLauncher, name, name, null, listed, [listed[0]], null);
    }

    private string APatch(string name, int bytes)
    {
        string path = APath.Combine(_root, "addons", name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        byte[] contents = new byte[bytes];
        Random.Shared.NextBytes(contents);
        File.WriteAllBytes(path, contents);

        return path;
    }

    private static void Make(string folder, string relative, int bytes)
    {
        string full = APath.Combine(folder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);

        byte[] contents = new byte[bytes];
        Random.Shared.NextBytes(contents);
        File.WriteAllBytes(full, contents);
    }

    private string APicture(string name, int width, int height)
    {
        string path = APath.Combine(_root, "src", name + ".png");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using System.Drawing.Bitmap bitmap = new(width, height);
        using System.Drawing.Graphics drawing = System.Drawing.Graphics.FromImage(bitmap);
        drawing.Clear(System.Drawing.Color.SlateGray);
        bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);

        return path;
    }

    private sealed class Watching(Action<string> say) : IProgress<BuildProgress>
    {
        public void Report(BuildProgress value) => say(value.ToString());
    }
}
