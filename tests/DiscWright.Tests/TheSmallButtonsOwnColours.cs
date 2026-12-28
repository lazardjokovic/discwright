using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Colours for the small buttons alone: what a design keeps of them, what the
/// menu draws, and that what nobody chose stays as it was.
/// </summary>
/// <remarks>xniwo, discwright#98, 28 December 2026, asked for them.</remarks>
public sealed class TheSmallButtonsOwnColours : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwsmall_" + Guid.NewGuid().ToString("N")[..8]);

    public TheSmallButtonsOwnColours()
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

    // 2.4.0 reads 4 and would have opened such a look without it and without
    // a word. Checked on the page and in the app, which write files alike.
    [Theory]
    [InlineData("""{"smallButtons": {"colour": "#aa0000"}}""", 5)]
    [InlineData("""{"smallButtons": {"opacity": 0}}""", 5)]
    [InlineData("""{"smallButtons": {"colour": "red"}}""", 1)]
    [InlineData("""{"smallButtons": {}}""", 1)]
    [InlineData("""{"smallButtons": {"colour": ""}, "fade": true}""", 3)]
    [InlineData("""{"smallButtons": {"edge": "#112233"}, "scanlines": 3}""", 5)]
    public void An_app_that_would_leave_it_out_is_told_it_is_too_old(string design, int format)
    {
        Assert.Equal(format, MenuDesign.Read(design)?.TheFormatItNeeds ?? 1);
        Assert.Equal(format.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("theFormatADesignNeeds(" + design + ")"));
        Assert.Contains("\"format\": " + format, Ask("theDesignWritten(theDesignOf({ design: " + design + " }, true))"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"colour": "#AA0000", "opacity": 40, "edge": "#00BB00", "words": "#0000CC"}""", "#aa0000 40 #00bb00 #0000cc")]
    [InlineData("""{"colour": "#AA0000"}""", "#aa0000 - - -")]
    [InlineData("""{"opacity": 400, "edge": "expression(alert(1))"}""", "- 100 - -")]
    [InlineData("""{"opacity": "40", "words": "#0000CC"}""", "- - - #0000cc")]
    public void They_are_read_and_written_the_same_by_the_app_and_by_the_page(string given, string expected)
    {
        MenuDesign read = MenuDesign.Read("{\"smallButtons\": " + given + "}")!;

        Assert.Equal(expected, Said(read));
        Assert.Equal(expected, Said(MenuDesign.Read(read.Written())!));
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.NotEqual(new MenuDesign(), read);
        Assert.Equal(expected, Said(MenuDesign.Read(Ask("theDesignWritten(theDesignOf({ design: { smallButtons: " + given + " } }, true))"))!));
    }

    private static string Said(MenuDesign design)
    {
        DesignSmallButtons small = design.SmallButtons!;

        return string.Join(' ', new[] { small.Colour, small.Opacity?.ToString(System.Globalization.CultureInfo.InvariantCulture), small.Edge, small.Words }.Select(each => each ?? "-"));
    }

    [Fact]
    public void A_design_that_says_nothing_of_them_is_written_and_drawn_as_it_was()
    {
        Assert.DoesNotContain("smallButtons", new MenuDesign(Fade: true).Written(), StringComparison.Ordinal);
        Assert.Equal("[][]", Ask("'[' + theRulesTheSmallButtonsWear(null, 85) + '][' + theRulesTheSmallButtonsWear(theDesignOf({ design: { fade: true } }, true), 85) + ']'"));
    }

    // What each choice says of a small button, and only that.
    [Theory]
    [InlineData("colour: '#204060'", "background: #204060; background: rgba(32, 64, 96, 0.85); border-color: #6E8398; color: #D7DDE2;")]
    [InlineData("colour: '#F0F0F0', opacity: 100", "background: #F0F0F0; border-color: #9C9C9C; color: #2B2B2B;")]
    [InlineData("colour: '#204060', opacity: 0", "background: transparent; border-color: #6E8398; color: #D7DDE2;")]
    [InlineData("opacity: 30", "background: #060E11; background: rgba(6, 14, 17, 0.30);")]
    [InlineData("edge: '#FF0000'", "border-color: #FF0000;")]
    [InlineData("words: '#FF0000'", "color: #FF0000;")]
    public void Each_choice_changes_what_it_is_for(string own, string expected)
    {
        string rules = Rules("smallButtons: { " + own + " }");

        foreach (string button in new[] { "mute", "sums", "discManual", "discExtras", "openDisc", "tuck", "shut" })
        {
            Assert.Contains("#" + button + " { " + expected + " }", rules, StringComparison.OrdinalIgnoreCase);
        }

        // The cross is red under the pointer whatever it wears.
        Assert.DoesNotContain("#shut:hover", rules, StringComparison.Ordinal);
    }

    // The list's buttons in a colour of their own still give the small ones
    // everything nobody chose for them.
    [Fact]
    public void How_solid_alone_keeps_the_colour_they_follow()
    {
        Assert.Contains("#mute { background: #204060; background: rgba(32, 64, 96, 0.30); }", Rules("buttons: { colour: '#204060' }, smallButtons: { opacity: 30 }"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void One_with_a_picture_is_left_to_its_picture()
    {
        string rules = Rules("icons: { sound: { picture: 'C:/s.png' } }, smallButtons: { colour: '#204060' }");

        Assert.DoesNotContain("#mute", rules, StringComparison.Ordinal);
        Assert.Contains("#sums {", rules, StringComparison.Ordinal);
    }

    // Off, busy and dead keep the fainter look that says so.
    [Fact]
    public void One_that_is_off_is_fainter_than_one_that_is_on()
    {
        string rules = Rules("smallButtons: { colour: '#000000', words: '#FFFFFF' }");

        Assert.Contains("#mute.off, #mute.busy, #mute.dead { color: #737373;", rules, StringComparison.OrdinalIgnoreCase);
    }

    private string Rules(string design) => Ask("theRulesTheSmallButtonsWear(theDesignOf({ design: { " + design + " } }, true), 85)");

    [Fact]
    public void They_go_on_the_disc_and_only_when_chosen()
    {
        Assert.Contains("smallButtons", OnTheDisc(new MenuDesign(SmallButtons: new DesignSmallButtons("#aa0000", 40, null, "#0000cc"))), StringComparison.Ordinal);
        Assert.DoesNotContain("smallButtons:", OnTheDisc(new MenuDesign(Fade: true)), StringComparison.Ordinal);
    }

    private static string OnTheDisc(MenuDesign design) =>
        MenuWriter.MenuPage(new MenuFacts("Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true) with { Design = design });

    private string Ask(string expression, string first = "")
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n    " + first + "\n    WScript.Echo(String(" + expression + "));\n  </script>\n</job>\n",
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
