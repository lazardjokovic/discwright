using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.ViewModels;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// "No frame", on the page a menu is arranged in: the window's own tick for
/// it, where a border's shape and round corners are chosen, which only a menu
/// with no frame can have.
/// </summary>
/// <remarks>
/// The page told somebody to choose it and had nowhere to. Agreed by the
/// owner on 11 December 2026 as one of the buttons that page should have.
/// </remarks>
public sealed class TheFrameOnThePage : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwframe_" + Guid.NewGuid().ToString("N")[..8]);

    public TheFrameOnThePage()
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

    // The page as far as this asks of it. said() is the design's word, the
    // look's, whether the cross shows, how far down the list starts and which
    // menu Try it would open.
    private const string ThePage = """
        var things = { shut: { style: { display: 'none' } }, tuck: { style: { display: 'none' } } };
        el = function (id) { return things[id]; };
        edDraw = edDrawLines = edDrawChosen = edSay = edSave = edDrawTools = edDrawTheOutside = wearTheDesign = edDrawAGamesScreen = function () {};
        edB = function (words, does, on) { return '[' + words + (on ? '*' : '') + ']'; };
        PANEL_AS_IT_COMES = { width: 240, paddingTop: '' };
        DISC = { look: { frame: 'window', listOn: 'right' }, design: { pictures: [] } };
        edWithWhatIsTheWindows(DISC.design);
        arranging.drawnInTheLook = edTheLookDrawn();
        function said() { return [theDesign().menuFrame, DISC.look.frame, things.shut.style.display, things.tuck.style.display, PANEL_AS_IT_COMES.paddingTop, edTheMenuToTry()].join(' '); }
        function row() { return edTheFramesRow().replace(/<[^>]*>/g, ''); }
        """;

    [Fact]
    public void Pressing_it_takes_the_frame_off_and_one_undo_puts_it_back()
    {
        Assert.Equal(
            "window window none none  menu.hta | Window[With a frame*][No frame]"
                + " | none none block block 40px menu-other-frame.hta | Window[With a frame][No frame*]"
                + " | window window none none  menu.hta | none none block block 40px menu-other-frame.hta",
            Ask("(function () { var out = [said(), row()]; edFrameTheMenu('none'); out.push(said(), row()); edUndo(); out.push(said()); edRedo(); out.push(said()); return out.join(' | '); }())"));
    }

    [Fact]
    public void A_menu_that_came_with_no_frame_is_given_one_and_tried_with_one()
    {
        Assert.Equal(
            "none none block block 40px menu.hta | window window none none  menu-other-frame.hta | none none block block 40px menu.hta",
            Ask("(function () { var out = []; DISC.look.frame = 'none'; things.shut.style.display = things.tuck.style.display = 'block'; PANEL_AS_IT_COMES.paddingTop = '40px';"
                + " edWithWhatIsTheWindows(DISC.design); out.push(said()); edFrameTheMenu('window'); out.push(said()); edFrameTheMenu('none'); out.push(said()); return out.join(' | '); }())"));
    }

    [Theory]
    [InlineData("windowButtons", "")]
    [InlineData("icon.close", "")]
    [InlineData("several", "")]
    [InlineData("border", "border")]
    [InlineData("panel", "panel")]
    public void Close_and_minimise_are_not_left_chosen_when_the_frame_comes_back(string chosen, string then)
    {
        Assert.Equal("[" + then + "]", Ask("(function () { edFrameTheMenu('none'); arranging.part = '" + chosen + "'; edFrameTheMenu('window'); return '[' + arranging.part + ']'; }())"));
    }

    [Fact]
    public void Starting_again_leaves_the_frame_as_it_was_chosen()
    {
        Assert.Equal("none none block block 40px menu-other-frame.hta", Ask("(function () { edFrameTheMenu('none'); edStartAgain(); return said(); }())"));
    }

    [Fact]
    public void The_border_and_the_whole_menu_both_have_it_and_neither_sends_anybody_elsewhere()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));

        Assert.Equal(3, editor.Split("edTheFramesRow()").Length - 1);
        Assert.DoesNotContain("Choose \\\"No window frame", editor, StringComparison.Ordinal);
    }

    [Fact]
    public void What_the_page_says_is_read_from_beside_the_design_and_a_design_passes_over_it()
    {
        Assert.True(TheFrameSaidOnThePage.IsLeftOutIn("{ \"menuFrame\": \"none\" }"));
        Assert.False(TheFrameSaidOnThePage.IsLeftOutIn("{ \"menuFrame\": \"window\" }"));

        foreach (string? nothing in new[] { "{ \"menuFrame\": \"no\" }", "{ \"menuFrame\": true }", "{ \"format\": 1 }", "not json", null })
        {
            Assert.Null(TheFrameSaidOnThePage.IsLeftOutIn(nothing));
        }

        Assert.Null(MenuDesign.Read("{ \"format\": 1, \"menuFrame\": \"none\" }"));
        Assert.Equal("undefined window undefined", Ask("[theDesignOf({ design: { menuFrame: 'no' } }, true).menuFrame, theDesignOf({ design: { menuFrame: 'window' } }, true).menuFrame, theDesignOf({ design: {} }, true).menuFrame].join(' ').replace(/^ /, 'undefined ').replace(/ $/, ' undefined')"));
    }

    [Fact]
    public void The_windows_tick_follows_the_page_and_the_page_is_not_told_it_fell_behind()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        page.Take(Saying("window"));
        Assert.False(screen.Look.MenuWithoutAFrame);

        page.Take(Saying("none"));
        Assert.True(screen.Look.MenuWithoutAFrame);
        Assert.True(screen.Options.Look?.NoFrame);
        Assert.Equal(written, page.WhatItIsWrittenFrom());

        page.Take(Saying("window"));
        Assert.False(screen.Look.MenuWithoutAFrame);
        Assert.Equal(written, page.WhatItIsWrittenFrom());
    }

    [Fact]
    public void A_tick_in_the_window_is_not_undone_by_the_pages_next_save_of_something_else()
    {
        MakeADisc screen = AFontOfOnesOwn.TheScreen(null);
        WhatThePageSays page = new(screen);
        string written = page.WhatItIsWrittenFrom();

        screen.Look.MenuWithoutAFrame = true;
        Assert.NotEqual(written, page.WhatItIsWrittenFrom());

        page.Take(Saying("window"));
        Assert.True(screen.Look.MenuWithoutAFrame);

        // Another page, opened from what is here now, is not behind.
        page.Opened();
        string second = page.WhatItIsWrittenFrom();
        page.Take(Saying("window"));
        Assert.False(screen.Look.MenuWithoutAFrame);
        Assert.Equal(second, page.WhatItIsWrittenFrom());
    }

    private static string Saying(string frame) => "{ \"format\": 1, \"menuHeading\": \"\", \"menuFrame\": \"" + frame + "\" }";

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
