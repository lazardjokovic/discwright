using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The disc's menu worked with the keyboard: arrows move between the buttons,
/// Enter presses one, Esc or Backspace goes back. xniwo, discwright#98, 30
/// November 2026. Always on, with no option, the owner's choice.
/// </summary>
/// <remarks>
/// The deciding is in menu.js and runs here under cscript. The page that draws
/// it cannot be pressed by a test, so its wiring is read as text, and the
/// whole of it is driven for real in the menu by hand and in the recordings.
/// </remarks>
public sealed class TheMenusKeys : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwkeys_" + Guid.NewGuid().ToString("N")[..8]);

    public TheMenusKeys()
    {
        Directory.CreateDirectory(_folder);
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));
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

    // ------------------------------------------------------------ which key

    [Theory]
    [InlineData(38, "up")]
    [InlineData(40, "down")]
    [InlineData(36, "first")]
    [InlineData(35, "last")]
    // Page Up and Page Down are still left alone.
    [InlineData(33, "")]
    [InlineData(34, "")]
    [InlineData(13, "press")]
    [InlineData(27, "back")]
    [InlineData(8, "back")]
    // Tab is left to walk the page as Windows does; the others mean nothing.
    [InlineData(9, "")]
    [InlineData(37, "")]
    [InlineData(39, "")]
    [InlineData(32, "")]
    [InlineData(65, "")]
    public void Each_key_does_one_thing_or_nothing(int keyCode, string does)
    {
        Assert.Equal(does, Ask($"whatAKeyDoes({keyCode})"));
    }

    [Theory]
    [InlineData(116, true)]
    // Its neighbours, the letter R and the size keys do nothing to the page.
    [InlineData(115, false)]
    [InlineData(117, false)]
    [InlineData(82, false)]
    [InlineData(187, false)]
    public void F5_is_kept_from_the_engine_which_would_load_the_menu_again(int keyCode, bool kept)
    {
        // 28 December 2026: a menu in the middle of an install forgot it.
        Assert.Equal(kept ? "true" : "false", Ask($"String(aKeyWouldLoadThePageAgain({keyCode}))"));
    }

    [Fact]
    public void And_the_arranging_page_keeps_it_from_the_engine_too_even_while_typing()
    {
        string editor = File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));
        string keys = editor[editor.IndexOf("function edKey(", StringComparison.Ordinal)..];

        int kept = keys.IndexOf("if (aKeyWouldLoadThePageAgain(key)) { return false; }", StringComparison.Ordinal);

        Assert.InRange(kept, 0, keys.IndexOf("from.tagName === \"INPUT\"", StringComparison.Ordinal));
        Assert.Contains("return !aKeyWouldLoadThePageAgain(key);", editor[editor.IndexOf("input.onkeydown", StringComparison.Ordinal)..], StringComparison.Ordinal);
        Assert.DoesNotContain("key === 116", editor, StringComparison.Ordinal);
    }

    // ------------------------------------------------------- which button

    [Theory]
    // From nowhere: down to the top, up to the bottom.
    [InlineData("[true, true, true]", -1, 1, 0)]
    [InlineData("[true, true, true]", -1, -1, 2)]
    // One step either way.
    [InlineData("[true, true, true]", 0, 1, 1)]
    [InlineData("[true, true, true]", 2, -1, 1)]
    // Round the ends, as a game's own menu does.
    [InlineData("[true, true, true]", 2, 1, 0)]
    [InlineData("[true, true, true]", 0, -1, 2)]
    // A dead button is passed over, round an end as well.
    [InlineData("[true, false, true]", 0, 1, 2)]
    [InlineData("[true, false, true]", 2, -1, 0)]
    [InlineData("[false, true, false]", 1, 1, 1)]
    [InlineData("[false, true, true]", -1, 1, 1)]
    [InlineData("[true, true, false]", -1, -1, 1)]
    // One button only: it stays.
    [InlineData("[true]", 0, 1, 0)]
    [InlineData("[true]", 0, -1, 0)]
    // A place that is no longer on the list counts as nowhere.
    [InlineData("[true, true]", 5, 1, 0)]
    // Nothing to go to.
    [InlineData("[]", -1, 1, -1)]
    [InlineData("[false, false]", 0, 1, -1)]
    public void The_arrows_go_to_the_next_button_that_can_be_pressed(string pressable, int from, int step, int expected)
    {
        Assert.Equal(expected.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask($"theNextButton({pressable}, {from}, {step})"));
    }

    [Theory]
    // Fourteen games would be the same: the first and the last of the list's own.
    [InlineData("[true, true, true]", "[true, true, true]", false, 0)]
    [InlineData("[true, true, true]", "[true, true, true]", true, 2)]
    // The small buttons come after the list's, and End stops before them:
    // otherwise it would land on the cross that closes the menu.
    [InlineData("[true, true, true, true, true]", "[true, true, true, false, false]", true, 2)]
    [InlineData("[true, true, true, true, true]", "[true, true, true, false, false]", false, 0)]
    // A dead button at either end is passed over.
    [InlineData("[false, true, true, false, true]", "[true, true, true, true, false]", false, 1)]
    [InlineData("[false, true, true, false, true]", "[true, true, true, true, false]", true, 2)]
    // One button: both keys go to it.
    [InlineData("[true]", "[true]", false, 0)]
    [InlineData("[true]", "[true]", true, 0)]
    // Nothing of the list can be pressed, so the keys stay where they are.
    [InlineData("[false, true]", "[true, false]", false, -1)]
    [InlineData("[false, true]", "[true, false]", true, -1)]
    [InlineData("[]", "[]", true, -1)]
    public void Home_and_End_go_to_the_ends_of_the_list_and_never_to_a_small_button(string pressable, string ofTheList, bool last, int expected)
    {
        Assert.Equal(
            expected.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Ask($"theButtonAtAnEnd({pressable}, {ofTheList}, {(last ? "true" : "false")})"));
    }

    [Theory]
    [InlineData("A", "btn", "true")]
    [InlineData("A", "btn next dead", "true")]
    // A small button of the corner, the cross and the dash are not the list's.
    [InlineData("A", "corner", "false")]
    [InlineData("A", "btnlike", "false")]
    [InlineData("DIV", "btn", "false")]
    [InlineData("A", "", "false")]
    public void A_button_of_the_list_is_a_link_wearing_the_buttons_class(string tag, string classes, string expected)
    {
        Assert.Equal(expected, Ask($"String(isAButtonOfTheList('{tag}', '{classes}'))"));
    }

    [Fact]
    public void Down_through_a_long_list_reaches_every_button_once_and_comes_round()
    {
        // Twelve games, the fifth and the ninth dead: twelve downs from
        // nowhere visit the other ten in order and then start again.
        string said = Ask(
            "(function () { var p = [], i, at = -1, seen = []; for (i = 0; i < 12; i++) { p.push(i !== 4 && i !== 8); }"
            + " for (i = 0; i < 12; i++) { at = theNextButton(p, at, 1); seen.push(at); } return seen.join(','); }())");

        Assert.Equal("0,1,2,3,5,6,7,9,10,11,0,1", said);
    }

    // ------------------------------------------------------------ the way back

    [Theory]
    // Cancel on the page asking where to put a set's installer comes first.
    [InlineData("[true, false]", "[true, true]", 0)]
    // A game's own Back.
    [InlineData("[false, true]", "[true, true]", 1)]
    // On the list of games there is no way back, and Esc does nothing at
    // all: Exit is a button of its own.
    [InlineData("[false, false]", "[true, true]", -1)]
    // Back drawn dead while a set copies is not pressed.
    [InlineData("[false, true]", "[true, false]", -1)]
    public void Esc_presses_the_way_back_that_is_there(string showing, string pressable, int expected)
    {
        Assert.Equal(expected.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask($"theWayBack({showing}, {pressable})"));
    }

    // ------------------------------------------------------------ into sight

    [Theory]
    // In sight already.
    [InlineData(100, 138, 50, 400, 0)]
    [InlineData(50, 88, 50, 400, 0)]
    [InlineData(362, 400, 50, 400, 0)]
    // Below the list: scrolled down until its bottom is the list's.
    [InlineData(380, 418, 50, 400, 18)]
    // Above it: scrolled up until its top is the list's.
    [InlineData(20, 58, 50, 400, -30)]
    // Taller than the list: its top at the list's top.
    [InlineData(100, 300, 50, 150, 50)]
    public void A_list_scrolls_only_as_far_as_brings_the_button_into_sight(
        int buttonTop, int buttonBottom, int listTop, int listBottom, int expected)
    {
        Assert.Equal(
            expected.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Ask($"howFarToScroll({buttonTop}, {buttonBottom}, {listTop}, {listBottom})"));
    }

    // ------------------------------------------------------------ the page

    private static string ThePage() =>
        File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

    [Fact]
    public void The_page_hands_every_key_to_the_menu_and_keeps_what_it_dealt_with()
    {
        string page = ThePage();

        // Returning false keeps the page from going on with a key the menu
        // dealt with: Backspace would otherwise go back through the page's own
        // history, and Enter would press a second time.
        Assert.Contains("document.onkeydown = function () { return !aKeyWouldLoadThePageAgain(window.event.keyCode) && !aKeyChangedTheSize(window.event) && !aKeyWasPressed(window.event.keyCode, window.event.repeat); };", page, StringComparison.Ordinal);
        Assert.Contains("theMouseMoved(e.screenX, e.screenY, DESIGNED ? throughAPictureOnTop(e.srcElement, e.clientX, e.clientY) : e.srcElement);", page, StringComparison.Ordinal);

        // A move, not "over": a screen drawn under a pointer standing still
        // said the pointer was over whatever appeared there.
        Assert.DoesNotContain("onmouseover", page, StringComparison.Ordinal);
        Assert.Contains("if (x === lastPointer.x && y === lastPointer.y) {", page, StringComparison.Ordinal);
        Assert.Contains("var does = whatAKeyDoes(keyCode);", page, StringComparison.Ordinal);
        Assert.Contains(": theNextButton(pressable, from, does === \"up\" ? -1 : 1);", page, StringComparison.Ordinal);
        Assert.Contains("? theButtonAtAnEnd(pressable, ofTheList, does === \"last\")", page, StringComparison.Ordinal);
        Assert.Contains("ofTheList.push(isAButtonOfTheList(buttons[at].tagName, buttons[at].className));", page, StringComparison.Ordinal);
        Assert.Contains("list.scrollTop += Math.round(inTheMenusOwnPixels(howFarToScroll(its.top, its.bottom, edges.top, edges.bottom), DRAWN_AT));", page, StringComparison.Ordinal);

        // Only the list scrolls, never the page itself.
        Assert.DoesNotContain("scrollIntoView", page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_button_the_keys_are_on_is_drawn_in_the_headings_colour_and_a_dead_one_still_looks_dead()
    {
        string page = ThePage();

        int here = page.IndexOf(".btn[data-keys] {", StringComparison.Ordinal);
        int next = page.IndexOf(".btn.next {", StringComparison.Ordinal);
        int dead = page.IndexOf(".btn.dead {", StringComparison.Ordinal);

        Assert.True(here > 0, "no rule for the button the keys are on");

        // After the accent, so the accented button shows it too; before dead,
        // which clears it, so a button that dies under the keys looks dead.
        Assert.True(next < here && here < dead, $"next at {next}, here at {here}, dead at {dead}");
        Assert.Contains("box-shadow: none;", page[dead..page.IndexOf('}', dead)], StringComparison.Ordinal);

        // A ring inside, not a thicker border, so no words move.
        Assert.Contains(".btn[data-keys] { border-color: %%INK%%; box-shadow: inset 0 0 0 1px %%INK%%; }", page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_ring_is_the_colour_somebody_chose_to_read_on_their_picture()
    {
        string page = MenuWriter.MenuPage(new MenuFacts(
            "Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Look: new MenuLook(Ink: "#203040")));

        Assert.Contains(".btn[data-keys] { border-color: #203040; box-shadow: inset 0 0 0 1px #203040; }", page, StringComparison.Ordinal);
        Assert.Contains(
            "#openDisc[data-keys], #tuck[data-keys], #shut[data-keys] {\n    border-color: #203040; box-shadow: inset 0 0 0 1px #203040; }",
            page.Replace("\r\n", "\n", StringComparison.Ordinal),
            StringComparison.Ordinal);
    }

    // ------------------------------------------------------- the small buttons

    /// <summary>
    /// Found checking 2.0.7 against xniwo's comments, discwright#98, 2 December
    /// 2026: the keys went only to the list, so a disc whose manual was a small
    /// button had no way to it from the keyboard, and nor did the music, the
    /// check, or opening the disc.
    /// </summary>
    [Theory]
    [InlineData("A", "btn", "", true)]
    [InlineData("A", "btn next", "", true)]
    [InlineData("A", "btn dead", "", true)]
    [InlineData("DIV", "corner", "mute", true)]
    [InlineData("DIV", "corner off", "mute", true)]
    [InlineData("DIV", "corner busy", "sums", true)]
    [InlineData("DIV", "corner wing", "discManual", true)]
    [InlineData("DIV", "corner wing", "discExtras", true)]
    [InlineData("DIV", "corner wing", "openDisc", true)]
    [InlineData("DIV", "", "tuck", true)]
    [InlineData("DIV", "", "shut", true)]
    // The words inside a button, a link that is only text, the panel.
    [InlineData("SPAN", "", "", false)]
    [InlineData("A", "", "", false)]
    [InlineData("DIV", "", "panel", false)]
    public void The_keys_reach_the_list_and_every_small_button(string tagName, string className, string id, bool reached)
    {
        Assert.Equal(reached ? "yes" : "no", Ask($"theKeysReach('{tagName}', '{className}', '{id}') ? 'yes' : 'no'"));
    }

    // xniwo, discwright#98, 20 December 2026: "Hovering with the mouse over a
    // button seems slightly odd when someone adds sound effects and only the
    // mouse is used. Perhaps the border of any button could appear when you
    // hover over a menu option with the mouse." The pointer moved the keys
    // and made their sound, and drew nothing until a key had been used.
    [Theory]
    // The pointer on a button rings it, whether or not a key was ever used.
    [InlineData("false", "'play'", "'install'", "install")]
    [InlineData("true", "'play'", "'install'", "install")]
    [InlineData("false", "null", "'install'", "install")]
    // Off every button: where the keys are, once a key has been used, and
    // otherwise nothing, as a menu nobody has touched looks.
    [InlineData("true", "'play'", "null", "play")]
    [InlineData("false", "'play'", "null", "none")]
    [InlineData("false", "null", "null", "none")]
    public void The_button_under_the_pointer_is_ringed_and_else_the_one_the_keys_are_on_once_a_key_was_used(
        string keysWereUsed, string whereTheKeysAre, string whatThePointerIsOn, string ringed)
    {
        Assert.Equal(ringed, Ask($"whichButtonIsRinged({keysWereUsed}, {whereTheKeysAre}, {whatThePointerIsOn}) || 'none'"));
    }

    [Fact]
    public void The_small_buttons_come_after_the_list_with_minimise_and_close_last()
    {
        Assert.Equal("mute,sums,discManual,discExtras,openDisc,tuck,shut", Ask("SMALL_BUTTONS_THE_KEYS_REACH.join(',')"));
        Assert.Contains("for (at = 0; at < SMALL_BUTTONS_THE_KEYS_REACH.length; at++) {", ThePage(), StringComparison.Ordinal);
    }

    [Fact]
    public void Where_the_keys_are_survives_the_page_setting_a_buttons_class_again()
    {
        // The page sets a button's whole class in many places, the music's on
        // every press. A ring kept in the class was wiped by each of them.
        string page = ThePage();

        Assert.Contains("button.setAttribute(\"data-keys\", \"here\");", page, StringComparison.Ordinal);
        Assert.Contains("keys.at.removeAttribute(\"data-keys\");", page, StringComparison.Ordinal);
        Assert.DoesNotContain(" here\"", page, StringComparison.Ordinal);
        Assert.DoesNotContain(".here", page, StringComparison.Ordinal);
    }

    [Fact]
    public void A_running_check_is_passed_over_and_not_ringed()
    {
        string page = ThePage();

        Assert.Contains("return classes.indexOf(\" dead \") < 0 && classes.indexOf(\" busy \") < 0;", page, StringComparison.Ordinal);
        Assert.Contains("#sums.busy, #sums.dead { color: #5E727A; border-color: #1A2429; box-shadow: none; }", page, StringComparison.Ordinal);

        int ring = page.IndexOf("#mute[data-keys]", StringComparison.Ordinal);
        int off = page.IndexOf("#mute.off {", StringComparison.Ordinal);
        int busy = page.IndexOf("#sums.busy, #sums.dead {", StringComparison.Ordinal);

        // After the music's grey, so a ring shows on it; before the check's,
        // which takes it off.
        Assert.True(off < ring && ring < busy, $"off at {off}, ring at {ring}, busy at {busy}");
    }

    // ------------------------------------------------------------ helpers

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
