using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// A Linux folder holds names Windows cannot open, and a disc is read on
/// Windows. They are said before anything is written.
/// </summary>
public sealed class NamesALinuxFolderMayHold
{
    [Fact]
    public void An_ordinary_game_has_nothing_wrong_with_its_names() =>
        Assert.Empty(NamesWindowsCannotOpen.In(
        [
            "setup_hollow_knight_1.5.78.11833_(64bit)_(51898).exe", "Hollow Knight - Manual (EN).pdf",
            "Data/Čudesa/ゲーム.txt", @"Data\Čudesa\two.txt", ".hidden", "CONTENT.txt", "COM10.log", "console.exe", "my.con", "a b.c d"
        ]));

    [Theory]
    [InlineData("what?.txt", "has ? in its name, which Windows does not allow")]
    [InlineData("a:b*c.txt", "has * : in its name, which Windows does not allow")]
    [InlineData("a\u0007b.txt", "has a control character in its name, which Windows does not allow")]
    [InlineData("con.txt", "is a name Windows keeps for a device, CON")]
    [InlineData("Aux", "is a name Windows keeps for a device, AUX")]
    [InlineData("Nul.tar.gz", "is a name Windows keeps for a device, NUL")]
    [InlineData("AUX .txt", "is a name Windows keeps for a device, AUX")]
    [InlineData("notes.", "ends with a dot, which Windows drops")]
    [InlineData("notes ", "ends with a space, which Windows drops")]
    public void One_that_will_not_do_is_named_with_why(string name, string why)
    {
        ANameThatWillNotDo wrong = Assert.Single(NamesWindowsCannotOpen.In(["fine.txt", "Data/" + name]));

        Assert.Equal(@"Data\" + name, wrong.RelativePath);
        Assert.Equal(why, wrong.Why);
    }

    [Fact]
    public void A_folder_is_held_to_it_too_and_named_once_however_much_is_in_it() =>
        Assert.Equal(["bad: name"], NamesWindowsCannotOpen.In(["bad: name/a.txt", "bad: name/b.txt", "bad: name/deep/c.txt"]).Select(each => each.RelativePath));

    [Theory]
    [InlineData("Data/README.TXT", "Data/Readme.txt", @"Data\Readme.txt", "README.TXT")]
    [InlineData("DATA/one.txt", "Data/two.txt", "Data", "DATA")]
    [InlineData("DATA/one.txt", "Data/one.txt", "Data", "DATA")]
    public void Two_that_differ_only_in_capitals_are_one_to_Windows(string one, string other, string named, string with)
    {
        ANameThatWillNotDo wrong = Assert.Single(NamesWindowsCannotOpen.In([other, one]));

        Assert.Equal(named, wrong.RelativePath);
        Assert.Equal($"differs from {with} only in capitals, and to Windows they are one", wrong.Why);
    }

    [Fact]
    public void The_same_name_in_two_folders_is_two_files() =>
        Assert.Empty(NamesWindowsCannotOpen.In(["one/readme.txt", "two/README.TXT"]));

    [Fact]
    public async Task A_build_says_so_before_anything_is_written()
    {
        RecordingWriter wrote = new();
        Refusal no = Refused(await Building(wrote, AGame("what?.txt"), anyName: true));

        Assert.Equal("Windows could not open a file by this name", no.Headline);
        Assert.StartsWith("A disc is read on Windows. Nothing has been built. Rename it, or leave it off the disc, and build again.", no.Because, StringComparison.Ordinal);
        Assert.EndsWith("/games/Duke/what?.txt has ? in its name, which Windows does not allow.", no.Because, StringComparison.Ordinal);
        Assert.Empty(wrote.Everything);
    }

    [Fact]
    public async Task So_is_a_name_the_image_would_lose()
    {
        RecordingWriter wrote = new();
        Refusal no = Refused(await Building(wrote, AGame("a;b.txt"), anyName: true, NamesAnIsoImageLoses.Why));

        Assert.EndsWith("/games/Duke/a;b.txt has ; in its name, which an image made on this system cannot hold.", no.Because, StringComparison.Ordinal);
        Assert.Empty(wrote.Everything);
        Assert.IsType<Outcome<BuiltDiscs>.Ok>(await Building(wrote, AGame("a;b.txt"), anyName: true));
    }

    [Fact]
    public async Task On_Windows_nobody_is_stopped_over_a_name_that_was_always_taken()
    {
        // Windows 11 makes a file called aux.txt without a word, measured on
        // 1 January 2027, so a folder there can hold one and its disc is built.
        RecordingWriter wrote = new();

        Assert.IsType<Outcome<BuiltDiscs>.Ok>(await Building(wrote, AGame("aux.txt"), anyName: false));
        Assert.Contains(wrote.Everything, path => path.EndsWith("aux.txt", StringComparison.Ordinal));
    }

    [Fact]
    public void Everything_that_goes_on_is_looked_at_wherever_it_came_from()
    {
        DiscProject project = AGame("g?.bin") with
        {
            AddOns =
            [
                new AddOn(0, "/a/patch?.exe", "Patch", 1, [new AddOnPart("/a/patch|1.bin", 1)])
            ],
            Extras = new DiscExtras("/m/manual?.pdf", "/extras", ["/loose/map?.png", "/loose/folder"])
        };
        project = project with { Games = [project.Games[0] with { Own = [new GameExtra("/own/art?.png", GameExtraKind.Extra)] }] };

        string said = WhetherWindowsCanOpenTheNames.WhyNot(project, new ADisk(
            ("/extras", ["deep\\x?.txt"]), ("/loose/folder", ["y?.txt"])))!.Because;

        // Five are shown and the rest are counted.
        Assert.EndsWith("And 3 more.", said, StringComparison.Ordinal);
        Assert.Equal(5, said.Split("has ? in").Length - 1 + said.Split("has | in").Length - 1);

        foreach ((DiscProject only, string named) in new[]
                 {
                     (project with { Extras = null, AddOns = null }, "/own/art?.png"),
                     (project with { Extras = null, Games = AGame("fine").Games }, "/a/patch|1.bin"),
                     (project with { Extras = null, Games = AGame("fine").Games }, "/a/patch?.exe"),
                     (AGame("fine") with { Extras = project.Extras }, "/m/manual?.pdf"),
                     (AGame("fine") with { Extras = project.Extras }, "/extras/deep/x?.txt"),
                     (AGame("fine") with { Extras = project.Extras }, "/loose/map?.png"),
                     (AGame("fine") with { Extras = project.Extras }, "/loose/folder/y?.txt")
                 })
        {
            Assert.Contains(
                named + " has",
                WhetherWindowsCanOpenTheNames.WhyNot(only, new ADisk(
                    ("/extras", ["deep\\x?.txt"]), ("/loose/folder", ["y?.txt"])))!.Because,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void What_is_written_as_text_has_the_same_line_ends_wherever_it_is_made()
    {
        string project = TheProjectAsJson.Of(AGame("a.bin"), "2.6.0", "dvd5", "/out", DateTimeOffset.UnixEpoch);
        Assert.Contains("\r\n", project, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", project.Replace("\r\n", "", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void A_path_from_the_other_system_has_no_room_to_tell_and_one_from_here_has()
    {
        WindowsFileSystem disk = new();

        // To Windows a path from Linux is one on the drive it is at, so only
        // one of the two can be asked about on Linux alone.
        if (!OperatingSystem.IsWindows())
        {
            Assert.Null(disk.RoomAt(@"C:\out"));
        }

        Assert.Null(disk.RoomAt("  "));
        Assert.NotNull(disk.RoomAt(Path.Combine(Path.GetTempPath(), "not", "made", "yet")));
    }

    private static Refusal Refused(Outcome<BuiltDiscs> outcome) => Assert.IsType<Outcome<BuiltDiscs>.No>(outcome).Refusal;

    private static Task<Outcome<BuiltDiscs>> Building(RecordingWriter wrote, DiscProject project, bool anyName, Func<string, string?>? loses = null) =>
        new DiscBuilder(new ADisk(), wrote, new NoPictures(), new NoHash(), anyNameMayBeInAFolder: anyName, whatTheImageLoses: loses)
            .Build(project, Media.Dvd5, "/out", null, default);

    private static DiscProject AGame(string file) => new(
        "DUKE", [new GameFolder("/games/Duke", GameKind.FilesOnly, "Duke", "Duke", null, [new ListedFile(file, 1)], [], null)], new DiscOptions());

    private sealed class NoHash : IHasher
    {
        public string Sha256(string path, CancellationToken ct) => new('0', 64);
    }

    private sealed class NoPictures : IImages
    {
        public ImageFacts Read(string path) => new(true, 512, 512, null);

        public void WriteIcon(string source, string destination)
        {
        }

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null)
        {
        }
    }

    /// <summary>A disk where everything asked about is there.</summary>
    private sealed class ADisk(params (string Folder, string[] Holds)[] folders) : IFileSystem
    {
        public bool FolderExists(string path) => folders.Length == 0 || folders.Any(each => each.Folder == path);

        public FolderListing List(string path) => new(
            path, [.. folders.Where(each => each.Folder == path).SelectMany(each => each.Holds).Select(name => new ListedFile(name, 1))]);
    }
}
