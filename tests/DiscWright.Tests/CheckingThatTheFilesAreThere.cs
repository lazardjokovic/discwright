using DiscWright.Core;
using DiscWright.Core.Recognisers;
using DiscWright.Platform;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// Check the files: whether everything a disc would be made of is still where
/// it was added from. xniwo, discwright#98.
/// </summary>
public sealed class CheckingThatTheFilesAreThere : IDisposable
{
    private static readonly GameFolderReader Reader = GameFolderReader.InTheUsualOrder(new NoFacts());

    private readonly string _root = Path.Combine(Path.GetTempPath(), "dwthere_" + Guid.NewGuid().ToString("N")[..8]);

    public CheckingThatTheFilesAreThere() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    // ------------------------------------------------------------ the looking

    private static readonly DiscProject ADisc = new(
        "DISC",
        [
            AGame("Ion", 3, own: @"D:\books\ion.pdf"),
            AGame("Raptor", 2)
        ],
        new DiscOptions(Design: new MenuDesign(Border: @"D:\art\stone.png")),
        new DiscArtwork(IconPath: @"D:\art\disc.ico", CoverPath: @"D:\art\cover.jpg"),
        new DiscExtras(ManualPath: @"D:\books\all.pdf", ExtrasFolderPath: @"D:\extras", LooseItems: [@"D:\loose\map.png"], MusicPath: @"D:\art\tune.mp3"),
        [
            new AddOn(1, @"D:\patches\patch_raptor.exe", "Patch 1.1", 70),
            new AddOn(0, @"D:\patches\dlc.exe", "The Moon", 900, [new AddOnPart(@"D:\patches\dlc.exe", 100), new AddOnPart(@"D:\patches\dlc-1.bin", 800)])
        ]);

    private static GameFolder AGame(string name, int files, string? own = null) => new(
        @"D:\games\" + name, GameKind.GogInstaller, name, name, null,
        [.. Enumerable.Range(1, files).Select(at => new ListedFile($"sub/{name}-{at}.bin", at * 10))], [], null,
        own is null ? null : [new GameExtra(own, GameExtraKind.Manual)]);

    /// <summary>Everything the disc above is made of, and how big.</summary>
    private static Dictionary<string, long> TheDisk() => new(StringComparer.OrdinalIgnoreCase)
    {
        [@"D:\games\Ion\sub\Ion-1.bin"] = 10,
        [@"D:\games\Ion\sub\Ion-2.bin"] = 20,
        [@"D:\games\Ion\sub\Ion-3.bin"] = 30,
        [@"D:\games\Raptor\sub\Raptor-1.bin"] = 10,
        [@"D:\games\Raptor\sub\Raptor-2.bin"] = 20,
        [@"D:\books\ion.pdf"] = 5,
        [@"D:\books\all.pdf"] = 5,
        [@"D:\art\stone.png"] = 5,
        [@"D:\art\disc.ico"] = 5,
        [@"D:\art\cover.jpg"] = 5,
        [@"D:\art\tune.mp3"] = 5,
        [@"D:\loose\map.png"] = 5,
        [@"D:\patches\patch_raptor.exe"] = 70,
        [@"D:\patches\dlc.exe"] = 100,
        [@"D:\patches\dlc-1.bin"] = 800
    };

    private static WhatIsStillThere LookOn(Dictionary<string, long> disk, params string[] foldersGone)
    {
        string[] folders = [@"D:\games\Ion", @"D:\games\Raptor", @"D:\extras"];

        return WhatIsStillThere.On(ADisc, disk.ContainsKey, folder => folders.Except(foldersGone).Contains(folder), path => disk[path]);
    }

    [Fact]
    public void With_everything_there_it_says_so_and_how_much_was_looked_at()
    {
        WhatIsStillThere found = LookOn(TheDisk());

        Assert.True(found.IsAllWell);
        // Every file above, and the folder of extras.
        Assert.Equal(TheDisk().Count + 1, found.Looked);
        Assert.Equal("Everything is still there. 16 files were looked at.", found.InWords());
    }

    [Theory]
    [InlineData(@"D:\games\Ion\sub\Ion-2.bin", "Ion-2.bin of Ion")]
    [InlineData(@"D:\books\ion.pdf", "ion.pdf of Ion")]
    [InlineData(@"D:\patches\patch_raptor.exe", "Patch 1.1 for Raptor")]
    [InlineData(@"D:\patches\dlc.exe", "The Moon for Ion")]
    [InlineData(@"D:\patches\dlc-1.bin", "dlc-1.bin of The Moon for Ion")]
    [InlineData(@"D:\books\all.pdf", "the manual, all.pdf")]
    [InlineData(@"D:\art\stone.png", "the menu's picture, stone.png")]
    [InlineData(@"D:\art\disc.ico", "the disc icon, disc.ico")]
    [InlineData(@"D:\art\cover.jpg", "the cover, cover.jpg")]
    [InlineData(@"D:\art\tune.mp3", "the music, tune.mp3")]
    [InlineData(@"D:\loose\map.png", "the extra, map.png")]
    public void Any_one_thing_that_has_gone_is_named(string path, string called)
    {
        Dictionary<string, long> disk = TheDisk();
        Assert.True(disk.Remove(path));

        WhatIsStillThere found = LookOn(disk);

        Assert.Equal([called], found.Gone);
        Assert.Empty(found.Changed);
        Assert.Equal($"1 thing is not there any more: {called}.", found.InWords());
    }

    [Fact]
    public void A_folder_of_extras_that_has_gone_is_named() =>
        Assert.Equal(["the extras folder, extras"], LookOn(TheDisk(), @"D:\extras").Gone);

    /// <summary>One thing, and not each of its files.</summary>
    [Fact]
    public void A_game_that_has_gone_is_one_thing_and_its_add_on_elsewhere_is_still_looked_at()
    {
        WhatIsStillThere found = LookOn(TheDisk(), @"D:\games\Raptor");

        Assert.Equal(["all of Raptor"], found.Gone);
        Assert.Equal(TheDisk().Count + 1 - 1, found.Looked);
    }

    [Theory]
    [InlineData(@"D:\games\Ion\sub\Ion-2.bin", "Ion-2.bin of Ion")]
    [InlineData(@"D:\patches\patch_raptor.exe", "Patch 1.1 for Raptor")]
    [InlineData(@"D:\patches\dlc-1.bin", "dlc-1.bin of The Moon for Ion")]
    public void One_that_is_another_size_is_named_with_what_to_do(string path, string called)
    {
        Dictionary<string, long> disk = TheDisk();
        disk[path] += 1;

        WhatIsStillThere found = LookOn(disk);

        Assert.Empty(found.Gone);
        Assert.Equal([called], found.Changed);
        Assert.Equal(
            $"1 file is another size than when added: {called}. Take the game off and add it again, so the disc is planned for what is there now.",
            found.InWords());
    }

    [Theory]
    [InlineData(2, "2 things are not there any more: a1 and a2.")]
    [InlineData(3, "3 things are not there any more: a1, a2 and a3.")]
    [InlineData(4, "4 things are not there any more: a1, a2, a3 and 1 more. The log names them all.")]
    [InlineData(1500, "1,500 things are not there any more: a1, a2, a3 and 1,497 more. The log names them all.")]
    public void A_few_are_named_and_the_rest_counted(int many, string says) =>
        Assert.Equal(says, new WhatIsStillThere(many, [.. Enumerable.Range(1, many).Select(at => "a" + at)], []).InWords());

    [Fact]
    public void It_stops_when_it_is_told_to()
    {
        using CancellationTokenSource stop = new();
        Dictionary<string, long> disk = TheDisk();
        int looked = 0;

        Assert.Throws<OperationCanceledException>(() => WhatIsStillThere.On(
            ADisc, disk.ContainsKey, _ => true, path => disk[path],
            far =>
            {
                looked = far;

                if (far == 4)
                {
                    stop.Cancel();
                }
            },
            stop.Token));
        Assert.Equal(4, looked);
    }

    // ------------------------------------------------------------ on the window

    private static (MakeADisc Screen, CheckingTheFiles Checking, List<string> Log) AScreen()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New(disk: new WindowsFileSystem(), reader: Reader);
        List<string> log = [];

        return (screen, AFileCheckOnTheScreen.Of(screen, File.Exists, Directory.Exists, path => new FileInfo(path).Length, log.Add), log);
    }

    private string AGameHere(string name)
    {
        string folder = Path.Combine(_root, name);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, $"setup_{name.ToLowerInvariant()}_1.0_(100).exe"), "a game");
        File.WriteAllText(Path.Combine(folder, $"setup_{name.ToLowerInvariant()}_1.0_(100)-1.bin"), "its other part");

        return folder;
    }

    private static GameFolder Read(string folder) =>
        Assert.IsType<Outcome<GameFolder>.Ok>(Reader.Read(new WindowsFileSystem().List(folder))).Value;

    [Fact]
    public async Task Pressed_with_all_of_it_there_it_says_so_and_the_list_is_as_it_was()
    {
        (MakeADisc screen, CheckingTheFiles checking, List<string> log) = AScreen();
        Assert.False(checking.CanBePressed);

        screen.Adding.Add(Read(AGameHere("Ion")));
        Assert.True(checking.CanBePressed);
        Assert.Equal("Check the files", checking.WhatTheLinkSays);

        await checking.LookOrStop();

        Assert.Equal("Everything is still there. 2 files were looked at.", checking.Said);
        Assert.False(checking.IsAWorry);
        Assert.False(checking.IsLooking);
        Assert.Single(screen.WhatGoesOnIt);
        Assert.Equal([checking.Said!], log);
    }

    /// <summary>A file gone is named and stays the build's to refuse, and the log has it too.</summary>
    [Fact]
    public async Task A_file_that_has_gone_is_said_as_a_worry()
    {
        (MakeADisc screen, CheckingTheFiles checking, List<string> log) = AScreen();
        string folder = AGameHere("Ion");
        screen.Adding.Add(Read(folder));
        File.Delete(Path.Combine(folder, "setup_ion_1.0_(100)-1.bin"));

        await checking.LookOrStop();

        Assert.Equal("1 thing is not there any more: setup_ion_1.0_(100)-1.bin of Ion.", checking.Said);
        Assert.True(checking.IsAWorry);
        Assert.Equal(["1 thing is not there any more: setup_ion_1.0_(100)-1.bin of Ion.", "  not there: setup_ion_1.0_(100)-1.bin of Ion"], log);
        Assert.False(screen.Reopening.AnyNotFound);
    }

    /// <summary>A game whose folder has gone gets the red row with Find it..., and what was found is still said.</summary>
    [Fact]
    public async Task A_game_that_has_gone_becomes_a_red_row()
    {
        (MakeADisc screen, CheckingTheFiles checking, _) = AScreen();
        screen.Adding.Add(Read(AGameHere("Ion")));
        string gone = AGameHere("Raptor");
        screen.Adding.Add(Read(gone));
        Directory.Delete(gone, recursive: true);

        await checking.LookOrStop();

        Assert.Single(screen.WhatGoesOnIt);
        Assert.Equal(gone, Assert.Single(screen.Reopening.NotFound).Folder);
        Assert.StartsWith("1 thing is not there any more: all of ", checking.Said, StringComparison.Ordinal);
        Assert.True(checking.IsAWorry);
    }

    /// <summary>What it found was about the list as it was.</summary>
    [Fact]
    public async Task Another_list_takes_away_what_was_said()
    {
        (MakeADisc screen, CheckingTheFiles checking, _) = AScreen();
        screen.Adding.Add(Read(AGameHere("Ion")));
        await checking.LookOrStop();
        Assert.NotNull(checking.Said);

        screen.Adding.Add(Read(AGameHere("Raptor")));

        Assert.Null(checking.Said);
    }

    /// <summary>What had gone was a picture, and another was chosen.</summary>
    [Fact]
    public async Task Another_picture_takes_away_what_was_said()
    {
        (MakeADisc screen, CheckingTheFiles checking, _) = AScreen();
        screen.Adding.Add(Read(AGameHere("Ion")));
        screen.Artwork.Cover = Path.Combine(_root, "gone.png");
        await checking.LookOrStop();
        Assert.Equal("1 thing is not there any more: the cover, gone.png.", checking.Said);

        screen.Artwork.Cover = null;

        Assert.Null(checking.Said);
    }

    [Fact]
    public async Task Pressed_again_while_it_looks_it_stops_and_says_nothing()
    {
        using ManualResetEventSlim begun = new();
        List<string> told = [];
        CheckingTheFiles checking = new(
            () => ADisc,
            (_, _, stop) =>
            {
                begun.Set();
                stop.WaitHandle.WaitOne();
                stop.ThrowIfCancellationRequested();
                return new WhatIsStillThere(0, [], []);
            },
            () => true, () => told.Add("gone"), told.Add);

        Task looking = checking.LookOrStop();
        Assert.True(begun.Wait(TimeSpan.FromSeconds(30)));
        Assert.True(checking.IsLooking);
        Assert.Equal(("Stop checking", "Looking..."), (checking.WhatTheLinkSays, checking.Said));

        await checking.LookOrStop();
        await looking;

        Assert.False(checking.IsLooking);
        Assert.Null(checking.Said);
        Assert.Empty(told);
    }

    /// <summary>A disk that fails under it is not left saying that it looks.</summary>
    [Fact]
    public async Task One_that_could_not_be_finished_says_so()
    {
        CheckingTheFiles checking = new(
            () => ADisc, (_, _, _) => throw new IOException("The device is not ready."), () => true, () => { }, _ => { });

        await checking.LookOrStop();

        Assert.False(checking.IsLooking);
        Assert.Equal("The files could not be looked at: The device is not ready.", checking.Said);
        Assert.True(checking.IsAWorry);
    }

    private sealed class NoFacts : IFileFacts
    {
        public string? ProductNameOf(string path) => null;
    }
}
