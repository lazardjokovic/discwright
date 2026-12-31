using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.Menu;
using DiscWright.ViewModels;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The rest of the look chosen on the page a menu is arranged in, each
/// setting under the part it belongs to and worn at once: the owner, 31
/// December 2026. The page is asked for real, and what it says is what
/// DiscWright would have written.
/// </summary>
public sealed class TheLookOnThePage : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwlook_" + Guid.NewGuid().ToString("N")[..8]);

    public TheLookOnThePage()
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

    // The page with its facts as DiscWright writes them, and nothing drawn.
    // A drawing is only counted, and tells the facts of the look as the real
    // one does.
    private const string ThePage = """
        var drawn = [];
        edDraw = edDrawLines = edDrawChosen = edSay = edSave = edDrawTools = edDrawTheOutside = placeTheCornerButtons = function () {};
        wearTheDesign = function () { tellTheFactsOfTheLook(DISC.look, theDesign()); };
        showChooser = function () { drawn.push('main'); };
        edDrawAGamesScreen = function () { drawn.push('game'); };
        theScreenShowing = function () { return 'chooserScreen'; };
        el = function (id) { return null; };
        edB = function (words, does, on, off) { return off ? '(' + words + ')' : '[' + words + (on ? '*' : '') + ']'; };
        DISC.design = edWithWhatIsTheWindows({ pictures: [] });
        arranging.drawnInTheLook = edTheLookDrawn();
        function plain(html) { return html.replace(/<div class="edNote">.*?<\/div>/g, '').replace(/&#8211;/g, '-').replace(/<[^>]*>/g, '').replace(/&nbsp;/g, ''); }
        """;

    // ---------------------------------------------------------------- the page

    [Fact]
    public void Each_setting_is_changed_at_once_said_in_every_save_and_taken_back_by_undo()
    {
        const string Says = "(function () { var l = whatAFileSays(theDesignWritten(theDesign())).menuLook; return [l.TextSize, l.GameNames, l.TheHeading, l.ButtonShape, l.Corner].join(' ') + ' / ' + [DISC.look.names, DISC.look.headingHidden, DISC.look.corner].join(' '); }())";

        Assert.Equal(
            "AsItIs AsListed Shown Square Top / listed false top"
                + " | Larger Capitals Hidden Round Bottom / capitals true bottom"
                + " | AsItIs AsListed Shown Square Top / listed false top",
            Ask($"(function () {{ var out = [{Says}]; edLook('TextSize', 'Larger'); edLook('GameNames', 'Capitals'); edLook('TheHeading', 'Hidden'); edLook('ButtonShape', 'Round'); edLook('Corner', 'Bottom');"
                + $" out.push({Says}); while (arranging.undo.length > 0) {{ edUndo(); }} out.push({Says}); return out.join(' | '); }}())"));
    }

    [Theory]
    [InlineData("GameNames", "Capitals", "main")]
    [InlineData("TheHeading", "Hidden", "main")]
    [InlineData("TextSize", "Larger", "main")]
    [InlineData("ButtonShape", "Round", "")]
    [InlineData("Corner", "Bottom", "")]
    [InlineData("GameNames", "AsListed", "")]
    public void The_screen_is_drawn_again_only_for_what_is_drawn_on_it(string says, string word, string drawn)
    {
        Assert.Equal(drawn, Ask($"(edLook('{says}', '{word}'), drawn.join(' '))"));
    }

    [Theory]
    [InlineData(MenuFont.Tahoma, false)]
    [InlineData(MenuFont.Georgia, false)]
    [InlineData(MenuFont.CourierNew, true)]
    public void Every_text_size_is_the_one_a_disc_is_written_in(MenuFont font, bool ownFont)
    {
        foreach (AMenuTextSize step in MenuTextSizes.All)
        {
            MenuLook look = MenuLook.Plain with { Font = font };
            AMenuTextSize size = MenuTextSizes.ForTheLetters(look with { TextSize = step.Which }, ownFont ? 0.6 : null);

            Assert.Equal(
                $"{size.HeadingPixels} {size.HeadingLinePixels} {size.ButtonPixels} {size.ButtonPixels}",
                Ask(
                    $"(edLook('TextSize', '{step.Which}'), (function () {{ var r = theRulesOfTheFont(theDesign()); return [/h1 .*?font-size: (\\d+)/.exec(r)[1], /line-height: (\\d+)/.exec(r)[1], /[.]btn .*?font-size: (\\d+)/.exec(r)[1], DISC.look.buttonSize].join(' '); }}()))",
                    look,
                    ownFont));
        }
    }

    [Fact]
    public void A_font_chosen_after_a_size_is_worn_at_that_size_and_the_size_after_a_font_keeps_the_font()
    {
        AMenuTextSize size = MenuTextSizes.ForTheLetters(MenuLook.Plain with { Font = MenuFont.Georgia, TextSize = MenuTextSize.Largest });
        string worn = $"Georgia {size.HeadingPixels} {size.ButtonPixels}";
        const string Says = "(function () { var f = theDesign().menuFont; return f.says + ' ' + f.heading + ' ' + f.button; }())";

        Assert.Equal(worn, Ask($"(edLook('TextSize', 'Largest'), edWearTheFont('Georgia'), {Says})"));
        Assert.Equal(worn, Ask($"(edWearTheFont('Georgia'), edLook('TextSize', 'Largest'), {Says})"));
    }

    // Each line as DiscWright writes it for the colour, or for none.
    [Theory]
    [InlineData("")]
    [InlineData("#FFD24A")]
    [InlineData("#101820")]
    public void Letters_of_any_colour_are_as_a_disc_is_written_in_them(string ink)
    {
        string rules = Ask($"theRulesOfLettersPutBack(theDesignOf({{ design: {{ menuInk: '{ink}' }} }}, true)).replace(/\\n/g, ' ')").ToUpperInvariant();
        string? chosen = ink.Length == 0 ? null : ink;
        string heading = chosen ?? MenuLook.TheHeadingsOwnInk;

        foreach (string rule in new[]
        {
            $"body {{ color: {heading}; }}",
            $".btn, #whereSays {{ color: {chosen ?? MenuLook.TheButtonsOwnInk}; }}",
            $".hint {{ {MenuLook.TheHintsStyle(chosen)} }}",
            $"#addOnNote, #whereNote {{ {MenuLook.TheNotesStyle(chosen)} }}",
            $".btn[data-keys] {{ border-color: {heading}; box-shadow: inset 0 0 0 1px {heading}; }}",
        })
        {
            Assert.Contains(Loose(rule), Loose(rules), StringComparison.Ordinal);
        }

        Assert.Equal(string.Empty, Ask("theRulesOfLettersPutBack({ pictures: [] })"));

        // A dimmer own colour may be written solid first and through after.
        static string Loose(string css) => css.ToUpperInvariant().Replace(" ", string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public void The_shapes_are_DiscWrights_own()
    {
        Assert.Equal(
            string.Join('|', MenuButtonShapes.All.Select(each => $"{each.Which} {each.CornerRadius} {each.WindowButtonRadius}")),
            Ask("(function () { var out = [], name; for (name in HOW_ROUND_A_SHAPE_IS) { out.push(name + ' ' + HOW_ROUND_A_SHAPE_IS[name].join(' ')); } return out.join('|'); }())"));
        Assert.Equal(
            ".corner { border-radius: 6px; } #shut, #tuck { border-radius: 5px; } ",
            Ask("theRulesOfTheShape({ menuLook: { ButtonShape: 'Rounded' } }).replace(/\\n/g, ' ')"));
    }

    // Every word DiscWright has is one the page knows, and the page has no other.
    [Fact]
    public void The_words_of_the_page_are_DiscWrights_own()
    {
        Assert.Equal(
            $"TextSize {string.Join(' ', MenuTextSizes.All.Select(each => each.Which))}"
                + $"|GameNames {string.Join(' ', MenuNamesChoices.All.Select(each => each.Which))} : {string.Join(' ', MenuNamesChoices.All.Select(each => each.ForThePage))}"
                + "|TheHeading Shown Hidden : false true"
                + $"|ButtonShape {string.Join(' ', MenuButtonShapes.All.Select(each => each.Which))}"
                + "|Corner Top Bottom : top bottom",
            Ask("(function () { var out = [], at, one; for (at = 0; at < WHAT_A_LOOK_SAYS.length; at++) { one = WHAT_A_LOOK_SAYS[at]; out.push(one.says + ' ' + one.each.join(' ') + (one.is ? ' : ' + one.is.join(' ') : '')); } return out.join('|'); }())"));
    }

    [Theory]
    [InlineData("{ TextSize: 'Huge', Corner: 'Bottom' }", "Corner=Bottom")]
    [InlineData("{ TextSize: 4, ButtonShape: 'red; }' }", "null")]
    [InlineData("'Larger'", "null")]
    [InlineData("null", "null")]
    public void Nothing_but_those_words_is_taken(string given, string kept)
    {
        Assert.Equal(kept, Ask("(function () { var l = theLookOf(" + given + "), out = [], n; for (n in l) { out.push(n + '=' + l[n]); } return l ? out.join(' ') : 'null'; }())"));
    }

    [Theory]
    [InlineData("edTheTextSizesRow()", "Text size[-]As it is[+](Reset)")]
    [InlineData("(edLook('TextSize', 'Largest'), edTheTextSizesRow())", "Text size[-]Largest(+)[Reset]")]
    [InlineData("(edLook('TextSize', 'Smaller'), edTheTextSizesRow())", "Text size(-)Smaller[+][Reset]")]
    [InlineData("edTheNamesRow()", "Names[As listed*][All capitals][All small][First capitals]")]
    [InlineData("edTheHeadingShownRow()", "Main menu[Shown*][Not shown]")]
    [InlineData("edTheShapeRow()", "Shape[Square*][Rounded][Round]")]
    [InlineData("edTheCornerRow(theDesign())", "Corner[Top*][Bottom]")]
    [InlineData("edTheCornerRow({ corner: { left: 1, top: 1 } })", "")]
    [InlineData("(edHasABackground = function () { return true; }, edTheFitsRow())", "Fits[Fill*][Fit][Stretch][Tile]")]
    [InlineData("(edHasABackground = function () { return false; }, edTheFitsRow())", "")]
    public void The_rows_show_what_is_worn(string row, string shown)
    {
        Assert.Equal(shown, Ask("plain(" + row + ")").Replace(" [", "[", StringComparison.Ordinal).Replace(" (", "(", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Tile", "fit=Tile")]
    [InlineData("Fill", "nothing")]
    public void Another_way_to_fit_is_asked_of_DiscWright(string how, string asked)
    {
        Assert.Equal(asked, Ask("(function () { var asked = 'nothing'; edTell = function () {}; edAskDiscWright = function (what, says) { asked = what + '=' + says; return true; }; edFitTheBackground('" + how + "'); return asked; }())"));
    }

    [Fact]
    public void Each_is_under_the_part_it_belongs_to_and_a_part_from_a_file_leaves_them_alone()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js")).ReplaceLineEndings("\n");

        foreach ((string part, string row) in new[]
        {
            ("edTheButtonsOwn", "edTheTextSizesRow()"), ("edTheHeadingsOwn", "edTheHeadingShownRow()"), ("edTheListsOwn", "edTheNamesRow()"),
            ("edTheSmallButtonsOwn", "edTheShapeRow()"), ("edTheSmallButtonsOwn", "edTheCornerRow(design)"), ("edBackgroundTools", "edTheFitsRow()"),
        })
        {
            int from = editor.IndexOf("function " + part + "(", StringComparison.Ordinal);
            Assert.Contains(row, editor[from..editor.IndexOf("\n}\n", from, StringComparison.Ordinal)], StringComparison.Ordinal);
        }

        Assert.Contains("oneOfARow(\"Letters\", \"menu.menuInk\", \"As shown\")", editor, StringComparison.Ordinal);
        Assert.Contains("        got.design.menuLook = design.menuLook;", editor, StringComparison.Ordinal);
    }

    // -------------------------------------------------------------- the window

    [Fact]
    public void The_window_takes_each_and_the_undo_of_it_and_the_page_is_not_told_it_fell_behind()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();
        MenuLook chosen = MenuLook.Plain with
        {
            TextSize = MenuTextSize.Larger, Names = MenuNames.SmallLetters, HeadingHidden = true, ButtonShape = MenuButtonShape.Round, CornerAtTheBottom = true,
        };

        page.Take(Saying(chosen));
        Assert.Equal(chosen, screen.Look.AllOfIt());
        Assert.Equal(chosen, screen.Options.Look);
        Assert.Equal(written, page.WhatItIsWrittenFrom());

        page.Take(Saying(MenuLook.Plain));
        Assert.Equal(MenuLook.Plain, screen.Look.AllOfIt());
        Assert.Equal(written, page.WhatItIsWrittenFrom());
    }

    [Fact]
    public void What_the_window_was_given_meanwhile_is_left_and_the_rest_is_taken()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        screen.Look.TheMenusTextSize = MenuTextSizes.For(MenuTextSize.Largest);
        page.Take(Saying(MenuLook.Plain));
        Assert.Equal(MenuTextSize.Largest, screen.Look.AllOfIt().TextSize);

        page.Take(Saying(MenuLook.Plain with { TextSize = MenuTextSize.Smaller, Names = MenuNames.Capitals }));
        Assert.Equal(MenuTextSize.Largest, screen.Look.AllOfIt().TextSize);
        Assert.Equal(MenuNames.Capitals, screen.Look.AllOfIt().Names);
        Assert.NotEqual(written, page.WhatItIsWrittenFrom());
    }

    [Theory]
    [InlineData("{ \"menuLook\": { \"TextSize\": \"Huge\", \"Corner\": 4, \"TheHeading\": \"\" } }", true)]
    [InlineData("{ \"menuLook\": { \"TextSize\": \"3\" } }", true)]
    [InlineData("{ \"menuLook\": \"Larger\" }", false)]
    [InlineData("{ }", false)]
    [InlineData("[]", false)]
    [InlineData("not json", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Any_other_word_leaves_the_look_as_it_was(string? saved, bool says)
    {
        MenuLook look = MenuLook.Plain with { TextSize = MenuTextSize.Larger, CornerAtTheBottom = true };

        Assert.Equal(says ? look : null, TheLookSaidOnThePage.In(saved, look));
    }

    [Fact]
    public void A_colour_chosen_on_the_page_is_taken_and_none_is_the_letters_own_again()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        page.Take("{ \"format\": 1, \"menuInk\": \"\" }");
        Assert.Null(screen.Look.MenuInk);
        page.Take("{ \"format\": 1, \"menuInk\": \"#FFD24A\" }");
        Assert.Equal("#ffd24a", screen.Look.MenuInk);
        Assert.Equal(written, page.WhatItIsWrittenFrom());
        page.Take("{ \"format\": 1, \"menuInk\": \"\" }");
        Assert.Null(screen.Look.MenuInk);
        Assert.Equal(string.Empty, screen.Look.MenuInkText);
    }

    [Fact]
    public void Another_way_to_fit_is_put_on_the_disc_and_no_other_word_is()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        WhatThePageSays page = new(screen);

        Assert.Null(page.TakeAWayToFit("Tile"));
        Assert.Equal(BackgroundFit.Tile, screen.Artwork.HowTheBackgroundFits?.How);
        Assert.Null(page.TakeAWayToFit("C:\\somewhere"));
        Assert.Equal(BackgroundFit.Tile, screen.Artwork.HowTheBackgroundFits?.How);
    }

    [Fact]
    public void Only_the_page_that_arranges_is_told_the_look_in_words()
    {
        MenuFacts facts = TheFacts(MenuLook.Plain with { TextSize = MenuTextSize.Largest, CornerAtTheBottom = true }, false) with { BackdropFits = BackgroundFit.Stretch };

        string page = MenuWriter.MenuPage(facts);
        Assert.Contains("    menuLook: {TextSize: \"Largest\", GameNames: \"AsListed\", TheHeading: \"Shown\", ButtonShape: \"Square\", Corner: \"Bottom\"},", page, StringComparison.Ordinal);
        Assert.Contains("    backgroundFits: \"Stretch\",", page, StringComparison.Ordinal);

        string disc = MenuWriter.MenuPage(facts with { Arranging = false, OnlyOneAtATime = true });
        Assert.DoesNotContain("menuLook", disc, StringComparison.Ordinal);
        Assert.DoesNotContain("backgroundFits", disc, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------------ asking

    private static string Saying(MenuLook look) =>
        "{ \"format\": 1, \"menuLook\": { " + string.Join(", ", TheLookSaidOnThePage.InWords(look).Select(each => $"\"{each.Name}\": \"{each.Word}\"")) + " } }";

    private static MenuFacts TheFacts(MenuLook look, bool ownFont) => new(
        "HOLLOW KNIGHT", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], false,
        Look: look, Arranging: true, HasAFontOfItsOwn: ownFont, OwnFontsCapHeight: ownFont ? 0.6 : null);

    private string Ask(string expression, MenuLook? look = null, bool ownFont = false)
    {
        string page = MenuWriter.MenuPage(TheFacts(look ?? MenuLook.Plain, ownFont)).ReplaceLineEndings("\n");
        int from = page.IndexOf("var DISC = ", StringComparison.Ordinal);
        string disc = page[from..(page.IndexOf("\n};", from, StringComparison.Ordinal) + 3)];
        string script = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            script,
            "<job><script language=\"JScript\" src=\"menu.js\"/><script language=\"JScript\" src=\"design.js\"/><script language=\"JScript\" src=\"editor.js\"/><script language=\"JScript\">\n"
                + disc + "\n" + ThePage + "\nWScript.StdOut.Write(String(" + expression + "));\n</script></job>",
            Encoding.Unicode);

        using Process asking = Process.Start(new ProcessStartInfo("cscript.exe", ["//nologo", script]) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true })!;
        string said = asking.StandardOutput.ReadToEnd();
        string wrong = asking.StandardError.ReadToEnd();
        asking.WaitForExit();

        Assert.True(wrong.Length == 0 && asking.ExitCode == 0, wrong + said);

        return said;
    }
}
