using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// The keys of the arranging page beside moving and undoing: which screen is in
/// sight, the parts one after another, the grid, the message, a picture forward
/// and back and flipped, and F1, which shows every key there is.
/// </summary>
/// <remarks>xniwo, discwright#98, 28 December 2026, asked for more of them.</remarks>
public sealed class TheOtherKeysOfThePage : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwkeys_" + Guid.NewGuid().ToString("N")[..8]);

    public TheOtherKeysOfThePage()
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

    [Theory]
    [InlineData(9, "", "the next part")]
    [InlineData(9, "shift", "the part before")]
    [InlineData(78, "", "the next part")]
    [InlineData(78, "shift", "the part before")]
    [InlineData(78, "ctrl", "")]
    [InlineData(49, "", "the main menu")]
    [InlineData(97, "", "the main menu")]
    [InlineData(50, "", "a game's screen")]
    [InlineData(98, "", "a game's screen")]
    [InlineData(71, "", "the grid")]
    [InlineData(77, "", "the message")]
    [InlineData(33, "", "forward")]
    [InlineData(34, "", "back")]
    [InlineData(72, "", "across")]
    [InlineData(86, "", "down")]
    [InlineData(112, "", "the keys")]
    [InlineData(71, "ctrl", "")]
    [InlineData(71, "shift", "")]
    [InlineData(9, "alt", "")]
    [InlineData(86, "ctrl", "")]
    [InlineData(65, "", "")]
    [InlineData(13, "", "")]
    [InlineData(116, "", "")]
    public void Each_key_is_for_one_thing(int key, string held, string what)
    {
        Assert.Equal(
            "[" + what + "]",
            Ask($"'[' + whatAKeyIsFor({key}, {Is(held, "ctrl")}, {Is(held, "alt")}, {Is(held, "shift")}) + ']'"));
    }

    private static string Is(string held, string one) => held == one ? "true" : "false";

    // Whatever has a key is among those F1 shows.
    [Fact]
    public void Every_key_is_among_those_F1_shows()
    {
        string said = Ask("edTheKeysSaid()");

        foreach (string key in new[] { "1", "2", "G", "M", "N, or Tab", "Shift and N", "Page Up", "Page Down", "H", "V", "F1", "Delete", "Esc", "Ctrl and Z", "Ctrl and Y", "Ctrl and G", "Ctrl, Shift and G", "Ctrl and 0" })
        {
            Assert.Contains("<b>" + key + "</b>", said, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("b", "false", "c")]
    [InlineData("c", "false", "a")]
    [InlineData("a", "true", "c")]
    [InlineData("b", "true", "a")]
    [InlineData("", "false", "a")]
    [InlineData("", "true", "c")]
    [InlineData("several", "false", "a")]
    public void Tab_goes_down_the_list_and_round_again(string part, string back, string next)
    {
        Assert.Equal(next, Ask($"theNextPart(['a', 'b', 'c'], '{part}', {back})"));
    }

    [Theory]
    [InlineData("0, 'points', false", "points false")]
    [InlineData("10, 'points', false", "points true")]
    [InlineData("10, 'points', true", "squares false")]
    [InlineData("10, 'squares', false", "squares true")]
    [InlineData("10, 'squares', true", " false")]
    [InlineData("0, 'squares', true", "points false")]
    public void G_turns_the_grid_from_one_to_the_next(string now, string next)
    {
        Assert.Equal("[" + next + "]", Ask("(function (to) { return '[' + to.as + ' ' + to.faint + ']'; }(theNextGrid(" + now + ")))"));
    }

    private const string OnThePage = """
        var document = { body: { appendChild: function (made) { things[made.id] = made; } }, createElement: function () { return { style: {}, offsetHeight: 300 }; } }, screen = {}, window = {}, things = {}, did = [], picturesAreOn = '', ARRANGING = true;
        var DISC = { games: [{}, {}], look: {}, design: { pictures: [{ file: 'a.png', left: 1, top: 1, width: 9, height: 9 }, { file: 'b.png', left: 1, top: 1, width: 9, height: 9 }] } };
        function key(code, how) { how = how || {}; window.event = { keyCode: code, ctrlKey: !!how.ctrl, shiftKey: !!how.shift, altKey: false, srcElement: how.on || null }; return edKey(); }
        function stub() {
            el = function (id) { things[id] = things[id] || { style: {}, currentStyle: {} }; return things[id]; };
            theDesign = function () { return DISC.design; };
            edDo = function (change) { change(DISC.design); };
            edShow = function (which) { did.push('show ' + which); };
            edGrid = function (every, as) { arranging.grid = every; if (as) { arranging.gridAs = as; } did.push('grid ' + every + (as ? ' ' + as : '') + (arranging.gridFaint ? ' faint' : '')); };
            edShowTheMessage = function (on) { arranging.messageShown = on; did.push('message ' + on); };
            edGoWhereAPictureIsShown = function () {};
            edChoose = function (part) { arranging.part = part; did.push('on ' + part); };
            edFlipPicture = function (at, how) { did.push(how + ' ' + at); };
            edReorderPicture = function (at, by) { did.push('order ' + at + ' ' + by); };
            edHasABackground = function () { return true; };
            edTheHeadingIsNotDrawn = function () { return ''; };
            arranging.desk = { wide: 1920, high: 1032, tools: 1 };
        }
        """;

    private string Pressed(string doing) => Ask("(function () { stub(); " + doing + " return did.join(' | '); }())", OnThePage);

    [Fact]
    public void Each_does_its_thing_on_the_page()
    {
        Assert.Equal("show chooser | show game", Pressed("key(49); key(50);"));
        Assert.Equal("", Pressed("DISC.games = [{}]; key(49); key(50);"));
        Assert.Equal(
            "grid 10 points | grid 10 points faint | grid 10 squares | grid 10 squares faint | grid 0 | grid 10 points",
            Pressed("key(71); key(71); key(71); key(71); key(71); key(71);"));
        Assert.Equal("message true | message false", Pressed("key(77); key(77);"));
        Assert.Equal("order 1 1 | order 1 -1 | flipAcross 1 | flipDown 1", Pressed("arranging.part = 'picture1'; key(33); key(34); key(72); key(86);"));

        // A picture's keys do nothing to another part.
        Assert.Equal("", Pressed("arranging.part = 'panel'; key(33); key(34); key(72); key(86);"));
    }

    // Down the very rows the column draws, so Tab goes where the eye does.
    [Fact]
    public void Tab_goes_through_every_part_the_column_lists()
    {
        Assert.Equal(
            "background border panel buttons list heading actions exit line bar corner picture0 picture1",
            Ask("(function () { stub(); return edThePartsListed().join(' '); }())", OnThePage));
        Assert.Equal("on background | on border | on background | on picture1", Pressed("key(9); key(9); key(9, { shift: true }); key(9, { shift: true });"));

        // N does what Tab does, which a browser keeps for itself.
        Assert.Equal("on background | on border | on background | on picture1", Pressed("key(78); key(78); key(78, { shift: true }); key(78, { shift: true });"));

        // From one picture back to the one before it, and not to both.
        Assert.Equal("on picture0", Pressed("arranging.part = 'picture1'; key(9, { shift: true });"));
    }

    // Exit has a row of its own whether it is moved or not, and the row over
    // it named it as well. xniwo, discwright#98, 30 December 2026.
    [Theory]
    [InlineData("null")]
    [InlineData("{ left: 1, top: 1 }")]
    public void Exit_is_named_once_among_the_parts(string exit)
    {
        string rows = Ask("(function () { stub(); DISC.design.exit = " + exit + "; return edEachPartListed(DISC.design); }())", OnThePage);

        Assert.Equal(2, rows.Split("Exit").Length);
        Assert.Contains("Manual, Extras, Back<", rows, StringComparison.Ordinal);
    }

    // Page Up with a picture in hand put the one above it under the pointer.
    [Theory]
    [InlineData("held")]
    [InlineData("column")]
    [InlineData("menuHeld")]
    public void No_key_does_anything_while_the_pointer_has_hold_of_something(string what)
    {
        Assert.Equal(
            "",
            Pressed("edUndo = edRedo = edTakeOffPicture = edZoomByAKey = function () { did.push('NOT LEFT ALONE'); }; arranging.part = 'picture1'; arranging." + what + " = {};"
                + " key(33); key(49); key(9); key(46); key(27); key(37); key(90, { ctrl: true }); key(48, { ctrl: true });"));
    }

    // Only puts them away: it took hold of whatever it was on as well.
    [Fact]
    public void A_press_beside_the_keys_takes_hold_of_nothing()
    {
        Assert.Equal(
            "false undefined undefined",
            Pressed("var head = { setCapture: function () { did.push('TAKEN'); } }, was; el('stage').getBoundingClientRect = function () { return { left: 0, top: 0 }; }; edMakeTheKeys(); key(112); arranging.held = arranging.column = undefined;"
                + " window.event = { clientX: 5, clientY: 5, button: 1, srcElement: { tagName: 'DIV', className: 'edHandle', id: 'edHse' } }; was = edPressed(); edTakeAColumn('tools', head); did.push([String(was), String(arranging.held), String(arranging.column)].join(' '));"));
    }

    [Fact]
    public void Typing_in_a_box_is_still_typing()
    {
        Assert.Equal("true true true", Pressed("var a = [], box = { tagName: 'INPUT' }; a.push(key(71, { on: box })); a.push(key(49, { on: box })); a.push(key(9, { on: box })); did.push(a.join(' '));"));
    }

    // F1 shows them, and any key or a press beside them puts them away and
    // does nothing else.
    [Fact]
    public void F1_shows_the_keys_and_any_key_puts_them_away()
    {
        Assert.Equal(
            "none | block | none | block | none | block | block | none",
            Pressed("function is() { did.push(things.edKeys.style.display); } edMakeTheKeys(); is(); key(112); is(); key(71); is(); key(112); is(); key(112); is();"
                + " key(112); window.event = { srcElement: { id: 'x', parentNode: things.edKeys }, button: 1 }; edPressedAnywhere(); is(); is(); window.event = { srcElement: { id: 'edGlass', parentNode: null }, button: 1 }; edPressedAnywhere(); is();"));
        Assert.Equal("undefined 0", Pressed("edMakeTheKeys(); key(112); key(71); did.push(String(arranging.grid === 10 ? 'NOT PUT AWAY FIRST' : undefined) + ' ' + did.length);"));
    }

    // In the middle, and from the top with its own scrolling on a window too
    // low for it.
    [Theory]
    [InlineData(1920, 1032, 1, "650 366 620 auto")]
    [InlineData(800, 280, 1, "90 0 620 280")]
    [InlineData(3840, 2112, 2, "1300 756 620 auto")]
    public void They_stand_in_the_middle_of_any_window(int wide, int high, int tools, string where)
    {
        Assert.Equal(
            where,
            Pressed($"var s; edMakeTheKeys(); arranging.desk = {{ wide: {wide}, high: {high}, tools: {tools} }}; key(112); s = things.edKeys.style; did.push([s.left, s.top, s.width, s.height].join(' ').replace(/px/g, ''));"));
    }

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
