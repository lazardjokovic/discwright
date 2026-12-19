using System.Diagnostics;
using System.Text;
using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// A game's patches installed from the disc's menu without GOG's windows:
/// which chains, where in a chain the update begins for the game as it is,
/// how a patch is known to have taken, what is said, and that the page runs
/// them one after the other, holds the buttons and draws the bar.
/// </summary>
/// <remarks>
/// Asked for by the owner on 17 December 2026: an update is to install from
/// the menu the same way the game does. The figures are the ones measured on
/// the test machine on 19 December, with Hollow Knight put back to 1.5.12618
/// and its patch to 1.5.12620: no window, 0 left behind after 43 seconds, the
/// version in GOG's record changed, and 1 in a second and a half from the
/// same patch on the game it had already patched. The decisions are asked of
/// <c>menu.js</c> by <c>cscript</c>; the page is its own script against a
/// page and a machine stood in for.
/// </remarks>
public sealed class AnUpdateInstalledQuietly : IDisposable
{
    private const string First = "patch_hollow_knight_1.5.78.11833a_(85515)_to_1.5.12459_(88294).exe";

    private const string Second = "patch_hollow_knight_1.5.12459_(88294)_to_1.5.12618_(89712).exe";

    private const string Third = "patch_hollow_knight_1.5.12618_(89712)_to_1.5.12620_(89718).exe";

    private const string TheChain =
        "[{name:'Update 1.5.12459 (88294)',runs:'Add-ons/" + First + "',quiet:1},"
        + "{name:'Update 1.5.12618 (89712)',runs:'Add-ons/" + Second + "',quiet:1},"
        + "{name:'Update 1.5.12620 (89718)',runs:'Add-ons/" + Third + "',quiet:1}]";

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwupdate_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly string _disc;

    public AnUpdateInstalledQuietly()
    {
        _disc = Path.Combine(_folder, "disc");
        Directory.CreateDirectory(Path.Combine(_disc, "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(_disc, "Add-ons"));
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));

        File.WriteAllText(Path.Combine(_disc, "setup_hollow_knight.exe"), "an installer");
        File.WriteAllText(Path.Combine(_disc, "Add-ons", First), "a patch");
        File.WriteAllText(Path.Combine(_disc, "Add-ons", Second), "a patch");
        File.WriteAllText(Path.Combine(_disc, "Add-ons", Third), "a patch");
        File.WriteAllText(Path.Combine(_disc, "Add-ons", "Soundtrack Installer.exe"), "an installer");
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

    // ------------------------------------------------------------ which ones

    [Theory]
    [InlineData(TheChain, "true")]
    // One of them is not one the disc says can be: GOG's windows for all.
    [InlineData("[{name:'Update 1',runs:'a.exe',quiet:1},{name:'Update 2',runs:'b.exe'}]", "false")]
    // One broke that way while this menu was open.
    [InlineData("[{name:'Update 1',runs:'a.exe',quiet:1,quietFailed:true}]", "false")]
    [InlineData("[{name:'Update 1',runs:'',quiet:1}]", "false")]
    [InlineData("[]", "false")]
    [InlineData("null", "false")]
    public void Only_a_chain_the_disc_says_is_all_GOGs_is_run_quietly(string chain, string quietly)
    {
        Assert.Equal(quietly, Ask($"String(anUpdateInstallsQuietly({chain}))"));
    }

    // ----------------------------------------------------- where it begins

    [Theory]
    [InlineData("Add-ons/" + Third, "patch_hollow_knight_1.5.12618|1.5.12620")]
    [InlineData("X:\\\\Add-ons\\\\PATCH_alan_wake_1.0_Hotfix_(24778)_to_1.1_music_fixed_(75607).EXE", "patch_alan_wake_1.0_hotfix|1.1_music_fixed")]
    [InlineData(
        "patch_the_witcher_enhanced_edition_directors_cut_1.5_(A)_(10712)_to_1.5_(CS)_GOG_0.2_(77554).exe",
        "patch_the_witcher_enhanced_edition_directors_cut_1.5_(a)|1.5_(cs)_gog_0.2")]
    // Not named GOG's way.
    [InlineData("Add-ons/Update 1.2.exe", "none")]
    [InlineData("Add-ons/patch_1.2_to_1.3.exe", "none")]
    [InlineData("", "none")]
    public void The_versions_a_patch_starts_from_and_ends_at_are_in_its_name(string runs, string versions)
    {
        Assert.Equal(
            versions.Replace("patch_", string.Empty, StringComparison.Ordinal),
            Ask($"(function (v) {{ return v ? v.from + '|' + v.to : 'none'; }}(theVersionsInAPatchsName('{runs}')))"));
    }

    [Theory]
    // The patch that is for the game as it is, and the ones before it left out.
    [InlineData("1.5.12618", "2")]
    [InlineData("1.5.12459", "1")]
    [InlineData("1.5.78.11833a", "0")]
    [InlineData(" 1.5.12459 ", "1")]
    // Already where the last one ends: the chain's length, nothing to run.
    [InlineData("1.5.12620", "3")]
    // A version no patch names, and none at all: not known.
    [InlineData("1.4.3.2", "-1")]
    [InlineData("5.12618", "-1")]
    [InlineData("", "-1")]
    public void An_update_begins_at_the_patch_that_is_for_the_version_installed(string installed, string begins)
    {
        Assert.Equal(begins, Ask($"String(whereAQuietUpdateBegins({TheChain}, '{installed}'))"));
    }

    [Fact]
    public void A_version_with_words_in_it_is_matched_as_the_name_writes_it()
    {
        const string chain =
            "[{runs:'patch_alan_wake_1.0_Hotfix_(24778)_to_1.1_music_fixed_(75607).exe'},"
            + "{runs:'patch_alan_wake_1.1_music_fixed_(75607)_to_1.1_music_lang_fix_(80728).exe'}]";

        Assert.Equal("1", Ask($"String(whereAQuietUpdateBegins({chain}, '1.1 Music Fixed'))"));
        Assert.Equal("0", Ask($"String(whereAQuietUpdateBegins({chain}, '1.0 Hotfix'))"));
        Assert.Equal("2", Ask($"String(whereAQuietUpdateBegins({chain}, '1.1 music lang fix'))"));

        // Two that start from the same version: the later of them.
        Assert.Equal(
            "1",
            Ask("String(whereAQuietUpdateBegins([{runs:'patch_x_1.0_(1)_to_1.1_(2).exe'},{runs:'patch_x_1.0_(1)_to_1.2_(3).exe'}], '1.0'))"));

        // Patches not named GOG's way say nothing of where to begin.
        Assert.Equal("-1", Ask("String(whereAQuietUpdateBegins([{runs:'Update 1.exe'},{runs:'Update 2.exe'}], '1'))"));
        Assert.Equal("-1", Ask("String(whereAQuietUpdateBegins([], '1'))"));
    }

    // ------------------------------------------------------ what a patch left

    [Theory]
    // The version GOG has changed: it took, whatever number it left.
    [InlineData("true", 0, 372000000, "applied")]
    [InlineData("true", -1073740771, 372000000, "applied")]
    // Nothing changed and it never began: measured, 1 with 2.4 MB read.
    [InlineData("false", 1, 2516582, "refused")]
    [InlineData("false", 5, 0, "refused")]
    // Nothing changed and it had begun.
    [InlineData("false", 5, 50000000, "broke")]
    [InlineData("false", 0, 372000000, "broke")]
    public void A_patch_took_when_the_version_GOG_has_changed(string changed, int code, long read, string left)
    {
        Assert.Equal(left, Ask($"whatAQuietPatchLeft({changed}, {code}, {read})"));
    }

    [Theory]
    [InlineData("applied", "true", "true")]
    [InlineData("applied", "false", "true")]
    // Refused where the names did not say where to begin: taken as a patch
    // for another version, and the next is tried.
    [InlineData("refused", "false", "true")]
    // Refused where they did: that is No to Windows' question.
    [InlineData("refused", "true", "false")]
    [InlineData("broke", "true", "false")]
    [InlineData("broke", "false", "false")]
    public void The_next_patch_is_run_after_one_that_took_and_after_a_refusal_only_when_nothing_said_where_to_begin(
        string left, string knew, string goesOn)
    {
        Assert.Equal(goesOn, Ask($"String(aQuietUpdateGoesOn('{left}', {knew}))"));
    }

    // ------------------------------------------------------------ what is said

    [Theory]
    [InlineData(0, 1, 0, 0, "0|Starting the update.")]
    [InlineData(0, 1, 1, 2000000, "0|Windows asks whether the update may make changes. Updating starts when you say Yes.")]
    // No figure: a patch reads the game it changes, not itself.
    [InlineData(0, 1, 2, 300000000, "-1|Updating Hollow Knight.")]
    [InlineData(1, 3, 2, 300000000, "-1|Updating Hollow Knight. Update 2 of 3.")]
    [InlineData(0, 2, 1, 5000000, "-1|Updating Hollow Knight. Update 1 of 2.")]
    public void While_it_runs_the_bar_has_no_figure_and_the_line_says_which_of_how_many(
        int at, int of, int workers, long read, string says)
    {
        Assert.Equal(
            says,
            Ask($"(function (n) {{ return n.bar + '|' + n.says; }}(whatAQuietUpdateSays('Hollow Knight', {at}, {of}, {workers}, {read})))"));
    }

    [Theory]
    [InlineData("1.5.12620", 1, "true", "applied", "true|Hollow Knight is updated to 1.5.12620.")]
    [InlineData("", 2, "true", "applied", "true|Hollow Knight is updated.")]
    [InlineData("1.5.12620", 1, "false", "refused", "true|Hollow Knight is updated, but not all the way. The last update did not start. Its button tries again.")]
    [InlineData("1.5.12620", 1, "false", "broke", "true|Hollow Knight is updated, but not all the way. The last update stopped part way. Its button tries again.")]
    [InlineData("1.5.12620", 0, "false", "broke", "false|Hollow Knight was not updated. The update stopped part way. Its button opens GOG's own updater, which says more.")]
    [InlineData("1.5.12620", 0, "false", "refused", "false|Hollow Knight was not updated. The update is for another version of it, or it was not allowed to start.")]
    public void What_is_said_when_it_is_over(string to, int applied, string toTheEnd, string last, string left)
    {
        Assert.Equal(
            left,
            Ask($"(function (l) {{ return l.updated + '|' + l.says; }}(whatAQuietUpdateLeft('Hollow Knight', '{to}', {applied}, {toTheEnd}, '{last}')))"));
    }

    [Fact]
    public void A_game_already_there_is_told_so_and_the_version_is_the_buttons()
    {
        Assert.Equal("1.5.12620", Ask("whereAnUpdateGoesTo('Update to 1.5.12620')"));
        Assert.Equal("[]", Ask("'[' + whereAnUpdateGoesTo('Update') + ']'"));
        Assert.Equal(
            "Hollow Knight is already at 1.5.12620. There is nothing to update.",
            Ask("aGameAlreadyUpdatedSays('Hollow Knight', '1.5.12620')"));
        Assert.Equal(
            "Hollow Knight is already at the version this update goes to. There is nothing to update.",
            Ask("aGameAlreadyUpdatedSays('Hollow Knight', '')"));
    }

    // ------------------------------------------------- what GOG says of games

    [Fact]
    public void What_GOG_says_of_every_game_is_asked_of_this_machine_without_falling_over()
    {
        Assert.Equal(
            "ok",
            Ask("(function (g) { for (var i = 0; i < g.length; i++) { if (typeof g[i].name !== 'string' || typeof g[i].version !== 'string' || !/^[01]:/.test(g[i].id)) { return 'wrong: ' + g[i].id; } } return 'ok'; }(theGamesGogKnows()))"));
    }

    [Fact]
    public void The_version_installed_is_the_one_of_the_game_the_disc_names_and_a_change_is_seen_by_its_number()
    {
        const string games =
            "[{id:'0:1',name:'Alan Wake',version:'1.1',build:'7'},{id:'0:2',name:'Hollow Knight',version:'1.5.12618',build:'59544680182392866'},{id:'0:3',name:'',version:'9',build:''}]";

        Assert.Equal("1.5.12618", Ask($"theVersionInstalledOf({games}, 'Hollow Knight')"));
        Assert.Equal("[]", Ask($"'[' + theVersionInstalledOf({games}, 'Metro Exodus') + ']'"));
        Assert.Equal("[]", Ask("'[' + theVersionInstalledOf([], 'Hollow Knight') + ']'"));
        Assert.Equal(
            "1.5.12618 59544680182392866",
            Ask($"theVersionsGogHas({games})['0:2']"));

        // The same version with another build is a change too.
        Assert.Equal(
            "true",
            Ask($"String(gogHasRegisteredSomethingSince(theVersionsGogHas({games}), theVersionsGogHas([{{id:'0:2',name:'Hollow Knight',version:'1.5.12618',build:'8'}}])))"));
        Assert.Equal(
            "false",
            Ask($"String(gogHasRegisteredSomethingSince(theVersionsGogHas({games}), theVersionsGogHas({games})))"));
    }

    // ---------------------------------------------------------------- the page

    private static MenuFacts ADisc(bool allGogs = true) =>
        new(
            "Hollow Knight", "DiscWright.Test", 1, 1, "Install", ["Install", "Exit"], OnlyOneAtATime: true,
            Games:
            [
                new MenuGame(
                    "Hollow Knight", "setup_hollow_knight.exe", string.Empty,
                    Given:
                    [
                        new MenuAddOn("Update 1.5.12459 (88294)", "Add-ons/" + First, null, new AQuietInstall(650_795_800, 0)),
                        new MenuAddOn("Update 1.5.12618 (89712)", "Add-ons/" + Second, null, allGogs ? new AQuietInstall(29_569_640, 0) : null),
                        new MenuAddOn("Update 1.5.12620 (89718)", "Add-ons/" + Third, null, new AQuietInstall(4_132_400, 0)),
                        new MenuAddOn("Soundtrack", "Add-ons/Soundtrack Installer.exe"),
                    ]),
                new MenuGame("The Other", "setup_other.exe", string.Empty),
            ]);

    private const string AMachineStoodInFor =
        "function el(id) { return document.getElementById(id); }\n"
        + "var windows = [], jobs = [], installedNow = { 'Hollow Knight': true }, doing = { workers: 0, read: 0 }, over = false, code = 0, version = '1.5.12618', build = '59544680182392866';\n"
        + "whereTheGameIs = function (name) { return installedNow[name] ? { exe: 'C:/G/g.exe', dir: 'C:/G' } : null; };\n"
        + "startIt = function (what) { windows.push(String(what).split(BACKSLASH).pop()); return ''; };\n"
        + "startTheCommand = function (line) { windows.push(String(line)); return null; };\n"
        + "installerIsRunning = function () { return false; };\n"
        + "startAJob = function (command) { jobs.push(command); over = false; doing = { workers: 0, read: 0 }; return { flag: 'none' }; };\n"
        + "jobIsDone = function () { return over; };\n"
        + "jobCode = function () { return code; };\n"
        + "whatAQuietInstallerIsDoing = function () { return doing; };\n"
        + "theGamesGogKnows = function () { return [{ id: '0:1207659037', name: 'Alan Wake', version: '1.1', build: '7' }, { id: '0:1308320804', name: 'Hollow Knight', version: version, build: build }]; };\n"
        + "function tick() { var due = window.timers; window.timers = []; for (var i = 0; i < due.length; i++) { due[i](); } }\n"
        + "function buttonIs() { return el('doIt').innerText + (el('doIt').parentNode.className.indexOf('dead') >= 0 ? ' (dead)' : ''); }\n"
        + "function addOnsAre() { var h = el('addOns').innerHTML, dead = h.split('btn dead').length - 1, all = h.split('class=\"btn').length - 1; return dead + ' of ' + all + ' dead'; }\n"
        + "function barIs() { return el('restoreBar').style.display === 'block' ? el('restoreBarIn').style.width + (el('restoreBarIn').style.filter ? ' dim' : '') : 'no bar'; }\n"
        + "function lineIs() { return el('stillWanted').innerText; }\n"
        + "function now() { return buttonIs() + ' | ' + addOnsAre() + ' | ' + barIs() + ' | ' + lineIs(); }\n"
        + "function look(workers, read) { doing = { workers: workers, read: read }; tick(); return now(); }\n"
        + "function took(to, built) { version = to; build = built; over = true; code = 0; tick(); return now(); }\n"
        + "function left(number, read) { doing = { workers: 0, read: read }; tick(); over = true; code = number; tick(); return now(); }\n"
        + "function tail(text) { return String(text).split(DISCROOT).join('<disc>'); }\n";

    [Fact]
    public void Update_runs_the_patch_for_the_game_as_it_is_saying_nothing_with_the_games_bar()
    {
        string[] went = OnThePage(
            ADisc(),
            "showGame(0); out.push(el('theUpdate').innerText + ' | ' + now()); runTheUpdate();\n"
            + "out.push('windows ' + windows.length + ' jobs ' + jobs.length + ' | ' + tail(jobs[0]));\n"
            + "out.push(now());\n"
            + "out.push(look(1, 2000000));\n"
            + "out.push(look(2, 300000000));\n"

            // Update again, an add-on's button and the game's own, pressed meanwhile.
            + "runTheUpdate(); runTheAddOn(0); doTheThing(); out.push('jobs ' + jobs.length + ' windows ' + windows.length + ' closed=' + closed);\n"

            // Over: the version GOG has is the one the patch ends at.
            + "out.push(took('1.5.12620', '59545516053866453'));\n"
            + "out.push('timers ' + window.timers.length + ' busy ' + restoring.busy + ' failed ' + DISC.games[0].addOns[2].quietFailed);\n"

            // And pressed again on the game it has updated: nothing is run.
            + "runTheUpdate(); out.push('jobs ' + jobs.length + ' | ' + now());\n");

        Assert.Equal(
            [
                "Update to 1.5.12620 | Play | 0 of 2 dead | no bar |",

                // The third patch alone, no window of GOG's, and no folder told.
                "windows 0 jobs 1 | \"<disc>\\Add-ons\\" + Third + "\" /VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART",
                "Play (dead) | 2 of 2 dead | 0% | Starting the update.",
                "Play (dead) | 2 of 2 dead | 0% | Windows asks whether the update may make changes. Updating starts when you say Yes.",
                "Play (dead) | 2 of 2 dead | 100% dim | Updating Hollow Knight.",
                "jobs 1 windows 0 closed=false",
                "Play | 0 of 2 dead | no bar | Hollow Knight is updated to 1.5.12620.",
                "timers 0 busy false failed undefined",
                "jobs 1 | Play | 0 of 2 dead | no bar | Hollow Knight is already at 1.5.12620. There is nothing to update.",
            ],
            went);
    }

    [Fact]
    public void Two_patches_behind_runs_both_one_after_the_other()
    {
        string[] went = OnThePage(
            ADisc(),
            "version = '1.5.12459'; showGame(0); runTheUpdate();\n"
            + "out.push('jobs ' + jobs.length + ' | ' + tail(jobs[0]));\n"
            + "out.push(look(2, 300000000));\n"
            + "out.push(took('1.5.12618', '59544680182392866'));\n"
            + "out.push('jobs ' + jobs.length + ' | ' + tail(jobs[1]));\n"
            + "out.push(look(2, 300000000));\n"
            + "out.push(took('1.5.12620', '59545516053866453'));\n"
            + "out.push('jobs ' + jobs.length + ' timers ' + window.timers.length);\n");

        Assert.Equal(
            [
                "jobs 1 | \"<disc>\\Add-ons\\" + Second + "\" /VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART",
                "Play (dead) | 2 of 2 dead | 100% dim | Updating Hollow Knight. Update 1 of 2.",

                // The first took: the second is started, and the bar begins again.
                "Play (dead) | 2 of 2 dead | 0% | Starting the update.",
                "jobs 2 | \"<disc>\\Add-ons\\" + Third + "\" /VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART",
                "Play (dead) | 2 of 2 dead | 100% dim | Updating Hollow Knight. Update 2 of 2.",
                "Play | 0 of 2 dead | no bar | Hollow Knight is updated to 1.5.12620.",
                "jobs 2 timers 0",
            ],
            went);
    }

    [Fact]
    public void Where_nothing_says_which_patch_is_for_the_game_each_is_tried_and_one_that_refuses_is_passed_over()
    {
        string[] went = OnThePage(
            ADisc(),
            "version = ''; showGame(0); runTheUpdate();\n"
            + "out.push('jobs ' + jobs.length + ' | ' + look(2, 2000000));\n"

            // The first two are for other versions: 1, in a second, nothing changed.
            + "out.push(left(1, 2516582)); out.push(left(1, 2516582));\n"
            + "out.push('jobs ' + jobs.length + ' | ' + look(2, 300000000));\n"
            + "out.push(took('1.5.12620', '59545516053866453'));\n");

        Assert.Equal(
            [
                "jobs 1 | Play (dead) | 2 of 2 dead | 100% dim | Updating Hollow Knight. Update 1 of 3.",
                "Play (dead) | 2 of 2 dead | 0% | Starting the update.",
                "Play (dead) | 2 of 2 dead | 0% | Starting the update.",
                "jobs 3 | Play (dead) | 2 of 2 dead | 100% dim | Updating Hollow Knight. Update 3 of 3.",
                "Play | 0 of 2 dead | no bar | Hollow Knight is updated to 1.5.12620.",
            ],
            went);
    }

    [Fact]
    public void Windows_question_answered_No_is_said_so_and_Update_tries_again_the_same_way()
    {
        string[] went = OnThePage(
            ADisc(),
            "showGame(0); runTheUpdate(); out.push(left(5, 0));\n"
            + "out.push('jobs ' + jobs.length + ' windows ' + windows.length + ' failed ' + DISC.games[0].addOns[2].quietFailed);\n"
            + "runTheUpdate(); out.push('jobs ' + jobs.length + ' windows ' + windows.length + ' | ' + now());\n");

        Assert.Equal(
            [
                "Play | 0 of 2 dead | no bar | Hollow Knight was not updated. The update is for another version of it, or it was not allowed to start.",
                "jobs 1 windows 0 failed undefined",
                "jobs 2 windows 0 | Play (dead) | 2 of 2 dead | 0% | Starting the update.",
            ],
            went);
    }

    [Fact]
    public void One_that_breaks_is_said_so_and_Update_opens_GOGs_own_windows_the_next_time()
    {
        string[] went = OnThePage(
            ADisc(),
            "showGame(0); runTheUpdate(); out.push(left(5, 50000000));\n"
            + "out.push('jobs ' + jobs.length + ' failed ' + DISC.games[0].addOns[0].quietFailed + ' ' + DISC.games[0].addOns[2].quietFailed);\n"
            + "runTheUpdate(); out.push('jobs ' + jobs.length + ' windows ' + windows.length + ' | ' + tail(windows[0]).substring(0, 14) + ' | ' + now());\n");

        Assert.Equal(
            [
                "Play | 0 of 2 dead | no bar | Hollow Knight was not updated. The update stopped part way. Its button opens GOG's own updater, which says more.",
                "jobs 1 failed true true",
                "jobs 1 windows 1 | cmd /s /c \"\"<d | Play | 0 of 2 dead | no bar | Hollow Knight was not updated. The update stopped part way. Its button opens GOG's own updater, which says more.",
            ],
            went);
    }

    [Fact]
    public void A_chain_with_a_patch_the_disc_does_not_say_is_GOGs_opens_their_own_windows_as_it_always_did()
    {
        string[] went = OnThePage(
            ADisc(allGogs: false),
            "showGame(0); runTheUpdate();\n"
            + "out.push('jobs ' + jobs.length + ' windows ' + windows.length + ' | ' + barIs());\n");

        Assert.Equal(["jobs 0 windows 1 | no bar"], went);
    }

    [Fact]
    public void Before_its_game_is_installed_Update_starts_nothing()
    {
        string[] went = OnThePage(
            ADisc(),
            "installedNow = {}; showGame(0); runTheUpdate();\n"
            + "out.push('jobs ' + jobs.length + ' windows ' + windows.length + ' | ' + now());\n");

        Assert.Equal(["jobs 0 windows 0 | Install | 2 of 2 dead | no bar |"], went);
    }

    private string[] OnThePage(MenuFacts disc, string test)
    {
        string went = ThePageOnADiscOfASet.RunIn(
            _folder,
            ThePageOnADiscOfASet.PageScriptFor(disc),
            new Uri(Path.Combine(_disc, "AUTORUN", "menu.hta")).AbsoluteUri,
            "var DISCROOT = " + ThePageOnADiscOfASet.AsJScript(_disc) + ";\n"
                + AMachineStoodInFor + test + "WScript.Echo(out.join('\\n'));\n");

        return went.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    private string Ask(string expression)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n  <script language=\"JScript\" src=\"menu.js\" />\n  <script language=\"JScript\">\n    WScript.Echo("
                + expression + ");\n  </script>\n</job>\n",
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
