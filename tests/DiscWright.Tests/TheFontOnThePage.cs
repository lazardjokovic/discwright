using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.Menu;
using DiscWright.ViewModels;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The menu's font, chosen on the page a menu is arranged in and worn at
/// once, and the picture behind the menu asked for from there. Both were in
/// Artwork, music and extras alone. ShaMana999, discussion 352, 30 December
/// 2026.
/// </summary>
public sealed class TheFontOnThePage : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwfont_" + Guid.NewGuid().ToString("N")[..8]);

    public TheFontOnThePage()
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

    private const string ThePage = """
        edDraw = edDrawLines = edDrawChosen = edSay = edSave = edDrawTools = edDrawTheOutside = wearTheDesign = edDrawAGamesScreen = function () {};
        el = function (id) { return null; };
        edB = function (words, does, on) { return '[' + words.replace(/<[^>]*>/g, '') + (on ? '*' : '') + ']'; };
        DISC = { look: { frame: 'window' }, theLooksHeadingSize: 15, font: 'Tahoma', design: { pictures: [] },
            fonts: [{ says: 'Tahoma', sizes: { AsItIs: [15, 12] } }, { says: 'Georgia', sizes: { AsItIs: [16, 13] } }] };
        arranging.drawnInTheLook = edTheLookDrawn();
        edWithWhatIsTheWindows(DISC.design);
        function row() { return edTheFontsRow().replace(/<[^>]*>/g, '').replace(' &#9662;', ''); }
        function list() { return edTheFontsDrawn().replace(/<a class="edGame([^"]*)"[^>]*>/g, '[$1 ').replace(/<\/a>/g, ']').replace(/<[^>]*>/g, ''); }
        arranging.fonting = null;
        function wears() { return theRulesOfTheFont(theDesign()).replace(/\n/g, ' ').replace(/ $/, '') || 'its own'; }
        """;

    private static string AtEachSize(MenuLook look, double? capitals) => string.Join(", ", MenuTextSizes.All.Select(step =>
    {
        AMenuTextSize size = MenuTextSizes.ForTheLetters(look with { TextSize = step.Which }, capitals);

        return $"{step.Which}: [{size.HeadingPixels}, {size.ButtonPixels}]";
    }));

    private const string InTahoma = "body { font-family: Tahoma, sans-serif; } h1 { font-size: 15px; line-height: 20px; } .btn { font-size: 12px; }";

    private const string InGeorgia = "body { font-family: Georgia, 'Times New Roman', serif; } h1 { font-size: 16px; line-height: 21px; } .btn { font-size: 13px; }";

    [Fact]
    public void Pressing_one_wears_it_at_its_own_sizes_and_undo_puts_the_first_back()
    {
        Assert.Equal(
            "Font[Tahoma] " + InTahoma + " 15"
                + " | Font[Georgia] " + InGeorgia + " 16"
                + " | Font[Tahoma] " + InTahoma + " 15"
                + " | Font[Georgia] " + InGeorgia + " 16"
                + " | Font[Tahoma] " + InTahoma + " 15",
            Ask("(function () { var out = []; function say() { out.push(row() + ' ' + wears() + ' ' + edTheLooksHeadingSize()); } say(); edWearTheFont('Georgia'); say();"
                + " edUndo(); say(); edRedo(); say(); edStartAgain(); say(); return out.join(' | '); }())"));
    }

    [Fact]
    public void A_font_of_somebodys_own_is_offered_back_for_as_long_as_the_page_is_open()
    {
        Assert.Equal(
            "Font[Your own font] its own 15 | Font[Georgia] " + InGeorgia + " 16 | Font[Your own font] its own 15",
            Ask("(function () { var out = []; DISC.font = ''; edWithWhatIsTheWindows(DISC.design); function say() { out.push(row() + ' ' + wears() + ' ' + edTheLooksHeadingSize()); } say();"
                + " edWearTheFont('Georgia'); say(); edWearTheFont(''); say(); return out.join(' | '); }())"));
    }

    [Theory]
    [InlineData("{ says: 'Comic Sans MS', heading: 15, button: 12 }", "null")]
    [InlineData("{ says: \"Georgia; } body { display: none\", heading: 15, button: 12 }", "null")]
    [InlineData("'Georgia'", "null")]
    [InlineData("null", "null")]
    [InlineData("{ says: 'Georgia', heading: 900, button: '1px; }' }", "Georgia 80 12")]
    [InlineData("{ says: 'Georgia' }", "Georgia 15 12")]
    [InlineData("{ says: '' }", " undefined undefined")]
    [InlineData("{ says: '', heading: 17, button: 13 }", " 17 13")]
    public void Nothing_but_one_of_the_list_reaches_the_pages_style(string given, string kept)
    {
        Assert.Equal("[" + kept + "]", Ask("(function () { var f = theDesignOf({ design: { menuFont: " + given + " } }, true).menuFont; return '[' + (f ? f.says + ' ' + f.heading + ' ' + f.button : 'null') + ']'; }())"));
    }

    [Fact]
    public void A_heading_with_a_size_of_its_own_keeps_it_and_the_letters_put_back_come_after()
    {
        string design = File.ReadAllText(TheMenusFiles.AsBuilt("design.js"));

        Assert.Equal(2, design.Split("cssText = theRulesOfTheFont(DESIGN) + theRulesOfTheShape(DESIGN) + theRulesOfLettersPutBack(DESIGN)").Length - 1);
    }

    [Fact]
    public void It_is_written_with_what_is_arranged_and_a_part_from_a_file_leaves_it_alone()
    {
        Assert.Equal("Georgia", Ask("(function () { edWearTheFont('Georgia'); return whatAFileSays(theDesignWritten(theDesign())).menuFont.says; }())"));
        Assert.Contains("        got.design.menuFont = design.menuFont;", File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")), StringComparison.Ordinal);
    }

    [Fact]
    public void Only_the_page_that_arranges_is_given_the_fonts_and_each_at_the_size_a_disc_would_have()
    {
        MenuFacts facts = new(
            "HOLLOW KNIGHT", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], true,
            Look: MenuLook.Plain with { TextSize = MenuTextSize.Largest, Font = MenuFont.Georgia });
        MenuFacts arranging = facts with { Arranging = true, OnlyOneAtATime = false };

        Assert.DoesNotContain("    fonts: ", MenuWriter.MenuPage(facts), StringComparison.Ordinal);

        string page = MenuWriter.MenuPage(arranging);
        Assert.Contains("    font: \"Georgia\",", page, StringComparison.Ordinal);

        foreach (AMenuFont each in MenuFonts.All)
        {
            // The very sizes a disc written in it has.
            Assert.Contains($"says: \"{each.InWords}\", sizes: {{{AtEachSize(MenuLook.Plain with { Font = each.Which }, null)}}}", page, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("    ownSizes: ", page, StringComparison.Ordinal);

        string own = MenuWriter.MenuPage(arranging with { HasAFontOfItsOwn = true, OwnFontsCapHeight = 0.6 });
        Assert.Contains("    font: \"\",", own, StringComparison.Ordinal);
        Assert.Contains($"    ownSizes: {{{AtEachSize(MenuLook.Plain, 0.6)}}},", own, StringComparison.Ordinal);
    }

    [Fact]
    public void The_pages_list_is_DiscWrights_own_asked_for_the_same_way()
    {
        string says = Ask("(function () { var out = [], at; for (at = 0; at < FONTS_OF_A_MENU.length; at++) { out.push(FONTS_OF_A_MENU[at].says + '=' + FONTS_OF_A_MENU[at].asks); } return out.join('|'); }())");

        Assert.Equal(string.Join('|', MenuFonts.All.Select(each => each.InWords + "=" + each.AsThePageAsksForIt.Replace('"', (char)39))), says);
    }

    // The owner, 31 December 2026: "maybe that should be dropdown with option
    // to add you own font because I do not see that option".
    [Fact]
    public void The_list_always_has_a_way_to_a_font_of_ones_own_and_lights_the_one_worn()
    {
        Assert.Equal(
            "[ Tahoma][ on Georgia][ edAfterALine A font file of your own...][ One installed on this PC...]"
                + " | [ Your own font][ Tahoma][ on Georgia][ edAfterALine A font file of your own...][ One installed on this PC...]",
            Ask("(function () { var out = []; edWearTheFont('Georgia'); out.push(list()); DISC.font = ''; out.push(list()); return out.join(' | '); }())"));
        Assert.Equal(
            FontFamilyOnThePage,
            Ask("/font-family: ([^\"]*)/.exec(edAFontInItself(''))[1]"));
    }

    private const string FontFamilyOnThePage = "'" + AFontForTheMenu.FamilyOnThePage + "'";

    [Theory]
    [InlineData("edKeyOnTheFonts(40); edKeyOnTheFonts(13);", "Georgia shut")]
    [InlineData("edKeyOnTheFonts(27);", "Tahoma shut")]
    [InlineData("edKeyOnTheFonts(35); edKeyOnTheFonts(13);", "Tahoma shut artwork")]
    [InlineData("edKeyOnTheFonts(35); edKeyOnTheFonts(38); edKeyOnTheFonts(13);", "Tahoma shut font=C:/f/Mine.ttf")]
    [InlineData("edPickTheFont(1);", "Georgia shut")]
    [InlineData("edOpenTheFonts();", "Tahoma shut")]
    [InlineData("edShutTheFontsIfElsewhere({ id: 'stage', parentNode: null });", "Tahoma shut")]
    [InlineData("edShutTheFontsIfElsewhere({ id: '', parentNode: { id: 'edFonts', parentNode: null } });", "Tahoma open at 0")]
    public void The_list_is_used_by_the_keys_and_the_pointer_and_shuts(string does, string then)
    {
        Assert.Equal(then, Ask("(function () { var asked = '', row = { innerHTML: '', style: {}, getBoundingClientRect: function () { return { left: 10, top: 20, bottom: 40 }; }, getElementsByTagName: function () { return [row]; } };"
            + " el = function () { return row; }; edTell = function () {}; edTheFileChosen = function () { return 'C:/f/Mine.ttf'; }; edAskDiscWright = function (what, says) { asked += ' ' + what + (says ? '=' + says : ''); return true; };"
            + " arranging.desk = { wide: 1000, high: 800, tools: 1 }; edOpenTheFonts(); " + does
            + " return theDesign().menuFont.says + (arranging.fonting === null ? ' shut' : ' open at ' + arranging.fonting) + asked; }())"));
    }

    [Theory]
    [InlineData("100, 120, 250, 800", "120")]
    [InlineData("100, 550, 250, 800", "550")]
    [InlineData("600, 620, 250, 800", "350")]
    [InlineData("200, 220, 250, 400", "0")]
    public void The_list_goes_under_its_button_or_over_it_and_not_on_it(string where, string top)
    {
        Assert.Equal(top, Ask("whereAListGoes(" + where + ")"));
    }

    [Fact]
    public void Closing_the_box_without_a_file_asks_for_nothing()
    {
        Assert.Equal("nothing", Ask("(function () { var asked = 'nothing'; edTheFileChosen = function () { return ''; }; edAskDiscWright = function () { asked = 'asked'; }; edChooseAFontFile(); return asked; }())"));
    }

    [Fact]
    public void The_page_makes_the_list_and_a_press_elsewhere_and_the_keys_reach_it()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).ReplaceLineEndings("\n");

        Assert.Contains("    edMakeTheFonts();\n", editor, StringComparison.Ordinal);
        Assert.Contains("    edShutTheFontsIfElsewhere(window.event.srcElement);\n", editor, StringComparison.Ordinal);
        Assert.Contains("    if (arranging.fonting !== null) { edKeyOnTheFonts(key); return false; }\n", editor, StringComparison.Ordinal);
        Assert.Contains("edTheFileChosen(\".ttf,.otf,.woff\")", editor, StringComparison.Ordinal);
        Assert.Contains(".edBehindIt label { min-width: 67px; }", editor, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------ the window

    [Fact]
    public void What_the_page_says_is_read_from_beside_the_design_and_a_design_passes_over_it()
    {
        Assert.Equal("Georgia", TheFontSaidOnThePage.In(Saying("Georgia")));
        Assert.Equal("Georgia", TheFontSaidOnThePage.In(Saying("georgia")));
        Assert.Equal(string.Empty, TheFontSaidOnThePage.In(Saying(string.Empty)));

        foreach (string? nothing in new[] { Saying("Papyrus"), "{ \"menuFont\": \"Georgia\" }", "{ \"menuFont\": {} }", "{ \"menuFont\": { \"says\": 4 } }", "[]", "not json", "", null })
        {
            Assert.Null(TheFontSaidOnThePage.In(nothing));
        }

        Assert.Null(MenuDesign.Read("{ \"format\": 1, \"menuFont\": { \"says\": \"Georgia\" } }"));
    }

    [Fact]
    public void The_window_takes_the_font_and_the_undo_of_it_and_the_page_is_not_told_it_fell_behind()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        page.Take(Saying("Tahoma"));
        page.Take(Saying("Georgia"));
        Assert.Equal(MenuFont.Georgia, screen.Look.TheMenusFont?.Which);
        Assert.Equal(MenuFont.Georgia, screen.Options.Look?.Font);
        Assert.Equal(written, page.WhatItIsWrittenFrom());

        page.Take(Saying("Tahoma"));
        Assert.Equal(MenuFont.Tahoma, screen.Look.TheMenusFont?.Which);
        Assert.Equal(written, page.WhatItIsWrittenFrom());
    }

    [Fact]
    public void A_file_of_somebodys_own_gives_way_to_the_font_chosen_and_comes_back_with_the_undo()
    {
        const string Mine = @"D:\fonts\Mine.ttf";
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        screen.Look.TheMenusFont = MenuFonts.For(MenuFont.Verdana);
        screen.Artwork.MenuFontFile = Mine;
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        page.Take(Saying(string.Empty));
        Assert.Equal(Mine, screen.Artwork.MenuFontFile);

        page.Take(Saying("Georgia"));
        Assert.Null(screen.Artwork.MenuFontFile);
        Assert.Equal(MenuFont.Georgia, screen.Look.TheMenusFont?.Which);
        Assert.Equal(written, page.WhatItIsWrittenFrom());

        page.Take(Saying(string.Empty));
        Assert.Equal(Mine, screen.Artwork.MenuFontFile);
        Assert.Equal(MenuFont.Verdana, screen.Look.TheMenusFont?.Which);
        Assert.Equal(written, page.WhatItIsWrittenFrom());
    }

    [Fact]
    public void One_chosen_in_the_window_meanwhile_is_left_as_it_is_and_the_page_is_behind()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        screen.Look.TheMenusFont = MenuFonts.For(MenuFont.CourierNew);
        Assert.NotEqual(written, page.WhatItIsWrittenFrom());

        page.Take(Saying("Tahoma"));
        page.Take(Saying("Georgia"));
        Assert.Equal(MenuFont.CourierNew, screen.Look.TheMenusFont?.Which);
        Assert.NotEqual(written, page.WhatItIsWrittenFrom());
    }

    // -------------------------------------------------------- the background

    [Theory]
    [InlineData("null", "Background[Choose a picture...]Video[Choose a video...]")]
    [InlineData("{ width: 1520, height: 960 }", "Background[Another...][Take it off]Video[Choose a video...]")]
    public void The_row_says_whether_there_is_one(string whole, string says)
    {
        Assert.Equal(says, Ask("(function () { DISC.backgroundWhole = " + whole + "; return edTheBackgroundsRow().replace(/<div class=.edNote.>[^<]*<.div>/g, '').replace(/<[^>]*>/g, ''); }())"));
    }

    [Fact]
    public void A_picture_asked_for_is_put_behind_the_menu_and_none_takes_it_off()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        page.TakeABackground(@"D:\art\harbour.png");
        Assert.Equal(@"D:\art\harbour.png", screen.Artwork.Background);
        Assert.NotEqual(written, page.WhatItIsWrittenFrom());

        page.TakeABackground(string.Empty);
        Assert.Null(screen.Artwork.Background);
        Assert.Equal(written, page.WhatItIsWrittenFrom());
    }

    [Fact]
    public void A_font_file_handed_over_is_worn_and_what_is_to_be_known_of_it_is_said()
    {
        AFontOfOnesOwn.FontsThatSay fonts = new(null);
        MakeADisc screen = AFontOfOnesOwn.TheScreen(fonts);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        Assert.Null(page.TakeAFont(@"D:\fonts\Mine.ttf"));
        Assert.Equal(@"D:\fonts\Mine.ttf", screen.Artwork.MenuFontFile);
        Assert.NotEqual(written, page.WhatItIsWrittenFrom());

        fonts.MakerSays = "Check its licence.";
        Assert.Equal("Check its licence.", page.TakeAFont(@"D:\fonts\Other.ttf"));
        Assert.Equal(@"D:\fonts\Other.ttf", screen.Artwork.MenuFontFile);
    }

    [Fact]
    public void One_that_cannot_be_used_changes_nothing_and_says_why_on_the_page_alone()
    {
        AFontOfOnesOwn.FontsThatSay fonts = new("It is not a font.");
        MakeADisc screen = AFontOfOnesOwn.TheScreen(fonts);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        Assert.Equal("It is not a font.", page.TakeAFont(@"D:\fonts\Broken.ttf"));
        Assert.Null(screen.Artwork.MenuFontFile);
        Assert.Null(screen.Artwork.WhyNotThatFont);
        Assert.Equal(written, page.WhatItIsWrittenFrom());
    }

    private static string Saying(string font) => "{ \"format\": 1, \"menuHeading\": \"\", \"menuFont\": { \"says\": \"" + font + "\", \"heading\": 15, \"button\": 12 } }";

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n    " + ThePage + "\n    WScript.Echo(String(" + expression + "));\n  </script>\n</job>\n",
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
