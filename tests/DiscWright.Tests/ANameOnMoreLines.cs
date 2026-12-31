using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// A game's name, or an add-on's, too long for one line of its button goes on
/// two, or on three where the button is tall, and runs along it only then.
/// </summary>
/// <remarks>
/// ShaMana999, discussion 352, 30 December 2026. How the menu's own engine
/// draws it was looked at on the test machine.
/// </remarks>
public sealed class ANameOnMoreLines : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwlines_" + Guid.NewGuid().ToString("N")[..8]);

    public ANameOnMoreLines()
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
        catch (UnauthorizedAccessException)
        {
        }
    }

    [Theory]
    [InlineData("36, 11, 2", "14 4")]
    [InlineData("36, 14, 2", "17 1")]
    [InlineData("33, 14, 2", "no")]
    // From edge to edge of the usual button: no.
    [InlineData("36, 10, 3", "no")]
    [InlineData("40, 10, 3", "12 2")]
    [InlineData("50, 11, 3", "14 4")]
    [InlineData("22, 11, 2", "no")]
    [InlineData("36, 0, 2", "no")]
    [InlineData("undefined, NaN, 2", "no")]
    public void The_lines_of_a_name_are_as_high_as_its_letters_need(string asked, string how)
    {
        Assert.Equal(how, Ask($"(function () {{ var h = theLinesOfAName({asked}); return h ? h.line + ' ' + h.above : 'no'; }}())"));
    }

    // A button 192 wide with letters of 6.7, as the real one was measured. The
    // words wrap at their spaces and a word too wide makes the button scroll.
    private const string AButton =
        """
        var DISC = { look: null };
        function howWideItsWordsWantToBe(box) { return box.scrollWidth; }
        function atLetters(box) { return 6.7 * (box.style.fontSize === "10px" ? 0.9 : 1) + (box.style.letterSpacing ? parseFloat(box.style.letterSpacing) : 1.5); }
        function measure(box, words) {
            var room = Math.floor((192 - 14) / atLetters(box)), each = words.innerText.split(" "), lines = 1, on = 0, widest = 0, i;
            if (box.style.whiteSpace !== "normal") { box.scrollWidth = Math.max(192, 14 + words.innerText.length * atLetters(box)); words.offsetHeight = 14; return; }
            for (i = 0; i < each.length; i++) {
                widest = Math.max(widest, each[i].length);
                if (on > 0 && on + 1 + each[i].length > room) { lines++; on = each[i].length; } else { on += (on > 0 ? 1 : 0) + each[i].length; }
            }
            box.scrollWidth = widest > room ? 300 : 192;
            words.offsetHeight = lines * parseInt(box.style.lineHeight, 10);
        }
        function button(id, high, shows, whole) {
            var words = { id: id, innerText: shows, said: whole ? { "data-whole": whole, "data-cut": shows } : {},
                getAttribute: function (n) { return this.said[n] || null; }, setAttribute: function (n, v) { this.said[n] = v; }, removeAttribute: function (n) { delete this.said[n]; } };
            var box = { style: {}, clientWidth: 192, clientHeight: high, currentStyle: {}, words: words, getElementsByTagName: function () { return [words]; } };
            return box;
        }
        // No getters in this engine: measured after every style the page sets.
        function fitted(box) {
            fitTheWordsOf(box);
            measure(box, box.words);
            return box.words.innerText + " | " + (box.style.whiteSpace === "normal" ? box.words.offsetHeight / parseInt(box.style.lineHeight, 10) + " lines" : "one line") + " | " + (box.style.letterSpacing || "own") + " " + (box.style.fontSize || "own");
        }
        """;

    [Theory]
    [InlineData("gameRow0", 36, "Emberfall", "", "Emberfall | one line | own own")]
    // Closer letters on one line come first, as before.
    [InlineData("gameRow0", 36, "Broken Sword: Director's C", "", "Broken Sword: Director's C | one line | 0 own")]
    [InlineData("gameRow0", 36, "The Longest Journey of the Lantern", "", "The Longest Journey of the Lantern | 2 lines | own own")]
    [InlineData("gameRow0", 36, "Broken Sword II - The Smoking Mirror: Remastered", "", "Broken Sword II - The Smoking Mirror: Remastered | 2 lines | 0 own")]
    // Too long for two lines: three where the button is tall, and one that runs where it is not.
    [InlineData("gameRow0", 52, "The Longest Journey of the Lanternhold Expedition: Complete Edition", "", "The Longest Journey of the Lanternhold Expedition: Complete Edition | 3 lines | 0 own")]
    [InlineData("gameRow0", 36, "The Longest Journey of the Lanternhold Expedition: Complete Edition", "", "The Longest Journey of the Lanternhold Expedition: Complete Edition | one line | own own")]
    [InlineData("gameRow0", 22, "The Longest Journey of the Lantern", "", "The Longest Journey of the Lantern | one line | own own")]
    // A word wider than the button is not broken.
    [InlineData("gameRow0", 36, "Donaudampfschifffahrtsgesellschaft Two", "", "Donaudampfschifffahrtsgesellschaft Two | one line | own own")]
    // An add-on's name that was cut comes whole, and cut again when it does not fit.
    [InlineData("addOn1", 36, "The North Isles and the...", "The North Isles and the Forgotten Lighthouse", "The North Isles and the Forgotten Lighthouse | 2 lines | 0.6px own")]
    [InlineData("addOn1", 22, "The North Isles and the...", "The North Isles and the Forgotten Lighthouse", "The North Isles and the... | one line | 0 own")]
    // What is no name stays on its line.
    [InlineData("doIt", 36, "Copy and install the whole of this game now", "", "Copy and install the whole of this game now | one line | 0 10px")]
    public void A_name_goes_on_as_many_lines_as_its_button_holds(string id, int high, string shows, string whole, string how)
    {
        Assert.Equal(how, Ask($"fitted(button('{id}', {high}, \"{shows}\", \"{whole}\"))", AButton));
    }

    // Asked again for a shorter name, for a list drawn again: nothing is left.
    [Fact]
    public void A_short_name_after_a_long_one_is_as_it_always_was()
    {
        Assert.Equal(
            "Ash | one line | own own ",
            Ask("(function () { var b = button('gameRow0', 36, 'The Longest Journey of the Lantern'); fitted(b); b.words.innerText = 'Ash'; return fitted(b) + ' ' + b.style.paddingTop + b.style.lineHeight; }())", AButton) + " ");
    }

    // The one that runs keeps what it runs with, and one shown whole has nothing to run.
    [Fact]
    public void Only_a_name_still_cut_is_left_to_run()
    {
        const string Asked = "(function () { var b = button('addOn1', HIGH, 'The North Isles and the...', 'The North Isles and the Forgotten Lighthouse'); fitted(b); return String(b.words.getAttribute('data-whole')); }())";

        Assert.Equal("null", Ask(Asked.Replace("HIGH", "36", StringComparison.Ordinal), AButton));
        Assert.Equal("The North Isles and the Forgotten Lighthouse", Ask(Asked.Replace("HIGH", "22", StringComparison.Ordinal), AButton));
    }

    private string Ask(string expression, string first = "")
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string ours = page[page.IndexOf("function fitTheWordsOf(", StringComparison.Ordinal)..page.IndexOf("// How wide a button would have to be for its words.", StringComparison.Ordinal)];
        int measures = page.IndexOf("function howWideThePageSays(", StringComparison.Ordinal);

        // cscript's engine has no page that measures itself, so the button is
        // measured wherever the page is about to ask how wide or high it is.
        ours = ours.Replace("return !(wants(box) > box.clientWidth);", "measure(box, box.words); return !(wants(box) > box.clientWidth);", StringComparison.Ordinal)
            .Replace("if (!(howWideThePageSays(box) > box.clientWidth) &&", "measure(box, words); if (!(howWideThePageSays(box) > box.clientWidth) &&", StringComparison.Ordinal)
            .Replace("how = theLinesOfAName(", "box.currentStyle.fontSize = box.style.fontSize || '11px'; how = theLinesOfAName(", StringComparison.Ordinal)
            + page[measures..(page.IndexOf("\n}\n", measures, StringComparison.Ordinal) + 3)];

        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n" + first + "\n" + (first.Length > 0 ? ours : string.Empty)
                + "\nWScript.Echo(String(" + expression + "));\n</script>\n</job>\n",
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
