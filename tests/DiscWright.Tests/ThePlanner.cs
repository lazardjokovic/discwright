using DiscWright.Core;

namespace DiscWright.Tests;

public class ThePlanner
{
    // A disc with round numbers, so a test says what it means. The real tiers
    // are tested in TheMediaTable; nothing here depends on their odd sizes.
    private static readonly Medium TenBytes = new("TEST", "a ten byte disc", 10);

    [Fact]
    public void Puts_everything_on_one_disc_when_it_fits()
    {
        DiscLayout layout = Planned(Files(3, 4));

        PlannedDisc only = Assert.Single(layout.Discs);
        Assert.Equal(1, only.Number);
        Assert.Equal(7, only.Bytes);
        Assert.Equal(2, only.Files.Count);
    }

    [Fact]
    public void Fills_a_disc_exactly_without_starting_another()
    {
        DiscLayout layout = Planned(Files(6, 4));

        Assert.Single(layout.Discs);
        Assert.Equal(10, layout.Discs[0].Bytes);
    }

    [Fact]
    public void Starts_a_second_disc_for_one_byte_too_many()
    {
        DiscLayout layout = Planned(Files(6, 5));

        Assert.Equal(2, layout.Discs.Count);
        Assert.Equal(6, layout.Discs[0].Bytes);
        Assert.Equal(5, layout.Discs[1].Bytes);
    }

    [Fact]
    public void Fills_each_disc_before_starting_the_next()
    {
        DiscLayout layout = Planned(Files(4, 4, 4, 4, 4));

        // First fit, not an even spread: 4+4 then 4+4 then 4, never 4+4+4+4+4
        // smoothed into three discs of seven.
        Assert.Equal(3, layout.Discs.Count);
        Assert.Equal([8L, 8L, 4L], layout.Discs.Select(disc => disc.Bytes));
    }

    [Fact]
    public void Numbers_the_discs_from_one_with_no_gaps()
    {
        DiscLayout layout = Planned(Files(9, 9, 9, 9));

        Assert.Equal([1, 2, 3, 4], layout.Discs.Select(disc => disc.Number));
    }

    [Fact]
    public void Keeps_the_order_it_was_given()
    {
        DiscLayout layout = Planned([
            new PlanFile("second.bin", @"C:\a", 6),
            new PlanFile("first.exe", @"C:\b", 3)
        ]);

        // Reordering these would save nothing here, and the point is that it is
        // never attempted: the order on the disc is the order it was handed.
        Assert.Equal("second.bin", layout.Discs[0].Files[0].RelativePath);
        Assert.Equal("first.exe", layout.Discs[0].Files[1].RelativePath);
    }

    [Fact]
    public void Says_what_is_left_for_files_after_the_menu_takes_its_share()
    {
        DiscLayout layout = Assert.IsType<Outcome<DiscLayout>.Ok>(
            DiscPlanner.Plan(Request(Files(1), overhead: 4))).Value;

        Assert.Equal(6, layout.RoomPerDisc);
    }

    [Fact]
    public void Refuses_when_the_menu_and_artwork_leave_no_room_at_all()
    {
        Refusal refusal = Refused(Request(Files(1), overhead: 10));

        Assert.Contains("no room", refusal.Headline, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(2, refusal.Figures.Count);
        Assert.Equal(RemedyKind.ChangeMedium, refusal.Remedy?.Kind);
    }

    [Fact]
    public void Refuses_to_plan_nothing()
    {
        Refusal refusal = Refused(Request([]));

        Assert.Contains("nothing", refusal.Headline, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Refuses_a_file_bigger_than_a_disc_and_names_it()
    {
        Refusal refusal = Refused(Request([
            new PlanFile("small.exe", @"C:\a", 2),
            new PlanFile("setup_the_witcher_3-1.bin", @"C:\b", 11)
        ]));

        // Named, because the answer is a bigger blank and the person needs to
        // know which file decided that.
        Assert.Contains("setup_the_witcher_3-1.bin", refusal.Because, StringComparison.Ordinal);
        Assert.DoesNotContain("small.exe", refusal.Because, StringComparison.Ordinal);
        Assert.Equal(RemedyKind.ChangeMedium, refusal.Remedy?.Kind);
    }

    [Fact]
    public void Gives_a_refusal_the_numbers_as_well_as_the_sentence()
    {
        Refusal refusal = Refused(Request([new PlanFile("big.bin", @"C:\a", 11)]));

        // The window has room for the figures and not for the sentence, and
        // reading them back out of our own prose would be parsing our writing.
        Assert.Equal(2, refusal.Figures.Count);
        Assert.Contains(refusal.Figures, figure => figure.Label == "the file");
        Assert.Contains(refusal.Figures, figure => figure.Label == "a disc leaves");
    }

    [Fact]
    public void Cuts_a_file_too_big_for_one_disc_when_it_is_allowed_to()
    {
        DiscLayout layout = Planned([new PlanFile("huge.bin", @"C:\a", 25)], cut: true);

        Assert.Equal(3, layout.Discs.Count);
        Assert.Equal([10L, 10L, 5L], layout.Discs.Select(disc => disc.Bytes));
    }

    [Fact]
    public void Names_the_pieces_the_way_the_join_will_look_for_them()
    {
        DiscLayout layout = Planned([new PlanFile("huge.bin", @"C:\a", 25)], cut: true);

        // Exactly as the shipped app writes them, because a disc built by
        // either version has to be readable by the other.
        Assert.Equal(
            ["huge.bin.dwpart01", "huge.bin.dwpart02", "huge.bin.dwpart03"],
            layout.Discs.Select(disc => disc.Files[0].RelativePath));
    }

    [Fact]
    public void Pads_a_piece_number_to_the_width_of_the_count()
    {
        DiscLayout layout = Planned([new PlanFile("vast.bin", @"C:\a", 100)], cut: true);

        // Ten pieces, so two digits, and the first is 01 rather than 1: the
        // pieces have to sort in the order they go back together.
        Assert.Equal(10, layout.Discs.Count);
        Assert.Equal("vast.bin.dwpart01", layout.Discs[0].Files[0].RelativePath);
        Assert.Equal("vast.bin.dwpart10", layout.Discs[9].Files[0].RelativePath);
    }

    [Fact]
    public void Keeps_every_byte_of_a_file_it_cuts()
    {
        DiscLayout layout = Planned([new PlanFile("huge.bin", @"C:\a", 25)], cut: true);

        IEnumerable<PlannedFile> pieces = layout.Discs.SelectMany(disc => disc.Files);

        Assert.Equal(25, pieces.Sum(piece => piece.Bytes));
        Assert.Equal([0L, 10L, 20L], pieces.Select(piece => piece.Part!.Offset));
        Assert.All(pieces, piece => Assert.Equal(25, piece.Part!.WholeBytes));
        Assert.All(pieces, piece => Assert.Equal(3, piece.Part!.Count));
    }

    [Fact]
    public void Starts_the_pieces_of_a_cut_file_on_a_disc_of_their_own()
    {
        DiscLayout layout = Planned([
            new PlanFile("readme.txt", @"C:\a", 2),
            new PlanFile("huge.bin", @"C:\b", 15)
        ], cut: true);

        // readme.txt had room beside the first piece, and still does not share
        // it: the pieces run in order so disc 2 obviously holds piece 1.
        Assert.Equal(3, layout.Discs.Count);
        Assert.Equal("readme.txt", Assert.Single(layout.Discs[0].Files).RelativePath);
        Assert.Equal("huge.bin.dwpart01", Assert.Single(layout.Discs[1].Files).RelativePath);
        Assert.Equal("huge.bin.dwpart02", Assert.Single(layout.Discs[2].Files).RelativePath);
    }

    [Fact]
    public void Lets_the_files_after_a_cut_share_the_last_piece_disc()
    {
        DiscLayout layout = Planned([
            new PlanFile("huge.bin", @"C:\a", 15),
            new PlanFile("readme.txt", @"C:\b", 2)
        ], cut: true);

        // The last piece is 5 bytes on a 10 byte disc, so the 2 byte file goes
        // beside it rather than starting a third disc for itself.
        Assert.Equal(2, layout.Discs.Count);
        Assert.Equal(
            ["huge.bin.dwpart02", "readme.txt"],
            layout.Discs[1].Files.Select(file => file.RelativePath));
    }

    [Fact]
    public void Leaves_an_ordinary_file_with_no_piece_number()
    {
        DiscLayout layout = Planned(Files(3));

        Assert.Null(Assert.Single(layout.Discs[0].Files).Part);
    }

    [Fact]
    public void Puts_the_extras_on_every_disc_of_a_set()
    {
        DiscLayout layout = Planned(Files(6, 4), extras: 3);

        // They rode the last disc, then disc 1 (#161), and both times another
        // disc offered Manual and Extras buttons with nothing behind them: the
        // owner pressed Manual on disc 2 of his set on 2026-11-10 and got
        // "That would not start". Every disc gives up their 3, so 7 is left
        // on each: the 6 fits on disc 1 and the 4 moves on to disc 2.
        Assert.True(layout.ExtrasOnEveryDisc);
        Assert.Equal(2, layout.Discs.Count);
        Assert.Equal([6L], layout.Discs[0].Files.Select(file => file.Bytes));
        Assert.Equal([4L], layout.Discs[1].Files.Select(file => file.Bytes));
        Assert.True(layout.CarriesTheExtras(1));
        Assert.True(layout.CarriesTheExtras(2));
    }

    [Fact]
    public void Every_disc_after_the_first_gives_up_the_extras_room_too()
    {
        DiscLayout layout = Planned(Files(6, 4, 4), extras: 3);

        // With the extras on disc 2 as well, it has 7 and not 10, so the two
        // 4s cannot share it. Planned as if only disc 1 carried them, disc 2
        // would be written 1 byte over what it can hold beside them.
        Assert.Equal(
            [[6L], [4L], [4L]],
            layout.Discs.Select(disc => disc.Files.Select(file => file.Bytes).ToArray()));
    }

    [Fact]
    public void Only_a_disc_of_the_set_carries_them()
    {
        DiscLayout layout = Planned(Files(6, 4), extras: 3);

        Assert.False(layout.CarriesTheExtras(0));
        Assert.False(layout.CarriesTheExtras(3));
    }

    [Fact]
    public void A_file_that_will_not_fit_beside_the_extras_is_refused_without_cutting()
    {
        PlanRequest request = Request(Files(10), extras: 3);

        // Every disc has 7 once the extras are on it, so the 10 fits on none
        // of them, and the refusal measures it against the 7.
        Refusal refusal = Refused(request);
        Refusal expected = Refusals.ThatOneFileIsBiggerThanADisc(request.Files[0], request.Medium, 7);

        Assert.Equal(expected.Headline, refusal.Headline);
        Assert.Equal(expected.Because, refusal.Because);
    }

    [Fact]
    public void A_cut_file_is_cut_to_what_each_disc_has_beside_the_extras()
    {
        DiscLayout layout = Planned(Files(15), extras: 3, cut: true);

        // 7 a disc beside the extras: 7, 7 and the last 1. The first piece
        // still starts on disc 1, beside them, rather than leaving disc 1
        // holding the extras alone.
        Assert.True(layout.ExtrasOnEveryDisc);
        Assert.Equal(
            [new FilePart(1, 3, 0, 15), new FilePart(2, 3, 7, 15), new FilePart(3, 3, 14, 15)],
            layout.Discs.Select(disc => disc.Files.Single().Part));
        Assert.Equal([7L, 7L, 1L], layout.Discs.Select(disc => disc.Files.Single().Bytes));
    }

    [Fact]
    public void Extras_that_fill_a_disc_leave_no_room_for_the_game_on_any_of_them()
    {
        // On every disc, extras the size of a disc leave nothing anywhere,
        // and planning on would make empty discs for ever.
        Refusal refusal = Refused(Request(Files(15), extras: 10, cut: true));

        Assert.Contains("extras", refusal.Headline, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Says_no_disc_carries_extras_when_there_are_none()
    {
        DiscLayout layout = Planned(Files(3));

        Assert.False(layout.ExtrasOnEveryDisc);
        Assert.False(layout.CarriesTheExtras(1));
    }

    [Fact]
    public void Refuses_extras_that_will_not_fit_on_any_disc()
    {
        Refusal refusal = Refused(Request(Files(3), extras: 11));

        Assert.Contains("extras", refusal.Headline, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(RemedyKind.ChangeMedium, refusal.Remedy?.Kind);
    }

    // ---------------------------------------------------------- two sizes

    private static readonly Medium FourBytes = new("SMALL", "a four byte disc", 4);

    [Theory]
    // One large and then small ones, each filled to its own size.
    [InlineData("10:9 4:4 4:1", 1, false, "9 4 1")]
    [InlineData("10:10 10:7 4:4", 2, false, "6 4 7 4")]
    // What fits on the large ones never starts a small one.
    [InlineData("10:10 10:5", 3, false, "6 4 5")]
    // Cut: the pieces are the size of the disc each goes on.
    [InlineData("10:10 4:4 4:2", 1, true, "16")]
    [InlineData("10:3 10:10 4:4 4:1", 2, true, "3 15")]
    // Begun on a small one because the large ones are used up.
    [InlineData("10:9 4:4 4:1", 1, true, "9 5")]
    public void On_two_sizes_each_disc_is_filled_to_its_own(string discs, int large, bool cut, string sizes)
    {
        long[] files = [.. sizes.Split(' ').Select(long.Parse)];
        PlanRequest request = new(Files(files), new AMixOfSizes(TenBytes, large, FourBytes), 0, 0, cut);
        DiscLayout layout = Assert.IsType<Outcome<DiscLayout>.Ok>(DiscPlanner.Plan(request)).Value;

        Assert.Equal(discs, string.Join(" ", layout.Discs.Select(disc => $"{disc.Size!.Capacity}:{disc.Bytes}")));
        Assert.Equal(files.Sum(), layout.Discs.Sum(disc => disc.Bytes));
    }

    [Fact]
    public void A_file_for_a_small_disc_that_only_fits_a_large_one_is_refused_by_the_small_ones_name()
    {
        Refusal refusal = Refused(new(Files(9, 5), new AMixOfSizes(TenBytes, 1, FourBytes), 0, 0, false));

        Assert.Contains("a four byte disc", refusal.Because, StringComparison.Ordinal);
        Assert.Contains("file1.bin", refusal.Because, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(4, 0)]
    [InlineData(1, 3)]
    public void The_menu_and_the_extras_have_to_fit_the_small_ones_too(long overhead, long extras) =>
        Refused(new(Files(1), new AMixOfSizes(TenBytes, 1, FourBytes), overhead, extras, true));

    [Fact]
    public void A_manual_moved_to_an_earlier_disc_is_measured_against_that_disc()
    {
        // Room for three more on the large disc, and none on the first small.
        PlanFile[] files = [.. Files(7, 4), new("manual.pdf", @"C:\m.pdf", 3, KeepWhole: true, EarlierWhenThereIsRoom: true)];
        DiscLayout layout = Assert.IsType<Outcome<DiscLayout>.Ok>(
            DiscPlanner.Plan(new(files, new AMixOfSizes(TenBytes, 1, FourBytes), 0, 0, false))).Value;

        Assert.Equal(["10:10", "4:4"], layout.Discs.Select(disc => $"{disc.Size!.Capacity}:{disc.Bytes}"));
        Assert.Contains(layout.Discs[0].Files, file => file.RelativePath == "manual.pdf");
    }

    [Fact]
    public void A_manual_is_not_moved_to_a_small_disc_of_its_game_that_is_too_full_for_it()
    {
        PlanFile[] files =
        [
            new("big.bin", @"C:\big.bin", 10), new(@"game\a.bin", @"C:\a", 2), new(@"game\b.bin", @"C:\b", 4),
            new(@"game\manual.pdf", @"C:\m.pdf", 3, KeepWhole: true, EarlierWhenThereIsRoom: true, Near: "game")
        ];
        DiscLayout layout = Assert.IsType<Outcome<DiscLayout>.Ok>(
            DiscPlanner.Plan(new(files, new AMixOfSizes(TenBytes, 1, FourBytes), 0, 0, false))).Value;

        Assert.Equal(["10:10", "4:2", "4:4", "4:3"], layout.Discs.Select(disc => $"{disc.Size!.Capacity}:{disc.Bytes}"));
    }

    [Fact]
    public void However_the_files_fall_nothing_is_lost_and_no_disc_is_over_full()
    {
        Random dice = new(20261228);

        for (int turn = 0; turn < 3000; turn++)
        {
            long[] files = [.. Enumerable.Range(0, dice.Next(1, 14)).Select(_ => (long)dice.Next(1, turn % 2 == 0 ? 15 : 120))];
            Medium size = dice.Next(3) == 0 ? TenBytes : new AMixOfSizes(new Medium("L", "large", dice.Next(20, 60)), dice.Next(1, 5), new Medium("S", "small", dice.Next(8, 19)));
            PlanRequest request = new(Files(files), size, dice.Next(0, 3), dice.Next(0, 3), true);
            DiscLayout layout = Assert.IsType<Outcome<DiscLayout>.Ok>(DiscPlanner.Plan(request)).Value;

            Assert.Equal(files.Sum(), layout.Discs.Sum(disc => disc.Files.Sum(file => file.Bytes)));
            Assert.All(layout.Discs, disc =>
            {
                Assert.Equal(size.ForDisc(disc.Number), disc.Size);
                Assert.Equal(disc.Bytes, disc.Files.Sum(file => file.Bytes));
                Assert.InRange(disc.Bytes + request.OverheadPerDisc + request.BytesForTheExtras, 1, disc.Size!.Capacity);
            });

            // The pieces of a cut file run on without a gap, in the order of the discs.
            foreach (IGrouping<string, PlannedFile> whole in layout.Discs.SelectMany(disc => disc.Files).Where(file => file.Part is not null).GroupBy(file => file.Source))
            {
                Assert.Equal(whole.Select((_, at) => whole.Take(at).Sum(file => file.Bytes)), whole.Select(file => file.Part!.Offset));
                Assert.Equal(whole.First().Part!.WholeBytes, whole.Sum(file => file.Bytes));
            }
        }
    }

    // ------------------------------------------------------------------ helpers

    private static PlanFile[] Files(params long[] sizes) =>
        [.. sizes.Select((size, at) => new PlanFile($"file{at}.bin", $@"C:\source\file{at}.bin", size))];

    private static PlanRequest Request(
        IReadOnlyList<PlanFile> files,
        long overhead = 0,
        long extras = 0,
        bool cut = false) =>
        new(files, TenBytes, overhead, extras, cut);

    private static DiscLayout Planned(IReadOnlyList<PlanFile> files, long extras = 0, bool cut = false) =>
        Assert.IsType<Outcome<DiscLayout>.Ok>(
            DiscPlanner.Plan(Request(files, extras: extras, cut: cut))).Value;

    private static Refusal Refused(PlanRequest request) =>
        Assert.IsType<Outcome<DiscLayout>.No>(DiscPlanner.Plan(request)).Refusal;
}
