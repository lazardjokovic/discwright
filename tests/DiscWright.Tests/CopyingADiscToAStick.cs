using DiscWright.Core;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// Copying a disc to a USB stick: what goes on, what stops it before a byte
/// is written, and that nothing else on the stick is ever touched.
/// </summary>
/// <remarks>
/// The stick here is a list in memory that refuses what a real one would. The
/// real copy, the real read back and a real image are <see cref="AStickForReal"/>.
/// </remarks>
public sealed class CopyingADiscToAStick : IDisposable
{
    private readonly string _built = Directory.CreateTempSubdirectory("discwright-built-").FullName;

    public void Dispose() => Directory.Delete(_built, true);

    // ------------------------------------------------------------ what goes on

    [Fact]
    public void A_set_goes_on_as_one_with_the_first_discs_own_files()
    {
        IReadOnlyList<OntoTheStick> files = WhatGoesOnAStick.From(
        [
            [new("Start Here.hta", 10), new("menu\\set.js", 5), new("checksums.sha256", 3), new("Game\\setup.exe", 100)],
            [new("start here.hta", 11), new("menu/set.js", 6), new("checksums.sha256", 4), new("Game\\setup-1.bin", 200)]
        ]);

        Assert.Equal(
            [(0, "Start Here.hta"), (0, "menu\\set.js"), (0, "Game\\setup.exe"), (1, "Game\\setup-1.bin")],
            files.Select(each => (each.Disc, each.File.RelativePath)));
    }

    [Fact]
    public void One_disc_keeps_its_own_list() =>
        Assert.Equal(2, WhatGoesOnAStick.From([[new("a.txt", 1), new("checksums.sha256", 3)]]).Count);

    [Fact]
    public void A_set_gets_one_list_that_names_every_file_with_the_sum_of_the_disc_it_came_from()
    {
        IReadOnlyList<OntoTheStick> files = WhatGoesOnAStick.From([[new("menu\\a", 1), new("x", 2)], [new("menu\\a", 1), new("y", 3)]]);
        string? list = WhatGoesOnAStick.TheListOf(
            "GAME", files,
            [
                ChecksumList.For("GAME", [new("menu/a", "aa", 1), new("x", "bb", 2)]),
                ChecksumList.For("GAME", [new("menu/a", "ff", 1), new("y", "cc", 3)])
            ]);

        Assert.Equal(
            [("menu/a", "aa"), ("x", "bb"), ("y", "cc")],
            ChecksumList.Read(list!).Select(entry => (entry.RelativePath, entry.Sha256)));
        Assert.Contains("3 files, 6 bytes", list, StringComparison.Ordinal);
    }

    [Fact]
    public void The_file_that_says_what_is_on_which_disc_is_not_missed_from_the_list()
    {
        IReadOnlyList<OntoTheStick> files = WhatGoesOnAStick.From(
            [[new(SetManifest.FileName, 9), new("x", 2)], [new(SetManifest.FileName, 9), new("y", 3)]]);

        string? list = WhatGoesOnAStick.TheListOf(
            "GAME", files, [ChecksumList.For("GAME", [new("x", "bb", 2)]), ChecksumList.For("GAME", [new("y", "cc", 3)])]);

        Assert.Equal(["x", "y"], ChecksumList.Read(list!).Select(entry => entry.RelativePath));
    }

    [Fact]
    public void There_is_no_list_when_a_disc_has_none_or_leaves_a_file_out()
    {
        IReadOnlyList<OntoTheStick> files = WhatGoesOnAStick.From([[new("x", 2)], [new("y", 3)]]);
        string whole = ChecksumList.For("GAME", [new("x", "bb", 2)]);

        Assert.Null(WhatGoesOnAStick.TheListOf("GAME", files, [whole, null]));
        Assert.Null(WhatGoesOnAStick.TheListOf("GAME", files, [whole, whole]));
        Assert.Null(WhatGoesOnAStick.TheListOf("GAME", files, [whole]));
    }

    // --------------------------------------------------------------- what stops it

    [Theory]
    [InlineData("FAT32", 4294967295, false)]
    [InlineData("FAT32", 4294967296, true)]
    [InlineData("FAT", 4294967296, true)]
    [InlineData("exFAT", 4294967296, false)]
    [InlineData("NTFS", 4294967296, false)]
    public void A_file_of_4_GB_is_refused_on_FAT32_alone(string format, long bytes, bool refused)
    {
        Refusal? why = WhatGoesOnAStick.WhyNot(
            AStick() with { Format = format, Free = long.MaxValue }, [new(0, new("Game\\big.bin", bytes))], []);

        Assert.Equal(refused, why is not null);
        Assert.True(why is null || why.Headline.Contains("big.bin", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(65536, false)]
    [InlineData(65535, true)]
    public void The_room_counts_what_each_file_really_takes(long free, bool refused)
    {
        // Two files of a byte take a cluster each.
        Refusal? why = WhatGoesOnAStick.WhyNot(AStick() with { Free = free }, [new(0, new("a", 1)), new(0, new("b", 1))], []);

        Assert.Equal(refused, why is not null);
    }

    [Theory]
    [InlineData(1, "Game is on it")]
    [InlineData(2, "Game and menu are on it")]
    [InlineData(3, "Game, menu and Extras are on it")]
    [InlineData(5, "Game, menu and 3 more are on it")]
    public void What_is_there_already_is_named(int howMany, string said)
    {
        string[] there = ["Game", "menu", "Extras", "Start Here.hta", "autorun.inf"];

        Assert.Contains(
            said,
            WhatGoesOnAStick.WhyNot(AStick(), [new(0, new("a", 1))], there[..howMany])!.Because,
            StringComparison.Ordinal);
    }

    // ---------------------------------------------------------------- the copy

    [Fact]
    public async Task Copies_a_whole_set_reads_it_all_back_and_shuts_the_images()
    {
        AStickInMemory stick = new();
        TheImagesInMemory images = ASet();
        CopyingToAStick copying = Copying(stick, images, out TheWork work);

        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.Null(work.ItWentWrong);
        Assert.False(copying.TheCopyWentBadly);
        Assert.StartsWith("E: holds the disc: 3 files, all read back and right.", copying.HowTheCopyWent, StringComparison.Ordinal);
        Assert.Equal(["E:\\Game\\one.bin", "E:\\Game\\two.bin", "E:\\menu\\menu.js"], stick.Held.Keys.Order(StringComparer.Ordinal));
        Assert.Equal("the menu of disc 1", stick.Held["E:\\menu\\menu.js"]);
        Assert.Equal(3, stick.ReadBackFiles.Count);
        Assert.Equal(2, images.Shut);
        Assert.False(work.IsWorking);
        Assert.True(copying.CanCopy);
        Assert.False(copying.CanStopTheCopy);
    }

    [Theory]
    [InlineData(true, "open Start Here on the stick, because")]
    [InlineData(false, "open menu.hta in the AUTORUN folder on the stick, because")]
    public async Task Says_which_file_opens_the_menu(bool startHere, string said)
    {
        TheImagesInMemory images = ASet();

        if (startHere)
        {
            images["1.iso"]["Start Here.hta"] = "the way in";
        }

        CopyingToAStick copying = Copying(new AStickInMemory(), images, out _);
        await copying.CopyIt(["1.iso"], TheFirst);

        Assert.Contains(said, copying.HowTheCopyWent, StringComparison.Ordinal);
        Assert.Contains("This PC once", copying.HowTheCopyWent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_bar_runs_once_from_end_to_end_and_never_back()
    {
        List<double> far = [];
        CopyingToAStick copying = Copying(new AStickInMemory(), ASet(), out _, (_, at) => far.Add(at));

        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.Equal(far.Order(), far);
        Assert.Contains(0.5, far);
        Assert.Equal(1, far[^1]);
    }

    [Fact]
    public async Task Says_so_when_no_stick_is_in()
    {
        TheImagesInMemory images = ASet();
        CopyingToAStick copying = Copying(new AStickInMemory { In = [] }, images, out TheWork work);

        await copying.CopyIt(["1.iso"], _ => throw new InvalidOperationException("There was nothing to ask about."));

        Assert.Equal("No USB stick was found", work.ItWentWrong?.Headline);
        Assert.Equal(0, images.Opened);
    }

    [Fact]
    public async Task Copies_nothing_when_no_stick_is_picked()
    {
        AStickInMemory stick = new();
        CopyingToAStick copying = Copying(stick, ASet(), out TheWork work);

        await copying.CopyIt(["1.iso"], _ => Task.FromResult<Stick?>(null));

        Assert.Empty(stick.Held);
        Assert.Null(work.ItWentWrong);
        Assert.Equal(string.Empty, copying.HowTheCopyWent);
        Assert.True(copying.CanCopy);
    }

    [Fact]
    public async Task Leaves_a_stick_alone_that_has_anything_of_the_same_name()
    {
        AStickInMemory stick = new();
        stick.Held["E:\\menu\\something of theirs"] = "theirs";
        TheImagesInMemory images = ASet();
        CopyingToAStick copying = Copying(stick, images, out TheWork work);

        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.Equal("There is something on E: already", work.ItWentWrong?.Headline);
        Assert.Equal(["E:\\menu\\something of theirs"], stick.Held.Keys);
        Assert.Equal(2, images.Shut);
    }

    [Fact]
    public async Task Opens_the_other_disc_no_more_when_one_will_not_open()
    {
        AStickInMemory stick = new();
        TheImagesInMemory images = ASet();
        CopyingToAStick copying = Copying(stick, images, out TheWork work);

        await copying.CopyIt(["1.iso", "not there.iso"], TheFirst);

        Assert.Contains("not there.iso", work.ItWentWrong!.Headline, StringComparison.Ordinal);
        Assert.Empty(stick.Held);
        Assert.Equal(1, images.Shut);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Stopped_it_takes_off_what_it_put_on_and_nothing_else(int atFile)
    {
        AStickInMemory stick = new();
        stick.Held["E:\\holiday.jpg"] = "theirs";
        CopyingToAStick copying = Copying(stick, ASet(), out TheWork work);
        stick.BeforeCopying = file =>
        {
            if (file == atFile)
            {
                Assert.True(copying.CanStopTheCopy);
                Assert.Equal("Stop and close", copying.BeforeLeavingIt()?.TheOtherWay);
                Assert.False(copying.IsEnding());
                copying.StopTheCopy();
                Assert.False(copying.CanStopTheCopy);

                // Closed now, the window waits for the tidying and asks nothing.
                Assert.True(copying.IsEnding());
                Assert.Null(copying.BeforeLeavingIt());
            }
        };

        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.Equal(["E:\\holiday.jpg"], stick.Held.Keys);
        Assert.Null(work.ItWentWrong);
        Assert.Equal("Stopped. What had been copied is off E: again.", copying.HowTheCopyWent);
        Assert.Null(copying.BeforeLeavingIt());
        Assert.False(copying.IsEnding());
        Assert.False(copying.EndedWithBadNews());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Left_by_closing_it_is_stopped_and_what_stayed_on_the_stick_is_bad_news(bool cannotBeTidied)
    {
        AStickInMemory stick = new() { CannotBeTidied = cannotBeTidied };
        CopyingToAStick copying = Copying(stick, ASet(), out _);
        stick.BeforeCopying = file => (file == 2 ? copying.LeaveIt : (Action)(() => { }))();

        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.Equal(cannotBeTidied, stick.Held.Count > 0);
        Assert.Equal(cannotBeTidied, copying.EndedWithBadNews());
    }

    /// <summary>A disc opened on Windows has one stroke between its folders, and one opened on Linux the other.</summary>
    [Theory]
    [InlineData('\\')]
    [InlineData('/')]
    public async Task Stopped_it_takes_the_folders_off_as_well_whichever_way_they_are_written(char stroke)
    {
        AStickInMemory stick = new();
        TheImagesInMemory images = [];
        images["1.iso"] = new() { [$"Game{stroke}one{stroke}setup.exe"] = "the game", ["autorun.inf"] = "the sign" };
        CopyingToAStick copying = Copying(stick, images, out _);
        stick.BeforeReading = _ => copying.StopTheCopy();

        await copying.CopyIt(["1.iso"], TheFirst);

        Assert.Equal(["E:\\Game", $"E:\\Game{stroke}one"], stick.FoldersTakenAway);
    }

    [Fact]
    public async Task Stopped_while_it_reads_back_it_takes_everything_off_too()
    {
        AStickInMemory stick = new();
        CopyingToAStick copying = Copying(stick, ASet(), out _);
        stick.BeforeReading = _ => copying.StopTheCopy();

        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.Empty(stick.Held);
    }

    [Theory]
    [InlineData(false, "is off the stick again")]
    [InlineData(true, "is still on the stick")]
    public async Task A_stick_pulled_out_is_said_and_so_is_what_it_was_left_with(bool goneForGood, string said)
    {
        AStickInMemory stick = new() { CannotBeTidied = goneForGood };
        stick.BeforeCopying = file => _ = file == 2 ? throw new IOException("The device is not ready.") : 0;
        CopyingToAStick copying = Copying(stick, ASet(), out TheWork work);

        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.Equal("The copy to E: did not finish", work.ItWentWrong?.Headline);
        Assert.Contains(said, work.ItWentWrong!.Because, StringComparison.Ordinal);
        Assert.Contains("not ready", work.ItWentWrong.Because, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_file_that_comes_back_wrong_or_not_at_all_is_bad_news(bool willNotRead)
    {
        AStickInMemory stick = new();
        stick.BeforeReading = path =>
        {
            if (path.EndsWith("one.bin", StringComparison.Ordinal))
            {
                stick.Held[path] = "worn out";
                _ = willNotRead ? throw new IOException("Data error (cyclic redundancy check).") : 0;
            }
        };
        CopyingToAStick copying = Copying(stick, ASet(), out _);

        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.True(copying.TheCopyWentBadly);
        Assert.StartsWith("1 of 3 files on E: did not read back", copying.HowTheCopyWent, StringComparison.Ordinal);
        Assert.Contains("one.bin", copying.HowTheCopyWent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_stick_pulled_out_while_it_reads_back_is_not_called_a_bad_one()
    {
        // Found on a virtual drive on 30 December 2026: "The stick may be
        // failing. Try another one", over a copy that was right.
        AStickInMemory stick = new();
        stick.BeforeReading = path =>
        {
            stick.PulledOut = stick.ReadBackFiles.Count == 1;

            if (stick.PulledOut)
            {
                throw new DirectoryNotFoundException("Could not find a part of the path.");
            }
        };
        CopyingToAStick copying = Copying(stick, ASet(), out TheWork work);

        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.True(copying.TheCopyWentBadly);
        Assert.StartsWith("E: was pulled out while it was being read back", copying.HowTheCopyWent, StringComparison.Ordinal);
        Assert.DoesNotContain("failing", copying.HowTheCopyWent, StringComparison.Ordinal);
        Assert.Null(work.ItWentWrong);
        Assert.True(copying.CanCopy);
    }

    [Fact]
    public async Task Something_nobody_expected_is_an_answer_and_the_button_comes_back()
    {
        AStickInMemory stick = new() { BeforeCopying = _ => throw new InvalidOperationException("odd") };
        CopyingToAStick copying = Copying(stick, ASet(), out TheWork work);

        await copying.CopyIt(["1.iso"], TheFirst);

        Assert.Equal("Something went wrong while copying to the stick", work.ItWentWrong?.Headline);
        Assert.False(work.IsWorking);
        Assert.True(copying.CanCopy);
    }

    // --------------------------------------------------------------- the button

    [Fact]
    public async Task The_line_about_a_copy_goes_when_something_else_runs()
    {
        CopyingToAStick copying = Copying(new AStickInMemory(), ASet(), out TheWork work);
        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.NotEqual(string.Empty, copying.HowTheCopyWent);

        await _screen!.Erasing.EraseADisc(_ => Task.FromResult<Recorder?>(null));

        Assert.Equal(string.Empty, copying.HowTheCopyWent);
        Assert.False(work.IsWorking);
        Assert.True(copying.CanCopy);
    }

    [Fact]
    public async Task The_button_and_the_line_go_when_there_is_nothing_built_where_the_window_looks()
    {
        CopyingToAStick copying = Copying(new AStickInMemory(), ASet(), out _);
        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);
        List<string?> told = [];
        copying.PropertyChanged += (_, said) => told.Add(said.PropertyName);

        _screen!.OutputFolder = Path.Combine(_built, "nothing here");

        Assert.False(copying.CanCopy);
        Assert.Equal(string.Empty, copying.HowTheCopyWent);
        Assert.Contains(nameof(copying.CanCopy), told);
        Assert.Contains(nameof(copying.HowTheCopyWent), told);
    }

    [Fact]
    public async Task While_it_copies_nothing_else_can_be_started()
    {
        AStickInMemory stick = new();
        CopyingToAStick copying = Copying(stick, ASet(), out _);
        List<bool> live = [];
        stick.BeforeCopying = _ => live.AddRange([copying.CanCopy, _screen!.Burning.CanBurn, _screen.Erasing.CanErase, _screen.CanMakeIt]);

        Assert.True(copying.CanCopy);
        await copying.CopyIt(["1.iso", "2.iso"], TheFirst);

        Assert.Equal(12, live.Count);
        Assert.DoesNotContain(true, live);
        Assert.True(_screen!.Burning.CanBurn);
    }

    // ---------------------------------------------------------------- the pieces

    private static Task<Stick?> TheFirst(IReadOnlyList<Stick> sticks) => Task.FromResult<Stick?>(sticks[0]);

    private static Stick AStick() => new("E:", "KINGSTON", "NTFS", 16_000_000_000, 8_000_000_000, 32768);

    private MakeADisc? _screen;

    /// <summary>The area, joined to a screen that has an image where it looks for them.</summary>
    private CopyingToAStick Copying(
        ISticks stick, IOpenImages images, out TheWork work, Action<string, double>? say = null)
    {
        File.WriteAllText(Path.Combine(_built, "GAME.iso"), "an image");

        _screen = AScreenOverAFolder.Of(_built);

        TheWork itsWork = work = _screen.Work;
        itsWork.PropertyChanged += (_, said) =>
        {
            if (said.PropertyName == nameof(TheWork.HowFar) && itsWork.IsWorking)
            {
                say?.Invoke(itsWork.Doing, itsWork.HowFar);
            }
        };

        return AStickOnTheScreen.Of(_screen, stick, images);
    }

    private static TheImagesInMemory ASet() => new()
    {
        ["1.iso"] = new() { ["Game\\one.bin"] = "the first half", ["menu\\menu.js"] = "the menu of disc 1" },
        ["2.iso"] = new() { ["Game\\two.bin"] = "the second half", ["menu\\menu.js"] = "the menu of disc 2" }
    };

    private sealed class TheImagesInMemory : Dictionary<string, Dictionary<string, string>>, IOpenImages
    {
        public int Opened { get; private set; }

        public int Shut { get; private set; }

        public Outcome<IOpenedImage> Open(string image)
        {
            if (!TryGetValue(image, out Dictionary<string, string>? held))
            {
                return Refusals.TheImageWouldNotOpen(image, "The system cannot find the file specified.");
            }

            Opened++;

            return new Outcome<IOpenedImage>.Ok(new One(this, held));
        }

        private sealed class One(TheImagesInMemory all, Dictionary<string, string> held) : IOpenedImage
        {
            public IReadOnlyList<FileOnADisc> Files { get; } = [.. held.Select(file => new FileOnADisc(file.Key, file.Value.Length))];

            public Stream Read(FileOnADisc file) => new MemoryStream(System.Text.Encoding.UTF8.GetBytes(held[file.RelativePath]));

            public void Dispose() => all.Shut++;
        }
    }

    private sealed class AStickInMemory : ISticks
    {
        private int _copied;

        public IReadOnlyList<Stick> In { get; init; } = [AStick()];

        public Dictionary<string, string> Held { get; } = [];

        public List<string> ReadBackFiles { get; } = [];

        public List<string> FoldersTakenAway { get; } = [];

        public Action<int> BeforeCopying { get; set; } = _ => { };

        public Action<string> BeforeReading { get; set; } = _ => { };

        public bool CannotBeTidied { get; init; }

        public bool PulledOut { get; set; }

        public IReadOnlyList<Stick> All() => In;

        // Its root is there as long as it is in, as Windows has it.
        public bool IsThere(string path) => path == "E:\\" ? !PulledOut :
            Held.Keys.Any(held => held == path || held.StartsWith(path + "\\", StringComparison.OrdinalIgnoreCase));

        public string Copy(Func<Stream> open, string onto, Action<long> read, CancellationToken ct)
        {
            using StreamReader reading = new(open());
            string from = reading.ReadToEnd();
            Assert.False(Held.ContainsKey(onto), "Written over: " + onto);

            // Half of it, and then whatever happens in the middle.
            Held[onto] = from[..(from.Length / 2)];
            BeforeCopying(++_copied);
            ct.ThrowIfCancellationRequested();
            Held[onto] = from;
            read(from.Length);

            return from;
        }

        public void Write(string path, string text) => Held.Add(path, text);

        public string ReadBack(string path, Action<long> read, CancellationToken ct)
        {
            BeforeReading(path);
            ct.ThrowIfCancellationRequested();
            ReadBackFiles.Add(path);
            read(Held[path].Length);

            return Held[path];
        }

        public void TakeAway(IReadOnlyList<string> files, IReadOnlyList<string> folders)
        {
            if (CannotBeTidied)
            {
                throw new IOException("The device is not ready.");
            }

            foreach (string file in files)
            {
                Held.Remove(file);
            }

            FoldersTakenAway.AddRange(folders);
        }
    }
}
