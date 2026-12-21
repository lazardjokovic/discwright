using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Every heading the menu draws a game's name in is kept to three lines, so
/// a very long name never pushes the buttons out of sight.
/// </summary>
/// <remarks>
/// Found on the test machine on 21 December 2026: a disc of one game named
/// with 400 letters. The name headed the menu, filled the panel, and Install
/// was under the window's edge. The page Install opens was headed the same
/// way.
/// </remarks>
public sealed class AHeadingKeptShortOnThePage : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwheading_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _disc;

    private static readonly string Long = string.Concat(Enumerable.Repeat("Duke Nukem and the very long name ", 12)).TrimEnd();

    public AHeadingKeptShortOnThePage()
    {
        _disc = Path.Combine(_folder, "disc");
        Directory.CreateDirectory(Path.Combine(_disc, "AUTORUN"));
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

    private static MenuFacts ADiscOf(params string[] names) =>
        new(
            "LONG", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games: [.. names.Select(name => new MenuGame(name, "setup_game.exe", string.Empty))]);

    /// <summary>
    /// The page run with a ruler of cscript's: twenty letters a line, thirty
    /// high, for any heading; and what one heading then says, with its
    /// ellipsis written as three dots.
    /// </summary>
    private string[] OnThePage(MenuFacts disc, string test) =>
        ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(disc),
            new Uri(Path.Combine(_disc, "AUTORUN", "menu.hta")).AbsoluteUri,
            "howTallItIsDrawn = function (e) { return Math.ceil(e.innerText.length / 20) * 30; };\n"
                + "function heading(id) { var h = document.getElementById(id); return h.innerText.split(String.fromCharCode(8230)).join('...') + '|' + (h.title === '' ? 'nothing under the pointer' : h.title === h.getAttribute('data-whole') ? 'whole under the pointer' : 'title ' + h.title); }\n"
                + test
                + "WScript.Echo(out.join('\\n'));\n")
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void A_disc_of_one_is_headed_with_its_name_kept_to_three_lines()
    {
        string[] went = OnThePage(ADiscOf(Long), "showGame(0); out.push(heading('gameName'));\n");

        Assert.Equal([Long[..59].TrimEnd() + "...|whole under the pointer"], went);
    }

    [Fact]
    public void A_games_screen_on_a_disc_of_several_is_headed_the_same_way()
    {
        string[] went = OnThePage(ADiscOf("Hollow Knight", Long), "showGame(1); out.push(heading('gameName')); showGame(0); out.push(heading('gameName'));\n");

        Assert.Equal(
            [
                Long[..59].TrimEnd() + "...|whole under the pointer",

                // A short one after it is whole, with nothing under the pointer.
                "Hollow Knight|nothing under the pointer",
            ],
            went);
    }

    [Fact]
    public void The_page_install_opens_is_headed_the_same_way()
    {
        string[] went = OnThePage(
            ADiscOf(Long),
            "showGame(0); drawWhereAGameGoes(DISC.games[0], { headline: 'Install', says: 'It goes in E:', go: 'Install', note: '', shortOf: false });\n"
                + "out.push(heading('whereName'));\n");

        Assert.Equal([Long[..59].TrimEnd() + "...|whole under the pointer"], went);
    }

    [Fact]
    public void A_short_name_heads_its_screen_whole_as_it_always_did()
    {
        string[] went = OnThePage(ADiscOf("Hollow Knight"), "showGame(0); out.push(heading('gameName'));\n");

        Assert.Equal(["Hollow Knight|nothing under the pointer"], went);
    }
}
