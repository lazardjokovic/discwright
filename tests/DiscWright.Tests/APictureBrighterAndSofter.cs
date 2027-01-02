using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Platform;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// A picture added to a menu, and the background, made brighter or darker,
/// paler or stronger, or softer: xniwo, discwright#98, 30 December 2026.
/// </summary>
/// <remarks>
/// It is done twice, by the page while it is chosen and by DiscWright for the
/// disc, and the two are held to each other here, to the pixel.
/// </remarks>
public sealed class APictureBrighterAndSofter : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwsoft_" + Guid.NewGuid().ToString("N")[..8]);

    public APictureBrighterAndSofter()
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
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    // --------------------------------------------------------------- the sums

    [Fact]
    public void The_page_and_the_disc_change_every_pixel_alike()
    {
        const int Wide = 23, High = 17;
        (int Light, int Vivid, int Blur)[] changes =
            [(30, 100, 0), (-45, 100, 0), (100, 100, 0), (-100, 100, 0), (0, 0, 0), (0, 200, 0), (0, 70, 0), (0, 100, 1), (0, 100, 3), (0, 100, 20), (20, 140, 5), (-70, 30, 9)];

        foreach (bool solid in new[] { true, false })
        {
            Random any = new(4);
            int[] pixels = [.. Enumerable.Range(0, Wide * High).Select(_ => (any.Next(1 << 24)) | ((solid ? 255 : any.Next(4) * 85) << 24))];

            string given = string.Join(",", pixels.SelectMany(pixel => new[] { (pixel >> 16) & 255, (pixel >> 8) & 255, pixel & 255, (int)((uint)pixel >> 24) }));
            string[] page = Ask(
                $"(function () {{ var given = [{given}], changes = [{string.Join(",", changes.Select(c => $"[{c.Light},{c.Vivid},{c.Blur}]"))}], out = [], at, px, c;"
                    + " for (at = 0; at < changes.length; at++) { c = changes[at]; px = given.slice(0);"
                    + $" changeThePixels(px, {Wide}, {High}, howAPictureIsChanged(c[0], c[1], c[2]), howFarItIsSoftened(c[2], {Wide} / 40), howFarItIsSoftened(c[2], {High} / 12)); out.push(px.join(',')); }}"
                    + " return out.join('|'); }())").Split('|');

            for (int at = 0; at < changes.Length; at++)
            {
                (int light, int vivid, int blur) = changes[at];
                int[] ours = [.. pixels];

                PictureChange.Of(light, vivid, blur)!.Change(ours, Wide, High, 40, 12);

                string said = string.Join(",", ours.SelectMany(pixel => new[] { (pixel >> 16) & 255, (pixel >> 8) & 255, pixel & 255, (int)((uint)pixel >> 24) }));

                Assert.True(said == page[at], $"light {light}, vivid {vivid}, blur {blur}, solid {solid}: the page and the disc differ.");
                Assert.NotEqual(given, said);
            }
        }
    }

    [Theory]
    [InlineData(100, 100, 0, 0xFFFFFFFF)]
    [InlineData(-100, 100, 0, 0xFF000000)]
    // Its grey: 0.299 of 200, 0.587 of 120 and 0.114 of 60 is 137.
    [InlineData(0, 0, 0, 0xFF898989)]
    [InlineData(-50, 100, 0, 0xFF643C1E)]
    // One colour all over has nothing to soften.
    [InlineData(0, 100, 20, 0xFFC8783C)]
    public void Each_does_what_it_is_called(int light, int vivid, int blur, uint expected)
    {
        int[] pixels = [.. Enumerable.Repeat(unchecked((int)0xFFC8783C), 30 * 20)];

        PictureChange.Of(light, vivid, blur)!.Change(pixels, 30, 20, 30, 20);

        Assert.All(pixels, pixel => Assert.Equal(expected, (uint)pixel));
    }

    [Fact]
    public void Softened_an_edge_fades_and_what_nobody_saw_does_not_come_out()
    {
        // Red on nothing at all, and the nothing says green.
        int[] pixels = new int[60 * 20];

        for (int at = 0; at < pixels.Length; at++)
        {
            pixels[at] = unchecked((int)(at % 60 < 30 ? 0xFFFF0000 : 0x0000FF00));
        }

        new PictureChange(Blur: 6).Change(pixels, 60, 20, 60, 20);

        int[] across = [.. Enumerable.Range(0, 60).Select(at => (int)((uint)pixels[(10 * 60) + at] >> 24))];

        Assert.Equal(255, across[0]);
        Assert.Equal(0, across[59]);
        Assert.InRange(across[30], 90, 165);
        Assert.Equal(across.OrderByDescending(solid => solid), across);
        Assert.All(pixels, pixel => Assert.Equal(0, (pixel >> 8) & 255));
    }

    [Theory]
    [InlineData(0, 100, 0, false)]
    [InlineData(0, 100, 1, true)]
    [InlineData(-10, 100, 0, true)]
    [InlineData(0, 90, 0, true)]
    public void Nothing_is_asked_of_a_picture_left_as_it_is(int light, int vivid, int blur, bool changed)
    {
        Assert.Equal(changed, PictureChange.Of(light, vivid, blur) is not null);
        Assert.Equal(changed ? "changed" : "as it is", Ask($"howAPictureIsChanged({light}, {vivid}, {blur}) ? 'changed' : 'as it is'"));
        Assert.Equal("as it is", Ask("howAPictureIsChanged(undefined, undefined, undefined) ? 'changed' : 'as it is'"));
    }

    // --------------------------------------------------------------- the disc

    [Fact]
    public async Task A_disc_carries_each_changed_picture_as_it_is_seen_and_its_menu_is_told_nothing_of_it()
    {
        string plain = Halves("plain.png"), only = Halves("only.png");
        MenuDesign design = new(
            Pictures:
            [
                // The same file both times, however its name is written, and
                // on Linux it is the same file only when written the same.
                new(APath.IsFromLinux(plain) ? plain : plain.ToUpperInvariant(), 100, 0, 100, 70, Light: -100),
                new(plain, 0, 0, 100, 70),
                new(only, 200, 0, 100, 70, Vivid: 0),
                new(plain, 300, 0, 100, 70, Blur: 10),
            ],
            BackgroundBlur: 4);

        BuildContext context = Context(design);
        await new CopyTheDesignStep(File.Exists, new WindowsImages()).Run(context, CancellationToken.None);

        string menu = context.On("AUTORUN");
        Assert.Equal(
            ["1.png", "changed1.png", "changed3.png", "changed4.png"],
            Directory.GetFiles(Path.Combine(menu, "design")).Select(Path.GetFileName).Order(StringComparer.Ordinal));

        MenuDesign carried = design.AsADiscCarriesIt();
        Assert.Equal(["design/changed1.png", "design/1.png", "design/changed3.png", "design/changed4.png"], carried.PicturesOrNone.Select(picture => picture.File));
        Assert.All(carried.PicturesOrNone, picture => Assert.Null(picture.Change));
        Assert.Null(carried.BackgroundChange);
        Assert.DoesNotContain("vivid", carried.Written(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("blur", carried.Written(), StringComparison.OrdinalIgnoreCase);

        Assert.Equal(Color.Red.ToArgb(), At(Path.Combine(menu, "design", "1.png"), 10, 10));
        Assert.Equal(Color.Black.ToArgb(), At(Path.Combine(menu, "design", "changed1.png"), 10, 10));
        Assert.Equal(Color.FromArgb(76, 76, 76).ToArgb(), At(Path.Combine(menu, "design", "changed3.png"), 10, 10));

        Color edge = Color.FromArgb(At(Path.Combine(menu, "design", "changed4.png"), 100, 70));
        Assert.True(edge.R > 60 && edge.B > 60, $"The edge is as sharp as it was: {edge}.");
    }

    [Fact]
    public void A_design_with_nothing_changed_names_its_files_as_it_always_did()
    {
        MenuDesign design = new(Border: "b.png", Pictures: [new("one.png", 0, 0, 10, 10), new("two.png", 0, 0, 10, 10)]);

        Assert.Equal(["b.png", "one.png", "two.png"], design.FilesAsTheyAre);
        Assert.Empty(design.NamesOfTheChanged());
        Assert.Equal(["design/2.png", "design/3.png"], design.AsADiscCarriesIt().PicturesOrNone.Select(picture => picture.File));
    }

    [Fact]
    public void Every_picture_of_one_that_moves_is_changed()
    {
        string source = Path.Combine(_folder, "moves.gif"), made = Path.Combine(_folder, "made.gif");
        System.Windows.Media.Imaging.GifBitmapEncoder encoder = new();

        for (int at = 0; at < 3; at++)
        {
            byte[] pixels = [.. Enumerable.Range(0, 20 * 10).SelectMany(_ => new byte[] { (byte)(at * 100), 200, 90, 255 })];
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(
                System.Windows.Media.Imaging.BitmapSource.Create(20, 10, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, pixels, 80)));
        }

        using (FileStream file = File.Create(source))
        {
            encoder.Save(file);
        }

        IImages images = new WindowsImages();
        Assert.True(images.WriteAgain(source, made, new PictureChange(Light: -100), 20, 10));

        using Image drawn = Image.FromFile(made);
        Assert.Equal(3, drawn.GetFrameCount(FrameDimension.Time));

        for (int at = 0; at < 3; at++)
        {
            drawn.SelectActiveFrame(FrameDimension.Time, at);
            using Bitmap frame = new(drawn);
            Assert.Equal(Color.Black.ToArgb(), frame.GetPixel(5, 5).ToArgb());
        }
    }

    [Theory]
    [InlineData(760, 480)]
    [InlineData(1520, 960)]
    public void The_background_is_changed_for_the_disc_and_as_soft_in_its_sharper_copy(int wide, int high)
    {
        string source = Halves("behind.png"), made = Path.Combine(_folder, "made.png");
        IImages images = new WindowsImages();

        images.WriteBackground(source, made, wide, high, BackgroundFit.Fill, null, BackgroundFlip.None, new PictureChange(Light: -50, Blur: 20));

        double times = wide / 760.0;
        Assert.Equal(Color.FromArgb(128, 0, 0).ToArgb(), At(made, (int)(40 * times), (int)(200 * times)));

        // As far from the edge, in the menu's pixels, it is as mixed.
        Color near = Color.FromArgb(At(made, (int)(370 * times), (int)(240 * times)));
        // One pass of three is 21 wide: ten pixels off the edge is 83 hundredths of the way.
        Assert.InRange(near.R, 98, 112);
        Assert.InRange(near.B, 16, 30);
    }

    [Fact]
    public void Each_picture_of_a_background_that_moves_is_changed()
    {
        string source = Halves("moves.png");
        IImages images = new WindowsImages();

        images.WriteMovingBackground(
            source, [new KeptPicture(0, 100)], at => Path.Combine(_folder, $"frame{at}.jpg"), 760, 480,
            BackgroundFit.Fill, null, BackgroundFlip.None, new PictureChange(Light: -100));

        string made = Assert.Single(Directory.GetFiles(_folder, "frame*.jpg"));
        Color there = Color.FromArgb(At(made, 40, 40));
        Assert.True(there.R < 4 && there.G < 4 && there.B < 4, there.ToString());
    }

    [Theory]
    [InlineData(false, "-20 80 3")]
    // The page that arranges is given it as it is, and changes it itself.
    [InlineData(true, "nothing")]
    public async Task The_artwork_step_changes_what_a_disc_gets_and_not_what_is_arranged(bool toArrange, string expected)
    {
        ImagesThatRemember images = new();
        BuildContext context = Context(
            new MenuDesign(BackgroundLight: -20, BackgroundVivid: 80, BackgroundBlur: 3), new DiscArtwork(null, Halves("behind.png")));

        await new CopyTheArtworkStep(images, null, whole: toArrange).Run(context, CancellationToken.None);

        Assert.NotEmpty(images.Changes);
        Assert.All(images.Changes, change => Assert.Equal(expected, change is null ? "nothing" : $"{change.Light} {change.Vivid} {change.Blur}"));
    }

    [Fact]
    public void Room_is_kept_for_what_is_written_twice()
    {
        DiscProject with = Context(new MenuDesign(Pictures: [new("a.png", 0, 0, 10, 10, Blur: 2)])).Project;
        DiscProject without = Context(new MenuDesign(Pictures: [new("a.png", 0, 0, 10, 10)])).Project;

        Assert.Equal(2000, DiscOverhead.For(with, _ => 1000) - DiscOverhead.For(without, _ => 1000));
    }

    // --------------------------------------------------------------- the page

    [Theory]
    [InlineData("picture.light", "10 20 0 | -100 100")]
    [InlineData("background.backgroundLight", "10 20 0 | -100 100")]
    [InlineData("picture.vivid", "110 120 100 | 0 200")]
    [InlineData("background.backgroundVivid", "110 120 100 | 0 200")]
    [InlineData("picture.blur", "1 2 0 | 0 20")]
    [InlineData("background.backgroundBlur", "1 2 0 | 0 20")]
    public void Its_steps_begin_from_as_it_is_and_go_no_further_than_they_may(string id, string expected)
    {
        int by = id.EndsWith("lur", StringComparison.Ordinal) ? 1 : 10;

        Assert.Equal(
            expected,
            Ask("(function () { var out = [], at; DISC = { games: [{}], look: {}, design: theDesignOf({ design: { pictures: [{ file: 'C:/a.png', left: 0, top: 0, width: 50, height: 50 }] } }, true) }; arranging.part = '" + (id.StartsWith('p') ? "picture0" : "background") + "';"
                + " edDo = function (change) { change(theDesign()); DISC.design = theDesignOf(DISC, true); }; function now() { var its = edValueOfEach('" + id + "'); out.push(its === '' ? edAsItComes('" + id + "') : its); }"
                + $" edStep('{id}', {by}); now(); edStep('{id}', {by}); now(); edReset('{id}'); now(); out.push('|');"
                + $" for (at = 0; at < 40; at++) {{ edStep('{id}', -{by}); }} now(); for (at = 0; at < 60; at++) {{ edStep('{id}', {by}); }} now(); return out.join(' '); }}())",
                "var document = {}, window = {}, screen = {}, picturesAreOn = '', ARRANGING = true, DISC = {};"));
    }

    [Fact]
    public void A_saturation_of_nothing_can_be_put_back()
    {
        // 0 is a number somebody chose, and not a number nobody chose.
        Assert.Equal(
            "live grey",
            Ask("(function () { var out = [], at, vivid = [0, 100]; for (at = 0; at < 2; at++) { DISC = { design: { pictures: [], backgroundVivid: vivid[at] } }; out.push(edResetEach('background.backgroundVivid').indexOf('edB off') < 0 ? 'live' : 'grey'); } return out.join(' '); }())",
                "var document = {}, window = {}, screen = {}, picturesAreOn = '', ARRANGING = true, DISC = {};"));
    }

    [Fact]
    public void A_picture_is_changed_once_and_again_only_where_it_would_differ()
    {
        Assert.Equal(
            "waits, asked again 1 | waits, asked again 2 | made 1 | the same made 1 | pulled wider made 1 | much wider made 2 | brighter made 3 | missing as it is",
            Ask("(function () { var out = [], loading = [], later = [], made = 0, asked = 0, how = { light: 0, vivid: 100, blur: 6 };"
                + " Image = function () { loading.push(this); }; window.setTimeout = function (does) { later.push(does); }; theAddressOfAChanged = function () { made++; return 'made ' + made; };"
                + " function again() { asked++; } function ask(wide, h, name) { return aPictureAsChanged(name || 'a.png', h || how, { wide: wide, high: wide }, false, again); } function settle() { while (later.length) { later.shift()(); } }"
                + " out.push(ask(400) === '' ? 'waits' : 'NOT'); loading[0].naturalWidth = loading[0].naturalHeight = 400; loading[0].onload(); out[0] += ', asked again ' + asked;"
                + " out.push(ask(400) === '' ? 'waits' : 'NOT'); settle(); out[1] += ', asked again ' + asked; out.push(ask(400)); out.push('the same ' + ask(400)); out.push('pulled wider ' + ask(401));"
                + " ask(100); settle(); out.push('much wider ' + ask(100)); ask(400, { light: 10, vivid: 100, blur: 0 }); settle(); out.push('brighter ' + ask(400, { light: 10, vivid: 100, blur: 0 }));"
                + " ask(50, how, 'gone.png'); loading[1].onerror(); out.push('missing ' + (ask(50, how, 'gone.png') === 'gone.png' ? 'as it is' : 'NOT')); return out.join(' | '); }())",
                "var document = {}, window = {}, screen = {}, Image;"));
    }

    [Theory]
    [InlineData(4000, 2000, false, false, "1920 960")]
    [InlineData(4000, 2000, true, false, "960 480")]
    [InlineData(300, 200, true, false, "300 200")]
    // What is shown at the size it has may not be made another.
    [InlineData(4000, 2000, true, true, "4000 2000")]
    public void It_is_changed_at_no_more_than_can_be_seen(int wide, int high, bool soft, bool asItIs, string expected)
    {
        Assert.Equal(
            expected,
            Ask($"(function () {{ var size = howBigItIsChangedAt({wide}, {high}, {(soft ? "true" : "false")}, {(asItIs ? "true" : "false")}); return size.wide + ' ' + size.high; }}())"));
    }

    [Fact]
    public void A_picture_that_moves_says_that_it_holds_still_while_it_is_changed()
    {
        Assert.Contains("edNow", Ask("edTheChangeSays(true)"), StringComparison.Ordinal);
        Assert.DoesNotContain("edNow", Ask("edTheChangeSays(false)"), StringComparison.Ordinal);
    }

    // ------------------------------------------------------------------ asking

    private string Halves(string name)
    {
        string path = Path.Combine(_folder, name);

        using Bitmap halves = new(200, 140);
        using (Graphics drawing = Graphics.FromImage(halves))
        {
            drawing.Clear(Color.Blue);
            drawing.FillRectangle(Brushes.Red, 0, 0, 100, 140);
        }

        halves.Save(path);
        return path;
    }

    private static int At(string file, int x, int y)
    {
        using Bitmap drawn = new(file);

        return drawn.GetPixel(x, y).ToArgb();
    }

    private BuildContext Context(MenuDesign design, DiscArtwork? artwork = null)
    {
        PlannedDisc disc = new(1, [], 0);

        return new BuildContext(
            new DiscProject("HARBOUR", [], new DiscOptions() with { Design = design }, artwork),
            new DiscLayout([disc], 1_000_000, false),
            disc,
            Path.Combine(_folder, "stage"),
            new WindowsStageWriter());
    }

    private sealed class ImagesThatRemember : IImages
    {
        public List<PictureChange?> Changes { get; } = [];

        public ImageFacts Read(string path) => new(true, 1920, 1080, null);

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null) =>
            Changes.Add(null);

        void IImages.WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped, PictureChange? change) =>
            Changes.Add(change);
    }

    private string Ask(string expression, string first = "")
    {
        string script = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            script,
            "<job><script language=\"JScript\">" + first + "</script><script language=\"JScript\" src=\"menu.js\"/><script language=\"JScript\" src=\"design.js\"/><script language=\"JScript\" src=\"editor.js\"/><script language=\"JScript\">\n"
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
