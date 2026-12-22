using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// A grid the parts land on while the menu is arranged. xniwo,
/// discwright#98, 8 December 2026: "Object grid snap alignment might help
/// avoid object overlap issues".
/// </summary>
/// <remarks>
/// The rules run under cscript. Most are held by what must be true of every
/// move and every stretch over a sweep, rather than by the same arithmetic
/// done again here: a side lands on the grid, or a line somebody can see
/// pulled it, or the edge of the menu stopped it. With the grid off, every
/// move and stretch comes out exactly as it did before there was one. What
/// is drawn and what the tools say is held by its text, since nothing here
/// has a screen; the grid was driven in the real mshta on the test machine.
/// </remarks>
public sealed class TheGridPartsLandOn : IDisposable
{
    private const string Box = "{ left: 100, top: 100, width: 200, height: 100 }";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwgrid_" + Guid.NewGuid().ToString("N")[..8]);

    public TheGridPartsLandOn()
    {
        Directory.CreateDirectory(_folder);

        foreach (string each in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(TheMenusFiles.AsBuilt(each), Path.Combine(_folder, each));
        }
    }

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

    private static string Editor => File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).Replace("\r\n", "\n", StringComparison.Ordinal);

    private static string Between(string text, string from, string to)
    {
        int start = text.IndexOf(from, StringComparison.Ordinal);
        Assert.True(start >= 0, $"no `{from}`");
        int end = text.IndexOf(to, start + from.Length, StringComparison.Ordinal);
        Assert.True(end > start, $"no `{to}` after `{from}`");
        return text[start..end];
    }

    // -------------------------------------------------------------- the grid

    [Fact]
    public void Its_lines_are_ten_pixels_apart()
    {
        Assert.Equal("10", Ask("GRID_EVERY"));
    }

    [Fact]
    public void It_has_a_line_along_every_edge_of_the_menu_and_through_its_middle_both_ways()
    {
        // The lines the stage pulls a part onto already are lines of the
        // grid, so the two never pull a part two ways at once.
        Assert.Equal("760 480 0,0,0,0", Ask("STAGE_WIDE + ' ' + STAGE_HIGH + ' ' + [STAGE_WIDE % GRID_EVERY, STAGE_HIGH % GRID_EVERY, (STAGE_WIDE / 2) % GRID_EVERY, (STAGE_HIGH / 2) % GRID_EVERY].join()"));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(5)]
    [InlineData(20)]
    [InlineData(38)]
    public void A_point_goes_to_the_nearest_line_and_from_halfway_to_the_further_one(int every)
    {
        StringBuilder points = new(), expected = new();

        for (int tenths = -400; tenths <= 8000; tenths += 5)
        {
            double at = tenths / 10.0;
            points.Append(CultureInfo.InvariantCulture, $"{at},");
            expected.Append(CultureInfo.InvariantCulture, $"{Math.Floor(at / every + 0.5) * every},");
        }

        string asked = "(function () { var all = [" + points.ToString().TrimEnd(',') + "], out = [], i; for (i = 0; i < all.length; i++) { out.push(onTheGrid(all[i], " + every + ")); } return out.join(); }())";

        Assert.Equal(expected.ToString().TrimEnd(',').Replace("-0,", "0,", StringComparison.Ordinal), Ask(asked).Replace("-0,", "0,", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-10")]
    [InlineData("null")]
    [InlineData("undefined")]
    public void No_grid_leaves_a_point_where_it_is(string every)
    {
        Assert.Equal("-7,0,3.5,113,379.25,759,1000", Ask("[onTheGrid(-7, " + every + "), onTheGrid(0, " + every + "), onTheGrid(3.5, " + every + "), onTheGrid(113, " + every + "), onTheGrid(379.25, " + every + "), onTheGrid(759, " + every + "), onTheGrid(1000, " + every + ")].join()"));
    }

    [Fact]
    public void No_grid_given_at_all_leaves_a_point_where_it_is()
    {
        Assert.Equal("113,4.5", Ask("[onTheGrid(113), onTheGrid(4.5)].join()"));
    }

    // ------------------------------------------------------------- moving

    [Fact]
    public void A_part_moved_with_the_grid_starts_on_the_grids_nearest_line()
    {
        Assert.Equal("{left:110,top:110,width:200,height:100,across:null,down:null}", Ask("shown(aBoxMoved(" + Box + ", 13, 7, true, [], 10))"));
        Assert.Equal("{left:110,top:100,width:200,height:100,across:null,down:null}", Ask("shown(aBoxMoved(" + Box + ", 14, 4, true, [], 10))"));
        Assert.Equal("{left:120,top:110,width:200,height:100,across:null,down:null}", Ask("shown(aBoxMoved(" + Box + ", 15, 5, true, [], 10))"));
        Assert.Equal("{left:90,top:90,width:200,height:100,across:null,down:null}", Ask("shown(aBoxMoved(" + Box + ", -6, -14, true, [], 10))"));
    }

    [Fact]
    public void Without_the_grid_it_lands_where_it_is_put()
    {
        Assert.Equal("{left:113,top:107,width:200,height:100,across:null,down:null}", Ask("shown(aBoxMoved(" + Box + ", 13, 7, true, [], 0))"));
        Assert.Equal("{left:113,top:107,width:200,height:100,across:null,down:null}", Ask("shown(aBoxMoved(" + Box + ", 13, 7, true, []))"));
    }

    [Fact]
    public void Alt_frees_a_part_from_the_grid_as_from_every_other_pull()
    {
        Assert.Equal("{left:113,top:107,width:200,height:100,across:null,down:null}", Ask("shown(aBoxMoved(" + Box + ", 13, 7, false, null, 10))"));
    }

    [Fact]
    public void A_line_of_another_part_wins_over_the_grid()
    {
        // Its end, at 313, is three from the other part's edge at 316.
        Assert.Equal(
            "{left:116,top:110,width:200,height:100,across:316,down:null}",
            Ask("shown(aBoxMoved(" + Box + ", 13, 7, true, [{ left: 316, top: 300, width: 10, height: 10 }], 10))"));

        // And down: its top, at 107, is two from the other's bottom at 105.
        Assert.Equal(
            "{left:110,top:105,width:200,height:100,across:null,down:105}",
            Ask("shown(aBoxMoved(" + Box + ", 13, 7, true, [{ left: 600, top: 95, width: 10, height: 10 }], 10))"));
    }

    [Fact]
    public void The_middle_of_the_menu_wins_over_the_grid_when_a_part_is_an_odd_width()
    {
        // 126 wide: its middle is 63 in, and at 314 that middle is three from
        // the menu's at 380. The grid would have said 310.
        Assert.Equal(
            "{left:317,top:110,width:126,height:40,across:380,down:null}",
            Ask("shown(aBoxMoved({ left: 100, top: 100, width: 126, height: 40 }, 214, 7, true, [], 10))"));
    }

    [Fact]
    public void The_far_edge_of_the_menu_wins_over_the_grid()
    {
        // 125 wide: its end at 757 is pulled to 760, which leaves it at 635,
        // where the grid would have said 630.
        Assert.Equal(
            "{left:635,top:110,width:125,height:40,across:760,down:null}",
            Ask("shown(aBoxMoved({ left: 100, top: 100, width: 125, height: 40 }, 532, 7, true, [], 10))"));
    }

    [Fact]
    public void A_part_pushed_past_the_edge_stays_on_the_menu_even_off_the_grid()
    {
        Assert.Equal(
            "{left:635,top:443,width:125,height:37,across:null,down:null}",
            Ask("shown(aBoxMoved({ left: 100, top: 100, width: 125, height: 37 }, 5000, 5000, true, [], 10))"));
        Assert.Equal(
            "{left:0,top:0,width:125,height:37,across:null,down:null}",
            Ask("shown(aBoxMoved({ left: 100, top: 100, width: 125, height: 37 }, -5000, -5000, true, [], 10))"));
    }

    public static TheoryData<int, int> PartsOfEveryShape() => new()
    {
        { 200, 100 },
        { 120, 40 },
        { 40, 40 },
        { 760, 480 },
        { 300, 40 },
        { 20, 20 },
        { 740, 460 }
    };

    [Theory]
    [MemberData(nameof(PartsOfEveryShape))]
    public void A_part_of_whole_twenties_alone_on_the_menu_always_lands_on_the_grid(int wide, int high)
    {
        // Every line of the menu is a line of the grid, its edges and its
        // middle, and so is half of each side of a part like this, so its
        // middle on the menu's middle is on the grid too. With nothing else
        // to pull it there is nowhere else for it to land.
        //
        // Not so for a part ten wide, or 38 high like a button: its middle,
        // or its far edge, pulled onto the menu's middle puts its near edge
        // off the grid, which is right, since the line it is on is one
        // somebody can see. Those are among the next test's.
        foreach (Move each in Moves(wide, high, others: "[]", grid: 10))
        {
            Assert.True(each.Left % 10 == 0 && each.Top % 10 == 0, $"{wide}x{high} moved by {each.Dx},{each.Dy} came to {each.Left},{each.Top}");
        }
    }

    public static TheoryData<int, int, string> PartsAndNeighbours() => new()
    {
        { 123, 37, "[]" },
        { 126, 41, "[]" },
        { 300, 38, "[]" },
        { 10, 10, "[]" },
        { 123, 37, "[{ left: 316, top: 95, width: 77, height: 33 }, { left: 41, top: 263, width: 9, height: 151 }]" },
        { 201, 99, "[{ left: 0, top: 0, width: 333, height: 17 }, { left: 503, top: 221, width: 140, height: 140 }]" }
    };

    [Theory]
    [MemberData(nameof(PartsAndNeighbours))]
    public void Every_move_lands_on_the_grid_on_a_line_somebody_can_see_or_against_the_edge(int wide, int high, string others)
    {
        Move[] withGrid = Moves(wide, high, others, grid: 10);
        Move[] without = Moves(wide, high, others, grid: 0);

        Assert.Equal(without.Length, withGrid.Length);

        for (int at = 0; at < withGrid.Length; at++)
        {
            Move each = withGrid[at], free = without[at];
            string said = $"{wide}x{high} moved by {each.Dx},{each.Dy} came to {each.Left},{each.Top} ({each.Across},{each.Down}); without the grid {free.Left},{free.Top}";

            // Across: a line pulled it, and then it is where it was without
            // the grid; or it is on the grid, no more than half a step from
            // where it was put; or the menu's edge stopped it.
            if (each.Across != "null")
            {
                Assert.True(each.Left == free.Left && each.Across == free.Across, said);
            }
            else
            {
                Assert.True(
                    (each.Left % 10 == 0 && Math.Abs(each.Left - (100 + each.Dx)) <= 5) || each.Left == 0 || each.Left == 760 - wide,
                    said);
            }

            if (each.Down != "null")
            {
                Assert.True(each.Top == free.Top && each.Down == free.Down, said);
            }
            else
            {
                Assert.True(
                    (each.Top % 10 == 0 && Math.Abs(each.Top - (100 + each.Dy)) <= 5) || each.Top == 0 || each.Top == 480 - high,
                    said);
            }

            Assert.True(each.Left >= 0 && each.Top >= 0 && each.Left + wide <= 760 && each.Top + high <= 480, said);
        }
    }

    [Theory]
    [MemberData(nameof(PartsAndNeighbours))]
    public void With_the_grid_off_every_move_is_exactly_what_it_was_before_there_was_a_grid(int wide, int high, string others)
    {
        string box = "{ left: 100, top: 100, width: " + wide + ", height: " + high + " }";
        string asked = "(function () { var out = [], dx, a, b; for (dx = -160; dx <= 700; dx += 1) {"
            + " a = shown(aBoxMoved(" + box + ", dx, Math.round(dx * 0.6) - 60, true, " + others + "));"
            + " b = shown(aBoxMoved(" + box + ", dx, Math.round(dx * 0.6) - 60, true, " + others + ", 0));"
            + " if (a !== b) { out.push(dx + ': ' + a + ' against ' + b); } } return out.length + ' differ' + (out.length ? ': ' + out.slice(0, 3).join(' ; ') : ''); }())";

        Assert.Equal("0 differ", Ask(asked));
    }

    // ---------------------------------------------------------- stretching

    [Theory]
    [InlineData("e", 167, 0, "{left:100,top:100,width:370,height:100}")]
    [InlineData("w", -17, 0, "{left:80,top:100,width:220,height:100}")]
    [InlineData("s", 0, 37, "{left:100,top:100,width:200,height:140}")]
    [InlineData("n", 0, -13, "{left:100,top:90,width:200,height:110}")]
    [InlineData("se", 167, 13, "{left:100,top:100,width:370,height:110}")]
    [InlineData("nw", -17, -13, "{left:80,top:90,width:220,height:110}")]
    [InlineData("ne", 167, -13, "{left:100,top:90,width:370,height:110}")]
    [InlineData("sw", -17, 13, "{left:80,top:100,width:220,height:110}")]
    public void An_edge_stretched_with_the_grid_lands_on_its_nearest_line(string handle, int dx, int dy, string expected)
    {
        Assert.Equal(expected, Ask("shown(aBoxStretched(" + Box + ", '" + handle + "', " + dx + ", " + dy + ", 8, 8, false, [], 10))"));
    }

    [Theory]
    [InlineData("e", 167, 0, "{left:100,top:100,width:367,height:100}")]
    [InlineData("w", -17, 0, "{left:83,top:100,width:217,height:100}")]
    [InlineData("s", 0, 31, "{left:100,top:100,width:200,height:131}")]
    [InlineData("n", 0, -13, "{left:100,top:87,width:200,height:113}")]
    public void Without_the_grid_or_with_Alt_an_edge_stays_where_it_is_put(string handle, int dx, int dy, string expected)
    {
        // Each edge put well clear of the menu's own lines, which pull it
        // without the grid as they always have: 37 down took the foot to
        // 237, and the menu's middle at 240 took it the rest of the way.
        Assert.Equal(expected, Ask("shown(aBoxStretched(" + Box + ", '" + handle + "', " + dx + ", " + dy + ", 8, 8, false, [], 0))"));
        Assert.Equal(expected, Ask("shown(aBoxStretched(" + Box + ", '" + handle + "', " + dx + ", " + dy + ", 8, 8, false, []))"));
        Assert.Equal(expected, Ask("shown(aBoxStretched(" + Box + ", '" + handle + "', " + dx + ", " + dy + ", 8, 8, false, null, 10))"));
    }

    [Fact]
    public void A_corner_that_keeps_its_shape_is_never_put_on_the_grid()
    {
        // The grid one way would be undone by the shape the other, as a
        // pull would.
        Assert.Equal(
            Ask("shown(aBoxStretched(" + Box + ", 'se', 167, 13, 8, 8, true, []))"),
            Ask("shown(aBoxStretched(" + Box + ", 'se', 167, 13, 8, 8, true, [], 10))"));
        Assert.Equal(
            Ask("shown(aBoxStretched(" + Box + ", 'nw', -33, -21, 8, 8, true, []))"),
            Ask("shown(aBoxStretched(" + Box + ", 'nw', -33, -21, 8, 8, true, [], 10))"));
    }

    [Fact]
    public void A_side_of_a_picture_that_keeps_its_shape_by_a_corner_still_goes_on_the_grid()
    {
        Assert.Equal("{left:100,top:100,width:370,height:100}", Ask("shown(aBoxStretched(" + Box + ", 'e', 167, 0, 8, 8, true, [], 10))"));
    }

    [Fact]
    public void Another_parts_edge_wins_over_the_grid_when_stretching()
    {
        // The right edge, at 467, is two from the other part's at 465.
        Assert.Equal(
            "{left:100,top:100,width:365,height:100}",
            Ask("shown(aBoxStretched(" + Box + ", 'e', 167, 0, 8, 8, false, [{ left: 465, top: 0, width: 140, height: 50 }], 10))"));
    }

    [Fact]
    public void A_lists_foot_stretched_with_the_grid_still_ends_under_a_whole_game()
    {
        // A list is made to end under a whole game's button once it is
        // stretched. That is older than the grid and wins over it, so no list
        // is cut through a game. Seen on the test machine, 9 December 2026: a
        // foot stretched by 23 at 150% ended at 313, under four games, and
        // not on the grid at 310. Here, with 20 above the list and buttons of
        // 38 with 7 between, every stretch of the foot by up to a hundred,
        // with the grid and without, ends under a whole game and keeps its top.
        string said = Ask(
            "(function () { var out = [], dy, grid, box = { left: 150, top: 108, width: 200, height: 180 }, a;"
                + " for (grid = 0; grid <= 10; grid += 10) { for (dy = -100; dy <= 100; dy++) {"
                + " a = aListsBoxOfWholeButtons(aBoxStretched(box, 's', 0, dy, 80, 38, false, [], grid), 's', 20, 38, 7);"
                + " if ((a.height - 20 + 7) % 45 !== 0 || a.top !== 108) { out.push(grid + ' by ' + dy + ': ' + a.top + '+' + a.height); } } }"
                + " return out.length + (out.length ? ': ' + out.slice(0, 5).join('; ') : ''); }())");

        Assert.Equal("0", said);

        // And in the page, the rule comes after the grid's stretch.
        string moving = Between(Editor, "function edMoved()", "function edLetGo()");
        int stretched = moving.IndexOf("aBoxStretched(held.box, held.handle, dx, dy, 80, 38, false, others && edBoxesOf(others), arranging.grid)", StringComparison.Ordinal);
        int whole = moving.IndexOf("others ? aListsBoxOfWholeButtons(box, held.handle,", StringComparison.Ordinal);

        Assert.True(stretched > 0 && whole > stretched, "The list's whole games are not what comes after the grid's stretch.");
    }

    [Fact]
    public void A_part_is_still_never_smaller_than_it_may_be()
    {
        // The edge goes to the grid at 100, which leaves nothing: the least
        // it may be puts it back out to 108.
        Assert.Equal("{left:100,top:100,width:8,height:100}", Ask("shown(aBoxStretched(" + Box + ", 'e', -197, 0, 8, 8, false, [], 10))"));
        Assert.Equal("{left:100,top:100,width:150,height:120}", Ask("shown(aBoxStretched(" + Box + ", 'se', -197, -97, 150, 120, false, [], 10))"));
    }

    [Fact]
    public void An_edge_stretched_past_the_menu_stops_at_its_edge()
    {
        Assert.Equal("{left:100,top:100,width:660,height:380}", Ask("shown(aBoxStretched(" + Box + ", 'se', 5000, 5000, 8, 8, false, [], 10))"));
        Assert.Equal("{left:0,top:0,width:300,height:200}", Ask("shown(aBoxStretched(" + Box + ", 'nw', -5000, -5000, 8, 8, false, [], 10))"));
    }

    [Theory]
    [InlineData("e")]
    [InlineData("w")]
    [InlineData("n")]
    [InlineData("s")]
    [InlineData("ne")]
    [InlineData("se")]
    [InlineData("sw")]
    [InlineData("nw")]
    public void Alone_on_the_menu_every_edge_stretched_lands_on_the_grid(string handle)
    {
        // Every line of the menu is a line of the grid, so an edge pulled
        // onto one of them is on the grid as well.
        string asked = "(function () { var out = [], d, b; for (d = -220; d <= 700; d += 1) {"
            + " b = aBoxStretched(" + Box + ", '" + handle + "', d, Math.round(d * 0.6), 8, 8, false, [], 10);"
            + " out.push(d + ':' + b.left + ',' + b.top + ',' + (b.left + b.width) + ',' + (b.top + b.height)); } return out.join(' '); }())";

        foreach (string each in Ask(asked).Split(' '))
        {
            string[] got = each.Split(':')[1].Split(',');
            int left = int.Parse(got[0], CultureInfo.InvariantCulture), top = int.Parse(got[1], CultureInfo.InvariantCulture);
            int right = int.Parse(got[2], CultureInfo.InvariantCulture), bottom = int.Parse(got[3], CultureInfo.InvariantCulture);
            bool least = right - left == 8 || bottom - top == 8;

            if (handle.Contains('w', StringComparison.Ordinal)) { Assert.True(left % 10 == 0 || least, $"{handle} by {each}"); }
            if (handle.Contains('e', StringComparison.Ordinal)) { Assert.True(right % 10 == 0 || least, $"{handle} by {each}"); }
            if (handle.Contains('n', StringComparison.Ordinal)) { Assert.True(top % 10 == 0 || least, $"{handle} by {each}"); }
            if (handle.Contains('s', StringComparison.Ordinal)) { Assert.True(bottom % 10 == 0 || least, $"{handle} by {each}"); }

            // And the sides not being stretched stay where they were.
            if (!handle.Contains('w', StringComparison.Ordinal)) { Assert.True(left == 100 || least, $"{handle} by {each}"); }
            if (!handle.Contains('n', StringComparison.Ordinal)) { Assert.True(top == 100 || least, $"{handle} by {each}"); }
        }
    }

    [Theory]
    [InlineData("e")]
    [InlineData("w")]
    [InlineData("n")]
    [InlineData("s")]
    [InlineData("se")]
    [InlineData("nw")]
    public void With_the_grid_off_every_stretch_is_exactly_what_it_was_before_there_was_a_grid(string handle)
    {
        string others = "[{ left: 316, top: 95, width: 77, height: 33 }, { left: 41, top: 263, width: 9, height: 151 }]";
        string asked = "(function () { var out = [], d, k, a, b; for (k = 0; k < 2; k++) { for (d = -220; d <= 700; d += 1) {"
            + " a = shown(aBoxStretched(" + Box + ", '" + handle + "', d, Math.round(d * 0.6), 8, 8, k === 1, " + others + "));"
            + " b = shown(aBoxStretched(" + Box + ", '" + handle + "', d, Math.round(d * 0.6), 8, 8, k === 1, " + others + ", 0));"
            + " if (a !== b) { out.push(d + ': ' + a + ' against ' + b); } } } return out.length + ' differ' + (out.length ? ': ' + out.slice(0, 3).join(' ; ') : ''); }())";

        Assert.Equal("0 differ", Ask(asked));
    }

    // ------------------------------------------------------------ the page

    [Fact]
    public void Arranging_starts_with_the_grid_off()
    {
        Assert.Contains("    grid: 0,           // how far apart the grid's lines are while it is on, and 0 while it is off\n", Editor, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_drag_and_every_stretch_is_given_the_grid()
    {
        string moving = Between(Editor, "function edMoved()", "function edLetGo()");

        Assert.Contains(": aBoxMoved(held.box, dx, dy, !!others, edBoxesOf(others), arranging.grid, part.indexOf(\"picture\") === 0);", moving, StringComparison.Ordinal);
        Assert.Contains("? severalMoved(held.each, held.box, dx, dy, !!others, edBoxesOf(others), arranging.grid)", moving, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, dy, 150, 120, false, others && edBoxesOf(others), arranging.grid)", moving, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, dy, 80, 38, false, others && edBoxesOf(others), arranging.grid)", moving, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, dy, 8, 8, at, others && edBoxesOf(others), arranging.grid, part.indexOf(\"picture\") === 0)", moving, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, dy, BAR_NARROWEST, BAR_SHORTEST, false, others && edBoxesOf(others), arranging.grid)", moving, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, 0, LINE_NARROWEST, 8, false, others && edBoxesOf(others), arranging.grid)", moving, StringComparison.Ordinal);
        Assert.Equal(7, moving.Split("arranging.grid").Length - 1);

        // Alt is still what frees a part from every pull, the grid's too.
        Assert.Contains("others = window.event.altKey ? null : edWhatElseIsThere(part);", moving, StringComparison.Ordinal);
    }

    [Fact]
    public void The_keys_still_go_a_pixel_at_a_time()
    {
        string keys = Between(Editor, "function edKey()", "\n}\n");

        Assert.DoesNotContain("grid", keys, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onTheGrid", Between(Editor, "function edTyped(", "\n}\n"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_tools_offer_it_off_as_points_or_as_squares_under_the_sizes()
    {
        string tools = Between(Editor, "function edDrawTools()", "\n}\n");

        Assert.Contains(
            "    html += \"<div class=\\\"edRow edSizes\\\"><label>Grid</label>\" + edB(\"Off\", \"edGrid(0)\", !(arranging.grid > 0))\n"
            + "        + edB(\"Points\", \"edGrid(\" + GRID_EVERY + \", 'points')\", arranging.grid > 0 && arranging.gridAs !== \"squares\")\n"
            + "        + edB(\"Squares\", \"edGrid(\" + GRID_EVERY + \", 'squares')\", arranging.grid > 0 && arranging.gridAs === \"squares\") + \"</div>\";",
            tools,
            StringComparison.Ordinal);

        // Fainter, only while there is a grid to make fainter.
        Assert.Contains(
            "    if (arranging.grid > 0) {\n        html += \"<div class=\\\"edRow edSizes\\\"><label></label>\" + edB(\"Fainter\", \"edGridFaint(\" + !arranging.gridFaint + \")\", arranging.gridFaint) + \"</div>\";",
            tools,
            StringComparison.Ordinal);

        // After the sizes, so it is with the other ways of looking at the
        // menu, and before its parts.
        int sizes = tools.IndexOf("<label>Drawn at</label>", StringComparison.Ordinal);
        int grid = tools.IndexOf("<label>Grid</label>", StringComparison.Ordinal);
        int parts = tools.IndexOf("<h3>Its parts</h3>", StringComparison.Ordinal);
        Assert.True(sizes > 0 && grid > sizes && parts > grid);

        // Never only when there are sizes to choose: a small screen has a grid as well.
        Assert.DoesNotContain("<label>Grid</label>", Between(tools, "if (sizes.length > 1) {", "\n    }\n"), StringComparison.Ordinal);
    }

    [Fact]
    public void Only_while_it_is_on_do_the_tools_say_what_it_does()
    {
        string tools = Between(Editor, "function edDrawTools()", "// ---- what is chosen");
        string note = Between(tools, "    if (arranging.grid > 0) {\n", "\n    }\n");

        Assert.Contains("\"<div class=\\\"edNote\\\">Every \" + arranging.grid + \" pixels. A part dragged or stretched lands on it, unless an edge\"", note, StringComparison.Ordinal);
        Assert.Contains("\" or another part pulls it first. The arrow keys still go a pixel at a time, and with Shift one step of the grid.</div>\"", note, StringComparison.Ordinal);
    }

    [Theory]
    // Where it came from, and as near as a part is pulled to an edge.
    [InlineData("{ left: 542, top: 28 }", "true")]
    [InlineData("{ left: 548, top: 22 }", "true")]
    [InlineData("{ left: 536, top: 34 }", "true")]
    // A pixel further, either way.
    [InlineData("{ left: 549, top: 28 }", "false")]
    [InlineData("{ left: 542, top: 35 }", "false")]
    [InlineData("null", "false")]
    public void A_part_dragged_near_where_it_came_from_is_going_back(string box, string expected)
    {
        Assert.Equal(expected, Ask("String(isNearWhereItCameFrom(" + box + ", { left: 542, top: 28, width: 196, height: 20 }))"));
        Assert.Equal("false", Ask("String(isNearWhereItCameFrom({ left: 542, top: 28 }, null))"));
    }

    [Fact]
    public void A_part_let_go_where_it_came_from_goes_back_in_the_panel()
    {
        // xniwo, 12 December 2026: dragged back to where it was, a part was
        // still out of the panel, and the way back in was a button shown
        // only once the part was chosen. Where it came from is found as it is
        // taken hold of, by putting it back for a moment; dragged near there
        // it is drawn there and the line under the menu says so; let go, it
        // is back in. Alt leaves it exactly where it is put, as for anything.
        string pressed = Between(Editor, "function edTakeHoldOf(part, handle, at, from) {", "\n}\n");
        string moved = Between(Editor, "function edMoved() {", "\n}\n");
        string letGo = Between(Editor, "function edLetGo() {", "\n}\n");
        string home = Between(Editor, "function edWhereItGoesBack(part) {", "\n}\n");

        Assert.Contains("home: handle ? null : edWhereItGoesBack(part),", pressed, StringComparison.Ordinal);
        Assert.Contains("held.goesBack = !!held.home && part === held.part && !window.event.altKey\n            && isNearWhereItCameFrom(part === \"bar\" ? { left: held.box.left + dx, top: held.box.top + dy } : box, held.home);", moved, StringComparison.Ordinal);
        Assert.Contains("box = { left: held.home.left, top: held.home.top, width: held.home.width, height: held.home.height };", moved, StringComparison.Ordinal);
        Assert.Contains("Let go here and it goes back where it came from.", moved, StringComparison.Ordinal);
        Assert.Contains("if (held.goesBack) {\n            theDesign()[held.part] = null;", letGo, StringComparison.Ordinal);
        Assert.True(letGo.IndexOf("theDesign()[held.part] = null;", StringComparison.Ordinal) < letGo.IndexOf("edChanged(held.before);", StringComparison.Ordinal));

        // Only the five that can be taken out of the panel and the bar taken from beside the list, each put back as it was.
        Assert.Contains("var THE_PARTS_THAT_GO_BACK = { heading: 1, list: 1, actions: 1, exit: 1, line: 1, bar: 1 };", Editor, StringComparison.Ordinal);
        Assert.Contains("design[part] = null;\n    wearTheDesign();\n    home = edBoxOfPart(part);\n    design[part] = was;\n    wearTheDesign();", home, StringComparison.Ordinal);
    }

    [Fact]
    public void Turning_it_on_or_off_draws_it_the_tools_and_the_words_again()
    {
        string body = Between(Editor, "function edGrid(every, as) {", "\n}\n");

        Assert.Equal(
            "function edGrid(every, as) {\n    arranging.grid = every;\n\n    if (as === \"points\" || as === \"squares\") {\n        arranging.gridAs = as;\n    }\n\n"
            + "    edDrawTheGrid();\n    edDrawTools();\n    edSay();\n    edKeepTheDesk();",
            body);

        Assert.Equal(
            "function edGridFaint(faint) {\n    arranging.gridFaint = faint === true;\n    edDrawTheGrid();\n    edDrawTools();\n    edKeepTheDesk();",
            Between(Editor, "function edGridFaint(faint) {", "\n}\n"));
    }

    [Theory]
    // Points as they always were, and squares fainter, since lines right
    // across the menu at a point's strength hid it.
    [InlineData("points", false, "0.5 0.9")]
    [InlineData("squares", false, "0.3 0.35")]
    // Fainter is half.
    [InlineData("points", true, "0.25 0.45")]
    [InlineData("squares", true, "0.15 0.175")]
    // Anything else is points.
    [InlineData("lines", false, "0.5 0.9")]
    public void How_strongly_the_grid_is_drawn(string kind, bool faint, string darkAndLight)
    {
        Assert.Equal(darkAndLight, Ask($"(function () {{ var ink = theGridsInk('{kind}', {(faint ? "true" : "false")}); return ink.dark + ' ' + ink.light; }}())"));
    }

    [Fact]
    public void As_squares_it_is_a_light_line_beside_a_dark_one_across_the_whole_menu_every_step()
    {
        string body = Between(Editor, "function edDrawTheGrid() {", "\n}\n");
        string squares = Between(body, "if (arranging.gridAs === \"squares\") {", "        return;\n    }");

        AssertInOrder(squares,
            "pen.fillStyle = \"rgba(0, 0, 0, \" + ink.dark + \")\";",
            "pen.fillRect(x + 1, 0, 1, STAGE_HIGH);",
            "pen.fillRect(0, y + 1, STAGE_WIDE, 1);",
            "pen.fillStyle = \"rgba(255, 255, 255, \" + ink.light + \")\";",
            "pen.fillRect(x, 0, 1, STAGE_HIGH);",
            "pen.fillRect(0, y, STAGE_WIDE, 1);");
        Assert.Contains("var ink = theGridsInk(arranging.gridAs, arranging.gridFaint);", body, StringComparison.Ordinal);
    }

    private static void AssertInOrder(string text, params string[] each)
    {
        int from = 0;

        foreach (string one in each)
        {
            int at = text.IndexOf(one, from, StringComparison.Ordinal);
            Assert.True(at >= 0, $"`{one}` is not where it belongs, after what comes before it.");
            from = at + one.Length;
        }
    }

    [Fact]
    public void It_is_drawn_as_a_light_point_in_a_dark_ring_wherever_two_lines_cross()
    {
        string body = Between(Editor, "function edDrawTheGrid() {", "\n}\n");

        // Cleared first, every time, so turning it off leaves nothing, and
        // hidden while it is off.
        int cleared = body.IndexOf("pen.clearRect(0, 0, STAGE_WIDE, STAGE_HIGH);", StringComparison.Ordinal);
        int shown = body.IndexOf("grid.style.display = every > 0 ? \"block\" : \"none\";", StringComparison.Ordinal);
        int off = body.IndexOf("if (!(every > 0)) {\n        return;\n    }", StringComparison.Ordinal);
        Assert.True(cleared > 0 && shown > cleared && off > shown);

        // Every ring, and then every point, so no ring covers a point.
        int dark = body.LastIndexOf("pen.fillStyle = \"rgba(0, 0, 0, \" + ink.dark + \")\";", StringComparison.Ordinal);
        int ring = body.IndexOf("pen.fillRect(x - 1, y - 1, 3, 3);", StringComparison.Ordinal);
        int light = body.LastIndexOf("pen.fillStyle = \"rgba(255, 255, 255, \" + ink.light + \")\";", StringComparison.Ordinal);
        int point = body.IndexOf("pen.fillRect(x, y, 1, 1);", StringComparison.Ordinal);
        Assert.True(dark > off && ring > dark && light > ring && point > light);

        // To the far edges, which are lines of the grid too.
        Assert.Equal(4, body.Split("for (x = 0; x <= STAGE_WIDE; x += every) {").Length - 1);
        Assert.Equal(4, body.Split("for (y = 0; y <= STAGE_HIGH; y += every) {").Length - 1);
    }

    [Fact]
    public void It_is_drawn_on_the_menu_over_what_a_shaped_window_cuts_away_and_under_the_sheet_that_takes_the_presses()
    {
        string editor = Editor;
        string start = Between(editor, "function startArranging() {", "\n}\n");

        Assert.Contains("+ \"#edGrid { position: absolute; left: 0; top: 0; z-index: 45; display: none; }\"", start, StringComparison.Ordinal);
        Assert.Contains("+ \"#edOutside { position: absolute; left: 0; top: 0; z-index: 40; display: none; }\"", start, StringComparison.Ordinal);
        Assert.Contains("#edGlass { position: absolute; left: 0; top: 0; width: 760px; height: 480px; z-index: 50;", start, StringComparison.Ordinal);

        // A canvas of the menu's own pixels, on the menu, so it is drawn
        // bigger with it, put there before the sheet.
        string made = Between(start, "    grid = document.createElement(\"canvas\");", "stage.appendChild(grid);");
        Assert.Contains("grid.id = \"edGrid\";", made, StringComparison.Ordinal);
        Assert.Contains("grid.width = STAGE_WIDE;", made, StringComparison.Ordinal);
        Assert.Contains("grid.height = STAGE_HIGH;", made, StringComparison.Ordinal);
        Assert.True(start.IndexOf("stage.appendChild(grid);", StringComparison.Ordinal) < start.IndexOf("stage.appendChild(glass);", StringComparison.Ordinal));
    }

    [Fact]
    public void The_words_under_the_menu_say_Alt_frees_a_part_from_the_grid_only_while_there_is_one()
    {
        string say = Between(Editor, "function edSay(box, lines, others) {", "\n}\n");

        Assert.Contains(
            ": edMoves(part) ? \" &nbsp; &nbsp; Alt: no pull to \" + (arranging.grid > 0 ? \"the grid, to \" : \"\") + \"edges or to other parts.\"\n"
            + "                    + \" Shift with an arrow: ten at a time.\" : \"\");",
            say,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Nothing_of_the_grid_goes_into_the_design()
    {
        // How the menu is arranged, and not how it looks: the menu on the
        // disc knows nothing of it.
        Assert.DoesNotContain("grid", File.ReadAllText(TheMenusFiles.AsBuilt("design.js")), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("grid", File.ReadAllText(TheMenusFiles.AsBuilt("menu.js")), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("grid", Between(Editor, "function edDo(", "\n}\n"), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("design.grid", Editor, StringComparison.Ordinal);
        Assert.DoesNotContain("d.grid", Editor, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------- helpers

    private sealed record Move(int Dx, int Dy, int Left, int Top, string Across, string Down);

    /// <summary>
    /// A part of this size moved by every amount from far left to far
    /// right, and up and down with it, from 100,100.
    /// </summary>
    private Move[] Moves(int wide, int high, string others, int grid)
    {
        string box = "{ left: 100, top: 100, width: " + wide + ", height: " + high + " }";
        string asked = "(function () { var out = [], dx, dy, b; for (dx = -160; dx <= 700; dx += 1) { dy = Math.round(dx * 0.6) - 60;"
            + " b = aBoxMoved(" + box + ", dx, dy, true, " + others + ", " + grid + ");"
            + " out.push(dx + ',' + dy + ',' + b.left + ',' + b.top + ',' + b.across + ',' + b.down); } return out.join(' '); }())";

        return [.. Ask(asked).Split(' ').Select(each =>
        {
            string[] got = each.Split(',');
            return new Move(
                int.Parse(got[0], CultureInfo.InvariantCulture),
                int.Parse(got[1], CultureInfo.InvariantCulture),
                int.Parse(got[2], CultureInfo.InvariantCulture),
                int.Parse(got[3], CultureInfo.InvariantCulture),
                got[4],
                got[5]);
        })];
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n"
                + "    function shown(o) { var k, out = []; if (o === null) { return \"null\"; } if (typeof o !== \"object\") { return String(o); }\n"
                + "      if (o instanceof Array) { for (k = 0; k < o.length; k++) { out.push(shown(o[k])); } return \"[\" + out.join(\",\") + \"]\"; }\n"
                + "      for (k in o) { out.push(k + \":\" + shown(o[k])); } return \"{\" + out.join(\",\") + \"}\"; }\n"
                + "    WScript.Echo(" + expression + ");\n  </script>\n</job>\n",
            new UTF8Encoding(false));

        ProcessStartInfo how = new()
        {
            FileName = "cscript.exe",
            WorkingDirectory = _folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(job);

        using Process? running = Process.Start(how);
        Assert.NotNull(running);

        string output = WaitingForAScript.WhatItSaid(running, 60_000);

        Assert.True(running.ExitCode == 0, $"cscript failed for `{expression}`:\n{output}");

        return output.Trim();
    }
}
