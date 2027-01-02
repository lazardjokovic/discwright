using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.Tests;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>
/// The drives of a Linux computer, and what is in them, out of what the
/// system and xorriso really said.
/// </summary>
/// <remarks>
/// The files in <c>tests/fixtures/what-a-drive-says</c> are xorriso 1.5.6 on
/// the test machine on 2 January 2027, with a pretend drive of cdemu's. The
/// kinds a pretend drive has not got are written here in the same words, and
/// have not been seen on a real one.
/// </remarks>
public sealed class FindingTheDrivesOnLinux : IDisposable
{
    private readonly string _system = Directory.CreateTempSubdirectory("dw-drives").FullName;

    public void Dispose() => Directory.Delete(_system, recursive: true);

    [Theory]
    [InlineData("dvd+r-blank", 6, true, 2294954, "16x 12x 10x 8x 6x 5x 4x 3.3x 3x 2.4x 2x 1x")]
    [InlineData("cdr80-blank", 2, true, 359850, "40x 32x 24x 16x 10x 4x")]
    [InlineData("bdr-blank", 18, true, 12219242, "2x")]
    [InlineData("a-disc", 1, false, 0, "40x 32x 24x 16x 10x 4x")]
    public void A_disc_is_known_from_what_xorriso_said(string said, int kind, bool blank, long free, string speeds)
    {
        ADrive("sr0", writes: true, "CDEmu   ", "CD-ROM          ");

        Recorder found = Assert.Single(Finding(WhatIsIn.ADisc, Said(said)).All());

        Assert.Equal("/dev/sr0", found.Drive);
        Assert.Equal("CDEmu CD-ROM", found.Name);
        Assert.Equal((kind, blank, free), (found.MediaType, found.Blank, found.FreeSectors));
        Assert.Equal(speeds, string.Join(' ', found.Speeds.Select(each => FormattableString.Invariant($"{WriteSpeeds.AsAMultiple(each, kind)}x"))));
        Assert.Null(found.WhyNot);
        Assert.Equal(blank, found.Ready);
    }

    [Theory]
    [InlineData("0x000A (CD-RW)", 3)]
    [InlineData("0x0011 (DVD-R sequential recording)", 9)]
    [InlineData("0x0012 (DVD-RAM)", 5)]
    [InlineData("0x0013 (DVD-RW restricted overwrite)", 10)]
    [InlineData("0x0014 (DVD-RW sequential recording)", 10)]
    [InlineData("0x0015 (DVD-R/DL sequential recording)", 11)]
    [InlineData("0x001A (DVD+RW)", 7)]
    [InlineData("0x002B (DVD+R/DL)", 8)]
    [InlineData("0x0043 (BD-RE)", 19)]
    public void A_kind_no_pretend_drive_has_is_known_by_its_number(string profile, int kind)
    {
        string[] said = [$"Profile      : {profile} (current)", "Profile      : 0x0010 (DVD-ROM)", "Media status : is written , is closed"];

        var about = WhatADriveSaid.AboutTheDisc(said);

        Assert.Equal((kind, false, 0L), (about!.Value.MediaType, about.Value.Blank, about.Value.FreeSectors));
        Assert.Equal(kind is 3 or 5 or 7 or 10 or 19, OpticalMedia.ErasingWouldHelp(kind, about.Value.Blank));
    }

    [Theory]
    [InlineData(WhatIsIn.Nothing, true)]
    [InlineData(WhatIsIn.TheTrayIsOpen, true)]
    [InlineData(WhatIsIn.ADiscBeingRead, false)]
    public void A_drive_with_no_disc_to_ask_about_is_left_alone(WhatIsIn inside, bool empty)
    {
        ADrive("sr0", writes: true);
        Programs programs = new("nobody should hear this");

        Recorder found = Assert.Single(Finding(inside, programs).All());

        // xorriso would pull an open tray in, from under somebody's hand.
        Assert.Empty(programs.Asked);
        Assert.Equal(empty, found.NothingInIt);
        Assert.NotNull(found.WhyNot);
        Assert.False(found.Ready);
    }

    [Fact]
    public void A_drive_that_only_reads_is_no_writer_and_is_not_waited_for()
    {
        ADrive("sr0", writes: false);
        ADrive("sr1", writes: true);
        Programs programs = new(Said("cdr80-blank"));

        ALog log = new();
        LinuxRecorders finding = new(programs, new ADriveWith(WhatIsIn.ADisc, null), log, system: _system);

        Recorder found = Assert.Single(finding.All());

        Assert.Equal("/dev/sr1", found.Drive);
        Assert.True(found.Ready);
        Assert.Contains("/dev/sr1", Assert.Single(programs.Asked));

        // For whoever wonders why their drive is not on the list, and once.
        _ = finding.All();
        Assert.Equal("Drives that cannot write: /dev/sr0 ACME Burner.", Assert.Single(log.Said));
    }

    [Fact]
    public void Eleven_drives_come_in_their_order()
    {
        foreach (int at in Enumerable.Range(0, 11))
        {
            ADrive("sr" + at, writes: true);
        }

        Assert.Equal(
            Enumerable.Range(0, 11).Select(at => "/dev/sr" + at),
            Finding(WhatIsIn.ADisc, Said("cdr80-blank")).All().Select(each => each.Drive));
    }

    [Fact]
    public void A_second_drive_is_not_waited_for_by_the_first()
    {
        ADrive("sr0", writes: true);
        ADrive("sr1", writes: true);

        // Each answer waits until the other drive is being asked as well.
        using Barrier both = new(2);
        Programs programs = new(Said("cdr80-blank")) { Meanwhile = () => Assert.True(both.SignalAndWait(TimeSpan.FromSeconds(30))) };

        Assert.Equal(2, Finding(WhatIsIn.ADisc, programs).All().Count);
    }

    [Fact]
    public void Without_the_systems_table_every_drive_is_asked()
    {
        ADrive("sr0", writes: false);
        Directory.Delete(Path.Combine(_system, "proc"), recursive: true);

        Assert.True(Assert.Single(Finding(WhatIsIn.ADisc, Said("dvd+r-blank")).All()).Ready);
    }

    [Fact]
    public void A_computer_with_no_drive_has_none() => Assert.Empty(Finding(WhatIsIn.ADisc).All());

    [Fact]
    public void A_drive_this_person_may_not_use_says_why()
    {
        ADrive("sr0", writes: true);

        Assert.Equal("Permission denied", Assert.Single(Finding(WhatIsIn.NobodyKnows, new Programs(), "Permission denied").All()).WhyNot);
    }

    [Fact]
    public void A_drive_that_says_nothing_to_the_system_is_still_asked_by_xorriso()
    {
        ADrive("sr0", writes: true);

        Assert.True(Assert.Single(Finding(WhatIsIn.NobodyKnows, Said("dvd+r-blank")).All()).Ready);
    }

    [Fact]
    public void Nothing_is_changed_and_a_disc_somebody_has_open_is_looked_at_too()
    {
        ADrive("sr0", writes: true);
        Programs programs = new(Said("dvd+r-blank"));

        _ = Finding(WhatIsIn.ADisc, programs).All();

        Assert.Equal(["-drive_access", "shared:readonly"], Assert.Single(programs.Asked).Take(2));
    }

    [Fact]
    public void An_older_xorriso_is_asked_the_way_it_knows()
    {
        ADrive("sr0", writes: true);
        Programs programs = new(Said("dvd+r-blank")) { IsOld = true };

        Assert.True(Assert.Single(Finding(WhatIsIn.ADisc, programs).All()).Ready);
        Assert.Equal(2, programs.Asked.Count);
        Assert.DoesNotContain("-drive_access", programs.Asked.Last());
    }

    [Fact]
    public void What_xorriso_could_not_make_out_is_said_in_its_own_words()
    {
        ADrive("sr0", writes: true);

        Recorder found = Assert.Single(Finding(
            WhatIsIn.ADisc,
            "xorriso 1.5.6 : RockRidge filesystem manipulator, libburnia project.",
            "libburn : SORRY : Cannot open busy device '/dev/sr0' : Device or resource busy").All());

        Assert.Equal("libburn : SORRY : Cannot open busy device '/dev/sr0' : Device or resource busy", found.WhyNot);
        Assert.False(found.NothingInIt);
    }

    [Fact]
    public void Without_xorriso_the_drive_is_there_and_says_why_it_cannot_be_asked()
    {
        ADrive("sr0", writes: true);

        Recorder found = Assert.Single(Finding(WhatIsIn.ADisc, new Programs { IsMissing = true }).All());

        Assert.Equal("No such file or directory", found.WhyNot);
    }

    [Fact]
    public void The_drives_of_this_computer_are_asked_without_a_fault()
    {
        // Whatever computer this is: none, an empty one, or a real one. On
        // the machines of the checks there is none.
        foreach (Recorder each in new LinuxRecorders(new RunningPrograms(), new AskingADrive()).All())
        {
            Assert.StartsWith("/dev/sr", each.Drive, StringComparison.Ordinal);
            Assert.NotEmpty(each.Name);
        }

        (WhatIsIn inside, string? why) = new AskingADrive().WhatIsInIt("/dev/no-such-drive");
        Assert.Equal(WhatIsIn.NobodyKnows, inside);
        Assert.Equal("No such file or directory", why);
    }

    // ------------------------------------------------------------- the rig

    private static string[] Said(string what) =>
        File.ReadAllLines(Repository.File("tests", "fixtures", "what-a-drive-says", what + ".txt"));

    private LinuxRecorders Finding(WhatIsIn inside, params string[] says) => Finding(inside, new Programs(says));

    private LinuxRecorders Finding(WhatIsIn inside, Programs programs, string? why = null) =>
        new(programs, new ADriveWith(inside, why), system: _system);

    private readonly List<(string Name, bool Writes)> _drives = [];

    private void ADrive(string name, bool writes, string vendor = "ACME", string model = "Burner")
    {
        string device = Directory.CreateDirectory(Path.Combine(_system, "sys", "block", name, "device")).FullName;
        File.WriteAllText(Path.Combine(device, "vendor"), vendor + "\n");
        File.WriteAllText(Path.Combine(device, "model"), model + "\n");
        Directory.CreateDirectory(Path.Combine(_system, "sys", "block", "sda"));

        // The newest drive comes first in the system's table.
        _drives.Insert(0, (name, writes));
        string info = Directory.CreateDirectory(Path.Combine(_system, "proc", "sys", "dev", "cdrom")).FullName;
        string Row(string what, Func<(string Name, bool Writes), string> of) => what + "\t\t" + string.Join('\t', _drives.Select(of));

        File.WriteAllLines(Path.Combine(info, "info"),
        [
            "CD-ROM information, Id: cdrom.c 3.20 2003/12/17", "",
            Row("drive name:", each => each.Name),
            Row("Can close tray:", _ => "1"),
            Row("Can write CD-R:", each => each.Writes ? "1" : "0"),
            Row("Can write DVD-R:", _ => "0")
        ]);
    }

    private sealed class ALog : IKeepALog
    {
        public List<string> Said { get; } = [];

        public void Write(string line) => Said.Add(line);
    }

    private sealed class ADriveWith(WhatIsIn inside, string? why) : IAskADrive
    {
        public (WhatIsIn Inside, string? Why) WhatIsInIt(string device) => (inside, why);

        public bool Shut(string device) => throw new InvalidOperationException("Looking moves no tray.");

        public bool Eject(string device) => throw new InvalidOperationException("Looking moves no tray.");
    }

    private sealed class Programs(params string[] says) : IRunPrograms
    {
        public bool IsOld { get; init; }

        public bool IsMissing { get; init; }

        public Action? Meanwhile { get; init; }

        public System.Collections.Concurrent.ConcurrentQueue<IReadOnlyList<string>> Asked { get; } = [];

        public bool Has(string program) => !IsMissing;

        public Task<int> Run(string program, IReadOnlyList<string> arguments, Action<string> said, CancellationToken ct)
        {
            if (IsMissing)
            {
                throw new System.ComponentModel.Win32Exception(2, "No such file or directory");
            }

            Asked.Enqueue(arguments);
            Meanwhile?.Invoke();

            string[] lines = IsOld && arguments.Contains("-drive_access")
                ? ["xorriso : FAILURE : Not a known command:  '-drive_access'"]
                : says;

            foreach (string line in lines)
            {
                said(line);
            }

            return Task.FromResult(0);
        }
    }
}
