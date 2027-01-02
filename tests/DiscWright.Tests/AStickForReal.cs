using System.Security.Cryptography;

using DiscWright.Core;
using DiscWright.Imaging;
using DiscWright.Machine;
using DiscWright.Platform;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// The parts of a copy to a stick that only Windows can answer: a real image
/// opened with no letter, a real file written through and read back past
/// Windows' memory of it, and a real folder left as it was.
/// </summary>
/// <remarks>
/// A folder stands in for the stick, because a test machine has none. What a
/// real one adds is its own speed and its own faults, and those are tried by
/// hand.
/// </remarks>
public sealed class AStickForReal : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("discwright-stick-").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4095)]
    [InlineData(4096)]
    [InlineData((4 * 1024 * 1024) - 1)]
    [InlineData(4 * 1024 * 1024)]
    [InlineData((4 * 1024 * 1024) + 1)]
    [InlineData((8 * 1024 * 1024) + 4097)]
    public void A_file_is_copied_and_reads_back_the_same_whatever_its_length(int bytes)
    {
        byte[] contents = RandomNumberGenerator.GetBytes(bytes);
        string from = Path.Combine(_root, "from.bin");
        string onto = Path.Combine(_root, "Game", "deeper", "onto.bin");
        File.WriteAllBytes(from, contents);
        string sum = Convert.ToHexStringLower(SHA256.HashData(contents));
        long copied = 0;
        long read = 0;

        Assert.Equal(sum, new WindowsSticks().Copy(() => File.OpenRead(from), onto, more => copied += more, default));
        Assert.Equal(sum, new WindowsSticks().ReadBack(onto, more => read += more, default));
        Assert.Equal(contents, File.ReadAllBytes(onto));
        Assert.Equal((bytes, bytes), (copied, read));
    }

    [Fact]
    public void A_file_that_is_there_is_never_written_over()
    {
        string from = Path.Combine(_root, "from.bin");
        string theirs = Path.Combine(_root, "theirs.txt");
        File.WriteAllText(from, "the disc's");
        File.WriteAllText(theirs, "theirs");

        Assert.Throws<IOException>(() => new WindowsSticks().Copy(() => File.OpenRead(from), theirs, _ => { }, default));
        Assert.Throws<IOException>(() => new WindowsSticks().Write(theirs, "the disc's"));
        Assert.Equal("theirs", File.ReadAllText(theirs));
    }

    [Fact]
    public void Taking_off_leaves_a_folder_somebody_put_something_in()
    {
        Directory.CreateDirectory(Path.Combine(_root, "Game", "deeper"));
        Directory.CreateDirectory(Path.Combine(_root, "menu"));
        string ours = Path.Combine(_root, "Game", "deeper", "ours");
        string theirs = Path.Combine(_root, "menu", "theirs");
        File.WriteAllText(ours, "x");
        File.WriteAllText(theirs, "x");

        new WindowsSticks().TakeAway(
            [ours, Path.Combine(_root, "never got written")],
            [Path.Combine(_root, "Game"), Path.Combine(_root, "Game", "deeper"), Path.Combine(_root, "menu"), Path.Combine(_root, "never made")]);

        Assert.Equal([theirs], Directory.GetFileSystemEntries(Path.Combine(_root, "menu")));
        Assert.False(Directory.Exists(Path.Combine(_root, "Game")));
    }

    [Fact]
    public void The_drive_Windows_is_on_is_never_offered() =>
        Assert.DoesNotContain(new WindowsSticks().All(), stick =>
            Environment.SystemDirectory.StartsWith(stick.Drive, StringComparison.OrdinalIgnoreCase));

    [Fact]
    public void An_image_that_is_not_one_is_refused_in_a_sentence()
    {
        string image = Path.Combine(_root, "not one.iso");
        File.WriteAllText(image, "not an image");

        Refusal why = Assert.IsType<Outcome<IOpenedImage>.No>(new WindowsImageOpener(TimeSpan.FromSeconds(1)).Open(image)).Refusal;

        Assert.Equal("not one.iso could not be opened", why.Headline);
        File.Delete(image);
    }

    /// <summary>
    /// The whole way on real files: two discs made as this program makes
    /// them, opened, copied as one and read back, with no drive appearing.
    /// </summary>
    [Fact]
    public async Task A_real_set_goes_from_its_images_onto_a_folder()
    {
        string first = await AnImage(1, ("Start Here.hta", 9_000), ("menu\\menu.js", 3_000), ("Game é\\setup.exe", 300_000));
        string second = await AnImage(2, ("Start Here.hta", 9_001), ("menu\\menu.js", 3_001), ("Game é\\setup-1.bin", 5_000_000));
        string stick = Path.Combine(_root, "stick");
        Directory.CreateDirectory(stick);
        MakeADisc screen = AScreenOverAFolder.Of(_root);
        List<string[]> letters = [];
        screen.Work.PropertyChanged += (_, _) => letters.Add(Environment.GetLogicalDrives());
        string[] before = Environment.GetLogicalDrives();
        CopyingToAStick copying = AStickOnTheScreen.Of(screen, new AFolderForAStick(stick), new WindowsImageOpener());

        await copying.CopyIt([first, second], sticks => Task.FromResult<Stick?>(sticks[0]));

        Assert.Null(screen.Work.ItWentWrong);
        Assert.All(letters, now => Assert.Equal(before, now));
        Assert.False(copying.TheCopyWentBadly, copying.HowTheCopyWent);
        Assert.Equal(9_000, new FileInfo(Path.Combine(stick, "Start Here.hta")).Length);
        Assert.Equal(3_000, new FileInfo(Path.Combine(stick, "menu", "menu.js")).Length);
        Assert.Equal(
            await File.ReadAllBytesAsync(Path.Combine(_root, "disc 2", "Game é", "setup-1.bin")),
            await File.ReadAllBytesAsync(Path.Combine(stick, "Game é", "setup-1.bin")));

        IReadOnlyList<ReadEntry> list = ChecksumList.Read(await File.ReadAllTextAsync(Path.Combine(stick, ChecksumList.FileName)));
        Assert.Equal(4, list.Count);
        Assert.All(list, entry =>
            Assert.Equal(entry.Sha256, new Sha256Hasher().Sha256(Path.Combine(stick, entry.RelativePath), default)));

        // Shut again, or the images could not be deleted.
        File.Delete(first);
        File.Delete(second);
    }

    private async Task<string> AnImage(int number, params (string Name, int Bytes)[] files)
    {
        string staged = Path.Combine(_root, $"disc {number}");
        List<ChecksumEntry> sums = [];

        foreach ((string name, int bytes) in files)
        {
            string full = Path.Combine(staged, name);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            byte[] contents = RandomNumberGenerator.GetBytes(bytes);
            await File.WriteAllBytesAsync(full, contents);
            sums.Add(new ChecksumEntry(name.Replace('\\', '/'), Convert.ToHexStringLower(SHA256.HashData(contents)), bytes));
        }

        await File.WriteAllTextAsync(Path.Combine(staged, ChecksumList.FileName), ChecksumList.For("SET", sums));

        // On every disc of a real set and in no disc's own list. Without it
        // here a real set lost its list on the stick, and this was green.
        await File.WriteAllTextAsync(Path.Combine(staged, SetManifest.FileName), "what is on which disc");
        string image = Path.Combine(_root, $"SET - disc {number}.iso");
        Assert.IsType<Outcome<MadeImage>.Ok>(
            await new WindowsImageMaker(new WindowsFileSystem()).Make(staged, image, "SET", false, number, 2, null, default));

        return image;
    }

    /// <summary>The real copy, with a folder where the stick's letter would be.</summary>
    private sealed class AFolderForAStick(string folder) : ISticks
    {
        private readonly WindowsSticks _real = new();

        public IReadOnlyList<Stick> All() => [new(folder, "A FOLDER", "NTFS", long.MaxValue, long.MaxValue, 4096)];

        public bool IsThere(string path) => _real.IsThere(path);

        public string Copy(Func<Stream> from, string onto, Action<long> read, CancellationToken ct) => _real.Copy(from, onto, read, ct);

        public void Write(string path, string text) => _real.Write(path, text);

        public string ReadBack(string path, Action<long> read, CancellationToken ct) => _real.ReadBack(path, read, ct);

        public void TakeAway(IReadOnlyList<string> files, IReadOnlyList<string> folders) => _real.TakeAway(files, folders);
    }
}
