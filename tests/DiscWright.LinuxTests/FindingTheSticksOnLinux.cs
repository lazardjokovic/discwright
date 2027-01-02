using System.ComponentModel;
using System.Security.Cryptography;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.Machine;
using DiscWright.Tests;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

using Xunit;

namespace DiscWright.LinuxTests;

/// <summary>The sticks of a Linux computer, and what a copy does to one.</summary>
/// <remarks>
/// What <c>lsblk</c> says is in the shape of util-linux 2.41 on the test
/// machine on 2 January 2027. A folder stands in for the stick here. A pretend
/// one was tried by hand, and a real one is the owner's to try.
/// </remarks>
public sealed class FindingTheSticksOnLinux : IDisposable
{
    private const string OwnDisk = """
        {"name":"sda","path":"/dev/sda","type":"disk","rm":false,"hotplug":false,"tran":"sata","fstype":null,"fsver":null,"label":null,"parttype":null,"children":[
          {"name":"sda1","path":"/dev/sda1","type":"part","rm":false,"hotplug":false,"tran":null,"fstype":"vfat","fsver":"FAT32","label":null,"parttype":"c12a7328-f81f-11d2-ba4b-00a0c93ec93b"},
          {"name":"sda2","path":"/dev/sda2","type":"part","rm":false,"hotplug":false,"tran":null,"fstype":"ntfs","fsver":null,"label":"Windows","parttype":null}]}
        """;

    private readonly string _room = Directory.CreateTempSubdirectory("dw-sticks").FullName;
    private readonly ALog _log = new();
    private readonly Dictionary<string, string> _openIn = [];

    public void Dispose() => Directory.Delete(_room, recursive: true);

    [Theory]
    [InlineData("vfat", "FAT32", "FAT32")]
    [InlineData("vfat", "FAT16", "FAT16")]
    [InlineData("vfat", "", "FAT32")]
    [InlineData("exfat", "1.0", "exFAT")]
    [InlineData("ntfs", "", "NTFS")]
    public void A_stick_is_offered_as_Windows_would_name_it(string format, string version, string named)
    {
        string folder = Open("/dev/sdb1", "KINGSTON");

        Stick stick = Assert.Single(Sticks(OwnDisk, AStick("sdb", "\"rm\":true", format, version, "KINGSTON")).All());

        Assert.Equal((folder, "KINGSTON", named), (stick.Drive, stick.Name, stick.Format));
        Assert.Equal(new DriveInfo(_room).TotalSize, stick.Bytes);
        Assert.InRange(stick.Free, 1, stick.Bytes);
        Assert.InRange(stick.Cluster, 512, 1024 * 1024);
    }

    [Theory]
    [InlineData("\"rm\":true,\"hotplug\":false,\"tran\":null", true)]
    [InlineData("\"rm\":\"1\",\"hotplug\":\"0\",\"tran\":null", true)]
    [InlineData("\"rm\":false,\"hotplug\":true,\"tran\":\"mmc\"", true)]
    [InlineData("\"rm\":false,\"hotplug\":false,\"tran\":\"usb\"", true)]
    [InlineData("\"rm\":false,\"hotplug\":false,\"tran\":\"sata\"", false)]
    [InlineData("\"rm\":\"0\",\"hotplug\":\"0\",\"tran\":\"nvme\"", false)]
    public void A_card_and_a_drive_on_USB_are_and_a_drive_inside_is_not(string about, bool offered)
    {
        Open("/dev/sdb1", "ONE");

        Assert.Equal(offered, Sticks(AStick("sdb", about, "exfat", "1.0", "ONE")).All().Count == 1);
    }

    [Fact]
    public void One_with_no_parts_is_offered_as_well()
    {
        string folder = Open("/dev/sdb", "WHOLE");

        Stick stick = Assert.Single(Sticks(
            """{"name":"sdb","path":"/dev/sdb","type":"disk","rm":true,"hotplug":true,"tran":"usb","fstype":"vfat","fsver":"FAT32","label":null,"parttype":null}""").All());

        Assert.Equal((folder, ""), (stick.Drive, stick.Name));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/boot")]
    [InlineData("/home")]
    public void A_stick_this_Linux_runs_from_is_never_offered(string place)
    {
        Open("/dev/sdb1", "DATA");
        _openIn["/dev/sdb2"] = place;

        Assert.Empty(Sticks("""
            {"name":"sdb","path":"/dev/sdb","type":"disk","rm":true,"hotplug":true,"tran":"usb","fstype":null,"children":[
              {"name":"sdb1","path":"/dev/sdb1","type":"part","fstype":"exfat","fsver":"1.0","label":"DATA","parttype":null},
              {"name":"sdb2","path":"/dev/sdb2","type":"part","fstype":"ext4","fsver":"1.0","label":null,"parttype":null}]}
            """).All());
    }

    [Fact]
    public void A_disc_drive_and_the_part_a_computer_starts_from_are_no_sticks()
    {
        Open("/dev/sr0", "ADISC");
        Open("/dev/sdb1", "EFI");

        Assert.Empty(Sticks(
            """{"name":"sr0","path":"/dev/sr0","type":"rom","rm":true,"hotplug":true,"tran":"usb","fstype":"vfat","fsver":"FAT32","label":null,"parttype":null}""",
            AStick("sdb", "\"rm\":true", "vfat", "FAT32", "EFI").Replace("0xc", "c12a7328-f81f-11d2-ba4b-00a0c93ec93b", StringComparison.Ordinal)).All());
    }

    [Fact]
    public void One_Windows_could_not_read_is_passed_over_and_written_down()
    {
        Open("/dev/sdb1", "MINE");

        Assert.Empty(Sticks(AStick("sdb", "\"rm\":true", "ext4", "1.0", "MINE")).All());

        Assert.Contains("/dev/sdb1 is passed over, because Windows cannot read ext4.", _log.Said);
    }

    [Fact]
    public void One_that_is_not_open_is_opened()
    {
        string folder = Path.Combine(_room, "LATER");
        LinuxSticks sticks = Sticks(new Programs(Lines(AStick("sdb", "\"rm\":true", "vfat", "FAT32", "LATER")))
        {
            Mounts = device =>
            {
                Assert.Equal("/dev/sdb1", device);
                Open(device, "LATER");
            }
        });

        Assert.Equal(folder, Assert.Single(sticks.All()).Drive);
    }

    [Fact]
    public void One_that_will_not_open_is_not_offered()
    {
        Assert.Empty(Sticks(AStick("sdb", "\"rm\":true", "vfat", "FAT32", "NO")).All());
        Assert.Empty(new LinuxSticks(new Programs(["nonsense"]), Opener(new Programs([])), _log).All());
        Assert.Empty(new LinuxSticks(new Programs([]) { Missing = true }, Opener(new Programs([])), _log).All());

        Assert.Equal(2, _log.Said.Count(line => line.StartsWith("The sticks could not be looked for: ", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_name_is_there_whatever_its_capitals_are()
    {
        string folder = Open("/dev/sdb1", "ONE");
        Directory.CreateDirectory(Path.Combine(folder, "GAMES"));
        LinuxSticks sticks = Sticks(AStick("sdb", "\"rm\":true", "ntfs", "", "ONE"));

        Assert.True(sticks.IsThere(folder + "/Games"));
        Assert.False(sticks.IsThere(folder + "/Game"));
        Assert.False(sticks.IsThere(_room + "/nowhere/Games"));
    }

    [Fact]
    public void One_that_was_pulled_out_is_not_there_though_its_folder_is()
    {
        // A file stands for the device, which is gone the moment it is out.
        string device = Path.Combine(_room, "sdb1");
        File.WriteAllText(device, "");
        string folder = Open(device, "ONE");
        LinuxSticks sticks = Sticks(
            $$"""{"name":"sdb","path":"{{device}}","type":"disk","rm":true,"fstype":"vfat","fsver":"FAT32","label":"ONE"}""");
        Assert.Single(sticks.All());
        Assert.True(sticks.IsThere(folder + "/"));

        File.Delete(device);
        Assert.False(sticks.IsThere(folder + "/"));

        File.WriteAllText(device, "");
        _openIn.Clear();
        WriteTheTable();
        Assert.False(sticks.IsThere(folder + "/"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(WritingOnAStick.Bite)]
    [InlineData(WritingOnAStick.Bite + 1)]
    public void A_file_is_copied_and_reads_back_the_same(int bytes)
    {
        byte[] contents = RandomNumberGenerator.GetBytes(bytes);
        string onto = Path.Combine(_room, "Game", "deeper", "onto.bin");
        LinuxSticks sticks = Sticks(OwnDisk);
        long copied = 0, read = 0;

        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(contents)), sticks.Copy(() => new MemoryStream(contents), onto, more => copied += more, default));
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(contents)), sticks.ReadBack(onto, more => read += more, default));
        Assert.Equal((bytes, bytes), (copied, read));
        Assert.Throws<IOException>(() => sticks.Copy(() => new MemoryStream(contents), onto, _ => { }, default));
        Assert.Throws<IOException>(() => sticks.Write(onto, "over it"));
        Assert.Equal(contents, File.ReadAllBytes(onto));
        Assert.Empty(_log.Said);
    }

    /// <summary>The whole way: two discs made here, opened, copied as one and read back, and then stopped half way.</summary>
    [Fact]
    public async Task A_set_goes_from_its_images_onto_a_stick_and_off_it_again()
    {
        string first = await AnImage(1, ("Start Here.hta", 9_000), ("AUTORUN/menu.js", 3_000), ("Game é/setup.exe", 300_000));
        string second = await AnImage(2, ("Start Here.hta", 9_001), ("AUTORUN/menu.js", 3_001), ("Game é/parts/setup-1.bin", 5_000_000));
        string stick = Open("/dev/sdb1", "KINGSTON");
        await File.WriteAllTextAsync(Path.Combine(stick, "holiday.jpg"), "theirs");
        MakeADisc screen = AScreenOverAFolder.Of(_room);
        CopyingToAStick copying = AStickOnTheScreen.Of(
            screen, Sticks(OwnDisk, AStick("sdb", "\"rm\":true", "exfat", "1.0", "KINGSTON")), new ImagesReadHere());

        // Stopped while it reads back, with everything on it.
        PropertyChangedEventHandler stop = (_, _) =>
        {
            if (screen.Work.Doing.StartsWith("Reading it back", StringComparison.Ordinal))
            {
                copying.StopTheCopy();
            }
        };
        screen.Work.PropertyChanged += stop;
        await copying.CopyIt([first, second], sticks => Task.FromResult<Stick?>(sticks[0]));
        screen.Work.PropertyChanged -= stop;

        Assert.Null(screen.Work.ItWentWrong);
        Assert.Equal($"Stopped. What had been copied is off {stick} again.", copying.HowTheCopyWent);
        Assert.Equal([Path.Combine(stick, "holiday.jpg")], Directory.GetFileSystemEntries(stick));

        await copying.CopyIt([first, second], sticks => Task.FromResult<Stick?>(sticks[0]));

        Assert.Null(screen.Work.ItWentWrong);
        Assert.False(copying.TheCopyWentBadly, copying.HowTheCopyWent);
        Assert.StartsWith($"{stick} holds the disc: 5 files, all read back and right.", copying.HowTheCopyWent, StringComparison.Ordinal);
        Assert.Equal(9_000, new FileInfo(Path.Combine(stick, "Start Here.hta")).Length);

        IReadOnlyList<ReadEntry> list = ChecksumList.Read(await File.ReadAllTextAsync(Path.Combine(stick, ChecksumList.FileName)));
        Assert.Equal(4, list.Count);
        Assert.All(list, entry =>
            Assert.Equal(entry.Sha256, new Sha256Hasher().Sha256(Path.Combine(stick, entry.RelativePath), default)));
    }

    private async Task<string> AnImage(int number, params (string Name, int Bytes)[] files)
    {
        string staged = Path.Combine(_room, $"disc {number}");
        List<ChecksumEntry> sums = [];

        foreach ((string name, int bytes) in files)
        {
            string full = Path.Combine(staged, name);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            byte[] contents = RandomNumberGenerator.GetBytes(bytes);
            await File.WriteAllBytesAsync(full, contents);
            sums.Add(new ChecksumEntry(name, Convert.ToHexStringLower(SHA256.HashData(contents)), bytes));
        }

        await File.WriteAllTextAsync(Path.Combine(staged, ChecksumList.FileName), ChecksumList.For("SET", sums));
        await File.WriteAllTextAsync(Path.Combine(staged, SetManifest.FileName), "what is on which disc");
        string image = Path.Combine(_room, $"SET - disc {number}.iso");
        Assert.IsType<Outcome<MadeImage>.Ok>(
            await new XorrisoImageMaker(new WindowsFileSystem(), new RunningPrograms()).Make(staged, image, "SET", false, number, 2, null, default));

        return image;
    }

    private static string AStick(string name, string about, string format, string version, string label) =>
        $$"""
        {"name":"{{name}}","path":"/dev/{{name}}","type":"disk",{{about}},"fstype":null,"fsver":null,"label":null,"parttype":null,"children":[
          {"name":"{{name}}1","path":"/dev/{{name}}1","type":"part","fstype":"{{format}}","fsver":{{(version.Length > 0 ? $"\"{version}\"" : "null")}},"label":"{{label}}","parttype":"0xc"}]}
        """;

    private static string[] Lines(params string[] drives) =>
        $$"""{"blockdevices":[{{string.Join(",", drives)}}]}""".Split('\n');

    private string Open(string device, string name)
    {
        string folder = Path.Combine(_room, name);
        Directory.CreateDirectory(folder);
        _openIn[device] = folder;
        WriteTheTable();
        return folder;
    }

    private void WriteTheTable() =>
        File.WriteAllLines(Path.Combine(_room, "table"), _openIn.Select(each => $"457 34 8:17 / {each.Value} rw,nosuid shared:901 - vfat {each.Key} rw"));

    private LinuxSticks Sticks(params string[] drives) => Sticks(new Programs(Lines(drives)));

    private LinuxSticks Sticks(Programs programs)
    {
        WriteTheTable();
        return new LinuxSticks(programs, Opener(programs), _log);
    }

    private WhereADiscIsOpened Opener(Programs programs) => new(programs, _log, Path.Combine(_room, "table"));

    private sealed class ALog : IKeepALog
    {
        public List<string> Said { get; } = [];

        public void Write(string line) => Said.Add(line);
    }

    private sealed class Programs(string[] says) : IRunPrograms
    {
        public bool Missing { get; init; }

        public Action<string> Mounts { get; init; } = _ => { };

        public bool Has(string program) => !Missing;

        public Task<int> Run(string program, IReadOnlyList<string> arguments, Action<string> said, CancellationToken ct)
        {
            if (Missing)
            {
                throw new Win32Exception(2, "No such file or directory");
            }

            if (program == "udisksctl")
            {
                Mounts(arguments[2]);
                return Task.FromResult(0);
            }

            Assert.Equal("lsblk", program);
            Assert.StartsWith("NAME,", arguments[^1], StringComparison.Ordinal);

            foreach (string line in says)
            {
                said(line);
            }

            return Task.FromResult(0);
        }
    }
}
