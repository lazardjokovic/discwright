using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Several versions of a game under one button of the main menu, as ShaMana999
/// asked on 30 December 2026: which rows each list has, what they say, the way
/// there and back by the mouse and by the keys, and that nothing else about a
/// game changes for being one of them.
/// </summary>
/// <remarks>
/// The page's own script, as a disc has it, run by <c>cscript</c> against a
/// page stood in for, as in <see cref="EveryGameInstalledInOneGo"/>.
/// </remarks>
public sealed class SeveralVersionsUnderOneButton : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwversions_" + Guid.NewGuid().ToString("N")[..8]);

    public SeveralVersionsUnderOneButton() => Directory.CreateDirectory(Path.Combine(_folder, "disc", "AUTORUN"));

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

    private static MenuGame Version(string name, string under) => new(name, "setup.exe", string.Empty) { Under = under };

    private static MenuGame Game(string name) => new(name, "setup.exe", string.Empty);

    /// <summary>Two games, and three versions of one between them.</summary>
    private static readonly MenuGame[] Five =
    [
        Game("Emberfall"),
        Version("Harbour Tales", "Harbour Tales"),
        Version("Harbour Tales (Remastered)", "Harbour Tales"),
        Game("Quiet Orchard"),
        Version("Harbour Tales - 32-bit", "Harbour Tales"),
    ];

    private const string Seen =
        "function el(id) { return document.getElementById(id); }\n"
        + "function rows() { var said = [], html = el('gameList').innerHTML, find = /gameRow(\\d+)/g, one; while ((one = find.exec(html)) !== null) { said.push(el('gameRow' + one[1]).innerText); } return said.join(' / '); }\n"
        + "function shown(id) { return el(id).style.display === 'none' ? 'no' : 'yes'; }\n"
        + "function where() { return (el('chooserScreen').style.display === 'block' ? 'list' : 'game') + ' ' + theScreenShowing(); }\n"
        + "whereTheGameIs = function () { return null; }; el('whereScreen').style.display = 'none';\n";

    [Fact]
    public void The_main_menu_has_one_button_for_them_where_the_first_would_be()
    {
        string[] went = OnThePage(
            Five,
            "showChooser(); out.push(rows()); out.push(el('discName').innerText + '|' + el('pickOne').innerText + '|back ' + shown('chooserBack') + '|exit ' + shown('chooserExit'));\n"
            + "out.push(el('gameList').innerHTML.replace(/<span[^>]*><\\/span>/g, '').match(/show\\w+\\(\\d+\\)/g).join(' '));\n");

        Assert.Equal(
            [
                "Emberfall / Harbour Tales / Quiet Orchard",
                "The Disc|Pick a game|back no|exit yes",
                "showGame(0) showTheVersionsOf(1) showGame(3)",
            ],
            went);
    }

    [Fact]
    public void Its_screen_has_a_button_for_each_without_the_words_over_them()
    {
        string[] went = OnThePage(
            Five,
            "showChooser(); showTheVersionsOf(1); out.push(rows());\n"
            + "out.push(el('discName').innerText + '|' + el('pickOne').innerText + '|back ' + shown('chooserBack') + '|exit ' + shown('chooserExit')"
            + " + '|manual ' + shown('chooserManual') + '|extras ' + shown('chooserExtras') + '|all ' + (el('gameList').innerHTML.indexOf('installAll') >= 0));\n"
            + "out.push(el('gameList').innerHTML.match(/show\\w+\\(\\d+\\)/g).join(' ')); out.push(theScreenShowing());\n"

            // And back on the main menu everything of the disc's is there again.
            + "showChooser(); out.push('manual ' + shown('chooserManual') + '|extras ' + shown('chooserExtras') + '|all ' + (el('gameList').innerHTML.indexOf('installAll') >= 0) + '|' + el('pickOne').innerText + '|back ' + shown('chooserBack'));\n");

        Assert.Equal(
            [
                "Harbour Tales / Remastered / 32-bit",
                "Harbour Tales|Pick a version|back yes|exit yes|manual no|extras no|all false",
                "showGame(1) showGame(2) showGame(4)",
                "versions of Harbour Tales",
                "manual yes|extras yes|all true|Pick a game|back no",
            ],
            went);
    }

    [Fact]
    public void Back_goes_to_the_list_a_game_was_picked_from()
    {
        string[] went = OnThePage(
            Five,
            "showChooser(); showTheVersionsOf(1); showGame(2); out.push(where() + '|' + el('gameName').innerText);\n"
            + "goBack(); out.push(where() + '|' + rows()); out.push(theRowOfTheGameLeft() === el('gameRow2').parentNode);\n"
            + "showChooser(); out.push(where()); out.push(theRowOfTheGameLeft() === el('gameRow1').parentNode);\n"
            + "showGame(3); goBack(); out.push(where()); out.push(theRowOfTheGameLeft() === el('gameRow3').parentNode);\n");

        Assert.Equal(
            [
                "game game 2|Harbour Tales (Remastered)",
                "list versions of Harbour Tales|Harbour Tales / Remastered / 32-bit",
                "true",
                "list chooserScreen",
                "true",
                "list chooserScreen",
                "true",
            ],
            went);
    }

    [Theory]
    // One version alone on a disc of a set, or after the others were taken off.
    [InlineData("Emberfall,Harbour Tales (Remastered)>Harbour Tales", "Emberfall / Harbour Tales (Remastered)")]
    // Every game of the disc is a version: the main menu is their list.
    [InlineData("Harbour Tales>Harbour Tales,Harbour Tales (Remastered)>Harbour Tales", "Harbour Tales / Harbour Tales (Remastered)")]
    // Two buttons, each with its own.
    [InlineData("A 1>A,B 1>B,A two>A,B two>B", "A / B")]
    // Words that only begin alike are two buttons.
    [InlineData("A x>A,A y>A,A b x>A b,A b y>A b", "A / A b")]
    public void What_the_main_menu_lists(string games, string rows)
    {
        MenuGame[] made = [.. games.Split(',').Select(each => each.Split('>')).Select(each => each.Length > 1 ? Version(each[0], each[1]) : Game(each[0]))];

        Assert.Equal([rows], OnThePage(made, "showChooser(); out.push(rows());\n"));
    }

    [Fact]
    public void A_list_of_nothing_but_versions_has_no_way_back_and_is_still_picked_from()
    {
        string[] went = OnThePage(
            [Version("Harbour Tales", "Harbour Tales"), Version("Harbour Tales (Remastered)", "Harbour Tales")],
            "showChooser(); out.push(theScreenShowing() + '|back ' + shown('chooserBack')); showGame(1); goBack(); out.push(theScreenShowing());\n");

        Assert.Equal(["chooserScreen|back no", "chooserScreen"], went);
    }

    [Theory]
    [InlineData("Harbour Tales (Remastered)", "Harbour Tales", "Remastered")]
    [InlineData("Harbour Tales [32-bit]", "Harbour Tales", "32-bit")]
    [InlineData("Harbour Tales: Gold", "Harbour Tales", "Gold")]
    [InlineData("harbour tales Gold Edition", "Harbour Tales", "Gold Edition")]
    [InlineData("Harbour Tales (Gold) (64-bit)", "Harbour Tales", "(Gold) (64-bit)")]
    // Nothing left with a letter in it, or not those words at all.
    [InlineData("Harbour Tales", "Harbour Tales", "Harbour Tales")]
    [InlineData("Harbour Tales 2", "Harbour Tales", "Harbour Tales 2")]
    [InlineData("Harbour Tales 1.0.8.39", "Harbour Tales", "Harbour Tales 1.0.8.39")]
    [InlineData("Harbour Talesmen", "Harbour Tales", "Harbour Talesmen")]
    [InlineData("The Original", "Harbour Tales", "The Original")]
    [InlineData("Harbour Tales", "", "Harbour Tales")]
    public void What_a_versions_button_says(string name, string under, string says) =>
        Assert.Equal(
            [says],
            OnThePage([Game("One")], $"out.push(whatAVersionSays({ThePageOnADiscOfASet.AsJScript(name)}, {ThePageOnADiscOfASet.AsJScript(under)}));\n"));

    [Fact]
    public void Install_all_takes_one_version_and_none_when_any_is_there()
    {
        string[] went = OnThePage(
            Five,
            "var there = {}; function has(game) { return there[game.name] === true; }\n"
            + "out.push(theGamesNotInstalled(DISC.games, has, 0).join());\n"
            + "there['Harbour Tales - 32-bit'] = true; out.push(theGamesNotInstalled(DISC.games, has, 0).join());\n"
            + "there.Emberfall = true; out.push(theGamesNotInstalled(DISC.games, has, 2).join()); out.push(installingAllIsOffered(theGamesNotInstalled(DISC.games, has, 2)));\n");

        Assert.Equal(["0,1,3", "0,3", "3", "false"], went);
    }

    [Fact]
    public void Exit_goes_from_it_as_from_a_games_screen_when_a_design_asked()
    {
        string[] went = OnThePage(
            Five,
            "DESIGNED = true; DESIGN = { exitOnMainOnly: true }; showTheWayBackFromTheVersions(); out.push(shown('chooserExit'));\n"
            + "versionsShown = 'Harbour Tales'; showTheWayBackFromTheVersions(); out.push(shown('chooserExit'));\n"
            + "DESIGN = {}; showTheWayBackFromTheVersions(); out.push(shown('chooserExit'));\n");

        Assert.Equal(["yes", "no", "yes"], went);
    }

    [Fact]
    public void Words_with_quotes_and_brackets_in_them_reach_the_page_as_words()
    {
        const string words = "It's <b>\"Tales\"</b> & more";

        string[] went = OnThePage(
            [Game("One"), Version("First", words), Version("Second", words)],
            "showChooser(); out.push(rows()); showTheVersionsOf(1); out.push(el('discName').innerText);\n");

        Assert.Equal(["One / " + words, words], went);
    }

    [Fact]
    public void A_disc_with_no_versions_says_nothing_of_them() =>
        Assert.DoesNotContain("under:", MenuWriter.MenuPage(ADisc([Game("One"), Game("Two")])).Split("</script>")[0].Split("function ")[0], StringComparison.Ordinal);

    private static MenuFacts ADisc(MenuGame[] games) =>
        new("The Disc", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true, Games: games, Manual: "manual.pdf", Extras: "Extras");

    private string[] OnThePage(MenuGame[] games, string test) =>
        ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(ADisc(games)),
            new Uri(Path.Combine(_folder, "disc", "AUTORUN", "menu.hta")).AbsoluteUri,
            Seen + test + "WScript.Echo(out.join('\\n'));\n")
        .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}
