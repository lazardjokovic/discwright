using System.Diagnostics;
using System.Text;

using DiscWright.Core;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// A whole menu kept as a file of its own, read by the app with the rules the
/// arranging page reads it with.
/// </summary>
/// <remarks>
/// The open item "the app does not read parts" of the write-up of 6 December
/// 2026, closed on 10 December 2026 so that a menu's look kept as a file, which
/// the app opens and not the page, is held to the same rules as a template the
/// page is given.
/// </remarks>
public sealed class TheAppReadsATemplate : IDisposable
{
    private const string Folder = @"C:\looks\stone";

    private const string AWholeMenu = """
        {
          "format": 1,
          "kind": "template",
          "border": "stone-border.png",
          "shaped": true,
          "panel": { "left": 470, "top": 120, "width": 250, "height": 330, "colour": "#060E11", "opacity": 0 },
          "headingAlign": "center",
          "buttons": { "height": 38, "gap": 8, "align": "center", "picture": "button.png", "pictureLit": "button-lit.png",
                       "colour": "#122026", "opacity": 22, "edge": "" },
          "corner": { "left": 40, "top": 420, "column": false },
          "windowButtons": { "left": 676, "top": 42 },
          "pictures": [ { "file": "logo-emberfall.png", "left": 455, "top": 50, "width": 280, "height": 78 } ]
        }
        """;

    private readonly string _scripts = APath.Combine(Path.GetTempPath(), "dwtemplate_" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_scripts))
            {
                Directory.Delete(_scripts, recursive: true);
            }
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void A_whole_menu_comes_back_with_every_picture_named_beside_its_file()
    {
        MenuDesign design = Read(AWholeMenu);

        Assert.Equal(APath.Combine(Folder, "stone-border.png"), design.Border);
        Assert.True(design.Shaped);
        Assert.Equal(APath.Combine(Folder, "button.png"), design.Buttons!.Picture);
        Assert.Equal(APath.Combine(Folder, "button-lit.png"), design.Buttons.PictureLit);
        Assert.Equal(APath.Combine(Folder, "logo-emberfall.png"), Assert.Single(design.PicturesOrNone).File);
        Assert.Equal(new DesignPanel(470, 120, 250, 330, "#060e11", 0), design.Panel);
        Assert.Equal(new DesignCorner(40, 420), design.Corner);
    }

    [Fact]
    public void What_is_off_the_stage_comes_back_on_it()
    {
        MenuDesign design = Read("""{"format": 1, "kind": "template", "panel": {"left": 5000, "top": -40, "width": 99999, "height": 3}}""");

        Assert.Equal(new DesignPanel(0, 0, MenuDesign.StageWidth, design.Panel!.Height, DesignPanel.TheColourItComesIn, 58), design.Panel);
        Assert.InRange(design.Panel.Height, 1, MenuDesign.StageHeight);
    }

    [Fact]
    public void A_kind_is_read_whatever_its_case_as_the_page_reads_it()
    {
        Assert.NotNull(Read(AWholeMenu.Replace("\"template\"", "\"Template\"", StringComparison.Ordinal)).Border);
    }

    [Fact]
    public void A_file_with_the_mark_at_its_front_is_read_like_any_other()
    {
        Assert.Equal(APath.Combine(Folder, "stone-border.png"), Read(((char)0xFEFF) + AWholeMenu).Border);
    }

    [Theory]
    [InlineData("not a file at all")]
    [InlineData("[1, 2]")]
    [InlineData("""{"format": 1}""")]
    [InlineData("""{"format": 1, "kind": "border", "border": "stone-border.png"}""")]
    [InlineData("""{"format": 1, "kind": "icons"}""")]
    [InlineData("""{"format": 1, "kind": 7}""")]
    public void Anything_but_a_whole_menu_is_not_one(string text)
    {
        Assert.Equal("That is not a whole menu", Refused(text).Headline);
    }

    [Theory]
    [InlineData("7")]
    [InlineData("6.5")]
    [InlineData("\"one\"")]
    public void One_written_by_a_newer_DiscWright_is_left_to_it(string format)
    {
        Assert.Equal("That menu was made by a newer DiscWright", Refused("{\"format\": " + format + ", \"kind\": \"template\"}").Headline);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("3")]
    [InlineData("4")]
    public void One_written_the_way_this_DiscWright_writes_is_read(string format)
    {
        // 2 is what a template says when it holds something 2.1.0 did not
        // know, here the list's bar: see MenuDesign.TheFormatItNeeds.
        MenuDesign read = Read("{\"format\": " + format + ", \"kind\": \"template\", \"bar\": {\"left\": 700, \"top\": 96, \"height\": 300}}");

        Assert.Equal(700, read.Bar?.Left);
        Assert.Equal(6, ATemplateFile.Format);
    }

    /// <summary>The names the page's own tests try against a part (APartOfAMenuAsAFile), and a few more.</summary>
    public static TheoryData<string> NamesThatGoSomewhere => [.. Hostile];

    private static readonly string[] Hostile =
    [
        @"..\evil.png",
        @"..\..\Windows\evil.png",
        @"C:\Windows\evil.png",
        @"\\server\share\evil.png",
        "sub/evil.png",
        @"sub\evil.png",
        "file:///C:/evil.png",
        "http://example.invalid/evil.png",
        "evil.exe",
        "evil.png.exe",
        "evil.hta",
        "evil..png",
        "evil.png:stream",
        "evil\"x.png",
        "evil'x.png",
        "evil<x>.png",
        new string('a', 121) + ".png",
        ".png",
    ];

    [Theory]
    [MemberData(nameof(NamesThatGoSomewhere))]
    public void A_picture_named_anywhere_but_beside_it_refuses_the_whole_menu_wherever_it_is_named(string name)
    {
        string written = System.Text.Json.JsonSerializer.Serialize(name);

        foreach (string text in new[]
                 {
                     """{"format": 1, "kind": "template", "border": """ + written + "}",
                     """{"format": 1, "kind": "template", "buttons": {"picture": """ + written + "}}",
                     """{"format": 1, "kind": "template", "pictures": [{"file": """ + written + """, "left": 1, "top": 1, "width": 9, "height": 9}]}""",
                     """{"format": 1, "kind": "template", "icons": {"close": {"picture": """ + written + "}}}",
                 })
        {
            // Refused, or, for a name no design will even carry (one that
            // would end the quotes a page writes it in), left out before it
            // is looked at, as the page leaves it out. Either way nothing is
            // ever named outside the folder.
            switch (ATemplateFile.Read(text, Folder, _ => 10))
            {
                case Outcome<MenuDesign>.No no:
                    Assert.Equal("That menu names a file it may not", no.Refusal.Headline);
                    break;

                case Outcome<MenuDesign>.Ok ok:
                    Assert.Empty(ok.Value.Files);
                    Assert.Empty(MenuDesign.Read(text)?.Files ?? []);
                    break;
            }
        }
    }

    [Fact]
    public void The_app_takes_exactly_the_names_the_page_takes()
    {
        // Held to the page's own rule, run as the page runs it, so the two
        // cannot drift: a name either takes, the other takes.
        string[] names =
        [
            .. Hostile,
            "stone-border.png", "button-lit.PNG", "logo emberfall.jpeg", "a.gif", "okvir é.bmp", "x.jpg", "evil.jpe",
            "fire.webp", "logo.WEBP", "a.webm", "x.tiff",
        ];

        string[] page = ThePageSays(names);

        for (int at = 0; at < names.Length; at++)
        {
            Assert.True(
                ATemplateFile.IsAPictureBesideIt(names[at]) == (page[at] == "yes"),
                "\"" + names[at] + "\": the app says " + ATemplateFile.IsAPictureBesideIt(names[at]) + ", the page " + page[at]);
        }
    }

    [Fact]
    public void A_picture_that_is_not_beside_it_refuses_the_menu()
    {
        Refusal refusal = Refused(AWholeMenu, path => path.EndsWith("button-lit.png", StringComparison.Ordinal) ? null : 10);

        Assert.Equal("A picture of that menu is not there", refusal.Headline);
        Assert.Contains("button-lit.png", refusal.Because, StringComparison.Ordinal);
    }

    [Fact]
    public void A_picture_bigger_than_any_menu_needs_refuses_the_menu()
    {
        Assert.Equal(
            "A picture of that menu is too big",
            Refused(AWholeMenu, path => path.EndsWith("logo-emberfall.png", StringComparison.Ordinal) ? ATemplateFile.MostAPictureWeighs + 1 : 10).Headline);
        Assert.NotNull(Read(AWholeMenu, _ => ATemplateFile.MostAPictureWeighs).Border);
    }

    [Fact]
    public void Only_the_files_it_names_are_asked_about_and_only_beside_it()
    {
        List<string> asked = [];

        Read(AWholeMenu, path => { asked.Add(path); return 10; });

        Assert.Equal(
            ["stone-border.png", "button.png", "button-lit.png", "logo-emberfall.png"],
            asked.Select(path => Path.GetRelativePath(Folder, path)));
    }

    // ---------------------------------------------------------- helpers

    private static MenuDesign Read(string text, Func<string, long?>? sizeOf = null) =>
        Assert.IsType<Outcome<MenuDesign>.Ok>(ATemplateFile.Read(text, Folder, sizeOf ?? (_ => 10))).Value;

    private static Refusal Refused(string text, Func<string, long?>? sizeOf = null) =>
        Assert.IsType<Outcome<MenuDesign>.No>(ATemplateFile.Read(text, Folder, sizeOf ?? (_ => 10))).Refusal;

    /// <summary>What the page's aPictureBesideAPart makes of each name, "yes" or "no", run under cscript.</summary>
    private string[] ThePageSays(string[] names)
    {
        Directory.CreateDirectory(_scripts);

        foreach (string script in new[] { "menu.js", "design.js", "editor.js" })
        {
            File.Copy(TheMenusFiles.AsBuilt(script), APath.Combine(_scripts, script));
        }

        StringBuilder asked = new("var names = [");

        asked.Append(string.Join(", ", names.Select(Js))).Append("];\n")
            .Append("var out = []; for (var at = 0; at < names.length; at++) { out.push(aPictureBesideAPart(names[at]) === names[at] ? \"yes\" : \"no\"); }\n")
            .Append("WScript.Echo(out.join(\"|\"));\n");

        File.WriteAllText(APath.Combine(_scripts, "asked.js"), asked.ToString(), new UTF8Encoding(false));
        File.WriteAllText(
            APath.Combine(_scripts, "ask.wsf"),
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\" src=\"asked.js\" />\n</job>\n",
            new UTF8Encoding(false));

        ProcessStartInfo how = new()
        {
            FileName = "cscript.exe",
            WorkingDirectory = _scripts,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(APath.Combine(_scripts, "ask.wsf"));

        using Process? running = Process.Start(how);
        Assert.NotNull(running);

        string output = WaitingForAScript.WhatItSaid(running, 30_000);

        Assert.True(running.ExitCode == 0, "cscript failed:\n" + output);

        string[] said = output.Trim().Split('|');

        Assert.Equal(names.Length, said.Length);

        return said;
    }

    /// <summary>A string as JScript writes it, every letter outside plain ASCII as its code, because cscript reads a script in the machine's codepage.</summary>
    private static string Js(string text)
    {
        StringBuilder written = new("\"");
        char slash = (char)92;

        foreach (char each in text)
        {
            if (each == slash || each == '"')
            {
                written.Append(slash).Append(each);
            }
            else if (each < 32 || each > 126)
            {
                written.Append(slash).Append('u').Append(((int)each).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                written.Append(each);
            }
        }

        return written.Append('"').ToString();
    }
}
