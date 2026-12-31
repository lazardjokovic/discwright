using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// A set whose discs are not all fed through one drive: every disc copied
/// onto one USB stick, each in a folder of its own beside the others, or the
/// next one in another drive.
/// </summary>
/// <remarks>
/// Found with a real stick on 30 December 2026. The menu looked for disc 2
/// only where it had been opened from, and nobody can put a disc into a
/// stick. The discs are real folders written by the builder, as in the rest
/// of this class.
/// </remarks>
public sealed partial class TheMenuOnASetSeveralGamesShare
{
    // Every place but the ones a test names: the drives of the machine this
    // runs on are none of its business.
    private const string NoDrives = "theDrivesToLookAt = function () { return []; }; otherPlacesToLook = reallyElsewhere;\n";

    /// <summary>All of those discs copied into one folder, one after another, as onto a stick.</summary>
    private string OnOneStick(params string[] discs)
    {
        string stick = Path.Combine(_root, "stick");

        foreach (string disc in discs)
        {
            foreach (string file in Directory.EnumerateFiles(disc, "*", SearchOption.AllDirectories))
            {
                string to = Path.Combine(stick, Path.GetRelativePath(disc, file));
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(file, to, overwrite: true);
            }
        }

        return stick;
    }

    // ============================================================ what decides

    [Fact]
    public void The_discs_that_are_here_are_those_with_every_file_and_a_disc_alone_says_nothing()
    {
        Assert.Equal(
            [
                // Everything here; one file of disc 3 short; one missing; a disc alone.
                "1,2,3", "1,2", "1,3", "",

                // Nothing listed.
                "",

                // A real disc is asked one question for each of the others.
                "2",
            ],
            Words(
                ThreeGamesRows,
                "function size(but, is) { return function (p) { for (var i = 0; i < rows.length; i++) { if (rows[i].path === p) { return p.indexOf(but) >= 0 ? is : rows[i].bytes; } } return -1; }; }",
                "theDiscsThatAreHere(rows, 3, size('nothing', 0)).join()",
                "theDiscsThatAreHere(rows, 1, size('patch.exe', 619)).join()",
                "theDiscsThatAreHere(rows, 1, size('setup_b.exe', -1)).join()",
                "theDiscsThatAreHere(rows, 2, function () { return -1; }).join()",
                "theDiscsThatAreHere(null, 1, size('nothing', 0)).join()",
                "(function () { var asked = 0; theDiscsThatAreHere(rows, 1, function () { asked++; return -1; }); return asked; })()"));
    }

    [Fact]
    public void A_set_is_one_big_disc_only_with_every_disc_here_and_nothing_cut()
    {
        Assert.Equal(
            ["true", "false", "false", "false", "false", "false"],
            Words(
                ThreeGamesRows,
                "function all(p) { for (var i = 0; i < rows.length; i++) { if (rows[i].path === p) { return rows[i].bytes; } } return -1; }",
                "aSetIsOneBigDisc(rows, [], [1, 2, 3], 3, all)",
                "aSetIsOneBigDisc(rows, joins, [1, 2, 3], 3, all)",
                "aSetIsOneBigDisc(rows, [], [1, 2], 3, all)",
                "aSetIsOneBigDisc(rows, [], [], 3, all)",
                "aSetIsOneBigDisc([], [], [], 3, all)",

                // The last disc copied was stopped half way.
                "aSetIsOneBigDisc(rows, [], [1, 2, 3], 3, function (p) { return p.indexOf('patch') > 0 ? 7 : all(p); })"));
    }

    [Fact]
    public void Of_a_long_list_only_the_large_files_have_their_size_read()
    {
        Assert.Equal(
            [
                // A short list: every size is read.
                "3,-1,5 exists=3 sizes=2",

                // A long one: a small file is as long as the list says, if it
                // is there at all, and a large one is read.
                "7,-1,5 exists=3 sizes=1",
            ],
            Words(
                "var asked = 0, read = 0; var files = { FileExists: function (p) { asked++; return p.indexOf('gone') < 0; }, GetFile: function (p) { read++; return { Size: p.indexOf('large') >= 0 ? 5 : 3 }; } };",
                "function list(n) { var r = [{ path: 'small', bytes: 7 }, { path: 'gone', bytes: 7 }, { path: 'large', bytes: 2097152 }]; while (r.length < n) { r.push({ path: 'f' + r.length, bytes: 1 }); } return r; }",
                "function ask(n) { asked = 0; read = 0; var s = sizeOfManyUnder(files, 'E:' + BACKSLASH, list(n)); return [s('small'), s('gone'), s('large')].join() + ' exists=' + asked + ' sizes=' + read; }",
                "ask(1000)", "ask(1001)"));
    }

    [Fact]
    public void The_drives_looked_at_are_sticks_hard_drives_and_optical_ones_and_never_a_network_or_home()
    {
        Assert.Equal(
            [@"C:\ D:\ F:\", @"C:\ D:\ E:\ F:\", ""],
            Words(
                "var drives = [{ letter: 'A', kind: 1 }, { letter: 'b', kind: 1 }, { letter: 'C', kind: 2 }, { letter: 'D', kind: 4 }, { letter: 'e', kind: 1 }, { letter: 'F', kind: 1 }, { letter: 'N', kind: 3 }, { letter: 'R', kind: 5 }, { letter: 'U', kind: 0 }];",
                "theDrivesToLookAt(drives, 'E:' + BACKSLASH).join(' ')",
                "theDrivesToLookAt(drives, '').join(' ')",
                "theDrivesToLookAt([], 'E:').join(' ')"));
    }

    [Fact]
    public void Which_disc_to_read_is_a_wanted_one_and_home_comes_before_anywhere_else()
    {
        Assert.Equal(
            [
                "2 at home", "2 at home", "2 in F", "3 in G",

                // None of them anywhere: what is at home, or nothing.
                "1 at home", "0 at home",

                // Files under a menu whose own disc has gone are gone too.
                "2 in F",
            ],
            Words(
                "var away = [{ number: 3, root: 'G' }, { number: 2, root: 'F' }];",
                "function say(d) { return d.number + (d.root ? ' in ' + d.root : ' at home'); }",
                "say(whichDiscToRead([2, 3], 2, [], away))",
                "say(whichDiscToRead([2, 3], 1, [1, 2], away))",
                "say(whichDiscToRead([2, 3], 1, [], away))",
                "say(whichDiscToRead([3], 1, [], away))",
                "say(whichDiscToRead([4], 1, [1, 2], away))",
                "say(whichDiscToRead([4], 0, [], []))",
                "say(whichDiscToRead([2], 0, [1, 2], away))"));
    }

    [Fact]
    public void What_is_said_when_no_disc_will_be_asked_for()
    {
        Assert.Equal(
            [
                "Every disc of it is here. Install does the rest.",
                "Part of it is copied already, and every disc of it is here. Install does the rest.",
                "Disc 1 is copied, 2 MB. Disc 2 is here too, and is next.",
            ],
            Words(
                "everyDiscIsHereSays({ ok: 0 })",
                "everyDiscIsHereSays({ ok: 2 })",
                "theNextDiscIsHereSays(1, 2 * 1048576, 2)"));
    }

    // ============================================== every disc on one stick

    [Fact]
    public async Task Every_disc_on_one_stick_with_nothing_cut_is_one_big_disc()
    {
        string[] discs = await TheThreeGames();
        string stick = OnOneStick(discs);

        // Number 4 is the stick. Lanternhold is spread over discs 2 and 3,
        // and installs straight off it with nothing copied anywhere.
        string[] said = Page([.. discs, stick], 4,
            NoDrives
            + "out.push('a set: ' + !!SET);\n"
            + "for (var n = 0; n < 3; n++) { showGame(n); out.push(state()); doTheThing(); pump(function () { return started.length > n; }); drainSome(); goBack(); }\n"
            + "out.push('started: ' + started.join(' + '));\n"
            + "out.push('copied: [' + under(HDD) + '] ejected=' + ejected + ' alerts=' + alerts.length);\n");

        Same(
            [
                "a set: false",
                "Install | (no line) | back live",
                "Install | (no line) | back live",
                "Install | (no line) | back live",
                "started: <D4>/01 - Harbour Tales/setup_harbour_tales.exe in <D4>/01 - Harbour Tales"
                    + " + <D4>/02 - Lanternhold/setup_lanternhold.exe in <D4>/02 - Lanternhold"
                    + " + <D4>/03 - Quiet Orchard/setup_quiet_orchard.exe in <D4>/03 - Quiet Orchard",
                "copied: [] ejected=0 alerts=0",
            ],
            said);
    }

    [Fact]
    public async Task The_title_names_a_disc_of_a_set_and_not_a_whole_set_on_one_stick()
    {
        string[] discs = await TheThreeGames();
        string stick = OnOneStick(discs);

        foreach ((int from, string title) in new[] { (2, "THREE GAMES (disc 2 of 3)"), (4, "THREE GAMES") })
        {
            Same(
                [title],
                Page([.. discs, stick], from, "out.push(discTitle(DISC.game, DISC.discNumber, SET ? DISC.discsInSet : 1));\n"));
        }

        // Those are the page's own words, said once it knows.
        string page = File.ReadAllText(Path.Combine(stick, "AUTORUN", "menu.hta"));
        int loaded = page.IndexOf("    SET = loadTheSet();", StringComparison.Ordinal);
        int titled = page.IndexOf("document.title = discTitle(DISC.game, DISC.discNumber, SET ? DISC.discsInSet : 1);", StringComparison.Ordinal);
        Assert.True(loaded > 0 && titled > loaded, "The title is given before it is known whether this is a set.");
    }

    [Fact]
    public async Task A_stick_short_of_one_file_is_still_a_set_and_asks_for_the_disc_that_has_it()
    {
        string[] discs = await TheThreeGames();
        string stick = OnOneStick(discs);
        string short1 = Directory.EnumerateFiles(Path.Combine(stick, "01 - Harbour Tales"), "*.bin").Order().First();
        File.SetAttributes(short1, FileAttributes.Normal);
        File.WriteAllBytes(short1, [1, 2, 3]);

        // Its own list is disc 3's, the last copied. Disc 2 is here whole.
        string[] said = Page([.. discs, stick], 4,
            NoDrives
            + "out.push('a set: ' + !!SET + ' here=' + SET.alsoHere.join());\n"
            + "showGame(1); out.push(lineIs());\n"
            + "showGame(0); doTheThing(); pump(function () { return looks > 1; }); out.push(state() + ' started=' + started.length);\n");

        Same(
            [
                "a set: true here=2,3",
                "Every disc of it is here. Install does the rest.",
                "Install (dead) | Put disc 1 in. This carries on by itself once it is there. | back live started=0",
            ],
            said);
    }

    [Fact]
    public async Task A_file_cut_between_discs_is_put_back_together_off_one_stick_and_no_disc_is_asked_for()
    {
        string[] discs = await ASetWithAnAddOnCutToFit();
        string whole = Path.Combine(_root, "src", "Second", "setup_second_vast.exe");
        string stick = OnOneStick(discs);

        string[] said = Page([.. discs, stick], 4,
            NoDrives
            + "var asked = 0; var draw = sayTheSet; sayTheSet = function (s) { draw(s); if (restoring.wanting) { asked++; } };\n"
            + "out.push('a set: ' + !!SET + ' here=' + SET.alsoHere.join());\n"

            // Games whole on a disc of it install straight off the stick.
            + "showGame(0); out.push(state()); doTheThing(); pump(function () { return started.length > 0; }); drainSome(); out.push('started: ' + started.join(' + ')); started = []; goBack();\n"
            + "installedNow['Second'] = true; showGame(1);\n"
            + "runTheAddOn(0); whereGo(); pump(function () { return started.length > 0; });\n"
            + "out.push('started: ' + started.join(' + ') + ' | alerts=' + alerts.length + ' asked=' + asked + ' ejected=' + ejected);\n");

        Same(
            [
                "a set: true here=1,2,3",
                "Install | (no line) | back live",
                "started: <D4>/01 - First/setup_first.exe in <D4>/01 - First",
                "started: <HDD>/Second installer/02 - Second/Add-ons/setup_second_vast.exe | alerts=0 asked=0 ejected=0",
            ],
            said);

        Assert.Equal(
            File.ReadAllBytes(whole),
            File.ReadAllBytes(Path.Combine(_hdd, "Second installer", "02 - Second", "Add-ons", "setup_second_vast.exe")));
    }

    [Fact]
    public async Task A_stick_pulled_out_is_not_taken_for_a_disc_that_is_here()
    {
        string[] discs = await ASetWithAnAddOnCutToFit();
        string stick = OnOneStick(discs);

        string[] said = Page([.. discs, stick], 4,
            "installedNow['Second'] = true; showGame(1); runTheAddOn(0); putIn(0); whereGo();\n"
            + "pump(function () { return looks > 2; });\n"
            + "out.push(state() + ' started=' + started.length + ' there=[' + under(HDD) + ']');\n");

        // And with a real disc in its place, that disc is all there is.
        Same(
            ["1 2 0"],
            Page([.. discs, stick], 4,
                "putIn(2); out.push([turnToTheDisc(1, [3]), turnToTheDisc(2, [1]), turnToTheDisc(0, [2])].join(' '));\n"));

        Assert.Contains("Put disc", said[0], StringComparison.Ordinal);
        Assert.EndsWith("started=0 there=[Second installer]", said[0], StringComparison.Ordinal);
    }

    // ======================================= a folder each, and other drives

    [Fact]
    public async Task Discs_in_folders_side_by_side_are_read_one_after_another()
    {
        string[] discs = await TheThreeGames();

        // Opened from disc 1, for a game that is on discs 2 and 3.
        string[] said = Page(discs, 1,
            NoDrives
            + "var asked = 0, words = []; var draw = sayTheSet; sayTheSet = function (s) { draw(s); if (restoring.wanting) { asked++; } if (restoring.copied) { words.push(restoring.copied); } };\n"
            + "showGame(1); doTheThing(); whereGo(); pump(function () { return started.length > 0; });\n"
            + "out.push('started: ' + started.join(' + ') + ' asked=' + asked + ' ejected=' + ejected + ' discIn=' + SET.discIn);\n"
            + "out.push(words[0].split(',')[0] + ' ... ' + words[0].split('. ')[1]);\n");

        Same(
            [
                "started: <HDD>/Lanternhold installer/setup_lanternhold.exe in <HDD>/Lanternhold installer asked=0 ejected=0 discIn=3",
                "Disc 2 is copied ... Disc 3 is here too, and is next.",
            ],
            [said[0].Replace("02 - Lanternhold/", string.Empty, StringComparison.Ordinal).Replace("/02 - Lanternhold", string.Empty, StringComparison.Ordinal), said[1]]);
    }

    // The other drive answered after the menu had asked where the disc was and
    // before it asked whether everybody had answered, and the tray came open
    // with the disc in the other drive. Seen once on GitHub's machine, 31
    // December 2026. Here every answer comes just after it was first asked for.
    [Fact]
    public async Task An_answer_that_comes_while_the_menu_is_deciding_does_not_open_the_tray()
    {
        string[] discs = await TheThreeGames();

        string[] said = Page(discs, 1,
            "otherPlacesToLook = function () { return [ROOTS.D3]; };\n"
            + "var reallyDone = jobIsDone, asks = 0; jobIsDone = function (job) { return SET.look && job === SET.look.job ? reallyDone(job) && ++asks % 2 === 0 : reallyDone(job); };\n"
            + "showGame(2); doTheThing(); pump(function () { return started.length > 0; }); drainSome();\n"
            + "out.push('started: ' + started.join(' + ') + ' ejected=' + ejected + ' asked more than once: ' + (asks > 1));\n");

        Same(["started: <D3>/03 - Quiet Orchard/setup_quiet_orchard.exe in <D3>/03 - Quiet Orchard ejected=0 asked more than once: true"], said);
    }

    [Fact]
    public async Task A_game_whole_on_a_disc_in_another_drive_starts_from_there_and_the_tray_stays_shut()
    {
        string[] discs = await TheThreeGames();

        string[] said = Page(discs, 1,
            "otherPlacesToLook = function () { return [HDD + BACKSLASH + 'an empty drive', ROOTS.D3]; };\n"
            + "showGame(2); doTheThing(); pump(function () { return started.length > 0; }); drainSome();\n"
            + "out.push('started: ' + started.join(' + ') + ' ejected=' + ejected + ' discIn=' + SET.discIn + ' ' + document.title);\n"

            // And back to one on the disc the menu came from.
            + "started = []; goBack(); showGame(0); doTheThing(); pump(function () { return started.length > 0; });\n"
            + "out.push('started: ' + started.join(' + ') + ' ejected=' + ejected + ' discIn=' + SET.discIn);\n");

        Same(
            [
                "started: <D3>/03 - Quiet Orchard/setup_quiet_orchard.exe in <D3>/03 - Quiet Orchard ejected=0 discIn=3 THREE GAMES (disc 3 of 3)",
                "started: <D1>/01 - Harbour Tales/setup_harbour_tales.exe in <D1>/01 - Harbour Tales ejected=0 discIn=1",
            ],
            said);
    }

    [Fact]
    public async Task A_disc_that_turns_up_in_another_drive_while_it_is_waited_for_is_found()
    {
        string[] discs = await TheThreeGames();

        string[] said = Page(discs, 2,
            "var places = []; otherPlacesToLook = function () { return places; };\n"
            + "showGame(1); doTheThing(); whereGo(); pump(function () { return restoring.wanting === 3; });\n"
            + "out.push(state() + ' ejected=' + ejected);\n"
            + "places = [ROOTS.D3]; pump(function () { return started.length > 0; });\n"
            + "out.push('started=' + started.length + ' alerts=' + alerts.length);\n");

        Same(
            [
                "Install (dead) | Put disc 3 in. This carries on by itself once it is there. | back live ejected=1",
                "started=1 alerts=0",
            ],
            said);
    }

    [Fact]
    public async Task A_disc_that_was_there_and_is_gone_again_is_asked_for()
    {
        string[] discs = await TheThreeGames();

        string[] said = Page(discs, 2,
            "var places = [ROOTS.D3]; otherPlacesToLook = function () { return places; };\n"
            + "showGame(1); doTheThing(); whereGo(); pump(function () { return !!restoring.copied; });\n"
            + "out.push('next: ' + (restoring.copied.indexOf('Disc 3 is here too') > 0));\n"
            + "places = []; pump(function () { return restoring.wanting > 0; });\n"
            + "out.push(state() + ' alerts=' + alerts.length + ' started=' + started.length);\n");

        Same(
            [
                "next: true",
                "Install (dead) | Put disc 3 in. This carries on by itself once it is there. | back live alerts=0 started=0",
            ],
            said);
    }

    [Fact]
    public async Task A_disc_of_another_set_in_another_drive_is_never_read()
    {
        string[] discs = await TwoSetsOfTheSameGames();

        // Number 6 is disc 3 of the other set.
        string[] said = Page(discs, 1,
            "otherPlacesToLook = function () { return [ROOTS.D6]; };\n"
            + "showGame(2); doTheThing(); pump(function () { return looks > 2 || started.length > 0; });\n"
            + "out.push(state() + ' started=' + started.length + ' found=' + SET.elsewhere.length);\n");

        Same(
            ["Install (dead) | Put disc 3 in. This carries on by itself once it is there. | back live started=0 found=0"],
            said);
    }

    [Fact]
    public async Task An_old_disc_with_no_set_id_left_in_another_drive_is_not_taken_for_this_sets()
    {
        // Met on the test machine: disc 2 of an older set of another game was
        // in E, and its files "would not copy" because it had none of them.
        string[] discs = await TheThreeGames();
        string old = Path.Combine(_root, "an old disc 3");
        Directory.CreateDirectory(old);
        string set = File.ReadAllText(Path.Combine(discs[2], SetManifest.FileName));
        File.WriteAllLines(
            Path.Combine(old, SetManifest.FileName),
            set.Split('\n').Where(line => !line.Contains("Set id", StringComparison.Ordinal)));

        string[] said = Page([.. discs, old], 1,
            "otherPlacesToLook = function () { return [ROOTS.D4]; };\n"
            + "out.push('by its number: ' + whichDiscOfThisSet(readUtf8(onTheDisc(ROOTS.D4, 'Disc set.txt')), SET.id));\n"
            + "showGame(2); doTheThing(); pump(function () { return looks > 2 || started.length > 0; });\n"
            + "out.push(state() + ' started=' + started.length + ' found=' + SET.elsewhere.length + ' alerts=' + alerts.length);\n");

        Same(
            [
                "by its number: 3",
                "Install (dead) | Put disc 3 in. This carries on by itself once it is there. | back live started=0 found=0 alerts=0",
            ],
            said);
    }

    [Fact]
    public async Task A_drive_that_never_answers_holds_nothing_up_and_the_tray_waits_only_so_long()
    {
        string[] discs = await TheThreeGames();

        // The look at the other places never comes back.
        string[] said = Page(discs, 1,
            "otherPlacesToLook = function () { return [ROOTS.D2]; };\n"
            + "lookInThosePlaces = function (places) { return { job: { flag: HDD + BACKSLASH + 'never' }, places: places, copies: [], since: (new Date()).getTime() }; };\n"
            + "showGame(0); doTheThing(); pump(function () { return started.length > 0; }); drainSome(); out.push('on this disc: started=' + started.length);\n"
            + "started = []; goBack(); showGame(2); doTheThing(); pump(function () { return looks > 1; });\n"
            + "out.push('at once: ejected=' + ejected);\n"
            + "pump(function () { return ejected > 0; }); out.push('ejected=' + ejected);\n"
            + "putIn(3); pump(function () { return started.length > 0; }); out.push('its disc in: started=' + started.length);\n");

        Same(["on this disc: started=1", "at once: ejected=0", "ejected=1", "its disc in: started=1"], said);
    }

    [Fact]
    public async Task A_manual_on_a_disc_in_another_drive_opens_from_there_and_otherwise_is_said()
    {
        string[] discs = await TheThreeGames();

        string[] said = Page(discs, 3,
            "var places = []; otherPlacesToLook = function () { return places; };\n"
            + "openAManual = function (what) { opened.push(tag(what)); return null; };\n"
            + "showGame(1); openTheManual(); drain(); out.push('nowhere: ' + alerts.join(' / ') + ' opened=' + opened.length);\n"
            + "alerts.length = 0; places = [ROOTS.D1]; openTheManual(); openTheManual(); drain();\n"
            + "out.push('there: ' + opened.join(' + ') + ' alerts=' + alerts.length);\n"

            // Gone from the very disc that lists it: said once, and not gone round for ever.
            + "opened = []; thereIsNo = function () { return true; }; openTheManual(); drain();\n"
            + "out.push('missing: opened=' + opened.length + ' alerts=' + alerts.length);\n");

        Same(
            [
                "nowhere: The manual of Lanternhold is on disc 1. Put disc 1 in and press this again. opened=0",
                "there: <D1>/02 - Lanternhold/Manual/lanternhold_manual.zip alerts=0",
                "missing: opened=0 alerts=1",
            ],
            said);
    }

    [Fact]
    public async Task Extras_over_two_discs_are_not_called_spread_when_both_are_on_one_stick()
    {
        string[] discs = await AGameWhoseExtrasLandOnTwoDiscs();
        string stick = OnOneStick(discs);

        // From disc 1, whose folder has one of the two; and from the stick,
        // kept a set by hand, because with nothing cut it would be one disc.
        string[] said = Page([.. discs, stick], 1,
            NoDrives
            + "showGame(0); openTheExtras(); drain(); out.push(lineIs().split('.')[0]);\n");

        Same(["The extras of First are spread over discs 1 and 2"], said);

        said = Page([.. discs, stick], 3,
            NoDrives
            + "aSetIsOneBigDisc = function () { return false; }; SET = loadTheSet(); showGame(0); openTheExtras(); drain(); out.push(lineIs() + ' ' + opened.length);\n");

        Same(["(no line) 1"], said);
    }

    [Fact]
    public async Task The_places_beside_are_the_folders_with_a_set_in_them_and_not_the_menus_own()
    {
        string[] discs = await TheThreeGames();
        Directory.CreateDirectory(Path.Combine(_out, "just a folder"));

        string[] said = Page(discs, 2,
            NoDrives
            + "out.push(tag(otherPlacesToLook(theDisc()).join(' ')));\n"
            + "out.push('top of a drive: ' + otherPlacesToLook('C:' + BACKSLASH).length + ' nowhere: ' + otherPlacesToLook('').length);\n");

        Same(["<D1> <D3>", "top of a drive: 0 nowhere: 0"], said);
    }
}
