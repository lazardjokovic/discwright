using System.Diagnostics;
using System.Text;

using DiscWright.Core;
using DiscWright.Imaging;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.Staging;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// A picture for one game's screen and no other: a banner, a logo or a whole
/// background of that game's own, from the page that arranges to the disc.
/// </summary>
/// <remarks>
/// A tester, 26 December 2026, on hearing that the games share a layout: "I
/// figured that's how you'd add banners/other pictures to each game
/// separately, unless those are also shared".
/// </remarks>
public sealed class APictureForOneGame : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwonegame_" + Guid.NewGuid().ToString("N")[..8]);

    public APictureForOneGame()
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

    // ------------------------------------------------- what the app keeps

    [Theory]
    [InlineData("Harbour")]
    [InlineData("Tom & Jerry <Deluxe> \"2\"")]
    [InlineData("Wied\u017amin 3 \u2122")]
    public void What_the_page_wrote_is_read_and_written_again_as_it_was(string game)
    {
        MenuDesign read = MenuDesign.Read("{\"pictures\": [{\"file\": \"a.png\", \"left\": 0, \"top\": 0, \"width\": 760, \"height\": 480, \"shownOn\": \"game\", \"game\": " + System.Text.Json.JsonSerializer.Serialize(game) + "}]}")!;
        DesignPicture picture = Assert.Single(read.PicturesOrNone);

        Assert.Equal((DesignPicture.OnOneGame, game), (picture.ShownOnTidied, picture.GameTidied));
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.Equal(game, Assert.Single(read.Tidied().PicturesOrNone).Game);
        Assert.Equal(4, read.TheFormatItNeeds);
    }

    [Theory]
    [InlineData("game", null)]
    [InlineData("game", "")]
    [InlineData("game", "   ")]
    [InlineData("games", "Harbour")]
    [InlineData("list", "Harbour")]
    [InlineData(null, "Harbour")]
    [InlineData("Game", "Harbour")]
    public void A_picture_said_to_be_for_no_game_or_for_a_game_and_a_screen_is_for_no_one_game(string? on, string? game)
    {
        DesignPicture picture = new("a.png", 0, 0, 30, 40, ShownOn: on, Game: game);

        Assert.Null(picture.GameTidied);
        Assert.Equal(on is "games" or "list" ? on : null, picture.ShownOnTidied);
        Assert.DoesNotContain("\"game\"", new MenuDesign(Pictures: [picture]).Written(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(300, true)]
    [InlineData(301, false)]
    public void A_name_longer_than_any_game_has_is_no_name_to_the_app_or_the_page(int letters, bool taken)
    {
        string name = new('n', letters);

        Assert.Equal(taken, new DesignPicture("a.png", 0, 0, 30, 40, ShownOn: "game", Game: name).GameTidied is not null);
        Assert.Equal(taken ? "yes" : "no", Ask("theGameAPictureIsFor({ shownOn: 'game', game: '" + name + "' }) !== '' ? 'yes' : 'no'"));
    }

    [Fact]
    public void A_disc_takes_the_pictures_of_the_games_on_it_and_every_picture_for_no_one_game()
    {
        MenuDesign design = new(
            Pictures: [For("a", "Bigfell"), Plain("b"), For("c", "Harbour"), Plain("d") with { ShownOn = "games" }, Plain("e") with { ShownOn = "list" }],
            Groups: ["picture0", "picture2"]);

        Assert.Same(design, design.ForTheGames(["Harbour", "Bigfell", "Another"]));
        Assert.Equal(["b", "c", "d", "e"], design.ForTheGames(["Harbour"]).PicturesOrNone.Select(picture => picture.File));
        Assert.Equal(["b", "d", "e"], design.ForTheGames(["harbour"]).PicturesOrNone.Select(picture => picture.File));
        Assert.Null(design.ForTheGames(["Harbour"]).Groups);
    }

    // ------------------------------------------------- what a disc carries

    [Fact]
    public async Task One_disc_of_three_games_carries_each_ones_picture_by_the_name_it_came_with()
    {
        // Renamed on the menu, which the picture knows nothing of.
        BuiltDiscs built = await Built(aDiscEach: false, 700, renamed: true);
        string menu = Path.Combine(Assert.Single(built.Discs).Folder, "AUTORUN");
        string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

        Assert.Equal(["1.png", "2.png", "3.png", "4.png"], PicturesIn(menu));

        foreach (string game in new[] { "Bigfell", "Harbour", "Lantern" })
        {
            Assert.Contains("shownOn: \"game\", game: \"" + game + "\"", page, StringComparison.Ordinal);
            Assert.Contains("name: \"" + game + " as I call it\", match: \"" + game + "\"", page, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task With_a_disc_for_each_game_every_disc_carries_its_own_games_picture_and_not_the_others()
    {
        BuiltDiscs built = await Built(aDiscEach: true, 8, renamed: false);

        Assert.Equal(3, built.Discs.Count);

        foreach ((string game, byte shade) in new[] { ("Bigfell", (byte)10), ("Harbour", (byte)60), ("Lantern", (byte)110) })
        {
            string menu = Path.Combine(built.Discs.Single(disc => File.ReadAllText(Path.Combine(disc.Folder, "AUTORUN", "menu.hta")).Contains("match: \"" + game + "\"", StringComparison.Ordinal)).Folder, "AUTORUN");
            string page = File.ReadAllText(Path.Combine(menu, "menu.hta"));

            Assert.Equal(["1.png", "2.png"], PicturesIn(menu));
            Assert.Equal(200, ShadeOf(Path.Combine(menu, "design", "1.png")));
            Assert.Equal(shade, ShadeOf(Path.Combine(menu, "design", "2.png")));
            Assert.Contains("file: \"design/2.png\"", page, StringComparison.Ordinal);
            Assert.Contains("shownOn: \"game\", game: \"" + game + "\"", page, StringComparison.Ordinal);
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, "shownOn: \"game\""));
        }
    }

    [Fact]
    public async Task A_set_the_games_share_carries_every_ones_picture_on_every_disc()
    {
        BuiltDiscs built = await Built(aDiscEach: false, 8, renamed: false);

        Assert.True(built.Discs.Count > 1);
        Assert.All(built.Discs, disc => Assert.Equal(["1.png", "2.png", "3.png", "4.png"], PicturesIn(Path.Combine(disc.Folder, "AUTORUN"))));
    }

    [Fact]
    public void The_room_a_disc_is_given_counts_only_the_pictures_it_carries()
    {
        DiscProject all = AProject(aDiscEach: true, renamed: false);
        List<string> asked = [];

        DiscOverhead.For(all.KeepingOnly([all.Games[1]], "ONE"), file => { asked.Add(Path.GetFileName(file)); return 1; });

        Assert.Contains("Harbour.png", asked);
        Assert.DoesNotContain("Bigfell.png", asked);
        Assert.DoesNotContain("Lantern.png", asked);
    }

    // ------------------------------------------------- the menu

    [Theory]
    [InlineData("list", "", "no")]
    [InlineData("games", "Harbour", "yes")]
    [InlineData("games", "Bigfell", "no")]
    [InlineData("games", "harbour", "no")]
    [InlineData("games", "", "no")]
    public void It_is_drawn_on_its_own_games_screen_and_no_other(string on, string game, string drawn)
    {
        Assert.Equal(drawn, Ask("aPictureIsOnTheScreen({ shownOn: 'game', game: 'Harbour' }, '" + on + "', '" + game + "') ? 'yes' : 'no'"));
    }

    [Fact]
    public void Going_from_game_to_game_and_back_draws_each_ones_own_and_what_is_for_them_all()
    {
        // Bigfell's, Harbour's, the games', the main menu's and everyone's.
        Assert.Equal(
            "main ...LE | Bigfell B.G.E | Harbour .HG.E | Lantern ..G.E | main ...LE",
            Ask("(function () { function anImg() { return { style: {}, worn: {}, getAttribute: function (n) { return this.worn[n] || null; }, setAttribute: function (n, v) { this.worn[n] = v; }, removeAttribute: function (n) { delete this[n]; } }; } var els = [anImg(), anImg(), anImg(), anImg(), anImg()], out = [], at;"
                + " document = { getElementById: function (id) { return els[Number(id.replace('picture', ''))] || null; } };"
                + " DISC.design = DESIGN = { pictures: [{ shownOn: 'game', game: 'Bigfell' }, { shownOn: 'game', game: 'Harbour' }, { shownOn: 'games' }, { shownOn: 'list' }, {}] };"
                + " putThePlacesInFront = function () { return false; };"
                + " function seen(where) { var said = where + ' ', n; for (n = 0; n < 5; n++) { said += els[n].style.display === 'none' ? '.' : 'BHGLE'.charAt(n); } out.push(said); }"
                + " thePicturesAreOn('list'); seen('main'); for (at = 0; at < 3; at++) { thePicturesAreOn('games', DISC.games[at]); seen(DISC.games[at].match || DISC.games[at].name); } thePicturesAreOn('list'); seen('main');"
                + " return out.join(' | '); }())"));
    }

    [Fact]
    public void Off_the_games_screens_no_game_is_remembered()
    {
        Assert.Equal(
            "Harbour,,Harbour,",
            Ask("(function () { var out = []; DESIGN = { pictures: [] }; putThePlacesInFront = function () { return false; };"
                + " thePicturesAreOn('games', DISC.games[1]); out.push(picturesAreOnGame); thePicturesAreOn('list'); out.push(picturesAreOnGame);"
                + " thePicturesAreOn('games', DISC.games[1]); out.push(picturesAreOnGame); thePicturesAreOn('games'); out.push(picturesAreOnGame); return out.join(','); }())"));
    }

    // ------------------------------------------------- the page that arranges

    [Fact]
    public void One_game_opens_the_list_from_the_picture_and_choosing_there_keeps_it_and_goes_there()
    {
        Assert.Equal(
            "open for 0 on 0 lit | shut | game Harbour | to game 1 | open for 0 on 1 lit",
            Ask("(function () { var out = []; edOpenTheGames(0); out.push(is()); edPickTheGame(1); out.push(is().replace(/ .*/, '')); out.push(kept(0)); out.push(did.join(',')); edOpenTheGames(0); out.push(is()); return out.join(' | '); }())"));
    }

    [Fact]
    public void The_list_says_what_choosing_there_does_and_lights_the_pictures_game_whatever_is_shown()
    {
        string list = Ask("(function () { DISC.design.pictures[0] = { file: 'x.png', shownOn: 'game', game: 'Lantern' }; edOpenTheGames(0); return things.edGames.innerHTML; }())");

        Assert.StartsWith("<div class=\"edNote\">The picture is shown on the screen of the game you choose, and on no other.</div>", list, StringComparison.Ordinal);
        Assert.Contains("class=\"edGame at on\" id=\"edGame2\"", list, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(list, "edGame[a-z ]* on\""));
    }

    [Theory]
    [InlineData("edOpenTheGames(0); edOpenTheGames(0)", "shut")]
    [InlineData("edOpenTheGames(0); edOpenTheGames()", "open for null on 0")]
    [InlineData("edOpenTheGames(); edOpenTheGames(0)", "open for 0 on 0 lit")]
    [InlineData("edOpenTheGames(0); press({ id: 'stage', parentNode: null })", "shut")]
    [InlineData("edOpenTheGames(0); press(things.edPicturesGame)", "open for 0 on 0 lit")]
    [InlineData("edOpenTheGames(0); edKeyOnTheGames(27)", "shut")]
    public void The_two_buttons_share_one_list_and_neither_leaves_the_others_open(string doing, string then)
    {
        Assert.Equal(then, Ask("(function () { " + doing + "; return is(); }())"));
        Assert.Equal("undefined", Ask("(function () { " + doing + "; return String(DISC.design.pictures[0].shownOn); }())"));
    }

    [Fact]
    public void The_keys_choose_a_game_for_the_picture_too()
    {
        Assert.Equal("game Lantern", Ask("(function () { edOpenTheGames(0); edKeyOnTheGames(40); edKeyOnTheGames(40); edKeyOnTheGames(13); return kept(0); }())"));
    }

    [Fact]
    public void All_the_main_menu_and_the_games_let_go_of_the_one_game()
    {
        Assert.Equal(
            "game Harbour | games undefined | game Harbour | list undefined | game Harbour | undefined undefined",
            Ask("(function () { var out = [], ways = ['games', 'list', ''], at; for (at = 0; at < 3; at++) { edShowPictureOn(0, 'game', 1); out.push(kept(0)); edShowPictureOn(0, ways[at]); out.push(kept(0)); } return out.join(' | '); }())"));
    }

    [Theory]
    [InlineData("{ file: 'x.png' }", "chooserScreen", "")]
    [InlineData("{ file: 'x.png', shownOn: 'list' }", "gameScreen", "to chooser")]
    [InlineData("{ file: 'x.png', shownOn: 'list' }", "chooserScreen", "")]
    [InlineData("{ file: 'x.png', shownOn: 'games' }", "chooserScreen", "to game 0")]
    [InlineData("{ file: 'x.png', shownOn: 'games' }", "gameScreen", "")]
    [InlineData("{ file: 'x.png', shownOn: 'game', game: 'Lantern' }", "chooserScreen", "to game 2")]
    [InlineData("{ file: 'x.png', shownOn: 'game', game: 'Lantern' }", "gameScreen", "to game 2")]
    [InlineData("{ file: 'x.png', shownOn: 'game', game: 'Bigfell' }", "gameScreen", "")]
    [InlineData("{ file: 'x.png', shownOn: 'game', game: 'Elsewhere' }", "chooserScreen", "")]
    public void A_picture_pressed_among_the_parts_is_gone_to_when_it_is_on_another_screen(string picture, string from, string went)
    {
        Assert.Equal(went, Ask("(function () { on = '" + from + "'; DISC.design.pictures[0] = " + picture + "; edGoWhereAPictureIsShown('picture0'); edGoWhereAPictureIsShown('heading'); return did.join(','); }())"));
    }

    [Fact]
    public void Its_row_among_the_parts_goes_there_before_it_is_chosen_and_Ctrl_only_adds_it()
    {
        Assert.Equal(
            "to game 2,chosen picture0 | as well picture0",
            Ask("(function () { var out = []; DISC.design.pictures[0] = { file: 'x.png', shownOn: 'game', game: 'Lantern' };"
                + " edChoose = function (part) { did.push('chosen ' + part); }; edChooseAsWell = function (parts) { did.push('as well ' + parts.join('+')); }; edMoves = function () { return true; };"
                + " window.event = {}; edChooseTheRow('picture0'); out.push(did.join(',')); did = []; on = 'chooserScreen'; window.event = { ctrlKey: true }; edChooseTheRow('picture0'); out.push(did.join(',')); return out.join(' | '); }())"));
    }

    [Theory]
    [InlineData("{ file: 'x.png' }", 3, "Shown on [All] Main menu Games One game", "")]
    [InlineData("{ file: 'x.png', shownOn: 'list' }", 3, "Shown on All [Main menu] Games One game", "main menu")]
    [InlineData("{ file: 'x.png', shownOn: 'games' }", 3, "Shown on All Main menu [Games] One game", "games")]
    [InlineData("{ file: 'x.png', shownOn: 'game', game: 'Harbour' }", 3, "Shown on All Main menu Games [Only Tom &amp; Jerry]", "one game")]
    [InlineData("{ file: 'x.png', shownOn: 'game', game: 'Lantern' }", 3, "Shown on All Main menu Games [Only A Very Long Name Of A...]", "one game")]
    [InlineData("{ file: 'x.png', shownOn: 'game', game: 'Gone & <Lost>' }", 3, "Shown on All Main menu Games [One game] Not shown on this disc: it is for Gone &amp; &lt;Lost&gt;, which is not on it.", "not on this disc")]
    [InlineData("{ file: 'x.png' }", 1, "", "")]
    [InlineData("{ file: 'x.png', shownOn: 'games' }", 1, "", "")]
    [InlineData("{ file: 'x.png', shownOn: 'game', game: 'Bigfell' }", 1, "", "")]
    [InlineData("{ file: 'x.png', shownOn: 'game', game: 'Harbour' }", 1, "Shown on All Not shown on this disc: it is for Harbour, which is not on it.", "not on this disc")]
    [InlineData("{ file: 'x.png', shownOn: 'list' }", 1, "Shown on All Not shown on this disc: it is for the main menu, and a disc of one game has none.", "not on this disc")]
    public void Its_tools_and_its_row_say_where_it_is_shown_and_when_it_is_not(string picture, int games, string tools, string row)
    {
        Assert.Equal(
            (tools + " | " + row).Trim(),
            Ask("(function () { var p = " + picture + "; DISC.games[1].name = 'Tom & Jerry'; DISC.games[2].name = 'A Very Long Name Of A Game Indeed'; DISC.games.length = " + games + ";"
                + " return edTheScreensOfAPicture(p, 0).replace(/<a class=\"edB on\"[^>]*>([^<]*)<\\/a>/g, ' [$1] ').replace(/<[^>]*>/g, ' ').replace(/ &#9662;/g, '').replace(/\\s+/g, ' ').replace(/^ | $/g, '') + ' | ' + edWhereAPictureIsSaid(p); }())"));
    }

    [Fact]
    public void Kept_by_itself_it_is_for_no_game_and_in_a_template_it_stays_its_games()
    {
        const string From = "{ pictures: [{ file: 'C:/x.png', left: 1, top: 2, width: 60, height: 40, turned: 5, shownOn: 'game', game: 'Harbour' }] }";

        Assert.Equal(
            "picture undefined undefined 5 | template game Harbour 5",
            Ask("(function () { var out = [], kinds = ['picture', 'template'], at, p; for (at = 0; at < 2; at++) { p = whatAFileSays(aPartToKeep(" + From + ", kinds[at], 0).text).pictures[0]; out.push([kinds[at], String(p.shownOn), String(p.game), p.turned].join(' ')); } return out.join(' | '); }())"));

        // And a file somebody wrote by hand is held to the same.
        Assert.Equal(
            "picture undefined | template Harbour",
            Ask("(function () { var out = [], kinds = ['picture', 'template'], at; for (at = 0; at < 2; at++) { out.push(kinds[at] + ' ' + String(aDesignWithAPart({}, whatAFileSays('{\"kind\": \"' + kinds[at] + '\", \"pictures\": [{\"file\": \"x.png\", \"left\": 0, \"top\": 0, \"width\": 60, \"height\": 40, \"shownOn\": \"game\", \"game\": \"Harbour\"}]}'), 'C:/kept').design.pictures[0].game)); } return out.join(' | '); }())"));
    }

    // ------------------------------------------------- helpers

    private static DesignPicture Plain(string file) => new(file, 10, 10, 60, 40);

    private static DesignPicture For(string file, string game) => Plain(file) with { ShownOn = DesignPicture.OnOneGame, Game = game };

    private static List<string> PicturesIn(string menu) =>
        [.. Directory.GetFiles(Path.Combine(menu, "design")).Select(file => Path.GetFileName(file)!).Order(StringComparer.Ordinal)];

    private static int ShadeOf(string picture)
    {
        using System.Drawing.Bitmap read = new(picture);

        return read.GetPixel(3, 3).R;
    }

    private string APicture(string name, byte shade)
    {
        string path = Path.Combine(_folder, name + ".png");

        using System.Drawing.Bitmap picture = new(8, 8);
        using System.Drawing.Graphics draws = System.Drawing.Graphics.FromImage(picture);

        draws.Clear(System.Drawing.Color.FromArgb(shade, 20, 30));
        picture.Save(path);

        return path;
    }

    private DiscProject AProject(bool aDiscEach, bool renamed)
    {
        List<GameFolder> games = [];
        List<DesignPicture> pictures = [Plain(APicture("all", 200))];
        byte shade = 10;

        foreach (string name in new[] { "Bigfell", "Harbour", "Lantern" })
        {
            string folder = Path.Combine(_folder, name);
            ListedFile installer = new("setup_" + name.ToLowerInvariant() + ".exe", 3 * 1024 * 1024);

            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, installer.Name), new byte[installer.Bytes]);
            games.Add(new GameFolder(folder, GameKind.GogInstaller, renamed ? name + " as I call it" : name, name, installer, [installer], [], null));
            pictures.Add(For(APicture(name, shade), name));
            shade += 50;
        }

        return new DiscProject("THREE", games, new DiscOptions(ADiscForEachGame: aDiscEach, Design: new MenuDesign(Pictures: pictures)));
    }

    private async Task<BuiltDiscs> Built(bool aDiscEach, int megabytes, bool renamed)
    {
        DiscBuilder builder = new(
            new WindowsFileSystem(), new WindowsStageWriter(), new WindowsImages(), new Sha256Hasher(),
            "2.3.0+test", () => DateTimeOffset.UnixEpoch);

        Outcome<BuiltDiscs> built = await builder.Build(
            AProject(aDiscEach, renamed), new Medium("TEST", "a test disc", megabytes * 1024L * 1024),
            Path.Combine(_folder, "discs"), null, CancellationToken.None);

        return Assert.IsType<Outcome<BuiltDiscs>.Ok>(built).Value;
    }

    // A page being arranged, with one picture on it and three games, as far
    // as the list of games and a picture's tools can tell.
    private const string APage = """
        SET = null;
        DISC = { design: { pictures: [{ file: 'x.png' }] }, games: [{ name: 'Bigfell' }, { name: 'Harbour', match: 'Harbour' }, { name: 'My Lantern', match: 'Lantern' }] };
        var on = 'chooserScreen', did = [], things = {};
        theScreenShowing = function () { return on; };
        theDesign = function () { return DISC.design; };
        edDo = function (change) { change(DISC.design); };
        edShow = function (which) { did.push('to ' + which + (which === 'game' ? ' ' + edTheGameShown() : '')); on = which === 'game' ? 'gameScreen' : 'chooserScreen'; };
        window = {}; document = { body: { appendChild: function (made) { things[made.id] = made; } }, createElement: function () { return { style: {}, innerHTML: '', scrollTop: 0, clientHeight: 200, parentNode: null }; } };
        function aButton(id) { var a = { className: 'edB', tagName: 'A' }; things[id] = { id: id, a: a, parentNode: null, getElementsByTagName: function () { return [a]; }, getBoundingClientRect: function () { return { left: 500, bottom: 300 }; } }; a.parentNode = things[id]; }
        aButton('edWhichGame'); aButton('edPicturesGame');
        el = function (id) { return /^edGame\d+$/.test(id) ? { offsetTop: 40, offsetHeight: 27 } : things[id]; };
        function kept(at) { var p = DISC.design.pictures[at]; return p.shownOn + ' ' + p.game; }
        function is() { return things.edGames.style.display === 'none' ? 'shut' : 'open for ' + arranging.pickingFor + ' on ' + arranging.picking + (/ on$/.test(things.edPicturesGame.a.className) ? ' lit' : ''); }
        function press(what) { window.event = { srcElement: what }; window.event.button = 1; edPressedAnywhere(); }
        arranging.desk = theDeskAt(1, 1920, 1152);
        edMakeTheGames();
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
