using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The menu's own sounds: one for moving to another button, one for pressing
/// one. xniwo, discwright#98, 30 November 2026. Silent unless chosen, the
/// owner's choice.
/// </summary>
/// <remarks>
/// The deciding is in menu.js and runs here under cscript against a player
/// that writes down what it was asked, since the real one makes a noise and
/// may not be on a test machine at all. The page's wiring is read as text,
/// and the real thing is driven in the real menu by the lab's keys-207.ps1.
/// </remarks>
public sealed class TheMenusSounds : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwsounds_" + Guid.NewGuid().ToString("N")[..8]);

    public TheMenusSounds()
    {
        Directory.CreateDirectory(_folder);
        File.Copy(Repository.File("src", "DiscWright.Menu", "menu.js"), Path.Combine(_folder, "menu.js"));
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

    // ---------------------------------------------------- what makes a sound

    [Theory]
    [InlineData("A", "btn", "", "yes")]
    [InlineData("A", "btn next", "", "yes")]
    [InlineData("A", "btn here", "", "yes")]
    [InlineData("DIV", "corner", "mute", "yes")]
    [InlineData("DIV", "corner wing", "openDisc", "yes")]
    [InlineData("DIV", "corner off", "mute", "yes")]
    [InlineData("DIV", "", "shut", "yes")]
    [InlineData("DIV", "", "tuck", "yes")]
    // Nothing happens, so nothing sounds.
    [InlineData("A", "btn dead", "", "no")]
    [InlineData("A", "btn next dead", "", "no")]
    [InlineData("DIV", "corner busy", "sums", "no")]
    [InlineData("DIV", "corner dead", "sums", "no")]
    // Not buttons at all.
    [InlineData("SPAN", "", "doIt", "no")]
    [InlineData("DIV", "", "panel", "no")]
    [InlineData("A", "", "", "no")]
    [InlineData("A", "btnlike", "", "no")]
    public void Only_a_button_that_does_something_makes_the_pressing_sound(string tag, string classes, string id, string sounds)
    {
        Assert.Equal(sounds, Ask($"isAButtonThatPresses('{tag}', '{classes}', '{id}') ? 'yes' : 'no'"));
    }

    // ---------------------------------------------------- the player

    // A player that writes down what it was asked, shaped like Windows Media
    // Player's: settings, URL and controls.
    private const string AWrittenDownPlayer =
        "var said = []; function aPlayer() { var p = { settings: {}, controls: {"
        + " stop: function () { said.push('stop'); }, play: function () { said.push('play from ' + p.controls.currentPosition); } } };"
        + " return p; }";

    [Fact]
    public void A_sound_is_loaded_waiting_and_not_played()
    {
        string said = Ask(
            "(function () { " + AWrittenDownPlayer
            + " var p = aSoundPlayer('D:" + @"\\" + "AUTORUN" + @"\\" + "move.wav', aPlayer);"
            + " return p.URL + '|' + p.settings.autoStart + '|' + p.settings.volume + '|' + said.join(','); }())");

        Assert.Equal(@"D:\AUTORUN\move.wav|false|80|", said);
    }

    [Theory]
    [InlineData("''")]
    [InlineData("null")]
    public void No_sound_on_the_disc_is_no_player_and_no_player_is_asked_for(string where)
    {
        string said = Ask(
            "(function () { var made = 0; var p = aSoundPlayer(" + where + ", function () { made++; return {}; });"
            + " return (p === null ? 'none' : 'a player') + '|' + made; }())");

        Assert.Equal("none|0", said);
    }

    [Fact]
    public void No_Media_Player_on_the_machine_is_a_silent_menu_and_not_a_broken_one()
    {
        string said = Ask(
            "(function () { var p = aSoundPlayer('D:/move.wav', function () { throw new Error('no WMPlayer.OCX'); });"
            + " playASound(p); return p === null ? 'silent' : 'a player'; }())");

        Assert.Equal("silent", said);
    }

    [Fact]
    public void Plays_from_the_start_cutting_short_the_one_before()
    {
        // Twice in a row, as a held arrow does: each time stopped, back to
        // the start, and played, so it is a sound per button and not a queue.
        string said = Ask(
            "(function () { " + AWrittenDownPlayer
            + " var p = aSoundPlayer('D:/move.wav', aPlayer); p.controls.currentPosition = 0.04;"
            + " playASound(p); p.controls.currentPosition = 0.02; playASound(p); return said.join(','); }())");

        Assert.Equal("stop,play from 0,stop,play from 0", said);
    }

    [Fact]
    public void A_sound_that_will_not_play_is_not_worth_a_word()
    {
        string said = Ask(
            "(function () { playASound(null); playASound({ controls: { stop: function () { throw new Error('gone'); } } });"
            + " return 'still here'; }())");

        Assert.Equal("still here", said);
    }

    // ---------------------------------------------------- the page

    // ---------------------------------------------------- how loud
    //
    // xniwo, discwright#98, 8 December 2026: "Volume control for music/menu
    // effects within settings". The page is given a figure for each and
    // plays at it, and at what it always played at when the figure is not
    // one a player takes, or is not there, as on a disc from before.

    [Theory]
    [InlineData("0", 0)]
    [InlineData("1", 1)]
    [InlineData("15", 15)]
    [InlineData("30", 30)]
    [InlineData("35", 35)]
    [InlineData("55", 55)]
    [InlineData("75", 75)]
    [InlineData("80", 80)]
    [InlineData("90", 90)]
    [InlineData("99", 99)]
    [InlineData("100", 100)]
    public void A_whole_number_the_player_takes_is_what_it_plays_at(string asked, int plays)
    {
        Assert.Equal($"{plays}|{plays}", Ask($"theVolume({asked}, 55) + '|' + theVolume({asked}, 80)"));
    }

    [Theory]
    [InlineData("undefined")]
    [InlineData("null")]
    [InlineData("''")]
    [InlineData("'55'")]
    [InlineData("'loud'")]
    [InlineData("-1")]
    [InlineData("101")]
    [InlineData("1000")]
    [InlineData("54.5")]
    [InlineData("0.5")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("-Infinity")]
    [InlineData("true")]
    [InlineData("false")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("[40]")]
    [InlineData("new Number(40)")]
    [InlineData("function () { return 40; }")]
    public void Anything_else_is_what_the_menu_always_played_at(string asked)
    {
        Assert.Equal("55|80|0", Ask($"theVolume({asked}, 55) + '|' + theVolume({asked}, 80) + '|' + theVolume({asked}, 0)"));
    }

    [Fact]
    public void Every_figure_from_nothing_to_all_of_it_is_taken_as_it_is()
    {
        string said = Ask(
            "(function () { var bad = [], at; for (at = 0; at <= 100; at++) { if (theVolume(at, 55) !== at) { bad.push(at); } }"
            + " return 'wrong: ' + bad.join(','); }())");

        Assert.Equal("wrong:", said);
    }

    [Theory]
    [InlineData("30")]
    [InlineData("55")]
    [InlineData("80")]
    [InlineData("90")]
    [InlineData("100")]
    public void A_sound_is_loaded_at_the_loudness_the_disc_says(string volume)
    {
        string said = Ask(
            "(function () { " + AWrittenDownPlayer
            + " var p = aSoundPlayer('D:/move.wav', aPlayer, " + volume + ");"
            + " return p.URL + '|' + p.settings.autoStart + '|' + p.settings.volume + '|' + said.join(','); }())");

        Assert.Equal($"D:/move.wav|false|{volume}|", said);
    }

    [Theory]
    [InlineData("undefined")]
    [InlineData("null")]
    [InlineData("'100'")]
    [InlineData("150")]
    [InlineData("-5")]
    public void A_sound_on_a_disc_that_says_nothing_of_it_or_nonsense_is_as_loud_as_it_always_was(string volume)
    {
        string said = Ask(
            "(function () { " + AWrittenDownPlayer
            + " var p = aSoundPlayer('D:/move.wav', aPlayer, " + volume + "); return String(p.settings.volume); }())");

        Assert.Equal("80", said);
    }

    [Fact]
    public void Two_sounds_of_one_disc_are_as_loud_as_each_other_and_a_silent_one_is_still_none()
    {
        string said = Ask(
            "(function () { " + AWrittenDownPlayer
            + " var a = aSoundPlayer('D:/move.wav', aPlayer, 30), b = aSoundPlayer('D:/press.wav', aPlayer, 30), c = aSoundPlayer('', aPlayer, 30);"
            + " return a.settings.volume + '|' + b.settings.volume + '|' + (c === null ? 'none' : 'a player'); }())");

        Assert.Equal("30|30|none", said);
    }

    private static string ThePage() =>
        File.ReadAllText(Repository.File("src", "DiscWright.Menu", "menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

    [Fact]
    public void The_page_loads_both_from_the_disc_with_players_of_their_own()
    {
        string page = ThePage();

        Assert.Contains("loadTheSounds();", page[page.IndexOf("function start()", StringComparison.Ordinal)..], StringComparison.Ordinal);
        Assert.Contains("sounds.move = aSoundPlayer(onTheDisc(theDisc(), DISC.moveSound), make, DISC.soundsVolume);", page, StringComparison.Ordinal);
        Assert.Contains("sounds.press = aSoundPlayer(onTheDisc(theDisc(), DISC.pressSound), make, DISC.soundsVolume);", page, StringComparison.Ordinal);
        Assert.Contains("var make = function () { return new ActiveXObject(\"WMPlayer.OCX\"); };", page, StringComparison.Ordinal);
    }

    [Fact]
    public void A_press_sounds_before_the_button_does_what_it_does()
    {
        string page = ThePage();

        // The third argument true: on the way down, before the button's own
        // onclick, so an alert or Exit cannot hold or cut it.
        Assert.Contains(
            "document.addEventListener(\"click\", function (pressed) { aPressWasHeard(pressed.target); }, true);",
            page,
            StringComparison.Ordinal);

        // Asked for first: Internet Explorer 8 has none, and stopped the page
        // with a script error on every disc.
        Assert.Contains("if (document.addEventListener) {", page, StringComparison.Ordinal);
        Assert.Contains("if (isAButtonThatPresses(element.tagName, element.className, element.id)) {", page, StringComparison.Ordinal);
        Assert.Contains("sound(sounds.press);", page, StringComparison.Ordinal);
    }

    [Fact]
    public void Moving_sounds_only_when_somebody_moved_onto_a_button_that_presses()
    {
        string page = ThePage();

        Assert.Contains(
            "if (heard && button && button !== keys.at && canBePressed(button)) {\n        sound(sounds.move);",
            page,
            StringComparison.Ordinal);

        // By the arrows and by the pointer, heard; by a new screen putting the
        // keys on its first button, not, since the press before made a sound.
        Assert.Contains("theKeysGoTo(buttons[next], true);", page, StringComparison.Ordinal);
        Assert.Contains("theKeysGoTo(element, true);", page, StringComparison.Ordinal);
        Assert.Contains("theKeysGoTo(rather, false);", page, StringComparison.Ordinal);
        Assert.Contains("theKeysGoTo(buttons[at], false);", page, StringComparison.Ordinal);
        Assert.Contains("theKeysGoTo(null, false);", page, StringComparison.Ordinal);
        Assert.DoesNotContain("theKeysGoTo(buttons[next]);", page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_menu_is_told_where_its_sounds_are_or_that_it_has_none()
    {
        MenuFacts facts = new("Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true);

        string silent = MenuWriter.MenuPage(facts);
        Assert.Contains("    moveSound: \"\",\n", silent.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.Contains("    pressSound: \"\",\n", silent.Replace("\r\n", "\n", StringComparison.Ordinal), StringComparison.Ordinal);

        string loud = MenuWriter.MenuPage(facts with { MoveSound = "AUTORUN/move.wav", PressSound = "AUTORUN/press.mp3" });
        Assert.Contains("moveSound: \"AUTORUN/move.wav\"", loud, StringComparison.Ordinal);
        Assert.Contains("pressSound: \"AUTORUN/press.mp3\"", loud, StringComparison.Ordinal);
    }

    [Fact]
    public void The_sounds_are_offered_as_what_the_menus_player_plays()
    {
        Assert.Equal(
            ["A sound", string.Join(';', MusicForTheMenu.Kinds.Select(kind => "*" + kind)), "Anything", "*.*"],
            SoundsForTheMenu.ForThePicker.Split('|'));

        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "WhatElseGoesOnIt.xaml.cs"));

        foreach (string handler in new[] { "private void ChooseTheMoveSound(", "private void ChooseThePressSound(" })
        {
            int at = code.IndexOf(handler, StringComparison.Ordinal);
            Assert.True(at > 0, $"no {handler}");
            Assert.Contains("SoundsForTheMenu.ForThePicker,", code[at..code.IndexOf(';', at)], StringComparison.Ordinal);
        }
    }

    // ---------------------------------------------------- helpers

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n    WScript.Echo("
                + expression + ");\n  </script>\n</job>\n",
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
