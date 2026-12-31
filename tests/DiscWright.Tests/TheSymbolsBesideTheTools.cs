using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace DiscWright.Tests;

/// <summary>
/// The small drawings before the names of the parts and the tools on the
/// arranging page. Asked for in discwright#98 so a tool is found by its shape.
/// </summary>
public sealed class TheSymbolsBesideTheTools : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwsymbols_" + Guid.NewGuid().ToString("N")[..8]);

    public TheSymbolsBesideTheTools()
    {
        Directory.CreateDirectory(_folder);

        foreach (string each in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(TheMenusFiles.AsBuilt(each), Path.Combine(_folder, each));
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
    }

    private static string Editor => File.ReadAllText(TheMenusFiles.AsBuilt("editor.js"));

    [Fact]
    public void Every_name_that_has_a_symbol_has_one_that_is_drawn()
    {
        Assert.Equal(
            "",
            Ask("(function () { var bad = [], n; for (n in ED_SIGN_OF) { if (edSign(ED_SIGN_OF[n]).indexOf('<svg') !== 0) { bad.push(n); } } return bad.join(', '); })()"));
    }

    /// <summary>
    /// Each name a row begins with either has a symbol or is on the short
    /// list of those that do without, so a new tool is thought about.
    /// </summary>
    [Fact]
    public void Every_row_a_tool_begins_has_a_symbol_or_is_known_to_have_none()
    {
        string[] without = ["Zoom"];
        var names = Regex.Matches(Editor, "class=\\\\\"edRow[^>]*><label>([^<\"]+)</label>").Select(m => m.Groups[1].Value).Distinct().ToList();

        Assert.True(names.Count > 10, "The rows are no longer written as this test reads them: " + names.Count);

        string table = Editor[Editor.IndexOf("var ED_SIGN_OF = {", StringComparison.Ordinal)..];
        table = table[..table.IndexOf("};", StringComparison.Ordinal)];

        Assert.Equal([], names.Where(n => !without.Contains(n) && !table.Contains("\"" + n + "\":", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("<div class=\\\"edRow\\\"><label>Turned</label>x</div>", "drawn, <label>Turned</label>x")]
    [InlineData("<div class=\\\"edRow edNone edTight\\\"><label>Solid</label>x</div>", "drawn, <label>Solid</label>x")]
    // No symbol: the room for one, so its name begins where the others do.
    [InlineData("<div class=\\\"edRow\\\"><label>Nothing known</label>x</div>", "room, <label>Nothing known</label>x")]
    // A second name in a row is no row's beginning.
    [InlineData("<div class=\\\"edRow\\\"><input><label>Turned</label></div>", "as it was")]
    public void A_row_has_its_symbol_before_its_name_and_the_name_as_it_was(string row, string expected)
    {
        Assert.Equal(
            expected,
            Ask("(function () { var was = \"" + row + "\", is = withTheirSigns(was), found = /(<svg.*?<\\/svg>|<span class=\"edSign\"><\\/span>)(<label>.*)<\\/div>$/.exec(is);"
                + " return is === was ? 'as it was' : (found[1].indexOf('<svg') === 0 ? 'drawn, ' : 'room, ') + found[2]; })()"));
    }

    [Theory]
    [InlineData("picture0", "picture")]
    [InlineData("picture12", "picture")]
    [InlineData("panel", "panel")]
    [InlineData("windowButtons", "windowButtons")]
    [InlineData("icon.sound", "")]
    // What an object has of its own is no symbol.
    [InlineData("toString", "")]
    public void A_part_has_the_symbol_of_its_kind(string part, string expected) =>
        Assert.Equal(expected, Ask("theSignOfAPart('" + part + "')"));

    private string Ask(string expression)
    {
        string script = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            script,
            "<job><script language=\"JScript\" src=\"menu.js\"/><script language=\"JScript\" src=\"design.js\"/><script language=\"JScript\" src=\"editor.js\"/><script language=\"JScript\">\n"
                + "WScript.StdOut.Write(String(" + expression + "));\n</script></job>",
            Encoding.Unicode);

        using Process asking = Process.Start(new ProcessStartInfo("cscript.exe", ["//nologo", script]) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true })!;
        string said = asking.StandardOutput.ReadToEnd();
        string wrong = asking.StandardError.ReadToEnd();
        asking.WaitForExit();

        Assert.True(wrong.Length == 0 && asking.ExitCode == 0, wrong + said);

        return said;
    }
}
