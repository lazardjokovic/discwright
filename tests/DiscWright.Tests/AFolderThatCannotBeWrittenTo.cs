using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// Building where nothing can be made is said as that, and not as a fault
/// worth reporting.
/// </summary>
public sealed class AFolderThatCannotBeWrittenTo
{
    private const string Into = "/media/a stick/discs";

    [Theory]
    [InlineData("an account that may not write there")]
    [InlineData("a drive that is not there")]
    [InlineData("a stick that is read only")]
    [InlineData("a name the system will not have")]
    public async Task Each_ordinary_reason_is_this_refusal(string why)
    {
        Exception thrown = why switch
        {
            "an account that may not write there" => new UnauthorizedAccessException("Access to the path is denied."),
            "a drive that is not there" => new DirectoryNotFoundException("Could not find a part of the path."),
            "a stick that is read only" => new IOException("Read-only file system"),
            _ => new NotSupportedException("The given path's format is not supported.")
        };
        AWriterThatCannotBegin writer = new(thrown);

        Refusal no = Assert.IsType<Outcome<BuiltDiscs>.No>(await Build(writer)).Refusal;

        Assert.Equal("That folder cannot be written to", no.Headline);
        Assert.StartsWith($"The disc was to be built in {Into}, and nothing can be made there.", no.Because, StringComparison.Ordinal);
        Assert.EndsWith("Choose another folder and build again. Windows said: " + thrown.Message, no.Because, StringComparison.Ordinal);
        Assert.Empty(writer.Wrote);
    }

    [Fact]
    public async Task A_menu_still_open_is_still_said_as_that()
    {
        AWriterThatCannotBegin writer = new(new TheFolderIsInUse(Into, "in use", new IOException("in use")));

        Assert.Equal(
            Refusals.TheLastBuildIsStillOpen(Into).Headline,
            Assert.IsType<Outcome<BuiltDiscs>.No>(await Build(writer)).Refusal.Headline);
    }

    [Fact]
    public async Task Anything_else_is_not_dressed_as_this()
    {
        InvalidOperationException wrong = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Build(new AWriterThatCannotBegin(new InvalidOperationException("nobody expected this"))));

        Assert.Equal("nobody expected this", wrong.Message);
    }

    [Fact]
    public async Task A_file_that_fails_later_is_not_put_down_to_the_folder() =>
        await Assert.ThrowsAsync<IOException>(() => Build(new AWriterThatCannotBegin(null)));

    private static Task<Outcome<BuiltDiscs>> Build(AWriterThatCannotBegin writer) =>
        new DiscBuilder(new ADiskWithEverything(), writer, new NoPictures(), new Sha256Hasher()).Build(
            new DiscProject(
                "DUKE",
                [new GameFolder("/games/Duke", GameKind.FilesOnly, "Duke", "Duke", null, [new ListedFile("a.bin", 1)], [], null)],
                new DiscOptions()),
            Media.Dvd5, Into, null, default);

    /// <summary>One that fails as it begins on a disc, or at the first file when it is given nothing.</summary>
    private sealed class AWriterThatCannotBegin(Exception? because) : IStageWriter
    {
        internal List<string> Wrote { get; } = [];

        public void EmptyTheFolder(string path)
        {
            if (because is not null)
            {
                throw because;
            }
        }

        public void MakeFolder(string path) => Wrote.Add(path);

        public void Copy(string source, string destination) => throw new IOException("There is not enough space on the disk.");

        public void CopyPart(string source, long offset, long bytes, string destination) => Wrote.Add(destination);

        public void WriteText(string path, string text) => Wrote.Add(path);

        public void WriteAsAWave(string ogg, string destination) => Wrote.Add(destination);

        public bool WriteAVideo(string video, string destination)
        {
            Wrote.Add(destination);

            return true;
        }

        public void WriteBytes(string path, byte[] bytes) => Wrote.Add(path);

        public void WriteAutorunText(string path, string text) => Wrote.Add(path);
    }

    private sealed class ADiskWithEverything : IFileSystem
    {
        public bool FolderExists(string path) => true;

        public FolderListing List(string path) => new(path, []);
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
}
