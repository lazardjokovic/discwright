using System.ComponentModel;
using System.Buffers.Binary;
using System.IO.Compression;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Machine;
using DiscWright.Menu;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// A font file of somebody's own for the disc's menu. The owner, 2026-11-20:
/// "would it work on every Windows machine if the user uploads their own
/// font?"
/// </summary>
/// <remarks>
/// <para>
/// Measured that day in a real menu window: a TrueType file loaded only when
/// its own flag says it may be installed, and the same font wrapped as WOFF
/// loaded whatever the flag said. So the disc carries WOFF, and most of this
/// is that the wrapping loses nothing: every table of the font comes back
/// out of it byte for byte.
/// </para>
/// <para>
/// That the menu then wears it is the menu's, which no test can see. It was
/// measured in a real one with a font this code wrapped.
/// </para>
/// </remarks>
public sealed class AFontOfOnesOwn : IDisposable
{
    private readonly string _folder = APath.Combine(
        Path.GetTempPath(), "dwfont_" + Guid.NewGuid().ToString("N")[..8]);

    public AFontOfOnesOwn() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    // ------------------------------------------------------------ the wrapping

    [Theory]
    [InlineData(0x00010000u)]
    [InlineData(0x4F54544Fu)]
    [InlineData(0x74727565u)]
    public void Every_table_comes_back_out_of_the_wrapping_byte_for_byte(uint kind)
    {
        Dictionary<string, byte[]> tables = SomeTables();
        byte[] font = AFontOf(kind, tables);

        byte[] woff = Assert.IsType<byte[]>(AFontForTheMenu.AsWoff(font));

        Assert.Equal(tables, Unwrapped(woff, out uint flavour, out uint saysItsLength, out uint saysUnwrapped));
        Assert.Equal(kind, flavour);
        Assert.Equal((uint)woff.Length, saysItsLength);

        // What it would come to unwrapped: the header, the list, and every
        // table on a boundary of four.
        Assert.Equal((uint)(12 + (16 * tables.Count) + tables.Values.Sum(each => (each.Length + 3) & ~3)), saysUnwrapped);
    }

    [Fact]
    public void The_tables_are_listed_in_the_order_of_their_names_and_each_starts_on_a_boundary_of_four()
    {
        byte[] woff = AFontForTheMenu.AsWoff(AFontOf(0x00010000, SomeTables()))!;
        int count = BinaryPrimitives.ReadUInt16BigEndian(woff.AsSpan(12));
        List<uint> tags = [];

        for (int each = 0; each < count; each++)
        {
            Span<byte> entry = woff.AsSpan(44 + (20 * each));

            tags.Add(BinaryPrimitives.ReadUInt32BigEndian(entry));
            Assert.Equal(0u, BinaryPrimitives.ReadUInt32BigEndian(entry[4..]) % 4);
        }

        Assert.Equal(tags.Order(), tags);
        Assert.Equal(0, woff.Length % 4);
    }

    [Fact]
    public void A_table_that_will_not_squeeze_is_kept_as_it_is()
    {
        // The format says a table whose two lengths agree was stored plain,
        // and one stored squeezed at the same length would be read as plain.
        byte[] noise = new byte[512];
        new Random(4).NextBytes(noise);

        byte[] woff = AFontForTheMenu.AsWoff(AFontOf(0x00010000, new() { ["glyf"] = noise, ["name"] = new byte[2000] }))!;

        (int stored, int original) glyf = LengthsOf(woff, "glyf");
        (int stored, int original) name = LengthsOf(woff, "name");

        Assert.Equal(glyf.original, glyf.stored);
        Assert.True(name.stored < name.original);
        Assert.Equal(noise, Unwrapped(woff, out _, out _, out _)["glyf"]);
    }

    [Fact]
    public void A_file_that_is_WOFF_already_goes_on_as_it_is()
    {
        byte[] woff = AFontForTheMenu.AsWoff(AFontOf(0x00010000, SomeTables()))!;

        Assert.Null(AFontForTheMenu.WhyNot(woff));
        Assert.Equal(woff, AFontForTheMenu.AsWoff(woff));
    }

    [Fact]
    public void A_real_font_off_this_machine_is_wrapped_and_comes_back_whole()
    {
        string georgia = APath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "georgia.ttf");

        Assert.True(File.Exists(georgia), "Georgia has been on every Windows since 2000 and is not on this one.");

        byte[] font = File.ReadAllBytes(georgia);
        byte[] woff = Assert.IsType<byte[]>(AFontForTheMenu.AsWoff(font));

        Assert.True(woff.Length < font.Length, "Wrapped, it is squeezed, and came out no smaller.");

        Dictionary<string, byte[]> back = Unwrapped(woff, out uint flavour, out _, out _);

        Assert.Equal(BinaryPrimitives.ReadUInt32BigEndian(font), flavour);
        Assert.Equal(TablesOf(font), back);
        Assert.Contains("glyf", back.Keys);
    }

    // -------------------------------------------------------- what is not one

    [Theory]
    [InlineData("", "It is not a font file.")]
    [InlineData("short", "It is not a font file.")]
    [InlineData("this is a text file and not a font", "It is not a TrueType, OpenType or WOFF font.")]
    public void What_is_not_a_font_is_said_in_words(string text, string why)
    {
        byte[] file = System.Text.Encoding.ASCII.GetBytes(text);

        Assert.Equal(why, AFontForTheMenu.WhyNot(file));
        Assert.Null(AFontForTheMenu.AsWoff(file));
    }

    [Fact]
    public void A_collection_of_several_fonts_is_turned_away_and_says_what_to_choose()
    {
        byte[] collection = new byte[64];
        BinaryPrimitives.WriteUInt32BigEndian(collection, 0x74746366);

        Assert.Equal(
            "It is a collection of several fonts in one file. Choose a file that holds one.",
            AFontForTheMenu.WhyNot(collection));
    }

    [Fact]
    public void A_font_cut_short_is_damaged_and_never_read_past_its_end()
    {
        byte[] font = AFontOf(0x00010000, SomeTables());

        foreach (int kept in new[] { 12, 20, font.Length / 2, font.Length - 1 })
        {
            byte[] cut = font[..kept];

            Assert.Equal("The font file is damaged: its list of tables runs past its end.", AFontForTheMenu.WhyNot(cut));
            Assert.Null(AFontForTheMenu.AsWoff(cut));
        }
    }

    [Fact]
    public void A_font_that_says_it_has_no_tables_is_damaged()
    {
        byte[] none = new byte[12];
        BinaryPrimitives.WriteUInt32BigEndian(none, 0x00010000);

        Assert.NotNull(AFontForTheMenu.WhyNot(none));
    }

    // ---------------------------------------------------------- the real files

    [Fact]
    public void The_real_writer_puts_WOFF_on_the_disc_from_a_TrueType_file()
    {
        string source = APath.Combine(_folder, "mine.ttf");
        string onTheDisc = APath.Combine(_folder, AFontForTheMenu.FileName);
        byte[] font = AFontOf(0x00010000, SomeTables());
        File.WriteAllBytes(source, font);

        WindowsFonts fonts = new();

        Assert.Null(fonts.WhyNot(source));

        fonts.WriteForTheMenu(source, onTheDisc);

        byte[] written = File.ReadAllBytes(onTheDisc);

        Assert.Equal(0x774F4646u, BinaryPrimitives.ReadUInt32BigEndian(written));
        Assert.Equal(SomeTables(), Unwrapped(written, out _, out _, out _));
    }

    [Fact]
    public void The_real_writer_says_why_not_and_writes_nothing_for_a_file_that_is_no_font()
    {
        string source = APath.Combine(_folder, "notes.txt");
        string onTheDisc = APath.Combine(_folder, AFontForTheMenu.FileName);
        File.WriteAllText(source, "this is a text file and not a font");

        WindowsFonts fonts = new();

        Assert.Equal("It is not a TrueType, OpenType or WOFF font.", fonts.WhyNot(source));

        fonts.WriteForTheMenu(source, onTheDisc);

        Assert.False(File.Exists(onTheDisc));
    }

    [Fact]
    public void The_real_writer_says_a_file_that_is_gone_cannot_be_read()
    {
        Assert.StartsWith(
            "It cannot be read: ",
            new WindowsFonts().WhyNot(APath.Combine(_folder, "gone.ttf")),
            StringComparison.Ordinal);
    }

    // --------------------------------------------------------------- the page

    [Fact]
    public void A_menu_with_a_font_of_its_own_loads_it_from_beside_the_page_and_wears_it_first()
    {
        string page = MenuWriter.MenuPage(AMenu() with { HasAFontOfItsOwn = true, Look = new MenuLook(Font: MenuFont.Georgia) });

        Assert.Contains(
            "@font-face { font-family: \"DiscWright Menu Font\"; src: url(\"menu-font.woff\") format(\"woff\"); }",
            page,
            StringComparison.Ordinal);

        // First its own, and after it the face from the list, for a machine
        // too old to load a font from a disc.
        Assert.Contains(
            "font-family: \"DiscWright Menu Font\", Georgia, \"Times New Roman\", serif;",
            page,
            StringComparison.Ordinal);
        Assert.DoesNotContain("%%OWNFONT%%", page, StringComparison.Ordinal);
        Assert.True(
            page.IndexOf("@font-face", StringComparison.Ordinal)
                < page.IndexOf("font-family: \"DiscWright Menu Font\", Georgia", StringComparison.Ordinal));
    }

    [Fact]
    public void A_menu_without_one_says_nothing_about_loading_a_font()
    {
        string page = MenuWriter.MenuPage(AMenu());

        Assert.DoesNotContain("@font-face", page, StringComparison.Ordinal);
        Assert.DoesNotContain("DiscWright Menu Font", page, StringComparison.Ordinal);
        Assert.DoesNotContain("%%OWNFONT%%", page, StringComparison.Ordinal);
        Assert.Contains("font-family: Tahoma, sans-serif;", page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_fonts_file_name_never_reaches_the_page()
    {
        // The page is told only that there is one. It is always called the
        // same on the disc, so a name with a quote in it is nobody's worry.
        Assert.Equal("menu-font.woff", AFontForTheMenu.FileName);
        Assert.DoesNotContain('"', AFontForTheMenu.FamilyOnThePage);
        Assert.DoesNotContain(';', AFontForTheMenu.FamilyOnThePage);
    }

    // -------------------------------------------------------- the project file

    [Fact]
    public void A_saved_project_names_the_font_file_and_comes_back_with_it()
    {
        string saved = Saved(new DiscArtwork(MenuFontPath: @"D:\fonts\Mine Regular.ttf"));

        Assert.Contains("\"MenuFontFile\": \"D:\\\\fonts\\\\Mine Regular.ttf\"", saved, StringComparison.Ordinal);
        Assert.Equal(
            @"D:\fonts\Mine Regular.ttf",
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value.Artwork.MenuFontPath);
    }

    [Fact]
    public void A_project_with_no_font_of_its_own_says_nothing_about_one()
    {
        string saved = Saved(null);

        Assert.DoesNotContain("MenuFontFile", saved, StringComparison.Ordinal);
        Assert.Null(Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value.Artwork.MenuFontPath);
    }

    [Fact]
    public void A_font_alone_is_artwork_worth_keeping()
    {
        Assert.True(new DiscArtwork(MenuFontPath: @"D:\fonts\mine.ttf").IsAnything);
        Assert.False(new DiscArtwork().IsAnything);
    }

    // ---------------------------------------------------------- room on a disc

    [Fact]
    public void The_menus_sounds_count_towards_what_every_disc_holds()
    {
        DiscProject with = AProject(null) with { Extras = new DiscExtras(MoveSoundPath: @"D:\s\move.wav", PressSoundPath: @"D:\s\press.wav") };
        DiscProject one = AProject(null) with { Extras = new DiscExtras(PressSoundPath: @"D:\s\press.wav") };
        DiscProject without = AProject(null);

        Assert.Equal(2 * 3000, DiscOverhead.For(with, _ => 3000) - DiscOverhead.For(without, _ => 3000));
        Assert.Equal(3000, DiscOverhead.For(one, _ => 3000) - DiscOverhead.For(without, _ => 3000));

        // Not something one disc of a set carries: every disc has its menu.
        Assert.False(with.Extras!.IsAnythingOnOneDisc);
    }

    [Fact]
    public void The_font_counts_towards_what_a_disc_holds()
    {
        DiscProject with = AProject(new DiscArtwork(MenuFontPath: @"D:\fonts\mine.ttf"));
        DiscProject without = AProject(null);

        long each = 700_000;

        Assert.Equal(each, DiscOverhead.For(with, _ => each) - DiscOverhead.For(without, _ => each));
    }

    // ---------------------------------------------------------------- helpers

    private static MenuFacts AMenu() =>
        new("Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true);

    private static DiscProject AProject(DiscArtwork? artwork)
    {
        ListedFile only = new("setup_hollow_knight.exe", 1000);

        return new DiscProject(
            "HOLLOW KNIGHT",
            [new GameFolder(@"C:\games\Hollow Knight", GameKind.GogInstaller, "Hollow Knight", "Hollow Knight", only, [only], [], null)],
            new DiscOptions(),
            Artwork: artwork,
            Extras: null,
            AddOns: []);
    }

    private static string Saved(DiscArtwork? artwork) =>
        TheProjectAsJson.Of(AProject(artwork), "2.0.5", "DVD5", @"C:\out", DateTimeOffset.UtcNow);

    /// <summary>Tables of several sizes, one of a length that is no multiple of four.</summary>
    private static Dictionary<string, byte[]> SomeTables()
    {
        Random random = new(11);
        Dictionary<string, byte[]> tables = [];

        foreach ((string tag, int length, bool noisy) in new[]
                 {
                     ("name", 301, false), ("cmap", 64, false), ("glyf", 4096, true), ("head", 54, false), ("OS/2", 96, false),
                 })
        {
            byte[] bytes = new byte[length];

            if (noisy)
            {
                random.NextBytes(bytes);
            }
            else
            {
                for (int at = 0; at < length; at++)
                {
                    bytes[at] = (byte)(at % 7);
                }
            }

            tables[tag] = bytes;
        }

        return tables;
    }

    /// <summary>
    /// A head table with this square and an OS/2 table of this version
    /// with these capitals, at the places the format keeps them, and one
    /// more table besides. Every other byte is a pattern, so they squeeze.
    /// </summary>
    private static Dictionary<string, byte[]> TablesSaying(int capitals, int square, int version = 4)
    {
        byte[] head = new byte[54];
        byte[] metrics = new byte[96];

        for (int at = 0; at < metrics.Length; at++)
        {
            metrics[at] = (byte)(at % 3);
        }

        BinaryPrimitives.WriteUInt16BigEndian(head.AsSpan(18), (ushort)square);
        BinaryPrimitives.WriteUInt16BigEndian(metrics, (ushort)version);
        BinaryPrimitives.WriteInt16BigEndian(metrics.AsSpan(88), (short)capitals);

        return new() { ["head"] = head, ["OS/2"] = metrics, ["name"] = new byte[300] };
    }

    /// <summary>A font file of this kind holding these tables, in an order that is not the order of their names.</summary>
    private static byte[] AFontOf(uint kind, Dictionary<string, byte[]> tables)
    {
        string[] order = [.. tables.Keys.OrderByDescending(each => each, StringComparer.Ordinal)];
        int at = 12 + (16 * order.Length);
        using MemoryStream font = new();
        Span<byte> four = stackalloc byte[4];
        Span<byte> two = stackalloc byte[2];

        BinaryPrimitives.WriteUInt32BigEndian(four, kind);
        font.Write(four);
        BinaryPrimitives.WriteUInt16BigEndian(two, (ushort)order.Length);
        font.Write(two);
        font.Write(new byte[6]);

        foreach (string tag in order)
        {
            font.Write(System.Text.Encoding.ASCII.GetBytes(tag));
            BinaryPrimitives.WriteUInt32BigEndian(four, (uint)tag.GetHashCode(StringComparison.Ordinal));
            font.Write(four);
            BinaryPrimitives.WriteUInt32BigEndian(four, (uint)at);
            font.Write(four);
            BinaryPrimitives.WriteUInt32BigEndian(four, (uint)tables[tag].Length);
            font.Write(four);

            at += (tables[tag].Length + 3) & ~3;
        }

        foreach (string tag in order)
        {
            font.Write(tables[tag]);
            font.Write(new byte[((tables[tag].Length + 3) & ~3) - tables[tag].Length]);
        }

        return font.ToArray();
    }

    /// <summary>The tables of a font file as they sit in it.</summary>
    private static Dictionary<string, byte[]> TablesOf(byte[] font)
    {
        Dictionary<string, byte[]> tables = [];
        int count = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(4));

        for (int each = 0; each < count; each++)
        {
            Span<byte> entry = font.AsSpan(12 + (16 * each));
            int offset = (int)BinaryPrimitives.ReadUInt32BigEndian(entry[8..]);
            int length = (int)BinaryPrimitives.ReadUInt32BigEndian(entry[12..]);

            tables[System.Text.Encoding.ASCII.GetString(entry[..4])] = font[offset..(offset + length)];
        }

        return tables;
    }

    /// <summary>Everything a WOFF file holds, read the way whatever loads it reads it.</summary>
    private static Dictionary<string, byte[]> Unwrapped(byte[] woff, out uint flavour, out uint length, out uint unwrapped)
    {
        Assert.Equal(0x774F4646u, BinaryPrimitives.ReadUInt32BigEndian(woff));

        flavour = BinaryPrimitives.ReadUInt32BigEndian(woff.AsSpan(4));
        length = BinaryPrimitives.ReadUInt32BigEndian(woff.AsSpan(8));
        unwrapped = BinaryPrimitives.ReadUInt32BigEndian(woff.AsSpan(16));

        int count = BinaryPrimitives.ReadUInt16BigEndian(woff.AsSpan(12));
        Dictionary<string, byte[]> tables = [];

        for (int each = 0; each < count; each++)
        {
            Span<byte> entry = woff.AsSpan(44 + (20 * each));
            int offset = (int)BinaryPrimitives.ReadUInt32BigEndian(entry[4..]);
            int stored = (int)BinaryPrimitives.ReadUInt32BigEndian(entry[8..]);
            int original = (int)BinaryPrimitives.ReadUInt32BigEndian(entry[12..]);
            byte[] bytes = woff[offset..(offset + stored)];

            if (stored != original)
            {
                using ZLibStream opening = new(new MemoryStream(bytes), CompressionMode.Decompress);
                using MemoryStream plain = new();
                opening.CopyTo(plain);
                bytes = plain.ToArray();
            }

            Assert.Equal(original, bytes.Length);
            tables[System.Text.Encoding.ASCII.GetString(entry[..4])] = bytes;
        }

        return tables;
    }

    private static (int Stored, int Original) LengthsOf(byte[] woff, string tag)
    {
        int count = BinaryPrimitives.ReadUInt16BigEndian(woff.AsSpan(12));

        for (int each = 0; each < count; each++)
        {
            Span<byte> entry = woff.AsSpan(44 + (20 * each));

            if (System.Text.Encoding.ASCII.GetString(entry[..4]) == tag)
            {
                return ((int)BinaryPrimitives.ReadUInt32BigEndian(entry[8..]), (int)BinaryPrimitives.ReadUInt32BigEndian(entry[12..]));
            }
        }

        throw new InvalidOperationException("No table called " + tag);
    }

    // --------------------------------------------------------------- the screen

    [Fact]
    public void A_font_chosen_reaches_the_disc_and_the_window_hears()
    {
        MakeADisc screen = TheScreen(new FontsThatSay(null));
        List<string> told = [];
        PropertyChangedEventHandler heard521 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard521;
        screen.Work.PropertyChanged += heard521;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        Assert.Null(screen.Artwork.MenuFontFile);

        screen.Artwork.MenuFontFile = @"D:\fonts\mine.ttf";

        Assert.Equal(@"D:\fonts\mine.ttf", screen.AsAProject().Artwork?.MenuFontPath);
        Assert.Contains(nameof(TheArtwork.MenuFontFile), told, StringComparer.Ordinal);

        screen.Artwork.MenuFontFile = null;

        Assert.Null(screen.AsAProject().Artwork);
    }

    [Fact]
    public void A_file_that_is_no_font_is_turned_away_with_its_reason_and_the_next_good_one_clears_it()
    {
        FontsThatSay fonts = new("It is not a TrueType, OpenType or WOFF font.");
        MakeADisc screen = TheScreen(fonts);
        List<string> told = [];
        PropertyChangedEventHandler heard543 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard543;
        screen.Work.PropertyChanged += heard543;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        Assert.False(screen.Artwork.ThatFontIsUsable(@"D:\notes.txt"));
        Assert.Equal("It is not a TrueType, OpenType or WOFF font.", screen.Artwork.WhyNotThatFont);
        Assert.Contains(nameof(TheArtwork.WhyNotThatFont), told, StringComparer.Ordinal);
        Assert.Equal([@"D:\notes.txt"], fonts.Asked);

        fonts.Why = null;

        Assert.True(screen.Artwork.ThatFontIsUsable(@"D:\fonts\mine.ttf"));
        Assert.Null(screen.Artwork.WhyNotThatFont);
    }

    [Fact]
    public void A_machine_with_nothing_to_read_fonts_with_takes_a_file_at_its_word()
    {
        MakeADisc screen = TheScreen(null);

        Assert.True(screen.Artwork.ThatFontIsUsable(@"D:\anything.ttf"));
        Assert.Null(screen.Artwork.WhyNotThatFont);
    }

    [Fact]
    public void A_font_file_that_has_gone_since_it_was_chosen_is_named_before_a_build_starts()
    {
        MakeADisc screen = TheScreen(new FontsThatSay(null), new ADiskWhereThisIsGone(@"D:\fonts\mine.ttf"));
        ListedFile only = new("setup_a_game.exe", 1000);
        screen.Adding.Add(new GameFolder(@"C:\games\A Game", GameKind.GogInstaller, "A Game", "A Game", only, [only], [], null));
        screen.OutputFolder = @"C:\out";
        screen.Artwork.MenuFontFile = @"D:\fonts\mine.ttf";

        Refusal gone = Assert.IsType<Refusal>(screen.AChosenFileIsGone());

        Assert.Contains("menu font", gone.ToString(), StringComparison.Ordinal);
        Assert.Contains(@"D:\fonts\mine.ttf", gone.ToString(), StringComparison.Ordinal);
    }

    // --------------------------------------------------------- the build step

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task The_font_goes_beside_the_menu_when_one_was_chosen(bool chosen, int written)
    {
        FontsThatSay fonts = new(null);
        RecordingWriter wrote = new();
        PlannedDisc disc = new(1, [], 0);

        await new CopyTheArtworkStep(new PicturesOfOneSize(512, 512), fonts).Run(
            new BuildContext(
                AProject(chosen ? new DiscArtwork(MenuFontPath: @"D:\fonts\mine.ttf") : new DiscArtwork()),
                new DiscLayout([disc], 1_000_000, true),
                disc,
                @"C:\stage",
                wrote),
            CancellationToken.None);

        Assert.Equal(written, fonts.Written.Count);

        if (written == 1)
        {
            Assert.Equal((@"D:\fonts\mine.ttf", @"C:\stage\AUTORUN\menu-font.woff"), fonts.Written[0]);
        }
    }

    [Fact]
    public async Task With_nothing_to_wrap_a_font_with_the_step_writes_none_and_does_not_fall_over()
    {
        RecordingWriter wrote = new();
        PlannedDisc disc = new(1, [], 0);

        await new CopyTheArtworkStep(new PicturesOfOneSize(512, 512)).Run(
            new BuildContext(
                AProject(new DiscArtwork(MenuFontPath: @"D:\fonts\mine.ttf")),
                new DiscLayout([disc], 1_000_000, true),
                disc,
                @"C:\stage",
                wrote),
            CancellationToken.None);

        Assert.DoesNotContain(wrote.Folders, each => each.EndsWith("AUTORUN", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task The_menu_is_told_it_has_a_font_of_its_own_exactly_when_the_disc_carries_one(bool chosen, bool told)
    {
        RecordingWriter wrote = new();
        PlannedDisc disc = new(1, [], 0);

        await new WriteTheMenuStep().Run(
            new BuildContext(
                AProject(chosen ? new DiscArtwork(MenuFontPath: @"D:\fonts\mine.ttf") : null),
                new DiscLayout([disc], 1_000_000, true),
                disc,
                @"C:\stage",
                wrote),
            CancellationToken.None);

        string page = wrote.Texts.Single(text => text.Path.EndsWith("menu.hta", StringComparison.Ordinal)).Text;

        Assert.Equal(told, page.Contains("@font-face", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_menu_is_written_at_the_size_that_gives_the_fonts_own_capitals_the_height_of_Tahomas()
    {
        // Capitals 0.6 of the size against Tahoma's 0.727: the step's 11
        // and 15 become 13 and 18.
        FontsThatSay fonts = new(null) { Capitals = 0.6 };
        RecordingWriter wrote = new();
        PlannedDisc disc = new(1, [], 0);

        await new WriteTheMenuStep(fonts: fonts).Run(
            new BuildContext(
                AProject(new DiscArtwork(MenuFontPath: @"D:\fonts\mine.ttf")),
                new DiscLayout([disc], 1_000_000, true),
                disc,
                @"C:\stage",
                wrote),
            CancellationToken.None);

        string page = wrote.Texts.Single(text => text.Path.EndsWith("menu.hta", StringComparison.Ordinal)).Text;

        Assert.Equal([@"D:\fonts\mine.ttf"], fonts.AskedForCapitals);
        Assert.Contains("padding-left: 14px; font-size: 13px; font-weight: bold;", page, StringComparison.Ordinal);
        Assert.Contains("font-size: 18px; font-weight: bold; letter-spacing: 1.5px;", page, StringComparison.Ordinal);
        Assert.Contains("buttonSize: 13", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, 0.6)]
    public async Task A_font_that_does_not_say_or_no_font_of_its_own_leaves_the_sizes_as_they_were(bool chosen, double? capitals)
    {
        FontsThatSay fonts = new(null) { Capitals = capitals };
        RecordingWriter wrote = new();
        PlannedDisc disc = new(1, [], 0);

        await new WriteTheMenuStep(fonts: fonts).Run(
            new BuildContext(
                AProject(chosen ? new DiscArtwork(MenuFontPath: @"D:\fonts\mine.ttf") : null),
                new DiscLayout([disc], 1_000_000, true),
                disc,
                @"C:\stage",
                wrote),
            CancellationToken.None);

        string page = wrote.Texts.Single(text => text.Path.EndsWith("menu.hta", StringComparison.Ordinal)).Text;

        Assert.Equal(chosen ? 1 : 0, fonts.AskedForCapitals.Count);
        Assert.Contains("padding-left: 14px; font-size: 11px; font-weight: bold;", page, StringComparison.Ordinal);
        Assert.Contains("buttonSize: 11", page, StringComparison.Ordinal);
    }

    [Fact]
    public void A_figure_for_a_font_the_menu_does_not_carry_is_never_used()
    {
        string page = MenuWriter.MenuPage(AMenu() with { OwnFontsCapHeight = 0.5 });

        Assert.Contains("padding-left: 14px; font-size: 11px; font-weight: bold;", page, StringComparison.Ordinal);
    }

    [Fact]
    public void A_disc_and_a_preview_both_hand_the_menu_what_reads_fonts()
    {
        string builder = File.ReadAllText(Repository.File("src", "DiscWright.Staging", "DiscBuilder.cs"));
        string preview = File.ReadAllText(Repository.File("src", "DiscWright.Staging", "APreviewOfTheMenu.cs"));

        // And what reads pictures beside it, since 2.0.7: see AMovingBackground.
        // A disc's is handed what reads the front of an installer too: see
        // TellingAnInstallersKind.
        Assert.Contains("new WriteTheMenuStep(fonts: fonts, pictures: images, theFrontOfAFile: TheFrontOfAFile, aPieceOfAFile: APieceOfAFile)", builder, StringComparison.Ordinal);
        Assert.Contains(
            "new WriteTheMenuStep(forADisc: false, playsMusic: theFirst, fonts: fonts, pictures: pictures, toArrange: toArrange)",
            preview,
            StringComparison.Ordinal);
    }

    // ------------------------------------------------------ the font's capitals

    [Fact]
    public void A_fonts_capitals_are_read_from_its_own_tables_plain_or_wrapped()
    {
        byte[] font = AFontOf(0x00010000, TablesSaying(capitals: 1000, square: 2000));

        Assert.Equal(0.5, AFontForTheMenu.CapHeightOf(font));
        Assert.Equal(0.5, AFontForTheMenu.CapHeightOf(AFontForTheMenu.AsWoff(font)!));
        Assert.Equal(0.5, AFontForTheMenu.CapHeightOf(AFontOf(0x4F54544F, TablesSaying(capitals: 1000, square: 2000))));
    }

    [Fact]
    public void A_wrapped_font_whose_squeezed_table_is_plain_is_read_as_it_is()
    {
        Dictionary<string, byte[]> tables = TablesSaying(capitals: 1500, square: 2048);
        byte[] noise = new byte[96];
        new Random(9).NextBytes(noise);

        // Noise will not squeeze, so an OS/2 table of it sits in the WOFF
        // plain, with its version and its capitals where they belong.
        BinaryPrimitives.WriteUInt16BigEndian(noise, 3);
        BinaryPrimitives.WriteInt16BigEndian(noise.AsSpan(88), 1500);
        tables["OS/2"] = noise;

        byte[] woff = AFontForTheMenu.AsWoff(AFontOf(0x00010000, tables))!;
        (int stored, int original) metrics = LengthsOf(woff, "OS/2");

        Assert.Equal(metrics.original, metrics.stored);
        Assert.Equal(1500 / 2048.0, AFontForTheMenu.CapHeightOf(woff));
    }

    [Theory]
    [InlineData(1, 1000, 2000)]
    [InlineData(4, 0, 2000)]
    [InlineData(4, -5, 2000)]
    [InlineData(4, 1000, 0)]
    [InlineData(4, 500, 2000)]
    [InlineData(4, 2100, 2000)]
    public void A_font_that_does_not_say_or_says_what_no_font_is_gives_nothing(int version, int capitals, int square) =>
        Assert.Null(AFontForTheMenu.CapHeightOf(AFontOf(0x00010000, TablesSaying(capitals, square, version))));

    [Fact]
    public void A_font_without_the_tables_or_with_them_cut_short_gives_nothing()
    {
        Dictionary<string, byte[]> noMetrics = TablesSaying(1000, 2000);
        noMetrics.Remove("OS/2");

        Dictionary<string, byte[]> shortMetrics = TablesSaying(1000, 2000);
        shortMetrics["OS/2"] = shortMetrics["OS/2"][..88];

        Dictionary<string, byte[]> shortHead = TablesSaying(1000, 2000);
        shortHead["head"] = shortHead["head"][..18];

        Assert.Null(AFontForTheMenu.CapHeightOf(AFontOf(0x00010000, noMetrics)));
        Assert.Null(AFontForTheMenu.CapHeightOf(AFontOf(0x00010000, shortMetrics)));
        Assert.Null(AFontForTheMenu.CapHeightOf(AFontOf(0x00010000, shortHead)));
        Assert.Null(AFontForTheMenu.CapHeightOf(System.Text.Encoding.ASCII.GetBytes("not a font at all")));
    }

    [Fact]
    public void A_wrapped_font_whose_squeezed_table_is_damaged_gives_nothing_and_does_not_throw()
    {
        byte[] woff = AFontForTheMenu.AsWoff(AFontOf(0x00010000, TablesSaying(1000, 2000)))!;
        int count = BinaryPrimitives.ReadUInt16BigEndian(woff.AsSpan(12));

        for (int each = 0; each < count; each++)
        {
            Span<byte> entry = woff.AsSpan(44 + (20 * each));

            if (BinaryPrimitives.ReadUInt32BigEndian(entry) == 0x4F532F32)
            {
                int offset = (int)BinaryPrimitives.ReadUInt32BigEndian(entry[4..]);
                int stored = (int)BinaryPrimitives.ReadUInt32BigEndian(entry[8..]);

                Assert.True(stored < BinaryPrimitives.ReadUInt32BigEndian(entry[12..]), "The table was meant to be squeezed.");
                woff.AsSpan(offset, stored).Fill(0xFF);
            }
        }

        Assert.Null(AFontForTheMenu.CapHeightOf(woff));
    }

    [Theory]
    [InlineData(0x0002, true)]
    [InlineData(0x0302, true)]
    [InlineData(0x0000, false)]
    [InlineData(0x0004, false)]
    [InlineData(0x0008, false)]
    [InlineData(0x000A, false)]
    [InlineData(0x0300, false)]
    public void A_font_whose_maker_says_never_to_embed_it_is_said_so_of_and_no_other(int allows, bool saysNo)
    {
        // The low four bits are the maker's one choice: 2 alone is
        // "restricted". The bits above say other things, about subsetting
        // and bitmaps, and do not change it.
        Dictionary<string, byte[]> tables = TablesSaying(1000, 2000);
        BinaryPrimitives.WriteUInt16BigEndian(tables["OS/2"].AsSpan(8), (ushort)allows);
        byte[] font = AFontOf(0x00010000, tables);

        string? plain = AFontForTheMenu.WhatItsMakerSays(font);
        string? wrapped = AFontForTheMenu.WhatItsMakerSays(AFontForTheMenu.AsWoff(font)!);

        Assert.Equal(saysNo ? AFontForTheMenu.ItsMakerSaysNotToEmbedIt : null, plain);
        Assert.Equal(plain, wrapped);
    }

    [Fact]
    public void A_font_that_does_not_say_or_is_not_whole_says_nothing_of_its_maker()
    {
        Dictionary<string, byte[]> noMetrics = TablesSaying(1000, 2000);
        noMetrics.Remove("OS/2");

        Dictionary<string, byte[]> shortMetrics = TablesSaying(1000, 2000);
        shortMetrics["OS/2"] = [0, 4, 0, 0, 0, 0, 0, 0, 0];

        Assert.Null(AFontForTheMenu.WhatItsMakerSays(AFontOf(0x00010000, noMetrics)));
        Assert.Null(AFontForTheMenu.WhatItsMakerSays(AFontOf(0x00010000, shortMetrics)));
        Assert.Null(AFontForTheMenu.WhatItsMakerSays(System.Text.Encoding.ASCII.GetBytes("not a font at all")));
    }

    [Fact]
    public void A_real_font_off_this_machine_says_nothing_against_it_and_the_real_reader_agrees()
    {
        // Arial is marked editable, which allows it; measured on 28 November
        // 2026, none of the 138 single fonts in Windows' own folder here is
        // marked restricted.
        string arial = APath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");

        Assert.Null(AFontForTheMenu.WhatItsMakerSays(File.ReadAllBytes(arial)));
        Assert.Null(new WindowsFonts().WhatItsMakerSays(arial));
        Assert.Null(new WindowsFonts().WhatItsMakerSays(APath.Combine(_folder, "gone.ttf")));
    }

    [Fact]
    public void A_real_font_off_this_machine_says_its_capitals_plain_and_wrapped_and_the_real_reader_agrees()
    {
        string georgia = APath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "georgia.ttf");
        byte[] font = File.ReadAllBytes(georgia);

        Assert.Equal(1419 / 2048.0, AFontForTheMenu.CapHeightOf(font));
        Assert.Equal(1419 / 2048.0, AFontForTheMenu.CapHeightOf(AFontForTheMenu.AsWoff(font)!));
        Assert.Equal(1419 / 2048.0, new WindowsFonts().CapHeight(georgia));
        Assert.Null(new WindowsFonts().CapHeight(APath.Combine(_folder, "gone.ttf")));
    }

    // ------------------------------------------------------ an installed font

    [Fact]
    public void An_installed_font_chosen_is_the_menus_font_file_and_is_looked_at_first()
    {
        FontsThatSay fonts = new(null);
        AnInstalledFont trajan = new("Trajan Pro Bold", @"C:\Users\someone\AppData\Local\Microsoft\Windows\Fonts\TrajanPro-Bold.otf", true);
        AnInstalledFont georgia = new("Georgia", @"C:\Windows\Fonts\georgia.ttf", false);
        TheseFontsAreInstalled installed = new(trajan, georgia);
        MakeADisc screen = TheScreen(fonts, installed: installed);
        List<string> told = [];
        PropertyChangedEventHandler heard880 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard880;
        screen.Work.PropertyChanged += heard880;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        Assert.Equal([trajan, georgia], screen.Artwork.TheInstalledFonts);
        Assert.Null(screen.Artwork.TheInstalledFont);

        screen.Artwork.TheInstalledFont = trajan;

        Assert.Equal(trajan.Path, screen.Artwork.MenuFontFile);
        Assert.Equal(trajan.Path, screen.AsAProject().Artwork?.MenuFontPath);
        Assert.Equal(trajan, screen.Artwork.TheInstalledFont);
        Assert.Equal([trajan.Path], fonts.Asked);
        Assert.Contains(nameof(TheArtwork.TheInstalledFont), told, StringComparer.Ordinal);
        Assert.Contains(nameof(TheArtwork.MenuFontFile), told, StringComparer.Ordinal);
        Assert.Contains(nameof(TheMenusLook.TheSampleFont), told, StringComparer.Ordinal);

        // Read off the machine once, however often the list is shown.
        _ = screen.Artwork.TheInstalledFonts;
        _ = screen.Artwork.TheInstalledFont;

        Assert.Equal(1, installed.Asked);

        // A list emptying its choice for a moment is not somebody choosing.
        screen.Artwork.TheInstalledFont = null;

        Assert.Equal(trajan.Path, screen.Artwork.MenuFontFile);

        // Cleared the way any font of one's own is, the list shows none.
        screen.Artwork.MenuFontFile = null;

        Assert.Null(screen.Artwork.TheInstalledFont);
    }

    [Fact]
    public void A_file_picked_that_is_one_of_the_installed_fonts_shows_in_the_list_and_one_that_is_not_shows_none()
    {
        AnInstalledFont georgia = new("Georgia", @"C:\Windows\Fonts\georgia.ttf", false);
        MakeADisc screen = TheScreen(new FontsThatSay(null), installed: new TheseFontsAreInstalled(georgia));

        screen.Artwork.MenuFontFile = @"c:\windows\fonts\GEORGIA.TTF";

        Assert.Equal(georgia, screen.Artwork.TheInstalledFont);

        screen.Artwork.MenuFontFile = @"D:\fonts\mine.ttf";

        Assert.Null(screen.Artwork.TheInstalledFont);
    }

    [Fact]
    public void An_installed_font_that_cannot_be_the_menus_says_why_and_changes_nothing()
    {
        FontsThatSay fonts = new("The font file is damaged: its list of tables runs past its end.");
        AnInstalledFont broken = new("Broken", @"C:\Windows\Fonts\broken.ttf", false);
        MakeADisc screen = TheScreen(fonts, installed: new TheseFontsAreInstalled(broken));
        screen.Artwork.MenuFontFile = @"D:\fonts\mine.ttf";
        List<string> told = [];
        PropertyChangedEventHandler heard937 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard937;
        screen.Work.PropertyChanged += heard937;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        screen.Artwork.TheInstalledFont = broken;

        Assert.Equal(@"D:\fonts\mine.ttf", screen.Artwork.MenuFontFile);
        Assert.Equal("The font file is damaged: its list of tables runs past its end.", screen.Artwork.WhyNotThatFont);

        // Told, so the list goes back to showing what is chosen.
        Assert.Contains(nameof(TheArtwork.TheInstalledFont), told, StringComparer.Ordinal);
        Assert.Null(screen.Artwork.TheInstalledFont);
    }

    [Fact]
    public void A_machine_that_lists_no_fonts_offers_none_and_the_file_of_ones_own_still_works()
    {
        MakeADisc screen = TheScreen(new FontsThatSay(null));

        Assert.Empty(screen.Artwork.TheInstalledFonts);

        screen.Artwork.MenuFontFile = @"D:\fonts\mine.ttf";

        Assert.Null(screen.Artwork.TheInstalledFont);
        Assert.Equal(@"D:\fonts\mine.ttf", screen.AsAProject().Artwork?.MenuFontPath);
    }

    [Fact]
    public void What_a_fonts_maker_says_is_shown_for_the_font_chosen_and_goes_with_it()
    {
        FontsThatSay fonts = new(null) { MakerSays = AFontForTheMenu.ItsMakerSaysNotToEmbedIt };
        MakeADisc screen = TheScreen(fonts);
        List<string> told = [];
        PropertyChangedEventHandler heard970 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard970;
        screen.Work.PropertyChanged += heard970;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        Assert.Null(screen.Artwork.WhatThatFontsMakerSays);

        screen.Artwork.MenuFontFile = @"D:\fonts\restricted.ttf";

        Assert.Equal(AFontForTheMenu.ItsMakerSaysNotToEmbedIt, screen.Artwork.WhatThatFontsMakerSays);
        Assert.Contains(nameof(TheArtwork.WhatThatFontsMakerSays), told, StringComparer.Ordinal);

        screen.Artwork.MenuFontFile = null;

        Assert.Null(screen.Artwork.WhatThatFontsMakerSays);
    }

    // ------------------------------------------------------- a variable font

    [Fact]
    public void A_font_that_holds_every_weight_in_one_file_is_said_so_of_and_no_other()
    {
        // Bahnschrift drew its capital T with a hairline in a real menu on
        // 16 December 2026, and the window had said nothing.
        Dictionary<string, byte[]> plain = TablesSaying(1000, 2000);
        Dictionary<string, byte[]> variable = TablesSaying(1000, 2000);
        variable["fvar"] = new byte[16];

        Assert.Null(AFontForTheMenu.HowTheMenuDrawsIt(AFontOf(0x00010000, plain)));
        Assert.Equal(
            AFontForTheMenu.TheMenuDrawsAVariableFontInOneWeight,
            AFontForTheMenu.HowTheMenuDrawsIt(AFontOf(0x00010000, variable)));
        Assert.Equal(
            AFontForTheMenu.TheMenuDrawsAVariableFontInOneWeight,
            AFontForTheMenu.HowTheMenuDrawsIt(AFontForTheMenu.AsWoff(AFontOf(0x00010000, variable))!));
        Assert.Null(AFontForTheMenu.HowTheMenuDrawsIt(System.Text.Encoding.ASCII.GetBytes("not a font at all")));
    }

    [Fact]
    public void The_real_reader_says_it_of_Bahnschrift_and_not_of_Arial()
    {
        string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        string bahnschrift = APath.Combine(fonts, "bahnschrift.ttf");

        Assert.Null(new WindowsFonts().HowTheMenuDrawsIt(APath.Combine(fonts, "arial.ttf")));
        Assert.Null(new WindowsFonts().HowTheMenuDrawsIt(APath.Combine(_folder, "gone.ttf")));

        // Not every Windows carries it: a server may not.
        if (File.Exists(bahnschrift))
        {
            Assert.Equal(AFontForTheMenu.TheMenuDrawsAVariableFontInOneWeight, new WindowsFonts().HowTheMenuDrawsIt(bahnschrift));
        }
    }

    [Fact]
    public void The_window_says_how_the_menu_draws_the_chosen_font_and_stops_when_it_is_taken_away()
    {
        FontsThatSay fonts = new(null) { DrawnHow = AFontForTheMenu.TheMenuDrawsAVariableFontInOneWeight };
        MakeADisc screen = TheScreen(fonts);
        List<string> told = [];
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        Assert.Null(screen.Artwork.HowTheMenuDrawsThatFont);

        screen.Artwork.MenuFontFile = @"C:\Windows\Fonts\bahnschrift.ttf";

        Assert.Equal(AFontForTheMenu.TheMenuDrawsAVariableFontInOneWeight, screen.Artwork.HowTheMenuDrawsThatFont);
        Assert.Contains(nameof(TheArtwork.HowTheMenuDrawsThatFont), told, StringComparer.Ordinal);

        screen.Artwork.MenuFontFile = null;

        Assert.Null(screen.Artwork.HowTheMenuDrawsThatFont);
    }

    // -------------------------------------------------------------- the dialog

    [Fact]
    public void The_sample_is_drawn_at_the_size_the_menu_will_write_a_font_of_ones_own_and_reads_the_file_once()
    {
        FontsThatSay fonts = new(null) { Capitals = 0.6 };
        MakeADisc screen = TheScreen(fonts);
        List<string> told = [];
        PropertyChangedEventHandler heard994 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard994;
        screen.Work.PropertyChanged += heard994;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        Assert.Equal(7.5, screen.Look.TheSampleButtonSize, 3);
        Assert.Empty(fonts.AskedForCapitals);

        screen.Artwork.MenuFontFile = @"D:\fonts\mine.ttf";

        Assert.Equal(7.5 * 13 / 11, screen.Look.TheSampleButtonSize, 3);
        Assert.Equal(9.0 * 18 / 15, screen.Look.TheSampleHeadingSize, 3);
        Assert.Contains(nameof(TheMenusLook.TheSampleButtonSize), told, StringComparer.Ordinal);
        Assert.Contains(nameof(TheMenusLook.TheSampleHeadingSize), told, StringComparer.Ordinal);
        Assert.Equal([@"D:\fonts\mine.ttf"], fonts.AskedForCapitals);

        // Another file is read in its turn.
        fonts.Capitals = null;
        screen.Artwork.MenuFontFile = @"D:\fonts\other.ttf";

        Assert.Equal(7.5, screen.Look.TheSampleButtonSize, 3);
        Assert.Equal([@"D:\fonts\mine.ttf", @"D:\fonts\other.ttf"], fonts.AskedForCapitals);
    }

    [Fact]
    public void The_dialog_has_a_row_for_the_file_beside_the_list_and_says_what_putting_it_on_a_disc_means()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement dialog = System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;

        string? Id(System.Xml.Linq.XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

        Assert.Equal("ChooseTheMenuFont", (string?)Assert.Single(dialog.Descendants(xaml + "Button"), each => Id(each) == "ChooseTheMenuFont").Attribute("Click"));
        Assert.Equal("ClearTheMenuFont", (string?)Assert.Single(dialog.Descendants(xaml + "Button"), each => Id(each) == "ClearTheMenuFont").Attribute("Click"));
        Assert.Equal(
            "{Binding Artwork.MenuFontFile, TargetNullValue=Nothing chosen}",
            (string?)Assert.Single(dialog.Descendants(xaml + "TextBlock"), each => Id(each) == "TheMenuFontFile").Attribute("Text"));
        Assert.Equal(
            "{Binding Artwork.WhyNotThatFont}",
            (string?)Assert.Single(dialog.Descendants(xaml + "TextBlock"), each => Id(each) == "WhyNotThatFont").Attribute("Text"));

        // The list of faces is still there, and above it.
        List<string?> order = [.. dialog.Descendants().Select(Id).Where(each => each is "MenuFont" or "ChooseTheMenuFont")];

        Assert.Equal(["MenuFont", "ChooseTheMenuFont"], order);

        string says = string.Join(" ", dialog.Descendants(xaml + "TextBlock").Select(each => (string?)each.Attribute("Text")));

        Assert.Contains("check that its licence lets you put it there", says, StringComparison.Ordinal);
        Assert.Contains("A PC too old to load it wears the font chosen above", says, StringComparison.Ordinal);
    }

    [Fact]
    public void The_dialog_looks_at_a_font_before_it_keeps_it()
    {
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml.cs"));
        string choosing = code[code.IndexOf("private void ChooseTheMenuFont(", StringComparison.Ordinal)..];
        choosing = choosing[..choosing.IndexOf("private void ClearTheMenuFont(", StringComparison.Ordinal)];

        Assert.Contains("AFontForTheMenu.ForThePicker", choosing, StringComparison.Ordinal);
        Assert.True(
            choosing.IndexOf("if (_screen.Artwork.ThatFontIsUsable(path))", StringComparison.Ordinal)
                < choosing.IndexOf("_screen.Artwork.MenuFontFile = path;", StringComparison.Ordinal));
        Assert.Contains("*.ttf;*.otf;*.woff", AFontForTheMenu.ForThePicker, StringComparison.Ordinal);
    }

    // xniwo, discwright#98, 8 December 2026: "When changing disc count
    // (coincidence, possibly unrelated) I received a font related error".
    // Said once, it was never taken down: seen in the real window to outlive
    // Clear and the window being closed and opened again.
    [Fact]
    public void What_was_said_about_a_font_turned_away_goes_when_the_font_is_cleared()
    {
        (MakeADisc screen, _, AnInstalledFont good, AnInstalledFont broken) = AScreenThatTurnedAFontAway();
        List<string> told = [];
        PropertyChangedEventHandler heard1069 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard1069;
        screen.Work.PropertyChanged += heard1069;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        screen.Artwork.MenuFontFile = null;

        Assert.Null(screen.Artwork.WhyNotThatFont);
        Assert.Contains(nameof(TheArtwork.WhyNotThatFont), told, StringComparer.Ordinal);
        Assert.NotNull(good);
        Assert.NotNull(broken);
    }

    [Fact]
    public void What_was_said_about_a_font_turned_away_goes_when_a_file_is_chosen()
    {
        (MakeADisc screen, _, _, _) = AScreenThatTurnedAFontAway();

        screen.Artwork.MenuFontFile = @"D:\fonts\another.ttf";

        Assert.Null(screen.Artwork.WhyNotThatFont);
    }

    [Fact]
    public void What_was_said_about_a_font_turned_away_goes_when_the_dialog_asks_and_is_told_once()
    {
        (MakeADisc screen, _, _, _) = AScreenThatTurnedAFontAway();
        List<string> told = [];
        PropertyChangedEventHandler heard1096 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard1096;
        screen.Work.PropertyChanged += heard1096;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        screen.Artwork.NothingIsSaidAboutAFont();
        screen.Artwork.NothingIsSaidAboutAFont();

        Assert.Null(screen.Artwork.WhyNotThatFont);
        Assert.Equal([nameof(TheArtwork.WhyNotThatFont)], told);
    }

    // The list is put back to the font the menu wears after one is turned
    // away, and being shown that font again is not somebody choosing it.
    [Fact]
    public void The_font_the_menu_wears_shown_again_is_not_a_choice_and_what_was_said_stays_said()
    {
        (MakeADisc screen, FontsThatSay fonts, AnInstalledFont good, _) = AScreenThatTurnedAFontAway();
        int asked = fonts.Asked.Count;
        List<string> told = [];
        PropertyChangedEventHandler heard1115 = (_, moved) => told.Add(moved.PropertyName!);
        screen.PropertyChanged += heard1115;
        screen.Work.PropertyChanged += heard1115;
        screen.Artwork.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);
        screen.Look.PropertyChanged += (_, moved) => told.Add(moved.PropertyName!);

        screen.Artwork.TheInstalledFont = good;

        Assert.Equal("The font file is damaged: its list of tables runs past its end.", screen.Artwork.WhyNotThatFont);
        Assert.Equal(asked, fonts.Asked.Count);
        Assert.Empty(told);
        Assert.Equal(good, screen.Artwork.TheInstalledFont);
    }

    [Fact]
    public void The_dialog_takes_down_what_was_said_about_a_font_as_it_opens()
    {
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml.cs"));
        string opening = code[code.IndexOf("public WhatElseGoesOnIt(MakeADisc screen)", StringComparison.Ordinal)..];
        opening = opening[..opening.IndexOf("private void ChooseTheDiscIcon(", StringComparison.Ordinal)];

        Assert.Contains("screen.Artwork.NothingIsSaidAboutAFont();", opening, StringComparison.Ordinal);
    }

    // The window's half, held to its words here and proved in the real
    // window on the test machine: the list goes back to the font the menu
    // wears, the keys are TypedIntoAList's, and the wheel over a closed
    // list scrolls the window.
    [Fact]
    public void The_dialog_puts_the_list_back_gives_the_keys_to_the_rule_and_the_wheel_to_the_window()
    {
        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml.cs"));

        string back = code[code.IndexOf("private void ShowTheFontTheMenuWears(", StringComparison.Ordinal)..];
        back = back[..back.IndexOf("private void TheWheelScrollsTheWindow(", StringComparison.Ordinal)];
        Assert.Contains("Dispatcher.BeginInvoke(", back, StringComparison.Ordinal);
        Assert.Contains("int worn = TheRowOfTheFontWorn();", back, StringComparison.Ordinal);
        Assert.Contains("if (list.SelectedIndex != worn)", back, StringComparison.Ordinal);
        Assert.Contains("list.SelectedIndex = worn;", back, StringComparison.Ordinal);
        Assert.Contains("if (Equals(fonts[row], worn))", back, StringComparison.Ordinal);
        Assert.Contains("return -1;", back, StringComparison.Ordinal);

        string typing = code[code.IndexOf("private void TypeInTheInstalledFonts(", StringComparison.Ordinal)..];
        typing = typing[..typing.IndexOf("private void StepThroughTheInstalledFonts(", StringComparison.Ordinal)];
        Assert.Contains("_typedIntoTheFonts.Typed(", typing, StringComparison.Ordinal);
        Assert.Contains("now - _lastTypedIntoTheFonts > TypedIntoAList.APause", typing, StringComparison.Ordinal);
        Assert.Contains("e.Handled = true;", typing, StringComparison.Ordinal);

        string stepping = code[code.IndexOf("private void StepThroughTheInstalledFonts(", StringComparison.Ordinal)..];
        stepping = stepping[..stepping.IndexOf("private bool TheMenuTakes(", StringComparison.Ordinal)];
        Assert.Contains("list.IsDropDownOpen || Keyboard.Modifiers != ModifierKeys.None || e.Key is not (Key.Down or Key.Up)", stepping, StringComparison.Ordinal);
        Assert.Contains("e.Key == Key.Down ? 1 : -1", stepping, StringComparison.Ordinal);

        string taking = code[code.IndexOf("private bool TheMenuTakes(", StringComparison.Ordinal)..];
        taking = taking[..taking.IndexOf("private void ShowTheFontTheMenuWears(", StringComparison.Ordinal)];
        Assert.Contains("list.SelectedIndex = row;", taking, StringComparison.Ordinal);
        Assert.Contains("return Equals(_screen.Artwork.TheInstalledFont, _screen.Artwork.TheInstalledFontsFound[row]);", taking, StringComparison.Ordinal);

        string wheel = code[code.IndexOf("private void TheWheelScrollsTheWindow(", StringComparison.Ordinal)..];
        Assert.Contains("if (!list.IsDropDownOpen)", wheel, StringComparison.Ordinal);
        Assert.Contains("WhatScrolls.RaiseEvent(", wheel, StringComparison.Ordinal);

        System.Xml.Linq.XElement dialog = System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml")).Root!;
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XNamespace x = "http://schemas.microsoft.com/winfx/2006/xaml";

        Assert.Equal("TheWheelScrollsTheWindow", (string?)dialog.Attribute("PreviewMouseWheel"));
        Assert.Equal("WhatScrolls", (string?)Assert.Single(dialog.Descendants(xaml + "ScrollViewer")).Attribute(x + "Name"));
    }

    /// <summary>
    /// A screen wearing an installed font, on which a second one has just
    /// been turned away as damaged.
    /// </summary>
    // ---------------------------------------------- which font the menu wears
    //
    // xniwo, discwright#98, 8 December 2026: "it might not always be clear
    // to a user what one has been chosen", with three places to choose one.
    // The words are held in TheFontsTogether; here, that the screen says
    // them of what is really chosen and says them again when that changes.

    [Fact]
    public void With_nothing_chosen_the_screen_says_the_menu_wears_the_face_it_comes_in()
    {
        MakeADisc screen = TheScreen(new FontsThatSay(null));

        Assert.Equal("The menu wears Tahoma.", screen.WhichFontTheMenuWears);
    }

    public static TheoryData<int> EveryFaceOfTheList() => [.. Enumerable.Range(0, MenuFonts.All.Count)];

    [Theory]
    [MemberData(nameof(EveryFaceOfTheList))]
    public void A_face_chosen_from_the_list_is_the_one_the_screen_says_and_the_window_hears(int which)
    {
        MakeADisc screen = TheScreen(new FontsThatSay(null));
        AMenuFont face = MenuFonts.All[which];

        // From another, so that it is a change.
        screen.Look.TheMenusFont = MenuFonts.All[(which + 1) % MenuFonts.All.Count];
        List<string?> told = [];
        PropertyChangedEventHandler heard1215 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard1215;
        screen.Work.PropertyChanged += heard1215;
        screen.Artwork.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);
        screen.Look.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.Look.TheMenusFont = face;

        Assert.Equal($"The menu wears {face.InWords}.", screen.WhichFontTheMenuWears);
        Assert.Contains(nameof(MakeADisc.WhichFontTheMenuWears), told);
    }

    [Theory]
    [MemberData(nameof(EveryFaceOfTheList))]
    public void An_installed_font_is_what_the_menu_wears_over_any_face_which_an_old_PC_wears(int which)
    {
        AnInstalledFont georgia = new("Georgia", @"C:\Windows\Fonts\georgia.ttf", false);
        MakeADisc screen = TheScreen(new FontsThatSay(null), installed: new TheseFontsAreInstalled(georgia));
        AMenuFont face = MenuFonts.All[which];
        screen.Look.TheMenusFont = face;
        List<string?> told = [];
        PropertyChangedEventHandler heard1234 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard1234;
        screen.Work.PropertyChanged += heard1234;
        screen.Artwork.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);
        screen.Look.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.Artwork.TheInstalledFont = georgia;

        Assert.Equal(
            $"The menu wears Georgia, the font of your own. A PC too old to load it wears {face.InWords}.",
            screen.WhichFontTheMenuWears);
        Assert.Contains(nameof(MakeADisc.WhichFontTheMenuWears), told);
    }

    [Theory]
    [MemberData(nameof(EveryFaceOfTheList))]
    public void A_face_chosen_under_a_font_of_ones_own_changes_only_what_an_old_PC_wears(int which)
    {
        AnInstalledFont georgia = new("Georgia", @"C:\Windows\Fonts\georgia.ttf", false);
        MakeADisc screen = TheScreen(new FontsThatSay(null), installed: new TheseFontsAreInstalled(georgia));
        screen.Artwork.TheInstalledFont = georgia;
        screen.Look.TheMenusFont = MenuFonts.All[(which + 1) % MenuFonts.All.Count];
        List<string?> told = [];
        PropertyChangedEventHandler heard1255 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard1255;
        screen.Work.PropertyChanged += heard1255;
        screen.Artwork.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);
        screen.Look.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.Look.TheMenusFont = MenuFonts.All[which];

        Assert.Equal(
            $"The menu wears Georgia, the font of your own. A PC too old to load it wears {MenuFonts.All[which].InWords}.",
            screen.WhichFontTheMenuWears);
        Assert.Contains(nameof(MakeADisc.WhichFontTheMenuWears), told);
    }

    [Fact]
    public void A_file_that_is_no_installed_font_is_said_by_its_own_name()
    {
        AnInstalledFont georgia = new("Georgia", @"C:\Windows\Fonts\georgia.ttf", false);
        MakeADisc screen = TheScreen(new FontsThatSay(null), installed: new TheseFontsAreInstalled(georgia));
        List<string?> told = [];
        PropertyChangedEventHandler heard1273 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard1273;
        screen.Work.PropertyChanged += heard1273;
        screen.Artwork.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);
        screen.Look.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.Artwork.MenuFontFile = @"C:\fonts\Trajan Pro.otf";

        Assert.Equal(
            "The menu wears Trajan Pro.otf, the font of your own. A PC too old to load it wears Tahoma.",
            screen.WhichFontTheMenuWears);
        Assert.Contains(nameof(MakeADisc.WhichFontTheMenuWears), told);
    }

    [Fact]
    public void A_file_that_is_an_installed_font_is_said_by_that_fonts_name_however_its_path_is_written()
    {
        AnInstalledFont georgia = new("Georgia", @"C:\Windows\Fonts\georgia.ttf", false);
        MakeADisc screen = TheScreen(new FontsThatSay(null), installed: new TheseFontsAreInstalled(georgia));

        screen.Artwork.MenuFontFile = @"c:\WINDOWS\fonts\GEORGIA.TTF";

        Assert.Equal(
            "The menu wears Georgia, the font of your own. A PC too old to load it wears Tahoma.",
            screen.WhichFontTheMenuWears);
    }

    [Fact]
    public void Cleared_the_screen_says_the_face_from_the_list_again_and_the_window_hears()
    {
        AnInstalledFont georgia = new("Georgia", @"C:\Windows\Fonts\georgia.ttf", false);
        MakeADisc screen = TheScreen(new FontsThatSay(null), installed: new TheseFontsAreInstalled(georgia));
        screen.Look.TheMenusFont = MenuFonts.For(MenuFont.Verdana);
        screen.Artwork.TheInstalledFont = georgia;
        List<string?> told = [];
        PropertyChangedEventHandler heard1306 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard1306;
        screen.Work.PropertyChanged += heard1306;
        screen.Artwork.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);
        screen.Look.PropertyChanged += (_, changed) => told.Add(changed.PropertyName);

        screen.Artwork.MenuFontFile = null;

        Assert.Equal("The menu wears Verdana.", screen.WhichFontTheMenuWears);
        Assert.Contains(nameof(MakeADisc.WhichFontTheMenuWears), told);
    }

    [Fact]
    public void A_font_that_was_turned_away_is_not_the_font_the_screen_says()
    {
        (MakeADisc screen, _, AnInstalledFont good, AnInstalledFont broken) = AScreenThatTurnedAFontAway();

        Assert.Equal(
            $"The menu wears {good.Name}, the font of your own. A PC too old to load it wears Tahoma.",
            screen.WhichFontTheMenuWears);
        Assert.DoesNotContain(broken.Name, screen.WhichFontTheMenuWears, StringComparison.Ordinal);
    }

    [Fact]
    public void A_font_turned_away_with_none_worn_leaves_the_face_from_the_list()
    {
        FontsThatSay fonts = new("The font file is damaged: its list of tables runs past its end.");
        AnInstalledFont broken = new("Broken", @"C:\Windows\Fonts\broken.ttf", false);
        MakeADisc screen = TheScreen(fonts, installed: new TheseFontsAreInstalled(broken));

        screen.Artwork.TheInstalledFont = broken;

        Assert.Equal("The menu wears Tahoma.", screen.WhichFontTheMenuWears);
    }

    [Fact]
    public void One_installed_font_after_another_is_the_last_one_chosen()
    {
        AnInstalledFont georgia = new("Georgia", @"C:\Windows\Fonts\georgia.ttf", false);
        AnInstalledFont alien = new("Alien League", @"C:\Users\someone\AppData\Local\Microsoft\Windows\Fonts\alien.ttf", true);
        MakeADisc screen = TheScreen(new FontsThatSay(null), installed: new TheseFontsAreInstalled(georgia, alien));

        screen.Artwork.TheInstalledFont = georgia;
        screen.Artwork.TheInstalledFont = alien;

        Assert.StartsWith("The menu wears Alien League, the font of your own.", screen.WhichFontTheMenuWears, StringComparison.Ordinal);

        screen.Artwork.TheInstalledFont = georgia;

        Assert.StartsWith("The menu wears Georgia, the font of your own.", screen.WhichFontTheMenuWears, StringComparison.Ordinal);
    }

    private static (MakeADisc Screen, FontsThatSay Fonts, AnInstalledFont Good, AnInstalledFont Broken) AScreenThatTurnedAFontAway()
    {
        FontsThatSay fonts = new(null);
        AnInstalledFont good = new("Georgia", @"C:\Windows\Fonts\georgia.ttf", false);
        AnInstalledFont broken = new("Broken", @"C:\Windows\Fonts\broken.ttf", false);
        MakeADisc screen = TheScreen(fonts, installed: new TheseFontsAreInstalled(good, broken));

        screen.Artwork.TheInstalledFont = good;
        fonts.Why = "The font file is damaged: its list of tables runs past its end.";
        screen.Artwork.TheInstalledFont = broken;

        Assert.Equal(@"C:\Windows\Fonts\georgia.ttf", screen.Artwork.MenuFontFile);
        Assert.Equal("The font file is damaged: its list of tables runs past its end.", screen.Artwork.WhyNotThatFont);

        return (screen, fonts, good, broken);
    }

    internal static MakeADisc TheScreen(FontsThatSay? fonts, IFileSystem? disk = null, IInstalledFonts? installed = null) =>
        new(new TheMachine(
            new NoEncoding(),
            new ABuilderThatDoesNothing(),
            new ImagesThatDoNothing(),
            new NoDrives(),
            new ABurnerThatDoesNothing(),
            new AnEraserThatDoesNothing(),
            disk ?? new ADiskWithNothingOnIt(),
            new NoHashing(),
            new NothingIsRemembered(),
            new ATrayThatShuts(),
            new NothingIsReleased(),
            new NoPreview(),
            new PicturesOfOneSize(512, 512),
            "2.0.0",
            _ => 1000,
            Patience: new AClockThatMovesItself().Patience,
            Fonts: fonts,
            InstalledFonts: installed));

    internal sealed class FontsThatSay(string? why) : IFonts
    {
        public string? Why { get; set; } = why;

        public List<string> Asked { get; } = [];

        public List<(string Source, string Destination)> Written { get; } = [];

        public string? WhyNot(string path)
        {
            Asked.Add(path);

            return Why;
        }

        public void WriteForTheMenu(string source, string destination) => Written.Add((source, destination));

        /// <summary>What it says of any file's capitals.</summary>
        public double? Capitals { get; set; }

        public List<string> AskedForCapitals { get; } = [];

        public double? CapHeight(string path)
        {
            AskedForCapitals.Add(path);

            return Capitals;
        }

        /// <summary>What it says any file's maker says.</summary>
        public string? MakerSays { get; set; }

        public string? WhatItsMakerSays(string path) => MakerSays;

        /// <summary>What it says of how the menu draws any file.</summary>
        public string? DrawnHow { get; set; }

        public string? HowTheMenuDrawsIt(string path) => DrawnHow;
    }

    /// <summary>A machine with these fonts installed, which counts how often it is asked.</summary>
    internal sealed class TheseFontsAreInstalled(params AnInstalledFont[] fonts) : IInstalledFonts
    {
        public int Asked { get; private set; }

        public IReadOnlyList<AnInstalledFont> List()
        {
            Asked++;

            return fonts;
        }
    }

    /// <summary>Everything is there but the one file.</summary>
    private sealed class ADiskWhereThisIsGone(string gone) : IFileSystem
    {
        public bool FolderExists(string path) => true;

        public bool FileExists(string path) => !string.Equals(path, gone, StringComparison.OrdinalIgnoreCase);

        public FolderListing List(string path) => new(path, []);
    }

    private sealed class PicturesOfOneSize(int wide, int tall, bool readable = true) : IImages
    {
        public int TimesAsked { get; private set; }

        public ImageFacts Read(string path)
        {
            TimesAsked++;

            return new ImageFacts(readable, wide, tall, readable ? null : "It cannot be read.");
        }

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null)
        {
        }
    }

    private sealed class NoEncoding : IAutorunEncoding
    {
        public string AsAutorunWillSeeIt(string text) => text;
    }

    private sealed class ABuilderThatDoesNothing : IBuildDiscs
    {
        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BuiltDiscs>>(new BuiltDiscs([]));
    }

    private sealed class NoDrives : IFindRecorders
    {
        public IReadOnlyList<Recorder> All() => [];
    }

    private sealed class ImagesThatDoNothing : IMakeImages
    {
        public Task<Outcome<MadeImage>> Make(
            string stagedFolder, string imagePath, string label, bool wantsLegacyFileSystems,
            int discNumber, int ofDiscs, IProgress<ImageProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<MadeImage>>(new MadeImage(imagePath, 0, null));
    }

    private sealed class ABurnerThatDoesNothing : IBurnDiscs
    {
        public Task<Outcome<BurnedDisc>> Burn(
            string imagePath, Recorder onto, IProgress<BurnProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BurnedDisc>>(Refusals.ThereIsNoDiscWriter());
    }

    private sealed class AnEraserThatDoesNothing : IEraseDiscs
    {
        public Task<Outcome<string>> BlankIt(
            Recorder disc, IProgress<EraseProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<string>>(Refusals.ThereIsNoDiscWriter());
    }

    private sealed class ATrayThatShuts : IWorkTheTray
    {
        public bool ShutIt(Recorder drive) => true;

        public bool CanShutItsOwnTray(Recorder drive) => true;
    }

    private sealed class ADiskWithNothingOnIt : IFileSystem
    {
        public bool FolderExists(string path) => false;

        public FolderListing List(string path) => new(path, []);
    }

    private sealed class NoHashing : IHasher
    {
        public string Sha256(string path, CancellationToken ct) => string.Empty;
    }

    private sealed class NothingIsRemembered : IKeepTheSetsPlace
    {
        public string? WhatItSays(string folder) => null;

        public void Leave(string folder, string text)
        {
        }
    }

    private sealed class NothingIsReleased : IAskWhatIsReleased
    {
        public Task<WhatWasReleased> TheLatest(CancellationToken ct) =>
            Task.FromResult(new WhatWasReleased(null, null, "no asking in a test"));
    }

    private sealed class NoPreview : IShowTheMenu
    {
        public Outcome<IReadOnlyList<string>> Write(
            DiscProject project, Medium medium, Func<string, long> sizeOf, string into) =>
            Refusals.ThereIsNothingToPutOnADisc();
    }
}
