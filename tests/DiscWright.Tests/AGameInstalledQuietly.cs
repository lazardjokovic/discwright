using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// What the menu decides when it installs a game without GOG's window: the
/// command, where the game goes, whether it fits, how far it has got, and what
/// it says at each turn. Asked of <c>menu.js</c> itself, by <c>cscript</c>.
/// </summary>
/// <remarks>
/// The quiet mode of GOG's installers leaves out what GOG's window did for the
/// person, and nobody but the menu is left to do it. Each of these is one of
/// those things, and the figures in them are the ones measured on the test
/// machine on 16 December 2026.
/// </remarks>
public sealed class AGameInstalledQuietly : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwquiet_" + Guid.NewGuid().ToString("N")[..8]);

    public AGameInstalledQuietly()
    {
        Directory.CreateDirectory(_folder);
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Path.Combine(_folder, "menu.js"));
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

    // --------------------------------------------------- which games, and how

    [Theory]
    [InlineData("{ runs: 'setup.exe', quiet: 1 }", "true")]
    // Not one DiscWright said is GOG's: the switches mean nothing certain to another setup.
    [InlineData("{ runs: 'setup.exe' }", "false")]
    [InlineData("{ runs: 'setup.exe', quiet: 0 }", "false")]
    // A folder of game files has nothing to install.
    [InlineData("{ runs: '', quiet: 1 }", "false")]
    [InlineData("{ quiet: 1 }", "false")]
    [InlineData("null", "false")]
    // It failed once while this menu was open: GOG's own window next.
    [InlineData("{ runs: 'setup.exe', quiet: 1, quietFailed: true }", "false")]
    public void Only_an_installer_the_disc_says_is_GOGs_is_installed_quietly(string game, string quietly)
    {
        Assert.Equal(quietly, Ask($"String(installsQuietly({game}))"));
    }

    [Fact]
    public void The_command_is_the_installer_the_four_switches_and_the_folder_it_is_told()
    {
        // The four that were measured to open nothing and ask nothing, and
        // the folder always, or it goes wherever the last GOG install went.
        Assert.Equal(
            "\"D:\\Hollow Knight\\setup_hollow_knight.exe\" /VERYSILENT /SP- /SUPPRESSMSGBOXES /NORESTART /DIR=\"E:\\Games\\Hollow Knight\"",
            Ask("theQuietCommand('D:\\\\Hollow Knight\\\\setup_hollow_knight.exe', 'E:\\\\Games\\\\Hollow Knight')"));
    }

    [Fact]
    public void The_milder_switch_that_still_opens_GOGs_window_is_not_among_them()
    {
        Assert.Equal("-1", Ask("(' ' + QUIET_SWITCHES + ' ').indexOf(' /SILENT ')"));
    }

    // ------------------------------------------------- every part of it

    [Theory]
    [InlineData(0, "")]
    [InlineData(1, "D:\\Alan Wake\\setup_alan_wake_1.1_(80728)-1.bin")]
    [InlineData(3, "D:\\Alan Wake\\setup_alan_wake_1.1_(80728)-1.bin|D:\\Alan Wake\\setup_alan_wake_1.1_(80728)-2.bin|D:\\Alan Wake\\setup_alan_wake_1.1_(80728)-3.bin")]
    public void An_installers_parts_are_named_after_it_and_numbered_from_one(int howMany, string parts)
    {
        Assert.Equal(
            parts,
            Ask($"thePartsOfAQuietInstaller('D:\\\\Alan Wake\\\\setup_alan_wake_1.1_(80728).exe', {howMany}).join('|')"));
    }

    [Fact]
    public void A_disc_that_was_told_nothing_of_parts_asks_for_none()
    {
        // Every disc made before parts were told, and every game in one file.
        Assert.Equal("0", Ask("thePartsOfAQuietInstaller('D:\\\\setup_x.exe', undefined).length"));
        Assert.Equal("0", Ask("thePartsOfAQuietInstaller('D:\\\\setup_x.exe', 'many').length"));
    }

    [Theory]
    // All there.
    [InlineData("", "")]
    // Measured: with one out of reach the installer opens a box of GOG's and
    // waits on it for ever, so it is never started.
    [InlineData("-2.bin", "Alan Wake cannot be installed from this disc. Part 2 of 3 of its installer is not on it: setup_alan_wake-2.bin")]
    [InlineData("-1.bin", "Alan Wake cannot be installed from this disc. Part 1 of 3 of its installer is not on it: setup_alan_wake-1.bin")]
    // The first that is missing is the one named.
    [InlineData(".bin", "Alan Wake cannot be installed from this disc. Part 1 of 3 of its installer is not on it: setup_alan_wake-1.bin")]
    // The installer itself.
    [InlineData(".exe", "That file is not where the menu expected it: D:\\Alan Wake\\setup_alan_wake.exe")]
    public void A_quiet_installer_is_not_started_with_a_part_of_it_missing(string missing, string why)
    {
        string exists = missing.Length == 0
            ? "function (path) { return true; }"
            : $"function (path) {{ return path.indexOf('{missing}') < 0; }}";

        Assert.Equal(
            why,
            Ask($"whyAQuietInstallerCannotStart('Alan Wake', 'D:\\\\Alan Wake\\\\setup_alan_wake.exe', 3, {exists})"));
    }

    [Fact]
    public void A_quiet_installer_is_not_started_while_the_same_one_is_already_running()
    {
        const string There = "function (path) { return true; }";
        const string Start = "whyAQuietInstallerCannotStart('Alan Wake', 'D:\\\\Alan Wake\\\\setup_alan_wake.exe', 0, ";

        // Seen through a real menu: started again, GOG's installer puts up
        // "setup is already running" and waits on it for ever.
        Assert.Equal(
            "Alan Wake is already being installed. Wait for that to finish, and press this again only if it is still wanted.",
            Ask(Start + There + ", function (exe) { return exe === 'setup_alan_wake.exe'; })"));

        // Some other installer running is nothing to it, and neither is nobody to ask.
        Assert.Equal(string.Empty, Ask(Start + There + ", function (exe) { return exe === 'setup_other.exe'; })"));
        Assert.Equal(string.Empty, Ask(Start + There + ")"));

        // A file that is not there is said first.
        Assert.Equal(
            "That file is not where the menu expected it: D:\\Alan Wake\\setup_alan_wake.exe",
            Ask(Start + "function (path) { return false; }, function (exe) { return true; })"));
    }

    // ------------------------------------------------------- where it goes

    [Theory]
    // What somebody picked on the page comes first.
    [InlineData("'E:\\\\Games\\\\'", "['D:\\\\GOG']", "true", "E:\\Games")]
    // Then where GOG's installers put this person's other games.
    [InlineData("''", "['D:\\\\GOG Games\\\\']", "true", "D:\\GOG Games")]
    [InlineData("null", "['', 'D:\\\\GOG']", "true", "D:\\GOG")]
    // That one is kept from an install that failed too: a drive since gone does not count.
    [InlineData("''", "['Q:\\\\Gone']", "false", "C:\\GOG Games")]
    // A machine with no GOG game on it yet.
    [InlineData("''", "[]", "true", "C:\\GOG Games")]
    [InlineData("''", "null", "true", "C:\\GOG Games")]
    public void Games_go_where_somebody_picked_then_where_GOGs_go_then_the_usual_folder(string picked, string kept, string canTake, string goes)
    {
        Assert.Equal(goes, Ask($"whereGamesGo({picked}, {kept}, function () {{ return {canTake}; }})"));
    }

    [Theory]
    [InlineData("E:\\\\Games", "Hollow Knight", "E:\\Games\\Hollow Knight")]
    [InlineData("E:\\\\Games\\\\", "Hollow Knight", "E:\\Games\\Hollow Knight")]
    // A name a folder cannot have is tidied the way the rest of the menu tidies it.
    [InlineData("C:\\\\GOG Games", "Ultima: Martian Dreams", "C:\\GOG Games\\Ultima  Martian Dreams")]
    public void A_game_goes_in_a_folder_of_its_own_name_inside(string games, string name, string goes)
    {
        Assert.Equal(goes, Ask($"whereAGameGoes('{games}', '{name}')"));
    }

    [Theory]
    [InlineData("E:\\\\Games", "E:\\Games")]
    // Somebody who picks the game's own folder means that folder.
    [InlineData("E:\\\\Games\\\\Hollow Knight", "E:\\Games")]
    [InlineData("E:\\\\Games\\\\hollow knight\\\\", "E:\\Games")]
    // A folder that only ends the same way is somebody else's.
    [InlineData("E:\\\\Not Hollow Knight", "E:\\Not Hollow Knight")]
    public void Picking_the_games_own_folder_does_not_make_one_of_the_same_name_inside_it(string picked, string means)
    {
        Assert.Equal(means, Ask($"theFolderOfGamesPicked('{picked}', 'Hollow Knight')"));
    }

    [Theory]
    [InlineData("'C:'", "true", 2, "true", "")]
    [InlineData("'e:'", "true", 2, "true", "")]
    [InlineData("''", "false", 0, "false", "That is not a folder on a drive of this PC.")]
    [InlineData("'\\\\\\\\server'", "false", 0, "false", "That is not a folder on a drive of this PC.")]
    [InlineData("'q:'", "false", 0, "false", "There is no drive Q: on this PC.")]
    [InlineData("'D:'", "true", 4, "true", "Drive D: is a disc drive, and a game cannot be installed onto a disc.")]
    [InlineData("'F:'", "true", 1, "false", "Drive F: is not ready.")]
    public void A_drive_that_cannot_take_a_game_is_refused_in_words(string drive, string exists, int kind, string ready, string why)
    {
        // The quiet installer checks none of it: a drive that is not there
        // ended it in three seconds with a number and no window.
        Assert.Equal(why, Ask($"whyAGameCannotGoThere({drive}, {exists}, {kind}, {ready})"));
    }

    // ---------------------------------------------------------- the page

    [Fact]
    public void The_page_says_where_it_goes_and_what_it_needs_and_no_more()
    {
        Assert.Equal(
            "Install|It goes in C:\\GOG Games\\Hollow Knight. It needs 4.9 GB, and that drive has 120 GB free.|Install|"
                + "Installing accepts the game's licence, EULA.txt in its folder.|false",
            ThePage("5261334938", "1241513984", "128849018880", "''"));
    }

    [Fact]
    public void A_disc_that_does_not_know_what_the_game_takes_says_only_where_it_goes()
    {
        Assert.Equal(
            "Install|It goes in C:\\GOG Games\\Hollow Knight.|Install|Installing accepts the game's licence, EULA.txt in its folder.|false",
            ThePage("0", "1241513984", "128849018880", "''"));
    }

    [Fact]
    public void A_drive_without_room_for_the_game_is_refused_before_anything_starts()
    {
        // Daggerfall given 135 MB ran for 26 seconds, left 456 files of half
        // a game, registered nothing and showed nothing.
        Assert.Equal(
            "Install|It goes in C:\\GOG Games\\Hollow Knight. That drive has 1 GB free and the game needs 4.9 GB. "
                + "Change folder picks another place.|Install||true",
            ThePage("5261334938", "1241513984", "1073741824", "''"));
    }

    [Fact]
    public void A_disc_that_does_not_know_refuses_only_a_drive_smaller_than_the_installer()
    {
        Assert.Equal(
            "Install|It goes in C:\\GOG Games\\Hollow Knight. That drive has 512 MB free and the installer alone is 1.2 GB. "
                + "Change folder picks another place.|Install||true",
            ThePage("0", "1241513984", "536870912", "''"));

        // Room for the installer and no word of what the game takes: let it.
        Assert.EndsWith("|false", ThePage("0", "1241513984", "2147483648", "''"), StringComparison.Ordinal);
    }

    [Fact]
    public void A_drive_that_cannot_take_a_game_at_all_holds_Install_and_says_why()
    {
        Assert.Equal(
            "Install|It goes in D:\\Hollow Knight. Drive D: is a disc drive, and a game cannot be installed onto a disc. "
                + "Change folder picks another place.|Install||true",
            Ask("(function (p) { return [p.headline, p.says, p.go, p.note, p.short].join('|'); }(aQuietInstallPageSays("
                + "'Hollow Knight', 'D:\\\\Hollow Knight', 0, 1241513984, -1, whyAGameCannotGoThere('D:', true, 4, true))))"));
    }

    [Fact]
    public void Room_that_cannot_be_told_is_not_a_reason_to_refuse()
    {
        Assert.Equal(
            "Install|It goes in C:\\GOG Games\\Hollow Knight. It needs 4.9 GB.|Install|Installing accepts the game's licence, EULA.txt in its folder.|false",
            ThePage("5261334938", "1241513984", "-1", "''"));
    }

    // ------------------------------------------------------- how far it is

    [Theory]
    // Hollow Knight as measured: 1.16 GB, reading 2.93 times itself.
    [InlineData("0", "1241513984", 290, 0, 0)]
    [InlineData("1241513984", "1241513984", 290, 0, 32)]
    [InlineData("2483027968", "1241513984", 290, 0, 65)]
    // Never past where the reading ends, however much it reads.
    [InlineData("3637635973", "1241513984", 290, 0, 95)]
    [InlineData("9999999999", "1241513984", 290, 0, 95)]
    // The older kind reads 1.2 times itself: Dead Space would have crept to 40% and jumped.
    [InlineData("4365336576", "8730673152", 120, 0, 39)]
    [InlineData("11000000000", "8730673152", 120, 0, 95)]
    // Never backwards: the count is of the programs running, and one of them ends.
    [InlineData("1241513984", "1241513984", 290, 60, 60)]
    public void The_bar_is_what_the_installer_has_read_against_what_its_kind_reads(string read, string bytes, int reads, int before, int percent)
    {
        Assert.Equal(percent.ToString(System.Globalization.CultureInfo.InvariantCulture), Ask($"howFarAQuietInstallIs({read}, {bytes}, {reads}, {before})"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("undefined")]
    [InlineData("null")]
    public void A_disc_that_does_not_know_what_an_installer_reads_claims_no_figure(string reads)
    {
        // A percentage from a guess is a bar that creeps and jumps. -1 is a
        // bar that only shows something is going on.
        Assert.Equal("-1", Ask($"howFarAQuietInstallIs(500000000, 1241513984, {reads}, 0)"));
    }

    /// <summary>
    /// A look every second: <paramref name="looks"/> of them reading
    /// <paramref name="each"/> bytes apiece, after <paramref name="slowFirst"/>
    /// that read a megabyte apiece.
    /// </summary>
    private static string Looks(int looks, long each, int slowFirst = 0) =>
        $"(function () {{ var s = [], read = 0, i; for (i = 0; i < {slowFirst}; i++) {{ s.push({{ at: s.length * 1000, read: read }}); read += 1000000; }}"
        + $" for (i = 0; i < {looks}; i++) {{ s.push({{ at: s.length * 1000, read: read }}); read += {each}; }} return s; }}())";

    [Theory]
    // Too few looks to say.
    [InlineData(19, 100_000_000, "")]
    // Standing still says nothing rather than for ever.
    [InlineData(40, 0, "")]
    // 100 MB a second with 0.7 GB to go: seconds.
    [InlineData(30, 100_000_000, "Less than a minute left.")]
    // 10 MB a second with 3.3 GB to go: five and a half minutes.
    [InlineData(30, 10_000_000, "About 6 minutes left.")]
    // 40 MB a second with 2.4 GB to go: a minute, and not "1 minutes".
    [InlineData(30, 40_000_000, "About 1 minute left.")]
    public void The_time_left_comes_from_how_fast_it_has_been_reading(int looks, long each, string says)
    {
        Assert.Equal(says, Ask($"howLongAQuietInstallHasLeft({Looks(looks, each)}, 1241513984, 290)"));
    }

    [Theory]
    // Seen through a real menu: a few megabytes in the first minute, and
    // "About 4997 minutes left" under the bar. Under four hundredths of the
    // way, nothing is said.
    [InlineData(60, 1_000_000, "")]
    [InlineData(40, 3_500_000, "")]
    // Four hundredths of 3.6 GB is 144 MB.
    [InlineData(40, 3_700_000, "About 16 minutes left.")]
    public void No_time_is_put_on_the_rest_until_the_install_has_got_going(int looks, long each, string says)
    {
        Assert.Equal(says, Ask($"howLongAQuietInstallHasLeft({Looks(looks, each)}, 1241513984, 290)"));
    }

    [Fact]
    public void The_speed_is_the_speed_of_the_last_looks_and_not_of_a_slow_start()
    {
        // A hundred slow looks, then forty-five at 20 MB a second: 2.6 GB to
        // go at 20 MB a second is two minutes, and at the average since the
        // start it would have been seven.
        Assert.Equal(
            "About 2 minutes left.",
            Ask($"howLongAQuietInstallHasLeft({Looks(46, 20_000_000, slowFirst: 100)}, 1241513984, 290)"));
    }

    [Theory]
    // Windows' question open for so many looks with nothing read, and then
    // so many at 40 MB a second: 3.6 GB in all is a minute and a half.
    // It said "About 12 minutes left" on a real install.
    [InlineData(35, 6, "")]
    [InlineData(35, 10, "")]
    [InlineData(35, 11, "About 1 minute left.")]
    [InlineData(35, 30, "About 1 minute left.")]
    [InlineData(200, 12, "About 1 minute left.")]
    // Nobody asked, and the reading there from the first look.
    [InlineData(0, 20, "About 1 minute left.")]
    public void The_looks_before_the_reading_began_do_not_count_as_slow_reading(int still, int reading, string says)
    {
        string looks =
            $"(function () {{ var s = [], read = 0, i; for (i = 0; i < {still + reading}; i++) {{ if (i >= {still}) {{ read += 40000000; }} s.push({{ at: i * 1000, read: read }}); }} return s; }}())";

        Assert.Equal(says, Ask($"howLongAQuietInstallHasLeft({looks}, 1241513984, 290)"));
    }

    [Fact]
    public void A_burst_in_the_last_seconds_does_not_halve_what_is_said()
    {
        // Seen: over 16 looks the line went from 10 minutes to 21 and back
        // inside a minute. Ten minutes at 20 MB a second and then fifteen
        // looks at 60: over the last 45 that is 100 minutes to go, and over
        // the last 16 it would have been 56.
        string looks =
            "(function () { var s = [], read = 0, i; for (i = 0; i < 615; i++) { s.push({ at: i * 1000, read: read }); read += i < 600 ? 20000000 : 60000000; } return s; }())";

        Assert.Equal("About 2 hours left.", Ask($"howLongAQuietInstallHasLeft({looks}, 69254967240, 310)"));
    }

    [Theory]
    // Metro Exodus, 64.5 GB of installer, from a disc at 20 MB a second.
    [InlineData(600, 20_000_000, "About 3 hours left.")]
    [InlineData(600, 30_000_000, "About 2 hours left.")]
    // Under an hour and a half it is still minutes.
    [InlineData(600, 40_000_000, "About 79 minutes left.")]
    public void A_long_install_is_told_in_hours(int looks, long each, string says)
    {
        Assert.Equal(says, Ask($"howLongAQuietInstallHasLeft({Looks(looks, each)}, 69254967240, 310)"));
    }

    [Theory]
    // Too few looks to say it has stopped.
    [InlineData("[0, 0, 0, 0, 0]", "false")]
    // Nothing read over the last five.
    [InlineData("[5, 9000000, 9000000, 9000000, 9000000, 9000000]", "true")]
    // Seen at the end of a real install: 40 bytes more at its last steps.
    [InlineData("[5, 25021199682, 25021199682, 25021199682, 25021199682, 25021199722]", "true")]
    [InlineData("[5, 0, 100, 200000, 900000, 1048575]", "true")]
    // A megabyte in five looks is reading, however slowly: a scratched disc.
    [InlineData("[5, 0, 100, 200000, 900000, 1048576]", "false")]
    [InlineData("[5, 100000000, 200000000, 300000000, 400000000, 500000000]", "false")]
    // Only the last five count.
    [InlineData("[0, 500000000, 900000000, 900000000, 900000000, 900000000, 900000000]", "true")]
    public void Reading_that_has_all_but_stopped_is_stalled_and_a_trickle_does_not_unstall_it(string reads, string stalled)
    {
        Assert.Equal(
            stalled,
            Ask($"String(aQuietInstallHasStalled((function (r) {{ var s = [], i; for (i = 0; i < r.length; i++) {{ s.push({{ at: i * 1000, read: r[i] }}); }} return s; }}({reads}))))"));
        Assert.Equal("false", Ask("String(aQuietInstallHasStalled(null))"));
    }

    [Theory]
    // Still reading: nothing is over.
    [InlineData(1900, 80000000, 0, "64000000000", 290, "false")]
    // Seen on Metro Exodus, 64 GB of installer: a few seconds without
    // reading at 77%, with 33 GB still to read. That is a pause.
    [InlineData(1900, 80000000, 4, "64000000000", 290, "false")]
    [InlineData(1900, 80000000, 18, "64000000000", 290, "false")]
    // Twenty looks without reading is no pause, however much the disc
    // thought was left: the figure for what an installer reads is a measure
    // of other games.
    [InlineData(1900, 80000000, 19, "64000000000", 290, "true")]
    // The same few seconds with under sixty looks' worth left is the end.
    [InlineData(2262, 80000000, 4, "64000000000", 290, "false")]
    [InlineData(2280, 80000000, 4, "64000000000", 290, "true")]
    // A small game: any stop that late is seconds from the end, as it was.
    [InlineData(30, 115000000, 4, "1241513984", 290, "true")]
    // A disc that does not know what this installer reads has no rest to weigh.
    [InlineData(1900, 80000000, 4, "64000000000", 0, "true")]
    [InlineData(1900, 80000000, 4, "0", 290, "true")]
    // Nothing read in all the looks there are.
    [InlineData(1, 0, 6, "64000000000", 290, "true")]
    // Too few looks to say it has stopped at all.
    [InlineData(1, 0, 3, "64000000000", 290, "false")]
    public void A_stop_in_the_reading_is_the_end_only_with_little_left_or_after_a_good_while(
        int steady, long each, int still, string installer, int reads, string over)
    {
        Assert.Equal(
            over,
            Ask("String(theReadingOfAQuietInstallIsOver((function (steady, each, still) { var s = [], i, r = 0;"
                + " for (i = 0; i < steady; i++) { r = i * each; s.push({ at: i * 1000, read: r }); }"
                + " for (i = 0; i < still; i++) { s.push({ at: (steady + i) * 1000, read: r }); } return s; }"
                + $"({steady}, {each}, {still})), {installer}, {reads}))"));
        Assert.Equal("false", Ask("String(theReadingOfAQuietInstallIsOver(null, 64000000000, 290))"));
    }

    [Fact]
    public void How_long_a_stop_lasts_is_counted_in_looks_and_not_by_the_clock()
    {
        // The same looks an hour apart or a thousandth apart: a busy machine
        // must not turn a pause into the end, or the end into a pause.
        foreach (string apart in new[] { "1", "3600000" })
        {
            Assert.Equal(
                "false|true",
                Ask("(function (apart) { function looks(steady) { var s = [], i; for (i = 0; i < steady; i++) { s.push({ at: i * apart, read: i * 80000000 }); }"
                    + " for (i = 0; i < 4; i++) { s.push({ at: (steady + i) * apart, read: (steady - 1) * 80000000 }); } return s; }"
                    + " return theReadingOfAQuietInstallIsOver(looks(1900), 64000000000, 290) + '|' + theReadingOfAQuietInstallIsOver(looks(2280), 64000000000, 290); }"
                    + $"({apart}))"));
        }
    }

    [Theory]
    // Drawn further on than what was kept: that is where it stands now.
    [InlineData(91, "{ bar: 95 }", "95")]
    // Drawn where it was, behind it, or as a bar that claims no figure: kept.
    [InlineData(91, "{ bar: 91 }", "91")]
    [InlineData(50, "{ bar: 0 }", "50")]
    [InlineData(-1, "{ bar: -1 }", "-1")]
    [InlineData(40, "null", "40")]
    public void How_far_an_install_is_kept_as_being_is_never_behind_what_was_drawn(int kept, string drawn, string now)
    {
        Assert.Equal(now, Ask($"String(howFarAQuietInstallIsKept({kept}, {drawn}))"));
    }

    // ------------------------------------------------- the line under the bar

    [Theory]
    // Nothing of the installer running yet: Windows is reading it off the disc.
    [InlineData(0, "0", 0, "false", "''", "0|Starting. Windows checks the installer first, which can take a few minutes from a disc.")]
    // Its first program is there and has read next to nothing: Windows is asking.
    [InlineData(1, "2000000", 0, "false", "''", "0|Windows asks whether the installer may make changes. Installing starts when you say Yes.")]
    // At work.
    [InlineData(2, "1900000000", 53, "false", "'About 1 minute left.'", "53|Installing Hollow Knight. 53%. About 1 minute left.")]
    [InlineData(2, "1900000000", 53, "false", "''", "53|Installing Hollow Knight. 53%.")]
    // The reading is over and the installer's last steps are not.
    [InlineData(2, "3637635973", 95, "false", "''", "95|Installing Hollow Knight. Nearly done.")]
    // A small game stops reading short of what its kind reads: said the same way.
    [InlineData(2, "900000000", 80, "true", "''", "95|Installing Hollow Knight. Nearly done.")]
    // Standing still early is a pause, not the end.
    [InlineData(2, "900000000", 40, "true", "''", "40|Installing Hollow Knight. 40%.")]
    // A disc that does not know what this installer reads: no figure, and no claim.
    [InlineData(2, "900000000", -1, "false", "''", "-1|Installing Hollow Knight.")]
    public void The_line_says_what_is_happening_and_never_more(int workers, string read, int percent, string stalled, string timeLeft, string says)
    {
        Assert.Equal(
            says,
            Ask($"(function (s) {{ return s.bar + '|' + s.says; }}(whatAQuietInstallSays('Hollow Knight', {workers}, {read}, {percent}, {stalled}, {timeLeft})))"));
    }

    // ------------------------------------------------------ what it left

    [Theory]
    // The current installers fault at the very end of every quiet install, with the game whole.
    [InlineData("true", -1073740771, "true|Hollow Knight is installed in C:\\GOG Games\\Hollow Knight. Play starts it.")]
    [InlineData("true", 0, "true|Hollow Knight is installed in C:\\GOG Games\\Hollow Knight. Play starts it.")]
    // No to Windows' question, or cancelled.
    [InlineData("false", 2, "false|Hollow Knight was not installed, because the installer was not allowed to start or was cancelled. Install tries again.")]
    [InlineData("false", 5, "false|Hollow Knight was not installed, because the installer was not allowed to start or was cancelled. Install tries again.")]
    [InlineData("false", 1, "false|Hollow Knight was not installed, because the installer was not allowed to start or was cancelled. Install tries again.")]
    // Anything else: GOG's own window can say what this cannot.
    [InlineData("false", 3, "false|Hollow Knight was not installed. Install opens GOG's own installer, which says more.")]
    // It closed saying all was well and the game is not registered: the registry is believed.
    [InlineData("false", 0, "false|Hollow Knight was not installed. Install opens GOG's own installer, which says more.")]
    [InlineData("false", -1073740771, "false|Hollow Knight was not installed. Install opens GOG's own installer, which says more.")]
    public void Whether_it_is_installed_is_the_registrys_to_say_and_never_the_number(string installed, int code, string left)
    {
        Assert.Equal(
            left,
            Ask($"(function (l) {{ return l.installed + '|' + l.says; }}(whatAQuietInstallLeft('Hollow Knight', {installed}, {code}, 'C:\\\\GOG Games\\\\Hollow Knight')))"));
    }

    [Theory]
    [InlineData("true", 3, "false")]
    // Somebody said No: the same quiet try is the right one again.
    [InlineData("false", 2, "false")]
    [InlineData("false", 5, "false")]
    [InlineData("false", 1, "false")]
    // It broke: the next Install is GOG's own window.
    [InlineData("false", 3, "true")]
    [InlineData("false", 4, "true")]
    [InlineData("false", -1073740771, "true")]
    public void Only_a_failure_nobody_chose_sends_the_next_press_to_GOGs_own_window(string installed, int code, string forGood)
    {
        Assert.Equal(forGood, Ask($"String(aQuietInstallFailedForGood({installed}, {code}, 600000))"));
    }

    [Theory]
    // Measured: No to Windows' question, the installer's own program had read under 1 MB.
    [InlineData(5, "600000", "true")]
    [InlineData(2, "0", "true")]
    [InlineData(1, "4194303", "true")]
    // Measured: a damaged part, five minutes and 18 GB of reading in, left the same 5.
    [InlineData(5, "18916592845", "false")]
    [InlineData(5, "4194304", "false")]
    [InlineData(2, "50000000", "false")]
    // No number of Inno Setup's for a refusal, whatever was read.
    [InlineData(3, "0", "false")]
    [InlineData(-1073740771, "0", "false")]
    // A menu that could not ask Windows what was read believes the number.
    [InlineData(5, "undefined", "true")]
    public void A_refusal_and_a_break_leave_the_same_number_and_what_was_read_tells_them_apart(int code, string read, string neverBegan)
    {
        Assert.Equal(neverBegan, Ask($"String(aQuietInstallNeverBegan({code}, {read}))"));
        Assert.Equal(neverBegan == "true" ? "false" : "true", Ask($"String(aQuietInstallFailedForGood(false, {code}, {read}))"));
    }

    [Theory]
    [InlineData("'removed'", "Alan Wake was not installed. The installer stopped part way, and what it had copied was removed. Install opens GOG's own installer, which says more.")]
    [InlineData("'there'", "Alan Wake was not installed. The installer stopped part way, and what it had copied is still in Q:\\Games\\Alan Wake. Install opens GOG's own installer, which says more.")]
    // It had put nothing anywhere yet.
    [InlineData("''", "Alan Wake was not installed. The installer stopped part way. Install opens GOG's own installer, which says more.")]
    [InlineData("undefined", "Alan Wake was not installed. The installer stopped part way. Install opens GOG's own installer, which says more.")]
    public void An_install_that_broke_part_way_says_so_and_what_became_of_what_it_had_copied(string remains, string says)
    {
        Assert.Equal(
            says,
            Ask($"whatAQuietInstallLeft('Alan Wake', false, 5, 'Q:\\\\Games\\\\Alan Wake', 18916592845, {remains}).says"));
    }

    [Theory]
    [InlineData("5, 'F', 18916592845, 'removed'", "Alan Wake was not installed, because the disc was taken out. What had been copied was removed. Put the disc back in, and Install tries again.")]
    [InlineData("3, 'Q:/Games/Alan Wake', 18916592845, 'there'", "Alan Wake was not installed, because the disc was taken out. What was copied is still in Q:/Games/Alan Wake. Put the disc back in, and Install tries again.")]
    // Out before the installer had begun, which leaves the number of a No.
    [InlineData("5, 'F', 0, ''", "Alan Wake was not installed, because the disc was taken out. Put the disc back in, and Install tries again.")]
    // Whole all the same: where it is matters more than where the disc is.
    [InlineData("0, 'F', 18916592845, 'whole'", "Alan Wake is in F, but the menu cannot find it among the games on this PC. Start it from that folder.")]
    public void A_disc_taken_out_is_the_reason_said_and_the_next_press_tries_the_same_again(string how, string says)
    {
        Assert.Equal(says, Ask($"whatAQuietInstallLeft('Alan Wake', false, {how}, true).says"));
        Assert.Equal("false true", Ask("aQuietInstallFailedForGood(false, 5, 18916592845, true) + ' ' + aQuietInstallFailedForGood(false, 5, 18916592845, false)"));
        Assert.Equal("Alan Wake is installed in F. Play starts it.", Ask("whatAQuietInstallLeft('Alan Wake', true, 0, 'F', 1, '', true).says"));
    }

    [Fact]
    public void A_number_that_is_no_refusal_with_nothing_read_claims_no_part_way()
    {
        Assert.Equal(
            "Alan Wake was not installed. Install opens GOG's own installer, which says more.",
            Ask("whatAQuietInstallLeft('Alan Wake', false, 3, 'Q:\\\\Games\\\\Alan Wake', 0, '').says"));
    }

    [Theory]
    // Not there before the installer started, there now: all of it is this install's.
    [InlineData("C:\\\\GOG Games\\\\Alan Wake", "false", "true", "remove")]
    [InlineData("E:\\\\Alan Wake", "false", "true", "remove")]
    [InlineData("E:\\\\Games\\\\Alan Wake\\\\", "false", "true", "remove")]
    // It was there already: somebody's folder, whatever is in it. Saves, an older install.
    [InlineData("C:\\\\GOG Games\\\\Alan Wake", "true", "true", "leave")]
    // The installer made nothing, or took it all back itself.
    [InlineData("C:\\\\GOG Games\\\\Alan Wake", "false", "false", "nothing")]
    [InlineData("C:\\\\GOG Games\\\\Alan Wake", "true", "false", "nothing")]
    // Never a drive, and never anything this cannot read as a folder inside one.
    [InlineData("E:\\\\", "false", "true", "leave")]
    [InlineData("E:", "false", "true", "leave")]
    [InlineData("", "false", "true", "leave")]
    [InlineData("Alan Wake", "false", "true", "leave")]
    [InlineData("\\\\\\\\server\\\\share\\\\Alan Wake", "false", "true", "leave")]
    public void What_a_broken_install_left_is_removed_only_from_a_folder_it_made_itself(string folder, string wasThere, string isThere, string does)
    {
        Assert.Equal(does, Ask($"whatIsDoneWithWhatABrokenInstallLeft('{folder}', {wasThere}, {isThere})"));

        // With its uninstaller there it got to its end, and nothing is ever removed.
        Assert.Equal(
            does == "remove" ? "keep" : does,
            Ask($"whatIsDoneWithWhatABrokenInstallLeft('{folder}', {wasThere}, {isThere}, true)"));
    }

    [Theory]
    [InlineData("install", "Hollow Knight is still installing. The menu stays until it is done.")]
    [InlineData("update", "Hollow Knight is still being updated. The menu stays until it is done.")]
    [InlineData("uninstall", "Hollow Knight is still being uninstalled. The menu stays until it is done.")]
    public void Exit_while_something_is_at_work_says_why_the_menu_stays(string work, string says)
    {
        Assert.Equal(says, Ask($"whyTheMenuStays('{work}', 'Hollow Knight')"));
    }

    // ------------------------------------------------ what Windows is asked

    [Fact]
    public void The_drive_this_is_running_on_is_there_and_ready_and_has_its_room_told()
    {
        string drive = Path.GetPathRoot(_folder)!.TrimEnd('\\');

        Assert.Equal(
            drive.ToUpperInvariant() + "|true|true|true|true",
            Ask("(function (d) { return [d.drive.toUpperCase(), d.exists, d.ready, d.free > 0, aGameCanGoOnTheDriveOf("
                + $"'{drive}' + BACKSLASH + 'Games')].join('|'); }}(whatTheDriveOfAFolderIs('{drive}' + BACKSLASH + 'Games' + BACKSLASH + 'Hollow Knight')))"));
    }

    [Theory]
    [InlineData("'Games' + BACKSLASH + 'Hollow Knight'")]
    [InlineData("BACKSLASH + BACKSLASH + 'server' + BACKSLASH + 'share'")]
    [InlineData("''")]
    public void A_folder_on_no_drive_of_this_PC_is_told_as_one(string folder)
    {
        Assert.Equal(
            "false|-1|false",
            Ask($"(function (d) {{ return [d.exists, d.free, aGameCanGoOnTheDriveOf({folder})].join('|'); }}(whatTheDriveOfAFolderIs({folder})))"));
    }

    [Fact]
    public void An_installer_that_is_not_running_has_no_programs_and_has_read_nothing()
    {
        Assert.Equal(
            "0|0",
            Ask("(function (d) { return d.workers + '|' + d.read; }(whatAQuietInstallerIsDoing('setup_no_such_game_at_all.exe')))"));
    }

    [Fact]
    public void The_folders_GOG_keeps_are_a_list_whether_or_not_GOG_was_ever_here()
    {
        // This machine may have a GOG game on it or none: either way a list.
        Assert.Matches("^[0-2]$", Ask("theFoldersGogKeeps().length"));
    }

    private string ThePage(string needs, string installer, string free, string whyNot) =>
        Ask("(function (p) { return [p.headline, p.says, p.go, p.note, p.short].join('|'); }(aQuietInstallPageSays("
            + $"'Hollow Knight', 'C:\\\\GOG Games\\\\Hollow Knight', {needs}, {installer}, {free}, {whyNot})))");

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
