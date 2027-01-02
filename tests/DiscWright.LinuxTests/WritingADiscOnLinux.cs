using System.Text;

using DiscWright.Core;
using DiscWright.Linux;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>
/// Writing a disc, erasing one and getting it back to read, with what xorriso
/// printed played back, and with the real xorriso and a file for a disc.
/// </summary>
/// <remarks>
/// <strong>No real disc was written by any of this.</strong> The lines of a
/// write are xorriso 1.5.6 with a pretend burner, 2 January 2027. The ones of
/// an erase and of a refused speed are out of its own program and have not
/// been seen from a drive.
/// </remarks>
public sealed class WritingADiscOnLinux : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-write").FullName;
    private readonly string _image;
    private readonly string _table;
    private readonly List<BurnProgress> _steps = [];
    private readonly ADrive _drive = new();

    public WritingADiscOnLinux()
    {
        _image = Path.Combine(_folder, "A GAME.iso");
        _table = Path.Combine(_folder, "mountinfo");
        File.WriteAllText(_image, "an image");
        File.WriteAllText(_table, "");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static readonly string[] AWrite =
    [
        "Media current: DVD+R",
        "Media status : is blank",
        "Beginning to write data track.",
        "xorriso : UPDATE :    4 of   57 MB written (fifo  0%) [buf   0%]",
        "xorriso : UPDATE :   57 of   57 MB written (fifo  0%) [buf  99%]    8.0x.",
        "xorriso : UPDATE : Closing track/session. Working since 2 seconds",
        "xorriso : UPDATE : Thank you for being patient. Working since 9 seconds.",
        "Writing to '/dev/sr0' completed successfully.",
    ];

    private static Recorder ADisc(int kind = 6, bool blank = true, params int[] speeds) =>
        new("/dev/sr0", "/dev/sr0", "A drive", kind, blank, 2_294_954, speeds);

    private LinuxBurner Burner(Programs programs, params Recorder[] thenHolds) =>
        new(programs, new Finds(thenHolds), _drive, new WhereADiscIsOpened(programs, table: _table));

    private Task<Outcome<BurnedDisc>> Burn(Programs programs, Recorder onto, CancellationToken ct = default, params Recorder[] thenHolds) =>
        Burner(programs, thenHolds).Burn(_image, onto, new Straight<BurnProgress>(_steps.Add), ct);

    // ------------------------------------------------------------ the writing

    [Fact]
    public async Task A_disc_is_written_closed_and_put_out()
    {
        Programs programs = new(0, AWrite);

        BurnedDisc burned = Assert.IsType<Outcome<BurnedDisc>.Ok>(await Burn(programs, ADisc(speeds: [10880, 5440, 1632]))).Value;

        Assert.Equal(
            ["xorriso", "-as", "cdrecord", "-v", "dev=/dev/sr0", "speed=8.0d", _image],
            Assert.Single(programs.Runs));
        Assert.Equal(["eject /dev/sr0"], _drive.Did);
        Assert.Equal(("/dev/sr0", 4, true), (burned.Drive, burned.Reports, burned.Watched));
        Assert.Equal(
            ["starting the drive ", "writing the disc 0.07", "writing the disc 1.00", "finishing the disc 1.00", "finishing the disc 1.00"],
            _steps.Select(step => $"{step.Doing} {step.HowFar?.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}"));

        // Nothing left to write is not nothing left to do.
        Assert.Equal("finishing the disc, taking a little longer than the drive said", _steps[^1].ToString());
    }

    [Fact]
    public async Task The_disc_that_was_in_before_is_let_go_of_first()
    {
        // Seen with the pretend burner: the last disc was still open in its
        // folder, and every blank after it was "busy".
        OpenedIn("/run/media/me/THE ONE BEFORE");
        Programs programs = new(0, AWrite);

        _ = Assert.IsType<Outcome<BurnedDisc>.Ok>(await Burn(programs, ADisc()));

        Assert.Equal(["udisksctl", "xorriso"], programs.Runs.Select(run => run[0]));
        Assert.Equal("unmount", programs.Runs[0][1]);
    }

    [Theory]
    [InlineData(2, 1200, "speed=16.0c")]
    [InlineData(6, 1632, "speed=2.4d")]
    [InlineData(18, 4390, "speed=2.0b")]
    public void A_speed_is_said_the_way_it_is_on_the_box(int kind, int sectors, string said) =>
        Assert.Equal(said, WhatADriveSaid.TheSpeed(sectors, kind));

    [Theory]
    [InlineData(6, false)]
    [InlineData(18, false)]
    [InlineData(19, true)]
    [InlineData(5, true)]
    public void Only_a_kind_that_may_need_it_is_got_ready_first(int kind, bool ready) =>
        Assert.Equal(ready, LinuxBurner.TheWrite("a.iso", ADisc(kind), null).Contains("blank=as_needed"));

    [Fact]
    public void How_long_is_left_is_reckoned_from_how_far_it_came()
    {
        // Ten seconds for a quarter of it, so thirty more.
        WhatAWriteSaysAt(TimeSpan.FromSeconds(10), "xorriso : UPDATE :   25 of  100 MB written (fifo 90%) [buf  99%]    8.0x.");
        Assert.Equal(30, _steps.Single().SecondsLeft);

        // And nothing while the drive is still getting up to speed.
        _steps.Clear();
        WhatAWriteSaysAt(TimeSpan.FromSeconds(3), "xorriso : UPDATE :   25 of  100 MB written (fifo 90%) [buf  99%]    8.0x.");
        WhatAWriteSaysAt(TimeSpan.FromSeconds(60), "xorriso : UPDATE :    1 of  100 MB written (fifo 90%) [buf  99%]    8.0x.");
        Assert.All(_steps, step => Assert.Null(step.SecondsLeft));

        void WhatAWriteSaysAt(TimeSpan soFar, string line) =>
            Assert.True(new WhatAWriteSays(new Straight<BurnProgress>(_steps.Add)).Heard(line, soFar));
    }

    [Fact]
    public async Task A_CD_getting_ready_is_not_finishing()
    {
        Programs programs = new(0, ["xorriso : UPDATE : Thank you for being patient. Working since 1 seconds.", .. AWrite]);

        _ = Assert.IsType<Outcome<BurnedDisc>.Ok>(await Burn(programs, ADisc(kind: 2)));

        Assert.Equal("getting the drive ready", _steps[1].ToString());
        Assert.Equal("finishing the disc", _steps[^1].Doing);
    }

    [Fact]
    public async Task A_drive_that_gives_up_is_said_in_its_own_words_and_keeps_its_tray_shut()
    {
        Programs programs = new(32,
            AWrite[3],
            "libburn : FATAL : SCSI error on write(1234,16): [3 0C 00] Medium error. Write error");

        Refusal why = Assert.IsType<Outcome<BurnedDisc>.No>(await Burn(programs, ADisc(speeds: [5440, 1632]))).Refusal;

        Assert.Contains("[3 0C 00] Medium error. Write error", why.Because, StringComparison.Ordinal);
        Assert.Contains("/dev/sr0", why.Headline + why.Because, StringComparison.Ordinal);
        Assert.Single(programs.Runs);
        Assert.Empty(_drive.Did);
    }

    private const string Refused = "libburn : FATAL : SCSI error on write(0,16): [5 64 00] Illegal request. Illegal mode for this track.";

    [Fact]
    public async Task A_refused_speed_is_tried_again_slower_while_the_disc_is_blank()
    {
        Programs programs = new(32, Refused);
        Recorder disc = ADisc(speeds: [5440, 2720, 1632]);

        Refusal why = Assert.IsType<Outcome<BurnedDisc>.No>(await Burn(programs, disc, default, disc)).Refusal;

        Assert.Equal(["speed=8.0d", "speed=4.0d", "speed=2.4d"], programs.Runs.Select(run => run.Single(each => each.StartsWith("speed", StringComparison.Ordinal))));
        Assert.Equal(Refusals.TheDriveRefusedEverySpeed("/dev/sr0"), why);
    }

    [Theory]
    [InlineData(false, Refused)]
    [InlineData(true, "xorriso : UPDATE :    4 of   57 MB written (fifo  0%) [buf   0%]", Refused)]
    public async Task It_is_not_tried_again_once_anything_was_written(bool blank, params string[] said)
    {
        Programs programs = new(32, said);

        _ = Assert.IsType<Outcome<BurnedDisc>.No>(await Burn(programs, ADisc(speeds: [5440, 2720]), default, ADisc(blank: blank)));

        Assert.Single(programs.Runs);
    }

    [Fact]
    public async Task Another_disc_put_in_meanwhile_is_not_written_over()
    {
        // A DVD+RW with somebody's files on it takes a write without a word.
        Programs programs = new(0, AWrite);

        Refusal why = Assert.IsType<Outcome<BurnedDisc>.No>(await Burn(programs, ADisc(kind: 7), default, ADisc(kind: 7, blank: false))).Refusal;

        Assert.Equal(Refusals.ThatDiscCannotBeWrittenTo("/dev/sr0", "DVD+RW"), why);
        Assert.Empty(programs.Runs);

        _ = Assert.IsType<Outcome<BurnedDisc>.Ok>(await Burn(programs, ADisc(kind: 7), default, ADisc(kind: 7)));
        Assert.Single(programs.Runs);
    }

    [Fact]
    public async Task Stopped_before_it_begins_writes_nothing_and_stopped_later_is_let_finish()
    {
        Programs programs = new(0, AWrite);
        using CancellationTokenSource stop = new();

        programs.Meanwhile = stop.Cancel;
        _ = Assert.IsType<Outcome<BurnedDisc>.Ok>(await Burn(programs, ADisc(), stop.Token));

        programs.Runs.Clear();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Burn(programs, ADisc(), stop.Token));
        Assert.Empty(programs.Runs);

        // As late as it can be: the drive is being started.
        using CancellationTokenSource late = new();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Burner(programs).Burn(
            _image, ADisc(), new Straight<BurnProgress>(_ => late.Cancel()), late.Token));
        Assert.Empty(programs.Runs);
    }

    [Fact]
    public async Task What_cannot_begin_is_said()
    {
        Assert.Equal(
            Refusals.TheDriveCouldNotWriteIt("/dev/sr0", "No such file or directory"),
            Assert.IsType<Outcome<BurnedDisc>.No>(await Burn(new Programs(0) { IsMissing = true }, ADisc())).Refusal);

        Assert.Equal(
            Refusals.TheDriveCouldNotWriteIt("/dev/sr0", "xorriso ended with 9."),
            Assert.IsType<Outcome<BurnedDisc>.No>(await Burn(new Programs(9), ADisc())).Refusal);

        File.Delete(_image);
        Assert.Equal(
            Refusals.ThereIsNothingToPutOnADisc(),
            Assert.IsType<Outcome<BurnedDisc>.No>(await Burn(new Programs(0), ADisc())).Refusal);
    }

    // ------------------------------------------------------------ the erasing

    [Fact]
    public async Task A_rewritable_disc_is_let_go_of_and_erased()
    {
        OpenedIn("/run/media/me/A GAME");
        List<EraseProgress> steps = [];
        Programs programs = new(0, "xorriso : UPDATE : Blanking  ( 12.5% done in 5 seconds )", "Blanking done");

        string said = Assert.IsType<Outcome<string>.Ok>(
            await Burner(programs).BlankIt(ADisc(kind: 3, blank: false), new Straight<EraseProgress>(steps.Add), default)).Value;

        Assert.Equal("The CD-RW in /dev/sr0 is blank again.", said);
        Assert.Equal(
            ["udisksctl unmount -b /dev/sr0 --no-user-interaction", "xorriso -outdev /dev/sr0 -blank fast"],
            programs.Runs.Select(run => string.Join(' ', run)));
        Assert.Equal([0, 0.125], steps.Select(step => step.HowFar));
    }

    [Fact]
    public async Task A_disc_that_cannot_be_erased_is_not_tried_and_one_that_fails_says_why()
    {
        Programs programs = new(5, "xorriso : FAILURE : Media is not of erasable type");

        Assert.Equal(
            Refusals.ThatDiscCannotBeWrittenTo("/dev/sr0", "DVD+R"),
            Assert.IsType<Outcome<string>.No>(await Burner(programs).BlankIt(ADisc(kind: 6, blank: false), null, default)).Refusal);
        Assert.Empty(programs.Runs);

        Assert.Equal(
            Refusals.TheDriveCouldNotWriteIt("/dev/sr0", "xorriso : FAILURE : Media is not of erasable type"),
            Assert.IsType<Outcome<string>.No>(await Burner(programs).BlankIt(ADisc(kind: 7, blank: false), null, default)).Refusal);
    }

    [Fact]
    public async Task The_real_xorriso_writes_an_image_to_the_byte_and_erases_it()
    {
        RunningPrograms programs = new();

        if (!programs.Has("xorriso"))
        {
            return; // The image tests say so already, by name.
        }

        string disc = Path.Combine(_folder, "disc"), game = Path.Combine(_folder, "in");
        Directory.CreateDirectory(game);
        File.WriteAllBytes(Path.Combine(game, "game.bin"), [.. Enumerable.Range(0, 3_000_000).Select(at => (byte)(at * 7 / 3))]);
        File.Delete(_image);
        Assert.Equal(0, await programs.Run("xorriso", XorrisoImageMaker.TheCommand(game, _image, "A GAME"), _ => { }, default));
        File.Create(disc).Dispose();

        // xorriso takes a file for a disc that can be written again.
        Recorder onto = new("stdio:" + disc, "a file", "A file", 7, true, 1000, [5440]);
        LinuxBurner burner = new(programs, new Finds(onto), _drive, new WhereADiscIsOpened(programs, table: _table));

        _ = Assert.IsType<Outcome<BurnedDisc>.Ok>(await burner.Burn(_image, onto, new Straight<BurnProgress>(_steps.Add), default));
        byte[] image = File.ReadAllBytes(_image);
        Assert.True(File.ReadAllBytes(disc).AsSpan(0, image.Length).SequenceEqual(image));

        _ = Assert.IsType<Outcome<string>.Ok>(await burner.BlankIt(onto with { Blank = false }, null, default));
        Assert.NotEqual("CD001", Encoding.ASCII.GetString(File.ReadAllBytes(disc), 32769, 5));
        Assert.Equal("CD001", Encoding.ASCII.GetString(image, 32769, 5));
    }

    // ------------------------------------------------- the disc coming back

    [Theory]
    [InlineData(@"/run/media/me/A\040GAME", "/run/media/me/A GAME")]
    [InlineData(@"/media/me/Grün\134x\040\011y", "/media/me/Grün\\x \ty")]
    [InlineData("/mnt", "/mnt")]
    public void A_disc_is_read_from_the_folder_it_is_open_in(string written, string folder)
    {
        OpenedIn("/old", written);
        WhereADiscIsOpened opened = new(new Programs(0), table: _table);

        Assert.Equal(folder, opened.Folder("/dev/sr0"));
        Assert.Null(opened.Folder("/dev/sr"));
        Assert.Equal(folder, new LinuxTray(_drive, opened).WhereItIsRead(ADisc()));
    }

    [Fact]
    public async Task A_disc_the_desktop_did_not_open_is_opened()
    {
        string disc = Directory.CreateDirectory(Path.Combine(_folder, "opened here")).FullName;
        Programs programs = new(0);
        programs.Meanwhile = () => OpenedIn(disc.Replace(" ", @"\040", StringComparison.Ordinal));
        LinuxTray tray = new(_drive, new WhereADiscIsOpened(programs, table: _table));

        // With the tray out, or empty, there is nothing to open yet.
        foreach (WhatIsIn inside in new[] { WhatIsIn.TheTrayIsOpen, WhatIsIn.Nothing, WhatIsIn.ADiscBeingRead })
        {
            _drive.Inside = inside;
            Assert.False(await tray.HasReadTheDisc(ADisc(), default));
        }

        Assert.Empty(programs.Runs);
        Assert.Equal("/dev/sr0", tray.WhereItIsRead(ADisc()));

        _drive.Inside = WhatIsIn.ADisc;
        Assert.False(await tray.HasReadTheDisc(ADisc(), default));
        Assert.Equal("udisksctl mount -b /dev/sr0 --no-user-interaction", string.Join(' ', Assert.Single(programs.Runs)));

        // Open, and nothing in it yet. Then there is, and it is not opened twice.
        File.WriteAllText(Path.Combine(disc, "autorun.inf"), "");
        Assert.True(await tray.HasReadTheDisc(ADisc(), default));
        Assert.Single(programs.Runs);
        Assert.Equal(disc, tray.WhereItIsRead(ADisc()));
    }

    [Fact]
    public async Task Without_anything_to_open_it_with_it_is_waited_for()
    {
        Programs programs = new(0) { IsMissing = true };
        _drive.Inside = WhatIsIn.ADisc;

        Assert.False(await new LinuxTray(_drive, new WhereADiscIsOpened(programs, table: _table)).HasReadTheDisc(ADisc(), default));
        Assert.Empty(programs.Runs);
    }

    [Fact]
    public void The_tray_is_shut_by_the_drive_itself()
    {
        LinuxTray tray = new(_drive, new WhereADiscIsOpened(new Programs(0), table: _table));

        Assert.True(tray.ShutIt(ADisc()));
        _drive.CanShut = false;
        Assert.False(tray.CanShutItsOwnTray(ADisc()));
        Assert.Equal(["shut /dev/sr0", "shut /dev/sr0"], _drive.Did);
    }

    // ------------------------------------------------------ hearing of a disc

    [Theory]
    [InlineData(true, "ACTION=change", "SUBSYSTEM=block", "DEVNAME=/dev/sr0", "DISK_MEDIA_CHANGE=1")]
    [InlineData(true, "ACTION=change", "SUBSYSTEM=block", "DEVNAME=/dev/sr0", "DISK_EJECT_REQUEST=1")]
    [InlineData(true, "ACTION=add", "SUBSYSTEM=block", "DEVNAME=/dev/sdb1")]
    [InlineData(true, "ACTION=remove", "SUBSYSTEM=block", "DEVNAME=/dev/sdb")]

    // What the system says when somebody only looked at the drive, which
    // would go round for ever, and what is no disc at all.
    [InlineData(false, "ACTION=change", "SUBSYSTEM=block", "DEVNAME=/dev/sr0", "SYNTH_UUID=0")]
    [InlineData(false, "ACTION=add", "SUBSYSTEM=sound", "DEVNAME=/dev/snd/x")]
    [InlineData(false)]
    public void Only_a_disc_or_a_drive_that_moved_is_heard(bool heard, params string[] says) =>
        Assert.Equal(heard, HearingTheDrives.SomethingMoved(Encoding.UTF8.GetBytes("libudev\0\u0001\u0002\0" + string.Join('\0', says) + "\0")));

    [Fact]
    public void Listening_begins_and_ends()
    {
        // On Windows there is nothing to listen to, and that is an answer.
        HearingTheDrives? hearing = HearingTheDrives.Start(() => { });
        Assert.Equal(OperatingSystem.IsLinux(), hearing is not null);
        hearing?.Dispose();
    }

    // ------------------------------------------------------------- the rig

    private void OpenedIn(params string[] folders) =>
        File.WriteAllLines(_table,
        [
            "28 1 8:2 / / rw,relatime shared:1 - ext4 /dev/sda2 rw",
            .. folders.Select(folder => $"600 28 11:0 / {folder} ro,nosuid,nodev,relatime shared:300 - iso9660 /dev/sr0 ro")
        ]);

    private sealed class Finds(params Recorder[] drives) : IFindRecorders
    {
        public IReadOnlyList<Recorder> All() => drives;
    }

    /// <summary>Said where it happens, so that a test can look at once.</summary>
    private sealed class Straight<T>(Action<T> said) : IProgress<T>
    {
        public void Report(T value) => said(value);
    }

    private sealed class ADrive : IAskADrive
    {
        public WhatIsIn Inside { get; set; } = WhatIsIn.ADisc;

        public bool CanShut { get; set; } = true;

        public List<string> Did { get; } = [];

        public (WhatIsIn Inside, string? Why) WhatIsInIt(string device) => (Inside, null);

        public bool Shut(string device)
        {
            Did.Add("shut " + device);
            return CanShut;
        }

        public bool Eject(string device)
        {
            Did.Add("eject " + device);
            return true;
        }
    }

    private sealed class Programs(int endsWith, params string[] says) : IRunPrograms
    {
        public bool IsMissing { get; init; }

        public Action? Meanwhile { get; set; }

        public List<string[]> Runs { get; } = [];

        public bool Has(string program) => !IsMissing;

        public Task<int> Run(string program, IReadOnlyList<string> arguments, Action<string> said, CancellationToken ct)
        {
            if (IsMissing)
            {
                throw new System.ComponentModel.Win32Exception(2, "No such file or directory");
            }

            Runs.Add([program, .. arguments]);

            foreach (string line in program == "xorriso" ? says : [])
            {
                said(line);
            }

            Meanwhile?.Invoke();
            ct.ThrowIfCancellationRequested();

            return Task.FromResult(endsWith);
        }
    }
}
