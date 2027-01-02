using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.Machine;

namespace DiscWright.Tests;

/// <summary>
/// The image on Linux: what DiscWright makes of xorriso's words, with them
/// played back, and the real xorriso with its image read by the records.
/// </summary>
/// <remarks>
/// The words are the ones xorriso 1.5.6 printed on Ubuntu, on 15 November
/// 2026 and 2 January 2027. What is on an image is read from its records and
/// never asked of xorriso, which reported a name whole that stood there cut.
/// </remarks>
[SupportedOSPlatform("linux")]
public sealed class MakingAnImageOnLinux : IDisposable
{
    private static readonly string[] ItWorked =
    [
        "xorriso 1.5.6 : RockRidge filesystem manipulator, libburnia project.",
        "",
        "Drive current: -outdev 'stdio:/tmp/x.iso'",
        "Added to ISO image: directory '/'='/tmp/x'",
        "xorriso : UPDATE :       2 files added in 1 seconds",
        "ISO image produced: 184 sectors",
        "Writing to 'stdio:/tmp/x.iso' completed successfully."
    ];

    private static readonly string[] TheDriveIsFull =
    [
        "xorriso 1.5.6 : RockRidge filesystem manipulator, libburnia project.",
        "Media summary: 0 sessions, 0 data blocks, 0 data, 49.9m free",
        "xorriso : UPDATE :       2 files added in 1 seconds",
        "xorriso : FAILURE : Image size 58777s exceeds free space on media 25600s",
        "libisofs: MISHAP : Image write cancelled",
        "xorriso : NOTE : -return_with SORRY 32 triggered by problem severity FAILURE"
    ];

    private static readonly string[] AFileItMayNotRead =
    [
        "Media status : is blank",
        "libisofs: FAILURE : Access to file is not allowed",
        "xorriso : FAILURE : Grafting failed:  '/a.bin' = '/home/somebody/disc/a.bin'",
        "xorriso : aborting : -abort_on 'FAILURE' encountered 'FAILURE'"
    ];

    private readonly string _room = Path.Combine(Path.GetTempPath(), "dw-image-" + Guid.NewGuid().ToString("N")[..8]);

    public MakingAnImageOnLinux()
    {
        Put("autorun.inf", "[autorun]"u8.ToArray());
        Put("AUTORUN/menu.hta", "<html></html>"u8.ToArray());
    }

    private string Stage => Path.Combine(_room, "disc");

    private string Image => Path.Combine(_room, "HOLLOW KNIGHT.iso");

    public void Dispose() => Directory.Delete(_room, recursive: true);

    // ------------------------------------------------- xorriso played back

    [Fact]
    public async Task Xorriso_is_asked_for_exactly_what_was_measured()
    {
        PlayedBack xorriso = new(0, ItWorked);
        await Make(xorriso, number: 2, of: 3);

        Assert.Equal(
            [
                "xorriso", "-as", "mkisofs", "-input-charset", "UTF-8", "-iso-level", "3", "-J", "-joliet-long", "-joliet-utf16",
                "-r", "-V", "Hollow_Knight_D2", "-o", Image, Stage
            ],
            Assert.Single(xorriso.Runs));
    }

    [Fact]
    public async Task One_that_came_with_the_program_is_started_where_it_is()
    {
        PlayedBack xorriso = new(0, ItWorked);
        await new XorrisoImageMaker(new WindowsFileSystem(), xorriso, "/opt/discwright/xorriso")
            .Make(Stage, Image, "Hollow Knight", false, 1, 1, null, default);

        Assert.Equal("/opt/discwright/xorriso", Assert.Single(xorriso.Runs)[0]);
    }

    [Fact]
    public async Task How_far_it_is_is_said_in_blocks_and_ends_on_all_of_them()
    {
        EverythingItSaid<ImageProgress> heard = new();
        await Make(new PlayedBack(0, "xorriso : UPDATE :  35.00% done", "xorriso : UPDATE :  71.50% done, estimate finish Sun Nov 15"), heard);

        Assert.Equal(3, heard.Heard.Count);
        Assert.Equal(0.35, heard.Heard[0].HowFar, 2);
        Assert.Equal(0.715, heard.Heard[1].HowFar, 2);
        Assert.Equal(1, heard.Heard[2].HowFar);

        // A small disc is done before it says any of that.
        heard = new();
        await Make(new PlayedBack(0, ItWorked), heard);
        Assert.Equal(1, Assert.Single(heard.Heard).HowFar);
    }

    [Fact]
    public async Task A_full_drive_is_said_as_that_and_no_half_image_stays()
    {
        Refusal no = Refused(await Make(new PlayedBack(32, TheDriveIsFull)));

        Assert.Equal("The image could not be written", no.Headline);
        Assert.Contains("ran out of room", no.Because, StringComparison.Ordinal);
        Assert.Contains("Image size 58777s exceeds free space", no.Because, StringComparison.Ordinal);
        Assert.False(File.Exists(Image));
    }

    [Fact]
    public async Task Anything_else_is_said_in_its_own_words_without_its_greeting()
    {
        Refusal no = Refused(await Make(new PlayedBack(5, AFileItMayNotRead)));

        Assert.Contains("/home/somebody/disc/a.bin", no.Because, StringComparison.Ordinal);
        Assert.DoesNotContain("Media status", no.Because, StringComparison.Ordinal);
        Assert.DoesNotContain("aborting", no.Because, StringComparison.Ordinal);
        Assert.False(File.Exists(Image));

        // No line is marked: the end of it is where a reason would be.
        no = Refused(await Make(new PlayedBack(1, [.. Enumerable.Range(1, 40).Select(each => $"line {each}.")])));
        Assert.Contains("line 36.", no.Because, StringComparison.Ordinal);
        Assert.Contains("line 40.", no.Because, StringComparison.Ordinal);
        Assert.DoesNotContain("line 35.", no.Because, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_name_it_would_change_stops_it_before_anything_is_touched()
    {
        Put("Extras/" + new string('a', 100) + ".txt", [1]);
        await File.WriteAllTextAsync(Image, "the one from last time");
        PlayedBack xorriso = new(0, ItWorked);

        Refusal no = Refused(await Make(xorriso));

        Assert.Equal("The image could not keep every name on this disc", no.Headline);
        Assert.EndsWith(".txt is 104 characters long, and an image made on this system holds 103.", no.Because, StringComparison.Ordinal);
        Assert.Empty(xorriso.Runs);
        Assert.Equal("the one from last time", await File.ReadAllTextAsync(Image));
    }

    [Fact]
    public async Task Without_xorriso_it_says_what_to_type()
    {
        PlayedBack xorriso = new(0, ItWorked) { IsThere = false };
        Refusal no = Refused(await Make(xorriso));

        Assert.Equal("xorriso is not installed", no.Headline);
        Assert.Contains(no.Figures, each => each.Value == "sudo apt install xorriso");
        Assert.Empty(xorriso.Runs);
    }

    [Fact]
    public async Task An_empty_folder_is_no_disc()
    {
        Directory.Delete(Stage, recursive: true);
        Directory.CreateDirectory(Stage);

        Assert.Equal("There is nothing to put on a disc", Refused(await Make(new PlayedBack(0, ItWorked))).Headline);
    }

    [Fact]
    public async Task Stopped_part_way_it_leaves_no_half_image()
    {
        using CancellationTokenSource stop = new();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Make(new PlayedBack(0, ItWorked) { Meanwhile = stop.Cancel }, ct: stop.Token));
        Assert.False(File.Exists(Image));
    }

    [Fact]
    public void A_percentage_is_read_the_same_where_people_write_a_comma()
    {
        CultureInfo before = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sr-Latn-RS");
            Assert.Equal(0.3519, WhatXorrisoSaid.HowFar("xorriso : UPDATE :  35.19% done")!.Value, 6);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }

        Assert.Null(WhatXorrisoSaid.HowFar("xorriso : UPDATE :       2 files added in 1 seconds"));
        Assert.Null(WhatXorrisoSaid.HowFar("50% done"));
    }

    // ----------------------------------------------------- the real xorriso

    [Fact]
    public async Task Every_name_and_every_byte_is_on_the_image()
    {
        byte[] installer = new byte[300_000];
        new Random(2027).NextBytes(installer);
        string longest = new string('n', 99) + ".txt";

        Put("setup_hollow_knight.exe", installer);
        Put("Caf\u00e9/\u30b2\u30fc\u30e0.txt", [1]);
        Put("Extras/game \ud83c\udfae.txt", [1]);
        Put("Extras/plus+ =,[]{}~!@#$%^&().txt", [1]);
        Put("Extras/" + longest, [1]);

        MadeImage made = Assert.IsType<Outcome<MadeImage>.Ok>(await Make(new RunningPrograms())).Value;
        IReadOnlyList<TheJolietRecords.Recorded> onIt = TheJolietRecords.FilesIn(Image);

        Assert.Equal(
            new[]
            {
                "AUTORUN/menu.hta", "Caf\u00e9/\u30b2\u30fc\u30e0.txt", "Extras/game \ud83c\udfae.txt", "Extras/plus+ =,[]{}~!@#$%^&().txt",
                "Extras/" + longest, "autorun.inf", "setup_hollow_knight.exe"
            }.Order(StringComparer.Ordinal),
            onIt.Select(each => each.Path).Order(StringComparer.Ordinal));
        Assert.Equal(installer, TheJolietRecords.BytesOf(Image, onIt.Single(each => each.Path == "setup_hollow_knight.exe")));
        Assert.Equal("Hollow_Knight", TheJolietRecords.VolumeNameOf(Image));
        Assert.Equal(new FileInfo(Image).Length, made.Bytes);
    }

    /// <summary>Why these rules are there: the day xorriso keeps such names, this says so.</summary>
    [Fact]
    public async Task The_names_that_are_refused_are_the_ones_xorriso_changes()
    {
        string tooLong = new('n', 105);
        Put("a;b.txt", [1]);
        Put(tooLong, [1]);

        Assert.Equal(0, await new RunningPrograms().Run(
            XorrisoImageMaker.Program, XorrisoImageMaker.TheCommand(Stage, Image, "X"), _ => { }, default));
        string[] onIt = [.. TheJolietRecords.FilesIn(Image).Select(each => each.Path)];

        Assert.Contains("a_b.txt", onIt);
        Assert.DoesNotContain(tooLong, onIt);
    }

    [Fact]
    public async Task The_image_from_last_time_is_replaced_whole()
    {
        await File.WriteAllBytesAsync(Image, new byte[5_000_000]);

        MadeImage made = Assert.IsType<Outcome<MadeImage>.Ok>(await Make(new RunningPrograms())).Value;
        Assert.InRange(made.Bytes, 1, 2_000_000);
    }

    [Fact]
    public async Task Where_it_may_not_be_written_the_system_says_why()
    {
        string nowhere = Path.Combine(_room, "not there", "x.iso");
        Refusal no = Refused(await new XorrisoImageMaker(new WindowsFileSystem(), new RunningPrograms())
            .Make(Stage, nowhere, "X", false, 1, 1, null, default));

        Assert.Equal("The image could not be written", no.Headline);
        Assert.Contains("Could not find a part of the path", no.Because, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_program_is_heard_on_both_its_outputs_and_gone_once_it_is_stopped()
    {
        List<string> heard = [];
        Assert.Equal(3, await new RunningPrograms().Run("sh", ["-c", "echo one; echo two 1>&2; exit 3"], heard.Add, default));
        Assert.Equal(["one", "two"], heard.Order(StringComparer.Ordinal));

        using CancellationTokenSource stop = new();
        int itself = 0;
        Stopwatch took = Stopwatch.StartNew();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new RunningPrograms().Run(
            "sh",
            ["-c", "echo $$; exec sleep 60"],
            line =>
            {
                itself = int.Parse(line, CultureInfo.InvariantCulture);
                stop.Cancel();
            },
            stop.Token));
        Assert.Throws<ArgumentException>(() => Process.GetProcessById(itself));

        // Sixty seconds is how long it would have gone on by itself.
        Assert.InRange(took.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(30));
    }

    /// <remarks>
    /// xorriso stopped in the middle of a big image was dead at once and not
    /// gone for ten seconds, until its last write had reached the drive. A
    /// busy drive cannot be made here, so something else keeps the program
    /// from being over: a child of its own that outlives it and holds its
    /// output open for twenty seconds.
    /// </remarks>
    [Fact]
    public async Task A_stopped_program_that_will_not_be_over_is_not_waited_for()
    {
        using CancellationTokenSource stop = new();
        Stopwatch took = new();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new RunningPrograms().Run(
            "sh",
            ["-c", "(setsid sleep 20 &); sleep 0.5; echo ready; exec sleep 60"],
            _ =>
            {
                took.Start();
                stop.Cancel();
            },
            stop.Token));

        Assert.InRange(took.Elapsed, TimeSpan.FromMilliseconds(1), TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void A_program_is_looked_for_along_the_path_and_by_its_place()
    {
        Assert.True(new RunningPrograms().Has("sh"));
        Assert.True(new RunningPrograms().Has("/bin/sh"));
        Assert.False(new RunningPrograms().Has("a-program-nobody-has"));
        Assert.False(new RunningPrograms().Has("/opt/a-program-nobody-has"));
    }

    private static Refusal Refused(Outcome<MadeImage> outcome) => Assert.IsType<Outcome<MadeImage>.No>(outcome).Refusal;

    private Task<Outcome<MadeImage>> Make(
        IRunPrograms programs, IProgress<ImageProgress>? heard = null, int number = 1, int of = 1, CancellationToken ct = default) =>
        new XorrisoImageMaker(new WindowsFileSystem(), programs).Make(Stage, Image, "Hollow Knight", false, number, of, heard, ct);

    private void Put(string relative, byte[] holding)
    {
        string full = Path.Combine([Stage, .. relative.Split('/')]);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, holding);
    }

    /// <summary>Stands in for xorriso: writes a file where it is told to, says its lines and ends.</summary>
    private sealed class PlayedBack(int endsWith, params string[] says) : IRunPrograms
    {
        public bool IsThere { get; init; } = true;

        public Action? Meanwhile { get; init; }

        public List<string[]> Runs { get; } = [];

        public bool Has(string program) => IsThere;

        public Task<int> Run(string program, IReadOnlyList<string> arguments, Action<string> said, CancellationToken ct)
        {
            Runs.Add([program, .. arguments]);
            File.WriteAllText(arguments[arguments.ToList().IndexOf("-o") + 1], "an image, as far as this test goes");

            foreach (string line in says)
            {
                said(line);
            }

            Meanwhile?.Invoke();
            ct.ThrowIfCancellationRequested();

            return Task.FromResult(endsWith);
        }
    }
}
