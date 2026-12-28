using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// The panel makes room for the page that asks where a game goes, or whether
/// it is to be uninstalled, on a design whose panel is too short for it.
/// </summary>
/// <remarks>
/// Seen on the test machine, 23 December 2026: on a panel 164 high the page's
/// own Install stood under the end of the menu and nobody could press it. A
/// design made before a game was installed from that page has such a panel and
/// was never told.
/// </remarks>
public sealed class ThePanelWhileItAsks : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwasks_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _disc;

    public ThePanelWhileItAsks()
    {
        _disc = Path.Combine(_folder, "disc");
        Directory.CreateDirectory(Path.Combine(_disc, "AUTORUN"));
        File.WriteAllText(Path.Combine(_disc, "setup_hollow_knight.exe"), "an installer");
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

    [Theory]
    // A menu nobody arranged, and any panel the page fits in, stay as they are.
    [InlineData("0, 480, 330", "0 480")]
    [InlineData("0, 480, 478", "0 480")]
    [InlineData("60, 350, 330", "60 350")]
    // The one that was seen: what it needs under it first, the rest above.
    [InlineData("306, 164, 330", "122 358")]
    // Near the top there is room under it, and its top stays.
    [InlineData("20, 164, 300", "20 328")]
    // High enough, but standing past the foot of the menu: lifted.
    [InlineData("300, 400, 300", "80 400")]
    // Never past the top, however long the page.
    [InlineData("306, 164, 700", "0 480")]
    public void The_panel_grows_down_and_then_up_until_the_page_fits(string asked, string stands)
    {
        string[] went = OnThePage($"var p = thePanelWhileItAsks({asked}, 480); out.push(p.top + ' ' + p.high);\n");

        Assert.Equal([stands], went);
    }

    private const string AShortPanel =
        "function el(id) { return document.getElementById(id); }\n"
        + "el('panel').offsetTop = 306; el('panel').offsetHeight = 164; el('panel').style.top = '306px'; el('panel').style.height = '164px';\n"
        + "el('whereScreen').offsetTop = 28; el('whereScreen').offsetHeight = 302;\n"
        + "theFoldersGogKeeps = function () { return []; };\n"
        + "whatTheDriveOfAFolderIs = function (folder) { return { drive: 'C:', exists: true, kind: 2, ready: true, free: 128849018880 }; };\n"
        + "function panelIs() { return el('whereScreen').style.display + ' ' + el('panel').style.top + ' ' + el('panel').style.height + ' heading ' + (el('whereName').style.top || 'as it was') + ' line ' + (el('underAll').style.top || 'as it was'); }\n";

    [Fact]
    public void Asking_where_a_game_goes_makes_the_room_and_Cancel_gives_it_back()
    {
        string[] went = OnThePage(
            AShortPanel
            + "showGame(0); doTheThing(); out.push(panelIs());\n"
            // Drawn again while it is up, another folder picked, it does not grow on itself.
            + "showWhereAGameGoes(); out.push(panelIs());\n"
            + "whereCancel(); out.push(panelIs());\n");

        Assert.Equal(
            [
                "block 122px 358px heading as it was line as it was",
                "block 122px 358px heading as it was line as it was",
                "none 306px 164px heading as it was line as it was",
            ],
            went);
    }

    // Placed from the panel's corner, they went up with it.
    [Fact]
    public void A_heading_and_a_line_with_places_of_their_own_stay_there()
    {
        string[] went = OnThePage(
            "DESIGNED = true; DESIGN = { heading: { left: 40, top: 30, width: 360 }, line: { left: 40, top: 392, width: 400 }, pictures: [] };\n"
            + AShortPanel
            + "makeRoomForWhatIsAsked(); out.push(panelIs()); putAwayWhatWasAsked(); out.push(panelIs());\n",
            withTheDesignsRules: true);

        Assert.Equal(
            [
                // 122 down for the panel, and 30 and 392 from the menu's top as before.
                "undefined 122px 358px heading -120px line 270px",
                "none 306px 164px heading as it was line as it was",
            ],
            went);
    }

    // Each of them draws or closes the page by itself.
    [Fact]
    public void Every_page_that_asks_makes_the_room_and_every_one_gives_it_back()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        string drawn = "fitTheWordsOf(document.getElementById(\"whereCancel\"));\n    makeRoomForWhatIsAsked();";
        string text = page.Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Equal(2, text.Split(drawn).Length - 1);
        Assert.Equal(2, text.Split("fitTheWordsOf(document.getElementById(\"whereCancel\"));").Length - 1);
        // One game's page, a set's, Uninstall's, and Cancel and the way in of every game in one go, and the page that asks which program.
        Assert.Equal(6, text.Split("\n    putAwayWhatWasAsked();").Length - 1);
        Assert.Equal(1, text.Split("getElementById(\"whereScreen\").style.display = \"none\"").Length - 1);
    }

    private string[] OnThePage(string test, bool withTheDesignsRules = false)
    {
        MenuFacts disc = new(
            "Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games: [new MenuGame("Hollow Knight", "setup_hollow_knight.exe", string.Empty, Quietly: new(1241513984, AQuietInstall.TheCurrentKindReads))]);

        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(disc),
            new Uri(Path.Combine(_disc, "AUTORUN", "menu.hta")).AbsoluteUri,
            "var out = [];\n" + test + "WScript.Echo(out.join('\\n'));\n",
            withTheDesignsRules: withTheDesignsRules);

        return went.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }
}
