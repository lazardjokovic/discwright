using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Menu;
using DiscWright.Staging;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// A warning before somebody burns more discs than anybody means to: a large
/// game on a small size, when a larger one takes a few.
/// </summary>
public class AGreatManyDiscs
{
    private const long Mb = 1024 * 1024;
    private const long Gb = 1024 * Mb;

    [Theory]
    // Ten is not asked about and eleven is.
    [InlineData("DVD5", 40, null)]
    [InlineData("DVD5", 44, "That is 11 discs to burn and to swap | on DVD5: 11 | on DVD9: 7")]
    // The smallest size that brings it to a few, not the largest there is.
    [InlineData("CD", 20, "That is 40 discs to burn and to swap | on CD: 40 | on DVD5: 5")]
    [InlineData("DVD5", 200, "That is 50 discs to burn and to swap | on DVD5: 50 | on BD25: 9")]
    // None brings it to ten, so the one that takes the fewest.
    [InlineData("BD50", 1200, "That is 27 discs to burn and to swap | on BD50: 27 | on BDXL: 14")]
    // And with nothing larger there is nothing to say.
    [InlineData("BDXL", 1200, null)]
    public void It_is_said_with_the_size_that_takes_fewer(string size, int gigabytes, string? says)
    {
        Medium medium = Media.ByKey(size)!;

        // In files a CD holds one of and a DVD5 eight, so nothing is cut.
        DiscProject project = AProject(gigabytes, medium == Media.Cd ? 512 * Mb : Gb);
        int discs = Assert.IsType<Outcome<PlannedBuild>.Ok>(WhatWouldBeMade.For(project, medium, _ => 1000)).Value.Discs;

        Refusal? worry = ChoosingASize.AGreatManyDiscs(project, medium, discs, _ => 1000);

        Assert.Equal(
            says,
            worry is null ? null : string.Join(" | ", [worry.Headline, .. worry.Figures.Select(each => $"{each.Label}: {each.Value}")]));
    }

    [Fact]
    public void A_disc_for_each_of_many_games_is_what_was_asked_for()
    {
        // Twelve games with a disc each are twelve discs on any size.
        GameFolder[] games = [.. Enumerable.Range(1, 12).Select(at => AGame($"Game {at}", 1, 100 * Mb))];
        DiscProject project = new("Many", games, new DiscOptions(ADiscForEachGame: true));

        Assert.Null(ChoosingASize.AGreatManyDiscs(project, Media.Cd, 12, _ => 1000));
    }

    [Fact]
    public void The_window_says_it_stops_nobody_and_a_bad_name_comes_first()
    {
        MakeADisc screen = TheScreen();
        screen.Label = "Large";
        screen.Adding.Add(AGame("Large", 60, Gb));
        screen.OutputFolder = @"C:\out";
        screen.Medium = Media.Dvd5;

        Assert.Equal("That is 15 discs to burn and to swap", screen.Worry?.Headline);
        Assert.Contains("On a DVD9 8.5 GB (dual layer) it takes 9.", screen.Worry!.Because, StringComparison.Ordinal);
        Assert.True(screen.CanMakeIt);

        screen.Label = "名前"; // no such letters in AutoRun
        Assert.DoesNotContain("discs to burn", screen.Worry!.Headline, StringComparison.Ordinal);

        screen.Label = "Large";
        screen.Medium = Media.Bd25;
        Assert.Null(screen.Worry);
    }

    private static DiscProject AProject(int gigabytes, long eachFile) =>
        new("Large", [AGame("Large", (int)(gigabytes * Gb / eachFile), eachFile)], new DiscOptions());

    private static GameFolder AGame(string name, int files, long each)
    {
        ListedFile[] all = [.. Enumerable.Range(1, files).Select(at => new ListedFile($"setup_{name}-{at:000}.bin", each))];

        return new GameFolder(@"C:\games\" + name, GameKind.GogInstaller, name, name, all[0], all, [], null);
    }

    private static MakeADisc TheScreen() =>
        new(new TheMachine(
            new NoEncoding(),
            new ABuilderThatDoesNothing(),
            new ImagesThatDoNothing(),
            new NoDrives(),
            new ABurnerThatDoesNothing(),
            new AnEraserThatDoesNothing(),
            new ADiskWithNothingOnIt(),
            new NoHashing(),
            new NothingIsRemembered(),
            new ATrayThatShuts(),
            new NothingIsReleased(),
            new NoPreview(),
            new PicturesThatRead(),
            "2.0.0",
            _ => 1000,
            Patience: new AClockThatMovesItself().Patience));

    private sealed class NoEncoding : IAutorunEncoding
    {
        public string AsAutorunWillSeeIt(string text) => string.Concat(text.Select(each => each < 256 ? each : (char)63));
    }

    private sealed class ABuilderThatDoesNothing : IBuildDiscs
    {
        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BuiltDiscs>>(new BuiltDiscs([]));
    }

    private sealed class NoDrives : IFindRecorders
    {
        public IReadOnlyList<Recorder> All() => [];
    }

    private sealed class ImagesThatDoNothing : IMakeImages
    {
        public Task<Outcome<MadeImage>> Make(
            string stagedFolder, string imagePath, string label, bool wantsLegacyFileSystems,
            int discNumber, int ofDiscs, IProgress<ImageProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<MadeImage>>(new MadeImage(imagePath, 0, null));
    }

    private sealed class ABurnerThatDoesNothing : IBurnDiscs
    {
        public Task<Outcome<BurnedDisc>> Burn(
            string imagePath, Recorder onto, IProgress<BurnProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BurnedDisc>>(Refusals.ThereIsNoDiscWriter());
    }

    private sealed class AnEraserThatDoesNothing : IEraseDiscs
    {
        public Task<Outcome<string>> BlankIt(
            Recorder disc, IProgress<EraseProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<string>>(Refusals.ThereIsNoDiscWriter());
    }

    private sealed class ATrayThatShuts : IWorkTheTray
    {
        public bool ShutIt(Recorder drive) => true;

        public bool CanShutItsOwnTray(Recorder drive) => true;
    }

    private sealed class ADiskWithNothingOnIt : IFileSystem
    {
        public bool FolderExists(string path) => false;

        public FolderListing List(string path) => new(path, []);
    }

    private sealed class NoHashing : IHasher
    {
        public string Sha256(string path, CancellationToken ct) => string.Empty;
    }

    private sealed class NothingIsRemembered : IKeepTheSetsPlace
    {
        public string? WhatItSays(string folder) => null;

        public void Leave(string folder, string text)
        {
        }
    }

    private sealed class NothingIsReleased : IAskWhatIsReleased
    {
        public Task<WhatWasReleased> TheLatest(CancellationToken ct) =>
            Task.FromResult(new WhatWasReleased(null, null, "no asking in a test"));
    }

    private sealed class NoPreview : IShowTheMenu
    {
        public Outcome<IReadOnlyList<string>> Write(
            DiscProject project, Medium medium, Func<string, long> sizeOf, string into) =>
            Refusals.ThereIsNothingToPutOnADisc();
    }

    private sealed class PicturesThatRead : IImages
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
