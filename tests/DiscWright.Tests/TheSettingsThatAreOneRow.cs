using System.Diagnostics;
using System.Globalization;
using System.Text;

using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The settings of a design that are one row: the app's rows and the page's
/// are the same rows, and every one of them is kept everywhere.
/// </summary>
/// <remarks>
/// Every test walks the rows, so a setting added as a row is tested by being
/// added. What draws a setting is its own test's.
/// </remarks>
public sealed class TheSettingsThatAreOneRow : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwrows_" + Guid.NewGuid().ToString("N")[..8]);

    public TheSettingsThatAreOneRow()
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

    /// <summary>Every row, with where a design's file has it and something to say of it.</summary>
    public static TheoryData<string, string, string> EveryRow()
    {
        TheoryData<string, string, string> every = [];
        Add(every, "menu", DesignRows.OfTheMenu);
        Add(every, "buttons", DesignRows.OfTheButtons);
        Add(every, "picture", DesignRows.OfAPicture);
        Add(every, "bar", DesignRows.OfTheBar);
        return every;
    }

    private static void Add<T>(TheoryData<string, string, string> every, string of, IReadOnlyList<DesignRow<T>> rows)
    {
        foreach (DesignRow<T> row in rows)
        {
            every.Add(of, row.Name, SomethingToSay(row));
        }
    }

    private static string SomethingToSay<T>(DesignRow<T> row) => row.Kind switch
    {
        DesignRowKind.Yes => "true",
        DesignRowKind.Colour => "\"#12ab34\"",
        _ => (row.OnlyOf is { } few ? few[^1] : row.GoesRound ? 90 : row.Usual == row.Most ? row.Least : row.Most).ToString(CultureInfo.InvariantCulture),
    };

    [Fact]
    public void The_app_and_the_page_have_the_same_rows()
    {
        Assert.Equal(InWords(DesignRows.OfTheMenu), Ask(InThePagesWords("theRowsOfADesign()")));
        Assert.Equal(InWords(DesignRows.OfTheButtons), Ask(InThePagesWords("theRowsOfTheButtons()")));
        Assert.Equal(InWords(DesignRows.OfAPicture), Ask(InThePagesWords("theRowsOfAPicture()")));
        Assert.Equal(InWords(DesignRows.OfTheBar), Ask(InThePagesWords("theRowsOfTheBar()")));
    }

    private static string InWords<T>(IReadOnlyList<DesignRow<T>> rows) =>
        string.Join(" ", rows.Select(row => row.Name + ":" + row.Since + ":" + (row.Kind switch
        {
            DesignRowKind.Yes => "yes",
            DesignRowKind.Colour => "colour",
            _ when row.OnlyOf is { } few => string.Join(",", few) + "/" + row.Usual,
            _ => row.Least + ".." + row.Most + "/" + row.Usual + (row.GoesRound ? "round" : string.Empty),
        })));

    private static string InThePagesWords(string rows) =>
        "(function (rows) { var all = [], at, r; for (at = 0; at < rows.length; at++) { r = rows[at]; all.push(r.name + ':' + r.since + ':' + (r.yes ? 'yes' : r.colour ? 'colour' : r.onlyOf ? r.onlyOf.join(',') + '/' + r.usual : r.least + '..' + r.most + '/' + r.usual + (r.goesRound ? 'round' : ''))); } return all.join(' '); })(" + rows + ")";

    // Said, it is read, written by both, told apart from a menu that does not
    // say it, on the disc, and in a file only an app that knows it will open.
    [Theory]
    [MemberData(nameof(EveryRow))]
    public void Every_row_is_kept_everywhere(string of, string name, string value)
    {
        string with = ADesign(of, "\"" + name + "\": " + value);
        MenuDesign read = MenuDesign.Read(with)!, without = MenuDesign.Read(ADesign(of, string.Empty))!;
        string page = Ask("theDesignWritten(theDesignOf({ design: " + with + " }, true))");

        Assert.NotEqual(without, read);
        Assert.NotEqual(without.Tidied(), read.Tidied());
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.Equal(read.Tidied(), MenuDesign.Read(page)!.Tidied());
        Assert.Contains("\"" + name + "\"", page, StringComparison.Ordinal);
        Assert.Contains(name + ": ", OnTheDisc(read.Tidied()), StringComparison.Ordinal);
        Assert.Equal(read.TheFormatItNeeds.ToString(CultureInfo.InvariantCulture), Ask("theFormatADesignNeeds(" + with + ")"));

        // And in a template, there and back.
        string kept = "aPartToKeep(" + with + ", 'template', 0).text";
        Assert.Contains("\"" + name + "\"", Ask(kept), StringComparison.Ordinal);
        Assert.Contains("\"" + name + "\"", Ask("theDesignWritten(aDesignWithAPart({}, whatAFileSays(" + kept + "), 'C:/kept').design)"), StringComparison.Ordinal);
    }

    // What no row may be is what it is when nobody said, or its nearest limit,
    // and both sides think the same of it.
    [Theory]
    [MemberData(nameof(EveryRow))]
    public void Nonsense_is_put_right_the_same_by_both(string of, string name, string value)
    {
        string[] designs = [.. new[] { "-99999", "99999", "7.6", "\"javascript:x\"", "\"yes\"", "null", "0", "false", "[1]", value }
            .Select(odd => ADesign(of, "\"" + name + "\": " + odd))];
        string[] pages = Ask("[" + string.Join(", ", designs.Select(with => "theDesignWritten(theDesignOf({ design: " + with + " }, true))")) + "].join('~~')").Split("~~");

        Assert.Equal(designs.Length, pages.Length);

        for (int at = 0; at < designs.Length; at++)
        {
            Assert.True(MenuDesign.Read(designs[at])!.Tidied() == MenuDesign.Read(pages[at])!.Tidied(), designs[at] + "\nthe page made of it\n" + pages[at]);
        }
    }

    [Fact]
    public void A_row_asks_for_no_way_of_writing_past_the_newest()
    {
        Assert.All(DesignRows.OfTheMenu, row => Assert.InRange(row.Since, 1, MenuDesign.TheNewestFormat));
        Assert.All(DesignRows.OfTheButtons, row => Assert.InRange(row.Since, 1, MenuDesign.TheNewestFormat));
        Assert.All(DesignRows.OfTheBar, row => Assert.InRange(row.Since, 1, MenuDesign.TheNewestFormat));
        Assert.All(DesignRows.OfAPicture, row => Assert.InRange(row.Since, 1, MenuDesign.TheNewestFormat));
        Assert.Equal("6", Ask("THE_NEWEST_FORMAT"));
    }

    private static string ADesign(string of, string says)
    {
        string more = says.Length == 0 ? string.Empty : ", " + says;

        return "{\"lineIn\": \"corner\""
            + (of == "menu" ? more : string.Empty)
            + ", \"buttons\": {\"height\": 40, \"gap\": 9, \"align\": \"left\", \"colour\": \"#102030\", \"opacity\": 20, \"edge\": \"none\"" + (of == "buttons" ? more : string.Empty) + "}"
            + ", \"pictures\": [{\"file\": \"C:/art/a.png\", \"left\": 10, \"top\": 10, \"width\": 100, \"height\": 80" + (of == "picture" ? more : string.Empty) + "}]"
            + (of == "bar" ? ", \"bar\": {\"left\": 10, \"top\": 10, \"height\": 100, \"width\": 12, \"track\": \"#102030\", \"face\": \"#405060\"" + more + "}" : string.Empty) + "}";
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
