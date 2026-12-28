using System.Diagnostics;
using System.Text;

namespace DiscWright.Tests;

/// <summary>
/// A game on several discs installed as one thing: one word on the button,
/// one bar from the first disc to the end of the install, and the copy the
/// installer was put together in removed by itself.
/// </summary>
/// <remarks>
/// The owner's rule of 18 December 2026, after seeing a set installed with a
/// button that said "Install disc 1 of 2" and a bar that filled once for
/// every disc and once more for the installer. The decisions are asked of
/// <c>menu.js</c> by <c>cscript</c>. The page is proved where each kind of
/// set is: <see cref="ASetInstalledQuietly"/> and
/// <see cref="AFolderOnASetInstalled"/>.
/// </remarks>
public sealed class ASetInstalledAsOne : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwone_" + Guid.NewGuid().ToString("N")[..8]);

    public ASetInstalledAsOne()
    {
        File.Copy(TheMenusFiles.AsBuilt("menu.js"), Directory.CreateDirectory(_folder).FullName + @"\menu.js");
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

    [Theory]
    // With an installer to run afterwards the discs are six tenths of the bar.
    [InlineData("0, 1000, false, 0, true, 0", "0")]
    [InlineData("500, 1000, false, 0, true, 0", "30")]
    [InlineData("1000, 1000, false, 0, true, 0", "60")]
    // More than there is, which a file read twice would give, is not past the discs' share.
    [InlineData("5000, 1000, false, 0, true, 0", "60")]
    // The installing is the rest of it, and goes on from where the discs left the bar.
    [InlineData("0, 0, true, 0, true, 60", "60")]
    [InlineData("0, 0, true, 50, true, 60", "80")]
    [InlineData("0, 0, true, 95, true, 60", "98")]
    // Never a hundred while anything is still going on.
    [InlineData("0, 0, true, 100, true, 60", "99")]
    // Nobody can tell how far the installer is: the bar waits where the discs left it.
    [InlineData("0, 0, true, -1, true, 60", "60")]
    // A folder of game files has no installer, and its discs are the whole bar.
    [InlineData("500, 1000, false, 0, false, 0", "50")]
    [InlineData("1000, 1000, false, 0, false, 0", "99")]
    // Never behind where it was drawn.
    [InlineData("100, 1000, false, 0, true, 48", "48")]
    [InlineData("0, 0, true, 10, true, 70", "70")]
    // Nothing known of the set's size is nothing drawn, and no dividing by it.
    [InlineData("10, 0, false, 0, true, 0", "0")]
    public void The_one_bar_is_the_discs_and_then_the_installing(string asked, string percent)
    {
        Assert.Equal(percent, Ask($"String(howFarASetIs({asked}))"));
    }

    [Theory]
    // Disc 2 is about to be read, with one of its files here already from before a pause.
    // The copy counts that one itself as it goes past it, so it is not counted here as well.
    [InlineData("2", "10 of 1000")]
    // Disc 1 about to be read again: its file is the copy's to count, disc 2's is not.
    [InlineData("1", "300 of 1000")]
    // No disc about to be read, as when one has just finished: everything here counts.
    [InlineData("undefined", "310 of 1000")]
    [InlineData("3", "310 of 1000")]
    public void What_is_here_from_the_disc_about_to_be_read_is_left_for_the_copy_to_count(string disc, string says)
    {
        Assert.Equal(
            says,
            Ask("(function (there) { var is = howMuchOfASetIsHere("
                + "[{ disc: 1, path: 'a', bytes: 10 }, { disc: 2, path: 'b', bytes: 300 }, { disc: 2, path: 'c', bytes: 690 }], [],"
                + " function (p) { return there.hasOwnProperty(p) ? there[p] : -1; }, " + disc + ");"
                + " return is.read + ' of ' + is.all; }({ a: 10, b: 300 }))"));
    }

    [Fact]
    public void A_piece_already_put_together_still_counts_when_its_disc_is_read_again()
    {
        // Its piece is gone, used and deleted, so the copy has nothing here
        // to count for it: it stays counted.
        Assert.Equal(
            "700 of 710",
            Ask("(function (there) { var is = howMuchOfASetIsHere("
                + "[{ disc: 1, path: 'x.01', bytes: 300 }, { disc: 2, path: 'x.02', bytes: 400 }, { disc: 2, path: 'a', bytes: 10 }],"
                + " [{ path: 'x', bytes: 700, pieces: ['x.01', 'x.02'] }],"
                + " function (p) { return there.hasOwnProperty(p) ? there[p] : -1; }, 2);"
                + " return is.read + ' of ' + is.all; }({ x: 700 }))"));
    }

    [Theory]
    // By the bytes, and not by how many files: two small files of three are not two thirds.
    [InlineData("[{ path: 'a', bytes: 10 }, { path: 'b', bytes: 10 }, { path: 'c', bytes: 980 }], [], { a: 10, b: 10 }", "20 of 1000")]
    [InlineData("[{ path: 'a', bytes: 10 }, { path: 'c', bytes: 980 }], [], {}", "0 of 990")]
    // A file that is there and the wrong size has not arrived.
    [InlineData("[{ path: 'a', bytes: 10 }, { path: 'c', bytes: 980 }], [], { a: 10, c: 400 }", "10 of 990")]
    // A piece whose finished file is whole was used and deleted, and counts.
    [InlineData("[{ path: 'x.01', bytes: 300 }, { path: 'x.02', bytes: 400 }, { path: 'a', bytes: 10 }], [{ path: 'x', bytes: 700, pieces: ['x.01', 'x.02'] }], { x: 700 }", "700 of 710")]
    // And a piece that is there counts before its file is put together.
    [InlineData("[{ path: 'x.01', bytes: 300 }, { path: 'x.02', bytes: 400 }], [{ path: 'x', bytes: 700, pieces: ['x.01', 'x.02'] }], { 'x.01': 300 }", "300 of 700")]
    public void What_has_come_off_the_discs_is_counted_in_bytes(string set, string says)
    {
        // See below for a disc about to be read, which is left out.
        string[] parts = SplitTheLast(set);

        Assert.Equal(
            says,
            Ask($"(function (there) {{ var is = howMuchOfASetIsHere({parts[0]}, function (p) {{ return there.hasOwnProperty(p) ? there[p] : -1; }}); return is.read + ' of ' + is.all; }}({parts[1]}))"));
    }

    [Theory]
    [InlineData("'Big Game', 48, 0", "Installing Big Game. 48%.")]
    [InlineData("'Big Game', 0, 0", "Installing Big Game. 0%.")]
    [InlineData("'Big Game', 48, 2", "Put disc 2 in. Installing carries on by itself once it is there.")]
    [InlineData("'Big Game', 48, 0, 'About 2 minutes left on this disc.'", "Installing Big Game. 48%. About 2 minutes left on this disc.")]
    // A disc waited for is the one thing to say, whatever the last one had left.
    [InlineData("'Big Game', 48, 2, 'About 2 minutes left on this disc.'", "Put disc 2 in. Installing carries on by itself once it is there.")]
    public void While_the_discs_are_read_the_line_says_installing_and_asks_for_the_next_disc(string asked, string says)
    {
        Assert.Equal(says, Ask($"whatASetSaysAsOne({asked})"));
    }

    [Theory]
    // A real CD, 23 December 2026: 690 MB at 6 MB a second.
    [InlineData(22, 6, 690, "About 2 minutes left on this disc.")]
    [InlineData(100, 6, 690, "Less than a minute left on this disc.")]
    // Too few looks to say anything by.
    [InlineData(10, 6, 690, "")]
    // Nothing read, so no speed.
    [InlineData(60, 0, 690, "")]
    // A big disc in a slow drive.
    [InlineData(300, 5, 8000, "About 22 minutes left on this disc.")]
    public void While_a_disc_is_read_it_is_said_how_long_that_disc_has_left(int seconds, int each, int disc, string says)
    {
        Assert.Equal(says, Ask(
            "(function () { var looks = [], s; for (s = 0; s < " + seconds + "; s++) { "
            // Drawn twice a second, which is not two looks.
            + "aDiscIsLookedAt(looks, s * 1000, s * " + each + "); aDiscIsLookedAt(looks, s * 1000 + 500, s * " + each + "); } "
            + "return howLongADiscHasLeft(looks, " + disc + "); }())"));
    }

    [Theory]
    [InlineData("[1000, 5], [2000, 9]", "1000:5 2000:9")]
    // Drawn again within the second.
    [InlineData("[1000, 5], [1500, 7], [2000, 9]", "1000:5 2000:9")]
    // Between two files the count goes back for a moment.
    [InlineData("[1000, 5], [2000, 3], [3000, 9]", "1000:5 3000:9")]
    // Windows would not say how much was read.
    [InlineData("[1000, -1], [2000, -1]", "")]
    public void A_look_at_a_disc_is_kept_once_a_second_and_never_backwards(string looks, string kept)
    {
        Assert.Equal(kept, Ask(
            "(function (all) { var k = [], o = [], i; for (i = 0; i < all.length; i++) { aDiscIsLookedAt(k, all[i][0], all[i][1]); } "
            + "for (i = 0; i < k.length; i++) { o.push(k[i].at + ':' + k[i].read); } return o.join(' '); }([" + looks + "]))"));
    }

    [Fact]
    public void While_the_discs_are_read_nothing_is_said_of_copying()
    {
        foreach (string says in new[] { Ask("whatASetSaysAsOne('Big Game', 48, 0)"), Ask("whatASetSaysAsOne('Big Game', 48, 2)"), Ask("whatASetSaysBeforeAsOne({ ok: 0, total: 3 }, 2)") })
        {
            Assert.DoesNotContain("cop", says, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("file", says, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    // What a quiet install says of itself, with the whole bar's figure in place of its own.
    [InlineData("whatAQuietInstallSays('Big Game', 2, 50000000, 47, false, 'About 2 minutes left.')", "78, 'About 2 minutes left.'", "Installing Big Game. 78%. About 2 minutes left.")]
    [InlineData("whatAQuietInstallSays('Big Game', 2, 50000000, 47, false, '')", "78, ''", "Installing Big Game. 78%.")]
    // Before the installer has begun there is no time to say, and nothing about a disc: it runs off the hard drive.
    [InlineData("whatAQuietInstallSays('Big Game', 0, 0, 0, false, 'About 2 minutes left.')", "60, 'About 2 minutes left.'", "Installing Big Game. 60%.")]
    [InlineData("whatAQuietInstallSays('Big Game', 2, 50000000, -1, false, '')", "60, ''", "Installing Big Game. 60%.")]
    // Windows' question and the end are said as they are.
    [InlineData("whatAQuietInstallSays('Big Game', 1, 2000000, 0, false, '')", "60, ''", "Windows asks whether the installer may make changes. Installing starts when you say Yes.")]
    [InlineData("whatAQuietInstallSays('Big Game', 2, 50000000, 96, false, '')", "98, ''", "Installing Big Game. Nearly done.")]
    public void Once_the_installer_runs_the_line_carries_the_whole_bars_figure(string now, string rest, string says)
    {
        Assert.Equal(says, Ask($"whatASetsQuietInstallSays('Big Game', {now}, {rest})"));
    }

    [Theory]
    [InlineData("{ ok: 0, total: 3 }, 2", "It comes on 2 discs. Install asks for each in turn.")]
    [InlineData("{ ok: 0, total: 3 }, 4, [3, 4]", "It is on discs 3 and 4. Install asks for each in turn.")]
    [InlineData("{ ok: 1, total: 3 }, 2", "Part of it has been read off the discs already. Install carries on from there.")]
    [InlineData("{ ok: 3, total: 3, complete: true }, 2", "Every disc has been read. Install finishes it.")]
    [InlineData("{ ok: 3, total: 3, pending: 1 }, 2", "Every disc has been read. Install finishes it.")]
    [InlineData("null, 2", "This disc says it is part of a set, but its list of files is missing.")]
    [InlineData("{ ok: 0, total: 0 }, 2", "This disc says it is part of a set, but its list of files is missing.")]
    public void Before_it_is_pressed_the_line_says_that_discs_will_be_asked_for(string asked, string says)
    {
        Assert.Equal(says, Ask($"whatASetSaysBeforeAsOne({asked})"));
    }

    [Theory]
    [InlineData("true, 'D:\\Games\\X', true", "true")]
    // After an install that failed it stays, so the discs are not fed in again.
    [InlineData("false, 'D:\\Games\\X', true", "false")]
    [InlineData("null, 'D:\\Games\\X', true", "false")]
    // Not asked about in this window, and not a folder the menu may remove.
    [InlineData("true, '', true", "false")]
    [InlineData("true, 'D:\\Games\\X', false", "false")]
    public void The_copy_is_removed_by_itself_only_after_a_good_install(string asked, string removed)
    {
        Assert.Equal(removed, Ask($"String(aSetsCopyIsRemovedByItself({asked}))"));
    }

    private static string[] SplitTheLast(string set)
    {
        int at = set.LastIndexOf(", {", StringComparison.Ordinal);

        return [set[..at], set[(at + 2)..]];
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
