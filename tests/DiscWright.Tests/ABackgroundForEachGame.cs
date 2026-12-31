using System.Diagnostics;
using System.Text;

using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// A game's own background, chosen in one press on that game's screen while
/// arranging. xniwo, discwright#98, 20 December 2026.
/// </summary>
/// <remarks>
/// It is a picture for one game that fills the menu, so what a disc does with
/// one is <see cref="APictureForOneGame"/>'s. What is new is finding it, where
/// it goes among the others, a picture bigger than the menu, and how many.
/// </remarks>
public sealed class ABackgroundForEachGame : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dwbehind").FullName;

    public ABackgroundForEachGame()
    {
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
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    // ------------------------------------------------- the row

    [Theory]
    [InlineData("chooserScreen", 3, "Each game can have a background of its own: go to its screen and choose one here.")]
    [InlineData("gameScreen", 3, "This game's[Choose a picture...]")]
    [InlineData("gameScreen", 1, "")]
    [InlineData("chooserScreen", 1, "")]
    public void The_row_is_about_the_game_in_sight_and_only_where_there_are_several(string on, int games, string says)
    {
        Assert.Equal(says, Ask("(function () { on = '" + on + "'; DISC.games.length = " + games + "; return words(edThisGamesBackgroundsRow()); }())"));
    }

    [Fact]
    public void It_stands_under_the_menus_own_background()
    {
        Assert.Equal(
            "Background[Choose a picture...]This game's[Choose a picture...]Video[Choose a video...]",
            Ask("(function () { on = 'gameScreen'; edHasABackground = function () { return false; }; return words(edTheBackgroundsRow().replace(/<div class=.edNote.>[^<]*<.div>/g, '')); }())"));
    }

    [Fact]
    public void Chosen_changed_and_taken_off_one_game_at_a_time()
    {
        Assert.Equal(
            "a.jpg game Bigfell -46,0 853x480 chosen picture0 | This game's[Another...][Take it off]"
                + " | Harbour: This game's[Choose a picture...]"
                + " | a.jpg game Bigfell -46,0 853x480; b.jpg game Harbour 0,0 760x480"
                + " | a.jpg game Bigfell -46,0 853x480; c.jpg game Harbour 0,-266 760x1013"
                + " | c.jpg game Harbour 0,-266 760x1013",
            Ask("(function () { var out = []; on = 'gameScreen';"
                + " choose('a.jpg', 1920, 1080); out.push(all() + ' ' + did.pop()); out.push(words(edThisGamesBackgroundsRow()));"
                + " arranging.game = 1; out.push('Harbour: ' + words(edThisGamesBackgroundsRow())); choose('b.jpg', 1520, 960); out.push(sorted());"
                + " choose('c.jpg', 900, 1200); out.push(sorted());"
                + " arranging.game = 0; edTakeOffPicture(theBackgroundOfAGame(DISC.design, 'Bigfell')); out.push(all()); return out.join(' | '); }())"));
    }

    [Theory]
    // Under a logo that was there first.
    [InlineData("[{ file: 'logo.png', left: 9, top: 9, width: 50, height: 50 }]", "new.jpg logo.png")]
    // Over a picture that fills every screen, or it would never be seen.
    [InlineData("[{ file: 'all.png', left: 0, top: 0, width: 760, height: 480 }, { file: 'logo.png', left: 9, top: 9, width: 50, height: 50 }]", "all.png new.jpg logo.png")]
    [InlineData("[{ file: 'games.png', left: 0, top: 0, width: 760, height: 480, shownOn: 'games' }]", "games.png new.jpg")]
    // The main menu's own is not on this screen, and one on top is over it anyway.
    [InlineData("[{ file: 'main.png', left: 0, top: 0, width: 760, height: 480, shownOn: 'list' }]", "new.jpg main.png")]
    [InlineData("[{ file: 'glass.png', left: 0, top: 0, width: 760, height: 480, onTop: true }]", "new.jpg glass.png")]
    public void It_goes_under_the_pictures_and_over_what_fills_every_screen(string pictures, string order)
    {
        Assert.Equal(
            order,
            Ask("(function () { on = 'gameScreen'; DISC.design.pictures = " + pictures + "; choose('new.jpg', 760, 480); var out = [], at; for (at = 0; at < DISC.design.pictures.length; at++) { out.push(DISC.design.pictures[at].file); } return out.join(' '); }())"));
    }

    [Fact]
    public void A_games_banner_is_not_its_background_and_stays()
    {
        Assert.Equal(
            "new.jpg game Bigfell 0,0 760x480; banner.png game Bigfell 0,0 760x100",
            Ask("(function () { on = 'gameScreen'; DISC.design.pictures = [{ file: 'banner.png', left: 0, top: 0, width: 760, height: 100, shownOn: 'game', game: 'Bigfell' }]; choose('new.jpg', 760, 480); return all(); }())"));
    }

    [Fact]
    public void The_groups_still_name_the_same_pictures()
    {
        Assert.Equal(
            "picture1 picture2",
            Ask("(function () { on = 'gameScreen'; DISC.design.pictures = [{ file: 'a.png', left: 9, top: 9, width: 50, height: 50 }, { file: 'b.png', left: 90, top: 9, width: 50, height: 50 }]; DISC.design.groups = ['picture0 picture1'];"
                + " choose('new.jpg', 760, 480); return String(DISC.design.groups); }())"));
    }

    // ------------------------------------------------- fetched and let go

    [Fact]
    public void One_games_picture_is_fetched_on_its_screen_and_let_go_of_when_it_is_left()
    {
        // The second is for every screen, and is never asked for again.
        Assert.Equal(
            "main none/- shown/b.jpg | Bigfell shown/a.jpg shown/b.jpg | Harbour none/- shown/b.jpg | Bigfell shown/a.jpg shown/b.jpg, fetched 3",
            Ask("(function () { var els = [anImg(), anImg()], out = [];"
                + " document.getElementById = function (id) { return els[Number(id.replace('picture', ''))] || null; };"
                + " asThePageAsksForAFile = function (name) { return name; }; putThePlacesInFront = function () { return false; };"
                + " DISC.design = DESIGN = { pictures: [{ file: 'a.jpg', shownOn: 'game', game: 'Bigfell' }, { file: 'b.jpg' }] };"
                + " function seen(where) { var said = where, n; for (n = 0; n < 2; n++) { said += ' ' + (els[n].style.display === 'none' ? 'none' : 'shown') + '/' + (els[n].src || '-'); } out.push(said); }"
                + " thePicturesAreOn('list'); seen('main'); thePicturesAreOn('games', DISC.games[0]); seen('Bigfell'); thePicturesAreOn('games', DISC.games[1]); seen('Harbour'); thePicturesAreOn('games', DISC.games[0]); seen('Bigfell');"
                + " return out.join(' | ') + ', fetched ' + (els[0].fetched + els[1].fetched); }())"));
    }

    // ------------------------------------------------- bigger than the menu

    [Theory]
    [InlineData(0, 0, 760, 480, "0,0,760,480", 1)]
    [InlineData(-46, 0, 853, 480, "-46,0,853,480", 6)]
    [InlineData(0, -266, 760, 1013, "0,-266,760,1013", 6)]
    [InlineData(-9999, 9999, 9999, 9999, "-1140,-240,2280,1440", 6)]
    [InlineData(700, 0, 853, 480, "333,0,853,480", 6)]
    [InlineData(-20, 0, 100, 100, "-20,0,100,100", 2)]
    public void The_page_and_the_app_agree_on_where_a_big_one_is_and_which_DiscWright_it_needs(int left, int top, int width, int height, string box, int format)
    {
        MenuDesign design = new MenuDesign(Pictures: [new DesignPicture("a.png", left, top, width, height)]).Tidied();
        DesignPicture held = Assert.Single(design.PicturesOrNone);

        Assert.Equal(box, $"{held.Left},{held.Top},{held.Width},{held.Height}");
        Assert.Equal(format, design.TheFormatItNeeds);
        Assert.Equal(
            box + " " + format,
            Ask("(function () { var d = theDesignOf({ design: { pictures: [{ file: 'a.png', left: " + left + ", top: " + top + ", width: " + width + ", height: " + height + " }] } }, true), p = d.pictures[0]; return [p.left, p.top, p.width, p.height].join(',') + ' ' + theDesignWrittenAs(d); }())"));
    }

    [Theory]
    [InlineData(20, 1)]
    [InlineData(21, 6)]
    [InlineData(60, 6)]
    public void More_pictures_than_an_older_one_keeps_says_so(int many, int format)
    {
        MenuDesign design = new(Pictures: [.. Enumerable.Range(0, many).Select(each => new DesignPicture("a.png", each, 0, 30, 30))]);

        Assert.Equal(many, design.Tidied().PicturesOrNone.Count);
        Assert.Equal(format, design.TheFormatItNeeds);
        Assert.Equal(format.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask("(function () { var many = [], at; for (at = 0; at < " + many + "; at++) { many.push({ file: 'a.png', left: at, top: 0, width: 30, height: 30 }); } return String(theDesignWrittenAs(theDesignOf({ design: { pictures: many } }, true))); }())"));
    }

    [Theory]
    // Pulled out it stops where it was, and in it comes: nothing jumps to the edge.
    [InlineData("e", 40, "-46,0,853,480")]
    [InlineData("e", -20, "-46,0,833,480")]
    [InlineData("w", -40, "-46,0,853,480")]
    [InlineData("w", 10, "-36,0,843,480")]
    public void A_side_of_a_big_one_is_pulled_from_where_it_is(string handle, int by, string box)
    {
        Assert.Equal(box, Ask("(function () { var b = aBoxStretched({ left: -46, top: 0, width: 853, height: 480 }, '" + handle + "', " + by + ", 0, 8, 8, true, null, 0, true); return [b.left, b.top, b.width, b.height].join(','); }())"));
    }

    // ------------------------------------------------- helpers

    private const string APage = """
        SET = null;
        DISC = { design: { pictures: [] }, games: [{ name: 'Bigfell' }, { name: 'My Harbour', match: 'Harbour' }, { name: 'Lantern' }] };
        var on = 'chooserScreen', did = [], probe = null;
        window = {}; document = {};
        theScreenShowing = function () { return on; };
        theDesign = function () { return DISC.design; };
        edDo = function (change) { change(DISC.design); };
        edChoose = function (part) { did.push('chosen ' + part); };
        asThePageAsksForAFile = function (name) { return name; };
        Image = function () { probe = this; };
        function choose(file, wide, high) { edAskForACheckedPicture = function (then) { then(file); }; edChooseThisGamesBackground(); probe.width = wide; probe.height = high; probe.onload(); }
        function said(p) { return p.file + ' ' + p.shownOn + ' ' + p.game + ' ' + p.left + ',' + p.top + ' ' + p.width + 'x' + p.height; }
        function all() { var out = [], at; for (at = 0; at < DISC.design.pictures.length; at++) { out.push(said(DISC.design.pictures[at])); } return out.join('; '); }
        function sorted() { return all().split('; ').sort().join('; '); }
        function words(html) { return html.replace(/<a [^>]*>([^<]*)<\/a>/g, '[$1]').replace(/<[^>]*>/g, ''); }
        function theDesignWrittenAs(design) { return whatAFileSays(theDesignWritten(design)).format; }
        function anImg() { return { style: {}, worn: {}, fetched: 0, getAttribute: function (n) { return this.worn[n] || null; }, setAttribute: function (n, v) { this.worn[n] = v; if (v) { this.fetched++; } }, removeAttribute: function (n) { delete this[n]; } }; }
        """;

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\" src=\"design.js\" />\n  <script language=\"JScript\" src=\"editor.js\" />\n"
                + "  <script language=\"JScript\">\n    " + APage + "\n    WScript.Echo(String(" + expression + "));\n  </script>\n</job>\n",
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
