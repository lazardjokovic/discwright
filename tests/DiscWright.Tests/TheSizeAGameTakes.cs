using System.Buffers.Binary;
using System.Text;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Machine;
using DiscWright.Menu;
using DiscWright.Platform;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// What a game takes once installed, read from GOG's installer when the disc
/// is made, so the menu can say "It needs 4.9 GB" before anything is
/// installed: <see cref="TheSizeAGogGameTakes"/> and the unpacking under it.
/// </summary>
/// <remarks>
/// <para>
/// The lists here are made up, in the shape read off fifteen real installers
/// on 18 December 2026: no installer of GOG's is kept in this repository. The
/// packed ones were packed once with another program's LZMA, Python's, so the
/// unpacking is held against somebody else's packing and not its own.
/// </para>
/// <para>
/// Everything here reads bytes out of somebody's download. So beside what a
/// sound list adds up to, each part is given a list cut short, damaged or not
/// a list at all, and has to say nothing rather than fall over or guess.
/// </para>
/// </remarks>
public sealed class TheSizeAGameTakes : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dw-takes-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    // ------------------------------------------------------------- unpacking

    public static TheoryData<string> EverythingPacked() =>
        ["Nothing", "OneLetter", "AbcOverAndOver", "NoPattern", "Words", "AbcPlainly", "WordsAnotherWay", "WordsAThirdWay", "FarBack", "FourDistancesInTurn"];

    [Theory]
    [MemberData(nameof(EverythingPacked))]
    public void What_another_program_packed_comes_back_as_it_was(string what)
    {
        Assert.Equal(AsItWas(what), UnpackingLzma.Unpacked(Packed(what), 1 << 20));
    }

    [Theory]
    [InlineData("Words")]
    [InlineData("FarBack")]
    [InlineData("OneLetter")]
    public void Packing_cut_short_is_nothing_and_never_part_of_it(string what)
    {
        byte[] packed = Packed(what);
        byte[] whole = AsItWas(what);

        for (int kept = 0; kept < packed.Length; kept++)
        {
            byte[]? made = UnpackingLzma.Unpacked(packed.AsSpan(0, kept), 1 << 20);

            // The last few bytes only close the packing, so losing them may
            // lose nothing. Anything else lost is nothing at all.
            if (kept < packed.Length - 5)
            {
                Assert.Null(made);
            }
            else
            {
                Assert.True(made is null || made.AsSpan().SequenceEqual(whole), $"cut to {kept} bytes it made something else");
            }
        }
    }

    [Fact]
    public void Damaged_packing_never_falls_over_and_never_makes_more_than_it_may()
    {
        byte[] packed = Packed("Words");

        for (int at = 0; at < packed.Length; at++)
        {
            byte[] damaged = [.. packed];
            damaged[at] ^= 0xFF;

            byte[]? made = UnpackingLzma.Unpacked(damaged, 3000);

            Assert.True(made is null || made.Length <= 3000, $"with byte {at} damaged it made {made?.Length} bytes");
        }

        // And bytes that were never packing at all.
        for (uint seed = 1; seed <= 300; seed++)
        {
            byte[] noise = NoPattern(40 + (int)(seed % 400), seed);
            noise[0] = 0x5D;
            noise[5] = 0;

            byte[]? made = UnpackingLzma.Unpacked(noise, 5000);

            Assert.True(made is null || made.Length <= 5000);
        }
    }

    [Fact]
    public void It_unpacks_no_more_than_it_was_told_it_may()
    {
        byte[] whole = AsItWas("AbcOverAndOver");

        Assert.Equal(whole, UnpackingLzma.Unpacked(Packed("AbcOverAndOver"), whole.Length));
        Assert.Null(UnpackingLzma.Unpacked(Packed("AbcOverAndOver"), whole.Length - 1));
        Assert.Null(UnpackingLzma.Unpacked(Packed("AbcOverAndOver"), 0));
        Assert.Null(UnpackingLzma.Unpacked(Packed("AbcOverAndOver"), -1));

        // Nothing packed is nothing, which is not the same as no answer.
        Assert.Equal(Array.Empty<byte>(), UnpackingLzma.Unpacked(Packed("Nothing"), 0));
    }

    [Fact]
    public void Bytes_that_do_not_begin_like_packing_are_nothing()
    {
        byte[] packed = Packed("Words");

        // How it was packed has to be something LZMA can be. Past that it
        // would look outside what it keeps, with a real stream behind it.
        for (int how = 225; how <= 255; how++)
        {
            Assert.Null(UnpackingLzma.Unpacked([(byte)how, .. packed[1..]], 1 << 20));
            Assert.Null(UnpackingLzma.Unpacked([(byte)how, .. Packed("FarBack")[1..]], 1 << 20));
        }

        // And the stream itself begins with a nought.
        Assert.Null(UnpackingLzma.Unpacked([.. packed[..5], 1, .. packed[6..]], 1 << 20));

        Assert.Null(UnpackingLzma.Unpacked([], 1 << 20));
        Assert.Null(UnpackingLzma.Unpacked(packed.AsSpan(0, 9), 1 << 20));
    }

    // -------------------------------------------- where the list is, in a file

    [Theory]
    [InlineData(189_292, 1_240_278_930u)]
    [InlineData(239_572, 28_730_101u)]
    [InlineData(0, 192_512u)]
    public void The_installers_own_table_says_where_its_list_is(int tableAt, uint listAt)
    {
        Assert.Equal((long?)listAt, TheSizeAGogGameTakes.WhereItsListIs(AFront(listAt, tableAt)));
    }

    [Fact]
    public void A_file_with_no_table_or_half_of_one_has_no_list_to_read()
    {
        Assert.Null(TheSizeAGogGameTakes.WhereItsListIs(new byte[300_000]));
        Assert.Null(TheSizeAGogGameTakes.WhereItsListIs([]));

        // The table begun and the file's front ending before it says where.
        byte[] front = AFront(192_512, 189_292);

        Assert.Null(TheSizeAGogGameTakes.WhereItsListIs(front.AsSpan(0, 189_292 + 43)));
        Assert.Equal((long?)192_512, TheSizeAGogGameTakes.WhereItsListIs(front.AsSpan(0, 189_292 + 44)));

        // And a table that says the list is nowhere.
        Assert.Null(TheSizeAGogGameTakes.WhereItsListIs(AFront(0, 189_292)));
    }

    // ----------------------------------------------- what the list adds up to

    private const string A = "0123456789abcdef0123456789abcdef";
    private const string B = "fedcba9876543210fedcba9876543210";
    private const string C = "00000000000000000000000000000001";

    [Fact]
    public void A_games_pieces_unpacked_and_the_installers_own_few_files_are_what_it_takes()
    {
        // Two pieces, 100 and 250 as kept, 1,000 and 4,000 unpacked. The
        // installer keeps four things: those two and 50 bytes of its own.
        byte[] list = AList(
            "5.6.2",
            Joined(Filler(20), ANote(A, 100, 1000), Filler(9), ANote(B, 250, 4000), Filler(30)),
            StoredThings(100, 250, 30, 20));

        Assert.Equal(5050, TheSizeAGogGameTakes.From(list));
    }

    [Fact]
    public void A_note_is_read_wherever_it_falls_at_an_even_place_or_an_odd_one()
    {
        // Half the notes in a real list begin at an odd byte. The first look
        // at one, which read it as letters from the start, missed those and
        // told Hollow Knight as 3 GB where it takes 5.
        for (int before = 0; before < 4; before++)
        {
            byte[] list = AList(
                "5.6.2",
                Joined(new byte[before], ANote(A, 100, 1000), new byte[1], ANote(B, 250, 4000), new byte[3], ANote(C, 10, 500)),
                StoredThings(100, 250, 10));

            Assert.Equal(5500, TheSizeAGogGameTakes.From(list));
        }
    }

    [Fact]
    public void A_piece_that_is_two_of_the_games_files_is_kept_once_and_counted_twice()
    {
        byte[] list = AList(
            "5.6.2",
            Joined(ANote(A, 100, 1000), ANote(B, 250, 4000), ANote(A, 100, 1000)),
            StoredThings(100, 250, 40));

        // 6,000 unpacked, and 40 that is not a piece: not 390 less 450.
        Assert.Equal(6040, TheSizeAGogGameTakes.From(list));
    }

    [Fact]
    public void It_is_never_less_than_the_games_own_pieces()
    {
        // The installer says it keeps less than its pieces come to, which
        // cannot be. The pieces still stand.
        Assert.Equal(5000, TheSizeAGogGameTakes.From(AList("5.6.2", Joined(ANote(A, 100, 1000), ANote(B, 250, 4000)), StoredThings(100))));

        // And a second stretch that is not lines of 74 says nothing of it.
        Assert.Equal(5000, TheSizeAGogGameTakes.From(AList("5.6.2", Joined(ANote(A, 100, 1000), ANote(B, 250, 4000)), new byte[75])));
        Assert.Equal(5000, TheSizeAGogGameTakes.From(AList("5.6.2", Joined(ANote(A, 100, 1000), ANote(B, 250, 4000)), [])));

        // Nor does one with a size below nought in it.
        Assert.Equal(5000, TheSizeAGogGameTakes.From(AList("5.6.2", Joined(ANote(A, 100, 1000), ANote(B, 250, 4000)), StoredThings(100, 250, 999, -1))));
    }

    [Fact]
    public void A_big_game_is_told_past_what_four_bytes_hold()
    {
        // Metro Exodus: 75 GB. Three pieces of 30 GB each.
        byte[] list = AList(
            "5.6.2",
            Joined(ANote(A, 20_000_000_000, 30_000_000_000), ANote(B, 20_000_000_000, 30_000_000_000), ANote(C, 20_000_000_000, 30_000_000_000)),
            StoredThings(20_000_000_000, 20_000_000_000, 20_000_000_000, 150_000_000));

        Assert.Equal(90_150_000_000, TheSizeAGogGameTakes.From(list));
    }

    [Fact]
    public void A_list_longer_than_one_block_is_joined_before_it_is_read()
    {
        // The file keeps the list in blocks of 4,096 with four bytes of a
        // check before each. A note lying across two blocks has the check in
        // the middle of it until they are joined.
        byte[] note = ANote(B, 250, 4000);
        byte[] everything = Joined(ANote(A, 100, 1000), Filler(4096 - ANote(A, 100, 1000).Length - (note.Length / 2)), note, Filler(9000), ANote(C, 10, 500));

        Assert.True(everything.Length > 3 * 4096);
        Assert.Equal(5500, TheSizeAGogGameTakes.From(AList("5.6.2", everything, StoredThings(100, 250, 10))));
    }

    [Theory]
    // A patch, and GOG's older kind: nothing of the sort in them.
    [InlineData("5.6.2", false)]
    // The older kind even if it did carry notes: that kind was never held
    // against a game really installed.
    [InlineData("5.5.0", true)]
    [InlineData("6.2.0", true)]
    [InlineData("5.60.2", true)]
    public void An_installer_without_notes_or_of_a_kind_never_measured_tells_nothing(string kind, bool withNotes)
    {
        byte[] everything = withNotes ? Joined(ANote(A, 100, 1000), ANote(B, 250, 4000)) : Filler(500);

        Assert.Equal(0, TheSizeAGogGameTakes.From(AList(kind, everything, StoredThings(100, 250, 50))));
    }

    [Fact]
    public void Bytes_that_are_not_an_installers_list_tell_nothing()
    {
        Assert.Equal(0, TheSizeAGogGameTakes.From([]));
        Assert.Equal(0, TheSizeAGogGameTakes.From(new byte[63]));
        Assert.Equal(0, TheSizeAGogGameTakes.From(new byte[5000]));
        Assert.Equal(0, TheSizeAGogGameTakes.From(NoPattern(5000)));

        // The right beginning and nothing behind it.
        Assert.Equal(0, TheSizeAGogGameTakes.From(AList("5.6.2", [], []).AsSpan(0, 64)));
        Assert.Equal(0, TheSizeAGogGameTakes.From(Joined(AList("5.6.2", [], [])[..64], NoPattern(900))));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_list_cut_short_tells_nothing_and_never_part_of_the_game(bool packed)
    {
        byte[] list = packed
            ? AListAlreadyPacked(Packed("AListWithThreeNotes"), StoredThings(100, 250, 50))
            : AList("5.6.2", Joined(ANote(A, 100, 1000), Filler(5000), ANote(B, 250, 4000), ANote(A, 100, 1000)), StoredThings(100, 250, 50));

        Assert.Equal(6050, TheSizeAGogGameTakes.From(list));

        // A download that stopped, or a file read while it was still being
        // written. Half a game's size would be a drive called big enough
        // that is not.
        for (int kept = 0; kept < list.Length; kept++)
        {
            Assert.Equal(0, TheSizeAGogGameTakes.From(list.AsSpan(0, kept)));
        }
    }

    [Theory]
    // A name that is not thirty-two letters of the kind GOG's are.
    [InlineData("after_install('0123456789abcdef0123456789abcde', 100, 1000)")]
    [InlineData("after_install('0123456789ABCDEF0123456789ABCDEF', 100, 1000)")]
    [InlineData("after_install('0123456789abcdef0123456789abcdeg', 100, 1000)")]
    // No size, half of one, or one no file could be.
    [InlineData("after_install('0123456789abcdef0123456789abcdef', , 1000)")]
    [InlineData("after_install('0123456789abcdef0123456789abcdef', 100)")]
    [InlineData("after_install('0123456789abcdef0123456789abcdef', 100, 1000")]
    [InlineData("after_install('0123456789abcdef0123456789abcdef', 100, -1000)")]
    [InlineData("after_install('0123456789abcdef0123456789abcdef', 100, 1000000000000000)")]
    [InlineData("after_install('0123456789abcdef0123456789abcdef',100,1000)")]
    // And the note GOG leaves before a piece, which says no size at all.
    [InlineData("before_install('0123456789abcdef0123456789abcdef', 'Game.exe', 1)")]
    public void Words_that_only_begin_like_a_note_are_not_counted(string words)
    {
        byte[] list = AList(
            "5.6.2",
            Joined(Encoding.Unicode.GetBytes(words), Filler(8), ANote(B, 250, 4000)),
            StoredThings(250));

        Assert.Equal(4000, TheSizeAGogGameTakes.From(list));
    }

    [Fact]
    public void A_note_at_the_very_end_of_the_list_with_its_end_missing_is_not_counted()
    {
        byte[] note = ANote(A, 100, 1000);

        for (int kept = 1; kept < note.Length; kept++)
        {
            Assert.Equal(4000, TheSizeAGogGameTakes.From(AList("5.6.2", Joined(ANote(B, 250, 4000), note[..kept]), StoredThings(250))));
        }
    }

    [Fact]
    public void A_list_packed_as_a_real_one_is_packed_adds_up_the_same()
    {
        // Three notes, one at an even place and two at odd ones, two of them
        // the same piece: packed by Python's LZMA as Inno Setup packs its own.
        Assert.Equal(6050, TheSizeAGogGameTakes.From(AListAlreadyPacked(Packed("AListWithThreeNotes"), StoredThings(100, 250, 50))));

        // And a list whose packing is damaged tells nothing.
        byte[] damaged = Packed("AListWithThreeNotes");
        damaged[40] ^= 0x55;
        damaged[^8] ^= 0x55;

        Assert.Equal(0, TheSizeAGogGameTakes.From(AListAlreadyPacked(damaged[..^6], StoredThings(100, 250, 50))));
    }

    // ----------------------------------------------- told to the quiet install

    [Fact]
    public void What_the_game_takes_is_told_with_everything_that_was_told_already()
    {
        List<(long From, int HowMany)> read = [];
        AQuietInstall before = new(1_241_037_720, 290, Parts: 2);

        AQuietInstall? told = TheSizeAGogGameTakes.Told(
            before,
            AFront(1_240_278_930, 189_292),
            (from, howMany) =>
            {
                read.Add((from, howMany));

                return AList("5.6.2", Joined(ANote(A, 100, 1000), ANote(B, 250, 4000)), StoredThings(100, 250, 50));
            });

        Assert.Equal(before with { InstalledBytes = 5050 }, told);

        // Read once, from where the table says, and no more than a list is.
        Assert.Equal([(1_240_278_930L, 16 * 1024 * 1024)], read);
    }

    [Fact]
    public void A_game_that_is_not_installed_quietly_has_nothing_read_for_it()
    {
        static byte[] Never(long from, int howMany) => throw new InvalidOperationException("Nothing was to be read.");

        Assert.Null(TheSizeAGogGameTakes.Told(null, AFront(192_512, 189_292), Never));

        // Nor one whose installer has no table saying where its list is.
        AQuietInstall quietly = new(1_241_037_720, 290);

        Assert.Same(quietly, TheSizeAGogGameTakes.Told(quietly, new byte[300_000], Never));
    }

    [Fact]
    public void An_installer_that_tells_nothing_leaves_what_was_told_as_it_was()
    {
        AQuietInstall quietly = new(29_391_968, 120, Parts: 3);

        Assert.Same(quietly, TheSizeAGogGameTakes.Told(quietly, AFront(28_730_101, 239_572), (_, _) => AList("5.5.0", Filler(900), StoredThings(40))));
        Assert.Same(quietly, TheSizeAGogGameTakes.Told(quietly, AFront(28_730_101, 239_572), (_, _) => []));
    }

    // ------------------------------------------------ onto the disc's menu

    [Fact]
    public async Task The_menu_a_disc_carries_is_told_what_the_game_takes()
    {
        List<(string Path, long From)> read = [];

        string page = await TheMenuWrittenFor(
            (_, _) => AFront(1_240_278_930, 189_292, says: "5.6.2"),
            (path, from, _) =>
            {
                read.Add((path, from));

                return AList("5.6.2", Joined(ANote(A, 100, 1000), ANote(B, 250, 4000)), StoredThings(100, 250, 50));
            });

        Assert.Contains("quiet: 1, reads: 290, bytes: 1241037720, needs: 5050}", page, StringComparison.Ordinal);
        Assert.Equal([(@"C:\games\Hollow Knight\setup_hollow_knight.exe", 1_240_278_930L)], read);
    }

    [Fact]
    public async Task A_menu_told_nothing_of_what_the_game_takes_says_no_figure_as_before()
    {
        // Nothing to read the middle of a file with.
        string page = await TheMenuWrittenFor((_, _) => AFront(1_240_278_930, 189_292, says: "5.6.2"), null);

        Assert.Contains("quiet: 1, reads: 290, bytes: 1241037720}", page, StringComparison.Ordinal);

        // An installer that tells nothing.
        page = await TheMenuWrittenFor((_, _) => AFront(1_240_278_930, 189_292, says: "5.6.2"), (_, _, _) => []);

        Assert.Contains("quiet: 1, reads: 290, bytes: 1241037720}", page, StringComparison.Ordinal);
        Assert.DoesNotContain("needs:", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_list_that_cannot_be_read_leaves_the_game_installed_as_it_always_was_and_the_disc_still_made()
    {
        string page = await TheMenuWrittenFor(
            (_, _) => AFront(1_240_278_930, 189_292, says: "5.6.2"),
            (_, _, _) => throw new IOException("The file is in use."));

        Assert.DoesNotContain("needs:", page, StringComparison.Ordinal);
        Assert.Contains("name: \"Hollow Knight\"", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_disc_really_made_from_an_installer_on_this_machines_disk_says_what_the_game_takes()
    {
        // The whole way: a file on the disk with its table in its front and
        // its list at its end, read by the builder a disc is really made with.
        string folder = Path.Combine(_root, "src", "Hollow Knight");
        Directory.CreateDirectory(folder);

        byte[] list = AList("5.6.2", Joined(ANote(A, 100, 1000), ANote(B, 250, 4000)), StoredThings(100, 250, 50));
        byte[] front = AFront(250_000, 189_292, says: "5.6.2");
        byte[] installer = Joined(front, new byte[250_000 - front.Length], list);

        File.WriteAllBytes(Path.Combine(folder, "setup_hollow_knight.exe"), installer);

        ListedFile setup = new("setup_hollow_knight.exe", installer.Length);
        GameFolder game = new(folder, GameKind.GogInstaller, "Hollow Knight", "Hollow Knight", setup, [setup], [], null);

        Outcome<BuiltDiscs> built = await new DiscBuilder(new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher()).Build(
            new DiscProject("HOLLOW KNIGHT", [game], new DiscOptions()),
            new Medium("TEST", "a test disc", 20L * 1024 * 1024),
            Path.Combine(_root, "out"),
            null,
            CancellationToken.None);

        BuiltDisc disc = Assert.Single(Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value.Discs);
        string page = File.ReadAllText(Path.Combine(disc.Folder, "AUTORUN", "menu.hta"));

        Assert.Contains($"quiet: 1, reads: 290, bytes: {installer.Length}, needs: 5050}}", page, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_installer_on_the_disk_whose_table_points_past_its_end_makes_a_disc_that_says_no_figure()
    {
        string folder = Path.Combine(_root, "src", "Hollow Knight");
        Directory.CreateDirectory(folder);

        byte[] installer = AFront(4_000_000_000, 189_292, says: "5.6.2");

        File.WriteAllBytes(Path.Combine(folder, "setup_hollow_knight.exe"), installer);

        ListedFile setup = new("setup_hollow_knight.exe", installer.Length);
        GameFolder game = new(folder, GameKind.GogInstaller, "Hollow Knight", "Hollow Knight", setup, [setup], [], null);

        Outcome<BuiltDiscs> built = await new DiscBuilder(new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher()).Build(
            new DiscProject("HOLLOW KNIGHT", [game], new DiscOptions()),
            new Medium("TEST", "a test disc", 20L * 1024 * 1024),
            Path.Combine(_root, "out"),
            null,
            CancellationToken.None);

        BuiltDisc disc = Assert.Single(Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value.Discs);
        string page = File.ReadAllText(Path.Combine(disc.Folder, "AUTORUN", "menu.hta"));

        Assert.Contains($"quiet: 1, reads: 290, bytes: {installer.Length}}}", page, StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- helpers

    private static async Task<string> TheMenuWrittenFor(Func<string, int, byte[]> theFrontOfAFile, Func<string, long, int, byte[]>? aPieceOfAFile)
    {
        RecordingWriter wrote = new();
        PlannedDisc disc = new(1, [], 0);
        ListedFile setup = new("setup_hollow_knight.exe", 1_241_037_720);
        GameFolder game = new(@"C:\games\Hollow Knight", GameKind.GogInstaller, "Hollow Knight", "Hollow Knight", setup, [setup], [], null);

        await new WriteTheMenuStep(theFrontOfAFile: theFrontOfAFile, aPieceOfAFile: aPieceOfAFile).Run(
            new BuildContext(
                new DiscProject("HOLLOW KNIGHT", [game], new DiscOptions(), Artwork: null, Extras: null, AddOns: []),
                new DiscLayout([disc], 1_000_000, true),
                disc,
                @"C:\stage",
                wrote),
            CancellationToken.None);

        return wrote.Texts.Single(text => text.Path.EndsWith("menu.hta", StringComparison.Ordinal)).Text;
    }

    /// <summary>
    /// The front of an installer with Inno Setup's table in it saying where
    /// the list is, and when <paramref name="says"/> is given, the marks
    /// that make it one of GOG's of that kind, where real ones carry them.
    /// </summary>
    private static byte[] AFront(uint listAt, int tableAt, string? says = null)
    {
        byte[] front = new byte[Math.Max(tableAt + 44, 189_740 + 64)];

        new byte[] { (byte)'r', (byte)'D', (byte)'l', (byte)'P', (byte)'t', (byte)'S', 0xCD, 0xE6, 0xD7, 0x7B, 0x0B, 0x2A }.CopyTo(front, tableAt);
        BinaryPrimitives.WriteUInt32LittleEndian(front.AsSpan(tableAt + 12), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(front.AsSpan(tableAt + 32), listAt);
        BinaryPrimitives.WriteUInt32LittleEndian(front.AsSpan(tableAt + 36), 192_512);

        if (says is not null)
        {
            Encoding.ASCII.GetBytes($"Inno Setup Setup Data ({says})").CopyTo(front, 71_692);
            Encoding.Unicode.GetBytes("GOG.com").CopyTo(front, 189_740);
        }

        return front;
    }

    /// <summary>
    /// A list as it lies in an installer's file: 64 bytes saying what wrote
    /// it, then everything it installs, then where each stored thing is.
    /// Neither stretch packed, which Inno Setup allows and reads the same.
    /// </summary>
    private static byte[] AList(string kind, byte[] everything, byte[] whereThingsAre) =>
        Joined(TheListsName(kind), AStretch(everything, packed: false), AStretch(whereThingsAre, packed: false));

    private static byte[] AListAlreadyPacked(byte[] everythingPacked, byte[] whereThingsAre) =>
        Joined(TheListsName("5.6.2"), AStretch(everythingPacked, packed: true), AStretch(whereThingsAre, packed: false));

    private static byte[] TheListsName(string kind)
    {
        byte[] name = new byte[64];

        Encoding.ASCII.GetBytes($"Inno Setup Setup Data ({kind}) (u)").CopyTo(name, 0);

        return name;
    }

    // A check of four, how many bytes follow, whether packed, then blocks
    // of 4,096 with a check of four before each.
    private static byte[] AStretch(byte[] inside, bool packed)
    {
        List<byte> blocks = [];

        for (int at = 0; at < inside.Length; at += 4096)
        {
            blocks.AddRange([0xC1, 0xC2, 0xC3, 0xC4]);
            blocks.AddRange(inside.AsSpan(at, Math.Min(4096, inside.Length - at)));
        }

        byte[] stretch = new byte[9 + blocks.Count];

        BinaryPrimitives.WriteUInt32LittleEndian(stretch.AsSpan(4), (uint)blocks.Count);
        stretch[8] = (byte)(packed ? 1 : 0);
        blocks.CopyTo(stretch, 9);

        return stretch;
    }

    private static byte[] ANote(string name, long stored, long whole) =>
        Encoding.Unicode.GetBytes($"after_install('{name}', {stored}, {whole})");

    private static byte[] StoredThings(params long[] sizes)
    {
        byte[] lines = new byte[sizes.Length * 74];

        for (int at = 0; at < sizes.Length; at++)
        {
            BinaryPrimitives.WriteInt64LittleEndian(lines.AsSpan((at * 74) + 20), sizes[at]);
            BinaryPrimitives.WriteInt64LittleEndian(lines.AsSpan((at * 74) + 28), sizes[at]);
        }

        return lines;
    }

    // What lies between the notes in a real list: lengths, names, noughts.
    private static byte[] Filler(int howMany)
    {
        byte[] filler = new byte[howMany];

        for (int at = 0; at < howMany; at++)
        {
            filler[at] = (byte)(at % 7 == 0 ? 0x82 : 0);
        }

        return filler;
    }

    private static byte[] Joined(params byte[][] pieces) => [.. pieces.SelectMany(piece => piece)];

    // ---------------------------------------------- what was packed, and how

    private static byte[] AsItWas(string what) => what switch
    {
        "Nothing" => [],
        "OneLetter" => [(byte)'A'],
        "AbcOverAndOver" or "AbcPlainly" => Abc(5000),
        "NoPattern" => NoPattern(600),
        "Words" or "WordsAnotherWay" or "WordsAThirdWay" => Words(2000),

        // The same bytes again 70,000 further on, and again: a distance
        // further back than the short ways of writing one reach.
        "FarBack" => Joined(NoPattern(300), new byte[70000], NoPattern(300), Abc(40), NoPattern(300, 7), new byte[5000], NoPattern(300, 7)),

        // Twelve bytes from 300 back, twelve from 500, from 800, from 1,100
        // and round again, so each is the distance used three before: the
        // packing keeps the last four and says only which.
        "FourDistancesInTurn" => FourDistancesInTurn(),
        _ => throw new ArgumentOutOfRangeException(nameof(what)),
    };

    private static byte[] FourDistancesInTurn()
    {
        List<byte> made = [.. NoPattern(1200)];
        int[] back = [300, 500, 800, 1100];

        for (int turn = 0; turn < 200; turn++)
        {
            for (int n = 0; n < 12; n++)
            {
                made.Add(made[^back[turn % 4]]);
            }
        }

        return [.. made];
    }

    private static byte[] Abc(int howMany) => [.. Enumerable.Range(0, howMany).Select(at => (byte)('a' + (at % 3)))];

    private static byte[] NoPattern(int howMany, uint seed = 1)
    {
        byte[] bytes = new byte[howMany];
        uint x = seed;

        for (int at = 0; at < howMany; at++)
        {
            x = unchecked((x * 1103515245) + 12345);
            bytes[at] = (byte)(x >> 16);
        }

        return bytes;
    }

    private static byte[] Words(int howMany)
    {
        string[] words = ["install", "folder", "game", "disc", "menu", "play", "saved", "drive", "music", "cover", "patch", "setup", "part", "read", "copy", "done"];
        StringBuilder said = new();
        uint x = 1;

        while (said.Length < howMany)
        {
            x = unchecked((x * 1103515245) + 12345);
            said.Append(words[(x >> 16) & 15]).Append(' ');
        }

        return Encoding.ASCII.GetBytes(said.ToString(0, howMany));
    }

    /// <summary>
    /// Each of those as Python's LZMA packed it on 18 December 2026: the
    /// five bytes that say how, then the stream, which ends with its mark.
    /// The three ways are how much of the byte before and of the place in
    /// the file the packing looks at: 3, 0, 2 as Inno Setup packs, then
    /// 0, 0, 0, then 1, 3, 4, then 4, 0, 2.
    /// </summary>
    private static byte[] Packed(string what) => Convert.FromBase64String(what switch
    {
        "Nothing" => "XQAAIAAAg//7///AAAAA",
        "OneLetter" => "XQAAIAAAIMH7////4AAAAA==",
        "AbcOverAndOver" => "XQAAIAAAMJiIrUs3EqMxhd36UwTt699CuBLzH+qYroEBFuwTiWq5//+hkgAA",
        "NoPattern" => "XQAAIAAAYx+MJrJbdj5O3uoWCdPEhyRgvv4VGZizUshfWKg3FkvAULBI9Q8UWbHQaD4g1MdGvlhApWcw6deYxruU3s4iHrSb/oUpUMoCAGPhg6EZSCXR1BihBqWr/Ui6dq74pQGy/C41UZBtRKsEyD2tlrHok3k+KdgbqGr9fIS3IKdgHDaNzABOQRb4vH91yyswSHgTrtaJDDadgvE92nm9qoyqfNnxXdp6deWQYzFq0voZZrILtnM8dIJIgepIMnntbp09v7XMclvVO966JkzWYYnr6H/PGYlkM/UWqJnKl2SPwsNSfB5pChss1yDioXFi4sAKBRna9IfoRBH5BlEmvZ3sDnzyMcco0PLWz7zmQ74Vcu7hJ3lumtoXWXx3qgNQfN5nYoX+0XE8nAQhUYf40F3HwKAGgdmPn8NxO0+EZ7oJDOxeFaNLF6LP9tZbVbLRR3tYpMRsrc9C+kGUnkl+WyKd5mCrwCoKl4Abj3ijXCFwTPb/+f0SS5142nZbojTDS/fvIJQPNXBLVViP0EksgI9CnjaKYJv4+ozHtVDCW2QkA+QEmPRBjYryvBlBq5SB8D8czuE0SFBEwCut70V0rTvq95Mc13WdbobqqcRk6hKNSH5Z8wHtshtQo5Q6K6oaNLJHY0vDlbuk61UKXHyjUBRb8QYE7T0H+E6JGmFm/uRIKGmElTOv3nS42HV8DaNVf/+6lnj1uJQjbb4WyTNsPVR3Q4lOUD+TU7TyoW94NtaWwQnASBTwk6O3HgyrPRHyO5IS/E3yFtkoXrcbc8hcJEZDMw95tm4IdXuu/Z3GkijCVdpDM2/JIw4xQZNHtGyT///u+oAA",
        "Words" => "XQAAIAAAOZhLMuwFkZR93FPaiwUv8/Dl51CMl6fXJER55t0oKrDGvGU+qeleI/lcEPWkzYw2QjfakFAXs6NQk6infNpA/8XXYW1t1cOYqirW17oVlSivFdqvSfJdm6kPtzbN9uviAVWQr7FR7O1z/teq7OX/Zt6YR+G6Xqq1Qk8rwxGuIpAnZs3ElA3uQnHcReyTKC4YlMihbELpaOHCKPqMsIqJjJrIZNbzi6vDNyQ0KqK5gk0UY553vbRbLbY3soOkOsajHtZ+KclGounZwPYeRCQELU4+wgDh01I57zZXp7oUYYIuZfCXTFkqaJpjc/rqH+F2xnJtFL1X4S8mAV9ODEg0f5ROunzueK+Dg/AcrlKx1zsDpTS5BWBZOvz72Vx64LD7MJ9bmhPcyKrR4Z/SSnX7Qc1IULMx5pOACJ1gBEXxV79ugxWdZnz99pLJ/5RjKTqvEOIeEGbzhHtLkqC2RQRD83fhKdIPsZq3QoikCEIkPZhs2pe3JTVBZBMZReSjaiJsq+TmtoEV6M3uDjNiEiPp/toom3EJZkGWHw6D9qVCRna2NHPZkl6e/V8X4aCmJliQWVOtJK+vekxdUzNDC0KdBhezk+0Yp0KV2UpyDk3wcAPYP+mWOGu//4Qj0AA=",
        "AbcPlainly" => "AAAAIAAAMJmr4ic6aNGQO+jr2+5QyynHRsGhz4qb2ClJk4G41k///7gGAAA=",
        "WordsAnotherWay" => "0AAAIAAAOZhKxlMggMZvORgNKY0dDg5340oCnEJjNV1bRuk/VQZB9TGrv6mrTghANLY4IDC0E5mhuSiQ5rxGaBF64A6zL7FFCZZGovrmVa6rHgGNb+nK9WjBBck9jw7PxuAAOQIzSCb3fGB0/3FsUP4i0oB4Q1keJf48SPXn7waNMOiTnOpR4X5CtRFfhP024V95SXi0NuDk9ffeC5j3sKMIywkxkxdTBfoLm3EepF4Ihm6EzHgH2JHpA/EcZqpn681eTBcoXvdOFI9eBfjZE5Yq4l6pPPOXTcx2kM9H90Y4SLjvLR8MOiT5Waau2+ft4Ct3CbhsDYkKofRVTzjffHB4Z+STgrqHTeaS2REdEtaAdKzqtrhKATDWGJRphhm9zJj5V5peQ5Dc+fwu7N63eosRDfngrNu4DzFbt+fYErs7GDefohZ4ny+jCCPNaN/qGKXd9we1B0NDZZNnZg4TN+gjheWZY7s+BQzmsxTY2CHo/ZHEG9mFCMeQy/vyd+zWf/bbJIJF9ecFFpYXQeerQowXBRFYEchdpz+I5/Bxe9AaZCcCdKjGmN+2v6dx89vOjgsfxdYCV0hYgCljTCO00JjDipqZx0ElMHW2O2LFN7lXxyDOapF4rJJFlghWzmGXP34vxn6huZHP2ZKqCgV6ixX///Ukz4U=",
        "WordsAThirdWay" => "XgAAIAAAOZhKxnE3AQxGM4dKRXZotM0SyKSr5PTdIzaGgKzx3GOLX8qDiLu2Zo8h5bK5xXgKuv/i7cnf5bu/CLfrWC+JTt8COMx3o1fWbz2QUpIsL4hEtL+0ExB9aOH4MZb7MUMzgbyp11LLWrKdy4QUQZWlF0JxXMYH5ULM0soh0w9f481qFC8XBxU+GNZrfZ9QcubwUniaUFW2hc90E+Oq/QKNlMTlAu3GXy+9YPbXnxVoGgt904V1zPVdyy3LZ+VH0kJJlYsn3oa96qbX8SVD/KSePppOW3xDqgWzEe+5LHqt4tKGsAZNGvpp3Sb2c39UU8vOXIN8zmrr/IL3OSoZO0ZMdnl/WQxFcmjni9yIlTEjR5F0gVjqa64uhQzS/SRljjHR1VgIOblbFDy4/zzZ3hg8E+tj5Bv6YpbjvVwwkLo2hNugaATjhKaCkHHIStARb5ejkmyuQ9kVicen8NCJvi+JmQ32fnzzXuFUNMd8Fb+oZsM9Z0JITJCgtSaERjBbeVnQr7nql3DuUBbxVVhzDXh/PCXWzY4iuQBBrWMB8mLHKjnv1OKzHlWlhfWH7YVG2uw2cbc2zLcMXNGPGDi+BXq20e6pSkDp6Pj25xU0XOE5tcdEYS9iSFySswGn//Pkeyc=",
        "FarBack" => "XQAAIAAAYx+MJrJbdj5O3uoWCdPEhyRgvv4VGZizUshfWKg3FkvAULBI9Q8UWbHQaD4g1MdGvlhApWcw6deYxruU3s4iHrSb/oUpUMoCAGPhg6EZSCXR1BihBqWr/Ui6dq74pQGy/C41UZBtRKsEyD2tlrHok3k+KdgbqGr9fIS3IKdgHDaNzABOQRb4vH91yyswSHgTrtaJDDadgvE92nm9qoyqfNnxXdp6deWQYzFq0voZZrILtnM8dIJIgepIMnntbp09v7XMclvVO966JkzWYYnr6H/PGYlkM/UWqJnKl2SPwsNSfB5pChss1yDioXFi4sAKBRna9IfoRBH5BlEmvZ3sDnzyMcco0PLWz7zmQ74Vcu7hJ3lumtoXWXx3qgNQfN5nYoX+0XE8nAQhUYf40F3HwKAGgdmPn8NxO0uFRN9+FG8OQO0D+J/QZsBDQVpRcUHFQR2MXgTu1fjBLnWKlnIjq+m/KTUZ+hVeQ+p3FxeXXEo30CkyPAOtXILj7aT9SXw9zLGNR14oom5pLIAiqTHElPSaOAIhrgYEglScqVIdRqwsEcheEEuMfqw+OzdHRRKzuso95H00PbZcuPjkNmiZOarCuWPY8fJSurufK4B85YX49JhmoA3zeNEo7zAQE16meG8ZwgRVx5v4TVNNgas9xUVyx6c9FZPHNSxgJOLpTCqphf2WlFQ1QycMD34hpYNFq5mlDFOBHmXHr5QXF6J+sZypOQhF1upNIgA9W43fjCwjCE/ik5XmMIvQWmE2XAKP3YeHVVjot2SLOL2m7Nl3hk9oazlCyOmls0vt7NMyw6D0Nu/AoMuwZoy9txOH9e04dVyz2aqymGDXl0qypoSksUMtNdmIsz4DSxpiOeadBJCp+Gyxq15Ez20BB7KeRuFKBDOcuNLuiBeWN0TsWiNzxzYdWgrtUyvtm9RIW+M7ZCAt26Grci5Ip4RNBnozr///6w3o5w==",
        "FourDistancesInTurn" => "XQAAIAAAYx+MJrJbdj5O3uoWCdPEhyRgvv4VGZizUshfWKg3FkvAULBI9Q8UWbHQaD4g1MdGvlhApWcw6deYxruU3s4iHrSb/oUpUMoCAGPhg6EZSCXR1BihBqWr/Ui6dq74pQGy/C41UZBtRKsEyD2tlrHok3k+KdgbqGr9fIS3IKdgHDaNzABOQRb4vH91yyswSHgTrtaJDDadgvE92nm9qoyqfNnxXdp6deWQYzFq0voZZrILtnM8dIJIgepIMnntbp09v7XMclvVO966JkzWYYnr6H/PGYlkM/UWqJnKl2SPwsNSfB5pChss1yDioXFi4sAKBRna9IfoRBH5BlEmvZ3sDnzyMcco0PLWz7zmQ74Vcu7hJ3lumtoXWXx3qgNQfN5nYoX+0XE8nAQhUYf40F3HwKAGgdmPn8NxO0+EZ7oJDOxeFaNLF6LP9tZbVbLRR3tYpMRsrc9C+kGUnkl+WyKd5mCrwCoKl4Abj3ijXCFwTPb/+f0SS5142nZbojTDS/fvIJQPNXBLVViP0EksgI9CnjaKYJv4+ozHtVDCW2QkA+QEmPRBjYryvBlBq5SB8D8czuE0SFBEwCut70V0rTvq95Mc13WdbobqqcRk6hKNSH5Z8wHtshtQo5Q6K6oaNLJHY0vDlbuk61UKXHyjUBRb8QYE7T0H+E6JGmFm/uRIKGmElTOv3nS42HV8DaNVf/+6lnj1uJQjbb4WyTNsPVR3Q4lOUD+TU7TyoW94NtaWwQnASBTwk6O3HgyrPRHyO5IS/E3yFtkoXrcbc8hcJEZDMw95tm4IdXuu/Z3GkijCVdpDM2/JIw4xQZNE5QCNOpPc1TktkSsaxGACWis6VoFgeUmsuuHHBLgW4uxVLJ5CO32tW6DgpyG0A6mfaH0NmLr7MrmZksTCKkpuKMtvvDBzyfiBhc39uPIXrlMvEakiG6TCXvHSB1S90zFaQRqN6nV2OPG+aYHV6I6uNtIbap8RtiG0pIqlpu4aLbrL/2WYidWSZOLiOGOOK7b2GzMPMhG60u++sbkYgrbvZkQ+XW2uyglO7Yh5XeFP2wiz5HH/ngzof6ao5eLbTHMhNN3lPpjOGOu1rbXSizYiiZUIYJljcQccCEdB60aRsAuIfkAjXNE/MrtGvJ7AKpRSn0nSmWdhLq8WFxXJMNzONzKWdnHTs3+shzPgCMm2nRMrk6DIp0uLLEK2kVOBUVR+fITiGgdCAm+Bi0ysB4DChMsFXcX8slHuvd5DqN1ZYbJJCliOzaDLKREesCx11ZKeK4dZ4AzedAg1/sLnkzYvAaUnFMA7WYg2g2ilX3j97bZiIHv3J+X7EYw5WNVWyNdM3HikI4ZNQyhuLbI/ggVOoF61+8iH5jgB/dogKYOBqOTwwSdoY5rlG+uQOl4wKLCW6M7+nSqR6plSxAFVqipfVJc5WetFSQeEIU4YM4kEGfyewMNGbj/J9AbEMRmoJ3uuz4l0QqAIDdxD8VCvGwYXtzyuMKsJ3P93oalCiqR9rbNk3Tx+N/Suo4vq2qPBD6U5QQ3tFPUWjjEhcalqpKxrXWY/+HtRwKiIyu8SP/agxLNMivPz0Fh3JaecbwjhuA9cCcg8ZEbejl1wnTcKZTqfk+Lcg4fF68q0oArjpNuYBWUBMykJhqECTxvun14HxaJ0GPXOVXBlQHD+rruMvH2OHS5YgsOCy5YKRJFref29Gdyiu8g/XoNeapxPJuiaPCCxryMynp3+iOsZaQVCu0H//79PbiA=",
        "AListWithThreeNotes" => "XQAAIAAAA4AtKP9PVicfLpeDAsmgOGdjbgmmDpFGNiVc3APsuPJzzSxfJDL8+1f7czJIqMQRUiV2urE9h4Y1WkH76850ikR2mdJ7F3gJWuRgsSpxarllscb/RRyd52bSDK2mcIg969qXEUC7R3U36F097cXdHO+Oex37XcpJN+zpkSz0oqkJQR17WCwlkrWQjuX0DV4EeDl/hondmi6awoCVUaLGGtMOhz/5/R/kAyFV5n3sdIBNQ4d6M9oNg/NFl1/dEyd3defP2BNNYFsnOUADPgL/fGNek+xO4NZ3aLVfh4mjpquSNZPbJKFUJtha6dGX1c+7+c+n4UPjVY4JcAUJJ1Ns1lGuVqH8d91AcmUAVbk25L+vUSj6HAjDrjDTcr6EzGeSTDG6r5PZ+Ta1gqkLhqAbDs8VYT+MkwycdXE+J04eNIq4FdU6qOsD/LAupz5dQ3yRDxGZXVtr/pVooZD7o/QiqgBrJScBPhtFoCKbgvjqTX//8Fr6lQ==",
        _ => throw new ArgumentOutOfRangeException(nameof(what)),
    });
}
