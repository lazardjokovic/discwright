using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.Menu;
using DiscWright.Platform;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// A menu whose parts somebody arranged: what a design may hold, what a disc
/// carries of it, and what only the page it is arranged in has.
/// </summary>
/// <remarks>
/// The prototype of December 2026. The rules of the page are in menu.js and
/// the rules of arranging in editor.js, and both run here under cscript. That
/// the page then draws what they say, and that a window really takes the
/// shape of its border, was watched on a clean Windows 11 under the real
/// mshta, not proved here.
/// </remarks>
public sealed class ArrangingTheMenu : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwarrange_" + Guid.NewGuid().ToString("N")[..8]);

    public ArrangingTheMenu()
    {
        Directory.CreateDirectory(_folder);
        File.Copy(Repository.File("src", "DiscWright.Menu", "menu.js"), Path.Combine(_folder, "menu.js"));
        File.Copy(Repository.File("src", "DiscWright.Menu", "design.js"), Path.Combine(_folder, "design.js"));
        File.Copy(Repository.File("src", "DiscWright.Menu", "editor.js"), Path.Combine(_folder, "editor.js"));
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

    // ------------------------------------------------- what a design may hold

    [Fact]
    public void A_design_read_from_a_file_is_kept_on_the_stage()
    {
        // A design is the first thing in a project somebody may have
        // downloaded, so nothing in it is taken as it comes.
        MenuDesign? read = MenuDesign.Read("""
            {
              "border": "border.png",
              "shaped": true,
              "panel": { "left": -50, "top": 900, "width": 10, "height": 9999, "colour": "red", "opacity": 400 },
              "buttons": { "height": 5, "gap": 99, "align": "sideways", "colour": "#abcdef", "opacity": -3, "edge": "none" },
              "corner": { "left": 5000, "top": -5, "column": true },
              "windowButtons": { "left": 5000, "top": 5000 },
              "pictures": [ { "file": "logo.png", "left": 700, "top": 2, "width": 300, "height": 40.4 }, { "left": 1 } ]
            }
            """);

        Assert.NotNull(read);
        Assert.Equal(new DesignPanel(0, 0, 150, 480, DesignPanel.TheColourItComesIn, 100), read.Panel);
        Assert.Equal(24, read.Buttons!.Height);
        Assert.Equal(30, read.Buttons.Gap);
        Assert.Equal(DesignAlign.Left, read.Buttons.Align);
        Assert.Equal(0, read.Buttons.Opacity);
        Assert.Null(read.Buttons.Edge);
        Assert.Equal(new DesignCorner(730, 0, true), read.Corner);
        Assert.Equal(new DesignPlace(708, 457), read.WindowButtons);
        Assert.Equal([new DesignPicture("logo.png", 460, 2, 300, 40)], read.PicturesOrNone);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a design")]
    [InlineData("[1, 2, 3]")]
    [InlineData("{ \"format\": 1 }")]
    [InlineData("{ \"shaped\": true }")]
    public void What_is_not_a_design_or_arranges_nothing_is_no_design(string text)
    {
        // Nothing rather than a refusal: a design is decoration, and nothing
        // is how a project nobody arranged stays the project it was.
        Assert.Null(MenuDesign.Read(text));
    }

    [Fact]
    public void A_file_whose_name_would_end_the_pages_quotes_is_dropped()
    {
        MenuDesign? read = MenuDesign.Read("""{ "border": "a\"b.png", "pictures": [ { "file": "ok.png" }, { "file": "<x>.png" } ] }""");

        Assert.NotNull(read);
        Assert.Null(read.Border);
        Assert.Equal("ok.png", Assert.Single(read.PicturesOrNone).File);
    }

    [Fact]
    public void A_design_written_and_read_again_is_the_same_design()
    {
        MenuDesign design = EverythingArranged(@"C:\art\border.png", @"C:\art\button.png", @"C:\art\lit.png", @"C:\art\logo.jpg");

        Assert.Equal(design, MenuDesign.Read(design.Written()));

        // And two that hold the same pictures are equal, which the compiler's
        // own comparison of two lists would deny.
        Assert.Equal(design, design with { Pictures = [.. design.PicturesOrNone] });
        Assert.NotEqual(design, design with { Pictures = [new DesignPicture(@"C:\art\logo.jpg", 1, 1, 100, 100)] });
    }

    [Fact]
    public void A_disc_calls_each_file_by_a_number_and_its_own_kind()
    {
        MenuDesign design = EverythingArranged(@"C:\art\My Border.PNG", @"C:\art\button.png", @"C:\art\lit.gif", @"C:\art\logo.jpg");

        // The lit picture is also placed as a picture: one file, one number.
        design = design with { Pictures = [.. design.PicturesOrNone, new DesignPicture(@"C:\ART\LIT.gif", 0, 0, 50, 50)] };

        MenuDesign carried = design.AsADiscCarriesIt();

        Assert.Equal(4, design.Files.Count);
        Assert.Equal("design/1.png", carried.Border);
        Assert.Equal("design/2.png", carried.Buttons!.Picture);
        Assert.Equal("design/3.gif", carried.Buttons.PictureLit);
        Assert.Equal(["design/4.jpg", "design/3.gif"], carried.PicturesOrNone.Select(picture => picture.File));
    }

    // ------------------------------------------------------- what a project keeps

    [Fact]
    public void A_project_saved_and_opened_again_has_the_menu_as_it_was_arranged()
    {
        MenuDesign design = EverythingArranged(@"C:\art\border.png", @"C:\art\button.png", @"C:\art\lit.png", @"C:\art\logo.jpg");

        string saved = TheProjectAsJson.Of(
            AProjectWith(design, noFrame: true), "2.0.7+test", "DVD5", @"C:\out", DateTimeOffset.UnixEpoch);

        OpenedProject opened = Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value;

        // Every picture where it is on this machine, as the background is kept.
        Assert.Equal(design, opened.Options.Design);
    }

    [Fact]
    public void A_project_nobody_arranged_says_nothing_about_a_design()
    {
        string saved = TheProjectAsJson.Of(
            AProjectWith(null, noFrame: true), "2.0.7+test", "DVD5", @"C:\out", DateTimeOffset.UnixEpoch);

        // Not a word of it, so the file is the file every version before wrote.
        Assert.DoesNotContain("MenuDesign", saved, StringComparison.Ordinal);
        Assert.Null(Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(saved)).Value.Options.Design);
    }

    [Fact]
    public void A_design_in_a_project_file_is_tidied_like_one_downloaded()
    {
        string saved = TheProjectAsJson.Of(
            AProjectWith(new MenuDesign(Panel: new DesignPanel(100, 50, 300, 200)), noFrame: true),
            "2.0.7+test", "DVD5", @"C:\out", DateTimeOffset.UnixEpoch);

        // Somebody edits the file by hand, or somebody else made it.
        string meddled = saved.Replace("\"left\": 100", "\"left\": 99999", StringComparison.Ordinal);

        Assert.NotEqual(saved, meddled);

        Assert.Equal(
            new DesignPanel(460, 50, 300, 200),
            Assert.IsType<Outcome<OpenedProject>.Ok>(AProjectFile.Read(meddled)).Value.Options.Design!.Panel);
    }

    [Fact]
    public void The_room_a_disc_has_counts_the_designs_pictures()
    {
        MenuDesign design = new(Border: @"C:\art\border.png", Pictures: [new DesignPicture(@"C:\art\logo.png", 0, 0, 50, 50)]);

        long with = DiscOverhead.For(AProjectWith(design, noFrame: true), _ => 1_000_000);
        long without = DiscOverhead.For(AProjectWith(null, noFrame: true), _ => 1_000_000);

        Assert.Equal(2_000_000, with - without);
    }

    // ------------------------------------------------------ what a disc carries

    [Fact]
    public async Task A_disc_carries_the_design_and_its_pictures_and_nothing_to_arrange_with()
    {
        string border = APicture("border.png", 11), button = APicture("button.png", 22), logo = APicture("logo.jpg", 33);

        MenuDesign design = new(
            Border: border,
            Shaped: true,
            Panel: new DesignPanel(100, 50, 300, 200),
            Buttons: new DesignButtons(Picture: button),
            Pictures: [new DesignPicture(logo, 10, 20, 100, 50)]);

        string disc = await ADiscWith(design, noFrame: true);
        string menu = Path.Combine(disc, "AUTORUN");
        string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

        // The same pictures, pixel for pixel where the kind keeps every pixel.
        Assert.Equal(ThePixelsOf(border), ThePixelsOf(Path.Combine(menu, "design", "1.png")));
        Assert.Equal(ThePixelsOf(button), ThePixelsOf(Path.Combine(menu, "design", "2.png")));
        Assert.Equal(ThePixelsOf(logo).Length, ThePixelsOf(Path.Combine(menu, "design", "3.jpg")).Length);

        Assert.Contains("    design: {border: \"design/1.png\", shaped: true, panel: {left: 100, top: 50, width: 300, height: 200,", page, StringComparison.Ordinal);
        Assert.Contains("file: \"design/3.jpg\", left: 10, top: 20, width: 100, height: 50", page, StringComparison.Ordinal);

        // Nothing of where the pictures came from on somebody's machine.
        Assert.DoesNotContain(_folder.Replace(@"\", @"\\", StringComparison.Ordinal), page, StringComparison.OrdinalIgnoreCase);

        // What cuts the window to its border's outline, because it asked.
        Assert.Equal(MenuWriter.WhatShapesTheWindow(), File.ReadAllBytes(Path.Combine(menu, "shape.exe")));

        // What draws a design, because this disc has one.
        Assert.Equal(MenuWriter.TheScriptOfADesign(), File.ReadAllText(Path.Combine(menu, "design.js")));
        Assert.Contains("<script language=\"JScript\" src=\"design.js\"></script>", page, StringComparison.Ordinal);

        // And a disc's menu is not for changing.
        Assert.False(File.Exists(Path.Combine(menu, "editor.js")));
        Assert.False(File.Exists(Path.Combine(menu, MenuWriter.ThePageThatArranges)));
        Assert.False(File.Exists(Path.Combine(menu, MenuDesign.FileName)));
        Assert.DoesNotContain("arranging: true", page, StringComparison.Ordinal);
        Assert.DoesNotContain("src=\"editor.js\"", page, StringComparison.Ordinal);
        Assert.DoesNotMatch(MenuWriter.PlaceholderPattern, page);
    }

    [Fact]
    public void What_shapes_the_window_says_it_knows_about_a_screen_set_larger()
    {
        // On a screen set to 150 percent, a program that does not say so is
        // told the menu's window is two thirds its size, and the menu was cut
        // to its top left corner. The call is in what a disc carries, not only
        // in the source kept beside it.
        Assert.True(Holds(MenuWriter.WhatShapesTheWindow(), System.Text.Encoding.ASCII.GetBytes("SetProcessDPIAware")));
    }

    [Fact]
    public async Task Every_disc_of_a_set_carries_the_design()
    {
        // A menu arranged once is the menu of the whole set: somebody who puts
        // disc 2 in first must not meet the plain menu there, or a border's
        // name with no picture behind it.
        string border = APicture("border.png", 11), button = APicture("button.png", 22), logo = APicture("logo.jpg", 33);

        MenuDesign design = new(
            Border: border,
            Shaped: true,
            Panel: new DesignPanel(100, 50, 300, 200),
            Buttons: new DesignButtons(Picture: button),
            Pictures: [new DesignPicture(logo, 10, 20, 100, 50)]);

        string game = Path.Combine(_folder, "long game");
        Directory.CreateDirectory(game);

        ListedFile[] files =
        [
            new("setup_a_long_game.exe", 4000), new("setup_a_long_game-1.bin", 4000), new("setup_a_long_game-2.bin", 4000)
        ];

        foreach (ListedFile file in files)
        {
            File.WriteAllBytes(Path.Combine(game, file.Name), new byte[file.Bytes]);
        }

        DiscProject project = new(
            "A LONG GAME",
            [new GameFolder(game, GameKind.GogInstaller, "A Long Game", "A Long Game", files[0], files, [], null)],
            new DiscOptions(Look: new MenuLook(NoFrame: true).OrNothingWhenPlain(), Design: design, CutFiles: false));

        DiscBuilder builder = new(
            new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher(),
            "2.0.7+test", () => DateTimeOffset.UnixEpoch);

        // Room for the menu, its design and one of the three files, so three discs.
        long room = DiscOverhead.For(project, path => new FileInfo(path).Length) + 5000;

        Outcome<BuiltDiscs> built = await builder.Build(
            project, new Medium("TEST", "a test disc", room),
            Path.Combine(_folder, "set"), null, CancellationToken.None);

        IReadOnlyList<BuiltDisc> discs = Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value.Discs;

        Assert.Equal(3, discs.Count);

        foreach (BuiltDisc disc in discs)
        {
            string menu = Path.Combine(disc.Folder, "AUTORUN");
            string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

            Assert.Equal(ThePixelsOf(border), ThePixelsOf(Path.Combine(menu, "design", "1.png")));
            Assert.Equal(ThePixelsOf(button), ThePixelsOf(Path.Combine(menu, "design", "2.png")));
            Assert.True(File.Exists(Path.Combine(menu, "design", "3.jpg")));
            Assert.Contains("    design: {border: \"design/1.png\", shaped: true, panel: {left: 100, top: 50, width: 300, height: 200,", page, StringComparison.Ordinal);
            Assert.Equal(MenuWriter.WhatShapesTheWindow(), File.ReadAllBytes(Path.Combine(menu, "shape.exe")));
            Assert.Equal(MenuWriter.TheScriptOfADesign(), File.ReadAllText(Path.Combine(menu, "design.js")));
            Assert.False(File.Exists(Path.Combine(menu, "editor.js")));
        }
    }

    [Fact]
    public async Task A_disc_nobody_arranged_has_nothing_of_any_of_this()
    {
        string disc = await ADiscWith(null, noFrame: true);
        string menu = Path.Combine(disc, "AUTORUN");
        string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

        Assert.False(Directory.Exists(Path.Combine(menu, "design")));
        Assert.False(File.Exists(Path.Combine(menu, "shape.exe")));
        Assert.False(File.Exists(Path.Combine(menu, "editor.js")));
        Assert.False(File.Exists(Path.Combine(menu, "design.js")));
        Assert.DoesNotContain("src=\"design.js\"", page, StringComparison.Ordinal);
        Assert.DoesNotContain("    design: ", page, StringComparison.Ordinal);
        Assert.DoesNotContain("arranging: true", page, StringComparison.Ordinal);
        Assert.DoesNotMatch(MenuWriter.PlaceholderPattern, page);
    }

    [Fact]
    public async Task A_menu_with_a_frame_is_not_given_what_shapes_a_window()
    {
        // Only a window with no frame can be cut to a shape: with one, the
        // frame would be cut through.
        string disc = await ADiscWith(new MenuDesign(Border: APicture("border.png", 11), Shaped: true), noFrame: false);

        Assert.True(File.Exists(Path.Combine(disc, "AUTORUN", "design", "1.png")));
        Assert.False(File.Exists(Path.Combine(disc, "AUTORUN", "shape.exe")));
    }

    [Fact]
    public async Task A_picture_that_has_gone_is_left_out_and_the_disc_is_still_made()
    {
        string border = APicture("border.png", 11);

        string disc = await ADiscWith(
            new MenuDesign(Border: border, Pictures: [new DesignPicture(Path.Combine(_folder, "gone.png"), 0, 0, 50, 50)]),
            noFrame: true);

        Assert.True(File.Exists(Path.Combine(disc, "AUTORUN", "design", "1.png")));
        Assert.False(File.Exists(Path.Combine(disc, "AUTORUN", "design", "2.png")));
        Assert.True(File.Exists(Path.Combine(disc, "AUTORUN", "menu.hta")));
    }

    // ------------------------------------------- each small button, on its own

    private const string TheIconsOf = "theDesignOf({ design: { icons: ";

    [Fact]
    public void A_small_button_keeps_a_picture_a_size_and_a_place_and_nothing_else()
    {
        // Lit, off and a size are faces of a picture: with none, nothing.
        Assert.Equal("null", Ask("shown(" + TheIconsOf + "{ sound: { pictureLit: 'C:/a/lit.png', pictureOff: 'C:/a/off.png', size: 40 } } } }, true).icons)"));

        Assert.Equal(
            "{sound:{picture:C:/a/s.png,pictureLit:C:/a/lit.png,pictureOff:C:/a/off.png,size:40}}",
            Ask("shown(" + TheIconsOf + "{ sound: { picture: 'C:/a/s.png', pictureLit: 'C:/a/lit.png', pictureOff: 'C:/a/off.png', size: 40 } } } }, true).icons)"));

        Assert.Equal(
            "16 64 0",
            Ask("(function () { function s(v) { return " + TheIconsOf + "{ close: { picture: 'C:/a/x.png', size: v } } } }, true).icons.close.size; } return s(5) + ' ' + s(500) + ' ' + s('big'); }())"));
    }

    [Fact]
    public void A_small_button_sits_apart_only_with_both_numbers_and_never_off_the_stage()
    {
        // One of the row is 30 across, one of the window's 24, and one with a picture as big as it was made.
        Assert.Equal(
            "{check:{picture:,pictureLit:,pictureOff:,size:0,left:730,top:0},close:{picture:,pictureLit:,pictureOff:,size:0,left:736,top:456}}",
            Ask("shown(" + TheIconsOf + "{ check: { left: 9999, top: -5 }, close: { left: 9999, top: 9999 } } } }, true).icons)"));

        Assert.Equal(
            "696 416",
            Ask("(function () { var i = " + TheIconsOf + "{ open: { picture: 'C:/a/o.png', size: 64, left: 9999, top: 9999 } } } }, true).icons.open; return i.left + ' ' + i.top; }())"));

        Assert.Equal("null", Ask("shown(" + TheIconsOf + "{ check: { left: 40 }, sound: { top: 9 }, open: { left: '5', top: '6' } } } }, true).icons)"));

        Assert.Equal(
            "true false false false",
            Ask("(function () { var d = " + TheIconsOf + "{ check: { left: 5, top: 5 }, sound: { picture: 'C:/a.png' } } } }, true);"
                + " return anIconSitsApart(d, 'sums') + ' ' + anIconSitsApart(d, 'mute') + ' ' + anIconSitsApart(d, 'shut') + ' ' + anIconSitsApart(null, 'sums'); }())"));
    }

    [Fact]
    public void A_design_names_only_the_small_buttons_a_menu_has_and_on_a_disc_only_its_own_files()
    {
        Assert.Equal("null", Ask("shown(" + TheIconsOf + "{ rocket: { picture: 'C:/a/r.png' }, sound: 'loud', check: null, close: 7 } } }, true).icons)"));
        Assert.Equal("null", Ask("shown(" + TheIconsOf + "'all of them' } }, true).icons)"));

        Assert.Equal(
            "{close:{picture:design/9.png,pictureLit:,pictureOff:,size:0}}",
            Ask("shown(" + TheIconsOf + "{ sound: { picture: 'C:/a/s.png' }, check: { picture: '../../x.png' }, close: { picture: 'design/9.png', pictureLit: 'C:/lit.png' } } } }, false).icons)"));
    }

    [Fact]
    public void A_design_tidied_twice_is_the_same_design()
    {
        // The page hands what it tidied back in after every number typed.
        Assert.Equal(
            "same",
            Ask("(function () { var once = theDesignOf({ design: { border: 'C:/b.png', panel: { left: 1, top: 2, width: 200, height: 300 },"
                + " icons: { sound: { picture: 'C:/s.png', pictureOff: 'C:/o.png', size: 40, left: 100, top: 200 }, close: { left: 9, top: 9 }, open: { picture: 'C:/unsized.png' } },"
                + " heading: { left: 30, top: 40, width: 300 }, actions: { left: 50, top: 400, width: 130, row: true } } }, true);"
                + " var twice = theDesignOf({ design: once }, true); return shown(once) === shown(twice) ? 'same' : shown(once) + ' / ' + shown(twice); }())"));
    }

    [Fact]
    public void A_small_button_with_a_picture_wears_it_in_every_state_the_page_puts_it_in()
    {
        string rules = Ask(
            "theRulesTheIconsWear(" + TheIconsOf + "{ sound: { picture: 'design/5.png', pictureLit: 'design/6.png', pictureOff: 'design/7.png', size: 40 },"
            + " close: { picture: 'design/8.png' }, check: { left: 5, top: 5 } } } }, false)).replace(/\\n/g, ' | ')");

        // Every state by name, because each has a rule of the page's own that
        // would paint over the picture: the cross goes red under the pointer.
        Assert.Contains(
            "#mute, #mute:hover, #mute[data-keys], #mute.off, #mute.busy, #mute.dead { background: url(\"design/5.png\") no-repeat center center;"
            + " background-size: 100% 100%; border: 0 none; box-shadow: none; text-indent: -999px; overflow: hidden; width: 40px; height: 40px; }",
            rules,
            StringComparison.Ordinal);
        Assert.Contains("#shut, #shut:hover, #shut[data-keys], #shut.off, #shut.busy, #shut.dead { background: url(\"design/8.png\")", rules, StringComparison.Ordinal);
        Assert.Contains("width: 24px; height: 24px;", rules, StringComparison.Ordinal);

        const string Lit = "#mute:hover, #mute[data-keys] { background-image: url(\"design/6.png\"); }";
        const string Off = "#mute.off, #mute.off:hover, #mute.off[data-keys] { background-image: url(\"design/7.png\"); }";

        // Off after lit, so the pointer over a button that is off does not light it.
        Assert.Contains(Lit, rules, StringComparison.Ordinal);
        Assert.True(rules.IndexOf(Off, StringComparison.Ordinal) > rules.IndexOf(Lit, StringComparison.Ordinal));

        // No picture for off is the same picture, fainter. No lit one is no rule for it.
        Assert.Contains("#shut.off { opacity: 0.45; }", rules, StringComparison.Ordinal);
        Assert.DoesNotContain("#shut:hover, #shut[data-keys] { background-image", rules, StringComparison.Ordinal);

        // One that only moved wears nothing new.
        Assert.DoesNotContain("#sums", rules, StringComparison.Ordinal);

        Assert.Equal(string.Empty, Ask("theRulesTheIconsWear(null) + theRulesTheIconsWear(theDesignOf({ design: {} }, true))"));
    }

    // ------------------------- the heading and what sits under the list, apart

    [Fact]
    public void The_heading_and_what_sits_under_the_list_are_kept_on_the_stage()
    {
        Assert.Equal(
            "{left:680,top:0,width:80} {left:360,top:450,width:400,row:false}",
            Ask("(function () { var d = theDesignOf({ design: { heading: { left: 9999, top: -4, width: 10 }, actions: { left: 700, top: 9999, width: 9999, row: 1 } } }, true);"
                + " return shown(d.heading) + ' ' + shown(d.actions); }())"));

        Assert.Equal("null null", Ask("(function () { var d = theDesignOf({ design: { heading: 'top', actions: 4 } }, true); return shown(d.heading) + ' ' + shown(d.actions); }())"));
    }

    [Fact]
    public void What_sits_apart_is_placed_from_the_panels_corner_and_a_row_runs_along()
    {
        const string Apart = "theDesignOf({ design: { buttons: { gap: 6 }, heading: { left: 300, top: 40, width: 200 }, actions: { left: 20, top: 400, width: 120, row: ROW } } }, true)";

        string along = Ask("theRulesOfWhatSitsApart(" + Apart.Replace("ROW", "true", StringComparison.Ordinal) + ", { left: 500, top: 10 }).replace(/\\n/g, ' | ')");

        // They stay inside the panel in the page, so a screen that hides
        // takes its heading with it; where they are drawn is anywhere.
        Assert.Contains("h1 { position: absolute; left: -200px; top: 30px; width: 200px; margin: 0; }", along, StringComparison.Ordinal);
        Assert.Contains("#chooserBelow, #gameBelow { position: absolute; left: -480px; top: 390px; width: 760px; }", along, StringComparison.Ordinal);
        Assert.Contains("#chooserBelow .btn, #gameBelow .btn { float: left; width: 120px; margin-right: 6px; box-sizing: border-box; }", along, StringComparison.Ordinal);

        string down = Ask("theRulesOfWhatSitsApart(" + Apart.Replace("ROW", "false", StringComparison.Ordinal) + ", { left: 500, top: 10 }).replace(/\\n/g, ' | ')");

        Assert.Contains("#chooserBelow, #gameBelow { position: absolute; left: -480px; top: 390px; width: 120px; }", down, StringComparison.Ordinal);
        Assert.DoesNotContain("float", down, StringComparison.Ordinal);

        Assert.Equal(
            "true false false",
            Ask("theActionsSitApart({ actions: { left: 1 } }) + ' ' + theActionsSitApart({}) + ' ' + theActionsSitApart(null)"));
        Assert.Equal(string.Empty, Ask("theRulesOfWhatSitsApart(null, { left: 0, top: 0 }) + theRulesOfWhatSitsApart(theDesignOf({ design: {} }, true), { left: 0, top: 0 })"));
    }

    [Fact]
    public void The_page_asks_about_what_sits_apart_only_when_there_is_a_design()
    {
        string page = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "menu.hta.template"));

        // A disc nobody arranged has no design.js: neither question may be asked there.
        Assert.Contains("!(DESIGNED && anIconSitsApart(DESIGN, CORNER_BUTTONS[i]))", page, StringComparison.Ordinal);
        Assert.Contains("return DESIGNED && theActionsSitApart(DESIGN) ? 0 : below.offsetHeight + theGapUnderAButtonHere();", page, StringComparison.Ordinal);
    }

    // -------------------------------------------------- Exit, on its own

    [Fact]
    public void Exit_on_its_own_is_kept_on_the_stage()
    {
        Assert.Equal(
            "{left:700,top:450,width:60}",
            Ask("shown(theDesignOf({ design: { exit: { left: 9999, top: 9999, width: 5 } } }, true).exit)"));
        Assert.Equal(
            "{left:360,top:0,width:400}",
            Ask("shown(theDesignOf({ design: { exit: { left: 500, top: -9, width: 9999 } } }, true).exit)"));

        // Anything that is not a place is no place, and a design that says nothing has none.
        Assert.Equal("null null", Ask("shown(theDesignOf({ design: { exit: 'corner' } }, true).exit) + ' ' + shown(theDesignOf({ design: {} }, true).exit)"));
        Assert.Equal("true false false", Ask("theExitSitsApart({ exit: { left: 1 } }) + ' ' + theExitSitsApart({}) + ' ' + theExitSitsApart(null)"));
    }

    [Fact]
    public void Exit_is_placed_from_the_corner_of_what_holds_it()
    {
        // In the panel with the other three, that is the panel.
        Assert.Contains(
            "#chooserBelow #chooserExit, #gameBelow #gameExit { position: absolute; float: none; left: 100px; top: 420px; width: 110px; margin: 0; box-sizing: border-box; }",
            Ask("theRulesOfWhatSitsApart(theDesignOf({ design: { exit: { left: 600, top: 430, width: 110 } } }, true), { left: 500, top: 10 })"),
            StringComparison.Ordinal);

        // With the other three in a box of their own, it is that box: a
        // placed box is what its own buttons are measured from.
        string both = Ask(
            "theRulesOfWhatSitsApart(theDesignOf({ design: { exit: { left: 600, top: 430, width: 110 }, actions: { left: 20, top: 400, width: 120, row: true } } }, true),"
            + " { left: 500, top: 10 }).replace(/\\n/g, ' | ')");

        Assert.Contains("#gameBelow #gameExit { position: absolute; float: none; left: 580px; top: 30px; width: 110px;", both, StringComparison.Ordinal);

        // After the row's own rule, and with two names against its one and a
        // class, so a row does not make Exit one of its buttons again.
        Assert.True(
            both.IndexOf("#chooserBelow .btn, #gameBelow .btn { float: left;", StringComparison.Ordinal)
                < both.IndexOf("#chooserBelow #chooserExit", StringComparison.Ordinal));

        // Nothing is said of Exit when it was not moved.
        Assert.DoesNotContain(
            "Exit",
            Ask("theRulesOfWhatSitsApart(theDesignOf({ design: { actions: { left: 20, top: 400, width: 120 } } }, true), { left: 0, top: 0 })"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_and_the_arranging_know_Exit_may_have_left()
    {
        string page = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "menu.hta.template"));
        string editor = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "editor.js"));

        // With Exit gone and nothing else under a list, no gap is kept for it,
        // and a disc nobody arranged is not asked.
        Assert.Contains("if (DESIGNED && theExitSitsApart(DESIGN) && below.offsetHeight === 0) {", page, StringComparison.Ordinal);

        // The box of the other three is not stretched to wherever Exit went.
        Assert.Contains("if (!(theDesign().exit && (all[at].id === \"chooserExit\" || all[at].id === \"gameExit\"))) {", editor, StringComparison.Ordinal);

        // Exit answers for itself only on its own or already chosen, and is
        // chosen alone the two ways a small button is.
        Assert.Contains("if ((theDesign().exit || arranging.part === \"exit\") && isIn(edExit(), x, y)) { return \"exit\"; }", editor, StringComparison.Ordinal);
        Assert.Contains("if (held.already && held.part === \"actions\" && isIn(edExit(), held.x, held.y)) {", editor, StringComparison.Ordinal);
        Assert.Matches(@"function edPressedTwice\(\) \{[^}]*\} else if \(isIn\(edExit\(\), at\.x, at\.y\)\) \{\s*edChoose\(""exit""\);", editor);
    }

    [Fact]
    public async Task Where_Exit_was_put_goes_from_arranging_to_this_program_to_a_disc()
    {
        string saved = Ask("theDesignWritten(theDesignOf({ design: { exit: { left: 600, top: 430, width: 110 } } }, true)).replace(/\\s+/g, ' ')");
        MenuDesign expected = new(Exit: new DesignExit(600, 430, 110));

        Assert.Equal(expected, MenuDesign.Read(saved));
        Assert.Equal(expected, MenuDesign.Read(expected.Written()));
        Assert.NotEqual(expected, new MenuDesign(Exit: new DesignExit(600, 431, 110)));

        // Tidied here by the page's own numbers.
        Assert.Equal(new DesignExit(700, 450, 60), new MenuDesign(Exit: new DesignExit(9999, 9999, 5)).Tidied().Exit);
        Assert.Equal(new DesignExit(360, 0, 400), new MenuDesign(Exit: new DesignExit(500, -9, 9999)).Tidied().Exit);

        string disc = await ADiscWith(expected, noFrame: true);
        string page = File.ReadAllText(Path.Combine(disc, "AUTORUN", "menu.hta"));

        Assert.Contains("exit: {left: 600, top: 430, width: 110}", page, StringComparison.Ordinal);
        Assert.Contains("src=\"design.js\"", page, StringComparison.Ordinal);
    }

    [Fact]
    public void Two_quick_presses_on_a_small_button_choose_it_alone()
    {
        // This engine gives no word of a second press that follows the first
        // quickly, only that there were two. With nothing listening for that,
        // a row pressed twice in a hurry chose nothing: seen on the VM, where
        // the behaviour itself is proved. Here, only that somebody listens.
        string editor = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "editor.js"));

        Assert.Contains("glass.ondblclick = edPressedTwice;", editor, StringComparison.Ordinal);
        Assert.Matches(@"function edPressedTwice\(\) \{[^}]*edIconAt\(at\.x, at\.y\)[^}]*\{\s*edChoose\(""icon\."" \+ icon\.name\);", editor);
    }

    [Fact]
    public void What_arranging_saves_of_the_small_parts_is_what_this_program_reads()
    {
        string saved = Ask(
            "theDesignWritten(theDesignOf({ design: { icons: { sound: { picture: 'C:/art/s.png', pictureLit: 'C:/art/sl.png', pictureOff: 'C:/art/so.png', size: 36, left: 100, top: 200 },"
            + " close: { picture: 'C:/art/x.png' }, open: { left: 5, top: 6 } },"
            + " heading: { left: 30, top: 40, width: 300 }, actions: { left: 50, top: 400, width: 130, row: true } } }, true)).replace(/\\s+/g, ' ')");

        MenuDesign expected = new(
            Icons: new DesignIcons(
                Sound: new DesignIcon("C:/art/s.png", "C:/art/sl.png", "C:/art/so.png", 36, new DesignPlace(100, 200)),
                Open: new DesignIcon(Place: new DesignPlace(5, 6)),
                Close: new DesignIcon("C:/art/x.png")),
            Heading: new DesignHeading(30, 40, 300),
            Actions: new DesignActions(50, 400, 130, true));

        Assert.Equal(expected, MenuDesign.Read(saved));

        // And what this program writes of them, it reads back the same.
        Assert.Equal(expected, MenuDesign.Read(expected.Written()));
    }

    [Fact]
    public void This_program_tidies_the_small_parts_by_the_pages_own_rules()
    {
        MenuDesign tidy = new MenuDesign(
            Icons: new DesignIcons(
                Sound: new DesignIcon(null, "lit.png", "off.png", 40),
                Check: new DesignIcon("c.png", Size: 500, Place: new DesignPlace(9999, -3)),
                Close: new DesignIcon(Place: new DesignPlace(9999, 9999))),
            Heading: new DesignHeading(9999, -4, 10),
            Actions: new DesignActions(700, 9999, 9999, true)).Tidied();

        Assert.Equal(
            new DesignIcons(
                Check: new DesignIcon("c.png", null, null, 64, new DesignPlace(696, 0)),
                Close: new DesignIcon(Place: new DesignPlace(736, 456))),
            tidy.Icons);
        Assert.Equal(new DesignHeading(680, 0, 80), tidy.Heading);
        Assert.Equal(new DesignActions(360, 450, 400, true), tidy.Actions);

        // A place is both numbers or it is none, as the page has it.
        Assert.Null(MenuDesign.Read("""{"icons": {"sound": {"picture": "a.png", "left": 5}}}""")!.Icons!.Sound!.Place);
        Assert.Equal(new DesignPlace(5, 6), MenuDesign.Read("""{"icons": {"sound": {"left": 5, "top": 6}}}""")!.Icons!.Sound!.Place);

        // Small buttons that say nothing are no design at all.
        Assert.Null(new MenuDesign(Icons: new DesignIcons(Sound: new DesignIcon(), Close: new DesignIcon(null, "lit.png"))).Tidied().OrNothingWhenPlain());
    }

    [Fact]
    public void What_the_small_buttons_wear_is_numbered_after_everything_else()
    {
        // So a design from before they wore anything numbers its files as it did.
        MenuDesign design = new(
            Border: "b.png",
            Pictures: [new DesignPicture("p.png", 0, 0, 10, 10)],
            Icons: new DesignIcons(Sound: new DesignIcon("s.png", "sl.png", "so.png"), Close: new DesignIcon("x.png")));

        Assert.Equal(["b.png", "p.png", "s.png", "sl.png", "so.png", "x.png"], design.Files);

        MenuDesign carried = design.AsADiscCarriesIt();

        Assert.Equal(new DesignIcon("design/3.png", "design/4.png", "design/5.png"), carried.Icons!.Sound);
        Assert.Equal(new DesignIcon("design/6.png"), carried.Icons.Close);
    }

    [Fact]
    public async Task A_disc_carries_what_its_small_buttons_wear_and_where_each_part_was_put()
    {
        string disc = await ADiscWith(
            new MenuDesign(
                Icons: new DesignIcons(
                    Sound: new DesignIcon(APicture("s.png", 1), APicture("sl.png", 2), APicture("so.png", 3), 36, new DesignPlace(100, 200)),
                    Close: new DesignIcon(APicture("x.png", 4))),
                Heading: new DesignHeading(30, 40, 300),
                Actions: new DesignActions(50, 400, 130, true)),
            noFrame: true);

        string menu = Path.Combine(disc, "AUTORUN");
        string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

        Assert.Equal(["1.png", "2.png", "3.png", "4.png"], Directory.GetFiles(Path.Combine(menu, "design")).Select(Path.GetFileName).Order());

        Assert.Contains(
            "icons: {sound: {picture: \"design/1.png\", pictureLit: \"design/2.png\", pictureOff: \"design/3.png\", size: 36, left: 100, top: 200}, "
            + "close: {picture: \"design/4.png\", pictureLit: \"\", pictureOff: \"\", size: 0}}",
            page,
            StringComparison.Ordinal);
        Assert.Contains("heading: {left: 30, top: 40, width: 300}", page, StringComparison.Ordinal);
        Assert.Contains("actions: {left: 50, top: 400, width: 130, row: true}", page, StringComparison.Ordinal);
        Assert.Contains("src=\"design.js\"", page, StringComparison.Ordinal);
        Assert.Equal(ThePixelsOf(Path.Combine(_folder, "x.png")), ThePixelsOf(Path.Combine(menu, "design", "4.png")));
    }

    // ------------------------------- a disc's pictures are written by this program

    private static readonly byte[] SomethingHidden = Encoding.ASCII.GetBytes("MZ-THIS-RODE-ALONG-AFTER-THE-PICTURE");

    [Fact]
    public async Task What_rode_along_after_a_pictures_end_does_not_reach_the_disc()
    {
        // A picture from somebody else's part, with something that is not
        // picture after its last byte. Every viewer shows it as the picture.
        string border = APicture("border.png", 11);
        File.WriteAllBytes(border, [.. File.ReadAllBytes(border), .. SomethingHidden]);
        int[] asGiven = ThePixelsOf(border);

        string disc = await ADiscWith(new MenuDesign(Border: border), noFrame: true);
        string onTheDisc = Path.Combine(disc, "AUTORUN", "design", "1.png");

        Assert.True(Holds(File.ReadAllBytes(border), SomethingHidden));
        Assert.False(Holds(File.ReadAllBytes(onTheDisc), SomethingHidden));
        Assert.Equal(asGiven, ThePixelsOf(onTheDisc));
    }

    [Fact]
    public async Task A_note_written_into_a_picture_does_not_reach_the_disc()
    {
        // A text chunk, which a PNG may carry any number of, put in before
        // the chunk that ends it. The length and the check are not right for
        // it to be read as text, only for it to be carried.
        string border = APicture("border.png", 11);
        byte[] given = File.ReadAllBytes(border);
        byte[] note = [0, 0, 0, (byte)(5 + SomethingHidden.Length), .. "tEXt"u8, .. "note\0"u8, .. SomethingHidden, 0, 0, 0, 0];

        File.WriteAllBytes(border, [.. given[..^12], .. note, .. given[^12..]]);

        string disc = await ADiscWith(new MenuDesign(Border: border), noFrame: true);
        string onTheDisc = Path.Combine(disc, "AUTORUN", "design", "1.png");

        Assert.True(File.Exists(onTheDisc));
        Assert.False(Holds(File.ReadAllBytes(onTheDisc), SomethingHidden));
    }

    [Fact]
    public async Task Pixels_that_are_half_clear_are_the_same_on_the_disc()
    {
        // A border's edge is made of them, and the window is cut by them.
        string border = APicture("border.png", 200);
        string disc = await ADiscWith(new MenuDesign(Border: border, Shaped: true), noFrame: true);

        using System.Drawing.Bitmap written = new(Path.Combine(disc, "AUTORUN", "design", "1.png"));

        Assert.Equal(System.Drawing.Color.FromArgb(0, 0, 0, 0).ToArgb() >>> 24, written.GetPixel(0, 0).ToArgb() >>> 24);
        Assert.Equal(System.Drawing.Color.FromArgb(128, 200, 100, 200).ToArgb(), written.GetPixel(1, 0).ToArgb());
        Assert.Equal(System.Drawing.Color.FromArgb(3, 255, 1, 77).ToArgb(), written.GetPixel(2, 0).ToArgb());
    }

    [Theory]
    [InlineData("not-a-picture.png")]
    [InlineData("not-a-picture.jpg")]
    public async Task A_file_that_is_no_picture_is_left_out_and_the_disc_is_still_made(string name)
    {
        // A program, or a page, with a picture's name.
        string fake = Path.Combine(_folder, name);
        File.WriteAllBytes(fake, [.. "MZ"u8, .. Enumerable.Repeat((byte)0x90, 300)]);

        string real = APicture("real.png", 5);
        string disc = await ADiscWith(
            new MenuDesign(Border: fake, Pictures: [new DesignPicture(real, 0, 0, 50, 50)]), noFrame: true);
        string design = Path.Combine(disc, "AUTORUN", "design");

        Assert.Equal(["2.png"], Directory.GetFiles(design).Select(Path.GetFileName));
        Assert.True(File.Exists(Path.Combine(disc, "AUTORUN", "menu.hta")));
    }

    [Fact]
    public async Task A_picture_many_times_the_menus_size_is_left_out()
    {
        string wide = APicture("wide.png", 5, WindowsImages.MostAPictureOfADesignMeasures + 1, 2);
        string asWideAsMayBe = APicture("as-wide-as-may-be.png", 5, WindowsImages.MostAPictureOfADesignMeasures, 2);

        string disc = await ADiscWith(
            new MenuDesign(Border: wide, Pictures: [new DesignPicture(asWideAsMayBe, 0, 0, 50, 50)]), noFrame: true);

        Assert.Equal(["2.png"], Directory.GetFiles(Path.Combine(disc, "AUTORUN", "design")).Select(Path.GetFileName));
    }

    [Theory]
    [InlineData("a.png", new byte[] { 0x89, 0x50, 0x4E, 0x47 })]
    [InlineData("a.jpg", new byte[] { 0xFF, 0xD8, 0xFF })]
    [InlineData("a.gif", new byte[] { 0x47, 0x49, 0x46, 0x38 })]
    [InlineData("a.bmp", new byte[] { 0x42, 0x4D })]
    public async Task A_picture_on_a_disc_is_the_kind_its_name_says(string name, byte[] beginsWith)
    {
        string disc = await ADiscWith(new MenuDesign(Border: APicture(name, 9)), noFrame: true);
        string written = Assert.Single(Directory.GetFiles(Path.Combine(disc, "AUTORUN", "design")));

        Assert.Equal(Path.GetExtension(name), Path.GetExtension(written));
        Assert.Equal(beginsWith, File.ReadAllBytes(written)[..beginsWith.Length]);
    }

    [Fact]
    public async Task A_picture_of_one_kind_under_anothers_name_is_written_as_what_its_name_says()
    {
        // A PNG called .jpg: what the disc carries is a JPEG, so the name
        // on the disc is never a lie about what is in the file.
        string png = APicture("really.png", 9);
        string called = Path.Combine(_folder, "called.jpg");
        File.Copy(png, called);

        string disc = await ADiscWith(new MenuDesign(Border: called), noFrame: true);

        Assert.Equal(new byte[] { 0xFF, 0xD8, 0xFF }, File.ReadAllBytes(Path.Combine(disc, "AUTORUN", "design", "1.jpg"))[..3]);
    }

    [Fact]
    public void A_preview_is_given_the_same_pictures_a_disc_would_be()
    {
        string border = APicture("border.png", 11);
        File.WriteAllBytes(border, [.. File.ReadAllBytes(border), .. SomethingHidden]);

        string menu = APreviewWith(new MenuDesign(Border: border), toArrange: false);

        // The preview is opened by the same engine a disc's menu is.
        Assert.Contains("design: {border: \"design/1.png\"", File.ReadAllText(Path.Combine(menu, "menu.hta")), StringComparison.Ordinal);
        Assert.False(Holds(File.ReadAllBytes(Path.Combine(menu, "design", "1.png")), SomethingHidden));
    }

    // ------------------------------------------- the page a preview is arranged in

    [Fact]
    public void A_preview_to_arrange_has_a_second_page_with_what_arranges()
    {
        string border = APicture("border.png", 11);
        string menu = APreviewWith(new MenuDesign(Border: border, Shaped: true), toArrange: true);

        string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));
        string arranged = File.ReadAllText(Path.Combine(menu, MenuWriter.ThePageThatArranges));

        // The menu itself is the menu a disc would have.
        Assert.Contains("design: {border: \"design/1.png\"", page, StringComparison.Ordinal);
        Assert.DoesNotContain("src=\"editor.js\"", page, StringComparison.Ordinal);
        Assert.Contains("caption=\"no\"", page, StringComparison.Ordinal);

        // The page it is arranged in is a tool's window: a frame to move and
        // close it by, the script that arranges, and every picture named
        // where it is on this machine, which is what the project keeps.
        Assert.Contains("<script language=\"JScript\" src=\"editor.js\"></script>", arranged, StringComparison.Ordinal);
        Assert.Contains("    arranging: true,", arranged, StringComparison.Ordinal);
        Assert.Contains("caption=\"yes\"", arranged, StringComparison.Ordinal);
        Assert.Contains("design: {border: " + JScript.Literal(border), arranged, StringComparison.Ordinal);
        Assert.DoesNotMatch(MenuWriter.PlaceholderPattern, arranged);

        Assert.Equal(MenuWriter.TheScriptThatArranges(), File.ReadAllText(Path.Combine(menu, "editor.js")));
        Assert.True(File.Exists(Path.Combine(menu, "shape.exe")));
    }

    [Fact]
    public void A_preview_to_arrange_can_be_shaped_before_any_design_asks()
    {
        // Somebody starts from the menu as it comes, chooses a border, asks
        // for its shape and presses Try it: what shapes has to be there already.
        string menu = APreviewWith(null, toArrange: true);

        Assert.True(File.Exists(Path.Combine(menu, "shape.exe")));
        Assert.Contains("    arranging: true,", File.ReadAllText(Path.Combine(menu, MenuWriter.ThePageThatArranges)), StringComparison.Ordinal);

        // And the menu that Try it opens has what draws a design, though the
        // project had none when the preview was written: it reads what was
        // arranged a moment ago from beside it.
        Assert.True(File.Exists(Path.Combine(menu, "design.js")));
        Assert.Contains("src=\"design.js\"", File.ReadAllText(Path.Combine(menu, "menu.hta")), StringComparison.Ordinal);
    }

    [Fact]
    public void An_ordinary_preview_has_no_second_page()
    {
        string menu = APreviewWith(null, toArrange: false);

        Assert.True(File.Exists(Path.Combine(menu, "menu.hta")));
        Assert.False(File.Exists(Path.Combine(menu, MenuWriter.ThePageThatArranges)));
        Assert.False(File.Exists(Path.Combine(menu, "editor.js")));
        Assert.False(File.Exists(Path.Combine(menu, "shape.exe")));
        Assert.False(File.Exists(Path.Combine(menu, "design.js")));
        Assert.DoesNotContain("src=\"design.js\"", File.ReadAllText(Path.Combine(menu, "menu.hta")), StringComparison.Ordinal);
    }

    [Fact]
    public void What_arranges_is_plain_ascii_like_the_menu_it_arranges()
    {
        // The same engine reads it, in whatever codepage the machine has.
        Assert.DoesNotContain(MenuWriter.TheScriptThatArranges(), character => character > 126);
        Assert.DoesNotContain(MenuWriter.TheScriptOfADesign(), character => character > 126);
    }

    // ------------------------------------- a background that moves, under a design

    // The owner, 6 December 2026: "what about animated backgrounds, is it
    // tested with this new menu builder?" It was not: every menu arranged
    // until then had a still picture behind it. That the stage then really
    // changes picture under a border, on a game's screen and after Esc, was
    // watched under the real mshta (the lab's job-moving.ps1 and
    // job-moving-game.ps1), not proved here.

    [Fact]
    public async Task A_disc_somebody_arranged_still_carries_a_background_that_moves()
    {
        string moving = AGifThatMoves();
        string border = APicture("border.png", 11), button = APicture("button.png", 22), logo = APicture("logo.jpg", 33);

        string disc = await ADiscWith(EverythingArranged(border, button, button, logo), noFrame: true, background: moving);
        string menu = Path.Combine(disc, "AUTORUN");
        string page = File.ReadAllText(Path.Combine(menu, "menu.hta")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Every picture of the background, and the still one to be drawn on at once.
        Assert.True(File.Exists(Path.Combine(menu, "background.png")));
        Assert.True(File.Exists(Path.Combine(menu, "background-001.jpg")));
        Assert.True(File.Exists(Path.Combine(menu, "background-002.jpg")));
        Assert.Contains("    backdropPictures: [\"background-001.jpg\", \"background-002.jpg\"],\n", page, StringComparison.Ordinal);
        Assert.Contains("    backdropTimes: [200, 300],\n", page, StringComparison.Ordinal);

        // And all of the design, beside them.
        Assert.True(File.Exists(Path.Combine(menu, "design", "1.png")));
        Assert.True(File.Exists(Path.Combine(menu, "design.js")));
        Assert.Contains("    design: {border: \"design/1.png\", shaped: true,", page, StringComparison.Ordinal);
        Assert.Contains("<script language=\"JScript\" src=\"design.js\"></script>", page, StringComparison.Ordinal);

        // No picture of the one is taken for a picture of the other.
        Assert.Equal(2, Directory.GetFiles(menu, "background-*.jpg").Length);
        Assert.DoesNotContain(Directory.GetFiles(Path.Combine(menu, "design")), file => Path.GetFileName(file).StartsWith("background", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_page_a_menu_is_arranged_in_moves_as_the_menu_will()
    {
        string moving = AGifThatMoves();
        string border = APicture("border.png", 11);
        string menu = APreviewWith(new MenuDesign(Border: border, Shaped: true), toArrange: true, background: moving);

        Assert.True(File.Exists(Path.Combine(menu, "background-002.jpg")));

        foreach (string name in new[] { "menu.hta", MenuWriter.ThePageThatArranges })
        {
            string page = File.ReadAllText(Path.Combine(menu, name)).Replace("\r\n", "\n", StringComparison.Ordinal);
            string start = page[page.IndexOf("function start()", StringComparison.Ordinal)..];

            Assert.Contains("    backdropPictures: [\"background-001.jpg\", \"background-002.jpg\"],\n", page, StringComparison.Ordinal);
            Assert.Contains("startTheBackground();", start[..start.IndexOf("\n}\n", StringComparison.Ordinal)], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Nothing_of_a_design_changes_what_the_stage_wears()
    {
        // A background moves by the stage wearing one picture after another.
        // A design that dressed the stage as well, in a rule or by hand,
        // would cover the picture or stop it, on that disc only.
        string page = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "menu.hta.template"));

        Assert.Single(
            TheLinesThatAreNotComments(page),
            line => line.Text.Contains("getElementById(\"stage\").style.background", StringComparison.Ordinal));

        foreach (string script in new[] { MenuWriter.TheScriptOfADesign(), MenuWriter.TheScriptThatArranges() })
        {
            Assert.DoesNotContain(
                TheLinesThatAreNotComments(script),
                line => System.Text.RegularExpressions.Regex.IsMatch(line.Text, @"#stage|stage""?\)?\.style\.(background|cssText)|backdrop"));
        }

        // And the rules a design writes into the page say nothing of it,
        // with every part of a design that writes any.
        string rules = Ask(
            "(function () { var d = theDesignOf({ design: { border: 'b.png', headingAlign: 'center',"
            + " panel: { left: 100, top: 50, width: 300, height: 200, colour: '#102030', opacity: 40 },"
            + " buttons: { height: 44, gap: 6, picture: 'p.png', pictureLit: 'l.png' },"
            + " icons: { sound: { picture: 's.png', pictureLit: 't.png', pictureOff: 'o.png', size: 32 } },"
            + " exit: { left: 600, top: 430, width: 110 }, actions: { left: 20, top: 400, width: 120, row: true } } }, true);"
            + " return theRulesTheButtonsWear(d) + theRulesTheIconsWear(d) + theRulesOfWhatSitsApart(d, { left: 500, top: 10 }); }()).replace(/\\n/g, ' | ')");

        Assert.Contains("p.png", rules, StringComparison.Ordinal);
        Assert.Contains("s.png", rules, StringComparison.Ordinal);
        Assert.Contains("#gameExit", rules, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"#stage|\bbody\b|\bhtml\b", rules);
    }

    // ------------------------------------------- a design is kept to its own file

    /// <summary>Every function design.js declares.</summary>
    private static string[] WhatADesignsScriptDeclares() =>
        [.. System.Text.RegularExpressions.Regex.Matches(MenuWriter.TheScriptOfADesign(), @"(?m)^function (\w+)\(").Select(found => found.Groups[1].Value)];

    private static IEnumerable<(int Line, string Text)> TheLinesThatAreNotComments(string script) =>
        script.Split('\n').Select((text, at) => (at, text.TrimEnd('\r'))).Where(line => !line.Item2.TrimStart().StartsWith("//", StringComparison.Ordinal));

    [Fact]
    public void The_menus_own_script_asks_a_design_for_one_thing_and_only_when_there_is_one()
    {
        // menu.js is on every disc, design.js only on a disc somebody
        // arranged. Anything else of design.js called from menu.js is a
        // script error on every disc nobody arranged, which is nearly all.
        string[] declared = WhatADesignsScriptDeclares();
        Assert.Contains("wearTheDesign", declared);

        var asked = TheLinesThatAreNotComments(MenuWriter.MenuScript())
            .Where(line => declared.Any(name => System.Text.RegularExpressions.Regex.IsMatch(line.Text, @"\b" + name + @"\(")))
            .ToList();

        (int at, string text) = Assert.Single(asked);
        Assert.Contains("whereADesignPutsACornerButton(", text, StringComparison.Ordinal);

        string[] lines = MenuWriter.MenuScript().Split('\n');
        Assert.Contains("if (design && design.corner)", lines[at - 1], StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_asks_a_design_for_nothing_unless_its_script_was_read()
    {
        // The same for the page. Each line of it that calls into design.js
        // says DESIGNED itself or stands just inside an if that does.
        string[] declared = WhatADesignsScriptDeclares();
        string page = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "menu.hta.template"));
        string[] lines = page.Split('\n');

        var asked = TheLinesThatAreNotComments(page)
            .Where(line => declared.Any(name => System.Text.RegularExpressions.Regex.IsMatch(line.Text, @"\b" + name + @"\(")))
            .ToList();

        Assert.NotEmpty(asked);

        foreach ((int at, string text) in asked)
        {
            bool guarded = Enumerable.Range(Math.Max(0, at - 2), Math.Min(3, at + 1)).Any(near => lines[near].Contains("DESIGNED", StringComparison.Ordinal));

            Assert.True(guarded, $"line {at + 1} of the page calls into design.js with nothing saying DESIGNED: {text.Trim()}");
        }
    }

    [Fact]
    public void A_page_with_no_design_runs_without_the_designs_script()
    {
        // What the page works out before anything is drawn, run under cscript
        // with menu.js alone, as on a disc nobody arranged.
        string job = Path.Combine(_folder, "plain.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n"
                + "    var DISC = { look: {} }; var ARRANGING = false;\n"
                + "    var DESIGNED = typeof wearTheDesign === \"function\";\n"
                + "    var DESIGN = DESIGNED ? theDesignOf(DISC, true) : null;\n"
                + "    var SHAPED = DESIGNED && !ARRANGING && theWindowTakesTheBordersShape(DESIGN, DISC.look);\n"
                + "    var at = whereACornerButtonGoes(DISC.look, 0, 2, DESIGN);\n"
                + "    WScript.Echo(DESIGNED + \" \" + DESIGN + \" \" + SHAPED + \" \" + (typeof at.left));\n"
                + "  </script>\n</job>\n",
            new UTF8Encoding(false));

        ProcessStartInfo how = new() { FileName = "cscript.exe", WorkingDirectory = _folder, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(job);

        using Process? running = Process.Start(how);
        Assert.NotNull(running);

        string output = WaitingForAScript.WhatItSaid(running, 30_000);

        Assert.True(running.ExitCode == 0, output);
        Assert.Equal("false null false number", output.Trim());
    }

    // ------------------------------------------------------ the page's rules

    [Fact]
    public void The_page_tidies_a_design_again_and_takes_no_file_from_a_drive_on_a_disc()
    {
        string wild = @"{ design: { border: 'design/1.png', shaped: true, "
            + @"panel: { left: -50, top: 900, width: 10, height: 9999, colour: 'red', opacity: 400 }, "
            + @"pictures: [{ file: 'C:/x.png', left: 1, top: 2, width: 3, height: 4 }, { file: 'design/2.png', left: 700, top: 2, width: 300, height: 40 }] } }";

        Assert.Equal("null", Ask("shown(theDesignOf({}, false))"));

        Assert.Equal(
            "{border:design/1.png,shaped:true,panel:{left:0,top:0,width:150,height:480,colour:#060E11,opacity:100},"
            + "headingAlign:left,buttons:null,corner:null,windowButtons:null,icons:null,heading:null,actions:null,exit:null,"
            + "pictures:[{left:460,top:2,width:300,height:40,file:design/2.png}]}",
            Ask("shown(theDesignOf(" + wild + ", false))"));

        // The same file is taken while arranging, where pictures are still
        // where somebody keeps them.
        Assert.Contains("file:C:/x.png", Ask("shown(theDesignOf(" + wild + ", true))"), StringComparison.Ordinal);
    }

    [Fact]
    public void The_panel_sits_where_the_design_put_it_and_otherwise_where_it_always_did()
    {
        const string Look = "{ listOn: 'right', frame: 'none', buttonWidth: 196 }";

        Assert.Equal("{left:520,top:0,width:240,height:480}", Ask("shown(whereThePanelSits(null, " + Look + ", 240))"));
        Assert.Equal("{left:0,top:0,width:240,height:480}", Ask("shown(whereThePanelSits(null, { listOn: 'left' }, 240))"));

        Assert.Equal(
            "{left:100,top:50,width:300,height:200}",
            Ask("shown(whereThePanelSits({ panel: { left: 100, top: 50, width: 300, height: 200 } }, " + Look + ", 240))"));

        Assert.Equal("196 9 3", Ask("howWideAButtonIsIn(240) + ' ' + theGapUnderAButton(null) + ' ' + theGapUnderAButton({ buttons: { gap: 3 } })"));
    }

    [Fact]
    public void The_small_buttons_run_from_where_the_first_was_put()
    {
        Assert.Equal("{left:112,top:420}", Ask("shown(whereADesignPutsACornerButton({ corner: { left: 40, top: 420, column: false } }, 2, 3))"));
        Assert.Equal("{left:40,top:372}", Ask("shown(whereADesignPutsACornerButton({ corner: { left: 40, top: 300, column: true } }, 2, 3))"));
    }

    [Fact]
    public void Only_a_window_with_no_frame_and_a_border_takes_a_shape()
    {
        Assert.Equal(
            "true false false false",
            Ask("[theWindowTakesTheBordersShape({ border: 'b.png', shaped: true }, { frame: 'none' }), "
                + "theWindowTakesTheBordersShape({ border: 'b.png', shaped: true }, { frame: 'thin' }), "
                + "theWindowTakesTheBordersShape({ border: '', shaped: true }, { frame: 'none' }), "
                + "theWindowTakesTheBordersShape(null, { frame: 'none' })].join(' ')"));
    }

    // --------------------------------------------------- the rules of arranging

    [Fact]
    public void A_part_dragged_is_pulled_to_the_edges_and_the_middle_and_never_leaves_the_stage()
    {
        const string Box = "{ left: 100, top: 100, width: 240, height: 200 }";

        // 257 is three from the middle and 3 is three from the top: both pulled.
        Assert.Equal(
            "{left:260,top:0,width:240,height:200,across:380,down:0}",
            Ask("shown(aBoxMoved(" + Box + ", 157, -97, true))"));

        // With Alt held it goes exactly where it was put.
        Assert.Equal(
            "{left:257,top:3,width:240,height:200,across:null,down:null}",
            Ask("shown(aBoxMoved(" + Box + ", 157, -97, false))"));

        Assert.Equal(
            "{left:520,top:280,width:240,height:200,across:null,down:null}",
            Ask("shown(aBoxMoved(" + Box + ", 5000, 5000, true))"));
    }

    [Fact]
    public void A_part_stretched_keeps_its_far_edge_and_its_least_size()
    {
        const string Box = "{ left: 100, top: 100, width: 200, height: 100 }";

        // A picture by its corner keeps its shape.
        Assert.Equal("{left:100,top:100,width:220,height:110}", Ask("shown(aBoxStretched(" + Box + ", 'se', 50, 10, 8, 8, true))"));

        // The left edge pulled past the least width stops, and the right edge has not moved.
        Assert.Equal("150 300", Ask("(function () { var b = aBoxStretched(" + Box + ", 'w', 500, 0, 150, 8, false); return b.left + ' ' + (b.left + b.width); }())"));

        // The top edge pulled off the stage stops at the top.
        Assert.Equal("{left:100,top:0,width:200,height:200}", Ask("shown(aBoxStretched(" + Box + ", 'n', 0, -500, 8, 8, false))"));
    }

    // ------------------------------------------------ lining up with other parts

    /// <summary>A panel as a design draws one, for a part to be lined up with.</summary>
    private const string APanel = "{ left: 470, top: 60, width: 250, height: 380 }";

    /// <summary>Where a box of 120 by 40 at 100, 100 lands, and the lines that pulled it.</summary>
    private string Moved(int dx, int dy, string snapping, string others) =>
        Ask("(function () { var b = aBoxMoved({ left: 100, top: 100, width: 120, height: 40 }, " + dx + ", " + dy + ", " + snapping + ", " + others
            + "); return [b.left, b.top, b.across === null ? '-' : b.across, b.down === null ? '-' : b.down].join(' '); }())");

    /// <summary>Every line a box shares, one after another, as words.</summary>
    private string Lines(string box, string others, string sides = "undefined") =>
        Ask("(function () { var l = whatLinesUp(" + box + ", " + others + ", " + sides + "), out = [], i; for (i = 0; i < l.length; i++) { "
            + "out.push((l[i].across !== undefined ? 'across ' + l[i].across : 'down ' + l[i].down) + ' from ' + l[i].from + ' to ' + l[i].to "
            + "+ (l[i].stage ? ' stage' : '') + (l[i].parts.length ? ' parts ' + l[i].parts.join('+') : '')); } return out.join('; '); }())");

    [Fact]
    public void A_part_dragged_is_pulled_onto_the_edges_and_the_middle_of_another_part()
    {
        // The owner, 7 December 2026: "when people move parts around is there
        // a change color indication like it's aligned with something else".
        // There was a pull to the stage's own lines and none to any other
        // part's, so nothing could be lined up with the panel by hand.
        const string Panel = "[" + APanel + "]";

        // Its left edge four short of the panel's left edge.
        Assert.Equal("470 100 470 -", Moved(366, 0, "true", Panel));

        // Its right edge three short of the panel's left edge: side by side.
        Assert.Equal("350 100 470 -", Moved(247, 0, "true", Panel));

        // Its middle two short of the panel's middle, 595.
        Assert.Equal("535 100 595 -", Moved(433, 0, "true", Panel));

        // Its top three under the panel's top, and its foot four over the panel's foot.
        Assert.Equal("200 60 - 60", Moved(100, -37, "true", Panel));
        Assert.Equal("200 400 - 440", Moved(100, 296, "true", Panel));

        // The other way round: its left edge three past another part's right
        // edge, and its top three under that part's foot. Put against it.
        const string Small = "[{ left: 200, top: 300, width: 100, height: 50 }]";

        Assert.Equal("300 100 300 -", Moved(203, 0, "true", Small));
        Assert.Equal("100 350 - 350", Moved(0, 253, "true", Small));

        // A middle near somebody's edge is pulled nowhere: its middle is at
        // 468 and the panel's left edge at 470, and it stays.
        Assert.Equal("408 100 - -", Moved(308, 0, "true", Panel));

        // Seven away is too far.
        Assert.Equal("463 100 - -", Moved(363, 0, "true", Panel));

        // And so is six and a half, which a middle can be from a middle:
        // this part is 201 wide, its middle at 400 and a half. Five and a
        // half pulls.
        const string Odd = "[{ left: 300, top: 300, width: 201, height: 50 }]";

        Assert.Equal("334 100 - -", Moved(234, 0, "true", Odd));
        Assert.Equal("341 100 400.5 -", Moved(235, 0, "true", Odd));

        // With Alt held it goes exactly where it was put, whatever is near.
        Assert.Equal("466 100 - -", Moved(366, 0, "false", Panel));

        // And with nobody else there the stage's lines still pull, as before.
        Assert.Equal("320 100 380 -", Moved(223, 0, "true", "[]"));
        Assert.Equal("320 100 380 -", Moved(223, 0, "true", "undefined"));
    }

    [Fact]
    public void Of_two_lines_within_reach_the_nearer_pulls_and_the_stage_wins_a_tie()
    {
        // A part whose left edge is at 384, four from the middle of the stage.
        const string Near = "[{ left: 384, top: 300, width: 100, height: 100 }]";

        Assert.Equal("380 100 380 -", Moved(281, 0, "true", Near));   // one from the stage's, three from the part's
        Assert.Equal("384 100 384 -", Moved(283, 0, "true", Near));   // three from the stage's, one from the part's
        Assert.Equal("380 100 380 -", Moved(282, 0, "true", Near));   // two from each

        // A pull that would take it off the stage does not: the stage's edge is kept first.
        Assert.Equal("640 100 755 -", Moved(651, 0, "true", "[{ left: 755, top: 300, width: 5, height: 100 }]"));
    }

    [Fact]
    public void An_edge_being_stretched_is_pulled_onto_the_edges_of_other_parts_and_the_stage_s_middle()
    {
        const string Box = "{ left: 100, top: 100, width: 200, height: 100 }";

        // The right edge three short of the panel's left edge.
        Assert.Equal("{left:100,top:100,width:370,height:100}", Ask("shown(aBoxStretched(" + Box + ", 'e', 167, 0, 8, 8, false, [" + APanel + "]))"));

        // The left edge three past another part's right edge, and the right edge has not moved.
        Assert.Equal("{left:80,top:100,width:220,height:100}",
            Ask("shown(aBoxStretched(" + Box + ", 'w', -17, 0, 8, 8, false, [{ left: 20, top: 0, width: 60, height: 50 }]))"));

        // The foot three short of the middle of the stage, with nobody else there.
        Assert.Equal("{left:100,top:100,width:200,height:140}", Ask("shown(aBoxStretched(" + Box + ", 's', 0, 37, 8, 8, false, []))"));

        // Not told who else is there, which is Alt held: nothing pulls.
        Assert.Equal("{left:100,top:100,width:200,height:137}", Ask("shown(aBoxStretched(" + Box + ", 's', 0, 37, 8, 8, false))"));
        Assert.Equal("{left:100,top:100,width:367,height:100}", Ask("shown(aBoxStretched(" + Box + ", 'e', 167, 0, 8, 8, false, null))"));

        // Never onto somebody's middle: this one's is at 470.
        Assert.Equal("{left:100,top:100,width:367,height:100}",
            Ask("shown(aBoxStretched(" + Box + ", 'e', 167, 0, 8, 8, false, [{ left: 400, top: 0, width: 140, height: 50 }]))"));

        // A picture by its corner keeps its shape and is pulled to nothing:
        // a part's top three under its foot would have made it 226 by 113.
        const string Under = "[{ left: 0, top: 213, width: 50, height: 50 }]";
        Assert.Equal("{left:100,top:100,width:220,height:110}", Ask("shown(aBoxStretched(" + Box + ", 'se', 167, 10, 8, 8, true, " + Under + "))"));

        // With Shift it does not keep its shape, and the pull is back.
        Assert.Equal("{left:100,top:100,width:367,height:113}", Ask("shown(aBoxStretched(" + Box + ", 'se', 167, 10, 8, 8, false, " + Under + "))"));

        // By one side a picture never kept its shape, so the pull is there.
        Assert.Equal("{left:100,top:100,width:200,height:113}", Ask("shown(aBoxStretched(" + Box + ", 's', 0, 10, 8, 8, true, " + Under + "))"));
    }

    [Fact]
    public void What_a_box_is_lined_up_with_is_every_line_it_shares()
    {
        const string Panel = "[" + APanel + "]";

        // Left edge on the panel's left edge: one line, from the top of the
        // higher of the two to the foot of the lower.
        Assert.Equal("across 470 from 60 to 440 parts 0", Lines("{ left: 470, top: 100, width: 120, height: 40 }", Panel));

        // Exactly over another of its own size: its two edges and its middle, both ways.
        Assert.Equal(
            "across 100 from 100 to 200 parts 0; across 200 from 100 to 200 parts 0; across 300 from 100 to 200 parts 0; "
                + "down 100 from 100 to 300 parts 0; down 150 from 100 to 300 parts 0; down 200 from 100 to 300 parts 0",
            Lines("{ left: 100, top: 100, width: 200, height: 100 }", "[{ left: 100, top: 100, width: 200, height: 100 }]"));

        // The stage's own lines run from edge to edge.
        Assert.Equal("across 380 from 0 to 480 stage; down 0 from 0 to 760 stage", Lines("{ left: 260, top: 0, width: 240, height: 200 }", "[]"));
        Assert.Equal("across 380 from 0 to 480 stage; down 0 from 0 to 760 stage", Lines("{ left: 260, top: 0, width: 240, height: 200 }", "undefined"));

        // A line the stage and a part both have is one line.
        Assert.Equal("across 380 from 0 to 480 stage parts 0",
            Lines("{ left: 380, top: 100, width: 100, height: 50 }", "[{ left: 380, top: 300, width: 80, height: 40 }]"));

        // And one two parts have reaches both, and names both.
        Assert.Equal("across 470 from 60 to 470 parts 0+1",
            Lines("{ left: 470, top: 100, width: 120, height: 40 }", "[" + APanel + ", { left: 470, top: 450, width: 60, height: 20 }]"));

        // A part of no height at all, a heading with no words in it, has its
        // top and its foot on one line, and is named on that line once.
        Assert.Equal("down 50 from 100 to 380 parts 0",
            Lines("{ left: 100, top: 50, width: 100, height: 40 }", "[{ left: 300, top: 50, width: 80, height: 0 }]"));

        // Half a pixel is the same line: 121 wide, its middle is at 595 and a
        // half, and the panel's at 595. A whole pixel is not.
        Assert.Equal("across 595 from 60 to 440 parts 0", Lines("{ left: 535, top: 100, width: 121, height: 40 }", Panel));
        Assert.Equal("", Lines("{ left: 535, top: 100, width: 122, height: 40 }", Panel));

        // A middle on somebody's edge is no line, and nothing near is no line.
        Assert.Equal("", Lines("{ left: 410, top: 100, width: 120, height: 40 }", Panel));
        Assert.Equal("", Lines("{ left: 100, top: 100, width: 120, height: 40 }", Panel));
    }

    [Fact]
    public void A_box_being_stretched_is_asked_only_about_the_edges_being_pulled()
    {
        // Its right edge is on the panel's left edge and its left edge on
        // another part's. Stretched by the right, the left has not moved and
        // is not news.
        const string Others = "[" + APanel + ", { left: 100, top: 300, width: 50, height: 50 }]";
        const string Box = "{ left: 100, top: 100, width: 370, height: 100 }";

        Assert.Equal("across 100 from 100 to 350 parts 1; across 470 from 60 to 440 parts 0", Lines(Box, Others));
        Assert.Equal("across 470 from 60 to 440 parts 0", Lines(Box, Others, "theSidesAHandleMoves('e')"));
        Assert.Equal("across 100 from 100 to 350 parts 1", Lines(Box, Others, "theSidesAHandleMoves('w')"));
        Assert.Equal("", Lines(Box, Others, "theSidesAHandleMoves('n')"));

        Assert.Equal("{left:false,right:true,top:false,bottom:true}", Ask("shown(theSidesAHandleMoves('se'))"));
        Assert.Equal("{left:true,right:false,top:true,bottom:false}", Ask("shown(theSidesAHandleMoves('nw'))"));

        // A middle is never asked about when stretching: this box's is on the stage's.
        Assert.Equal("", Lines("{ left: 280, top: 100, width: 200, height: 100 }", "[]", "theSidesAHandleMoves('e')"));
        Assert.Equal("across 380 from 0 to 480 stage", Lines("{ left: 280, top: 100, width: 200, height: 100 }", "[]"));

        // Down the stage as well as across it: this one's middle is level
        // with the other part's, 120 down, and no edge of it is on anything.
        const string Level = "[{ left: 300, top: 90, width: 50, height: 60 }]";

        Assert.Equal("", Lines("{ left: 100, top: 100, width: 100, height: 40 }", Level, "theSidesAHandleMoves('s')"));
        Assert.Equal("", Lines("{ left: 100, top: 100, width: 100, height: 40 }", Level, "theSidesAHandleMoves('ne')"));
        Assert.Equal("down 120 from 100 to 350 parts 0", Lines("{ left: 100, top: 100, width: 100, height: 40 }", Level));
    }

    /// <summary>The page's own drawing of what lines up, run against a page that is two things with a name each.</summary>
    private string Drawn(string lines, string others) =>
        Ask("(function () { var page = {}; document = { getElementById: function (id) { if (!page[id]) { page[id] = { innerHTML: 'as it was', className: 'as it was' }; } return page[id]; } }; "
            + "edDrawLines(" + lines + ", " + others + "); return (page.edGuides.innerHTML || 'nothing') + ' | ' + (page.edChosen.className || 'as it comes'); }())");

    [Fact]
    public void The_page_draws_each_line_shared_boxes_the_part_it_is_shared_with_and_turns_the_chosen_box_their_colour()
    {
        const string Others = "[{ name: 'panel', box: " + APanel + " }]";

        // The line, then a box round the panel, and the dashed box of the
        // part in hand told to take the lines' colour.
        Assert.Equal(
            "<div class=\"edLine\" style=\"left: 470px; top: 60px; width: 1px; height: 380px;\"></div>"
                + "<div class=\"edWith\" style=\"left: 470px; top: 60px; width: 250px; height: 380px;\"></div> | edLinedUp",
            Drawn("[{ across: 470, from: 60, to: 440, stage: false, parts: [0] }]", Others));

        // A part that shares two lines is boxed once.
        Assert.Equal(
            "<div class=\"edLine\" style=\"left: 470px; top: 60px; width: 1px; height: 380px;\"></div>"
                + "<div class=\"edWith\" style=\"left: 470px; top: 60px; width: 250px; height: 380px;\"></div>"
                + "<div class=\"edLine\" style=\"left: 470px; top: 60px; width: 250px; height: 1px;\"></div> | edLinedUp",
            Drawn("[{ across: 470, from: 60, to: 440, stage: false, parts: [0] }, { down: 60, from: 470, to: 720, stage: false, parts: [0] }]", Others));

        // The stage's far edges are drawn on its last pixel, and a middle between two pixels on the first of them.
        Assert.Equal(
            "<div class=\"edLine\" style=\"left: 759px; top: 0px; width: 1px; height: 480px;\"></div>"
                + "<div class=\"edLine\" style=\"left: 0px; top: 479px; width: 760px; height: 1px;\"></div>"
                + "<div class=\"edLine\" style=\"left: 595px; top: 0px; width: 1px; height: 40px;\"></div> | edLinedUp",
            Drawn("[{ across: 760, from: 0, to: 480, stage: true, parts: [] }, { down: 480, from: 0, to: 760, stage: true, parts: [] }, "
                + "{ across: 595.5, from: 0, to: 40, stage: false, parts: [] }]", "[]"));

        // Nothing shared takes it all away, and the chosen box is its own colour again.
        Assert.Equal("nothing | as it comes", Drawn("[]", "[]"));
        Assert.Equal("nothing | as it comes", Drawn("null", "null"));
        Assert.Equal("nothing | as it comes", Drawn("undefined", "undefined"));
    }

    [Fact]
    public void The_page_says_in_words_what_the_part_in_hand_is_lined_up_with()
    {
        const string Others = "[{ name: 'panel', box: " + APanel + " }, { name: 'heading', box: " + APanel + " }, { name: 'picture0', box: " + APanel + " }, "
            + "{ name: 'list', box: " + APanel + " }, { name: 'icon.sound', box: " + APanel + " }, { name: 'actions', box: " + APanel + " }, "
            + "{ name: 'exit', box: " + APanel + " }, { name: 'corner', box: " + APanel + " }, { name: 'windowButtons', box: " + APanel + " }]";

        // Parts first, each once however many lines it shares, then the stage.
        Assert.Equal(
            "the panel, the heading, the middle of the window",
            Ask("edWhatItIsLinedUpWith([{ across: 380, from: 0, to: 480, stage: true, parts: [0] }, { down: 60, from: 0, to: 9, stage: false, parts: [1, 0] }], " + Others + ")"));

        Assert.Equal(
            "a picture, the list, the small button Sound, the edge of the window",
            Ask("edWhatItIsLinedUpWith([{ across: 760, from: 0, to: 480, stage: true, parts: [2, 3] }, { down: 0, from: 0, to: 760, stage: true, parts: [4] }], " + Others + ")"));

        Assert.Equal(
            "the edge of the window, the middle of the window",
            Ask("edWhatItIsLinedUpWith([{ across: 0, from: 0, to: 480, stage: true, parts: [] }, { down: 240, from: 0, to: 760, stage: true, parts: [] }, "
                + "{ down: 480, from: 0, to: 760, stage: true, parts: [] }], [])"));

        // The buttons under the list are not named by what they say, which
        // is three names with commas between them.
        Assert.Equal(
            "the buttons under the list, Exit, the small buttons, Close and Minimise",
            Ask("edWhatItIsLinedUpWith([{ across: 100, from: 0, to: 9, stage: false, parts: [5, 6, 7, 8] }], " + Others + ")"));

        Assert.Equal("", Ask("edWhatItIsLinedUpWith([], [])"));
        Assert.Equal("", Ask("edWhatItIsLinedUpWith(null, null)"));
        Assert.Equal("", Ask("edWhatItIsLinedUpWith(undefined, undefined)"));
    }

    [Fact]
    public void Dragging_and_stretching_ask_who_else_is_there_unless_Alt_is_held_and_show_what_lines_up()
    {
        string editor = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "editor.js"));
        string moving = editor[editor.IndexOf("function edMoved()", StringComparison.Ordinal)..editor.IndexOf("function edLetGo()", StringComparison.Ordinal)];

        Assert.Contains("others = window.event.altKey ? null : edWhatElseIsThere(part);", moving, StringComparison.Ordinal);
        Assert.Contains("box = aBoxMoved(held.box, dx, dy, !!others, edBoxesOf(others));", moving, StringComparison.Ordinal);
        Assert.Contains("lines = others ? whatLinesUp(box, edBoxesOf(others)) : null;", moving, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, dy, 150, 120, false, others && edBoxesOf(others))", moving, StringComparison.Ordinal);
        Assert.Contains("aBoxStretched(held.box, held.handle, dx, dy, 8, 8, at, others && edBoxesOf(others))", moving, StringComparison.Ordinal);

        // A picture by its corner, keeping its shape, was pulled to nothing and is shown nothing.
        Assert.Contains("lines = others && !(at && held.handle.length === 2) ? whatLinesUp(box, edBoxesOf(others), theSidesAHandleMoves(held.handle)) : null;", moving, StringComparison.Ordinal);

        Assert.Contains("edDrawLines(lines, others);", moving, StringComparison.Ordinal);
        Assert.Contains("edSay(box, lines, others);", moving, StringComparison.Ordinal);
    }

    [Fact]
    public void What_lined_up_is_taken_away_when_the_part_is_let_go_another_is_chosen_or_the_menu_changes()
    {
        string editor = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "editor.js"));

        static string Of(string all, string from, string to) =>
            all[all.IndexOf(from, StringComparison.Ordinal)..all.IndexOf(to, StringComparison.Ordinal)];

        Assert.Contains("edDrawLines(null);", Of(editor, "function edLetGo()", "function edPut("), StringComparison.Ordinal);
        Assert.Contains("edDrawLines(null);", Of(editor, "function edChoose(", "function edDrawChosen("), StringComparison.Ordinal);
        Assert.Contains("edDrawLines(null);", Of(editor, "function edChanged(", "function edDo("), StringComparison.Ordinal);

        // The keys pull nothing, and show for a moment what the part lines up with now.
        string keys = Of(editor, "function edKey()", "function edAskForAPicture()");
        Assert.Contains("box = aBoxMoved(box, key === 37 ? -step : key === 39 ? step : 0, key === 38 ? -step : key === 40 ? step : 0, false);", keys, StringComparison.Ordinal);
        Assert.Contains("edShowWhatLinesUp(part);", keys, StringComparison.Ordinal);

        string shows = Of(editor, "function edShowWhatLinesUp(", "function edPoint()");
        Assert.Contains("whatLinesUp(box, edBoxesOf(others))", shows, StringComparison.Ordinal);
        Assert.Contains("if (!arranging.held) {", shows, StringComparison.Ordinal);
    }

    [Fact]
    public void A_panel_being_moved_is_not_lined_up_with_what_it_carries()
    {
        string editor = File.ReadAllText(Repository.File("src", "DiscWright.Menu", "editor.js"));
        string others = editor[editor.IndexOf("function edWhatElseIsThere(", StringComparison.Ordinal)..editor.IndexOf("function edBoxesOf(", StringComparison.Ordinal)];

        // The heading, the list and the buttons under it ride in the panel,
        // so they are where it left them every time. Given places of their
        // own they stay behind, and are there to line up with.
        Assert.Contains("carried = part === \"panel\"", others, StringComparison.Ordinal);
        Assert.Contains("if (!carried || design.heading) { there(\"heading\", theBoxAround(edHeadings())); }", others, StringComparison.Ordinal);
        Assert.Contains("if (!carried) { there(\"list\", edTheList()); }", others, StringComparison.Ordinal);
        Assert.Contains("if (!carried || design.actions) { there(\"actions\", edActions()); }", others, StringComparison.Ordinal);

        // Never the part itself.
        Assert.Contains("if (box && name !== part) {", others, StringComparison.Ordinal);
    }

    [Fact]
    public void What_arranging_saves_is_what_this_program_reads()
    {
        // The one file both sides have to agree about: written by the page,
        // read by MenuDesign.Read.
        string saved = Ask(
            "theDesignWritten(theDesignOf({ design: { border: 'C:/art/border.png', shaped: true, "
            + "panel: { left: 262, top: 10, width: 240, height: 370, colour: '#102030', opacity: 40 }, headingAlign: 'center', "
            + "buttons: { height: 44, gap: 6, align: 'center', picture: 'C:/art/button.png', pictureLit: 'C:/art/lit.png', colour: '#122026', opacity: 22, edge: '' }, "
            + "corner: { left: 50, top: 420, column: true }, windowButtons: { left: 600, top: 30 }, "
            + "pictures: [{ file: 'C:/art/logo.png', left: 40, top: 68, width: 300, height: 84 }] } }, true)).replace(/\\s+/g, ' ')");

        MenuDesign? read = MenuDesign.Read(saved);

        Assert.Equal(
            new MenuDesign(
                "C:/art/border.png",
                true,
                new DesignPanel(262, 10, 240, 370, "#102030", 40),
                DesignAlign.Center,
                new DesignButtons(44, 6, DesignAlign.Center, "C:/art/button.png", "C:/art/lit.png", "#122026", 22, null),
                new DesignCorner(50, 420, true),
                new DesignPlace(600, 30),
                [new DesignPicture("C:/art/logo.png", 40, 68, 300, 84)]),
            read);

        // And a design of nothing saved is no design read.
        Assert.Null(MenuDesign.Read(Ask("theDesignWritten(theDesignOf({}, true))")));
    }

    // ------------------------------------------------------------ helpers

    private static MenuDesign EverythingArranged(string border, string button, string lit, string logo) => new(
        border,
        true,
        new DesignPanel(262, 10, 240, 370, "#102030", 40),
        DesignAlign.Center,
        new DesignButtons(44, 6, DesignAlign.Right, button, lit, "#122026", 22, null),
        new DesignCorner(50, 420, true),
        new DesignPlace(600, 30),
        [new DesignPicture(logo, 40, 68, 300, 84)]);

    /// <summary>A file standing for a picture: a design's pictures are copied, never read.</summary>
    /// <summary>
    /// A real picture, of the kind its name says, with a see-through pixel,
    /// a half-clear one and a solid one in it.
    /// </summary>
    private string APicture(string name, byte shade, int wide = 8, int high = 6)
    {
        string path = Path.Combine(_folder, name);

        using System.Drawing.Bitmap picture = new(wide, high, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

        for (int x = 0; x < wide; x++)
        {
            for (int y = 0; y < high; y++)
            {
                picture.SetPixel(x, y, System.Drawing.Color.FromArgb(255, shade, (x * 30) % 256, (y * 40) % 256));
            }
        }

        picture.SetPixel(0, 0, System.Drawing.Color.FromArgb(0, 0, 0, 0));
        picture.SetPixel(1, 0, System.Drawing.Color.FromArgb(128, 200, 100, shade));
        picture.SetPixel(2, 0, System.Drawing.Color.FromArgb(3, 255, 1, 77));

        picture.Save(path, Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => System.Drawing.Imaging.ImageFormat.Jpeg,
            ".gif" => System.Drawing.Imaging.ImageFormat.Gif,
            ".bmp" => System.Drawing.Imaging.ImageFormat.Bmp,
            _ => System.Drawing.Imaging.ImageFormat.Png
        });

        return path;
    }

    /// <summary>Every pixel of a picture, with how see-through it is, in order.</summary>
    private static int[] ThePixelsOf(string path)
    {
        using System.Drawing.Bitmap picture = new(path);
        int[] pixels = new int[picture.Width * picture.Height];

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                pixels[(y * picture.Width) + x] = picture.GetPixel(x, y).ToArgb();
            }
        }

        return pixels;
    }

    private static bool Holds(byte[] file, byte[] what) => file.AsSpan().IndexOf(what) >= 0;

    /// <summary>The two-picture GIF of <see cref="AMovingBackground"/>, as a file: 200 and 300 ms, for ever.</summary>
    private string AGifThatMoves()
    {
        string path = Path.Combine(_folder, "moving.gif");
        File.WriteAllBytes(path, Convert.FromBase64String(AMovingBackground.AGifThatMoves));
        return path;
    }

    private DiscProject AProjectWith(MenuDesign? design, bool noFrame, string? background = null)
    {
        string game = Path.Combine(_folder, "game");
        Directory.CreateDirectory(game);
        File.WriteAllBytes(Path.Combine(game, "setup_a_game.exe"), new byte[1000]);

        ListedFile installer = new("setup_a_game.exe", 1000);

        return new DiscProject(
            "A GAME",
            [new GameFolder(game, GameKind.GogInstaller, "A Game", "A Game", installer, [installer], [], null)],
            new DiscOptions(Look: new MenuLook(NoFrame: noFrame).OrNothingWhenPlain(), Design: design),
            Artwork: background is null
                ? null
                : new DiscArtwork(BackgroundPath: background, BackgroundMoves: new WindowsImages().MotionOf(background) is not null));
    }

    private async Task<string> ADiscWith(MenuDesign? design, bool noFrame, string? background = null)
    {
        DiscBuilder builder = new(
            new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher(),
            "2.0.7+test", () => DateTimeOffset.UnixEpoch);

        Outcome<BuiltDiscs> built = await builder.Build(
            AProjectWith(design, noFrame, background), new Medium("TEST", "a test disc", 700L * 1024 * 1024),
            Path.Combine(_folder, "discs"), null, CancellationToken.None);

        return Assert.Single(Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value.Discs).Folder;
    }

    /// <summary>A preview written where previews really go, and the folder its menu is in.</summary>
    private string APreviewWith(MenuDesign? design, bool toArrange, string? background = null)
    {
        string into = WhereAPreviewGoes.Under(Path.GetTempPath(), "ARRANGING " + Path.GetFileName(_folder), _folder, null);

        try
        {
            Outcome<IReadOnlyList<string>> went =
                new APreviewOfTheMenu(new WindowsStageWriter(), new WindowsImages()) { ToArrange = toArrange }
                    .Write(AProjectWith(design, noFrame: true, background), Media.Dvd5, _ => 1000, into);

            string menu = Path.GetDirectoryName(Assert.Single(Assert.IsType<Outcome<IReadOnlyList<string>>.Ok>(went).Value))!;
            string kept = Path.Combine(_folder, "preview-" + Guid.NewGuid().ToString("N")[..6]);

            Directory.CreateDirectory(kept);

            foreach (string file in Directory.GetFiles(menu, "*", SearchOption.AllDirectories))
            {
                string to = Path.Combine(kept, Path.GetRelativePath(menu, file));

                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(file, to);
            }

            return kept;
        }
        finally
        {
            try
            {
                Directory.Delete(into, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    /// <summary>What an expression comes to under cscript, with the page's rules and the rules of arranging.</summary>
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

        string output = WaitingForAScript.WhatItSaid(running, 30_000);

        Assert.True(running.ExitCode == 0, $"cscript failed for `{expression}`:\n{output}");

        return output.Trim();
    }
}
