using System.Buffers.Binary;
using System.Text;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Menu;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// How many steps one of GOG's patches takes, counted in the patch when the
/// disc is made, so the menu can say how far an update is:
/// <see cref="TheStepsAGogPatchTakes"/>.
/// </summary>
/// <remarks>
/// The lists here are made up, in the shape read off seven real patches on
/// 19 December 2026: no patch of GOG's is kept in this repository. Each part
/// is also given a list cut short or not a list at all, and has to say
/// nothing rather than fall over or guess.
/// </remarks>
public sealed class TheStepsAPatchTakes
{
    private const string APatch = "patch_hollow_knight_1.5.12618_(89712)_to_1.5.12620_(89718).exe";
    private const string OnePiece = "18ae0259e631d3b4d65ff55f59b00fdd";
    private const string Another = "fd6d79e79f3f6ee76bdc8763542e8040";

    [Fact]
    public void Every_piece_the_list_names_is_a_step_wherever_its_name_falls()
    {
        // One at an even place, one at an odd one, as two-byte letters fall
        // in a real list.
        byte[] everything =
        [
            .. Encoding.Unicode.GetBytes(@"dll:{tmp}\botva2.dll"),
            .. Encoding.Unicode.GetBytes(@"{tmp}\" + OnePiece), 7,
            .. Encoding.Unicode.GetBytes(@"{tmp}\" + Another), 9,
        ];

        Assert.Equal(2, TheStepsAGogPatchTakes.From(AList("5.6.2", everything)));
    }

    [Fact]
    public void A_piece_named_twice_is_two_steps_because_the_patch_takes_it_out_twice()
    {
        byte[] twice = Encoding.Unicode.GetBytes(@"{tmp}\" + OnePiece + @" {tmp}\" + OnePiece + @" {tmp}\" + Another);

        Assert.Equal(3, TheStepsAGogPatchTakes.From(AList("5.6.2", twice)));
    }

    [Theory]
    // The patch's own files, named in words.
    [InlineData(@"{tmp}\background.png {tmp}\xdelta3.exe {tmp}\OpenSans-Regular.ttf")]
    // A name too short, one with a letter past f, and one in capitals.
    [InlineData(@"{tmp}\18ae0259e631d3b4d65ff55f59b00fd")]
    [InlineData(@"{tmp}\18ae0259e631d3b4d65ff55f59b00fdg")]
    [InlineData(@"{tmp}\18AE0259E631D3B4D65FF55F59B00FDD")]
    // A letter of another alphabet whose first byte is a figure's.
    [InlineData("{tmp}" + "\\" + "18ae0259e631d3b4d65ff55f59b00fd" + "\u0430")]
    // Not taken out of the patch at all.
    [InlineData(@"{app}\18ae0259e631d3b4d65ff55f59b00fdd")]
    [InlineData("")]
    public void Anything_else_in_the_list_is_not_a_step(string says)
    {
        Assert.Equal(0, TheStepsAGogPatchTakes.From(AList("5.6.2", Encoding.Unicode.GetBytes(says))));
    }

    [Fact]
    public void A_list_that_is_not_the_kind_measured_or_is_cut_short_says_nothing()
    {
        byte[] everything = Encoding.Unicode.GetBytes(@"{tmp}\" + OnePiece);
        byte[] sound = AList("5.6.2", everything);

        Assert.Equal(1, TheStepsAGogPatchTakes.From(sound));
        Assert.Equal(0, TheStepsAGogPatchTakes.From(AList("5.5.0", everything)));
        Assert.Equal(0, TheStepsAGogPatchTakes.From(AList("6.2.0", everything)));
        Assert.Equal(0, TheStepsAGogPatchTakes.From(sound.AsSpan(0, sound.Length - 1)));
        Assert.Equal(0, TheStepsAGogPatchTakes.From(sound.AsSpan(0, 70)));
        Assert.Equal(0, TheStepsAGogPatchTakes.From(sound.AsSpan(0, 40)));
        Assert.Equal(0, TheStepsAGogPatchTakes.From(sound.AsSpan(0, 10)));
        Assert.Equal(0, TheStepsAGogPatchTakes.From([]));
    }

    [Fact]
    public void What_the_menu_is_told_gains_the_steps_and_is_as_it_was_where_the_file_does_not_say()
    {
        AQuietInstall quietly = new(4_132_400, 0);
        byte[] list = AList("5.6.2", Encoding.Unicode.GetBytes(@"{tmp}\" + OnePiece + @"{tmp}\" + Another));
        List<string> asked = [];

        Assert.Equal(
            quietly with { Steps = 2 },
            TheStepsAGogPatchTakes.Told(
                quietly,
                AFront(listAt: 200_000),
                (from, howMany) =>
                {
                    asked.Add($"{from} {howMany}");

                    return list;
                }));
        Assert.Equal(["200000 16777216"], asked);

        // No table at its front saying where the list is: nothing is read.
        Assert.Same(quietly, TheStepsAGogPatchTakes.Told(quietly, new byte[300_000], (_, _) => throw new InvalidOperationException()));

        // A list that names no piece.
        Assert.Same(quietly, TheStepsAGogPatchTakes.Told(quietly, AFront(200_000), (_, _) => AList("5.6.2", [])));

        // And a patch that is not run quietly is not asked about at all.
        Assert.Null(TheStepsAGogPatchTakes.Told(null, AFront(200_000), (_, _) => throw new InvalidOperationException()));
    }

    [Fact]
    public async Task The_menu_a_disc_carries_is_told_how_many_steps_a_patch_takes_and_nothing_for_one_that_does_not_say()
    {
        byte[] list = AList("5.6.2", Encoding.Unicode.GetBytes(@"{tmp}\" + OnePiece + @"{tmp}\" + Another + @"{tmp}\" + OnePiece));
        AddOn says = AnAddOn(APatch, 4_132_400) with { Name = "Update 1.5.12620 (89718)" };
        AddOn doesNot = AnAddOn("patch_alan_wake_1.0_(1)_to_1.1_(2).exe", 3_000_000) with { Name = "Update 1.1 (2)" };

        string page = await TheMenuWrittenFor(
            [says, doesNot],
            (path, from, howMany) =>
                from == 200_000
                    ? path.Contains("alan", StringComparison.Ordinal) ? AList("5.6.2", []) : list
                    : AnEndSignedByGog(howMany));

        Assert.Contains(
            "{name: \"Update 1.5.12620 (89718)\", runs: \"Add-ons/" + APatch + "\", quiet: 1, reads: 0, bytes: 4132400, bins: 0, steps: 3}",
            page,
            StringComparison.Ordinal);
        Assert.Contains(
            "{name: \"Update 1.1 (2)\", runs: \"Add-ons/patch_alan_wake_1.0_(1)_to_1.1_(2).exe\", quiet: 1, reads: 0, bytes: 3000000, bins: 0}",
            page,
            StringComparison.Ordinal);
    }

    private static async Task<string> TheMenuWrittenFor(IReadOnlyList<AddOn> addOns, Func<string, long, int, byte[]> aPieceOfAFile)
    {
        RecordingWriter wrote = new();
        PlannedDisc disc = new(1, [], 0);
        ListedFile setup = new("setup_hollow_knight.exe", 1_241_037_720);
        GameFolder game = new(@"C:\games\Hollow Knight", GameKind.FilesWithLauncher, "Hollow Knight", "Hollow Knight", setup, [setup], [], null);

        await new WriteTheMenuStep(theFrontOfAFile: (_, _) => AFront(200_000), aPieceOfAFile: aPieceOfAFile).Run(
            new BuildContext(
                new DiscProject("HOLLOW KNIGHT", [game], new DiscOptions(), Artwork: null, Extras: null, AddOns: addOns),
                new DiscLayout([disc], 1_000_000, true),
                disc,
                @"C:\stage",
                wrote),
            CancellationToken.None);

        return wrote.Texts.Single(text => text.Path.EndsWith("menu.hta", StringComparison.Ordinal)).Text;
    }

    private static AddOn AnAddOn(string file, long bytes) =>
        new(0, @"C:\downloads\" + file, AddOn.NameFor(file), bytes);

    private static byte[] AnEndSignedByGog(int howMany)
    {
        byte[] end = new byte[howMany];

        Encoding.ASCII.GetBytes("GOG  sp. z o.o").CopyTo(end, end.Length - 3_250);

        return end;
    }

    // The front of a patch's file: what made it, and the table that says
    // where its list is.
    private static byte[] AFront(uint listAt)
    {
        const int TableAt = 189_292;
        byte[] front = new byte[TableAt + 64];

        Encoding.ASCII.GetBytes("Inno Setup Setup Data (5.6.2)").CopyTo(front, 71_692);
        new byte[] { (byte)'r', (byte)'D', (byte)'l', (byte)'P', (byte)'t', (byte)'S', 0xCD, 0xE6, 0xD7, 0x7B, 0x0B, 0x2A }.CopyTo(front, TableAt);
        BinaryPrimitives.WriteUInt32LittleEndian(front.AsSpan(TableAt + 32), listAt);

        return front;
    }

    // A list as it lies in a patch's file: 64 bytes saying what wrote it,
    // then everything it says, not packed, which Inno Setup allows.
    private static byte[] AList(string kind, byte[] everything)
    {
        byte[] name = new byte[64];

        Encoding.ASCII.GetBytes($"Inno Setup Setup Data ({kind}) (u)").CopyTo(name, 0);

        List<byte> blocks = [];

        for (int at = 0; at < everything.Length; at += 4096)
        {
            blocks.AddRange([0xC1, 0xC2, 0xC3, 0xC4]);
            blocks.AddRange(everything.AsSpan(at, Math.Min(4096, everything.Length - at)));
        }

        byte[] stretch = new byte[9 + blocks.Count];

        BinaryPrimitives.WriteUInt32LittleEndian(stretch.AsSpan(4), (uint)blocks.Count);
        blocks.CopyTo(stretch, 9);

        return [.. name, .. stretch];
    }
}
