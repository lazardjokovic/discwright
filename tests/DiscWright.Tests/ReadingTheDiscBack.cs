using DiscWright.Core;
using DiscWright.Machine;

namespace DiscWright.Tests;

/// <summary>
/// Comparing what came back off a disc with what was built.
/// </summary>
/// <remarks>
/// Tested with two folders rather than a disc, because the question is the
/// same one: does everything that was built appear, readable and unchanged,
/// somewhere else. A real disc adds nothing to it except minutes.
/// </remarks>
public class ReadingTheDiscBack : IDisposable
{
    private readonly string _root =
        APath.Combine(Path.GetTempPath(), "dw-check-" + Guid.NewGuid().ToString("N")[..8]);

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public void Says_what_went_wrong_in_words_somebody_can_act_on()
    {
        // What Lazar was told after burning disc one of two, word for word:
        //
        //     This disc is not the disc: 2 could not be read off the disc.
        //
        // The reading was right. Two files on that CD-RW really had gone
        // bad, and he could not tell from this which two, or 2 of what: the
        // figure reads as a disc number sitting where a disc number would be.
        //
        // And on 2026-11-10, the other half: D: could not read one file of a
        // worn CD-RW, Windows logged seven bad blocks on D: while it tried,
        // and VSO Inspector read the same disc as good in E:. So a disc whose
        // only trouble is reading says which drive could not read it, and
        // that another drive may.
        DiscCheck check = new(
            7,
            [@"setup_hollow_knight.exe.dwpart01", @"AUTORUN\background.png"],
            [],
            [],
            [],
            null) { ReadIn = "D:" };

        Assert.Equal(
            "D: could not read 2 files back, even on a second try: "
                + @"setup_hollow_knight.exe.dwpart01, AUTORUN\background.png."
                + " A worn rewritable can read in one drive and not another, so this disc may work elsewhere,"
                + " but do not rely on it. Burn it again, ideally on a fresh disc.",
            check.InWords);
    }

    [Fact]
    public void A_disc_with_more_wrong_than_reading_is_still_called_wrong()
    {
        // A file that came back different is not a drive's trouble reading:
        // the disc holds the wrong bytes.
        DiscCheck check = new(5, ["a.bin"], [], [], ["b.bin"], null) { ReadIn = "D:" };

        Assert.StartsWith("This disc is not the disc it was meant to be:", check.InWords, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reads_a_file_a_second_time_before_calling_it_unreadable()
    {
        string built = Folder("built", ("piece.bin", "abc"));
        string disc = Folder("disc", ("piece.bin", "abc"));

        DiscCheck check = await TheDiscAgainstWhatWasBuilt.Check(
            disc, built, new WindowsFileSystem(), new FailsTheDiscOnce(disc), null, default);

        Assert.True(check.Good, check.InWords);
    }

    [Fact]
    public async Task Calls_a_file_unreadable_when_the_second_try_fails_too_and_names_the_drive()
    {
        string built = Folder("built", ("piece.bin", "abc"));
        string disc = Folder("disc", ("piece.bin", "abc"));

        DiscCheck check = await TheDiscAgainstWhatWasBuilt.Check(
            disc, built, new WindowsFileSystem(), new FailsTheDiscOnce(disc, times: 2), null, default);

        Assert.Equal(["piece.bin"], check.Unreadable);

        // Not a drive root here, so the folder it was read in stands for it.
        Assert.Equal(disc, check.ReadIn);
        Assert.StartsWith(disc + " could not read 1 file back, even on a second try: piece.bin.", check.InWords, StringComparison.Ordinal);
    }

    [Fact]
    public void Names_a_drive_by_its_letter_and_anything_else_by_its_folder()
    {
        Assert.Equal("D:", TheDiscAgainstWhatWasBuilt.TheDriveOf(@"D:\"));
        Assert.Equal("E:", TheDiscAgainstWhatWasBuilt.TheDriveOf("E:"));
        Assert.Equal(@"C:\stage\disc", TheDiscAgainstWhatWasBuilt.TheDriveOf(@"C:\stage\disc"));
    }

    /// <summary>The real hasher, except that one file on the disc takes a while to open, as Defender makes a big program do.</summary>
    /// <remarks>
    /// It opens once the wait has been said twice, and not after so many
    /// seconds. The wait is counted by a timer, and on a machine with few
    /// processors and every test running the timer comes late: on GitHub's
    /// Linux one it was said once in two and a half seconds, 1 January 2027.
    /// A wait never said at all ends after a minute, and the test says so.
    /// </remarks>
    private sealed class SlowToOpen(string disc, string name, EverythingItSaid<CheckProgress> said) : IHasher
    {
        public string Sha256(string path, CancellationToken ct) => Sha256(path, null, ct);

        public string Sha256(string path, IProgress<long>? read, CancellationToken ct)
        {
            if (string.Equals(path, APath.Combine(disc, name), StringComparison.OrdinalIgnoreCase))
            {
                SpinWait.SpinUntil(SaidTwice, TimeSpan.FromMinutes(1));
            }

            return new Sha256Hasher().Sha256(path, read, ct);
        }

        private bool SaidTwice()
        {
            lock (said.Heard)
            {
                return said.Heard.Count(each => each.Waited > 0) >= 2;
            }
        }
    }

    /// <summary>The real hasher, except that reading under the disc fails the first few times.</summary>
    private sealed class FailsTheDiscOnce(string disc, int times = 1) : IHasher
    {
        private int _failed;

        public string Sha256(string path, CancellationToken ct) => Sha256(path, null, ct);

        public string Sha256(string path, IProgress<long>? read, CancellationToken ct)
        {
            if (path.StartsWith(disc, StringComparison.OrdinalIgnoreCase) && _failed < times)
            {
                _failed++;
                throw new IOException("The request could not be performed because of an I/O device error.");
            }

            return new Sha256Hasher().Sha256(path, read, ct);
        }
    }

    [Fact]
    public void Names_the_first_few_and_counts_the_rest()
    {
        // A disc that has gone wrong has usually gone wrong in hundreds of
        // files at once, and this goes in a box somebody reads rather than a
        // log somebody searches.
        DiscCheck check = new(0, [], ["a", "b", "c", "d", "e"], [], [], null);

        Assert.Equal(
            "This disc is not the disc it was meant to be: 5 files did not reach it. a, b, c, and 2 more.",
            check.InWords);
    }

    [Fact]
    public void Counts_one_file_as_one_file()
    {
        DiscCheck check = new(3, [], [], [], ["one.bin"], null);

        Assert.Contains("1 file came back different", check.InWords, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_a_good_disc_is_good()
    {
        string built = Folder("built", ("setup_a_game.exe", "one"), (@"AUTORUN\menu.hta", "two"));
        string disc = Folder("disc", ("setup_a_game.exe", "one"), (@"AUTORUN\menu.hta", "two"));

        DiscCheck check = await Check(disc, built);

        Assert.True(check.Good);
        Assert.Equal(2, check.Matched);
        Assert.Contains("exactly what was built", check.InWords, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Catches_a_file_that_never_reached_the_disc()
    {
        string built = Folder("built", ("one.bin", "a"), ("two.bin", "b"));
        string disc = Folder("disc", ("one.bin", "a"));

        DiscCheck check = await Check(disc, built);

        Assert.False(check.Good);
        Assert.Equal(["two.bin"], check.Missing);
        // Counted with the word on it and named, because "1" on its own
        // says nothing, not even 1 of what.
        Assert.Contains("1 file did not reach it", check.InWords, StringComparison.Ordinal);
        Assert.Contains("two.bin", check.InWords, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Catches_a_file_that_came_back_different()
    {
        string built = Folder("built", ("one.bin", "what was built"));
        string disc = Folder("disc", ("one.bin", "what came back!"));

        DiscCheck check = await Check(disc, built);

        Assert.False(check.Good);
        Assert.Equal(["one.bin"], check.Wrong);
        Assert.Contains("came back different", check.InWords, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Catches_a_file_of_the_wrong_size_without_reading_it()
    {
        string built = Folder("built", ("one.bin", "the whole thing"));
        string disc = Folder("disc", ("one.bin", "half"));

        DiscCheck check = await Check(disc, built);

        // A wrong size is the same answer for none of the reading time, which
        // on a full disc is minutes.
        Assert.False(check.Good);
        Assert.Equal(["one.bin"], check.Wrong);
    }

    [Fact]
    public async Task Does_not_mind_something_extra_that_was_already_there()
    {
        string built = Folder("built", ("one.bin", "a"));
        string disc = Folder("disc", ("one.bin", "a"), ("something else.txt", "not ours"));

        DiscCheck check = await Check(disc, built);

        // Something extra does not make the disc wrong. Everything that was
        // meant to be there being there does make it right.
        Assert.True(check.Good);
        Assert.Equal(["something else.txt"], check.Unexpected);
        Assert.Contains("already on the disc", check.InWords, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Says_so_when_the_disc_cannot_be_read_at_all()
    {
        string built = Folder("built", ("one.bin", "a"));

        DiscCheck check = await Check(APath.Combine(_root, "no such drive"), built);

        Assert.False(check.Good);
        Assert.NotNull(check.WhyNot);
    }

    [Fact]
    public async Task Says_which_file_it_is_on()
    {
        string built = Folder("built", ("one.bin", "a"), ("two.bin", "b"), ("three.bin", "c"));
        string disc = Folder("disc", ("one.bin", "a"), ("two.bin", "b"), ("three.bin", "c"));

        EverythingItSaid<CheckProgress> said = new();
        await Check(disc, built, said);

        // Hashing a full disc takes minutes, and a still window is how somebody
        // decides it has hung. Each file is named as it starts, and again as
        // its bytes come off the disc.
        Assert.Equal([1, 1, 2, 2, 3, 3], said.Heard.Select(each => each.Done));
        Assert.Equal(1, said.Heard[^1].HowFar);
    }

    [Fact]
    public async Task Moves_inside_one_big_file_by_the_bytes_it_has_read()
    {
        // The owner watched "checking the disc, 5 of 41" sit still for two
        // and a half minutes on a 600 MB piece on 2026-11-10. A 40 MB file
        // here is read in 8 MB steps, and every step moves the number.
        byte[] big = new byte[40 * 1024 * 1024];
        string built = APath.Combine(_root, "built");
        string disc = APath.Combine(_root, "disc");
        Directory.CreateDirectory(built);
        Directory.CreateDirectory(disc);
        File.WriteAllBytes(APath.Combine(built, "piece.bin"), big);
        File.WriteAllBytes(APath.Combine(disc, "piece.bin"), big);

        EverythingItSaid<CheckProgress> said = new();
        await Check(disc, built, said);

        int[] percents = [.. said.Heard.Select(each => each.Percent)];

        Assert.True(percents.Distinct().Count() >= 5, "it moved only to " + string.Join(", ", percents));
        Assert.Equal(percents.Order(), percents);
        Assert.All(said.Heard, each => Assert.Equal(1, each.Done));
    }

    [Fact]
    public async Task Counts_the_seconds_while_a_file_is_slow_to_open_and_stops_once_it_comes()
    {
        // Hollow Knight on a DVD-R, 11 December 2026: "0%, file 4 of 100" for
        // 103 seconds, all of them spent waiting for Windows Defender to read
        // the 1.2 GB installer through before anybody could open it. Here the
        // disc's copy opens once the wait has been said twice, and it is said
        // from a fifth of a second.
        string built = Folder("built", ("one.bin", "a"), ("setup.exe", "b"), ("three.bin", "c"));
        string disc = Folder("disc", ("one.bin", "a"), ("setup.exe", "b"), ("three.bin", "c"));

        EverythingItSaid<CheckProgress> said = new();
        DiscCheck check = await TheDiscAgainstWhatWasBuilt.Check(
            disc, built, new WindowsFileSystem(), new SlowToOpen(disc, "setup.exe", said), said, default,
            sayAWaitAfter: TimeSpan.FromMilliseconds(200));

        Assert.True(check.Good, check.InWords);

        CheckProgress[] heard = [.. said.Heard];
        CheckProgress[] waits = [.. heard.Where(each => each.Waited > 0)];

        Assert.True(waits.Length >= 2, "the wait was said " + waits.Length + " times");
        Assert.All(waits, each => Assert.Equal("setup.exe", each.File));

        // It counts up, and the bar does not move for a wait: it stands where
        // the file began, which is all the bytes of the file before it.
        Assert.Equal(waits.Select(each => each.Waited).Order(), waits.Select(each => each.Waited));
        Assert.All(waits, each => Assert.Equal(1, each.BytesDone));

        // Nothing is said about waiting once the file has started to come off,
        // nor about any other file.
        int lastWait = Array.FindLastIndex(heard, each => each.Waited > 0);
        int itCame = Array.FindIndex(heard, each => each.File == "setup.exe" && each.BytesDone > 1);
        Assert.True(lastWait < itCame, "a wait was said after the file had begun to arrive");
        Assert.Equal(0, heard[^1].Waited);
    }

    [Fact]
    public async Task Says_nothing_about_waiting_when_every_file_opens_at_once()
    {
        string built = Folder("built", ("one.bin", "a"), ("two.bin", "b"));
        string disc = Folder("disc", ("one.bin", "a"), ("two.bin", "b"));

        EverythingItSaid<CheckProgress> said = new();
        await TheDiscAgainstWhatWasBuilt.Check(
            disc, built, new WindowsFileSystem(), new Sha256Hasher(), said, default,
            sayAWaitAfter: TimeSpan.FromMilliseconds(500));

        Assert.All(said.Heard, each => Assert.Equal(0, each.Waited));
    }

    [Fact]
    public async Task A_disc_checked_against_its_own_list_says_the_wait_too()
    {
        // The other way a disc is checked, walking a set after opening the
        // project: counted in files, so the bytes only end the wait.
        string disc = Folder("disc", ("one.bin", "a"), ("setup.exe", "b"));
        File.WriteAllText(
            APath.Combine(disc, ChecksumList.FileName),
            "# DiscWright checksum list for A DISC\n# 2 files, 2 bytes, SHA-256, sha256sum format.\n#\n"
                + new Sha256Hasher().Sha256(APath.Combine(disc, "one.bin"), default) + " *one.bin\n"
                + new Sha256Hasher().Sha256(APath.Combine(disc, "setup.exe"), default) + " *setup.exe\n");

        EverythingItSaid<CheckProgress> said = new();
        DiscCheck check = await TheDiscAgainstItsOwnList.Check(
            disc, new WindowsFileSystem(), new SlowToOpen(disc, "setup.exe", said), said, default,
            sayAWaitAfter: TimeSpan.FromMilliseconds(200));

        Assert.True(check.Good, check.InWords);
        CheckProgress[] waits = [.. said.Heard.Where(each => each.Waited > 0)];
        Assert.True(waits.Length >= 2, "the wait was said " + waits.Length + " times");
        Assert.All(waits, each => Assert.Equal("setup.exe", each.File));
        Assert.Equal(0, said.Heard[^1].Waited);
    }

    [Fact]
    public void Says_how_long_it_has_waited_and_why_a_big_file_can_take_that_long()
    {
        Assert.Equal(
            "checking the disc, 0%, file 4 of 100: setup_hollow_knight.exe, waiting 45 s for Windows to let it be read."
                + " A big file is checked for viruses first, which can take a minute or two.",
            new CheckProgress(4, 100, "setup_hollow_knight.exe", 3, 1000, Waited: 45).ToString());
        Assert.Equal(
            "checking the disc, 2 of 4: x, waiting 3 s for Windows to let it be read."
                + " A big file is checked for viruses first, which can take a minute or two.",
            new CheckProgress(2, 4, "x", Waited: 3).ToString());
    }

    [Fact]
    public void Says_the_percentage_first_and_never_says_100_before_it_ends()
    {
        Assert.Equal(
            "checking the disc, 39%, file 5 of 41: setup.exe.dwpart01",
            new CheckProgress(5, 41, "setup.exe.dwpart01", 390, 1000).ToString());
        Assert.Equal(99, new CheckProgress(41, 41, "last", 1000, 1000).Percent);
        Assert.Equal(1.0, new CheckProgress(41, 41, "last", 1000, 1000).HowFar);

        // Without bytes, as before: by the files.
        Assert.Equal("checking the disc, 2 of 4: x", new CheckProgress(2, 4, "x").ToString());
        Assert.Equal(0.5, new CheckProgress(2, 4, "x").HowFar);
    }

    // ------------------------------------------------------------------ helpers

    private static Task<DiscCheck> Check(string disc, string built, IProgress<CheckProgress>? progress = null) =>
        TheDiscAgainstWhatWasBuilt.Check(
            disc, built, new WindowsFileSystem(), new Sha256Hasher(), progress, default);

    private string Folder(string name, params (string Path, string Contents)[] files)
    {
        string folder = APath.Combine(_root, name);

        foreach ((string path, string contents) in files)
        {
            string full = APath.Combine(folder, path);
            Directory.CreateDirectory(APath.GetDirectoryName(full)!);
            File.WriteAllText(full, contents);
        }

        return folder;
    }
}
