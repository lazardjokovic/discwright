using DiscWright.Core;
using DiscWright.Linux.ThePage;
using DiscWright.Menu;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>Files named in the page a menu is arranged in, and the page made ready for an engine of today.</summary>
public class WhatThePageIsGiven
{
    [Theory]
    [InlineData("/home/me/a.png", @"\\linux\home\me\a.png")]
    [InlineData("/home/me/a & b 'ç'.png", @"\\linux\home\me\a & b 'ç'.png")]
    [InlineData("/", @"\\linux\")]
    public void A_file_goes_in_as_one_on_a_computer_called_linux_and_comes_back(string here, string there)
    {
        Assert.Equal(there, PathsInThePage.Into(here));
        Assert.Equal(here, PathsInThePage.OutOf(there));
    }

    [Theory]
    [InlineData(@"C:\Users\me\a.png")]
    [InlineData(@"\\server\pictures\a.png")]
    [InlineData("AUTORUN/music.mp3")]
    [InlineData("")]
    public void What_is_no_file_of_this_computer_stays_as_it_is(string said)
    {
        Assert.Equal(said, PathsInThePage.Into(said));
        Assert.Equal(said, PathsInThePage.OutOf(said));
    }

    [Theory]
    [InlineData("border")]
    [InlineData("video")]
    [InlineData("picture")]
    [InlineData("pictureLit")]
    [InlineData("pictureOff")]
    [InlineData("file")]
    public void Every_file_a_design_names_is_turned_and_comes_back(string key)
    {
        string design = $$"""{"{{key}}": "/home/me/a \"b\" c.png", "left": 5}""";
        string turned = PathsInThePage.TextInto(design);

        Assert.Equal($$"""{"{{key}}": "\\\\linux\\home\\me\\a \"b\" c.png", "left": 5}""", turned);
        Assert.Equal(design, PathsInThePage.TextOutOf(turned));
    }

    [Fact]
    public void In_the_page_itself_a_letter_written_as_a_number_stays_one() =>
        Assert.Equal(
            """design: {pictures: [{file: "\\\\linux\\home\\me\\a \x26 b.png", left: 1}]}""",
            PathsInThePage.TextInto("""design: {pictures: [{file: "/home/me/a \x26 b.png", left: 1}]}"""));

    [Theory]
    [InlineData("""{"heading": "/ The Long Way /"}""")]
    [InlineData("""{"file": "design/1.png"}""")]
    [InlineData("""{"file": "C:\\Users\\me\\a.png"}""")]
    [InlineData("""// file, and nothing else""")]
    [InlineData("/home/me/a.png\n/home/me/b.png")]
    public void Nothing_else_is_taken_for_a_file(string text) => Assert.Equal(text, PathsInThePage.TextInto(text));

    [Fact]
    public void A_note_that_is_only_a_path_is_turned_whole()
    {
        Assert.Equal(@"\\linux\home\me\a.png", PathsInThePage.TextInto("/home/me/a.png"));
        Assert.Equal("/home/me/a.png", PathsInThePage.TextOutOf(@"\\linux\home\me\a.png"));
        Assert.Equal("/home/me/a.png\r\n", PathsInThePage.TextOutOf("\\\\linux\\home\\me\\a.png\r\n"));
    }

    private static string Written(bool arranging, bool noFrame = false) =>
        MenuWriter.MenuPage(new MenuFacts("Tom & Jerry", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: false)
            with { Arranging = arranging, Look = MenuLook.Plain with { NoFrame = noFrame } });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_page_runs_in_an_engine_of_today(bool arranging)
    {
        string ready = AMenuForThisEngine.Of(Written(arranging), "/key/own/");

        Assert.StartsWith("<!doctype html>", ready, StringComparison.Ordinal);
        Assert.DoesNotContain("<hta:application", ready, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("language=\"JScript\"", ready, StringComparison.Ordinal);
        Assert.DoesNotContain("X-UA-Compatible", ready, StringComparison.Ordinal);

        // Ours before the first of its scripts, and after the last.
        Assert.Equal(ready.IndexOf("<script", StringComparison.Ordinal), ready.IndexOf("<script src=\"/key/own/windows.js\">", StringComparison.Ordinal));
        Assert.Equal(ready.LastIndexOf("<script", StringComparison.Ordinal), ready.LastIndexOf("<script src=\"/key/own/hooks.js\">", StringComparison.Ordinal));
    }

    [Fact]
    public void Its_window_is_called_what_the_page_says_and_only_the_arranging_one_grows()
    {
        Assert.Equal(new AMenuForThisEngine.ItsWindow("Tom & Jerry", HasABar: true, MayBeMadeBigger: true), AMenuForThisEngine.WindowOf(Written(true)));
        Assert.Equal(new AMenuForThisEngine.ItsWindow("Tom & Jerry", HasABar: true, MayBeMadeBigger: false), AMenuForThisEngine.WindowOf(Written(false)));
    }

    [Fact]
    public void A_menu_without_a_frame_has_no_bar() =>
        Assert.False(AMenuForThisEngine.WindowOf(Written(arranging: false, noFrame: true)).HasABar);
}
