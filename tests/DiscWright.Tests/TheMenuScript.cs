using System.Diagnostics;
using System.Globalization;
using System.Text;

using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// The disc menu's own logic, run the way it will actually run: as JScript,
/// under a Windows script host, against written inputs.
/// </summary>
/// <remarks>
/// <para>
/// The menu has never had a test in either version. It is a second program, in
/// another language, on a machine that may be Windows XP, and it is invisible
/// to UI Automation, so neither xUnit nor the window suite can drive it. Taking
/// its logic out of the HTA and into a file of its own is what makes this
/// possible: <c>cscript.exe</c> runs the same file the disc carries.
/// </para>
/// <para>
/// A <c>.wsf</c> job includes it with a real <c>src</c>, so the file under test
/// is included rather than pasted or evaluated, and a syntax error in it is
/// reported with a line and a column instead of vanishing.
/// </para>
/// <para>
/// This reads <c>menu.js</c> out of the source tree rather than out of the
/// built assembly, which is deliberate: it needs no assembly of ours loaded, so
/// it runs on the development machine as well as the VM, where Smart App
/// Control refuses our own unsigned binaries.
/// </para>
/// </remarks>
public sealed class TheMenuScript : IDisposable
{
    private readonly string _folder = Path.Combine(
        Path.GetTempPath(), "dwjs_" + Guid.NewGuid().ToString("N")[..8]);

    private readonly Xunit.Abstractions.ITestOutputHelper _says;

    public TheMenuScript(Xunit.Abstractions.ITestOutputHelper says)
    {
        _says = says;

        Directory.CreateDirectory(_folder);
        File.Copy(MenuScriptInTheSourceTree(), Path.Combine(_folder, "menu.js"));
    }

    public void Dispose()
    {
        try
        {
            // The stand-in discs hold read-only files, as a CD does, and a
            // recursive delete refuses those.
            foreach (FileInfo file in new DirectoryInfo(_folder).EnumerateFiles("*", SearchOption.AllDirectories))
            {
                file.Attributes = FileAttributes.Normal;
            }

            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    [Fact]
    public void Calls_a_disc_on_its_own_by_the_game_s_name()
    {
        Assert.Equal("Hollow Knight", Ask("discTitle('Hollow Knight', 1, 1)"));
    }

    [Fact]
    public void Says_which_disc_of_a_set_this_one_is()
    {
        // Somebody holding three discs needs to know what is in their hand
        // without putting it in a drive.
        Assert.Equal("Hollow Knight (disc 2 of 3)", Ask("discTitle('Hollow Knight', 2, 3)"));
    }

    [Fact]
    public void Starts_at_a_guessed_rate_and_says_so_in_the_name()
    {
        // 8x CD. Only used until the first file big enough to time has finished.
        Assert.Equal("1228800", Ask("startingRate()"));
    }

    [Fact]
    public void Ignores_files_too_quick_to_time_when_working_out_the_rate()
    {
        // A thousand tiny files copied in no measurable time would divide by
        // nearly nothing and claim gigabytes a second, and the bar would jump
        // to 99 and sit there.
        string rate = Ask("rateFrom([{bytes: 5000, seconds: 0.2}, {bytes: 400, seconds: 0}], 1228800)");

        Assert.Equal("1228800", rate);
    }

    [Fact]
    public void Measures_the_rate_from_files_that_really_took_time()
    {
        // 20 MB in 10 seconds is 2 MB a second, and nothing to do with the seed.
        Assert.Equal("2097152", Ask("rateFrom([{bytes: 20971520, seconds: 10}], 1228800)"));
    }

    [Theory]
    [InlineData("percentDone(0, 0, 1228800, 1000)", "0")]
    [InlineData("percentDone(500, 0, 1228800, 1000)", "50")]
    [InlineData("percentDone(0, 0, 1228800, 0)", "0")]
    public void Counts_what_has_finished_exactly(string call, string expected)
    {
        Assert.Equal(expected, Ask(call));
    }

    [Fact]
    public void Guesses_the_file_in_flight_from_how_long_it_has_been_going()
    {
        // Nothing on a disc can see inside a copy that is happening, so the
        // file in flight is elapsed time multiplied by the measured rate.
        // 400 finished, plus 2 seconds at 100 a second, of 1000 in all.
        Assert.Equal("60", Ask("percentDone(400, 2, 100, 1000)"));
    }

    [Fact]
    public void Never_says_a_hundred_before_it_really_is()
    {
        // The last thing to happen is the check. A bar that says 100 while the
        // machine is still working reads as a program that has stopped.
        Assert.Equal("99", Ask("percentDone(999, 0, 100, 1000)"));
        Assert.Equal("99", Ask("percentDone(1000, 0, 100, 1000)"));
    }

    [Fact]
    public void Does_not_run_past_the_end_when_the_guess_overshoots()
    {
        // An optimistic rate on a slow drive would otherwise report 340 per cent.
        Assert.Equal("99", Ask("percentDone(0, 1000, 1228800, 1000)"));
    }

    [Fact]
    public void Opens_on_the_game_when_there_is_only_one()
    {
        // A chooser offering one choice is a door with one door behind it.
        Assert.Equal("game", Ask("whichScreenToOpenOn([{name: 'Hollow Knight'}])"));
        Assert.Equal("game", Ask("whichScreenToOpenOn([])"));
        Assert.Equal("game", Ask("whichScreenToOpenOn(null)"));
    }

    [Fact]
    public void Opens_on_the_chooser_when_there_is_something_to_choose()
    {
        Assert.Equal("chooser", Ask("whichScreenToOpenOn([{name: 'One'}, {name: 'Two'}])"));
    }

    [Fact]
    public void Hands_back_the_game_that_was_asked_for()
    {
        Assert.Equal("Two", Ask("gameAt([{name: 'One'}, {name: 'Two'}], 1).name"));
    }

    [Theory]
    [InlineData("gameAt([{name: 'One'}], 5)")]
    [InlineData("gameAt([{name: 'One'}], -1)")]
    [InlineData("gameAt([], 0)")]
    [InlineData("gameAt(null, 0)")]
    public void Hands_back_nothing_rather_than_falling_over(string call)
    {
        // An index past the end in JScript is not an error, it is undefined,
        // and the next line asks undefined for its name and the whole menu
        // stops with nothing on screen to say why.
        Assert.Equal("null", Ask(call));
    }

    [Fact]
    public void Says_install_for_a_game_that_has_an_installer()
    {
        Assert.Equal("Install", Ask("whatToDoWith({name: 'x', runs: 'setup_x.exe'})"));
    }

    [Fact]
    public void Says_install_for_a_game_that_is_a_folder_of_files_too()
    {
        // A game run off a disc cannot save: the disc is read only, and the
        // first time it tries to write a save it either fails or silently
        // writes nowhere. So the menu puts it on the machine, and that is
        // installing it: it said "Copy and play" until 17 December 2026.
        Assert.Equal("Install", Ask("whatToDoWith({name: 'x', runs: '', plays: 'Game.exe'})"));
    }

    [Fact]
    public void Does_not_promise_to_play_a_game_it_is_not_going_to_start()
    {
        // NOTHING WAS PICKED TO START IT. That happens when the folder holds
        // more than one thing that could be the game and the question was
        // cancelled, and when it holds nothing runnable at all. Either way the
        // menu copies the folder and opens it, and the window that builds the
        // disc says so in as many words.
        //
        // The button said "Copy and play" anyway, so the disc promised a game
        // it was never going to run, and the two halves of the program
        // disagreed about the same disc. Watched on a real disc, 2026-11-05,
        // case 7 part 3: copied, nothing started, button had said play.
        //
        // It is installed like any other now, and what it says once it is on
        // the machine is Open, by what is on the machine.
        Assert.Equal("Install", Ask("whatToDoWith({name: 'x', runs: '', plays: ''})"));
        Assert.Equal("Install", Ask("whatToDoWith({name: 'x', runs: ''})"));
        Assert.Equal("Install", Ask("whatToDoWith({name: 'x'})"));
        Assert.Equal("Open", Ask("whatToDoWith({name: 'x', runs: '', plays: ''}, 'opens')"));
        Assert.Equal("Open", Ask("whatToDoWith({name: 'x'}, 'opens')"));
    }

    [Theory]
    [InlineData("null", "Install")]
    [InlineData("{ exe: 'C:/Games/x/x.exe', dir: 'C:/Games/x' }", "Play")]
    // On the machine with nothing to start it: a folder of files nobody
    // picked a program out of.
    [InlineData("{ exe: '', dir: 'C:/Games/x' }", "Open")]
    public void The_button_says_what_can_be_done_with_what_is_on_the_machine(string where, string says)
    {
        Assert.Equal(
            says,
            Ask("(function () { whereTheGameIs = function () { return " + where + "; }; return whatTheBigButtonSays({ name: 'x', runs: '', plays: 'x.exe' }); }())"));
    }

    [Fact]
    public void Will_not_let_an_add_on_run_before_its_game()
    {
        // THE GAP THIS CLOSES. On the menu as it was, an add-on was just
        // another button: press the soundtrack installer before the game and it
        // runs, and a patch run before its base is worse, because it
        // half-applies to nothing and leaves no sign that it did.
        // Asked in words, because JScript's Echo prints a boolean as 0 or -1
        // and a test that asserts "0" says nothing to whoever reads it next.
        Assert.Equal("no", Ask("canRunAddOnYet(false) ? 'yes' : 'no'"));
        Assert.Equal("yes", Ask("canRunAddOnYet(true) ? 'yes' : 'no'"));

        // Anything that is not the game being there counts as not there.
        Assert.Equal("no", Ask("canRunAddOnYet(undefined) ? 'yes' : 'no'"));
        Assert.Equal("no", Ask("canRunAddOnYet(null) ? 'yes' : 'no'"));
    }

    [Theory]
    [InlineData(1, "This adds to the game, so install the game+first.")]
    [InlineData(2, "These add to the game, so install the game+first.")]
    [InlineData(7, "These add to the game, so install the game+first.")]
    public void Says_why_an_add_on_cannot_be_pressed_yet(int buttons, string expected)
    {
        // "Install the game first, then this." under seven DLC asked which
        // "this", and never said why the buttons were grey.
        Assert.Equal(expected, Ask("whatAnAddOnSays(false, " + buttons + ").replace(/\\u00a0/g, '+')"));
    }

    [Fact]
    public void Says_nothing_under_an_add_on_that_works()
    {
        // A button that works needs no explanation, and a line of text under
        // every button is a menu nobody reads.
        Assert.Equal("", Ask("whatAnAddOnSays(true, 1)"));
        Assert.Equal("", Ask("whatAnAddOnSays(true, 7)"));
    }

    [Fact]
    public void Offers_patches_first_and_keeps_the_order_somebody_chose_for_the_rest()
    {
        // A patch applies to the version before it, so running 1.3 before 1.2
        // is how somebody ends up with a game that will not start. Everything
        // else keeps the order it was added in, which is the order somebody
        // chose.
        string names = Ask(
            "(function () { var o = addOnsInOrder(["
            + "{name: 'The soundtrack'},"
            + "{name: 'Update 1.3'},"
            + "{name: 'Update 1.2'},"
            + "{name: 'Hidden Dreams'}]);"
            + "var s = []; for (var i = 0; i < o.length; i++) { s.push(o[i].name); } return s.join(' | '); })()");

        Assert.Equal("Update 1.2 | Update 1.3 | The soundtrack | Hidden Dreams", names);
    }

    [Fact]
    public void Runs_the_tenth_update_after_the_ninth()
    {
        // As text "Update 1.10" comes before "Update 1.2". A disc rehearsed
        // on 16 December 2026 with twelve updates ran the tenth second and
        // called its button "Update to 1.9".
        string names = Ask(
            "(function () { var o = theUpdateChain(["
            + "{name: 'Update 1.10'}, {name: 'Update 1.2'}, {name: 'Update 1.12'}, {name: 'Update 1.9'},"
            + "{name: 'Update 1.1'}, {name: 'Update 1.11'}]);"
            + "var s = []; for (var i = 0; i < o.length; i++) { s.push(o[i].name.substring(7)); } return s.join(' '); })()");

        Assert.Equal("1.1 1.2 1.9 1.10 1.11 1.12", names);
        Assert.Equal(
            "Update to 1.12",
            Ask("whatTheUpdateButtonSays([{name: 'Update 1.10'}, {name: 'Update 1.12'}, {name: 'Update 1.9'}])"));
    }

    [Fact]
    public void Runs_updates_in_the_order_of_the_builds_GOG_numbered()
    {
        // Hollow Knight's own four patches, as the window names them. As
        // text the first of them came last. The build number says which was
        // made first, whatever the version beside it looks like.
        string names = Ask(
            "(function () { var o = theUpdateChain(["
            + "{name: 'Update 1.5.12459 (88294)'}, {name: 'Update 1.5.12618 (89712)'},"
            + "{name: 'Update 1.5.12620 (89718)'}, {name: 'Update 1.5.78.11833a (85515)'}]);"
            + "var s = []; for (var i = 0; i < o.length; i++) { s.push(o[i].name.substring(7)); } return s.join(' | '); })()");

        Assert.Equal("1.5.78.11833a (85515) | 1.5.12459 (88294) | 1.5.12618 (89712) | 1.5.12620 (89718)", names);

        // The build decides even where the version would say otherwise.
        Assert.Equal("-1", Ask("String(whichUpdateRunsFirst('Update 2.0 (100)', 'Update 1.0 (200)'))"));

        // With a build on one name only, the versions decide.
        Assert.Equal("-1", Ask("String(whichUpdateRunsFirst('Update 1.9 (900)', 'Update 1.10'))"));
        Assert.Equal("1", Ask("String(whichUpdateRunsFirst('Update 1.10', 'Update 1.9 (900)'))"));
    }

    [Fact]
    public void Compares_versions_a_part_at_a_time_and_numbers_as_numbers()
    {
        Assert.Equal("-1", Ask("String(whichVersionIsEarlier('1.9', '1.10'))"));
        Assert.Equal("1", Ask("String(whichVersionIsEarlier('1.10', '1.9'))"));
        Assert.Equal("0", Ask("String(whichVersionIsEarlier('1.5.2', '1.5.2'))"));
        Assert.Equal("-1", Ask("String(whichVersionIsEarlier('1.5', '1.5.1'))"));
        Assert.Equal("1", Ask("String(whichVersionIsEarlier('1.5.1', '1.5'))"));

        // A letter after the number is later than the bare number.
        Assert.Equal("-1", Ask("String(whichVersionIsEarlier('1.5.78.11833', '1.5.78.11833a'))"));

        // Words where numbers were expected fall back to how they are written.
        Assert.Equal("-1", Ask("String(whichVersionIsEarlier('alpha', 'beta'))"));

        Assert.Equal("88294", Ask("String(theBuildOfAnUpdate('Update 1.5.12459 (88294)'))"));
        Assert.Equal("null", Ask("String(theBuildOfAnUpdate('Update 1.5 (A)'))"));
        Assert.Equal("null", Ask("String(theBuildOfAnUpdate(null))"));
        Assert.Equal("1.5.12459", Ask("theVersionOfAnUpdate('Update 1.5.12459 (88294)')"));
        Assert.Equal("1.5 (A)", Ask("theVersionOfAnUpdate('Update 1.5 (A)')"));
    }

    [Fact]
    public void Folds_the_patches_into_one_chain_and_leaves_the_rest_their_own_buttons()
    {
        // A disc with four patches showed four buttons, and the person
        // holding it had to know to press them oldest first. The chain is
        // the patches in running order; everything else keeps the order
        // somebody chose, and a button each.
        string chain = Ask(
            "(function () { var c = theUpdateChain(["
            + "{name: 'The soundtrack'},"
            + "{name: 'Update 1.3 (600)'},"
            + "{name: 'Update 1.2 (500)'}]);"
            + "var s = []; for (var i = 0; i < c.length; i++) { s.push(c[i].name); } return s.join(' | '); })()");

        Assert.Equal("Update 1.2 (500) | Update 1.3 (600)", chain);

        string others = Ask(
            "(function () { var o = theOtherAddOns(["
            + "{name: 'The soundtrack'},"
            + "{name: 'Update 1.2'},"
            + "{name: 'Hidden Dreams'}]);"
            + "var s = []; for (var i = 0; i < o.length; i++) { s.push(o[i].name); } return s.join(' | '); })()");

        Assert.Equal("The soundtrack | Hidden Dreams", others);
    }

    [Fact]
    public void The_update_button_names_the_version_the_chain_ends_at()
    {
        // Without the build number, which is bookkeeping nobody updates
        // "to", and nothing at all when there is no chain and no button.
        Assert.Equal(
            "Update to 1.3",
            Ask("whatTheUpdateButtonSays([{name: 'Update 1.2 (500)'}, {name: 'Update 1.3 (600)'}])"));
        Assert.Equal("Update to 1.1", Ask("whatTheUpdateButtonSays([{name: 'Update 1.1'}])"));
        Assert.Equal("null", Ask("String(whatTheUpdateButtonSays([{name: 'The soundtrack'}]))"));
        Assert.Equal("null", Ask("String(whatTheUpdateButtonSays([]))"));
    }

    [Fact]
    public void Hovering_the_update_button_says_the_whole_chain_in_order()
    {
        Assert.Equal(
            "Update 1.2, then Update 1.3",
            Ask("whatTheUpdateChainIs([{name: 'Update 1.3'}, {name: 'Update 1.2'}])"));
    }

    [Fact]
    public void The_update_command_runs_the_chain_in_order_through_cmd()
    {
        // cmd does the sequencing, so the menu fires one line and has no
        // further part: each installer is waited for by cmd, and && stops
        // the chain at the first patch whose own installer refuses.
        string line = Ask(
            "theUpdateCommand(["
            + "{name: 'Update 1.3', runs: 'GAME 1/ADD-ONS/p13.exe'},"
            + "{name: 'Update 1.2', runs: 'GAME 1/ADD-ONS/p12.exe'}], true, 'D:')");

        Assert.Equal(
            @"cmd /s /c """"D:\GAME 1\ADD-ONS\p12.exe"" && ""D:\GAME 1\ADD-ONS\p13.exe""""",
            line);
    }

    [Fact]
    public void The_update_command_obeys_the_same_gate_as_every_add_on()
    {
        // A patch run before its game half-applies to nothing and leaves
        // no sign that it did, so the chain is as dead as the buttons.
        Assert.Equal(
            "null",
            Ask("String(theUpdateCommand([{name: 'Update 1.1', runs: 'x/p.exe'}], false, 'D:'))"));
    }

    [Fact]
    public void Is_reported_with_a_line_and_a_column_when_it_will_not_parse()
    {
        // The reason for a .wsf with a real src rather than pasting the file
        // into the harness: a mistake in menu.js has to be findable.
        File.AppendAllText(Path.Combine(_folder, "menu.js"), "\nfunction broken( { }\n");

        (string output, int exitCode) = Run("discTitle('x', 1, 1)");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("error", output, StringComparison.OrdinalIgnoreCase);
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Runs one JScript expression against menu.js and returns what it printed.</summary>
    // --------------------------------------------- is the game installed

    [Theory]
    [InlineData("The Witcher Enhanced Edition Director's Cut", "The Witcher - Enhanced Edition")]
    [InlineData("Hollow Knight", "Hollow Knight")]
    [InlineData("STAR WARS(R): Empire At War(TM)", "Star Wars Empire at War")]
    [InlineData("Duke Nukem 3D: Atomic Edition", "Duke Nukem 3D")]
    [InlineData("Duke Nukem 3D: 20th Anniversary World Tour", "Duke Nukem 3D")]
    public void Knows_two_spellings_of_the_same_game(string registry, string ours)
    {
        // GOG's registry name drops and changes punctuation, so compared as
        // written these are different games and the Play button never lights
        // up for anybody who has the game. An ordinal is not a sequel.
        Assert.Equal("yes", Ask($"isTheSameGame({Quoted(registry)}, {Quoted(ours)}) ? 'yes' : 'no'"));
    }

    /// <summary>
    /// A real CD-R, 5 December 2026: GOG's installer names Arena "Elder Scrolls
    /// - Arena, The" and registers it as "The Elder Scrolls: Arena", so with
    /// Arena installed the disc's Arena still said Install.
    /// </summary>
    [Theory]
    [InlineData("The Elder Scrolls: Arena", "Elder Scrolls - Arena, The")]
    [InlineData("Elder Scrolls - Arena, The", "The Elder Scrolls: Arena")]
    [InlineData("The Elder Scrolls: Arena", "Elder Scrolls - Arena, The ")]
    [InlineData("The Witcher", "Witcher, The")]
    [InlineData("The Witcher Game of the Year Edition", "Witcher, The")]
    public void Takes_a_The_at_the_end_for_one_in_front(string registry, string ours)
    {
        Assert.Equal("yes", Ask($"isTheSameGame({Quoted(registry)}, {Quoted(ours)}) ? 'yes' : 'no'"));
    }

    /// <summary>
    /// Only a "The" after a comma at the very end moves: one in the middle
    /// stays where it is, and the rules about sequels still hold.
    /// </summary>
    [Theory]
    [InlineData("The Elder Scrolls II: Daggerfall", "Elder Scrolls - Arena, The")]
    [InlineData("The Elder Scrolls: Arena", "Elder Scrolls II - Daggerfall, The")]
    [InlineData("Return to Monkey Island", "Monkey Island, The")]
    [InlineData("The Witcher 3 Wild Hunt", "Witcher, The")]
    public void A_The_at_the_end_makes_no_other_game_the_same(string registry, string ours)
    {
        Assert.Equal("no", Ask($"isTheSameGame({Quoted(registry)}, {Quoted(ours)}) ? 'yes' : 'no'"));
    }

    [Theory]
    [InlineData("Hollow Knight", "Hollow Knight Voidheart Edition")]
    [InlineData("The Witcher Enhanced Edition", "The Witcher Enhanced Edition Director's Cut")]
    public void Takes_a_shorter_registry_name_inside_a_longer_one_of_ours(string registry, string ours)
    {
        // GOG sometimes registers fewer words than the folder had.
        Assert.Equal("yes", Ask($"isTheSameGame({Quoted(registry)}, {Quoted(ours)}) ? 'yes' : 'no'"));
    }

    /// <summary>
    /// xniwo, discwright#98, 30 November 2026: a disc's Duke Nukem said Play,
    /// because "dukenukem" sits inside an installed "dukenukem2". A sequel is
    /// never its original, either way round. "Gothic" and "Gothic 3" were
    /// taken for the same game on purpose until then.
    /// </summary>
    [Theory]
    [InlineData("Duke Nukem 2", "Duke Nukem")]
    [InlineData("Duke Nukem", "Duke Nukem 2")]
    [InlineData("Duke Nukem 3D: Atomic Edition", "Duke Nukem")]
    [InlineData("Duke Nukem", "Duke Nukem 3D")]
    [InlineData("Gothic 3", "Gothic")]
    [InlineData("Gothic", "Gothic 3")]
    [InlineData("The Witcher", "The Witcher 3 Wild Hunt")]
    [InlineData("Baldur's Gate II: Enhanced Edition", "Baldur's Gate")]
    [InlineData("Heroes of Might and Magic 3", "Heroes of Might and Magic 4")]
    public void Never_takes_a_sequel_for_the_game_before_it(string registry, string ours)
    {
        Assert.Equal("no", Ask($"isTheSameGame({Quoted(registry)}, {Quoted(ours)}) ? 'yes' : 'no'"));
    }

    /// <summary>
    /// A sequel named rather than numbered, found checking the Duke Nukem fix
    /// on 2 December 2026: a disc's Duke Nukem said Play with Manhattan
    /// Project installed, and would have started it. Either way round.
    /// </summary>
    [Theory]
    [InlineData("Duke Nukem: Manhattan Project", "Duke Nukem")]
    [InlineData("Duke Nukem Forever", "Duke Nukem")]
    [InlineData("Duke Nukem", "Duke Nukem Forever")]
    [InlineData("Fallout: New Vegas", "Fallout")]
    [InlineData("Fallout", "Fallout New Vegas Ultimate Edition")]
    [InlineData("Fallout Tactics: Brotherhood of Steel", "Fallout")]
    [InlineData("Baldur's Gate: Siege of Dragonspear", "Baldur's Gate")]
    [InlineData("Commandos: Beyond the Call of Duty", "Commandos")]
    // An edition's word first, and then a name of its own.
    [InlineData("Tomb Raider: Anniversary", "Tomb Raider")]
    [InlineData("Worms Ultimate Mayhem", "Worms")]
    // A remake, sold beside the original with an installer of its own.
    [InlineData("Baldur's Gate: Enhanced Edition", "Baldur's Gate")]
    [InlineData("Mafia: Definitive Edition", "Mafia")]
    [InlineData("Mafia Trilogy", "Mafia: Definitive Edition")]
    [InlineData("Shadow Warrior Classic Redux", "Shadow Warrior")]
    [InlineData("System Shock", "System Shock: Enhanced Edition")]
    [InlineData("Darksiders", "Darksiders Warmastered Edition")]
    [InlineData("Darksiders Warmastered Edition", "Darksiders")]
    [InlineData("DOOM 3: BFG Edition", "DOOM 3")]
    [InlineData("DOOM 3", "DOOM 3 - BFG Edition")]
    // Words in front, not behind.
    [InlineData("Return to Monkey Island", "Monkey Island")]
    [InlineData("Heroes of Might and Magic", "Might and Magic")]
    [InlineData("Castle Wolfenstein", "Return to Castle Wolfenstein")]
    public void Never_takes_a_game_with_a_subtitle_for_the_one_without(string registry, string ours)
    {
        Assert.Equal("no", Ask($"isTheSameGame({Quoted(registry)}, {Quoted(ours)}) ? 'yes' : 'no'"));
    }

    /// <summary>
    /// What may follow a name and still be the same game: words that only say
    /// which edition it is.
    /// </summary>
    [Theory]
    [InlineData("The Witcher: Enhanced Edition", "The Witcher Enhanced Edition Director's Cut")]
    [InlineData("Disco Elysium - The Final Cut", "Disco Elysium")]
    [InlineData("Fallout: New Vegas Ultimate Edition", "Fallout New Vegas")]
    [InlineData("Batman: Arkham City Game of the Year Edition", "Batman Arkham City")]
    [InlineData("Heroes of Might and Magic 3: Complete", "Heroes of Might and Magic 3")]
    [InlineData("Titan Quest Anniversary Edition", "Titan Quest")]
    [InlineData("The Elder Scrolls: Arena", "Elder Scrolls Arena")]
    // An edition by its name on GOG, and the only one sold there.
    [InlineData("The Elder Scrolls V: Skyrim", "The Elder Scrolls V - Skyrim Special Edition")]
    [InlineData("Assassin's Creed", "Assassin's Creed - Director's Cut")]
    [InlineData("The Elder Scrolls III: Morrowind", "The Elder Scrolls III - Morrowind GOTY Edition")]
    // A remake by a shorter or a longer form of its own name is still itself.
    [InlineData("Darksiders Warmastered", "Darksiders Warmastered Edition")]
    [InlineData("DOOM 3 BFG", "DOOM 3 - BFG Edition")]
    public void Takes_an_edition_for_the_game_it_is(string registry, string ours)
    {
        Assert.Equal("yes", Ask($"isTheSameGame({Quoted(registry)}, {Quoted(ours)}) ? 'yes' : 'no'"));
    }

    [Theory]
    // These two really are inside ours, which is the whole point: "war" sits
    // in "starwars" and "ana" in "analogue". Without the guard on length they
    // would both be taken for the same game.
    [InlineData("War", "Star Wars Empire at War")]
    [InlineData("Ana", "Analogue A Hate Story")]
    [InlineData("AI", "Alan Wake")]
    [InlineData("Doom", "Hollow Knight")]
    [InlineData("", "Hollow Knight")]
    [InlineData("Hollow Knight", "")]
    public void Does_not_take_two_different_games_for_each_other(string registry, string ours)
    {
        // The short one matters: a two letter registry name sits inside half
        // the games ever made, and a Play button that runs the wrong game is
        // worse than one that does nothing.
        Assert.Equal("no", Ask($"isTheSameGame({Quoted(registry)}, {Quoted(ours)}) ? 'yes' : 'no'"));
    }

    [Fact]
    public void Asks_about_the_name_the_game_was_registered_under()
    {
        // Not the name on the disc: a folder can be renamed, and a project can
        // be given a name somebody typed.
        Assert.Equal(
            "The Witcher",
            Ask("(function () { var g = { name: 'My Favourite Game', match: 'The Witcher' };"
                + " return g.match || g.name; }())"));
    }

    [Fact]
    public void Falls_back_to_the_name_on_the_disc_when_there_is_no_other()
    {
        // Every disc built before the match name was carried has only a name.
        Assert.Equal(
            "Hollow Knight",
            Ask("(function () { var g = { name: 'Hollow Knight' }; return g.match || g.name; }())"));
    }

    [Fact]
    public void Says_Play_rather_than_Install_when_the_game_is_already_there()
    {
        // Offering to install it again over the top is how a save game dies.
        Assert.Equal("Play", Ask("whatToDoWith({ name: 'A Game', runs: 'setup.exe' }, true)"));
        Assert.Equal("Install", Ask("whatToDoWith({ name: 'A Game', runs: 'setup.exe' }, false)"));
    }

    [Fact]
    public void Says_install_for_a_game_with_no_installer_that_is_not_on_the_machine()
    {
        Assert.Equal(
            "Install",
            Ask("whatToDoWith({ name: 'A Game', runs: '', plays: 'A Game.exe' }, false)"));
    }

    [Fact]
    public void Says_Play_before_it_looks_at_whether_anything_would_play()
    {
        // Already on the machine and the button says Play, whatever this disc
        // knows about starting it, because the copy on the machine is not this
        // disc's business. The order of these two questions is the point.
        Assert.Equal("Play", Ask("whatToDoWith({ name: 'A Game', runs: '', plays: '' }, true)"));
    }

    [Fact]
    public void Answers_about_a_game_that_is_not_installed_without_falling_over()
    {
        // The whole lookup, on whatever machine this runs on, against a name no
        // game has. It must come back with an answer rather than an error: the
        // menu runs on somebody else's machine, where anything may be missing.
        Assert.Equal("no", Ask("isInstalled({ name: 'A Game Nobody Has Ever Published' }) ? 'yes' : 'no'"));
    }

    [Fact]
    public void Answers_about_nothing_at_all()
    {
        Assert.Equal("no", Ask("isInstalled(null) ? 'yes' : 'no'"));
    }

    [Fact]
    public void Finds_whatever_is_really_installed_on_this_machine()
    {
        // The whole lookup, through the registry, on whatever machine this runs
        // on. It asserts nothing about which games are there, because that is
        // not the same on two machines and is nothing on the test VM. What it
        // proves is that the walk runs and comes back.
        string names = Ask(
            "(function () {"
            + " var out = [], bases = ['SOFTWARE' + BACKSLASH + 'WOW6432Node' + BACKSLASH + 'GOG.com' + BACKSLASH + 'Games',"
            + "                        'SOFTWARE' + BACKSLASH + 'GOG.com' + BACKSLASH + 'Games'];"
            + " var reg = wmiFor('default').Get('StdRegProv');"
            + " for (var b = 0; b < bases.length; b++) {"
            + "   var ids = keysUnder(reg, 0x80000002, bases[b]);"
            + "   for (var k = 0; k < ids.length; k++) {"
            + "     var nm = oneStringFrom(reg, 0x80000002, bases[b] + BACKSLASH + ids[k], 'gameName');"
            + "     if (nm) { out.push(nm + ' -> ' + (isInstalled({ name: nm }) ? 'found' : 'NOT FOUND')); }"
            + "   } }"
            + " return out.length ? out.join('; ') : 'nothing is installed here';"
            + "}())");

        _says.WriteLine("  " + names);

        // Every game the registry names must be found by the lookup that reads
        // the same registry. One that is not means the matching is wrong about
        // a real name on a real machine.
        Assert.DoesNotContain("NOT FOUND", names, StringComparison.Ordinal);
    }

    [Fact]
    public void Never_calls_GetObject_because_the_engine_it_runs_in_has_none()
    {
        // THE BUG THIS EXISTS FOR. menu.hta asks for document mode 9, because
        // mode 9 is the only one with rgba that still applies the disc's icon.
        // GetObject is a JScript 5 host global and the mode 9 engine does not
        // expose it, so every call throws ReferenceError and every caller here
        // swallows it and returns a quiet no. For months that meant no game was
        // ever seen as installed: the big button always said Install and every
        // add-on stayed dead. Found on a real disc on 2026-11-04.
        //
        // cscript HAS GetObject, which is exactly why the rest of this file
        // could not catch it. So this one reads the text.
        string script = File.ReadAllText(MenuScriptInTheSourceTree());

        Assert.DoesNotContain("GetObject(", script, StringComparison.Ordinal);
    }

    [Fact]
    public void Reaches_WMI_in_a_host_that_has_no_GetObject()
    {
        // The same proof, run rather than read: GetObject is taken away before
        // menu.js loads, which is the engine the disc really gets, and the way
        // in must still work.
        string says = Ask(
            "(function () {"
            + " try {"
            + "   var reg = wmiFor('default').Get('StdRegProv');"
            + "   var ids = keysUnder(reg, 0x80000002, 'SOFTWARE');"
            + "   return ids.length > 0 ? 'reached' : 'no keys under SOFTWARE';"
            + " } catch (e) { return 'FAILED ' + e.message; }"
            + "}())",
            withoutGetObject: true);

        Assert.Equal("reached", says);
    }

    [Fact]
    public void Finds_what_is_installed_even_in_the_engine_the_disc_really_gets()
    {
        // The twin of the test above, run in a host with no GetObject, which
        // is what document mode 9 gives the menu on a real disc.
        //
        // THIS IS THE ONE THAT WOULD HAVE CAUGHT IT. The test above passes
        // under cscript, where GetObject exists, and that is why the bug lived
        // for months: every game the registry names came back NOT FOUND on a
        // real disc and green here.
        //
        // On a machine with no GOG game, this says so and proves nothing, the
        // same as its twin. It earns its keep on a machine that has one.
        string names = Ask(
            "(function () {"
            + " var out = [], bases = ['SOFTWARE' + BACKSLASH + 'WOW6432Node' + BACKSLASH + 'GOG.com' + BACKSLASH + 'Games',"
            + "                        'SOFTWARE' + BACKSLASH + 'GOG.com' + BACKSLASH + 'Games'];"
            + " var reg = wmiFor('default').Get('StdRegProv');"
            + " for (var b = 0; b < bases.length; b++) {"
            + "   var ids = keysUnder(reg, 0x80000002, bases[b]);"
            + "   for (var k = 0; k < ids.length; k++) {"
            + "     var nm = oneStringFrom(reg, 0x80000002, bases[b] + BACKSLASH + ids[k], 'gameName');"
            + "     if (nm) { out.push(nm + ' -> ' + (isInstalled({ name: nm }) ? 'found' : 'NOT FOUND')); }"
            + "   } }"
            + " return out.length ? out.join('; ') : 'nothing is installed here';"
            + "}())",
            withoutGetObject: true);

        _says.WriteLine("  without GetObject: " + names);

        Assert.DoesNotContain("NOT FOUND", names, StringComparison.Ordinal);
    }
    /// <summary>
    /// A string the script can take, with the quotes it needs.
    /// </summary>
    private static string Quoted(string text) =>
        "'" + text.Replace(((char)92).ToString(), ((char)92).ToString() + (char)92, StringComparison.Ordinal)
            .Replace("'", ((char)92) + "'", StringComparison.Ordinal) + "'";

    // --------------------------------------------- what a button actually runs

    [Fact]
    public void Finds_the_disc_above_the_menu()
    {
        // AutoRun can start a disc file with no drive letter, so the menu has
        // to work out where it is from its own address. It lives in AUTORUN,
        // so the disc is one folder further up.
        //
        // And it ends in a backslash. "D:" is whichever folder is current on
        // D, which is D:\AUTORUN when somebody double-clicks menu.hta in
        // Explorer, and a set's copy then said its files would not copy.
        Assert.Equal(@"D:\", Ask("theDiscIsAbove('file:///D:/AUTORUN/menu.hta')"));
        Assert.Equal(@"E:\", Ask("theDiscIsAbove('file:///E:/AUTORUN/menu.hta')"));
    }

    [Fact]
    public void A_set_on_its_own_disc_copies_from_the_top_of_the_disc_whatever_folder_is_current()
    {
        // The path the copy really takes: the menu's own address, through
        // theDiscIsAbove, into the robocopy line. Every earlier test handed
        // setCopyCommand "D:\" by hand, so nothing ever saw the "D:" the
        // menu actually worked out.
        Assert.Equal(
            "robocopy \"D:\\\\\" \"C:\\Games\\Big\" \"setup.exe\" /R:1 /W:1 /NJH /NJS",
            Ask(@"setCopyCommand(theDiscIsAbove('file:///D:/AUTORUN/menu.hta'), 'C:\\Games\\Big', 'setup.exe')"));

        // And a game at the top of the disc is the top of the disc, which
        // Copy and play copies from and the check reads.
        Assert.Equal(@"D:\", Ask("theGamesFolder(theDiscIsAbove('file:///D:/AUTORUN/menu.hta'), '')"));
        Assert.Equal(@"D:\setup.exe", Ask("onTheDisc(theDiscIsAbove('file:///D:/AUTORUN/menu.hta'), 'setup.exe')"));
    }

    [Fact]
    public void Finds_the_disc_when_it_is_a_share_on_another_machine()
    {
        // The leading slashes of a file URL are not part of the path, except
        // here, where two of them are.
        Assert.Equal(
            @"\\server\share",
            Ask("theDiscIsAbove('file://///server/share/AUTORUN/menu.hta')"));
    }

    [Fact]
    public void Reads_a_path_with_spaces_and_odd_characters_in_it()
    {
        Assert.Equal(
            @"D:\GAME 1",
            Ask("theDiscIsAbove('file:///D:/GAME%201/AUTORUN/menu.hta')"));
    }

    [Theory]
    [InlineData("'GAME 1/setup.exe'", @"D:\GAME 1\setup.exe")]
    [InlineData("'GAME 1'", @"D:\GAME 1")]
    [InlineData("''", "")]
    public void Turns_a_path_the_builder_wrote_into_one_Windows_can_use(string relative, string expected)
    {
        // The builder writes them with forward slashes, because they go into a
        // script rather than into a Windows API.
        Assert.Equal(expected, Ask("onTheDisc('D:', " + relative + ")"));
    }

    [Fact]
    public void Plays_what_is_installed_rather_than_installing_over_it()
    {
        string where = @"{ exe: 'C:\\Games\\HK\\hk.exe', dir: 'C:\\Games\\HK' }";

        Assert.Equal("play", Ask("whatPressingItDoes({ name: 'HK', runs: 'HK/setup.exe' }, " + where + ", 'D:').act"));
        Assert.Equal(
            @"C:\Games\HK\hk.exe",
            Ask("whatPressingItDoes({ name: 'HK', runs: 'HK/setup.exe' }, " + where + ", 'D:').run"));
    }

    // GOG's registry entry for a DOS game, as GOG's installers write it: the
    // program is DOSBox, its arguments name the game's own settings relative
    // to the DOSBOX folder, and that folder is where it has to start.
    private const string DukeNukem2 =
        "{ name: 'Duke Nukem 2', path: 'C:\\\\GOG Games\\\\Duke Nukem 2',"
        + " exe: 'C:\\\\GOG Games\\\\Duke Nukem 2\\\\DOSBOX\\\\dosbox.exe', exeFile: 'dosbox.exe',"
        + " launchParam: '-conf \"..\\\\dosboxDuke2.conf\" -conf \"..\\\\dosboxDuke2_single.conf\" -noconsole -c \"exit\" ',"
        + " workingDir: 'C:\\\\GOG Games\\\\Duke Nukem 2\\\\DOSBOX' }";

    private static string InstalledCopy(string entries, string match) =>
        "(function () { var w = theInstalledCopyOf([" + entries + "], '" + match + "',"
        + " function () { return true; },"
        + " function (p) { return p.substring(0, p.lastIndexOf('\\\\')); },"
        + " function (f, n) { return f + '\\\\' + n; });"
        + " return w === null ? 'nothing' : w.exe + '|' + w.from + '|' + w.args + '|' + w.dir; }())";

    /// <summary>
    /// xniwo, discwright#98, 30 November 2026: Play on an installed Duke Nukem
    /// 2 opened DOSBox at Z:\ and nothing else, because the menu ran the
    /// registered program bare, from the game's folder.
    /// </summary>
    [Fact]
    public void Plays_a_dos_game_with_gogs_own_arguments_from_its_own_folder()
    {
        Assert.Equal(
            @"C:\GOG Games\Duke Nukem 2\DOSBOX\dosbox.exe|C:\GOG Games\Duke Nukem 2\DOSBOX|"
                + @"-conf ""..\dosboxDuke2.conf"" -conf ""..\dosboxDuke2_single.conf"" -noconsole -c ""exit""|"
                + @"C:\GOG Games\Duke Nukem 2",
            Ask(InstalledCopy(DukeNukem2, "Duke Nukem 2")));

        // And Play hands both on.
        string doing = Ask("(function () { var d = whatPressingItDoes({ name: 'Duke Nukem 2', runs: 'D2/setup.exe' },"
            + " { exe: 'C:\\\\G\\\\DOSBOX\\\\dosbox.exe', dir: 'C:\\\\G', from: 'C:\\\\G\\\\DOSBOX', args: '-conf \"..\\\\a.conf\"' }, 'D:');"
            + " return d.act + '|' + d.run + '|' + d.from + '|' + d.args; }())");

        Assert.Equal(@"play|C:\G\DOSBOX\dosbox.exe|C:\G\DOSBOX|-conf ""..\a.conf""", doing);
    }

    [Fact]
    public void The_big_button_hands_the_arguments_on()
    {
        // The page cannot be pressed by a test, so the line that joins Play to
        // startIt is read instead: without the third argument, everything
        // above is worked out and then dropped.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Contains("wrong = startIt(doing.run, doing.from, doing.args);", page, StringComparison.Ordinal);
    }

    [Fact]
    public void Plays_a_game_with_no_arguments_from_its_folder_as_before()
    {
        // GOG writes launchParam and workingDir for every game, often empty.
        // An entry from before either existed still plays from its folder.
        Assert.Equal(
            @"C:\Games\HK\hk.exe|C:\Games\HK||C:\Games\HK",
            Ask(InstalledCopy("{ name: 'Hollow Knight', path: 'C:\\\\Games\\\\HK', exe: 'C:\\\\Games\\\\HK\\\\hk.exe', launchParam: '' }", "Hollow Knight")));
    }

    [Fact]
    public void Prefers_the_same_name_to_one_inside_another()
    {
        // Duke Nukem 3D Atomic Edition registered first, Duke Nukem second:
        // the disc's "Duke Nukem 3D" is the first and its "Duke Nukem 2" is
        // neither.
        string both = "{ name: 'Duke Nukem 3D: Atomic Edition', path: 'C:\\\\D3D', exe: 'C:\\\\D3D\\\\duke3d.exe' },"
            + " { name: 'Duke Nukem 3D', path: 'C:\\\\Exact', exe: 'C:\\\\Exact\\\\duke3d.exe' }";

        Assert.StartsWith(@"C:\Exact\duke3d.exe|", Ask(InstalledCopy(both, "Duke Nukem 3D")), StringComparison.Ordinal);
        Assert.Equal("nothing", Ask(InstalledCopy(both, "Duke Nukem 2")));
        Assert.Equal("nothing", Ask(InstalledCopy(DukeNukem2, "Duke Nukem")));
    }

    [Fact]
    public void A_remaster_is_not_played_by_starting_the_old_game()
    {
        const string old = "{ name: 'Darksiders', path: 'C:\\\\Old', exe: 'C:\\\\Old\\\\darksiders.exe' }";
        const string remaster = "{ name: 'Darksiders Warmastered Edition', path: 'C:\\\\New', exe: 'C:\\\\New\\\\darksiders.exe' }";

        Assert.Equal("nothing", Ask(InstalledCopy(old, "Darksiders Warmastered Edition")));
        Assert.Equal("nothing", Ask(InstalledCopy(remaster, "Darksiders")));
        Assert.StartsWith(@"C:\New\darksiders.exe|", Ask(InstalledCopy(old + ", " + remaster, "Darksiders Warmastered Edition")), StringComparison.Ordinal);
    }

    [Fact]
    public void Believes_an_entry_only_when_its_program_is_there()
    {
        string said = Ask("(function () { var w = theInstalledCopyOf([" + DukeNukem2 + "], 'Duke Nukem 2',"
            + " function () { return false; }, function () { return ''; }, function (f, n) { return f + n; });"
            + " return w === null ? 'nothing' : w.exe; }())");

        Assert.Equal("nothing", said);
    }

    [Fact]
    public void Really_hands_the_arguments_and_the_folder_to_what_it_starts()
    {
        // The DOSBox case for real: a script started with GOG-shaped
        // arguments, quotes and a relative path in them, writes down the
        // folder it woke up in and every argument it was given.
        string marker = Path.Combine(_folder, "was-given.txt");
        string game = Path.Combine(_folder, "A DOS Game", "DOSBOX");
        Directory.CreateDirectory(game);
        string script = Path.Combine(game, "dosbox stand-in.cmd");

        File.WriteAllText(script, "@echo off" + Environment.NewLine
            + "(echo %CD%& echo %*)> \"" + marker + "\"");

        Assert.Equal(
            "null",
            Ask("String(startIt(" + AsJScript(script) + ", " + AsJScript(game) + ", "
                + AsJScript("-conf \"..\\dosbox game.conf\" -noconsole -c \"exit\"") + "))"));

        string[] lines = [];

        for (int waited = 0; waited < 100 && lines.Length < 2; waited++)
        {
            Thread.Sleep(100);

            try
            {
                lines = File.Exists(marker) ? File.ReadAllLines(marker) : [];
            }
            catch (IOException)
            {
                // Still being written.
            }
        }

        Assert.Equal(game, lines[0].TrimEnd());
        Assert.Equal("-conf \"..\\dosbox game.conf\" -noconsole -c \"exit\"", lines[1].TrimEnd());
    }

    [Fact]
    public void Installs_from_the_disc_when_it_is_not_installed()
    {
        const string game = "{ name: 'HK', runs: 'GAME 1/setup.exe', folder: 'GAME 1' }";

        Assert.Equal("install", Ask("whatPressingItDoes(" + game + ", null, 'D:').act"));
        Assert.Equal(@"D:\GAME 1\setup.exe", Ask("whatPressingItDoes(" + game + ", null, 'D:').run"));
        Assert.Equal(@"D:\GAME 1", Ask("whatPressingItDoes(" + game + ", null, 'D:').from"));
    }

    [Fact]
    public void Copies_a_game_with_nothing_to_install_off_the_disc()
    {
        const string game = "{ name: 'Arcanum', runs: '', folder: 'GAME 1' }";

        // A game run from the disc cannot save: the disc is read only, and the
        // first time it tries to write a save it either fails or silently
        // writes nowhere. So it comes off the disc first.
        Assert.Equal("copy", Ask("whatPressingItDoes(" + game + ", null, 'D:').act"));
        Assert.Equal(@"D:\GAME 1", Ask("whatPressingItDoes(" + game + ", null, 'D:').run"));
    }

    [Fact]
    public void Copies_a_game_that_sits_at_the_root_of_its_own_disc()
    {
        // THE ORDINARY CASE, AND IT COULD NOT BE DONE. One game on one disc
        // sits at the root, so its folder is empty. onTheDisc answers an empty
        // relative with an empty path, which is right for a file that is not
        // there and wrong for the root, so the copy was handed nothing and told
        // the person there was nothing on the disc to copy.
        //
        // Every test above gave the game a folder of its own, which is why
        // nothing caught it. Found on a real disc on 2026-11-05.
        const string game = "{ name: 'Arcanum', runs: '', folder: '' }";

        Assert.Equal("copy", Ask("whatPressingItDoes(" + game + ", null, 'D:').act"));
        Assert.Equal("D:", Ask("whatPressingItDoes(" + game + ", null, 'D:').run"));
    }

    [Fact]
    public void Installs_from_the_root_when_the_game_is_alone_on_the_disc()
    {
        // The same hole on the other branch: the folder an installer is run
        // from. An installer run from the wrong place still installs, so this
        // one cost nothing visible, which is exactly why it would have stayed.
        const string game = "{ name: 'HK', runs: 'setup.exe', folder: '' }";

        Assert.Equal("D:", Ask("whatPressingItDoes(" + game + ", null, 'D:').from"));
    }

    [Theory]
    [InlineData("Soundtrack", "Soundtrack")]
    [InlineData("Grim Fandango Remastered Soundtrack 2.0.0.9 (31045)", "Grim Fandango Remastered...")]
    [InlineData("Patch 1.0 to 1.1 for The Witcher Enhanced Edition", "Patch 1.0 to 1.1 for The...")]
    public void Cuts_a_name_down_to_something_a_button_can_hold(string name, string expected)
    {
        // An add-on is named after the file it came from, and a GOG
        // installer's name carries its version and its build number. Fifty
        // characters on a button that is one of three makes the list ragged.
        Assert.Equal(expected, Ask("shortEnoughForAButton('" + name + "')"));
    }

    [Theory]
    [InlineData("Harbour Tales - The North Isles 1.0 (80001)", "Harbour Tales", "The North Isles 1.0 (80001)")]
    [InlineData("harbour tales - the north isles 1.0 (80001)", "Harbour Tales", "the north isles 1.0 (80001)")]
    [InlineData("The Witcher 3: Wild Hunt - Hearts of Stone", "The Witcher 3: Wild Hunt", "Hearts of Stone")]
    [InlineData("Harbour Tales: Storm Season", "Harbour Tales", "Storm Season")]
    [InlineData("Harbour Tales \\u2013 Winter Harbour", "Harbour Tales", "Winter Harbour")]
    [InlineData("Grim Fandango Remastered Soundtrack", "Grim Fandango Remastered", "Grim Fandango Remastered Soundtrack")]
    [InlineData("Harbour Talesman - Extra", "Harbour Tales", "Harbour Talesman - Extra")]
    [InlineData("Soundtrack", "Harbour Tales", "Soundtrack")]
    [InlineData("Harbour Tales -", "Harbour Tales", "Harbour Tales -")]
    [InlineData("Harbour Tales", "Harbour Tales", "Harbour Tales")]
    [InlineData("Harbour Tales - The North Isles", "", "Harbour Tales - The North Isles")]
    [InlineData("- Bonus Pack", "", "- Bonus Pack")]
    public void Leaves_the_game_s_own_name_off_its_add_on_s_button(string name, string game, string expected)
    {
        // GOG names a DLC after its game, so seven of them under the game's
        // own name were seven buttons reading "Harbour Tales - Th...". Only
        // the game's name followed by a dash or a colon goes, so a name that
        // merely begins the same keeps every word, and a name that would be
        // left empty stays whole.
        Assert.Equal(expected, Ask("withoutTheGamesName('" + name + "', '" + game + "')"));
    }

    [Theory]
    [InlineData("{ buttonWidth: 196 }", "26")]
    [InlineData("{ buttonWidth: 166 }", "22")]
    [InlineData("{ buttonWidth: 236 }", "31")]
    [InlineData("{ buttonWidth: 276 }", "36")]
    [InlineData("{ buttonWidth: '276' }", "36")]
    [InlineData("{ }", "26")]
    [InlineData("null", "26")]
    [InlineData("{ buttonWidth: 'wide' }", "26")]
    [InlineData("{ buttonWidth: 4000 }", "26")]
    [InlineData("{ buttonWidth: 20 }", "26")]
    [InlineData("{ buttonWidth: 380 }", "50")]
    [InlineData("{ buttonWidth: 130 }", "17")]
    [InlineData("{ buttonWidth: 80 }", "10")]
    [InlineData("{ buttonWidth: 79 }", "26")]
    [InlineData("{ buttonWidth: 760 }", "100")]
    [InlineData("{ buttonWidth: 761 }", "26")]
    public void A_wider_column_keeps_more_of_a_name_before_it_is_cut(string look, string letters)
    {
        // xniwo, discwright#98, 26 November 2026: the column's width is a
        // choice since 2.0.7. Twenty-six letters on the button of 196 the
        // menu always had, and as many more as a wider one holds. A width
        // no menu could have is the 26 it always was.
        //
        // And any width a menu could have counts, since a design can make
        // a panel or a list any width from 80 to the menu's own 760. A list
        // 380 wide cut a name at 26 letters and left half the button empty.
        Assert.Equal(letters, Ask("String(lettersAButtonHolds(" + look + "))"));
    }

    [Fact]
    public void A_name_is_cut_to_a_button_of_any_width_a_design_gives_it()
    {
        string name = "Emberfall Remastered Soundtrack 2.0.0.9 (31045)";

        Assert.Equal(name, Ask("shortEnoughForAButton('" + name + "', lettersAButtonHolds({ buttonWidth: 380 }))"));
        Assert.Equal("Emberfall Remastered...", Ask("shortEnoughForAButton('" + name + "', lettersAButtonHolds({ buttonWidth: 196 }))"));
        Assert.Equal("Emberfall...", Ask("shortEnoughForAButton('" + name + "', lettersAButtonHolds({ buttonWidth: 130 }))"));
    }

    [Fact]
    public void A_name_is_cut_at_the_letters_the_column_holds()
    {
        string name = "Grim Fandango Remastered Soundtrack 2.0.0.9 (31045)";

        Assert.Equal("Grim Fandango Remastered...", Ask("shortEnoughForAButton('" + name + "', lettersAButtonHolds({ buttonWidth: 196 }))"));
        Assert.Equal("Grim Fandango Remastered Soundtrack...", Ask("shortEnoughForAButton('" + name + "', lettersAButtonHolds({ buttonWidth: 276 }))"));
        Assert.Equal("Grim Fandango...", Ask("shortEnoughForAButton('" + name + "', lettersAButtonHolds({ buttonWidth: 166 }))"));
    }

    [Fact]
    public void The_page_cuts_every_name_it_cuts_at_the_letters_the_column_holds()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        int calls = page.Split("shortEnoughForAButton(").Length - 1;

        Assert.True(calls >= 2, "The page no longer cuts the names it did.");
        Assert.Equal(calls, page.Split(", lettersAButtonHolds(DISC.look))").Length - 1);
    }

    [Fact]
    public void Cuts_at_a_word_rather_than_mid_word()
    {
        // A name chopped mid-word looks like a fault rather than a choice.
        Assert.Equal(
            "The Witcher, Enhanced...",
            Ask("shortEnoughForAButton('The Witcher, Enhanced Edition Soundtrack')"));
    }

    [Fact]
    public void Leaves_no_punctuation_hanging_before_the_dots()
    {
        // A comma followed by an ellipsis reads as a typo.
        Assert.Equal(
            "Hollow Knight Silksong...",
            Ask("shortEnoughForAButton('Hollow Knight Silksong, the soundtrack')"));
    }

    [Fact]
    public void Will_not_throw_most_of_a_name_away_to_find_a_space()
    {
        // One long word with a space near the front. Cutting back to that
        // space would leave two letters, so it cuts mid-word instead, which
        // is the lesser of the two.
        Assert.Equal(
            "A Supercalifragilisticexpi...",
            Ask("shortEnoughForAButton('A Supercalifragilisticexpialidocious Patch')"));
    }

    // ------------------------------------------------- copying it off the disc

    [Theory]
    [InlineData("Half-Life: Opposing Force", "Half-Life  Opposing Force")]
    [InlineData("What/Who?", "What Who")]
    [InlineData("Trailing dots...", "Trailing dots")]
    [InlineData("", "Game")]
    public void Makes_a_folder_name_Windows_will_accept(string name, string expected)
    {
        // Game names carry characters a folder name cannot, and a trailing dot
        // is legal in a string and not in a folder.
        Assert.Equal(
            @"C:\Users\somebody\Games" + ((char)92) + expected,
            Ask(@"whereAGameGoes('C:\\Users\\somebody\\Games', '" + name + "')"));
    }

    [Theory]
    [InlineData("Command & Conquer: Red Alert", "Command & Conquer  Red Alert")]
    [InlineData("What/Who?", "What Who")]
    [InlineData("", "Game")]
    public void Names_the_folder_the_same_way_wherever_the_game_is_put(string name, string expected)
    {
        // The suggestion tidied the name and the folder made from the one
        // somebody picked did not, so a game with a colon in its name, which
        // is most of the ones with a subtitle, could not be copied at all.
        // One function, so the two cannot disagree again.
        Assert.Equal(expected, Ask($"folderNameFor('{name}')"));
    }

    [Fact]
    public void A_long_name_is_a_folder_of_its_first_sixty_letters_as_it_is_on_the_disc()
    {
        // xniwo, 20 December 2026: a really long title crashed the build. The
        // disc's folder became the first sixty letters in #460, and the folder
        // the menu makes on the player's PC was still the whole name, which
        // Windows refuses past 255 and an installer refuses long before.
        string name = string.Concat(Enumerable.Repeat("Duke Nukem and the very long name ", 12));
        string sixty = name[..60].TrimEnd(' ', '.');

        // The same number as the disc's, so the two cannot drift apart.
        Assert.Equal(
            OnTheDisc.MostOfANameInAFolder.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Ask("String(MOST_OF_A_NAME_IN_A_FOLDER)"));
        Assert.Equal(sixty, Ask($"folderNameFor('{name}')"));
        Assert.Equal(@"C:\Games" + ((char)92) + sixty, Ask(@"whereAGameGoes('C:\\Games', '" + name + "')"));
        Assert.Equal(sixty + " installer", Ask($"installerFolderName('{name}')"));

        // A cut that lands on a space, or on a dot, leaves neither at the end.
        string dotted = new string('a', 58) + ". b";
        Assert.Equal(new string('a', 58), Ask($"folderNameFor('{dotted}')"));

        // Sixty letters and fewer are as they were.
        string exactly = new('x', 60);
        Assert.Equal(exactly, Ask($"folderNameFor('{exactly}')"));
        Assert.Equal("Half-Life", Ask("folderNameFor('Half-Life')"));
    }

    [Fact]
    public void A_long_name_is_not_cut_through_a_character_written_as_a_pair()
    {
        // Fifty nine letters and then a character outside the first plane,
        // which JScript holds as two: the cut keeps neither half of it.
        string name = new string('a', 59) + "\\uD83C\\uDFAE and more";

        Assert.Equal(new string('a', 59), Ask($"folderNameFor('{name}')"));
    }

    // ------------------------------------------------- a heading kept short

    /// <summary>
    /// A heading as the page has one, measured by a ruler of cscript's: twenty
    /// letters to a line, thirty high, or nothing at all when it is not shown.
    /// </summary>
    private string AHeadingOf(string name, string ruler = "Math.ceil(e.innerText.length / 20) * 30", int times = 1) =>
        Ask("(function () { var h = { innerText: '', title: '', attributes: {}, "
            + "setAttribute: function (n, v) { this.attributes[n] = String(v); }, "
            + "getAttribute: function (n) { return this.attributes.hasOwnProperty(n) ? this.attributes[n] : null; } }; "
            + $"function tall(e) {{ return {ruler}; }} "
            + $"for (var i = 0; i < {times}; i++) {{ keepAHeadingShort(h, i === 0 ? '{name}' : h.getAttribute('data-whole'), tall); }} "
            + "var dots = String.fromCharCode(8230); "
            + "return h.innerText.split(dots).join('...') + '|' + h.title + '|' + h.getAttribute('data-whole'); }())");

    [Fact]
    public void A_heading_that_fits_in_three_lines_is_left_whole()
    {
        Assert.Equal("Hollow Knight||Hollow Knight", AHeadingOf("Hollow Knight"));
        Assert.Equal(new string('x', 60) + "||" + new string('x', 60), AHeadingOf(new string('x', 60)));
    }

    [Fact]
    public void A_heading_longer_than_three_lines_is_cut_and_said_whole_under_the_pointer()
    {
        // Found on the test machine on 21 December 2026: 400 letters headed
        // a disc of one and pushed Install out of sight.
        string whole = string.Concat(Enumerable.Repeat("abcdefghij", 40));

        Assert.Equal(3, int.Parse(Ask("MOST_LINES_OF_A_HEADING"), CultureInfo.InvariantCulture));
        Assert.Equal(whole[..59] + "...|" + whole + "|" + whole, AHeadingOf(whole));
    }

    [Fact]
    public void A_heading_fitted_again_starts_from_the_whole_of_it()
    {
        string whole = string.Concat(Enumerable.Repeat("abcdefghij", 40));

        Assert.Equal(whole[..59] + "...|" + whole + "|" + whole, AHeadingOf(whole, times: 3));
    }

    [Fact]
    public void A_heading_not_drawn_is_left_whole_to_be_fitted_when_it_is_shown()
    {
        string whole = new string('a', 400);

        Assert.Equal(whole + "||" + whole, AHeadingOf(whole, ruler: "0"));
    }

    [Fact]
    public void A_heading_is_not_cut_through_a_character_written_as_a_pair_nor_left_with_a_space()
    {
        // Fifty nine letters fit: the fifty ninth is the first half of a pair.
        Assert.StartsWith(new string('a', 58) + "...|", AHeadingOf(new string('a', 58) + "\\uD83C\\uDFAE" + new string('b', 100)), StringComparison.Ordinal);

        // And here the fifty ninth is a space.
        Assert.StartsWith(new string('a', 58) + "...|", AHeadingOf(new string('a', 58) + " " + new string('b', 100)), StringComparison.Ordinal);
    }

    // ---------------------------------------------------- the window's size

    [Fact]
    public void Asks_for_a_window_big_enough_to_show_the_whole_stage()
    {
        // resizeTo sets the outer size, so a 480 tall window has a client area
        // 480 less the title bar, and the bottom of the stage was under the
        // frame by about 38 pixels on a real disc.
        Assert.Equal("518", Ask("sizeToShowAllOf(760, 480, 760, 442).height"));
        Assert.Equal("776", Ask("sizeToShowAllOf(760, 480, 744, 442).width"));
    }

    [Fact]
    public void Never_asks_for_a_window_smaller_than_the_stage()
    {
        // A client area already bigger than the stage is nothing to shrink.
        Assert.Equal("760", Ask("sizeToShowAllOf(760, 480, 770, 490).width"));
        Assert.Equal("480", Ask("sizeToShowAllOf(760, 480, 770, 490).height"));
    }

    [Fact]
    public void Runs_what_the_disc_named_once_the_copy_has_landed()
    {
        const string game = "{ name: 'Arcanum', plays: 'Arcanum.exe' }";

        Assert.Equal(
            @"C:\Games\Arcanum\Arcanum.exe",
            Ask(@"whatToRunAfterCopying(" + game + @", 'C:\\Games\\Arcanum')"));
    }

    [Fact]
    public void Will_not_guess_which_of_several_executables_starts_a_game()
    {
        // Guessing which of six is the game is how somebody ends up running an
        // uninstaller. The disc only names one when there was only one.
        Assert.Equal(
            "null",
            Ask(@"String(whatToRunAfterCopying({ name: 'Q', plays: '' }, 'C:\\Games\\Q'))"));
    }

    [Fact]
    public void Gathers_every_file_under_a_folder_before_copying_any()
    {
        string from = Path.Combine(_folder, "from");
        Directory.CreateDirectory(Path.Combine(from, "data", "deeper"));
        File.WriteAllText(Path.Combine(from, "game.exe"), "12345");
        File.WriteAllText(Path.Combine(from, "data", "one.dat"), "123");
        File.WriteAllText(Path.Combine(from, "data", "deeper", "two.dat"), "1234567");

        // The bar cannot say how far along it is without knowing the whole,
        // and a folder that cannot be read is better found now than half way.
        Assert.Equal("3", Ask(WithFiles("whatThereIsToCopy(f, " + AsJScript(from) + ").length")));
        Assert.Equal("15", Ask(WithFiles("howMuchInAll(whatThereIsToCopy(f, " + AsJScript(from) + "))")));
    }

    [Fact]
    public void Leaves_the_disc_s_own_files_where_they_are()
    {
        // A game that is the only thing on a disc sits at the ROOT, beside the
        // menu, the autorun and the checksums. Copying it off should not carry
        // those onto somebody's hard disk.
        string disc = Path.Combine(_folder, "disc");
        Directory.CreateDirectory(Path.Combine(disc, "AUTORUN"));
        Directory.CreateDirectory(Path.Combine(disc, "modules"));

        File.WriteAllText(Path.Combine(disc, "Arcanum.exe"), "12345");
        File.WriteAllText(Path.Combine(disc, "modules", "Arcanum.dat"), "123");
        File.WriteAllText(Path.Combine(disc, "autorun.inf"), "x");
        File.WriteAllText(Path.Combine(disc, "checksums.sha256"), "x");
        File.WriteAllText(Path.Combine(disc, "Start Here.hta"), "x");
        File.WriteAllText(Path.Combine(disc, "AUTORUN", "menu.hta"), "x");

        string ours = "['autorun.inf', 'checksums.sha256', 'Start Here.hta', 'AUTORUN']";

        // The game's two files, and neither the four of ours nor the folder.
        Assert.Equal(
            "2",
            Ask(WithFiles("whatThereIsToCopy(f, " + AsJScript(disc) + ", " + ours + ").length")));

        Assert.Equal(
            "8",
            Ask(WithFiles("howMuchInAll(whatThereIsToCopy(f, " + AsJScript(disc) + ", " + ours + "))")));
    }

    [Fact]
    public void Only_leaves_them_behind_at_the_root()
    {
        // A game with a folder of its own called AUTORUN inside it is the
        // game's business. Only the top of the disc belongs to the disc.
        string disc = Path.Combine(_folder, "deeper");
        Directory.CreateDirectory(Path.Combine(disc, "data", "AUTORUN"));
        File.WriteAllText(Path.Combine(disc, "data", "AUTORUN", "theirs.dat"), "123");

        Assert.Equal(
            "1",
            Ask(WithFiles("whatThereIsToCopy(f, " + AsJScript(disc) + ", ['AUTORUN']).length")));
    }

    [Fact]
    public void Notices_when_a_file_did_not_arrive()
    {
        string from = Path.Combine(_folder, "source");
        string to = Path.Combine(_folder, "landed");
        Directory.CreateDirectory(from);
        Directory.CreateDirectory(to);
        File.WriteAllText(Path.Combine(from, "whole.dat"), "12345");
        File.WriteAllText(Path.Combine(from, "cut short.dat"), "1234567890");

        File.WriteAllText(Path.Combine(to, "whole.dat"), "12345");
        File.WriteAllText(Path.Combine(to, "cut short.dat"), "12345");

        // Checked by size rather than by hash: a menu has no business reading
        // several gigabytes twice, and what this catches is the copy that
        // stopped when somebody took the disc out.
        Assert.Equal(
            "cut short.dat",
            Ask(WithFiles("String(everythingArrived(f, whatThereIsToCopy(f, " + AsJScript(from) + "), "
                + AsJScript(to) + "))")));
    }

    [Fact]
    public void Says_nothing_is_missing_when_it_all_arrived()
    {
        string from = Path.Combine(_folder, "all of it");
        string to = Path.Combine(_folder, "all of it, copied");
        Directory.CreateDirectory(Path.Combine(from, "sub"));
        Directory.CreateDirectory(Path.Combine(to, "sub"));
        File.WriteAllText(Path.Combine(from, "a.dat"), "123");
        File.WriteAllText(Path.Combine(from, "sub", "b.dat"), "4567");
        File.WriteAllText(Path.Combine(to, "a.dat"), "123");
        File.WriteAllText(Path.Combine(to, "sub", "b.dat"), "4567");

        Assert.Equal(
            "null",
            Ask(WithFiles("String(everythingArrived(f, whatThereIsToCopy(f, " + AsJScript(from) + "), "
                + AsJScript(to) + "))")));
    }

    /// <summary>
    /// One expression that has a FileSystemObject in scope.
    /// </summary>
    /// <remarks>
    /// Ask evaluates a single expression, so a var in front of it is a syntax
    /// error. A function called where it stands is still one expression.
    /// </remarks>
    private static string WithFiles(string expression) =>
        "(function () { var f = new ActiveXObject('Scripting.FileSystemObject'); return "
            + expression + "; })()";

    [Fact]
    public void Runs_an_add_on_only_once_its_game_is_there()
    {
        const string addOn = "{ name: 'Patch', runs: 'GAME 1/ADD-ONS/patch.exe' }";

        Assert.Equal(@"D:\GAME 1\ADD-ONS\patch.exe", Ask("whatAnAddOnRuns(" + addOn + ", true, 'D:')"));

        // A dead button somebody clicks anyway is still a click, and a patch
        // run before its game half-applies to nothing.
        Assert.Equal("null", Ask("String(whatAnAddOnRuns(" + addOn + ", false, 'D:'))"));
    }

    [Fact]
    public void Really_starts_what_it_is_pointed_at()
    {
        // The only proof that a menu button does anything at all. An HTA is
        // invisible to UI Automation, so no test can press one: the launching
        // lives in menu.js precisely so that this can run it for real.
        //
        // It starts a script that writes a file and stops, which is harmless,
        // observable, and leaves nothing running.
        string marker = Path.Combine(_folder, "it-ran.txt");
        string script = Path.Combine(_folder, "prove it.cmd");

        File.WriteAllText(script, "@echo off" + Environment.NewLine + "echo yes> \"" + marker + "\"");

        Assert.Equal("null", Ask("String(startIt(" + AsJScript(script) + ", ''))"));

        bool appeared = false;

        for (int waited = 0; waited < 100 && !appeared; waited++)
        {
            Thread.Sleep(100);
            appeared = File.Exists(marker);
        }

        Assert.True(appeared, $"Nothing ran. Expected {marker} to appear.");
    }

    [Fact]
    public void Leaves_the_menu_standing_where_it_was_after_starting_something_in_a_folder()
    {
        // Left in the folder it started an installer in, the menu could not
        // remove that folder afterwards: "Permission denied", the owner's
        // set on 2026-11-10, every file gone and the folder still there.
        string script = Path.Combine(_folder, "quiet.cmd");
        string copy = Path.Combine(_folder, "A Game installer");
        Directory.CreateDirectory(copy);
        File.WriteAllText(script, "@echo off");

        string said = Ask(
            "(function () { var sh = new ActiveXObject('WScript.Shell'); var before = sh.CurrentDirectory;"
            + " var r = startIt(" + AsJScript(script) + ", " + AsJScript(copy) + ");"
            + " return String(r) + '|' + (sh.CurrentDirectory === before ? 'where it was' : sh.CurrentDirectory); }())");

        Assert.Equal("null|where it was", said);
    }

    [Fact]
    public void Steps_out_of_a_copy_it_is_standing_in_and_removes_the_folder_too()
    {
        string copy = Path.Combine(_folder, "A Game installer");
        Directory.CreateDirectory(copy);
        File.WriteAllText(Path.Combine(copy, "setup.exe"), "12345");

        string said = Ask(WithFiles(
            "(function () { new ActiveXObject('WScript.Shell').CurrentDirectory = " + AsJScript(copy) + ";"
            + " return String(removeTheCopy(f, " + AsJScript(copy) + ")); }())"));

        Assert.Equal("null", said);
        Assert.False(Directory.Exists(copy), "the folder itself should be gone, not only its files");
    }

    [Fact]
    public void Says_the_installer_is_starting_before_it_does()
    {
        Assert.Equal(
            @"Starting the installer from F:\Hollow Knight installer. Windows checks a file this size before it runs it, which can take a minute.",
            Ask(@"startingTheInstallerSays('F:\\Hollow Knight installer')"));
    }

    [Fact]
    public void Says_what_went_wrong_rather_than_failing_in_silence()
    {
        // A menu button that does nothing when pressed is the worst outcome
        // here: somebody is standing in front of a disc they burned, and no
        // amount of correct behaviour elsewhere makes up for it.
        string missing = Path.Combine(_folder, "there is no such thing.exe");

        string said = Ask("String(startIt(" + AsJScript(missing) + ", ''))");

        // Looked for first, and said in words, rather than handed to Windows,
        // which answered the owner's Manual on disc 2 on 2026-11-10 with
        // "That would not start: ... (0)".
        Assert.Equal("That file is not where the menu expected it: " + missing, said);
    }

    [Theory]
    [InlineData("-2147020345", "Windows blocked that program, so it was not started: X. Smart App Control, or another rule on this PC, did not let it run. Nothing is wrong with the disc.")]
    [InlineData("-2147023636", "Windows blocked that program, so it was not started: X. Smart App Control, or another rule on this PC, did not let it run. Nothing is wrong with the disc.")]
    [InlineData("-2147024671", "The antivirus on this PC blocked that program, so it was not started: X")]
    [InlineData("-2147023673", "That was not started, because Windows was told not to: X")]
    [InlineData("-2147024703", "That file is damaged or cannot be read: X")]
    [InlineData("-2147023504", "That file is damaged or cannot be read: X")]
    [InlineData("-2147024873", "That file is damaged or cannot be read: X")]
    [InlineData("-2147023779", "That file is damaged or cannot be read: X")]
    [InlineData("-2147024891", "That would not start: X (Windows' error 0x80070005)")]
    public void Says_why_Windows_would_not_start_it_from_the_number_it_left(string number, string says)
    {
        // The first number and its empty words are what WScript.Shell left on
        // a Windows with Smart App Control on, 29 December 2026, where the
        // menu said "That would not start: ... ()".
        Assert.Equal(says, Ask("whyItWouldNotStart('X', { number: " + number + ", message: '' })"));
    }

    [Theory]
    [InlineData("{ number: -2147024891, message: 'Access is denied.' }", "That would not start: X (Access is denied.)")]
    [InlineData("{ number: 0, message: '' }", "That would not start: X")]
    [InlineData("{}", "That would not start: X")]
    [InlineData("null", "That would not start: X")]
    public void Never_shows_brackets_with_nothing_in_them(string wrong, string says)
    {
        Assert.Equal(says, Ask("whyItWouldNotStart('X', " + wrong + ")"));
    }

    [Fact]
    public void A_file_that_is_no_program_is_said_to_be_damaged()
    {
        // Windows' own answer, for a real file, and not one made up here.
        string broken = Path.Combine(_folder, "setup broken.exe");
        File.WriteAllBytes(broken, new byte[5000]);

        string says = "That file is damaged or cannot be read: ";
        Assert.Equal(says + broken, Ask("String(startIt(" + AsJScript(broken) + ", ''))"));
    }

    [Fact]
    public void Says_a_folder_is_missing_rather_than_opening_somebodys_documents()
    {
        // Explorer handed a folder that does not exist opens Documents with
        // no word, which the owner met pressing Extras on disc 2.
        string missing = Path.Combine(_folder, "Extras");

        Assert.Equal(
            "That folder is not where the menu expected it: " + missing,
            Ask("String(openTheFolder(" + AsJScript(missing) + "))"));
    }

    [Theory]
    [InlineData("{ manual: 'Extras/disc.pdf', extras: 'Extras', games: [{ name: 'A' }, { name: 'B' }] }")]
    [InlineData("{ manual: 'Extras/disc.pdf', extras: 'Extras', games: [{ name: 'A' }, { name: 'B' }, { name: 'C' }], look: { discsOwn: 'list' } }")]
    public void On_a_disc_of_several_games_a_games_screen_offers_only_its_own(string disc)
    {
        // xniwo, discwright#98, 23 November 2026: a game with none of its
        // own offered the disc's manual and extras on its screen, under
        // buttons that read as the game's. The owner: "show only the game's
        // own". The disc's are on the main menu.
        Assert.Equal("[]", Ask($"'[' + theManualFor({{ name: 'B', manual: '' }}, {disc}) + ']'"));
        Assert.Equal("[]", Ask($"'[' + theExtrasFor({{ name: 'B' }}, {disc}) + ']'"));
        Assert.Equal("[]", Ask($"'[' + theManualFor(null, {disc}) + ']'"));

        // And a game that has its own still offers it.
        Assert.Equal("[01 - A/Manual/a.pdf]", Ask($"'[' + theManualFor({{ name: 'A', manual: '01 - A/Manual/a.pdf' }}, {disc}) + ']'"));
        Assert.Equal("[01 - A/Extras]", Ask($"'[' + theExtrasFor({{ name: 'A', extras: '01 - A/Extras' }}, {disc}) + ']'"));
    }

    [Fact]
    public void On_a_disc_of_one_game_its_screen_is_the_main_menu_and_offers_the_discs()
    {
        const string one = "{ manual: 'Extras/disc.pdf', extras: 'Extras', games: [{ name: 'A' }] }";

        Assert.Equal("[Extras/disc.pdf]", Ask($"'[' + theManualFor({{ name: 'A' }}, {one}) + ']'"));
        Assert.Equal("[Extras]", Ask($"'[' + theExtrasFor({{ name: 'A' }}, {one}) + ']'"));

        // Its own, when it has its own, before the disc's.
        Assert.Equal("[01 - A/Manual/a.pdf]", Ask($"'[' + theManualFor({{ name: 'A', manual: '01 - A/Manual/a.pdf' }}, {one}) + ']'"));
    }

    [Theory]
    [InlineData("{ games: [{}, {}] }", "true")]
    [InlineData("{ games: [{}, {}, {}, {}, {}, {}, {}, {}, {}] }", "true")]
    [InlineData("{ games: [{}] }", "false")]
    [InlineData("{ games: [] }", "false")]
    [InlineData("{ }", "false")]
    [InlineData("null", "false")]
    public void A_disc_is_of_several_games_when_its_menu_lists_more_than_one(string disc, string answer) =>
        Assert.Equal(answer, Ask($"String(aDiscOfSeveralGames({disc}))"));

    [Fact]
    public void A_games_Manual_and_Extras_are_its_own_and_the_discs_only_when_it_has_none()
    {
        // discwright#98 and Reddit, 2026-11-13: on a disc of several games
        // every game's screen offered the disc's one manual.
        Assert.Equal("[01 - A/Manual/a.pdf]", Ask("'[' + theManualFor({ manual: '01 - A/Manual/a.pdf' }, { manual: 'Extras/disc.pdf' }) + ']'"));
        Assert.Equal("[Extras/disc.pdf]", Ask("'[' + theManualFor({ manual: '' }, { manual: 'Extras/disc.pdf' }) + ']'"));
        Assert.Equal("[Extras/disc.pdf]", Ask("'[' + theManualFor(null, { manual: 'Extras/disc.pdf' }) + ']'"));
        Assert.Equal("[]", Ask("'[' + theManualFor({}, { manual: '' }) + ']'"));

        Assert.Equal("[01 - A/Extras]", Ask("'[' + theExtrasFor({ extras: '01 - A/Extras' }, { extras: 'Extras' }) + ']'"));
        Assert.Equal("[Extras]", Ask("'[' + theExtrasFor({ extras: '' }, { extras: 'Extras' }) + ']'"));
        Assert.Equal("[]", Ask("'[' + theExtrasFor({}, {}) + ']'"));
    }

    [Fact]
    public void A_manual_that_is_one_file_is_started_and_a_folder_of_several_is_opened()
    {
        string folder = Path.Combine(_folder, "Manual");
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, "manual.pdf");
        File.WriteAllText(file, "a manual");

        const string standIns =
            "openTheFolder = function (w) { return 'opened ' + w; }, startIt = function (w) { return 'started ' + w; }, ";

        Assert.Equal("opened " + folder, Ask("(" + standIns + "openAManual(" + AsJScript(folder) + "))"));
        Assert.Equal("started " + file, Ask("(" + standIns + "openAManual(" + AsJScript(file) + "))"));
    }

    [Fact]
    public void Tells_a_missing_file_from_a_missing_folder()
    {
        // A folder is not a file to start, and a file is not a folder to
        // open: each is looked for as what it is.
        Assert.Equal("true", Ask("String(thereIsNo(" + AsJScript(_folder) + ", false))"));
        Assert.Equal("false", Ask("String(thereIsNo(" + AsJScript(_folder) + ", true))"));
    }

    [Fact]
    public void Says_so_when_there_is_nothing_to_start_at_all()
    {
        Assert.Equal(
            "There is nothing on this disc for that button to start.",
            Ask("String(startIt('', ''))"));

        Assert.Equal(
            "There is no folder on this disc for that button to open.",
            Ask("String(openTheFolder(''))"));
    }

    /// <summary>
    /// A Windows path as a JScript string, with its backslashes doubled.
    /// </summary>
    /// <remarks>
    /// Built from a character code rather than typed. This exact character has
    /// been halved on the way into a generated file several times in this
    /// project, and a path that arrives halved points at nothing.
    /// </remarks>
    private static string AsJScript(string path)
    {
        string slash = ((char)92).ToString();

        return "'" + path.Replace(slash, slash + slash, StringComparison.Ordinal) + "'";
    }

    // ------------------------------------------- a set, put back together

    private const string ASetFile =
        "DiscWright disc set\\n===================\\n\\n  BIG GAME\\n  disc 2 of 3.  4 files in the set, 14 bytes in all.\\n\\n"
        + "disc  sha256  bytes  file\\n"
        + "1     aaaa 5             *setup.exe\\n"
        + "1     bbbb 3             *big.bin.dwpart01\\n"
        + "2     cccc 4             *big.bin.dwpart02\\n"
        + "3     dddd 2             *data/more file.dat\\n\\n"
        + "JOIN eeee 7             *big.bin\\n"
        + "PART 1   *big.bin.dwpart01\\n"
        + "PART 2   *big.bin.dwpart02\\n";

    [Fact]
    public void Reads_every_row_of_the_set_file_and_nothing_else()
    {
        // A row starts with a digit and holds a star; the name is everything
        // after the star, because it can hold spaces.
        Assert.Equal("4", Ask("setRowsFrom('" + ASetFile + "').length"));
        Assert.Equal("data/more file.dat", Ask("setRowsFrom('" + ASetFile + "')[3].path"));
        Assert.Equal("3", Ask("setRowsFrom('" + ASetFile + "')[3].disc"));
        Assert.Equal("4", Ask("setRowsFrom('" + ASetFile + "')[2].bytes"));
    }

    [Fact]
    public void Leaves_the_disc_s_own_files_out_of_the_game()
    {
        // The set file lists the menu and the autorun too, because any one
        // disc has to be able to say what the whole set is. None of that
        // goes into the folder the game is put back into. Found on the first
        // real set, where AUTORUN and Start Here.hta would have landed beside
        // the installer.
        const string rows = "[{disc: 1, path: 'setup.exe'}, {disc: 1, path: 'AUTORUN/menu.hta'}, {disc: 1, path: 'autorun.inf'},"
            + " {disc: 1, path: 'Start Here.hta'}, {disc: 2, path: 'data/more file.dat'}, {disc: 2, path: 'Disc set.txt'}]";
        const string ours = "['autorun.inf', 'checksums.sha256', 'Start Here.hta', 'Disc set.txt', 'AUTORUN']";

        Assert.Equal(
            "setup.exe,data/more file.dat",
            Ask("(function () { var kept = theGamesPartOf(" + rows + ", " + ours + "); var names = [];"
                + " for (var i = 0; i < kept.length; i++) { names.push(kept[i].path); } return names.join(','); })()"));

        // A game's own folder called AUTORUN, deeper in, is the game's.
        Assert.Equal(
            "1",
            Ask("theGamesPartOf([{disc: 1, path: 'game/AUTORUN/theirs.dat'}], ['AUTORUN']).length"));
    }

    [Fact]
    public void Reads_the_cut_files_and_their_pieces_in_order()
    {
        Assert.Equal("1", Ask("setJoinsFrom('" + ASetFile + "').length"));
        Assert.Equal("big.bin", Ask("setJoinsFrom('" + ASetFile + "')[0].path"));
        Assert.Equal("7", Ask("setJoinsFrom('" + ASetFile + "')[0].bytes"));
        Assert.Equal(
            "big.bin.dwpart01,big.bin.dwpart02",
            Ask("setJoinsFrom('" + ASetFile + "')[0].pieces.join(',')"));
    }

    [Fact]
    public void Reads_which_disc_the_set_file_belongs_to_off_the_file_itself()
    {
        // Read off the disc rather than baked into the menu, because one menu
        // drives the whole set and the disc under it gets swapped.
        Assert.Equal("2", Ask("whichDiscTheSetFileSays('" + ASetFile + "')"));
        Assert.Equal("3", Ask("howManyDiscsTheSetFileSays('" + ASetFile + "')"));
        Assert.Equal("0", Ask("whichDiscTheSetFileSays('nothing of the kind')"));
    }

    /// <summary>A scan over a written folder: what is there and how big.</summary>
    private static string ScanWith(string present, int discIn) =>
        "(function () { var have = " + present + "; "
        + "var rows = setRowsFrom('" + ASetFile + "'); var joins = setJoinsFrom('" + ASetFile + "'); "
        + "var s = setScan(rows, joins, " + discIn + ", function (p) { return have[p] === undefined ? -1 : have[p]; }); "
        + "return s.ok + '/' + s.total + ' missing=' + s.missing + ' bad=' + s.bad + ' need=' + s.need.join(',')"
        + " + ' pending=' + s.pending + ' complete=' + s.complete + ' mine=' + s.mineHere + '/' + s.mineTotal; })()";

    [Fact]
    public void Knows_which_discs_are_still_wanted_from_what_is_in_the_folder()
    {
        Assert.Equal("0/4 missing=4 bad=0 need=1,2,3 pending=0 complete=false mine=0/1", Ask(ScanWith("{}", 2)));

        Assert.Equal(
            "2/4 missing=2 bad=0 need=2,3 pending=0 complete=false mine=0/1",
            Ask(ScanWith("{'setup.exe': 5, 'big.bin.dwpart01': 3}", 2)));
    }

    [Fact]
    public void Counts_a_half_copied_file_as_bad_and_wants_its_disc_again()
    {
        // A different problem from a disc nobody has put in yet, and said so.
        Assert.Equal(
            "1/4 missing=2 bad=1 need=1,2,3 pending=0 complete=false mine=1/2",
            Ask(ScanWith("{'setup.exe': 2, 'big.bin.dwpart01': 3}", 1)));
    }

    [Fact]
    public void Is_not_complete_while_a_cut_file_is_still_in_pieces()
    {
        // Every piece here and not yet joined is work still to do on this
        // machine, not a disc still to come. It happens to anybody who copies
        // the discs in Explorer rather than from the menu.
        Assert.Equal(
            "4/4 missing=0 bad=0 need= pending=1 complete=false mine=1/1",
            Ask(ScanWith("{'setup.exe': 5, 'big.bin.dwpart01': 3, 'big.bin.dwpart02': 4, 'data/more file.dat': 2}", 3)));
    }

    [Fact]
    public void Counts_a_joined_file_s_pieces_as_arrived_once_the_pieces_are_gone()
    {
        // The join deletes the pieces when it is done, so without this every
        // piece would read as missing the moment the join succeeded.
        Assert.Equal(
            "4/4 missing=0 bad=0 need= pending=0 complete=true mine=1/1",
            Ask(ScanWith("{'setup.exe': 5, 'big.bin': 7, 'data/more file.dat': 2}", 3)));
    }

    [Theory]
    [InlineData("{}", 1, "Nothing is copied yet. Install copies this disc, then asks for the rest: discs 2, 3.")]
    [InlineData("{'setup.exe': 5, 'big.bin.dwpart01': 3}", 2, "2 of 4 files copied so far. Install copies this disc, then asks for disc 3.")]
    [InlineData("{'setup.exe': 5, 'big.bin.dwpart01': 3}", 1, "2 of 4 files copied so far. Still to come: discs 2, 3.")]
    [InlineData("{'setup.exe': 5, 'big.bin.dwpart01': 3, 'big.bin.dwpart02': 4}", 3, "3 of 4 files copied so far. Install copies this disc and finishes.")]
    [InlineData("{'setup.exe': 5, 'big.bin.dwpart01': 3, 'big.bin.dwpart02': 4}", 1, "3 of 4 files copied so far. Now put disc 3 in.")]
    [InlineData("{'setup.exe': 5, 'big.bin.dwpart01': 3, 'big.bin.dwpart02': 4, 'data/more file.dat': 2}", 3, "Every file is here. One file was cut to fit and still has to be put back together.")]
    [InlineData("{'setup.exe': 5, 'big.bin': 7, 'data/more file.dat': 2}", 3, "Every file is here, in D:\\Games\\Big. Install runs the installer from there.")]
    public void Says_where_the_set_stands_and_what_to_do_next(string present, int discIn, string expected)
    {
        // It ends on what to do next rather than on a fact: "Now put disc 3
        // in" is the same information as "still needed: disc 3", said to
        // somebody standing at a drive with a disc in their hand.
        string sentence = Ask(
            "(function () { var have = " + present + "; "
            + "var rows = setRowsFrom('" + ASetFile + "'); var joins = setJoinsFrom('" + ASetFile + "'); "
            + "var s = setScan(rows, joins, " + discIn + ", function (p) { return have[p] === undefined ? -1 : have[p]; }); "
            + "return restoreSentence(s, " + discIn + ", null, 'D:\\\\Games\\\\Big'); })()");

        Assert.Equal(expected, sentence);
    }

    [Fact]
    public void Says_what_is_happening_while_it_happens()
    {
        Assert.Equal(
            "Copying file 3 of 9 off this disc.",
            Ask("restoreSentence(null, 1, {copying: '3 of 9'}, '')"));
        Assert.Equal(
            "Putting big.bin back together. On a large file this takes a few minutes.",
            Ask("restoreSentence(null, 1, {joining: 'big.bin'}, '')"));
        Assert.Equal(
            "Put disc 2 in. This carries on by itself once it is there.",
            Ask("restoreSentence(null, 1, {wanting: 2}, '')"));
        Assert.Equal(
            "This disc says it is part of a set, but its list of files is missing.",
            Ask("restoreSentence({total: 0}, 1, null, '')"));
    }

    [Fact]
    public void Names_the_folder_while_it_copies_into_it()
    {
        // "I had no idea where it will be copied", the owner on 2026-11-10.
        Assert.Equal(
            @"Copying file 3 of 9 off this disc into D:\Games\Big.",
            Ask(@"restoreSentence(null, 1, {copying: '3 of 9'}, 'D:\\Games\\Big')"));
    }

    // ---------------------------------------------- the install page

    [Fact]
    public void Says_where_the_installer_goes_how_much_room_it_needs_and_what_comes_after()
    {
        // The owner's design on 2026-11-10: a page that asks where, like an
        // installer always did, and says the game's own installer asks about
        // the game afterwards, so the question does not seem to come twice.
        string asked = Ask(
            @"(function () { var p = installPageSays('Hollow Knight', 'D:\\Hollow Knight installer', 1288490189, 365072220160, {ok: 0, total: 9}, 2);"
            + " return [p.headline, p.says, p.go, p.note, String(p.short)].join('|'); }())");

        Assert.Equal(
            "Where the installer goes|"
                + @"Hollow Knight comes on 2 discs. Its installer is copied off them and put back together in D:\Hollow Knight installer."
                + " It needs 1.2 GB, and that drive has 340 GB free.|"
                + "Copy and install|"
                + "Afterwards, Hollow Knight's own installer asks where to install the game.|"
                + "false",
            asked);
    }

    [Fact]
    public void Says_a_complete_copy_is_already_there_rather_than_using_it_without_a_word()
    {
        // What the owner met: a whole copy from an earlier try, and Install
        // went straight to the installer, done at once, nothing said.
        string asked = Ask(
            @"(function () { var p = installPageSays('Hollow Knight', 'C:\\Games\\Hollow Knight', 1, 0, {complete: true, ok: 9, total: 9}, 2);"
            + " return p.says + '|' + p.go + '|' + p.short; }())");

        Assert.Equal(
            @"A complete copy of the installer is already in C:\Games\Hollow Knight. Install runs it from there.|Install|false",
            asked);
    }

    [Fact]
    public void Says_part_of_it_is_already_copied_and_carries_on_there()
    {
        string asked = Ask(
            @"(function () { var p = installPageSays('Hollow Knight', 'D:\\Hollow Knight installer', 1048576, -1, {ok: 4, total: 9}, 2);"
            + " return p.says + '|' + p.go; }())");

        Assert.Equal(
            @"Part of the installer is already copied to D:\Hollow Knight installer. Copying carries on there. It needs 1 MB.|Copy and install",
            asked);
    }

    [Fact]
    public void Says_when_the_drive_is_too_small_and_will_not_go_ahead()
    {
        string asked = Ask(
            @"(function () { var p = installPageSays('Big', 'E:\\Big installer', 2097152, 1048576, {ok: 0, total: 3}, 2);"
            + " return p.says + '|' + p.short; }())");

        Assert.EndsWith("That is not enough. Change the folder to a drive with more room.|true", asked, StringComparison.Ordinal);
    }

    [Fact]
    public void Names_the_installer_s_folder_so_nobody_takes_it_for_the_game()
    {
        Assert.Equal("Hollow Knight installer", Ask("installerFolderName('Hollow Knight')"));
        Assert.Equal("Half-Life  Opposing Force installer", Ask("installerFolderName('Half-Life: Opposing Force')"));
    }

    [Fact]
    public void Says_each_disc_is_copied_before_the_tray_opens()
    {
        // A disc that copied in seconds went straight to an open tray and
        // read to the owner as nothing having happened.
        Assert.Equal(
            "Disc 1 is copied, 617 MB. Opening the tray for disc 2.",
            Ask("discCopiedSays(1, 646971392, 2)"));
        Assert.Equal("Disc 2 is copied, 600 MB.", Ask("discCopiedSays(2, 629145600, null)"));
        Assert.Equal("Disc 1 is copied, 617 MB. Opening the tray for disc 2.",
            Ask("restoreSentence(null, 1, {copied: 'Disc 1 is copied, 617 MB. Opening the tray for disc 2.'}, '')"));
    }

    [Fact]
    public void Says_how_far_the_copy_is_beside_the_file_it_is_on()
    {
        // "Maybe we can also add a percentage here, not just this", the
        // owner watching "Copying file 2 of 2" on 2026-11-10.
        Assert.Equal(
            @"Copying file 2 of 2 off this disc into D:\Big installer, 43%.",
            Ask(@"restoreSentence(null, 1, {copying: '2 of 2', percent: 43}, 'D:\\Big installer')"));
    }

    [Fact]
    public void Moves_the_bar_through_a_file_by_the_clock_and_the_rate()
    {
        // Nothing on a disc can see inside a copy, so the bar sat at nothing
        // for four minutes on the first real set under "Copying file 1 of
        // 1". Bytes finished, plus seconds on this file at the rate so far.
        Assert.Equal("0", Ask("restoreBarPercent({done: 0, all: 1000, startedAt: 5000, rate: 100}, 5000)"));
        Assert.Equal("50", Ask("restoreBarPercent({done: 0, all: 1000, startedAt: 5000, rate: 100}, 10000)"));
        Assert.Equal("75", Ask("restoreBarPercent({done: 500, all: 1000, startedAt: 5000, rate: 100}, 7500)"));
        Assert.Equal("99", Ask("restoreBarPercent({done: 0, all: 1000, startedAt: 5000, rate: 100}, 99000)"));

        // Before anything has been measured, the 8x CD guess.
        Assert.Equal(
            Ask("percentDone(0, 2, startingRate(), 10000000)"),
            Ask("restoreBarPercent({done: 0, all: 10000000, startedAt: 1000, rate: 0}, 3000)"));
    }

    [Fact]
    public void The_button_says_install_whichever_disc_is_in_and_nothing_about_copying()
    {
        // From the person's side that is what it does. The copying is how
        // the install works rather than what they came to do. And one word:
        // it said "Install disc 2 of 3" until the owner settled it on
        // 18 December 2026.
        Assert.Equal("Install", Ask("restoreButtonSays({complete: false}, 2, 3, false)"));
        Assert.Equal("Install", Ask("restoreButtonSays({complete: false}, 0, 3, false)"));
        Assert.Equal("Install", Ask("restoreButtonSays({complete: true}, 3, 3, false)"));
        Assert.Equal("Play", Ask("restoreButtonSays({complete: false}, 1, 3, true)"));
    }

    [Fact]
    public void Says_copy_and_play_rather_than_install_for_a_folder_of_files_across_discs()
    {
        // The owner asked what a non GOG game does. The same copy and join,
        // then the game's exe runs from the folder, so the button says what
        // it would say on one disc, with the disc number after it.
        Assert.Equal("Copy and play", Ask("restoreButtonSays({complete: false}, 1, 2, false, 'Copy and play')"));
        Assert.Equal("Copy and play", Ask("restoreButtonSays({complete: true}, 2, 2, false, 'Copy and play')"));
        Assert.Equal("Install", Ask("restoreButtonSays({complete: false}, 1, 2, false, undefined)"));
    }

    [Fact]
    public void Knows_whether_the_installer_it_started_is_still_running()
    {
        // By name, through WMI, because a GOG installer asks for elevation
        // and the elevated process is not the one the menu was handed. The
        // script host running this test is a process that certainly exists.
        Assert.Equal("true", Ask("String(installerIsRunning('cscript.exe'))"));
        Assert.Equal("false", Ask("String(installerIsRunning('nothing_of_the_sort_at_all.exe'))"));
    }

    [Fact]
    public void Stops_waiting_for_the_installer_once_it_was_seen_and_is_gone_or_never_appeared()
    {
        Assert.Equal("false", Ask("String(whenTheInstallerIsDone(false, true, 1))"));
        Assert.Equal("false", Ask("String(whenTheInstallerIsDone(true, true, 30))"));
        Assert.Equal("true", Ask("String(whenTheInstallerIsDone(true, false, 2))"));
        Assert.Equal("false", Ask("String(whenTheInstallerIsDone(false, false, 4))"));
        Assert.Equal("true", Ask("String(whenTheInstallerIsDone(false, false, 5))"));
    }

    [Fact]
    public void Says_what_the_installer_is_doing_and_what_it_left()
    {
        Assert.Equal(
            "Installing Hollow Knight. This menu waits for the installer and says when it is done.",
            Ask("whatInstallingSays('Hollow Knight')"));
        Assert.Equal("Hollow Knight is installed. Play starts it.", Ask("whatTheInstallerLeft(true, 'Hollow Knight')"));
        Assert.Equal(
            "The installer closed, and Hollow Knight is not on this machine. Install runs it again.",
            Ask("whatTheInstallerLeft(false, 'Hollow Knight')"));
    }

    [Fact]
    public void Says_a_size_the_way_a_person_does()
    {
        Assert.Equal("7 bytes", Ask("bytesInWords(7)"));
        Assert.Equal("12 KB", Ask("bytesInWords(12288)"));
        Assert.Equal("491 MB", Ask("bytesInWords(514588672)"));
        Assert.Equal("1.2 GB", Ask("bytesInWords(1241037720)"));
        Assert.Equal("Remove the copy, 1.2 GB", Ask("removeTheCopyButtonSays(1241037720)"));
    }

    [Fact]
    public void Offers_to_remove_the_copy_only_once_the_game_is_installed()
    {
        Assert.Equal(
            "Hollow Knight is installed. Play starts it. The 1.2 GB copied to C:\\Users\\x\\Games\\Hollow Knight is not needed any more.",
            Ask(@"whatTheInstallerLeft(true, 'Hollow Knight', 1241037720, 'C:\\Users\\x\\Games\\Hollow Knight')"));
        Assert.Equal("Hollow Knight is installed. Play starts it.", Ask("whatTheInstallerLeft(true, 'Hollow Knight', 0, '')"));
        Assert.Equal(
            "The installer closed, and Hollow Knight is not on this machine. Install runs it again.",
            Ask(@"whatTheInstallerLeft(false, 'Hollow Knight', 1241037720, 'C:\\Users\\x\\Games\\Hollow Knight')"));
    }

    [Fact]
    public void Removes_only_a_folder_it_made_itself()
    {
        // The guard between a button and somebody's files. A drive root, the
        // profile and anything not directly under a folder called Games is
        // left alone whatever asks.
        Assert.Equal("true", Ask(@"String(mayRemoveTheCopy('C:\\Users\\x\\Games\\Hollow Knight'))"));
        Assert.Equal("true", Ask(@"String(mayRemoveTheCopy('D:\\Games\\Hollow Knight\\'))"));
        Assert.Equal("false", Ask(@"String(mayRemoveTheCopy('C:\\'))"));
        Assert.Equal("false", Ask(@"String(mayRemoveTheCopy('C:\\Users\\x'))"));
        Assert.Equal("false", Ask(@"String(mayRemoveTheCopy('C:\\Users\\x\\Games'))"));
        Assert.Equal("false", Ask(@"String(mayRemoveTheCopy('C:\\Users\\x\\Documents\\Hollow Knight'))"));
        Assert.Equal("false", Ask("String(mayRemoveTheCopy(''))"));

        // Named the way the install page names one, since 2026-11-10, and
        // never a bare drive or a folder only called installer.
        Assert.Equal("true", Ask(@"String(mayRemoveTheCopy('D:\\Hollow Knight installer'))"));
        Assert.Equal("true", Ask(@"String(mayRemoveTheCopy('F:\\My Games\\Hollow Knight installer\\'))"));
        Assert.Equal("false", Ask(@"String(mayRemoveTheCopy('D:\\installer'))"));
        Assert.Equal("false", Ask(@"String(mayRemoveTheCopy('D:\\ installer'))"));
        Assert.Equal("false", Ask(@"String(mayRemoveTheCopy('Hollow Knight installer'))"));
    }

    [Fact]
    public void Removes_the_copy_read_only_files_and_all_and_says_what_went_wrong()
    {
        string games = Path.Combine(_folder, "Games");
        string copy = Path.Combine(games, "Big Game");
        Directory.CreateDirectory(Path.Combine(copy, "data"));
        File.WriteAllText(Path.Combine(copy, "setup.exe"), "12345");
        File.WriteAllText(Path.Combine(copy, "data", "more.dat"), "12");
        File.SetAttributes(Path.Combine(copy, "setup.exe"), FileAttributes.ReadOnly);

        Assert.Equal("7", Ask(WithFiles("bytesIn(f, " + AsJScript(copy) + ")")));
        Assert.Equal("null", Ask(WithFiles("String(removeTheCopy(f, " + AsJScript(copy) + "))")));
        Assert.False(Directory.Exists(copy), "the copy should be gone");
        Assert.True(Directory.Exists(games), "only the copy, not the folder above it");

        // Gone already is not a failure, and a folder it did not make is
        // refused with its name.
        Assert.Equal("null", Ask(WithFiles("String(removeTheCopy(f, " + AsJScript(copy) + "))")));
        Assert.StartsWith("That is not a folder this menu made", Ask(WithFiles("removeTheCopy(f, " + AsJScript(_folder) + ")")), StringComparison.Ordinal);
        Assert.True(Directory.Exists(_folder));
    }

    [Fact]
    public void Cannot_eject_a_drive_that_is_not_there_and_says_so_quietly()
    {
        // The real eject opens a real tray, which no test may do. A letter
        // with no drive behind it, and a folder that is not a drive root,
        // both come back false rather than throwing.
        Assert.Equal("false", Ask(@"String(ejectTheDisc('Q:\\'))"));
        Assert.Equal("false", Ask("String(ejectTheDisc('not a drive'))"));
        Assert.Equal("false", Ask("String(ejectTheDisc(''))"));
    }

    [Fact]
    public void Suggests_the_drive_with_the_most_room_in_a_folder_named_for_the_installer()
    {
        // Not the profile and not Program Files: the disc goes into machines
        // nobody here has seen, and a set is bigger than one disc.
        Assert.Equal(
            @"D:\Big Game installer",
            Ask(@"restoreFolderFor('C:\\Users\\somebody', 'Big Game', [{letter: 'C:', free: 1000}, {letter: 'D:', free: 5000}], 900)"));
        Assert.Equal(
            @"C:\Half-Life  Opposing Force installer",
            Ask(@"restoreFolderFor('C:\\Users\\somebody', 'Half-Life: Opposing Force', [{letter: 'C:', free: 9000}, {letter: 'D:', free: 5000}], 900)"));
    }

    [Fact]
    public void Falls_back_to_the_profile_when_no_drive_can_be_read()
    {
        Assert.Equal(
            @"C:\Users\somebody\Big Game installer",
            Ask(@"restoreFolderFor('C:\\Users\\somebody', 'Big Game', [], 900)"));
    }

    [Fact]
    public void Quotes_a_drive_root_so_the_command_line_reads_it_as_one()
    {
        // A backslash before a closing quote escapes the quote, so a quoted
        // drive root ran on into the next argument and robocopy chose a
        // destination inside System32. Every disc is a drive root.
        Assert.Equal("\"D:\\\\\"", Ask(@"setQuote('D:\\')"));
        Assert.Equal("\"C:\\Games\\Big\"", Ask(@"setQuote('C:\\Games\\Big')"));
    }

    [Fact]
    public void Copies_one_file_at_a_time_with_robocopy_and_keeps_its_folder()
    {
        Assert.Equal(
            "robocopy \"D:\\\\\" \"C:\\Games\\Big\" \"setup.exe\" /R:1 /W:1 /NJH /NJS",
            Ask(@"setCopyCommand('D:\\', 'C:\\Games\\Big', 'setup.exe')"));

        Assert.Equal(
            "robocopy \"D:\\data\" \"C:\\Games\\Big\\data\" \"more file.dat\" /R:1 /W:1 /NJH /NJS",
            Ask(@"setCopyCommand('D:\\', 'C:\\Games\\Big', 'data/more file.dat')"));
    }

    [Fact]
    public void Joins_the_pieces_with_copy_b_in_order()
    {
        Assert.Equal(
            "copy /b \"C:\\Games\\Big\\big.bin.dwpart01\"+\"C:\\Games\\Big\\big.bin.dwpart02\" \"C:\\Games\\Big\\big.bin\"",
            Ask(@"setJoinCommand('C:\\Games\\Big', {path: 'big.bin', pieces: ['big.bin.dwpart01', 'big.bin.dwpart02']})"));
    }

    [Fact]
    public void Puts_a_set_of_two_discs_back_together_from_real_folders()
    {
        // The whole engine against real folders, under cscript: disc 1's
        // share copied, disc 2's share copied, the cut file put back together
        // from its pieces, the pieces gone, and the scan calling it complete.
        // robocopy and copy /b are the ones Windows ships, so this is the same
        // mechanism a disc runs.
        string disc1 = Path.Combine(_folder, "disc1");
        string disc2 = Path.Combine(_folder, "disc2");
        string dest = Path.Combine(_folder, "put back");
        Directory.CreateDirectory(disc1);
        Directory.CreateDirectory(Path.Combine(disc2, "data"));
        File.WriteAllText(Path.Combine(disc1, "setup.exe"), "12345");
        File.WriteAllText(Path.Combine(disc1, "big.bin.dwpart01"), "ABC");
        File.WriteAllText(Path.Combine(disc2, "big.bin.dwpart02"), "DEFG");
        File.WriteAllText(Path.Combine(disc2, "data", "more file.dat"), "12");

        // Read-only, the way every file on a CD is, and robocopy carries the
        // attribute over. On the first real set the join was perfect and
        // both pieces stayed behind, because the delete did not force it.
        File.SetAttributes(Path.Combine(disc1, "big.bin.dwpart01"), FileAttributes.ReadOnly);
        File.SetAttributes(Path.Combine(disc2, "big.bin.dwpart02"), FileAttributes.ReadOnly);

        const string rows = "[{disc: 1, sha256: 'a', bytes: 5, path: 'setup.exe'}, {disc: 1, sha256: 'b', bytes: 3, path: 'big.bin.dwpart01'},"
            + " {disc: 2, sha256: 'c', bytes: 4, path: 'big.bin.dwpart02'}, {disc: 2, sha256: 'd', bytes: 2, path: 'data/more file.dat'}]";
        const string joins = "[{path: 'big.bin', sha256: 'e', bytes: 7, pieces: ['big.bin.dwpart01', 'big.bin.dwpart02']}]";

        string went = Ask(
            "(function () { var f = new ActiveXObject('Scripting.FileSystemObject'); var out = []; var quiet = function () {};"
            + " var rows = " + rows + "; var joins = " + joins + ";"

            // What the engine says while it copies carries what the bar
            // needs: when this file started and the rate so far, which is
            // the 8x CD guess until a file has been timed.
            + " var heard = function (p) { if (p.copying) { out.push('says ' + p.copying + ' rate=' + (p.rate > 0) + ' started=' + (p.startedAt > 0)); } };"
            + " copyTheSetDisc({files: f, discRoot: " + AsJScript(disc1) + ", dir: " + AsJScript(dest) + ", rows: rows, discIn: 1, say: heard,"
            + "   after: function (bad) { out.push('disc 1 bad=' + bad); }});"
            + " var one = setScan(rows, joins, 1, sizeOfUnder(f, " + AsJScript(dest) + "));"
            + " out.push('then ok=' + one.ok + ' need=' + one.need.join(',') + ' complete=' + one.complete);"
            + " copyTheSetDisc({files: f, discRoot: " + AsJScript(disc2) + ", dir: " + AsJScript(dest) + ", rows: rows, discIn: 2, say: quiet,"
            + "   after: function (bad) { out.push('disc 2 bad=' + bad); }});"
            + " joinThePieces({files: f, dir: " + AsJScript(dest) + ", joins: joins, say: quiet,"
            + "   after: function (failed) { out.push('failed=' + failed.length); }});"
            + " var two = setScan(rows, joins, 2, sizeOfUnder(f, " + AsJScript(dest) + "));"
            + " out.push('then ok=' + two.ok + ' pending=' + two.pending + ' complete=' + two.complete);"
            + " return out.join(' | '); })()");

        Assert.Equal(
            "says 1 of 2 rate=true started=true | says 2 of 2 rate=true started=true | disc 1 bad=0"
            + " | then ok=2 need=2 complete=false | disc 2 bad=0 | failed=0 | then ok=4 pending=0 complete=true",
            went);

        Assert.Equal("ABCDEFG", File.ReadAllText(Path.Combine(dest, "big.bin")));
        Assert.Equal("12", File.ReadAllText(Path.Combine(dest, "data", "more file.dat")));
        Assert.False(File.Exists(Path.Combine(dest, "big.bin.dwpart01")), "the pieces should be gone once the file is whole");
        Assert.False(File.Exists(Path.Combine(dest, "big.bin.dwpart02")));
    }

    [Fact]
    public void Stop_ends_a_real_copy_takes_away_the_half_file_and_keeps_what_was_copied()
    {
        // Since 2.0.6, the owner's request: a set's copy could not be stopped
        // once it began. A real robocopy of a 2 GB file, stopped on the first
        // look once it is running. robocopy sizes the file to its full length
        // before it writes it, so the half file left behind would be the
        // right size, and the next Install would take it as copied.
        //
        // Until 9 December 2026 it was stopped on the first look after the
        // copy began, and on this PC robocopy was never running yet then:
        // the stop ended the command before it had started anything, so the
        // test never ended a robocopy at all, and a stop that left robocopy
        // running passed it. A stop that comes before robocopy is listed is
        // Stop_ends_what_the_command_had_just_started_as_it_was_ended.
        //
        // What this cannot prove on a fast disk is that robocopy itself is
        // ended: one left running holds the file, the stop goes on trying to
        // take it away for two seconds, and on this PC's disk robocopy
        // writes all 2 GB inside those two and leaves, so the file goes all
        // the same. Measured by planting exactly that. The ending is proved
        // against a stand-in for WMI in the two tests after this one.
        string disc = Path.Combine(_folder, "stop disc");
        string dest = Path.Combine(_folder, "stop put back");
        Directory.CreateDirectory(disc);
        File.WriteAllText(Path.Combine(disc, "small.dat"), "12345");

        using (FileStream big = File.Create(Path.Combine(disc, "big.bin")))
        {
            big.SetLength(2L * 1024 * 1024 * 1024);
        }

        const string rows = "[{disc: 1, sha256: 'a', bytes: 5, path: 'small.dat'}, {disc: 1, sha256: 'b', bytes: 2147483648, path: 'big.bin'}]";

        string went = Ask(
            "(function () { var f = new ActiveXObject('Scripting.FileSystemObject'); var out = [];"

            // A window whose timer is turned by hand, so the copy's looks
            // happen here, one at a time, as they would in the menu.
            + " var queue = []; window = { setTimeout: function (go) { queue.push(go); } };"
            + " var stopNow = false;"
            + " function robocopies() { var n = 0, all = new Enumerator(wmiFor('cimv2').ExecQuery(\"SELECT CommandLine FROM Win32_Process WHERE Name = 'robocopy.exe'\"));"
            + "   for (; !all.atEnd(); all.moveNext()) { if (String(all.item().CommandLine).indexOf('stop disc') >= 0) { n++; } } return n; }"
            + " var work = {files: f, discRoot: " + AsJScript(disc) + ", dir: " + AsJScript(dest) + ", rows: " + rows + ", discIn: 1,"
            + "   say: function (p) { if (p.copying === '2 of 2') { stopNow = true; } },"
            + "   stop: function () { if (stopNow && robocopies() > 0) { out.push('robocopy running'); return true; } return false; },"
            + "   stopped: function () { out.push('stopped'); },"
            + "   after: function (bad) { out.push('finished bad=' + bad); }};"
            + " copyTheSetDisc(work);"
            + " var turns = 0; while (queue.length && turns < 600) { WScript.Sleep(100); queue.shift()(); turns++; }"
            + " out.push('waiting=' + queue.length);"
            + " out.push('running=' + (work.running ? 'yes' : 'no'));"
            + " out.push('small=' + (f.FileExists(" + AsJScript(Path.Combine(dest, "small.dat")) + ") ? f.GetFile(" + AsJScript(Path.Combine(dest, "small.dat")) + ").Size : 'gone'));"

            // And nothing is left copying: no robocopy with this disc in its
            // command line, within five seconds. A process told to end can
            // still be listed for a moment after, so it is waited for. One
            // that was never ended is still there at five, or has finished
            // and left the whole file behind, which is why the half file is
            // looked for only after.
            + " var left = -1, looks = 0;"
            + " while (left !== 0 && looks < 50) { WScript.Sleep(100); looks++; left = robocopies(); }"
            + " out.push('robocopy left=' + left);"
            + " out.push('big=' + (f.FileExists(" + AsJScript(Path.Combine(dest, "big.bin")) + ") ? 'still there' : 'gone'));"
            + " return out.join(' | '); })()");

        Assert.Equal("robocopy running | stopped | waiting=0 | running=no | small=5 | robocopy left=0 | big=gone", went);

    }

    [Fact]
    public void Stop_ends_the_command_before_what_it_started_so_it_cannot_say_the_job_finished()
    {
        // A stand-in for WMI that lists one command with one child and keeps
        // the order things are ended in.
        Assert.Equal(
            "cmd 7 | robocopy 8 | ended=2",
            Ask("(function () { var ended = [];"
                + " function aProcess(name, id) { return { Name: name, ProcessId: id, Terminate: function () { ended.push(name + ' ' + id); } }; }"
                + " function listOf(items) { var i = 0; return { atEnd: function () { return i >= items.length; }, moveNext: function () { i++; }, item: function () { return items[i]; } }; }"
                + " Enumerator = function (list) { return list; };"
                + " wmiFor = function () { return { ExecQuery: function (q) {"
                + "   return q.indexOf('ParentProcessId = 7') >= 0 ? listOf([aProcess('robocopy', 8)]) : listOf([aProcess('cmd', 7)]); } }; };"
                + " var n = stopAJob({ flag: 'C:/temp/dwjob1_2_3.done' });"
                + " return ended.join(' | ') + ' | ended=' + n; })()"));
    }

    [Fact]
    public void Stop_ends_what_the_command_had_just_started_as_it_was_ended()
    {
        // A Stop pressed as a copy begins can find the command before its
        // robocopy is listed: the command has asked for it and Windows has
        // not finished making it. Ended then, the command leaves a robocopy
        // with no command around it, which goes on and writes the file the
        // stop takes away. A child keeps its parent's id after the parent
        // has gone, and a command that has gone starts nothing more, so the
        // children are looked for once the command has been ended. Seen as
        // a robocopy still running after a stop on a hosted runner, on
        // 9 December 2026.
        Assert.Equal(
            "cmd 7 | robocopy 8 | ended=2",
            Ask("(function () { var ended = [];"
                + " function aProcess(name, id) { return { Name: name, ProcessId: id, Terminate: function () { ended.push(name + ' ' + id); } }; }"
                + " function listOf(items) { var i = 0; return { atEnd: function () { return i >= items.length; }, moveNext: function () { i++; }, item: function () { return items[i]; } }; }"
                + " Enumerator = function (list) { return list; };"
                + " wmiFor = function () { return { ExecQuery: function (q) {"
                + "   if (q.indexOf('ParentProcessId = 7') < 0) { return listOf([aProcess('cmd', 7)]); }"
                + "   return listOf(ended.length ? [aProcess('robocopy', 8)] : []); } }; };"
                + " var n = stopAJob({ flag: 'C:/temp/dwjob1_2_3.done' });"
                + " return ended.join(' | ') + ' | ended=' + n; })()"));
    }

    [Fact]
    public void Stop_with_nothing_copying_does_nothing()
    {
        Assert.Equal("false", Ask("String(theCopyEnds({ files: null, running: null }))"));
        Assert.Equal("false", Ask("String(theCopyEnds(null))"));

        // Nothing found to end, as a job that had just finished.
        Assert.Equal(
            "0",
            Ask("(function () { wmiFor = function () { return { ExecQuery: function () { return { atEnd: function () { return true; } }; } }; };"
                + " Enumerator = function (list) { return list; };"
                + " return String(stopAJob({ flag: 'C:/temp/x.done' })); })()"));

        // And WMI not there at all.
        Assert.Equal("0", Ask("(function () { wmiFor = function () { throw new Error('no WMI'); }; return String(stopAJob({ flag: 'x' })); })()"));
    }

    [Fact]
    public void A_look_that_says_false_ends_the_waiting_and_after_is_never_called()
    {
        Assert.Equal(
            "looks=1 queued=0 after=no",
            Ask("(function () { var queue = [], looks = 0, called = 'no';"
                + " window = { setTimeout: function (go) { queue.push(go); } };"
                + " jobIsDone = function () { return false; };"
                + " waitForJob({ flag: 'x' }, function () { called = 'yes'; }, function () { looks++; return false; });"
                + " while (queue.length) { queue.shift()(); }"
                + " return 'looks=' + looks + ' queued=' + queue.length + ' after=' + called; })()"));

        // A look that says nothing, as every look did before, keeps waiting.
        Assert.Equal(
            "looks=3 after=yes",
            Ask("(function () { var queue = [], looks = 0, called = 'no', n = 0;"
                + " window = { setTimeout: function (go) { queue.push(go); } };"
                + " jobIsDone = function () { return ++n > 3; }; jobCode = function () { return 0; };"
                + " waitForJob({ flag: 'x' }, function () { called = 'yes'; }, function () { looks++; });"
                + " while (queue.length) { queue.shift()(); }"
                + " return 'looks=' + looks + ' after=' + called; })()"));
    }

    [Fact]
    public void The_page_has_Stop_while_a_disc_copies_and_ends_the_copy_when_it_closes()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Contains("<a class=\"btn\" id=\"stopTheCopy\" href=\"#\" onclick=\"stopTheCopy(); return false;\" style=\"display: none\">Stop</a>", page, StringComparison.Ordinal);
        Assert.Contains("var small = howTheSmallButtonStands(!!(restoring.copying && theSetsCopy), aSetIsBusyAsOne(), restoring.stopping, paused);", page, StringComparison.Ordinal);
        Assert.Contains("document.getElementById(\"stopTheCopy\").style.display = small.shown ? \"block\" : \"none\";", page, StringComparison.Ordinal);
        Assert.Contains("stop: function () {\r\n            return !!restoring.stopping;", page.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.Contains("window.onunload = theCopyGoesWithTheMenu;", page, StringComparison.Ordinal);

        int exit = page.IndexOf("function doExit() {", StringComparison.Ordinal);

        Assert.Contains("theCopyGoesWithTheMenu();", page[exit..page.IndexOf("window.close();", exit, StringComparison.Ordinal)], StringComparison.Ordinal);

        // And the line says it was stopped, until Install is pressed again.
        Assert.Contains("words = \"Stopped. \" + words;", page, StringComparison.Ordinal);
        Assert.Contains("function restoreGo() {\r\n    restoring.stopped = false;", page.Replace("\r\n", "\n", StringComparison.Ordinal).Replace("\n", "\r\n", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void Copies_a_game_off_a_disc_without_holding_on_to_the_thread()
    {
        // THE BAR HAS TO BE ABLE TO MOVE. FileSystemObject.CopyFile does not
        // come back until the file is there, so on a game that is one large
        // file the page could not repaint and Windows painted the menu with
        // the not-responding ghost. Watched on a real disc, 2026-11-05, 126 MB
        // in one file, case 7.
        //
        // So the same thing the set restore does: a detached job per file, and
        // what it says while it runs carries the two numbers the bar needs,
        // when this file started and the rate so far. Without those
        // restoreBarPercent has nothing to work from and the bar sits still
        // however often it is redrawn.
        string disc = Path.Combine(_folder, "a disc");
        string dest = Path.Combine(_folder, "copied off");
        Directory.CreateDirectory(Path.Combine(disc, "data"));
        File.WriteAllText(Path.Combine(disc, "TheGame.exe"), "12345");
        File.WriteAllText(Path.Combine(disc, "data", "things.pak"), "ABCDEFG");

        string went = Ask(WithFiles(
            "(function () { var out = []; var items = whatThereIsToCopy(f, " + AsJScript(disc) + ", []);"
            + " var heard = function (p) { if (p.copying) { out.push('says ' + p.copying + ' rate=' + (p.rate > 0) + ' started=' + (p.startedAt > 0)); } };"
            + " copyAGameOff({files: f, items: items, from: " + AsJScript(disc) + ", destination: " + AsJScript(dest) + ","
            + "   say: heard, after: function (bad, stuck) { out.push('bad=' + bad + ' stuck=' + stuck); }});"
            + " return out.join(' | '); })()"));

        Assert.Equal(
            "says 1 of 2 rate=true started=true | says 2 of 2 rate=true started=true | bad=0 stuck=0",
            went);

        Assert.Equal("12345", File.ReadAllText(Path.Combine(dest, "TheGame.exe")));
        Assert.Equal("ABCDEFG", File.ReadAllText(Path.Combine(dest, "data", "things.pak")));
    }

    [Fact]
    public void Leaves_the_copy_writable_so_the_game_can_save()
    {
        // THE WHOLE REASON THAT BUTTON EXISTS. The comment above whatToDoWith
        // says it: a game run off a disc cannot save, because the disc is read
        // only and the first thing it writes either fails or goes nowhere. So
        // the menu copies it onto the machine first.
        //
        // And the copy was read-only too, because every file on a CD is and
        // every way of copying one carries the attribute across. The game
        // still could not save over anything that came off the disc. Seen on a
        // real disc, 2026-11-05: all three files of the copy, read-only.
        string disc = Path.Combine(_folder, "read only disc");
        string dest = Path.Combine(_folder, "writable copy");
        Directory.CreateDirectory(Path.Combine(disc, "data"));
        File.WriteAllText(Path.Combine(disc, "TheGame.exe"), "12345");
        File.WriteAllText(Path.Combine(disc, "data", "save.dat"), "ABC");
        File.SetAttributes(Path.Combine(disc, "TheGame.exe"), FileAttributes.ReadOnly);
        File.SetAttributes(Path.Combine(disc, "data", "save.dat"), FileAttributes.ReadOnly);

        Assert.Equal("bad=0 stuck=0", Ask(WithFiles(
            "(function () { var said = ''; var items = whatThereIsToCopy(f, " + AsJScript(disc) + ", []);"
            + " copyAGameOff({files: f, items: items, from: " + AsJScript(disc) + ", destination: " + AsJScript(dest) + ","
            + "   say: function () {}, after: function (bad, stuck) { said = 'bad=' + bad + ' stuck=' + stuck; }});"
            + " return said; })()")));

        // The bytes arrived AND they can be written over, which is the half
        // that was missing.
        Assert.Equal("12345", File.ReadAllText(Path.Combine(dest, "TheGame.exe")));
        Assert.False(
            File.GetAttributes(Path.Combine(dest, "TheGame.exe")).HasFlag(FileAttributes.ReadOnly),
            "a game copied off a disc so that it can save has to be writable");
        Assert.False(
            File.GetAttributes(Path.Combine(dest, "data", "save.dat")).HasFlag(FileAttributes.ReadOnly),
            "and so does everything under it");

        // And the disc is left exactly as it was found.
        Assert.True(File.GetAttributes(Path.Combine(disc, "TheGame.exe")).HasFlag(FileAttributes.ReadOnly));
    }

    [Fact]
    public void Counts_a_file_that_would_not_copy_rather_than_claiming_it_did()
    {
        // A disc that stops being readable half way through is the ordinary
        // failure here, and the copy has to say which file it stopped on
        // rather than hand over a game with a hole in it. Simulated by naming
        // a file in the list that is not on the disc at all.
        string disc = Path.Combine(_folder, "a scratched disc");
        string dest = Path.Combine(_folder, "half a game");
        Directory.CreateDirectory(disc);
        File.WriteAllText(Path.Combine(disc, "TheGame.exe"), "12345");

        string went = Ask(WithFiles(
            "(function () { var said = '';"
            + " var items = [{from: " + AsJScript(Path.Combine(disc, "TheGame.exe")) + ", to: 'TheGame.exe', bytes: 5},"
            + "              {from: " + AsJScript(Path.Combine(disc, "gone.pak")) + ", to: 'gone.pak', bytes: 99}];"
            + " copyAGameOff({files: f, items: items, from: " + AsJScript(disc) + ", destination: " + AsJScript(dest) + ","
            + "   say: function () {}, after: function (bad, stuck) { said = 'bad=' + bad + ' stuck=' + stuck; }});"
            + " return said; })()"));

        Assert.Equal("bad=1 stuck=0", went);

        // The one that was there still arrived. A bad file is not a reason to
        // throw away the rest.
        Assert.Equal("12345", File.ReadAllText(Path.Combine(dest, "TheGame.exe")));
    }

    [Fact]
    public void Says_which_file_is_in_flight_so_the_bar_has_something_to_move_on()
    {
        // restoreBarPercent is what turns what the engine says into a number on
        // the screen, and it works off startedAt and rate. The copy off a
        // single disc used to pass a hardcoded nought where the seconds go, so
        // the estimate was written, tested, and switched off at the one call
        // site that needed it.
        Assert.Equal(
            "40",
            Ask("restoreBarPercent({done: 200, all: 1000, startedAt: 1000, rate: 100}, 3000)"));

        // Nothing in flight, so nothing is guessed on top.
        Assert.Equal(
            "20",
            Ask("restoreBarPercent({done: 200, all: 1000, startedAt: 0, rate: 100}, 3000)"));
    }
    [Fact]
    public void Leaves_the_pieces_alone_when_one_of_them_is_still_missing()
    {
        string dest = Path.Combine(_folder, "half");
        Directory.CreateDirectory(dest);
        File.WriteAllText(Path.Combine(dest, "big.bin.dwpart01"), "ABC");

        const string joins = "[{path: 'big.bin', sha256: 'e', bytes: 7, pieces: ['big.bin.dwpart01', 'big.bin.dwpart02']}]";

        string went = Ask(
            "(function () { var f = new ActiveXObject('Scripting.FileSystemObject'); var out = [];"
            + " joinThePieces({files: f, dir: " + AsJScript(dest) + ", joins: " + joins + ", say: function () {},"
            + "   after: function (failed) { out.push('failed=' + failed.length); }}); return out.join(' | '); })()");

        Assert.Equal("failed=0", went);
        Assert.True(File.Exists(Path.Combine(dest, "big.bin.dwpart01")));
        Assert.False(File.Exists(Path.Combine(dest, "big.bin")));
    }

    // ------------------------------------------------ a preview starts nothing

    [Fact]
    public void Starts_things_normally_on_a_real_disc()
    {
        // The default, because a disc is the ordinary case and a menu that
        // had to be told it was real would be one wrong line from inert.
        Assert.Equal("null", Ask("String(whyNothingRuns())"));
    }

    [Theory]
    [InlineData("startIt('C:\\somewhere\\setup.exe', '')")]
    [InlineData("openTheFolder('C:\\somewhere')")]
    public void Starts_nothing_at_all_once_it_is_told_it_is_a_preview(string pressing)
    {
        // A preview stages the menu, the artwork and the music and nothing
        // else, so every button points at a file that is not there. Pressing
        // one used to produce whatever Windows says about a missing path,
        // which reads as the disc being broken rather than as the preview
        // doing its job.
        string said = Ask("(thisIsAPreview(), String(" + pressing + "))");

        Assert.Contains("preview of the menu", said, StringComparison.Ordinal);
        Assert.Contains("has not been made yet", said, StringComparison.Ordinal);
    }

    [Fact]
    public void Says_it_is_a_preview_before_it_says_a_path_is_missing()
    {
        // Both are true of a preview, and only one of them is useful. "There
        // is nothing on this disc for that button to start" invites somebody
        // to go looking for what went wrong with their disc.
        string said = Ask("(thisIsAPreview(), String(startIt('', '')))");

        Assert.Contains("preview of the menu", said, StringComparison.Ordinal);
        Assert.DoesNotContain("nothing on this disc", said, StringComparison.Ordinal);
    }

    // ---------------------------------------- where the list and the corner are

    [Theory]
    [InlineData("{ listOn: 'left' }", "true")]
    [InlineData("{ listOn: 'Left' }", "true")]
    [InlineData("{ listOn: 'right' }", "false")]
    [InlineData("{ listOn: 'middle' }", "false")]
    [InlineData("{ listOn: '' }", "false")]
    [InlineData("{}", "false")]
    [InlineData("null", "false")]
    [InlineData("undefined", "false")]
    public void The_list_is_on_the_left_only_when_the_disc_says_that_word(string look, string answer)
    {
        // Every disc built before there was a choice has no look at all, and
        // has to be drawn as it always was.
        Assert.Equal(answer, Ask($"String(listIsOnTheLeft({look}))"));
    }

    [Theory]
    [InlineData("{ corner: 'bottom' }", "true")]
    [InlineData("{ corner: 'BOTTOM' }", "true")]
    [InlineData("{ corner: 'top' }", "false")]
    [InlineData("{ corner: 'sideways' }", "false")]
    [InlineData("{}", "false")]
    [InlineData("null", "false")]
    public void The_corner_is_the_bottom_one_only_when_the_disc_says_that_word(string look, string answer)
    {
        Assert.Equal(answer, Ask($"String(cornerIsAtTheBottom({look}))"));
    }

    [Theory]
    // The list on the right, as it comes: the two where they have always been.
    [InlineData("null", 0, 2, "16,16")]
    [InlineData("null", 1, 2, "52,16")]
    [InlineData("{ listOn: 'right', corner: 'top' }", 0, 1, "16,16")]
    // The list on the left: the row against the right edge, in the same order.
    [InlineData("{ listOn: 'left', corner: 'top' }", 0, 2, "678,16")]
    [InlineData("{ listOn: 'left', corner: 'top' }", 1, 2, "714,16")]
    [InlineData("{ listOn: 'left', corner: 'top' }", 0, 1, "714,16")]
    // The bottom corner, either side.
    [InlineData("{ listOn: 'right', corner: 'bottom' }", 0, 2, "16,434")]
    [InlineData("{ listOn: 'right', corner: 'bottom' }", 1, 2, "52,434")]
    [InlineData("{ listOn: 'left', corner: 'bottom' }", 0, 2, "678,434")]
    [InlineData("{ listOn: 'left', corner: 'bottom' }", 1, 2, "714,434")]
    // No frame, the list on the left and the row at the top: the row stops
    // short of the window's own cross, and comes down to its top. Anywhere
    // else the cross is not in its corner and nothing moves.
    [InlineData("{ listOn: 'left', corner: 'top', frame: 'none' }", 0, 2, "620,20")]
    [InlineData("{ listOn: 'left', corner: 'top', frame: 'none' }", 1, 2, "656,20")]
    [InlineData("{ listOn: 'left', corner: 'bottom', frame: 'none' }", 1, 2, "714,434")]
    [InlineData("{ listOn: 'right', corner: 'top', frame: 'none' }", 0, 2, "16,16")]
    [InlineData("{ listOn: 'left', corner: 'top', frame: 'window' }", 1, 2, "714,16")]
    public void A_corner_button_goes_where_the_look_puts_it(string look, int place, int howMany, string at)
    {
        Assert.Equal(
            at,
            Ask($"(function () {{ var at = whereACornerButtonGoes({look}, {place}, {howMany}); return at.left + ',' + at.top; }})()"));
    }

    [Theory]
    [InlineData("right", "top")]
    [InlineData("right", "bottom")]
    [InlineData("left", "top")]
    [InlineData("left", "bottom")]
    public void No_corner_button_is_ever_under_the_cross_of_a_menu_with_no_frame(string side, string corner)
    {
        // The cross: 6 from the right, 22 by 21 with a border of one, so 730
        // to 754 across and 23 down from where it sits. The dash that
        // minimises beside it, 702 to 726. Every box of a row of one to
        // five, with 6 between it and either at least, wherever they sit.
        int down = int.Parse(
            Ask($"howFarDownTheWindowsButtonsSit({{ listOn: '{side}', corner: '{corner}', frame: 'none' }})"),
            System.Globalization.CultureInfo.InvariantCulture);
        string row = Ask(
            "(function () { var all = [], n, i, at; for (n = 1; n <= 5; n++) { for (i = 0; i < n; i++) { "
            + $"at = whereACornerButtonGoes({{ listOn: '{side}', corner: '{corner}', frame: 'none' }}, i, n); "
            + "all.push(at.left + ',' + at.top); } } return all.join(';'); })()");

        foreach (string[] at in row.Split(';').Select(each => each.Split(',')))
        {
            int left = int.Parse(at[0], System.Globalization.CultureInfo.InvariantCulture);
            int top = int.Parse(at[1], System.Globalization.CultureInfo.InvariantCulture);
            bool meets = left < 754 + 6 && left + 30 > 702 - 6 && top < down + 23 + 6 && top + 30 > down - 6;

            Assert.False(meets, $"a box at {left},{top} is within 6 of the cross or the dash");
            Assert.InRange(left, 16, 760 - 16 - 30);
        }
    }

    [Fact]
    public void The_cross_the_row_keeps_clear_of_is_the_one_the_page_draws()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Contains("#shut { position: absolute; right: 6px; top: 6px; width: 22px; height: 21px;", page, StringComparison.Ordinal);
        Assert.Contains("border: 1px solid #27353B;", page[page.IndexOf("#shut {", StringComparison.Ordinal)..], StringComparison.Ordinal);
        Assert.Contains("#tuck { position: absolute; right: 34px; top: 6px; width: 22px; height: 21px;", page, StringComparison.Ordinal);

        // The line heights measured to centre each glyph at that height.
        Assert.Contains("line-height: 22px;", page[page.IndexOf("#shut {", StringComparison.Ordinal)..page.IndexOf("#shut:hover", StringComparison.Ordinal)], StringComparison.Ordinal);
        Assert.Contains("line-height: 18px;", page[page.IndexOf("#tuck {", StringComparison.Ordinal)..page.IndexOf("#tuck:hover", StringComparison.Ordinal)], StringComparison.Ordinal);

        // And the page moves both to where the script says.
        Assert.Contains("var down = howFarDownTheWindowsButtonsSit(DISC.look, DESIGN) + \"px\";", page, StringComparison.Ordinal);
        Assert.Contains("document.getElementById(\"shut\").style.top = down;", page, StringComparison.Ordinal);
        Assert.Contains("document.getElementById(\"tuck\").style.top = down;", page, StringComparison.Ordinal);
    }

    /// <summary>
    /// xniwo, discwright#98, 26 November 2026: with no frame and the small
    /// buttons in the top right, the cross and the dash sat higher than the
    /// row. The owner, 29 November 2026: level by their tops, the cross and
    /// the dash staying at 20 and the row coming down to meet them. Only
    /// there; everywhere else the row and the two are where they were.
    /// </summary>
    [Theory]
    [InlineData("{ listOn: 'left', corner: 'top', frame: 'none' }", "20")]
    [InlineData("{ listOn: 'left', corner: 'bottom', frame: 'none' }", "6")]
    [InlineData("{ listOn: 'right', corner: 'top', frame: 'none' }", "6")]
    [InlineData("{ listOn: 'right', corner: 'bottom', frame: 'none' }", "6")]
    public void The_cross_and_the_dash_sit_level_with_a_row_that_shares_their_corner(string look, string down)
    {
        Assert.Equal(down, Ask($"String(howFarDownTheWindowsButtonsSit({look}))"));

        if (down == "20")
        {
            // Every box of the row has its top where theirs is, 20 down.
            string tops = Ask($"(function () {{ var all = [], i; for (i = 0; i < 4; i++) {{ all.push(whereACornerButtonGoes({look}, i, 4).top); }} return all.join(','); }})()");
            Assert.Equal("20,20,20,20", tops);

            // And sixteen from the dash, so the two read as their own pair.
            string rowEnd = Ask($"(function () {{ var at = whereACornerButtonGoes({look}, 2, 3); return String(at.left + 30); }})()");
            Assert.Equal("686", rowEnd);
        }
    }

    [Fact]
    public void Minimising_puts_the_menu_out_of_sight_and_the_desktop_in_front()
    {
        // Since 2.0.6, the owner's request. A window with no frame has no
        // minimise of its own: measured, no system menu, no minimise box,
        // and Alt+Space does nothing. Moved off the screen with the desktop
        // in front, the menu's taskbar button is a button to press.
        Assert.Equal(
            "at -32000,-32000 | kept 120,80 | activated Program Manager",
            Ask("(function () { var said = [];"
                + " var win = { screenLeft: 120, screenTop: 80, moveTo: function (x, y) { said.push('at ' + x + ',' + y); } };"
                + " var shell = { AppActivate: function (title) { said.push('activated ' + title); return true; } };"
                + " tuckAway(win, shell);"
                + " return said[0] + ' | kept ' + win.tuckedAt.left + ',' + win.tuckedAt.top + ' | ' + said[1]; })()"));
    }

    [Fact]
    public void A_menu_put_away_comes_back_where_it_was_and_only_once()
    {
        Assert.Equal(
            "true at 120,80 | false",
            Ask("(function () { var said = [];"
                + " var win = { screenLeft: 120, screenTop: 80, moveTo: function (x, y) { said.push('at ' + x + ',' + y); } };"
                + " tuckAway(win, { AppActivate: function () { } }); said = [];"
                + " var first = bringBack(win); var at = said.join(' ');"
                + " var second = bringBack(win);"
                + " return first + ' ' + at + ' | ' + second + (said.length > 1 ? ' and moved again' : ''); })()"));

        // A window never put away is not moved when it comes to the front.
        Assert.Equal("false", Ask("String(bringBack({ moveTo: function () { throw new Error('moved'); } }))"));

        // And with no desktop to put in front, it is still put away.
        Assert.Equal(
            "at -32000,-32000",
            Ask("(function () { var said = []; tuckAway({ screenLeft: 1, screenTop: 2, moveTo: function (x, y) { said.push('at ' + x + ',' + y); } },"
                + " { AppActivate: function () { throw new Error('no desktop'); } }); return said.join(' '); })()"));
    }

    [Fact]
    public void The_page_offers_the_dash_beside_the_cross_and_brings_the_menu_back_when_it_is_in_front()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert.Contains("<div id=\"tuck\" style=\"display: none\" title=\"Minimise\"\n         onclick=\"tuckAway(window, new ActiveXObject('WScript.Shell')); return false;\">&#8211;</div>", page, StringComparison.Ordinal);

        int shows = page.IndexOf("function showTheWindowsOwnWayOut()", StringComparison.Ordinal);
        string showing = page[shows..page.IndexOf("\n}\n", shows, StringComparison.Ordinal)];

        // Only with no frame, which has nothing else to minimise with.
        Assert.Contains("if (!theWindowHasNoFrame(DISC.look)) {\n        return;", showing, StringComparison.Ordinal);
        Assert.Contains("document.getElementById(\"tuck\").style.display = \"block\";", showing, StringComparison.Ordinal);
        Assert.Contains("bringBack(window);", showing, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("right", "top")]
    [InlineData("right", "bottom")]
    [InlineData("left", "top")]
    [InlineData("left", "bottom")]
    public void A_row_of_five_is_inside_the_page_and_never_under_the_list(string side, string corner)
    {
        // Two today, and five once the disc's own manual, its extras and its
        // folder join them. The page is 760 by 480, the list is 240 of the
        // 760, and a box is 30 with its border.
        const string ask =
            "(function () {{ var all = [], i, at; for (i = 0; i < 5; i++) {{ "
            + "at = whereACornerButtonGoes({{ listOn: '{0}', corner: '{1}' }}, i, 5); "
            + "all.push(at.left + ',' + at.top); }} return all.join(';'); }})()";

        (int Left, int Top)[] row =
        [
            .. Ask(string.Format(System.Globalization.CultureInfo.InvariantCulture, ask, side, corner))
                .Split(';')
                .Select(each => each.Split(','))
                .Select(each => (
                    int.Parse(each[0], System.Globalization.CultureInfo.InvariantCulture),
                    int.Parse(each[1], System.Globalization.CultureInfo.InvariantCulture)))
        ];

        Assert.Equal(5, row.Length);

        foreach ((int left, int top) in row)
        {
            Assert.InRange(left, 16, 760 - 16 - 30);
            Assert.InRange(top, 16, 480 - 16 - 30);

            if (side == "right")
            {
                Assert.True(left + 30 <= 760 - 240, $"{left} is under a list on the right.");
            }
            else
            {
                Assert.True(left >= 240, $"{left} is under a list on the left.");
            }
        }

        // Left to right in the order they were given, and never touching.
        for (int next = 1; next < row.Length; next++)
        {
            Assert.Equal(36, row[next].Left - row[next - 1].Left);
        }
    }

    // --------------------------------------- the disc's own, as small buttons

    [Theory]
    [InlineData("{ discsOwn: 'small' }", "true")]
    [InlineData("{ discsOwn: 'SMALL' }", "true")]
    [InlineData("{ discsOwn: 'list' }", "false")]
    [InlineData("{ discsOwn: true }", "false")]
    [InlineData("{}", "false")]
    [InlineData("null", "false")]
    public void The_discs_own_are_small_buttons_only_when_the_disc_says_that_word(string look, string answer)
    {
        Assert.Equal(answer, Ask($"String(discsOwnAreSmallButtons({look}))"));
    }

    [Fact]
    public void A_games_screen_does_not_fall_back_to_the_discs_own_once_they_are_small_buttons()
    {
        const string small = "{ manual: 'Extras/disc.pdf', extras: 'Extras', look: { discsOwn: 'small' } }";
        const string inTheList = "{ manual: 'Extras/disc.pdf', extras: 'Extras', look: { discsOwn: 'list' } }";

        // The game's own is the game's own either way.
        Assert.Equal("[01 - A/Manual/a.pdf]", Ask($"'[' + theManualFor({{ manual: '01 - A/Manual/a.pdf' }}, {small}) + ']'"));
        Assert.Equal("[01 - A/Extras]", Ask($"'[' + theExtrasFor({{ extras: '01 - A/Extras' }}, {small}) + ']'"));

        // With none of its own it offers nothing, where it used to offer the disc's.
        Assert.Equal("[]", Ask($"'[' + theManualFor({{ manual: '' }}, {small}) + ']'"));
        Assert.Equal("[]", Ask($"'[' + theExtrasFor({{}}, {small}) + ']'"));
        Assert.Equal("[]", Ask($"'[' + theManualFor(null, {small}) + ']'"));

        // And in the list, as it comes, it still does.
        Assert.Equal("[Extras/disc.pdf]", Ask($"'[' + theManualFor({{ manual: '' }}, {inTheList}) + ']'"));
        Assert.Equal("[Extras]", Ask($"'[' + theExtrasFor({{}}, {inTheList}) + ']'"));
    }

    [Theory]
    // On the list of games, whenever the disc has the thing.
    [InlineData("{ discsOwn: 'small' }", "'Extras/disc.pdf'", 3, true, "true")]
    // On the one game's own screen of a disc of one, which is its main menu.
    [InlineData("{ discsOwn: 'small' }", "'Extras/disc.pdf'", 1, false, "true")]
    // Never on a game's screen of a disc of several.
    [InlineData("{ discsOwn: 'small' }", "'Extras/disc.pdf'", 2, false, "false")]
    [InlineData("{ discsOwn: 'small' }", "'Extras/disc.pdf'", 9, false, "false")]
    // Never for a thing the disc does not have.
    [InlineData("{ discsOwn: 'small' }", "''", 3, true, "false")]
    [InlineData("{ discsOwn: 'small' }", "null", 1, false, "false")]
    // And never when they are rows in the list.
    [InlineData("{ discsOwn: 'list' }", "'Extras/disc.pdf'", 3, true, "false")]
    [InlineData("null", "'Extras/disc.pdf'", 1, false, "false")]
    public void A_small_button_for_the_discs_own_is_on_the_main_menu_and_nowhere_else(
        string look, string where, int games, bool onTheList, string answer)
    {
        Assert.Equal(
            answer,
            Ask($"String(aSmallButtonForTheDiscsOwnShows({look}, {where}, {games}, {(onTheList ? "true" : "false")}))"));
    }

    [Theory]
    [InlineData("{ openTheDisc: true }", "true")]
    [InlineData("{ openTheDisc: false }", "false")]
    [InlineData("{ openTheDisc: 'true' }", "false")]
    [InlineData("{ openTheDisc: 1 }", "false")]
    [InlineData("{}", "false")]
    [InlineData("null", "false")]
    public void There_is_a_button_that_opens_the_disc_only_for_a_real_yes(string look, string answer)
    {
        Assert.Equal(answer, Ask($"String(thereIsAButtonThatOpensTheDisc({look}))"));
    }

    [Theory]
    [InlineData(@"E:", @"E:\")]
    [InlineData(@"E:\", @"E:\")]
    [InlineData(@"C:\out\disc", @"C:\out\disc\")]
    [InlineData(@"\\server\share\disc", @"\\server\share\disc\")]
    [InlineData("", "")]
    public void The_top_of_the_disc_always_has_its_backslash(string root, string top)
    {
        // A letter and a colon alone is wherever that drive was last left.
        Assert.Equal("[" + top + "]", Ask("'[' + theTopOfTheDisc(" + AsJScript(root) + ") + ']'"));
    }

    [Fact]
    public void Nothing_at_all_is_no_top_of_any_disc()
    {
        Assert.Equal("[]", Ask("'[' + theTopOfTheDisc(null) + theTopOfTheDisc(undefined) + ']'"));
    }

    // ------------------------------------------------- the main menu's heading

    [Theory]
    // Nothing asked for: what it has always been headed with.
    [InlineData("null", "'GOG GAMES'", "[GOG GAMES]")]
    [InlineData("{}", "'GOG GAMES'", "[GOG GAMES]")]
    [InlineData("{ heading: '', headingHidden: false }", "'GOG GAMES'", "[GOG GAMES]")]
    // Words of its own.
    [InlineData("{ heading: 'GOG Collection', headingHidden: false }", "'GOG GAMES'", "[GOG Collection]")]
    [InlineData("{ heading: 'GOG Collection' }", "''", "[GOG Collection]")]
    // Hidden, whatever else there is.
    [InlineData("{ heading: 'GOG Collection', headingHidden: true }", "'GOG GAMES'", "[]")]
    [InlineData("{ heading: '', headingHidden: true }", "'GOG GAMES'", "[]")]
    // Only a real yes hides it.
    [InlineData("{ heading: '', headingHidden: 'true' }", "'GOG GAMES'", "[GOG GAMES]")]
    [InlineData("{ headingHidden: 1 }", "'GOG GAMES'", "[GOG GAMES]")]
    // And nothing to fall back on is nothing, not the word undefined.
    [InlineData("null", "undefined", "[]")]
    [InlineData("{}", "null", "[]")]
    public void The_main_menu_is_headed_with_what_was_asked_or_what_it_always_was(
        string look, string otherwise, string says)
    {
        Assert.Equal(says, Ask($"'[' + theMainMenusHeading({look}, {otherwise}) + ']'"));
    }

    // ------------------------------------------------ the check, in a preview

    [Fact]
    public void A_disc_checks_and_a_preview_says_why_it_does_not()
    {
        Assert.Equal("null", Ask("String(whyNothingIsChecked())"));
        Assert.Equal(
            "This is a preview of the menu. There is nothing to check, because the disc has not been made yet.",
            Ask("(thisIsAPreview(), String(whyNothingIsChecked()))"));
    }

    [Theory]
    [InlineData("{ checksums: true }", "true")]
    [InlineData("{ checksums: false }", "false")]
    [InlineData("{ checksums: 'true' }", "false")]
    [InlineData("{ checksums: 1 }", "false")]
    [InlineData("{}", "false")]
    [InlineData("null", "false")]
    public void A_preview_shows_the_check_only_for_a_disc_made_with_a_list(string disc, string answer)
    {
        // Every preview written before the page was told has no word about
        // it, and shows none, as it always did.
        Assert.Equal(answer, Ask($"String(aPreviewShowsTheCheck({disc}))"));
    }

    // ------------------------------- the disc's manual and extras, one each

    [Theory]
    [InlineData("{ discsOwn: 'small' }", "'manual'", "true")]
    [InlineData("{ discsOwn: 'small' }", "'extras'", "true")]
    [InlineData("{ discsOwn: 'small' }", "undefined", "true")]
    [InlineData("{ discsOwn: 'manual' }", "'manual'", "true")]
    [InlineData("{ discsOwn: 'manual' }", "'extras'", "false")]
    [InlineData("{ discsOwn: 'MANUAL' }", "'manual'", "true")]
    [InlineData("{ discsOwn: 'extras' }", "'extras'", "true")]
    [InlineData("{ discsOwn: 'extras' }", "'manual'", "false")]
    // Asked with no name it is both or nothing, as every older disc says.
    [InlineData("{ discsOwn: 'manual' }", "undefined", "false")]
    [InlineData("{ discsOwn: 'list' }", "'manual'", "false")]
    [InlineData("{}", "'manual'", "false")]
    [InlineData("null", "'extras'", "false")]
    public void Each_of_the_discs_own_is_a_small_button_by_its_own_word(string look, string which, string answer) =>
        Assert.Equal(answer, Ask($"String(theDiscsOwnIsASmallButton({look}, {which}))"));

    [Theory]
    // Only the manual is a small button: a game with none of its own still
    // gets the disc's extras on its screen, and not the disc's manual.
    [InlineData("'manual'", "", "Extras")]
    [InlineData("'extras'", "Extras/manual.pdf", "")]
    [InlineData("'small'", "", "")]
    [InlineData("'list'", "Extras/manual.pdf", "Extras")]
    public void A_games_screen_falls_back_to_the_discs_only_for_the_one_still_in_the_list(
        string said, string manual, string extras)
    {
        string disc = "{ manual: 'Extras/manual.pdf', extras: 'Extras', look: { discsOwn: " + said + " } }";

        Assert.Equal(manual, Ask($"theManualFor({{ name: 'A' }}, {disc})"));
        Assert.Equal(extras, Ask($"theExtrasFor({{ name: 'A' }}, {disc})"));
    }

    [Theory]
    [InlineData("'manual'", "'manual'", "true")]
    [InlineData("'manual'", "'extras'", "false")]
    [InlineData("'extras'", "'extras'", "true")]
    [InlineData("'small'", "'manual'", "true")]
    [InlineData("'list'", "'manual'", "false")]
    public void A_small_button_shows_on_the_main_menu_only_for_the_one_that_was_ticked(
        string said, string which, string shows) =>
        Assert.Equal(
            shows,
            Ask($"String(aSmallButtonForTheDiscsOwnShows({{ discsOwn: {said} }}, 'Extras/x', 2, true, {which}))"));

    // ------------------------------------------- what an add-on's button says

    [Theory]
    [InlineData("metro exodus - sams story 3.0.8.39 (64bit) (62413)", "metro exodus - sams story")]
    [InlineData("sams story 3.0.8.39 (64bit) (62413)", "sams story")]
    [InlineData("the north isles 1.0 (80001)", "the north isles")]
    [InlineData("grim fandango soundtrack 2.0", "grim fandango soundtrack")]
    [InlineData("the witcher enhanced edition directors cut 1.5 (cs) gog 0.2 (77554)", "the witcher enhanced edition directors cut")]
    [InlineData("Expansion v1.2.3", "Expansion")]
    [InlineData("Original Soundtrack", "Original Soundtrack")]
    [InlineData("Better Textures Overhaul", "Better Textures Overhaul")]
    // A number that is part of the name, with no dot in it, stays.
    [InlineData("Fallout 2", "Fallout 2")]
    [InlineData("Soundtrack 2 (flac)", "Soundtrack 2")]
    [InlineData("Area 51", "Area 51")]
    // Never down to nothing.
    [InlineData("1.0 (5)", "1.0")]
    [InlineData("(64bit)", "(64bit)")]
    [InlineData("", "")]
    public void An_add_ons_name_loses_the_version_and_the_build_GOG_writes_after_it(string name, string says) =>
        Assert.Equal(says, Ask($"withoutItsVersion({AsJScript(name)})"));

    [Fact]
    public void The_real_discs_two_DLC_are_said_by_what_they_are()
    {
        Assert.Equal(
            "sams story|the two colonels",
            Ask("whatTheAddOnButtonsSay(['metro exodus - sams story 3.0.8.39 (64bit) (62413)', "
                + "'metro exodus - the two colonels 3.0.8.39 (64bit) (62413)'], 'Metro Exodus').join('|')"));
    }

    [Fact]
    public void Two_builds_of_one_DLC_on_one_disc_keep_their_versions_so_they_can_be_told_apart()
    {
        Assert.Equal(
            "sams story 1.0.8.39 (64bit) (62346)|sams story 3.0.8.39 (64bit) (62413)|the two colonels",
            Ask("whatTheAddOnButtonsSay(['metro exodus - sams story 1.0.8.39 (64bit) (62346)', "
                + "'metro exodus - sams story 3.0.8.39 (64bit) (62413)', "
                + "'metro exodus - the two colonels 3.0.8.39 (64bit) (62413)'], 'Metro Exodus').join('|')"));
    }

    [Fact]
    public void A_DLC_called_what_its_installer_calls_itself_is_said_without_the_games_name()
    {
        // Since 21 December 2026 a DLC is called what its installer reports,
        // "Metro Exodus - Sam's Story", where its file gave "sams story".
        Assert.Equal(
            "Sam's Story|The Two Colonels",
            Ask("whatTheAddOnButtonsSay([\"Metro Exodus - Sam's Story\", 'Metro Exodus - The Two Colonels'], 'Metro Exodus').join('|')"));
    }

    [Fact]
    public void No_add_ons_are_no_buttons()
    {
        Assert.Equal("0", Ask("String(whatTheAddOnButtonsSay([], 'Metro Exodus').length)"));
    }

    [Theory]
    [InlineData("true", "false", "true")]
    [InlineData("true", "true", "false")]
    [InlineData("false", "false", "false")]
    [InlineData("false", "true", "false")]
    public void An_add_on_starts_only_with_its_game_installed_and_no_other_installing(
        string installed, string oneIsRunning, string mayStart) =>
        Assert.Equal(mayStart, Ask($"String(anAddOnMayStart({installed}, {oneIsRunning}))"));

    [Fact]
    public void What_the_menu_says_when_an_add_ons_installer_closes_claims_no_more_than_it_knows()
    {
        // It cannot tell finished from cancelled.
        Assert.Equal("The installer for sams story has closed.", Ask("whatAnAddOnLeft('sams story')"));
    }

    [Theory]
    [InlineData("E:\\Add-ons\\setup_a_(1).exe", "setup_a_(1).exe")]
    [InlineData("E:/Add-ons/setup_a_(1).exe", "setup_a_(1).exe")]
    [InlineData("setup.exe", "setup.exe")]
    [InlineData("", "")]
    public void An_installer_is_watched_by_its_file_name_whichever_way_its_slashes_lean(string path, string file) =>
        Assert.Equal(file, Ask($"theFileOf({AsJScript(path)})"));

    // ----------------------------------------------- a menu with no frame

    [Theory]
    [InlineData("{ frame: 'none' }", "true")]
    [InlineData("{ frame: 'NONE' }", "true")]
    [InlineData("{ frame: 'window' }", "false")]
    [InlineData("{ frame: '' }", "false")]
    [InlineData("{ frame: true }", "false")]
    [InlineData("{}", "false")]
    [InlineData("null", "false")]
    [InlineData("undefined", "false")]
    public void Only_the_one_word_takes_the_frame_off(string look, string answer)
    {
        // A disc with no look, which is every disc built before this, keeps
        // the window it always had.
        Assert.Equal(answer, Ask($"String(theWindowHasNoFrame({look}))"));
    }

    [Theory]
    [InlineData("{ frame: 'none' }", "40")]
    [InlineData("{ frame: 'none', listOn: 'right' }", "40")]
    [InlineData("{ frame: 'none', listOn: 'left' }", "28")]
    [InlineData("{ frame: 'window' }", "28")]
    [InlineData("{ listOn: 'left' }", "28")]
    [InlineData("{}", "28")]
    [InlineData("null", "28")]
    public void The_list_starts_lower_only_under_the_cross_of_a_menu_with_no_frame(string look, string pixels)
    {
        // The cross ends 28 pixels down, where the first button began. The
        // owner's screenshot, 20 November 2026: one game, no frame, no
        // heading, and the cross on the corner of Play.
        Assert.Equal(pixels, Ask($"String(howFarDownTheListStarts({look}))"));
    }

    [Fact]
    public void Under_the_cross_the_list_starts_clear_of_it()
    {
        // The cross is 6 down and 20 tall with a line of 1 round it, which
        // the page's style says and this reads from it, so moving the cross
        // without moving the list fails here.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        System.Text.RegularExpressions.Match cross = System.Text.RegularExpressions.Regex.Match(
            page, @"#shut \{ position: absolute; right: 6px; top: (\d+)px; width: 22px; height: (\d+)px;");

        Assert.True(cross.Success, "The cross's own rule was not found in the page.");

        int ends = int.Parse(cross.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)
            + int.Parse(cross.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)
            + 2;
        int starts = int.Parse(Ask("String(howFarDownTheListStarts({ frame: 'none' }))"), System.Globalization.CultureInfo.InvariantCulture);

        Assert.True(starts >= ends + 8, $"The list starts {starts} down and the cross ends {ends} down.");
    }

    [Theory]
    [InlineData("{ x: 100, y: 100, left: 10, top: 20 }", 100, 100, "10,20")]
    [InlineData("{ x: 100, y: 100, left: 10, top: 20 }", 130, 90, "40,10")]
    [InlineData("{ x: 100, y: 100, left: 10, top: 20 }", 0, 0, "-90,-80")]
    [InlineData("{ x: 0.5, y: 0.5, left: 10, top: 20 }", 1, 2, "11,22")]
    public void A_dragged_window_goes_as_far_as_the_pointer_went(string held, int x, int y, string lands)
    {
        // As far from where it was as the pointer is from where it took
        // hold, in whole pixels. Off the left of the screen is allowed: it
        // is where a second monitor is.
        Assert.Equal(lands, Ask($"(function () {{ var to = whereADragLeavesTheWindow({held}, {x}, {y}); return to.left + ',' + to.top; }})()"));
    }

    [Theory]
    [InlineData("{ tagName: 'A' }", "true")]
    [InlineData("{ tagName: 'a', className: '' }", "true")]
    [InlineData("{ tagName: 'DIV', className: 'btn' }", "true")]
    [InlineData("{ tagName: 'DIV', className: 'btn next dead' }", "true")]
    [InlineData("{ tagName: 'DIV', className: 'corner wing' }", "true")]
    [InlineData("{ tagName: 'DIV', id: 'shut' }", "true")]
    [InlineData("{ tagName: 'DIV', id: 'tuck' }", "true")]
    [InlineData("{ tagName: 'SPAN', parentNode: { tagName: 'A' } }", "true")]
    [InlineData("{ tagName: 'SPAN', parentNode: { tagName: 'DIV', parentNode: { tagName: 'DIV', className: 'corner' } } }", "true")]
    [InlineData("{ tagName: 'DIV', id: 'stage' }", "false")]
    [InlineData("{ tagName: 'DIV', id: 'panel', parentNode: { tagName: 'DIV', id: 'stage' } }", "false")]
    [InlineData("{ tagName: 'H1', className: 'cornerstone' }", "false")]
    [InlineData("{ tagName: 'P', className: 'hint' }", "false")]
    [InlineData("null", "false")]
    public void A_drag_never_starts_on_something_that_is_pressed_for_its_own_sake(string node, string answer)
    {
        // A drag that started on a button would move the window and then
        // press the button, or press nothing.
        Assert.Equal(answer, Ask($"String(isSomethingToPress({node}))"));
    }

    [Fact]
    public void A_script_that_never_returns_fails_its_test_and_does_not_hold_the_run()
    {
        // The harness itself. An endless loop is stopped and said, in
        // seconds: it held a run for fifty minutes before it was.
        string job = Path.Combine(_folder, "forever.js");
        File.WriteAllText(job, "while (true) { }");

        ProcessStartInfo how = new()
        {
            FileName = "cscript.exe",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        how.ArgumentList.Add("//nologo");
        how.ArgumentList.Add(job);

        using Process running = Process.Start(how)!;
        Stopwatch waited = Stopwatch.StartNew();

        Xunit.Sdk.FailException stopped = Assert.Throws<Xunit.Sdk.FailException>(
            () => WaitingForAScript.WhatItSaid(running, 2_000));

        Assert.Contains("still running after 2 seconds and was stopped", stopped.Message, StringComparison.Ordinal);
        Assert.True(waited.Elapsed < TimeSpan.FromSeconds(20), $"It waited {waited.Elapsed.TotalSeconds:0} seconds.");
        Assert.True(running.HasExited, "The script host was left running.");
    }

    [Fact]
    public void A_page_whose_parents_go_round_in_a_circle_does_not_hang_the_menu()
    {
        Assert.Equal(
            "false",
            Ask("(function () { var a = { tagName: 'DIV' }; var b = { tagName: 'DIV', parentNode: a }; a.parentNode = b; return String(isSomethingToPress(a)); })()"));
    }

    // ------------------------------- a list's scrollbar, on a menu with no frame

    /// <summary>
    /// A list 200 wide from 20 across, with a border of one pixel and a bar
    /// of 17: it shows 181, so its bar is from 202 to its edge at 220. And
    /// the same list with nothing to scroll, a row inside the first, and
    /// things that are no list at all.
    /// </summary>
    private const string Lists =
        "var list = { clientWidth: 181, clientLeft: 1, getBoundingClientRect: function () { return { left: 20, right: 220 }; } };"
        + "var still = { clientWidth: 198, clientLeft: 1, getBoundingClientRect: function () { return { left: 20, right: 220 }; } };"
        + "var row = { clientWidth: 160, clientLeft: 1, parentNode: list, getBoundingClientRect: function () { return { left: 21, right: 183 }; } };"
        + "var words = { clientWidth: 0, getBoundingClientRect: function () { return { left: 30, right: 90 }; } };"
        + "var gone = { clientWidth: 181, clientLeft: 1, getBoundingClientRect: function () { throw new Error('not on the page'); } };"
        + "var bare = { clientWidth: 181 };"
        + "var round = { clientWidth: 100, getBoundingClientRect: function () { return { left: 0, right: 100 }; } };"
        + "round.parentNode = { clientWidth: 100, parentNode: round, getBoundingClientRect: function () { return { left: 0, right: 100 }; } };";

    [Theory]
    [InlineData("list", 210, "true")]
    [InlineData("list", 202, "true")]
    [InlineData("list", 220, "true")]
    [InlineData("list", 201, "false")]
    [InlineData("list", 100, "false")]
    [InlineData("list", 221, "false")]
    [InlineData("still", 219, "false")]
    [InlineData("row", 210, "true")]
    [InlineData("row", 100, "false")]
    [InlineData("words", 60, "false")]
    [InlineData("gone", 210, "false")]
    [InlineData("bare", 210, "false")]
    [InlineData("round", 50, "false")]
    [InlineData("null", 210, "false")]
    public void A_press_on_a_lists_scrollbar_is_told_from_a_press_on_the_picture(string pressed, int across, string answer)
    {
        // xniwo, discwright#98, 23 November 2026: a menu with no frame is
        // moved by its picture, and it took a press on the list's scrollbar
        // for a press on the picture. The list would not scroll, and
        // dragging the bar's thumb dragged the window.
        Assert.Equal(answer, Ask($"(function () {{ {Lists} return String(isOnAScrollBar({pressed}, {across})); }})()"));
    }

    [Fact]
    public void The_menu_asks_before_it_takes_hold_of_the_window()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        int takes = page.IndexOf("function takeHoldOfTheWindow()", StringComparison.Ordinal);
        int holds = page.IndexOf("held = {", takes, StringComparison.Ordinal);

        Assert.True(takes >= 0 && holds > takes);
        Assert.Contains("isOnAScrollBar(pressed, e.clientX, DRAWN_AT)", page[takes..holds], StringComparison.Ordinal);
        Assert.Contains("isSomethingToPress(pressed)", page[takes..holds], StringComparison.Ordinal);

        // What was pressed, through a picture drawn on top to what is under it.
        Assert.Contains("var pressed = e && DESIGNED ? throughAPictureOnTop(e.srcElement, e.clientX, e.clientY) : e && e.srcElement;", page[takes..holds], StringComparison.Ordinal);
    }

    // ------------------------------------------ what a small button wears

    [Theory]
    [InlineData("''", "corner")]
    [InlineData("null", "corner")]
    [InlineData("undefined", "corner")]
    [InlineData("'busy'", "corner busy")]
    [InlineData("'dead'", "corner dead")]
    [InlineData("'off'", "corner off")]
    public void A_small_button_always_wears_the_rule_that_makes_it_one(string how, string wears)
    {
        // Without it the button has no box and no place: on a real disc the
        // check landed bare in the top left corner the first time it
        // finished.
        Assert.Equal(wears, Ask($"whatASmallButtonWears({how})"));
    }

    private string Ask(string expression, bool withoutGetObject = false)
    {
        (string output, int exitCode) = Run(expression, withoutGetObject);

        Assert.True(exitCode == 0, $"cscript failed for `{expression}`:\n{output}");

        return output.Trim();
    }

    private (string Output, int ExitCode) Run(string expression, bool withoutGetObject = false)
    {
        string job = Path.Combine(_folder, "ask.wsf");

        File.WriteAllText(
            job,
            "<job>\n"
            // Taking it away before menu.js loads is the whole point: this is
            // the engine the disc really gets, and cscript's own GetObject
            // would otherwise hide a call that cannot work there.
            + (withoutGetObject
                ? "  <script language=\"JScript\">GetObject = undefined;</script>\n"
                : string.Empty)
            + "  <script language=\"JScript\" src=\"menu.js\" />\n"
            + "  <script language=\"JScript\">\n"
            + "    WScript.Echo(" + expression + ");\n"
            + "  </script>\n"
            + "</job>\n",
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

        return (output, running.ExitCode);
    }

    // ------------------------------------------- checking the disc itself

    [Fact]
    public void Reads_the_list_the_builder_actually_writes()
    {
        // The C# writer and the JScript reader agreeing on the same bytes,
        // the same proof the set file has.
        string list = Path.Combine(_folder, "checksums.sha256");

        File.WriteAllText(list, ChecksumList.For("A GAME",
        [
            new ChecksumEntry(@"GAME 1\setup.exe", new string('a', 64), 3),
            new ChecksumEntry("readme.txt", new string('b', 64), 5)
        ]));

        string asked = Ask(WithFiles(
            "(function (s) { return s.rows.length + '|' + s.declared + '|' + s.rows[0].path + '|' + s.rows[0].hash.length; })"
            + "(sumsFrom(f.OpenTextFile(" + AsJScript(list) + ", 1).ReadAll()))"));

        Assert.Equal("2|2|GAME 1/setup.exe|64", asked);
    }

    [Fact]
    public void Trusts_no_list_that_disagrees_with_its_own_count()
    {
        // A list that has lost its tail verifies the files it still mentions
        // and reports every one of them right, which is the single way a
        // checksum list can lie to you. The count is there to be checked.
        string said = Ask(
            "sumsTrouble({rows: [1, 2], declared: 3})");

        Assert.Contains("says it covers 3 files and lists 2", said, StringComparison.Ordinal);
        Assert.Contains("damaged", said, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("sumsTrouble({rows: [1, 2], declared: 2})")]
    [InlineData("sumsTrouble({rows: [1], declared: -1})")]
    public void Relies_on_a_list_that_adds_up(string call)
    {
        Assert.Equal(string.Empty, Ask(call));
    }

    [Fact]
    public void Says_there_is_nothing_to_check_against_when_the_list_is_empty()
    {
        Assert.Contains(
            "nothing to check against",
            Ask("sumsTrouble({rows: [], declared: -1})"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Pulls_the_hash_out_of_what_certutil_prints()
    {
        // certutil frames the hash with a headline and a sign off, and the
        // hash itself is the one line with no spaces in it.
        string asked = Ask(
            "hashOutOf('SHA256 hash of file x:\\r\\n' + new Array(65).join('a')"
            + " + '\\r\\nCertUtil: -hashfile command completed successfully.')");

        Assert.Equal(new string('a', 64), asked);
    }

    [Fact]
    public void Takes_an_error_from_certutil_as_no_hash_at_all()
    {
        Assert.Equal(
            string.Empty,
            Ask("hashOutOf('CertUtil: -hashfile command FAILED: 0x80070002')"));
    }

    // xniwo, discwright#98, 12 December 2026: certutil refuses an empty file,
    // so a perfect disc with an empty note.txt on it said the note was wrong.
    [Theory]
    [InlineData("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", "true")]
    [InlineData("E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855", "true")]
    [InlineData("2d711642b726b04401627ca9fbac32f5c8530fb1903cc4db02258717921a4881", "false")]
    public void An_empty_file_is_right_when_the_list_says_it_was_empty_without_certutil(string listed, string expected)
    {
        // What certutil really prints for an empty file, measured: it is not
        // asked, and what it would have said must not matter.
        Assert.Equal(
            expected,
            Ask($"String(aFileIsAsBurned('{listed}', 0, 'CertUtil: -hashfile command FAILED: 0x800703ee (WIN32: 1006 ERROR_FILE_INVALID)'))"));
    }

    [Theory]
    [InlineData("2d711642b726b04401627ca9fbac32f5c8530fb1903cc4db02258717921a4881", "true")]
    [InlineData("0000000000000000000000000000000000000000000000000000000000000000", "false")]
    public void A_file_with_something_in_it_is_right_when_certutil_gives_the_listed_hash(string listed, string expected)
    {
        Assert.Equal(
            expected,
            Ask($"String(aFileIsAsBurned('{listed}', 1, 'SHA256 hash of one.txt:\\r\\n2d711642b726b04401627ca9fbac32f5c8530fb1903cc4db02258717921a4881\\r\\nCertUtil: -hashfile command completed successfully.'))"));
    }

    [Fact]
    public void A_file_certutil_could_not_read_is_wrong_even_when_the_list_says_it_was_empty()
    {
        // Only a file that is empty now is taken on the list's word: one
        // that has something in it but would not hash is still wrong.
        Assert.Equal(
            "false",
            Ask("String(aFileIsAsBurned('e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855', 12, 'CertUtil: -hashfile command FAILED: 0x80070002'))"));
    }

    [Fact]
    public void The_check_never_hands_an_empty_file_to_certutil()
    {
        // The walk itself needs a disc, so this reads it: the empty file is
        // settled before any job is started.
        string script = File.ReadAllText(TheMenusFiles.AsBuilt("menu.js"));
        int empty = script.IndexOf("if (here[at].bytes === 0) {", StringComparison.Ordinal);
        int certutil = script.IndexOf("startAJob(\"certutil -hashfile", StringComparison.Ordinal);

        Assert.True(empty > 0 && certutil > empty, "The check should settle an empty file before it starts certutil.");
    }

    [Fact]
    public void Says_how_far_through_the_disc_the_check_is_and_which_file_it_is_on()
    {
        // Minutes of a still window is how somebody decides it has hung.
        Assert.Equal(
            "Checking the disc, 87%: file 3 of 9 against what was burned.",
            Ask("checkStep(3, 9, 87)"));
    }

    [Fact]
    public void The_check_moves_inside_one_long_file()
    {
        // The owner's 2026-11-10 night: "file 39 of 39" sat still for
        // minutes on a 600 MB piece. 100 MB done in 10 s is 10 MB/s, so 30 s
        // into a 600 MB file is another 300 MB of 1 GB: 40%, then 60% at 50 s.
        string at30 = Ask("checkPercent(104857600, 1048576000, 10485760, 10000, 40000)");
        string at50 = Ask("checkPercent(104857600, 1048576000, 10485760, 10000, 60000)");

        Assert.Equal("40", at30);
        Assert.Equal("60", at50);
    }

    [Fact]
    public void Waiting_on_a_job_says_something_on_every_look_that_finds_it_running()
    {
        // What moves the check's percentage inside one long file. A window
        // stood in, so the wait queues its next look rather than sleeping.
        string asked = Ask(
            "(function () {"
            + " var looks = []; var heard = 0;"
            + " window = { setTimeout: function (fn, ms) { looks.push(ms); } };"
            + " waitForJob({ flag: 'C:\\\\no such folder\\\\never.done' }, function () { }, function () { heard++; });"
            + " window = undefined;"
            + " return heard + '|' + looks.length;"
            + " }())");

        Assert.Equal("1|1", asked);
    }

    [Fact]
    public void The_check_guesses_before_any_file_has_finished_and_never_says_100()
    {
        // Nothing done yet: the usual 8x guess, 1.2 MB a second.
        Assert.Equal("10", Ask("checkPercent(0, 12288000, rateFrom([], startingRateFor(12288000)), 0, 1000)"));

        // Long past the end of the estimate, it still is not finished.
        Assert.Equal("99", Ask("checkPercent(100, 1000, 100, 1000, 999999)"));
    }

    [Fact]
    public void The_check_is_not_slowed_to_nothing_by_small_files_read_while_the_drive_spins_up()
    {
        // The owner's Dead Space set: a few small files first, read while
        // the drive woke, then two big ones that sat at 0% until they were
        // done. 60 KB in a second and a half is 40 KB a second, and at that
        // rate a minute into a 4 GB disc is nothing. Not counted, it is the
        // DVD guess instead: a minute is 332 MB, 8%.
        Assert.Equal(
            "8",
            Ask("checkPercent(60000, 4000000000, rateFrom([{bytes: 60000, seconds: 1.5}], startingRateFor(4000000000)), 0, 60000)"));

        // What it said before: the small file's rate, and nothing moving.
        Assert.Equal("0", Ask("checkPercent(60000, 4000000000, 60000 / 1.5, 0, 60000)"));
    }

    [Fact]
    public void Times_only_files_big_enough_to_say_something_about_the_drive()
    {
        // Small and slow is the drive spinning up, not the drive's speed.
        Assert.Equal("1228800", Ask("rateFrom([{bytes: 60000, seconds: 1.5}, {bytes: 16777215, seconds: 4}], 1228800)"));

        // 16 MB and more counts.
        Assert.Equal("4194304", Ask("rateFrom([{bytes: 60000, seconds: 1.5}, {bytes: 16777216, seconds: 4}], 1228800)"));
    }

    [Fact]
    public void Guesses_a_DVD_faster_than_a_CD()
    {
        // A full CD-R is about 703 MB; more than 900 MB is a DVD, read at a
        // guess of 4x DVD rather than 8x CD.
        Assert.Equal("1228800", Ask("startingRateFor(737280000)"));
        Assert.Equal("5540000", Ask("startingRateFor(4700000000)"));
    }

    [Fact]
    public void The_copy_bar_is_exact_once_it_is_known_how_much_has_been_read()
    {
        // Half of a 500 byte file read, with nothing done before it, of 1000.
        Assert.Equal("25", Ask("restoreBarPercent({done: 0, all: 1000, startedAt: 5000, rate: 1, read: 250, bytes: 500}, 5000)"));

        // The clock plays no part once it is known.
        Assert.Equal("25", Ask("restoreBarPercent({done: 0, all: 1000, startedAt: 5000, rate: 1, read: 250, bytes: 500}, 99000)"));

        // Reading more than the file holds counts as the file, and the end is
        // still not 100.
        Assert.Equal("70", Ask("restoreBarPercent({done: 200, all: 1000, read: 900, bytes: 500}, 0)"));
        Assert.Equal("99", Ask("restoreBarPercent({done: 500, all: 1000, read: 500, bytes: 500}, 0)"));

        // Not known is the estimate, as before.
        Assert.Equal("50", Ask("restoreBarPercent({done: 0, all: 1000, startedAt: 5000, rate: 100, read: -1}, 10000)"));
        Assert.Equal("50", Ask("restoreBarPercent({done: 0, all: 1000, startedAt: 5000, rate: 100}, 10000)"));
    }

    [Fact]
    public void Asks_how_much_has_been_read_every_other_look_and_says_it_when_it_is_known()
    {
        string asked = Ask(
            "(function () {"
            + " var said = []; var asks = 0; var answer = -1;"
            + " bytesReadSoFar = function (job, program) { asks++; return program === 'robocopy.exe' ? answer : -9; };"
            + " var look = howMuchHasBeenRead({ flag: 'x' }, { copying: '1 of 2', done: 10, all: 1000, startedAt: 7, rate: 5 }, 500,"
            + "   function (p) { said.push(p.copying + '/' + p.done + '/' + p.all + '/' + p.startedAt + '/' + p.rate + '/' + p.read + '/' + p.bytes); });"
            + " look(); look();"
            + " answer = 300; look(); look();"
            + " return asks + '|' + said.join(',');"
            + "}())");

        // Asked on the second and fourth looks; the first answer was not
        // known, so only the second was said.
        Assert.Equal("2|1 of 2/10/1000/7/5/300/500", asked);
    }

    [Fact]
    public void Cannot_tell_how_much_a_job_has_read_when_there_is_no_such_job()
    {
        // The menu's own engine, without GetObject. Nothing found is -1, and
        // the copy goes on estimating.
        Assert.Equal(
            "-1",
            Ask("bytesReadSoFar({ flag: 'C:' + BACKSLASH + 'no such' + BACKSLASH + 'dwjob0_never.done' }, 'robocopy.exe')", withoutGetObject: true));
    }

    [Fact]
    public void Both_copies_watch_what_is_read_and_the_check_times_only_files_worth_timing()
    {
        // The parts that only run with a window: waitForJob looks in on a job
        // only when there is a page to keep alive, which a test under cscript
        // is not. So the wiring is read off the script itself.
        string script = File.ReadAllText(TheMenusFiles.AsBuilt("menu.js"));

        foreach (string copy in new[] { "function copyAGameOff(", "function copyTheSetDisc(" })
        {
            string body = FunctionIn(script, copy);

            Assert.Contains("howMuchHasBeenRead(job, saying,", body, StringComparison.Ordinal);
            Assert.Contains("rateFrom(state.samples, startingRateFor(state.all))", body, StringComparison.Ordinal);
        }

        string check = FunctionIn(script, "function checkTheDisc(");
        Assert.Contains("rateFrom(samples, startingRateFor(all))", check, StringComparison.Ordinal);
        Assert.Contains("samples.push(", check, StringComparison.Ordinal);
    }

    private static string FunctionIn(string script, string opening)
    {
        int start = script.IndexOf(opening, StringComparison.Ordinal);
        Assert.True(start >= 0, opening + " is not in menu.js");

        // To the next function at the left margin, which is where the next
        // one starts in this file.
        int end = script.IndexOf("\nfunction ", start + opening.Length, StringComparison.Ordinal);

        return end < 0 ? script[start..] : script[start..end];
    }

    [Fact]
    public void A_look_at_the_disc_finds_the_set_file_through_a_job()
    {
        string disc = Path.Combine(_folder, "a disc");
        Directory.CreateDirectory(disc);
        File.WriteAllText(Path.Combine(disc, "Disc set.txt"), "DISC 2 OF 3\r\nsomething else\r\n");

        string asked = Ask(
            "(function () {"
            + " var look = lookAtTheDisc('" + disc.Replace("\\", "\\\\", StringComparison.Ordinal) + "');"
            + " var copy = look.copy;"
            + " var text = ''; waitForJob(look.job, function () { text = whatTheLookFound(look); });"
            + " var fso = new ActiveXObject('Scripting.FileSystemObject');"
            + " return text.split(String.fromCharCode(13)).join('').split(String.fromCharCode(10)).join('|')"
            + "   + '#' + fso.FileExists(copy) + '#' + fso.FileExists(look.job.flag);"
            + "}())");

        // The text as the disc holds it, and nothing left behind.
        Assert.Equal("DISC 2 OF 3|something else|#false#false", asked);
    }

    [Fact]
    public void A_look_at_a_disc_with_no_set_file_finds_nothing()
    {
        string disc = Path.Combine(_folder, "an empty disc");
        Directory.CreateDirectory(disc);

        string asked = Ask(
            "(function () {"
            + " var look = lookAtTheDisc('" + disc.Replace("\\", "\\\\", StringComparison.Ordinal) + "');"
            + " var text = 'unset'; waitForJob(look.job, function () { text = whatTheLookFound(look); });"
            + " return '[' + text + ']';"
            + "}())");

        Assert.Equal("[]", asked);
    }

    [Fact]
    public void A_look_hands_back_at_once_however_long_the_drive_takes()
    {
        // A share that does not exist takes Windows seconds to give up on,
        // which is a fair stand in for a disc spinning up. The look is
        // started and handed back straight away; the job is what waits.
        string asked = Ask(
            "(function () {"
            + " var began = (new Date()).getTime();"
            + " var look = lookAtTheDisc(BACKSLASH + BACKSLASH + 'dw-no-such-host-" + Guid.NewGuid().ToString("N")[..8] + "' + BACKSLASH + 'disc');"
            + " var handedBack = (new Date()).getTime() - began;"
            + " var text = 'unset'; waitForJob(look.job, function () { text = whatTheLookFound(look); });"
            + " return (handedBack < 1000 ? 'at once' : 'took ' + handedBack) + '|[' + text + ']';"
            + "}())");

        Assert.Equal("at once|[]", asked);
    }

    [Fact]
    public void The_page_never_reads_the_disc_itself_while_it_waits_for_the_next_one()
    {
        // The read that froze the menu at the swap on the owner's laptop.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        int start = page.IndexOf("function checkForTheNextDisc()", StringComparison.Ordinal);
        Assert.True(start >= 0, "checkForTheNextDisc is not in the template");
        string body = page[start..page.IndexOf("\nfunction ", start + 10, StringComparison.Ordinal)];

        Assert.Contains("lookAtTheDisc(theSetsHome())", body, StringComparison.Ordinal);
        Assert.Contains("jobIsDone(restoring.looking.job)", body, StringComparison.Ordinal);
        Assert.Contains("whatTheLookFound(restoring.looking)", body, StringComparison.Ordinal);
        Assert.DoesNotContain("readTheSetFile", body, StringComparison.Ordinal);
    }

    [Fact]
    public void The_list_of_games_gets_the_room_above_Exit_and_never_less_than_one_game()
    {
        // A 480 panel with 28 of padding at the bottom, the list starting
        // 80 down under its heading and hint, and Exit taking 47 under it.
        Assert.Equal("325", Ask("chooserListRoom(480, 28, 80, 47)"));

        // A heading wrapped so far that nothing is left still leaves one
        // game's worth, to scroll through.
        Assert.Equal("47", Ask("chooserListRoom(480, 28, 400, 47)"));
    }

    [Theory]
    [InlineData(60, "50")]
    [InlineData(66, "66")]
    [InlineData(81, "66")]
    [InlineData(82, "82")]
    [InlineData(200, "194")]
    [InlineData(20, "50")]
    [InlineData(0, "50")]
    [InlineData(-40, "50")]
    public void The_line_under_the_screen_shows_whole_lines_and_two_at_least(int room, string height)
    {
        // Found measuring every look of the menu in the real mshta, 24
        // November 2026: a box of whatever height was left cut its last line
        // through the middle. 18 above the first line, 16 a line.
        Assert.Equal(height, Ask($"String(aBoxOfWholeLines({room}, 18, 16))"));
    }

    // The bar over the line, 23 December 2026: left out, the box ended 22 pixels short and cut
    // its one line of words through the middle on a panel made for two buttons.
    [Theory]
    [InlineData("false", 0, "18", "50")]
    [InlineData("false", 4, "40", "72")]
    [InlineData("false", 12, "48", "80")]
    [InlineData("true", 0, "0", "32")]
    [InlineData("true", 4, "16", "48")]
    public void The_bar_over_the_line_is_counted_before_its_whole_lines(string inItsPlace, int barHigh, string over, string height)
    {
        Assert.Equal(over, Ask($"String(whatStandsOverTheLine({inItsPlace}, {barHigh}))"));
        Assert.Equal(height, Ask($"String(aBoxOfWholeLines(34, whatStandsOverTheLine({inItsPlace}, {barHigh}), 16))"));
    }

    // Nine games, two showing: a step of 46 is a button of 38 and its gap of 8,
    // the list shows 84 and holds 414, so it scrolls as far as 330, seven
    // whole steps and the gap under the last button.
    [Theory]
    [InlineData(0, 46, 330, 1, "46")]      // a notch on: the next button whole at the top
    [InlineData(46, 46, 330, -1, "0")]     // and back
    [InlineData(0, 46, 330, -1, "0")]      // nothing before the first
    [InlineData(0, 46, 330, 3, "138")]     // three notches in one turn, three buttons
    [InlineData(276, 46, 330, 1, "330")]   // the last step goes to the end, not to 8 pixels short of it
    [InlineData(330, 46, 330, -1, "276")]  // and back from the end is one whole button
    [InlineData(330, 46, 330, 1, "330")]   // nothing after the end
    [InlineData(20, 46, 330, 1, "46")]     // scrolled part of the way by something else: on from the nearer button
    [InlineData(30, 46, 330, 1, "92")]
    [InlineData(0, 0, 330, 1, "0")]        // nothing measured, nothing moved
    [InlineData(10, 46, 0, 1, "0")]
    public void A_notch_of_the_wheel_moves_a_list_one_whole_button(int at, int step, int most, int notches, string to)
    {
        // 11 December 2026, nine games under The Witcher: a notch moved the
        // list 12 and then 24 pixels and left two halves of buttons showing.
        Assert.Equal(to, Ask($"String(whereTheWheelLeavesAList({at}, {step}, {most}, {notches}))"));
    }

    [Fact]
    public void The_wheel_anywhere_over_a_list_turns_it_and_not_only_over_its_buttons()
    {
        // 11 December 2026, nine games under Iron City's border: the wheel
        // over a button scrolled the list and the wheel in the gap between two
        // went to the border underneath and scrolled nothing.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string start = page[page.IndexOf("function start() {", StringComparison.Ordinal)..];
        string turning = page[page.IndexOf("function theWheelTurnedAList(e) {", StringComparison.Ordinal)..];
        turning = turning[..turning.IndexOf("\n}", StringComparison.Ordinal)];

        Assert.Contains("document.onmousewheel = function () { return !theWheelChangedTheSize(window.event) && !theWheelTurnedAList(window.event); };", start, StringComparison.Ordinal);
        Assert.Contains("e.clientX < box.left || e.clientX >= box.right || e.clientY < box.top || e.clientY >= box.bottom", turning, StringComparison.Ordinal);
        Assert.Contains("list.scrollTop = whereTheWheelLeavesAList(", turning, StringComparison.Ordinal);
        Assert.Contains("if (!e || e.ctrlKey) {", turning, StringComparison.Ordinal);

        // Every list that can scroll is one it turns, and each is on the page.
        foreach (string id in new[] { "gameList", "addOns", "underAll" })
        {
            Assert.Contains($"\"{id}\"", page[page.IndexOf("var THE_LISTS_THAT_SCROLL", StringComparison.Ordinal)..][..120], StringComparison.Ordinal);
            Assert.Contains($"id=\"{id}\"", page, StringComparison.Ordinal);
        }
    }

    // A list at 500,100 that is 218 wide and 320 tall, with a bar 17 wide, as
    // the plain menu's list of nine games measured on the test machine.
    private const string AListsBox = "{ left: 500, top: 100, right: 718, bottom: 420 }";

    [Theory]
    [InlineData(710, 405, 17, "1")]   // the arrow at the foot of the bar
    [InlineData(701, 419, 17, "1")]   // its corner
    [InlineData(710, 103, 17, "-1")]  // the arrow at its head
    [InlineData(710, 116, 17, "-1")]
    [InlineData(710, 117, 17, "0")]   // the track below it, which pages
    [InlineData(710, 250, 17, "0")]   // the thumb or the track: a drag, not a press of an arrow
    [InlineData(710, 402, 17, "0")]   // just above the foot's arrow
    [InlineData(700, 405, 17, "0")]   // the button beside the bar, not the bar
    [InlineData(718, 405, 17, "0")]   // past the list
    [InlineData(710, 420, 17, "0")]   // under it
    [InlineData(710, 405, 0, "0")]    // a list with no bar has no arrows
    public void A_press_is_on_an_arrow_of_a_lists_bar_only_where_the_arrow_is(int x, int y, int bar, string way)
    {
        Assert.Equal(way, Ask($"String(whichArrowIsPressed({x}, {y}, {AListsBox}, {bar}))"));
    }

    [Fact]
    public void A_press_of_an_arrow_moves_a_list_one_whole_button_as_the_wheel_does()
    {
        // 13 December 2026, nine games on the plain menu: each press of the
        // bar's arrow moved the list 40 pixels, its buttons 47 apart, and a
        // press the list refused still scrolled it. So the step is let happen
        // and finished from where the last one left it.
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);
        string start = page[page.IndexOf("function start() {", StringComparison.Ordinal)..];

        Assert.Contains("theArrowsTurnTheListsAButtonAPress();", start, StringComparison.Ordinal);

        string wiring = Function(page, "function theArrowsTurnTheListsAButtonAPress() {");
        Assert.Contains("for (i = 0; i < THE_LISTS_THAT_SCROLL.length; i++) {", wiring, StringComparison.Ordinal);
        Assert.Contains("list.onmousedown = (function (it) { return function () { anArrowOfAListWasPressed(it); }; }(list));", wiring, StringComparison.Ordinal);
        Assert.Contains("list.onscroll = (function (it) { return function () { aListScrolled(it); }; }(list));", wiring, StringComparison.Ordinal);

        string pressed = Function(page, "function anArrowOfAListWasPressed(list) {");
        Assert.Contains("whichArrowIsPressed(e.clientX, e.clientY, list.getBoundingClientRect(), (list.offsetWidth - list.clientWidth) * DRAWN_AT)", pressed, StringComparison.Ordinal);
        Assert.Contains("anArrowHeld = way === 0 ? null :", pressed, StringComparison.Ordinal);

        // Only the press it was told of, only while its steps keep coming,
        // never its own setting, and from where it last left the list.
        string scrolled = Function(page, "function aListScrolled(list) {");
        Assert.Contains("if (!held || held.list !== list || now > held.until) {", scrolled, StringComparison.Ordinal);
        Assert.Contains("if (list.scrollTop === held.at) {", scrolled, StringComparison.Ordinal);
        Assert.Contains("to = whereTheWheelLeavesAList(held.at, theStepOfAList(list), list.scrollHeight - list.clientHeight, held.way);", scrolled, StringComparison.Ordinal);
        Assert.Contains("held.until = now + AN_ARROW_IS_HELD_FOR;", scrolled, StringComparison.Ordinal);

        // And nothing else on the page answers a list's press or scroll.
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, @"\.onscroll\s*="));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(page, @"list\.onmousedown\s*="));
    }

    [Fact]
    public void An_arrow_held_is_a_press_until_its_steps_stop_coming()
    {
        // Windows repeated a held arrow on the test machine well inside this,
        // and no mouseup ever came from the bar to say it was let go.
        Assert.Equal("800", Ask("String(AN_ARROW_IS_HELD_FOR)"));
    }

    private static string Function(string page, string opening)
    {
        string from = page[page.IndexOf(opening, StringComparison.Ordinal)..];
        return from[..from.IndexOf("\n}", StringComparison.Ordinal)];
    }

    [Theory]
    [InlineData(68, 38, 8, "38")]     // the stone design, 7 December 2026: one and a half games
    [InlineData(84, 38, 8, "84")]     // exactly two
    [InlineData(83, 38, 8, "38")]     // one pixel short of two is one
    [InlineData(203, 38, 9, "179")]   // a plain menu of eight games above a manual, extras and Exit: four
    [InlineData(47, 36, 8, "36")]     // the least the room is ever said to be
    [InlineData(47, 64, 30, "64")]    // the tallest button a design may ask for still shows whole
    [InlineData(0, 38, 9, "38")]
    [InlineData(206, 38, 0, "190")]   // buttons with no gap between them
    public void A_list_cut_short_ends_on_a_whole_button(int room, int button, int gap, string height)
    {
        Assert.Equal(height, Ask($"String(aListOfWholeButtons({room}, {button}, {gap}))"));
    }

    [Theory]
    [InlineData(68, 38, 8, 16, "16")]   // the stone design: sixteen short of a second game, and it gets them
    [InlineData(67, 38, 8, 16, "0")]    // seventeen short, and the foot is left alone
    [InlineData(84, 38, 8, 16, "0")]    // whole already, and a third is far off
    [InlineData(80, 38, 8, 16, "4")]    // only what it is short by, never the whole sixteen
    [InlineData(203, 38, 9, 16, "0")]   // the plain menu: a fifth game is twenty-three away
    [InlineData(68, 38, 8, 0, "0")]     // nothing to lend
    [InlineData(68, 38, 8, -5, "0")]
    [InlineData(30, 38, 8, 16, "8")]    // not even one fits, and the foot makes it one
    public void The_foot_of_the_panel_lends_a_list_what_one_more_whole_button_is_short_by(int room, int button, int gap, int most, string lent)
    {
        Assert.Equal(lent, Ask($"String(whatTheFootLends({room}, {button}, {gap}, {most}))"));
    }

    [Theory]
    [InlineData(68, 68, 16, "16")]
    [InlineData(47, 34, 16, "3")]     // the scroll design: thirteen over already
    [InlineData(47, 20, 16, "0")]
    [InlineData(47, -100, 16, "0")]
    public void The_foot_lends_less_when_the_list_already_stands_in_it(int room, int real, int most, string left)
    {
        Assert.Equal(left, Ask($"String(theFootHasToLend({room}, {real}, {most}))"));
    }

    [Theory]
    [InlineData("true", 22, "17", "22 5")]          // a panel: the whole of the room beside its buttons, and five between them and the bar
    [InlineData("false", 22, "17", "0 0")]          // a list that shows all it holds has no bar and reaches nowhere
    [InlineData("true", 17, "17", "17 0")]          // room for a bar and nothing over
    [InlineData("true", 16, "17", "0 0")]           // no room for one, so it stays inside the list as it always was
    [InlineData("true", 0, "17", "0 0")]
    [InlineData("true", -5, "17", "0 0")]
    [InlineData("true", 22, "18", "22 4")]          // a bar a pixel wider, on a screen that enlarges everything: the gap gives it up, not the buttons
    [InlineData("true", 22, "22", "22 0")]
    [InlineData("true", 22, "23", "0 0")]           // wider than the room there is
    [InlineData("true", 22, "0", "22 5")]           // not measured: seventeen
    [InlineData("true", 22, "undefined", "22 5")]
    [InlineData("true", 22, "0 / 0", "22 5")]       // a page that cannot say how wide its list is
    public void A_lists_scrollbar_stands_beside_its_buttons_when_there_is_room_for_it(string scrolls, int beside, string bar, string stands)
    {
        // The owner, 7 December 2026: "maybe users will want all button to be
        // the same size and scroolbar near it". Inside the list the bar took
        // 17 pixels off every game's button and none off Manual and Exit.
        Assert.Equal(stands, Ask($"(function () {{ var s = whereAListsBarStands({scrolls}, {beside}, {bar}); return s.reach + ' ' + s.gap; }})()"));
    }

    [Theory]
    [InlineData(132, 124, 8, "false")]   // the scroll design with three games: all three show, and only the last gap is cut off
    [InlineData(176, 124, 8, "true")]    // a fourth game under them
    [InlineData(133, 124, 8, "true")]    // one pixel of a button counts
    [InlineData(423, 179, 9, "true")]    // the plain menu with nine games, showing four
    [InlineData(188, 179, 9, "false")]   // the plain menu with four, all showing
    [InlineData(114, 114, 0, "false")]   // buttons with no gap between them, all showing
    [InlineData(152, 114, 0, "true")]
    public void A_list_showing_every_button_has_nothing_more_to_show(int holds, int shows, int gap, string more)
    {
        Assert.Equal(more, Ask($"String(aListHasMoreToShow({holds}, {shows}, {gap}))"));
    }

    [Fact]
    public void The_room_beside_the_buttons_is_the_panels_own_padding_and_a_bar_is_seventeen()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        // The two numbers the rule is given are measured things: what the
        // panel's style keeps either side, and what a bar takes in an HTA.
        Assert.Equal("22 17", Ask("BESIDE_THE_BUTTONS + ' ' + A_LISTS_BAR_IS"));
        Assert.Contains("padding: 28px 22px; box-sizing: border-box; }", page, StringComparison.Ordinal);

        // What tells a press on a bar from a press on the picture measures
        // the same seventeen from the list's right edge, wherever that is.
        Assert.Contains("Number(at.right) - whereItStarts >= 12", File.ReadAllText(TheMenusFiles.AsBuilt("menu.js")), StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_stands_a_lists_bar_only_when_it_is_cut_short_and_takes_it_away_first()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));
        int fits = page.IndexOf("function fitAboveWhatIsBelow(", StringComparison.Ordinal);
        int says = page.IndexOf("function standTheBarOf(", StringComparison.Ordinal);
        string fitting = page[fits..says];

        // Taken away before anything is measured, so a screen drawn after
        // one with a longer list is not left reaching into the margin.
        int away = fitting.IndexOf("standTheBarOf(list, false);", StringComparison.Ordinal);
        int measured = fitting.IndexOf("real = panel - 28", StringComparison.Ordinal);
        int cut = fitting.IndexOf("if (list.scrollHeight > room) {", StringComparison.Ordinal);
        int stood = fitting.IndexOf("standTheBarOf(list, true);", StringComparison.Ordinal);

        // And a list that shows every button whole gets no bar at all: it
        // is told not to scroll, and that is taken back first as well.
        int back = fitting.IndexOf("list.style.overflowY = \"\";", StringComparison.Ordinal);
        int asked = fitting.IndexOf("if (aListHasMoreToShow(holds, whole, theGapUnderAButtonHere())) {", StringComparison.Ordinal);
        int still = fitting.IndexOf("list.style.overflowY = \"hidden\";", StringComparison.Ordinal);

        Assert.True(back > 0 && back < measured, "a list told not to scroll is not let scroll again before it is measured");
        Assert.True(asked > cut && stood > asked && still > stood, "the bar is stood without asking whether there is more to show");
        Assert.True(away > 0 && away < measured, "the bar is not taken away before the list is measured");

        // The bar's width is the page's to measure, while the bar is still
        // inside the list.
        Assert.Contains("whereAListsBarStands(scrolls, BESIDE_THE_BUTTONS, scrolls ? list.offsetWidth - list.clientWidth : 0);", page, StringComparison.Ordinal);
        Assert.True(stood > cut && cut > measured, "the bar is not stood only where the list is cut short");
        Assert.Equal(stood, fitting.LastIndexOf("standTheBarOf(list, true);", StringComparison.Ordinal));
    }

    [Fact]
    public void The_page_cuts_a_list_to_whole_buttons_and_lends_it_the_foot()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        Assert.Contains("lent = whatTheFootLends(room, button, theGapUnderAButtonHere(), theFootHasToLend(room, real, 16));", page, StringComparison.Ordinal);
        Assert.Contains("whole = aListOfWholeButtons(room + lent, button, theGapUnderAButtonHere());", page, StringComparison.Ordinal);
        Assert.Contains("list.style.height = whole + \"px\";", page, StringComparison.Ordinal);

        // The line under the screen keeps its room: what the list was lent
        // is added back before it is measured.
        Assert.Contains("room = panel - 28 + lent - under.offsetTop;", page, StringComparison.Ordinal);
        Assert.DoesNotContain("list.style.height = room + \"px\";", page, StringComparison.Ordinal);
    }

    // ------------------------------------------- what was typed, as typed

    [Theory]
    [InlineData("{}", "none")]
    [InlineData("null", "none")]
    [InlineData("{ names: 'listed' }", "none")]
    [InlineData("{ names: 'capitals' }", "uppercase")]
    [InlineData("{ names: 'small' }", "lowercase")]
    // Written by aGamesNameAsWritten, which no style can do.
    [InlineData("{ names: 'first' }", "none")]
    // Only the word itself: a file somebody edited does not switch it on.
    [InlineData("{ names: 'CAPITALS' }", "none")]
    [InlineData("{ names: true }", "none")]
    public void A_games_name_is_written_as_the_list_has_it_unless_the_look_asks_for_other_letters(string look, string written)
    {
        // xniwo, 20 December 2026: the list said "Doom" and the menu said
        // DOOM, and typing "Doom" could not change it, because a name typed
        // the same as the one it came with counted as not typed. The owner,
        // 21 December: the menu shows a game's name as the list shows it,
        // and capitals are a tick in the look.
        Assert.Equal(written, Ask($"howAGamesNameIsWritten({look})"));
    }

    [Theory]
    // All in one kind of letter: written anew.
    [InlineData("doom", "Doom")]
    [InlineData("DOOM", "Doom")]
    [InlineData("the witcher 3: wild hunt", "The Witcher 3: Wild Hunt")]
    [InlineData("HEART OF DARKNESS", "Heart of Darkness")]
    [InlineData("half-life 2: the lost coast", "Half-Life 2: The Lost Coast")]
    [InlineData("quake - the offering", "Quake - The Offering")]
    [InlineData("DUKE NUKEM II", "Duke Nukem II")]
    [InlineData("final fantasy xiv", "Final Fantasy XIV")]
    [InlineData("ys viii: lacrimosa", "Ys VIII: Lacrimosa")]
    [InlineData("WORMS 3D", "Worms 3D")]
    [InlineData("s.t.a.l.k.e.r.: clear sky", "S.T.A.L.K.E.R.: Clear Sky")]
    [InlineData("mr. driller", "Mr. Driller")]
    [InlineData("assassin's creed", "Assassin's Creed")]
    [InlineData("(the) 'best' of", "(The) 'Best' of")]
    [InlineData("the 3rd birthday", "The 3rd Birthday")]
    // With both kinds: only what begins a word.
    [InlineData("BioShock infinite", "BioShock Infinite")]
    [InlineData("DOOM Eternal", "DOOM Eternal")]
    [InlineData("the Lord of the Rings", "The Lord of the Rings")]
    [InlineData("Co-op mode: the return", "Co-op Mode: The Return")]
    // Spaces, figures and nothing at all.
    [InlineData("two  spaces", "Two  Spaces")]
    [InlineData("quake -  the offering", "Quake -  The Offering")]
    [InlineData("1979", "1979")]
    [InlineData("", "")]
    public void A_name_has_its_words_begun_with_capitals_when_the_look_asks(string name, string written)
    {
        // xniwo, discwright#98, 20 December 2026: "mixed case (first word a
        // capital)", for a long list.
        Assert.Equal("[" + written + "]", Ask("'[' + aGamesNameAsWritten({ names: 'first' }, \"" + name + "\") + ']'"));

        // And in any other letters the text itself is left alone.
        Assert.Equal("[" + name + "]", Ask("'[' + aGamesNameAsWritten({ names: 'small' }, \"" + name + "\") + ']'"));
        Assert.Equal("[" + name + "]", Ask("'[' + aGamesNameAsWritten(null, \"" + name + "\") + ']'"));
    }

    [Fact]
    public void Accented_letters_are_capitals_too_and_a_name_that_is_none_is_empty()
    {
        Assert.Equal("true", Ask("String(aGamesNameAsWritten({ names: 'first' }, '\\u00e9toile') === '\\u00c9toile')"));
        Assert.Equal("[]", Ask("'[' + aGamesNameAsWritten({ names: 'first' }, null) + ']'"));
    }

    [Theory]
    // A heading somebody typed, as they typed it, whatever else is so.
    [InlineData("{ heading: 'My Shelf' }", "false", "none")]
    [InlineData("{ heading: 'My Shelf', names: 'capitals' }", "true", "none")]
    // A game's name standing in for it, on a disc of one: as a game's name is.
    [InlineData("{}", "true", "none")]
    [InlineData("{ names: 'capitals' }", "true", "uppercase")]
    [InlineData("{ heading: 'My Shelf', headingHidden: true, names: 'capitals' }", "true", "uppercase")]
    // The disc's own name over a list of games: the menu's capitals, as ever.
    [InlineData("{}", "false", "")]
    [InlineData("{ names: 'capitals' }", "false", "")]
    [InlineData("null", "undefined", "")]
    public void A_heading_is_written_as_typed_or_as_the_name_that_stands_in_for_it(string look, string isAGamesName, string written)
    {
        Assert.Equal("[" + written + "]", Ask($"'[' + howAHeadingIsWritten({look}, {isAGamesName}) + ']'"));
    }

    [Theory]
    [InlineData("{ heading: 'My Shelf' }", "true")]
    [InlineData("{ heading: 'My Shelf', headingHidden: true }", "false")]
    [InlineData("{ heading: '' }", "false")]
    [InlineData("{ heading: null }", "false")]
    [InlineData("{}", "false")]
    [InlineData("null", "false")]
    public void A_heading_was_typed_when_one_was_asked_for_and_shows(string look, string typed)
    {
        Assert.Equal(typed, Ask($"String(theHeadingWasTyped({look}))"));
    }

    [Theory]
    [InlineData("'Install'", "{ Install: 'Begin' }", "true")]
    [InlineData("'Install disc 1 of 2'", "{ Install: 'Begin' }", "true")]
    [InlineData("'Exit'", "{ Install: 'Begin' }", "false")]
    [InlineData("'Install'", "null", "false")]
    [InlineData("'Install'", "{ Install: '' }", "false")]
    [InlineData("null", "{ Install: 'Begin' }", "false")]
    public void A_buttons_words_were_chosen_when_they_are_not_the_menus_own(string says, string words, string chosen)
    {
        Assert.Equal(chosen, Ask($"String(theWordsWereChosen({says}, {words}))"));
    }

    [Fact]
    public void What_was_typed_is_left_as_typed_and_the_rest_in_the_menus_capitals()
    {
        Assert.Equal("none", Ask("asItWasTyped(true)"));
        Assert.Equal("[]", Ask("'[' + asItWasTyped(false) + ']'"));
        Assert.Equal("[]", Ask("'[' + asItWasTyped(undefined) + ']'"));

        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template")).Replace("\r\n", "\n", StringComparison.Ordinal);

        // Capitals are still how the page writes a heading and a button.
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Count(page, "text-transform: uppercase"));

        // A game on the list, over its own screen, and over a set's install page.
        Assert.Contains("        var row = document.getElementById(\"gameRow\" + listed[j].game);", page, StringComparison.Ordinal);
        Assert.Contains("        row.style.textTransform = howAGamesNameIsWritten(DISC.look);", page, StringComparison.Ordinal);
        Assert.Contains("document.getElementById(\"gameName\").style.textTransform = howAGamesNameIsWritten(DISC.look);", page, StringComparison.Ordinal);
        Assert.Contains("headTheMainMenu(\"gameName\", game.name, true);", page, StringComparison.Ordinal);
        Assert.Contains("headTheMainMenu(\"gameName\", DISC.games[0].name, true);", page, StringComparison.Ordinal);
        Assert.Contains("document.getElementById(\"whereName\").style.textTransform = howAGamesNameIsWritten(DISC.look);", page, StringComparison.Ordinal);
        Assert.Contains("DISC.games.length > 1 ? howAGamesNameIsWritten(DISC.look) : \"\";", page, StringComparison.Ordinal);

        // The install page of a set, headed with a game only where there are several.
        Assert.Contains("var name = DISC.games.length > 1 ? aGamesNameAsWritten(DISC.look, theNameOnTheSet()) : theNameOnTheSet();", page, StringComparison.Ordinal);

        // Whether a name was typed is no longer asked of anything.
        Assert.DoesNotContain("aGamesNameWasTyped", page, StringComparison.Ordinal);
        Assert.DoesNotContain("aGamesNameWasTyped", File.ReadAllText(TheMenusFiles.AsBuilt("menu.js")), StringComparison.Ordinal);

        // The heading, and every button whose words can be chosen.
        Assert.Contains("heading.style.textTransform = howAHeadingIsWritten(DISC.look, otherwiseIsAGamesName);", page, StringComparison.Ordinal);
        Assert.Contains("button.style.textTransform = asItWasTyped(theWordsWereChosen(says, DESIGN ? DESIGN.words : null));", page, StringComparison.Ordinal);
        Assert.Contains("button.style.textTransform = asItWasTyped(theWordsWereChosen(THE_BUTTONS_OWN_WORDS[id], words));", page, StringComparison.Ordinal);
        Assert.Contains("button.style.textTransform = asItWasTyped(theWordsWereChosen(own, words));", page, StringComparison.Ordinal);
    }

    [Fact]
    public void The_page_gives_the_line_a_box_of_whole_lines()
    {
        string page = File.ReadAllText(TheMenusFiles.AsBuilt("menu.hta.template"));

        // No gap over the first line of one that was given a place of its own.
        Assert.Contains("over = whatStandsOverTheLine(!!whereTheLineIs(), document.getElementById(\"restoreBar\").offsetHeight || 0);", page, StringComparison.Ordinal);
        Assert.Contains("under.style.height = aBoxOfWholeLines(room, over, 16) + \"px\";", page, StringComparison.Ordinal);

        // And the two numbers are the line's own: its margin above and its
        // line's height.
        Assert.Contains("#stillWanted { margin-top: 18px; font-size: 11px; line-height: 16px;", page, StringComparison.Ordinal);
    }

    [Fact]
    public void Watches_a_real_robocopy_read_its_file()
    {
        // The whole way, on this machine: a job started the way the menu
        // starts one, the program found through its cmd, and its bytes read
        // counted by Windows, in the engine the disc gets. Slowed with an
        // inter-packet gap so there is a copy to watch.
        string from = Path.Combine(_folder, "from");
        string to = Path.Combine(_folder, "to");
        Directory.CreateDirectory(from);

        byte[] chunk = new byte[1 << 20];
        new Random(7).NextBytes(chunk);

        using (FileStream big = File.Create(Path.Combine(from, "big.bin")))
        {
            for (int i = 0; i < 32; i++)
            {
                big.Write(chunk);
            }
        }

        string Js(string path) => path.Replace("\\", "\\\\", StringComparison.Ordinal);

        string asked = Ask(
            "(function () {"
            + " var job = startAJob('robocopy \"" + Js(from) + "\" \"" + Js(to) + "\" big.bin /IPG:10 /R:1 /W:1 /NJH /NJS');"
            + " var most = -1; var until = (new Date()).getTime() + 15000;"
            + " while (!jobIsDone(job) && (new Date()).getTime() < until) {"
            + "   var read = bytesReadSoFar(job, 'robocopy.exe');"
            + "   if (read > most) { most = read; }"
            + "   WScript.Sleep(200);"
            + " }"
            + " var finished = false; waitForJob(job, function (code) { finished = code < 8; });"
            + " return (most > 0 ? 'seen' : 'NOT SEEN ' + most) + '|' + (most <= 33554432 ? 'within' : 'MORE ' + most) + '|' + finished;"
            + "}())",
            withoutGetObject: true);

        Assert.Equal("seen|within|true", asked);
        Assert.Equal(32L << 20, new FileInfo(Path.Combine(to, "big.bin")).Length);
    }

    [Fact]
    public void Gives_a_clean_disc_a_clean_verdict()
    {
        Assert.Equal(
            "4 files checked. Every one of them is byte for byte what was burned.",
            Ask("checkVerdict(4, [])"));
    }

    [Fact]
    public void Names_every_file_that_let_the_disc_down()
    {
        string asked = Ask(
            "checkVerdict(4, ['bad.txt', 'gone.txt']).split('\\n').join('|')");

        Assert.StartsWith("2 of 4 files on this disc are wrong or missing:", asked, StringComparison.Ordinal);
        Assert.Contains("|bad.txt|gone.txt|", asked, StringComparison.Ordinal);
        Assert.Contains("scratched or was burned badly", asked, StringComparison.Ordinal);
    }

    [Fact]
    public void Checks_real_files_with_real_hashes_and_names_what_is_wrong()
    {
        // The whole loop against a real folder: real files, the list the
        // builder writes, and the hashing done by the same certutil the disc
        // will meet. One file is good, one is in a folder, one does not match
        // its line, and one is not there at all.
        string disc = Path.Combine(_folder, "disc");
        Directory.CreateDirectory(Path.Combine(disc, "DATA"));
        File.WriteAllText(Path.Combine(disc, "good.txt"), "12345");
        File.WriteAllText(Path.Combine(disc, "DATA", "also good.txt"), "abc");
        File.WriteAllText(Path.Combine(disc, "bad.txt"), "not what the list says");

        File.WriteAllText(Path.Combine(disc, "checksums.sha256"), ChecksumList.For("A GAME",
        [
            new ChecksumEntry("good.txt", Sha256Of("12345"), 5),
            new ChecksumEntry(@"DATA\also good.txt", Sha256Of("abc"), 3),
            new ChecksumEntry("bad.txt", Sha256Of("12345"), 22),
            new ChecksumEntry("gone.txt", Sha256Of("x"), 1)
        ]));

        string asked = Ask(WithFiles(
            "(function () {"
            + " var sums = sumsFrom(f.OpenTextFile(" + AsJScript(Path.Combine(disc, "checksums.sha256")) + ", 1).ReadAll());"
            + " var steps = []; var verdict = '';"
            + " checkTheDisc(" + AsJScript(disc) + ", sums, function (w) { steps.push(w); }, function (v) { verdict = v; });"
            + " return steps.length + '|' + steps[0] + '|' + verdict.split('\\n').join('~');"
            + " }())"));

        string[] parts = asked.Split('|');

        // Three files are there to hash; the fourth is missing and never
        // reaches certutil.
        Assert.Equal("3", parts[0]);
        Assert.Matches(@"^Checking the disc, \d{1,2}%: file 1 of 3 against what was burned\.$", parts[1]);
        Assert.StartsWith("2 of 4 files on this disc are wrong or missing:", parts[2], StringComparison.Ordinal);
        Assert.Contains("bad.txt", parts[2], StringComparison.Ordinal);
        Assert.Contains("gone.txt", parts[2], StringComparison.Ordinal);
        Assert.DoesNotContain("good.txt", parts[2], StringComparison.Ordinal);
    }

    private static string Sha256Of(string text) =>
        Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(Encoding.ASCII.GetBytes(text)))
            .ToLowerInvariant();

    /// <summary>
    /// menu.js as the build joined it from its parts, which is the file a disc
    /// gets: see <see cref="TheMenusFiles"/>.
    /// </summary>
    private static string MenuScriptInTheSourceTree() => TheMenusFiles.AsBuilt("menu.js");
}
