using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// What the menu decides when it installs a game that is a folder of files:
/// where it goes, what the page and the bar say, what is said when it is over,
/// and what is written down so that it is found again. Asked of
/// <c>menu.js</c> itself, by <c>cscript</c>.
/// </summary>
/// <remarks>
/// A folder of files said "Copy and play", copied itself wherever Windows'
/// picker was pointed and started, and the next time the disc was put in it
/// offered to copy again, because nothing remembered. The owner asked on
/// 17 December 2026 for an install bar and the folder and no "copy and
/// install", so it is installed like any other game, and these are the
/// decisions that make that so.
/// </remarks>
public sealed class AFolderOfFilesInstalled : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwfolder_" + Guid.NewGuid().ToString("N")[..8]);

    public AFolderOfFilesInstalled()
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

    // ------------------------------------------------------------ which games

    [Theory]
    [InlineData("{ name: 'x', runs: '', plays: 'x.exe' }", "true")]
    [InlineData("{ name: 'x', plays: 'x.exe' }", "true")]
    [InlineData("{ name: 'x' }", "true")]
    // An installer on the disc installs it, quietly or in its own window.
    [InlineData("{ name: 'x', runs: 'setup_x.exe' }", "false")]
    [InlineData("{ name: 'x', runs: 'setup_x.exe', plays: 'x.exe' }", "false")]
    [InlineData("null", "false")]
    public void A_game_with_nothing_on_the_disc_to_install_it_is_a_folder_of_files(string game, string itIs)
    {
        Assert.Equal(itIs, Ask($"String(isAFolderOfFiles({game}))"));
    }

    // ---------------------------------------------------------- where it goes

    [Theory]
    // Nothing picked and none installed before: Games in the person's own folder.
    [InlineData("''", "''", "true", @"C:\Users\somebody\Games")]
    [InlineData("null", "null", "true", @"C:\Users\somebody\Games")]
    // Where the last one went, while that drive can take a game.
    [InlineData("''", @"'E:\\Old Games'", "true", @"E:\Old Games")]
    [InlineData("''", @"'E:\\Old Games\\'", "true", @"E:\Old Games")]
    [InlineData("''", @"'E:\\Old Games'", "false", @"C:\Users\somebody\Games")]
    // What somebody picked on this page comes before both, and is not asked about:
    // the page says what is wrong with it.
    [InlineData(@"'F:\\Mine'", @"'E:\\Old Games'", "false", @"F:\Mine")]
    [InlineData(@"'F:\\Mine\\'", "''", "true", @"F:\Mine")]
    public void It_goes_where_somebody_picked_or_where_the_last_one_went_or_in_their_own_Games(string picked, string lastWent, string canTake, string goes)
    {
        Assert.Equal(
            goes,
            Ask($"whereFolderGamesGo({picked}, {lastWent}, function () {{ return {canTake}; }}, 'C:\\\\Users\\\\somebody')"));
    }

    [Fact]
    public void With_no_folder_of_their_own_to_be_found_it_is_still_offered_somewhere()
    {
        Assert.Equal(@"C:\Games", Ask("whereFolderGamesGo('', '', function () { return true; }, '')"));
    }

    // ---------------------------------------------------------------- the page

    [Theory]
    [InlineData(1500000000, 80000000000, "''", "It goes in E:\\Games\\Arcanum. It needs 1.4 GB, and that drive has 74.5 GB free.", "false")]
    // How much room there is cannot always be told.
    [InlineData(1500000000, -1, "''", "It goes in E:\\Games\\Arcanum. It needs 1.4 GB.", "false")]
    // Not enough room is said before anything is copied, and Install is dead.
    [InlineData(1500000000, 1000000000, "''", "It goes in E:\\Games\\Arcanum. That drive has 954 MB free and the game needs 1.4 GB. Change folder picks another place.", "true")]
    [InlineData(1500000000, 80000000000, "'Drive E: is not there.'", "It goes in E:\\Games\\Arcanum. Drive E: is not there. Change folder picks another place.", "true")]
    public void The_page_says_where_it_goes_and_whether_it_fits_in_the_words_of_any_install(long bytes, long free, string whyNot, string says, string dead)
    {
        Assert.Equal(
            "Install|" + says + "|Install||" + dead,
            Ask($"(function (p) {{ return p.headline + '|' + p.says + '|' + p.go + '|' + p.note + '|' + p.short; }}(aFolderInstallPageSays('Arcanum', 'E:\\\\Games\\\\Arcanum', {bytes}, {free}, {whyNot})))"));
    }

    // ----------------------------------------------------------------- the bar

    [Theory]
    [InlineData(0, 0, "''", "0|Installing Arcanum. 0%.")]
    [InlineData(42, 41, "''", "42|Installing Arcanum. 42%.")]
    [InlineData(42.9, 0, "'About 3 minutes left.'", "42|Installing Arcanum. 42%. About 3 minutes left.")]
    // Never backwards: the estimate inside a file can be ahead of what the next file starts at.
    [InlineData(40, 44, "''", "44|Installing Arcanum. 44%.")]
    [InlineData(98, 0, "'Less than a minute left.'", "98|Installing Arcanum. 98%. Less than a minute left.")]
    // The last file closing and every file looked for: nothing to count, and no time put on it.
    [InlineData(99, 0, "'Less than a minute left.'", "99|Installing Arcanum. Nearly done.")]
    [InlineData(250, 0, "''", "100|Installing Arcanum. Nearly done.")]
    [InlineData(-3, 0, "''", "0|Installing Arcanum. 0%.")]
    public void The_line_under_the_bar_says_installing_and_how_far_and_never_copying(double percent, int before, string timeLeft, string says)
    {
        string said = Ask($"(function (s) {{ return s.bar + '|' + s.says; }}(whatAFolderInstallSays('Arcanum', {percent.ToString(System.Globalization.CultureInfo.InvariantCulture)}, {before}, {timeLeft})))");

        Assert.Equal(says, said);
        Assert.DoesNotContain("cop", said, StringComparison.OrdinalIgnoreCase);
    }

    // ---------------------------------------------------------- what it leaves

    [Theory]
    [InlineData(0, "null", 0, "true", "''", "true", "true|Arcanum is installed in E:\\Games\\Arcanum. Play starts it.")]
    // Nothing was picked to start it: its folder is what there is to open, and Play is not promised.
    [InlineData(0, "null", 0, "false", "''", "true", "true|Arcanum is installed in E:\\Games\\Arcanum. Open shows its folder.")]
    // A game whose files are still read-only runs and then cannot save.
    [InlineData(0, "null", 3, "true", "''", "true", "true|Arcanum is installed in E:\\Games\\Arcanum. Play starts it. 3 of its files are still read-only, so it may not be able to save: clearing Read-only in the folder's Properties mends that.")]
    [InlineData(0, "null", 1, "true", "''", "true", "true|Arcanum is installed in E:\\Games\\Arcanum. Play starts it. 1 of its files is still read-only, so it may not be able to save: clearing Read-only in the folder's Properties mends that.")]
    // Not whole is not installed, whatever is there.
    [InlineData(2, "null", 0, "true", "'removed'", "false", "false|Arcanum was not installed. 2 of its files would not copy off the disc. What had been copied was removed. Install tries again.")]
    [InlineData(2, "null", 0, "true", "'there'", "false", "false|Arcanum was not installed. 2 of its files would not copy off the disc. What was copied is still in E:\\Games\\Arcanum. Install tries again.")]
    [InlineData(2, "null", 0, "true", "''", "false", "false|Arcanum was not installed. 2 of its files would not copy off the disc. Install tries again.")]
    [InlineData(0, "'data\\\\things.pak'", 0, "true", "'removed'", "false", "false|Arcanum was not installed. Some of it did not arrive from the disc, starting with data\\things.pak. What had been copied was removed. Install tries again.")]
    // What would not copy is the cause, and is what is said when both are so.
    [InlineData(2, "'data\\\\things.pak'", 0, "true", "'removed'", "false", "false|Arcanum was not installed. 2 of its files would not copy off the disc. What had been copied was removed. Install tries again.")]
    // Whole, and Windows would not let it be written down: said, because the button will offer to install it again.
    [InlineData(0, "null", 0, "true", "''", "false", "false|Arcanum is in E:\\Games\\Arcanum. Windows would not let the menu write down where, so it is started from that folder.")]
    public void What_is_said_when_it_is_over_is_installed_or_not_installed_and_why(int bad, string missing, int stuck, string plays, string remains, string written, string left)
    {
        Assert.Equal(
            left,
            Ask($"(function (l) {{ return l.installed + '|' + l.says; }}(whatAFolderInstallLeft('Arcanum', 'E:\\\\Games\\\\Arcanum', {bad}, {missing}, {stuck}, {plays}, {remains}, {written})))"));
    }

    // ------------------------------------------------------ what is written down

    [Theory]
    [InlineData("{ name: 'Arcanum', plays: 'Arcanum.exe' }", @"Software\DiscWright\Games\Arcanum|Arcanum|E:\Games\Arcanum|E:\Games\Arcanum\Arcanum.exe")]
    [InlineData("{ name: 'Arcanum', plays: 'bin/Arcanum.exe' }", @"Software\DiscWright\Games\Arcanum|Arcanum|E:\Games\Arcanum|E:\Games\Arcanum\bin\Arcanum.exe")]
    // Nothing picked to start it: no program is written, and its folder is what is found.
    [InlineData("{ name: 'Arcanum', plays: '' }", @"Software\DiscWright\Games\Arcanum|Arcanum|E:\Games\Arcanum|")]
    [InlineData("{ name: 'Arcanum' }", @"Software\DiscWright\Games\Arcanum|Arcanum|E:\Games\Arcanum|")]
    // Looked up by the name it arrived with, which a rename on the disc never touches.
    [InlineData("{ name: 'My Arcanum', match: 'Arcanum', plays: 'Arcanum.exe' }", @"Software\DiscWright\Games\Arcanum|Arcanum|E:\Games\Arcanum|E:\Games\Arcanum\Arcanum.exe")]
    // A key's name holds nothing a folder's cannot.
    [InlineData("{ name: 'Half-Life: Opposing Force', plays: 'hl.exe' }", @"Software\DiscWright\Games\Half-Life  Opposing Force|Half-Life: Opposing Force|E:\Games\Arcanum|E:\Games\Arcanum\hl.exe")]
    public void Where_it_went_is_written_down_shaped_as_GOG_shapes_its_own(string game, string written)
    {
        Assert.Equal(
            written,
            Ask($"(function (w) {{ return w.key + '|' + w.gameName + '|' + w.path + '|' + w.exe; }}(whatIsWrittenOfAFolderGame({game}, 'E:\\\\Games\\\\Arcanum\\\\')))"));
    }

    // -------------------------------------------------------- found again after

    private const string Finding =
        "(function (entries) { var w = theInstalledCopyOf(entries, 'Arcanum',"
        + " function (path) { return path === 'E:/Games/Arcanum/Arcanum.exe' || path === 'C:/GOG Games/Arcanum/Arcanum.exe'; },"
        + " function (path) { return 'parent'; }, function (folder, file) { return folder + '/' + file; },"
        + " function (folder) { return folder === 'E:/Games/Arcanum'; });"
        + " return w ? w.exe + '|' + w.dir : 'null'; }(";

    [Theory]
    // What the menu wrote down is found the way a game GOG registered is.
    [InlineData("[{ ours: true, name: 'Arcanum', path: 'E:/Games/Arcanum', exe: 'E:/Games/Arcanum/Arcanum.exe' }]", "E:/Games/Arcanum/Arcanum.exe|E:/Games/Arcanum")]
    // Its program gone, it is not installed: somebody deleted the folder.
    [InlineData("[{ ours: true, name: 'Arcanum', path: 'E:/Gone/Arcanum', exe: 'E:/Gone/Arcanum/Arcanum.exe' }]", "null")]
    // Nothing picked to start it: installed while its folder is there, with nothing to run.
    [InlineData("[{ ours: true, name: 'Arcanum', path: 'E:/Games/Arcanum', exe: '' }]", "|E:/Games/Arcanum")]
    [InlineData("[{ ours: true, name: 'Arcanum', path: 'E:/Gone/Arcanum', exe: '' }]", "null")]
    // Only of what the menu wrote itself: an entry of GOG's with no program is a game that is gone.
    [InlineData("[{ name: 'Arcanum', path: 'E:/Games/Arcanum', exe: '' }]", "null")]
    // GOG's comes first, so with both there it is GOG's that is played.
    [InlineData("[{ name: 'Arcanum', path: 'C:/GOG Games/Arcanum', exe: 'C:/GOG Games/Arcanum/Arcanum.exe' }, { ours: true, name: 'Arcanum', path: 'E:/Games/Arcanum', exe: 'E:/Games/Arcanum/Arcanum.exe' }]", "C:/GOG Games/Arcanum/Arcanum.exe|C:/GOG Games/Arcanum")]
    // And a folder with nothing to run never hides a copy that can be played.
    [InlineData("[{ ours: true, name: 'Arcanum', path: 'E:/Games/Arcanum', exe: '' }, { name: 'Arcanum', path: 'C:/GOG Games/Arcanum', exe: 'C:/GOG Games/Arcanum/Arcanum.exe' }]", "C:/GOG Games/Arcanum/Arcanum.exe|C:/GOG Games/Arcanum")]
    public void What_was_written_down_is_found_while_it_is_still_there(string entries, string found)
    {
        Assert.Equal(found, Ask(Finding + entries + "))"));
    }

    [Theory]
    [InlineData("{ exe: 'E:/Games/Arcanum/Arcanum.exe', dir: 'E:/Games/Arcanum' }", "play|E:/Games/Arcanum/Arcanum.exe")]
    [InlineData("{ exe: '', dir: 'E:/Games/Arcanum' }", "open|E:/Games/Arcanum")]
    public void Pressing_plays_what_is_installed_or_opens_its_folder_when_nothing_starts_it(string where, string does)
    {
        Assert.Equal(
            does,
            Ask($"(function (d) {{ return d.act + '|' + d.run; }}(whatPressingItDoes({{ name: 'Arcanum', runs: '', folder: 'games/Arcanum' }}, {where}, 'D:/')))"));
    }

    [Fact]
    public void It_is_written_in_the_registry_and_read_back_from_it_for_real()
    {
        // Under a key of this test's own, in the registry of whoever runs the
        // suite, and taken away after: the writing and the reading are
        // Windows', and standing in for them would prove nothing about either.
        string key = "DiscWright-Test-" + Guid.NewGuid().ToString("N")[..8];
        string home = Path.Combine(_folder, "Games", "Arcanum");

        Directory.CreateDirectory(home);
        File.WriteAllText(Path.Combine(home, "Arcanum.exe"), "a game");

        try
        {
            string said = Ask(
                "(function () {\n"
                + $"    WHERE_FOLDER_GAMES_ARE_WRITTEN = 'Software' + BACKSLASH + '{key}' + BACKSLASH + 'Games';\n"
                + $"    var folder = {ThePageOnADiscOfASet.AsJScript(home)};\n"
                + "    var before = whereTheGameIs('Arcanum Of This Test');\n"
                + "    var wrote = writeAFolderGameDown(whatIsWrittenOfAFolderGame({ name: 'Arcanum Of This Test', plays: 'Arcanum.exe' }, folder));\n"
                + "    var after = whereTheGameIs('Arcanum Of This Test');\n"
                + "    var other = whereTheGameIs('Some Other Game Of This Test');\n"
                + "    var open = writeAFolderGameDown(whatIsWrittenOfAFolderGame({ name: 'Open Me Of This Test' }, folder));\n"
                + "    var opened = whereTheGameIs('Open Me Of This Test');\n"
                + "    return [String(before), wrote, after ? after.exe.substring(folder.length) + ' in ' + (after.dir === folder) : 'null', String(other),\n"
                + "        open, opened ? '[' + opened.exe + '] in ' + (opened.dir === folder) : 'null',\n"
                + "        whereTheLastFolderGameWent() === folder.replace(/[\\\\][^\\\\]*$/, ''),\n"
                + "        whatTheBigButtonSays({ name: 'Arcanum Of This Test' }), whatTheBigButtonSays({ name: 'Open Me Of This Test' }),\n"
                + "        whatTheBigButtonSays({ name: 'Some Other Game Of This Test' })].join('|');\n"
                + "}())");

            Assert.Equal(@"null|true|\Arcanum.exe in true|null|true|[] in true|true|Play|Open|Install", said);
        }
        finally
        {
            Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(@"Software\" + key, throwOnMissingSubKey: false);
        }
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
