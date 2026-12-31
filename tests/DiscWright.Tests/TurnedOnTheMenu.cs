using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Text.Json;
using DiscWright.Core;
using DiscWright.Menu;
using DiscWright.Platform;
using DiscWright.ViewModels;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The heading and the background turned on the page a menu is arranged in,
/// as an added picture always could be. The background is turned twice, by
/// the page while it is arranged and by DiscWright for the disc, and the two
/// are held to each other here.
/// </summary>
public sealed class TurnedOnTheMenu : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwturn_" + Guid.NewGuid().ToString("N")[..8]);

    public TurnedOnTheMenu()
    {
        Directory.CreateDirectory(_folder);

        foreach (string file in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(TheMenusFiles.AsBuilt(file), Path.Combine(_folder, file));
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
        catch (UnauthorizedAccessException)
        {
        }
    }

    // ---------------------------------------------------------- the background

    /// <summary>
    /// Every point of the menu shows the same point of the picture on the
    /// page as on the disc, and there is picture under all of them.
    /// </summary>
    [Fact]
    public void The_page_and_the_disc_turn_a_background_alike_and_it_reaches_every_corner()
    {
        (int Wide, int High)[] pictures = [(760, 480), (1920, 1080), (600, 1800), (3000, 500), (512, 512)];
        int[] turns = [0, 1, 45, 90, 137, 180, 270, 359];
        (double Across, double Down, double Zoom)[] framings = [(0.5, 0.5, 1), (0, 1, 1), (0.2, 0.9, 2.5), (1, 0, 4)];
        (int X, int Y)[] points = [(0, 0), (760, 0), (0, 480), (760, 480), (380, 240), (100, 400)];

        string cases = string.Join(",", from picture in pictures from turn in turns from framing in framings select string.Create(CultureInfo.InvariantCulture, $"[{picture.Wide},{picture.High},{turn},{framing.Across},{framing.Down},{framing.Zoom}]"));

        string[] page = Ask(
            $"(function () {{ var cases = [{cases}], points = [{string.Join(",", points.Select(p => $"[{p.X},{p.Y}]"))}], out = [], i, p, c, scale, sits, at;"
                + " for (i = 0; i < cases.length; i++) { c = cases[i]; scale = Math.max(760 / c[0], 480 / c[1]); sits = whereTheBackgroundSits({ width: c[0] * scale, height: c[1] * scale }, aFraming(c[3], c[4], c[5], c[2]));"
                + " for (p = 0; p < points.length; p++) { at = aPointUnderTheTurn(c[2], points[p][0], points[p][1]); out.push(((at.x - sits.left) / sits.width).toFixed(5) + ' ' + ((at.y - sits.top) / sits.height).toFixed(5)); } }"
                + " return out.join('|'); }())").Split('|');

        int next = 0;

        foreach ((int wide, int high) in pictures)
        {
            foreach (int turn in turns)
            {
                foreach ((double across, double down, double zoom) in framings)
                {
                    KeptPart kept = new(across, down, zoom, turn);
                    Kept part = kept.In(wide, high, 760, 480);
                    (double roomWide, double roomHigh) = kept.TheRoomItTakes(760, 480);
                    double back = -turn * Math.PI / 180;

                    foreach ((int x, int y) in points)
                    {
                        double overX = x - 380, overY = y - 240;
                        double inX = (roomWide / 2) + (overX * Math.Cos(back)) - (overY * Math.Sin(back));
                        double inY = (roomHigh / 2) + (overX * Math.Sin(back)) + (overY * Math.Cos(back));
                        double u = (part.X + (inX / roomWide * part.Width)) / wide, v = (part.Y + (inY / roomHigh * part.Height)) / high;

                        double[] said = [.. page[next++].Split(' ').Select(each => double.Parse(each, CultureInfo.InvariantCulture))];
                        string which = $"{wide} by {high} turned {turn}, {across} {down} {zoom}, at {x}, {y}";

                        Assert.True(Math.Abs(said[0] - u) < 0.0001 && Math.Abs(said[1] - v) < 0.0001, $"{which}: the page {said[0]} {said[1]}, the disc {u} {v}");
                        Assert.True(u > -0.0001 && u < 1.0001 && v > -0.0001 && v < 1.0001, $"{which}: no picture there, {u} {v}");
                    }
                }
            }
        }
    }

    [Theory]
    // A quarter to the right puts the picture's left side at the top.
    [InlineData(90, 380, 60, "red")]
    [InlineData(90, 380, 420, "blue")]
    [InlineData(270, 380, 60, "blue")]
    [InlineData(180, 60, 240, "blue")]
    [InlineData(180, 700, 240, "red")]
    [InlineData(45, 200, 60, "red")]
    [InlineData(45, 560, 420, "blue")]
    public void On_the_disc_it_is_turned_clockwise_and_solid_to_its_corners(int turned, int x, int y, string colour)
    {
        string picture = Path.Combine(_folder, "halves.png"), made = Path.Combine(_folder, "made.png");

        using (Bitmap halves = new(1000, 700))
        {
            using (Graphics drawing = Graphics.FromImage(halves))
            {
                drawing.Clear(Color.Blue);
                drawing.FillRectangle(Brushes.Red, 0, 0, 500, 700);
            }

            halves.Save(picture);
        }

        new WindowsImages().WriteBackground(picture, made, 760, 480, BackgroundFit.Fill, new KeptPart(Turned: turned));

        using Bitmap drawn = new(made);
        Color there = drawn.GetPixel(x, y);

        Assert.Equal((760, 480), (drawn.Width, drawn.Height));
        Assert.Equal(colour, there.R > 200 && there.B < 50 ? "red" : there.B > 200 && there.R < 50 ? "blue" : there.ToString());

        for (int at = 0; at < 760; at++)
        {
            Assert.True(drawn.GetPixel(at, 0).A == 255 && drawn.GetPixel(at, 479).A == 255, $"See-through {at} along.");
        }

        for (int at = 0; at < 480; at++)
        {
            Assert.True(drawn.GetPixel(0, at).A == 255 && drawn.GetPixel(759, at).A == 255, $"See-through {at} down.");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(200)]
    public void It_follows_the_hand_and_zooms_where_the_pointer_is(int turned)
    {
        // The point of the picture under the hand is still under it after the
        // drag, and the one under the pointer still there after the zoom.
        const string Under = "function under(k, x, y) { var s = whereTheBackgroundSits(w, k), at = aPointUnderTheTurn(k.turned, x, y); return ((at.x - s.left) / s.width).toFixed(4) + ',' + ((at.y - s.top) / s.height).toFixed(4); }";

        string[] said = Ask($"(function () {{ var w = {{ width: 900, height: 480 }}, k = aFraming(0.5, 0.5, 2, {turned}), moved, zoomed; {Under}"
            + " moved = theBackgroundDragged(w, k, 40, -25); zoomed = theBackgroundZoomedAt(w, k, 1.4, 300, 200);"
            + " return [under(k, 300, 200), under(moved, 340, 175), under(zoomed, 300, 200), moved.turned || 0, zoomed.turned || 0].join(' '); }())").Split(' ');

        Assert.Equal(said[0], said[1]);
        Assert.Equal(said[0], said[2]);
        Assert.Equal([turned.ToString(CultureInfo.InvariantCulture), turned.ToString(CultureInfo.InvariantCulture)], said[3..]);

        // And in the window's own small frame, a drag of the same part of it.
        KeptPart before = new(0.5, 0.5, 2, turned), after = before.Dragged(40 / 760.0, -25 / 480.0, 1800, 960, 760, 480);
        (double beforeX, double beforeY) = Under2(before, 300, 200);
        (double afterX, double afterY) = Under2(after, 340, 175);

        Assert.Equal(beforeX, afterX, 0.01);
        Assert.Equal(beforeY, afterY, 0.01);

        static (double X, double Y) Under2(KeptPart kept, int x, int y)
        {
            Kept part = kept.In(1800, 960, 760, 480);
            (double wide, double high) = kept.TheRoomItTakes(760, 480);
            double back = -kept.Turned * Math.PI / 180, overX = x - 380, overY = y - 240;

            return (part.X + (((wide / 2) + (overX * Math.Cos(back)) - (overY * Math.Sin(back))) / wide * part.Width),
                part.Y + (((high / 2) + (overX * Math.Sin(back)) + (overY * Math.Cos(back))) / high * part.Height));
        }
    }

    [Theory]
    [InlineData("90", 90)]
    [InlineData("-90", 270)]
    [InlineData("725", 5)]
    [InlineData("0", 0)]
    [InlineData("\"90\"", 0)]
    [InlineData("1e300", 0)]
    [InlineData("null", 0)]
    public void What_a_file_says_of_the_turn_is_whole_degrees_once_round_or_none(string said, int turned)
    {
        Assert.Equal(turned, TheBackgroundWhole.FramedIn("{ \"backgroundKept\": { \"zoom\": 2, \"turned\": " + said + " } }")?.Turned);
    }

    [Fact]
    public void The_turn_is_kept_by_the_page_the_look_and_the_window_and_one_that_is_upright_says_nothing_of_it()
    {
        KeptPart turned = new(0.25, 0.5, 1.5, 90), upright = turned with { Turned = 0 };

        Assert.Equal("{ \"across\": 0.25, \"down\": 0.5, \"zoom\": 1.5, \"turned\": 90 }", TheBackgroundWhole.AsText(turned));
        Assert.Equal("{ \"across\": 0.25, \"down\": 0.5, \"zoom\": 1.5 }", TheBackgroundWhole.AsText(upright));
        Assert.Equal(turned, TheBackgroundWhole.FramedIn("{ \"backgroundKept\": " + TheBackgroundWhole.AsText(turned) + " }"));

        // Turned and nothing else is not the middle, or it would be dropped.
        Assert.False(new KeptPart(Turned: 180).IsTheMiddle);
        Assert.True(new KeptPart(Turned: 360).IsTheMiddle);

        Assert.Equal("undefined 90 0.5,0.5,1", Ask("[typeof aFraming(0.5, 0.5, 1, 360).turned, aFraming(0.5, 0.5, 1, -270).turned, (function (k) { return [k.across, k.down, k.zoom]; }(aFraming(0.5, 0.5, 1)))].join(' ')"));
    }

    [Fact]
    public void The_small_frame_in_the_window_shows_it_turned_as_much()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);

        Assert.Equal(0, screen.Artwork.HowFarTheBackgroundIsTurned);
        Assert.Equal(new Kept(0, 0, 1, 1), screen.Artwork.WhereThatLiesInTheFrame);
    }

    // ------------------------------------------------------------- the heading

    [Fact]
    public void The_heading_is_turned_on_both_screens_and_a_menu_without_a_turn_has_no_rule_of_it()
    {
        Assert.Equal(
            "#discName, #gameName { -ms-transform: rotate(270deg); transform: rotate(270deg); }\n",
            Ask("theRulesTheButtonsWear(theDesignOf({ design: { headingTurned: -90 } }, true))"));
        Assert.Equal(string.Empty, Ask("theRulesTheButtonsWear(theDesignOf({ design: { headingTurned: 360 } }, true))"));
    }

    [Fact]
    public void Its_turn_is_written_as_a_newer_menu_and_a_games_screen_can_have_its_own()
    {
        const string Both = "{ \"format\": 6, \"headingTurned\": 15, \"onAGame\": { \"headingTurned\": 90 } }";

        MenuDesign design = MenuDesign.Read(Both)!;

        Assert.Equal((15, 90), (design.HeadingTurned, design.OnAGame!.HeadingTurned));
        Assert.Equal(6, design.TheFormatItNeeds);
        Assert.Equal(6, (design with { HeadingTurned = 0 }).TheFormatItNeeds);
        Assert.Equal(design, MenuDesign.Read(design.Written()));

        Assert.Equal(
            "6 15 90 | 6 90",
            Ask($"(function () {{ var one = whatAFileSays(theDesignWritten(theDesignOf({{ design: {Both} }}, true))), two = whatAFileSays(theDesignWritten(theDesignOf({{ design: {{ onAGame: {{ headingTurned: 90 }} }} }}, true)));"
                + " return [one.format, one.headingTurned, one.onAGame.headingTurned].join(' ') + ' | ' + [two.format, two.onAGame.headingTurned].join(' '); }())"));
    }

    [Theory]
    // Upright, the corner of its box is on it and just under it is not.
    [InlineData(0, 102, 102, true)]
    [InlineData(0, 200, 150, false)]
    // On its side, it is where it is seen: 20 wide and 200 tall round (200, 110).
    [InlineData(90, 102, 102, false)]
    [InlineData(90, 205, 200, true)]
    [InlineData(90, 215, 110, false)]
    [InlineData(45, 260, 170, true)]
    [InlineData(45, 260, 50, false)]
    public void A_turned_heading_is_taken_hold_of_where_it_is_seen(int turned, int x, int y, bool on)
    {
        Assert.Equal(on ? "true" : "false", Ask($"isInTurned({{ left: 100, top: 100, width: 200, height: 20 }}, {turned}, {x}, {y})"));
    }

    [Fact]
    public void The_handle_turns_the_heading_and_a_picture_and_nothing_else()
    {
        Assert.Equal(
            "headingTurned turned none none none",
            Ask("(function () { var parts = ['heading', 'picture0', 'picture4', 'panel', 'background'], out = [], at, it; DISC = { design: { pictures: [{}] } }; for (at = 0; at < parts.length; at++) { it = edWhatIsTurned(parts[at]); out.push(it ? it.name : 'none'); } return out.join(' '); }())"));
    }

    [Fact]
    public void Turned_by_its_tools_or_by_hand_each_is_one_step_to_undo()
    {
        Assert.Equal(
            "90 0 45 | 270 12 | 90 | undefined",
            Ask("(function () { var out = [], boxes = {}; edDraw = edDrawChosen = edSay = edSave = edDrawTools = wearTheDesign = edDrawLines = function () {}; el = function (id) { return boxes[id]; };"
                + " DISC = { games: [{}], look: {}, design: theDesignOf({ design: {} }, true), backgroundWhole: { width: 760, height: 480, across: 0.5, down: 0.5, zoom: 1, softPast: 1 } }; arranging.drawnInTheLook = edTheLookDrawn(); DESIGN = DISC.design;"
                + " edTurnTheHeading(90); out.push(theDesign().headingTurned); edUndo(); out.push(theDesign().headingTurned || 0); boxes.headingTurned = { value: '405' }; edTyped('headingTurned'); out.push(theDesign().headingTurned);"
                + " var back = []; edTurnTheBackground(-90); back.push(edBackgroundKept().turned); boxes['background.turned'] = { value: '12' }; edTyped('background.turned'); back.push(edBackgroundKept().turned);"
                + " window = { event: { altKey: false } }; edTurnThePartInHand({ part: 'heading', box: { left: 100, top: 100, width: 200, height: 20 } }, { x: 300, y: 111 }); var hand = theDesign().headingTurned;"
                + " edTurnThePartInHand({ part: 'heading', box: { left: 100, top: 100, width: 200, height: 20 } }, { x: 200, y: 20 });"
                + " return out.join(' ') + ' | ' + back.join(' ') + ' | ' + hand + ' | ' + typeof theDesign().headingTurned; }())"));
    }

    // ------------------------------------------------------------------ asking

    private string Ask(string expression)
    {
        string script = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            script,
            "<job><script language=\"JScript\" src=\"menu.js\"/><script language=\"JScript\" src=\"design.js\"/><script language=\"JScript\" src=\"editor.js\"/><script language=\"JScript\">\n"
                + "WScript.StdOut.Write(String(" + expression + "));\n</script></job>",
            Encoding.Unicode);

        using Process asking = Process.Start(new ProcessStartInfo("cscript.exe", ["//nologo", script]) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true })!;
        string said = asking.StandardOutput.ReadToEnd();
        string wrong = asking.StandardError.ReadToEnd();
        asking.WaitForExit();

        Assert.True(wrong.Length == 0 && asking.ExitCode == 0, wrong + said);

        return said;
    }
}
