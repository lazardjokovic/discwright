using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.LinuxApp;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The foot of the window, pressed: a disc built, built over, stopped and gone
/// wrong, discs erased and burned in a pretend drive, and the ways out.
/// </summary>
public sealed class TheFootOnLinux : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-foot").FullName;
    private readonly ADesktopThatAnswers _desktop = new();
    private readonly APretendMachine _machine = new();
    private MakeADisc _screen = null!;
    private MainWindow _window = null!;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private void Opened(bool withAGame = true)
    {
        _screen = _machine.Screen();
        _window = TheWindow.Showing(_screen, _desktop);

        if (withAGame)
        {
            AddAlpha();
        }
    }

    private void AddAlpha()
    {
        string game = Directory.CreateDirectory(Path.Combine(_folder, "Alpha")).FullName;
        File.WriteAllText(Path.Combine(game, "setup_alpha_1.0.exe"), "MZ" + new string('x', 5000));
        _desktop.WillPick = [game];
        _window.Press("AddAGame");
        _screen.OutputFolder = Path.Combine(_folder, "out");
    }

    private async Task Until(Func<bool> so, string what)
    {
        for (int tries = 0; tries < 1000; tries++)
        {
            Dispatcher.UIThread.RunJobs();

            if (so())
            {
                return;
            }

            await Task.Delay(10);
        }

        Assert.Fail($"Waited ten seconds for {what}. In front: {string.Join(", ", _window.OwnedWindows.Select(each => each.Title))}. "
            + $"Done: {string.Join(", ", _machine.Did)}. Said: {_screen.Work.Doing}");
    }

    private async Task<T> Box<T>()
        where T : Window
    {
        await Until(() => _window.OwnedWindows.OfType<T>().Any(), typeof(T).Name);

        return TheWindow.TheBoxOver<T>(_window);
    }

    private string Said(string id) => _window.Found<TextBlock>(id) is { } line && line.CanBeSeen() ? line.Text ?? string.Empty : string.Empty;

    // ------------------------------------------------------------ building

    [AvaloniaFact]
    public void With_nothing_on_the_list_nothing_can_be_made()
    {
        Opened(withAGame: false);

        Assert.False(_window.Found<Button>("MakeTheDisc").IsEffectivelyEnabled);
        Assert.False(_window.Found<Button>("BurnIt").IsEffectivelyEnabled);
        Assert.False(_window.Found<Button>("EraseADisc").IsEffectivelyEnabled);
        Assert.False(_window.Found<Button>("StopTheBuild").CanBeSeen());
        Assert.Equal(_screen.Plan.WhatItWillMake, Said("WhatItWillMake"));
    }

    [AvaloniaTheory]
    [InlineData("TheLikelyOne", true, true)]
    [InlineData("TheLikelyOne", false, true)]
    [InlineData("TheOtherWay", true, false)]
    public async Task A_disc_is_built_and_its_folder_opened_if_wanted(string answer, bool somethingOpens, bool opened)
    {
        Opened();
        _desktop.OpensThings = somethingOpens;
        _window.Press("MakeTheDisc");

        WorthAsking box = await Box<WorthAsking>();
        string made = Path.GetDirectoryName(Directory.GetFiles(_folder, "Start Here.hta", SearchOption.AllDirectories).Single())!;
        Assert.Equal("The disc is ready in:", box.Found<TextBlock>("Headline").Text);
        Assert.Contains(made, box.Found<TextBlock>("Because").Text);
        box.Press(answer);

        Assert.Equal(opened ? [made] : [], _desktop.Opened);

        if (opened && !somethingOpens)
        {
            Assert.Contains(made, (await Box<SayingSo>()).Because);
        }

        Assert.True(_window.Found<Button>("BurnIt").CanBeSeen());
    }

    [AvaloniaFact]
    public async Task Building_it_again_asks_before_the_first_one_goes()
    {
        Opened();
        _window.Press("MakeTheDisc");
        (await Box<WorthAsking>()).Press("TheOtherWay");

        _window.Press("MakeTheDisc");
        WorthAsking replacing = await Box<WorthAsking>();
        Assert.Equal(_screen.Building.WhatBuildingHereReplaces()!.Headline, replacing.Found<TextBlock>("Headline").Text);
        replacing.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Single(_machine.Did);
    }

    [AvaloniaFact]
    public async Task A_build_is_stopped_only_after_a_yes_and_says_what_became_of_it()
    {
        _machine.NeverFinishes = true;
        Opened();
        _window.Press("MakeTheDisc");
        await Until(() => _machine.Did.Count > 0, "the image to begin");

        Assert.True(_window.Found<ProgressBar>("HowFar").CanBeSeen());
        Assert.Equal(_screen.Work.Doing, Said("Doing"));
        Assert.False(_window.Found<Button>("MakeTheDisc").IsEffectivelyEnabled);
        Assert.False(_window.Found<Button>("AddAGame").IsEffectivelyEnabled);

        _window.Press("StopTheBuild");
        (await Box<WorthAsking>()).Close();
        Dispatcher.UIThread.RunJobs();
        Assert.True(_screen.Work.IsWorking);

        _window.Press("StopTheBuild");
        WorthAsking asked = await Box<WorthAsking>();
        string words = _screen.Building.WhatStoppingWouldLose()!.TheLikelyOne;
        asked.Press(asked.TheLikelyOne == words ? "TheLikelyOne" : "TheOtherWay");

        await Until(() => !_screen.Work.IsWorking, "the build to stop");
        Assert.NotEqual(string.Empty, Said("HowTheStopWent"));
        Assert.True(_window.Found<Button>("MakeTheDisc").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public async Task Without_the_program_that_makes_images_nothing_is_copied_and_it_says_how_to_get_it()
    {
        Opened();
        _window.TheFoot.WhyNoImageCouldBeMade = new XorrisoImageMaker(new Machine.WindowsFileSystem(), new NoProgramAtAll()).WhyNot;
        _window.Press("MakeTheDisc");

        SayingSo box = await Box<SayingSo>();
        Assert.Contains("xorriso", box.Headline + box.Because);
        Assert.Contains("sudo apt install xorriso", string.Join(' ', box.Each<TextBlock>().Select(each => each.Text)) + string.Join(' ', box.Each<SelectableTextBlock>().Select(each => each.Text)));
        box.Close();
        Assert.Empty(_machine.Did);
        Assert.False(Directory.Exists(_screen.OutputFolder));
    }

    private sealed class NoProgramAtAll : IRunPrograms
    {
        public bool Has(string program) => false;

        public Task<int> Run(string program, IReadOnlyList<string> arguments, Action<string> says, CancellationToken ct) => throw new NotSupportedException();
    }

    [AvaloniaFact]
    public async Task What_nobody_expected_is_a_sentence_and_the_window_goes_on()
    {
        _machine.Fails = new InvalidOperationException("planted");
        Opened();
        _window.Press("MakeTheDisc");

        SayingSo box = await Box<SayingSo>();
        Assert.Contains("planted", box.Headline + box.Because);
        box.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.True(_window.Found<Button>("MakeTheDisc").IsEffectivelyEnabled);
    }

    // ------------------------------------------------------------ the ways out

    [AvaloniaFact]
    public void The_worrys_way_out_puts_the_cursor_on_the_name_and_its_cross_hides_it_whole()
    {
        Opened();
        _screen.Label = "ИГРА";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(_screen.Worry!.Headline, Said("Worry"));

        _window.Press("TheWorrysWayOut");
        Assert.True(_window.Found<TextBox>("Label").IsFocused);
        Assert.Equal("ИГРА", _window.Found<TextBox>("Label").SelectedText);

        _window.Press("PutAsideWorry");
        Assert.False(_window.Found<Control>("TheWorry").CanBeSeen());
    }

    [AvaloniaFact]
    public void A_refusal_says_its_way_out_and_the_way_out_is_taken()
    {
        Opened();
        _screen.Label = " ";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(RemedyKind.FocusField, _screen.TheWayOut);
        Assert.Equal(_screen.WhyNot!.Headline, Said("WhyNot"));
        _window.Press("TheWayOut");
        Assert.True(_window.Found<TextBox>("Label").IsFocused);

        _screen.Label = "ALPHA";
        _screen.OutputFolder = string.Empty;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(RemedyKind.PickFolder, _screen.TheWayOut);
        _desktop.WillPick = [_folder];
        _window.Press("TheWayOut");
        Assert.Equal(_folder, _screen.OutputFolder);
        Assert.Equal(string.Empty, Said("WhyNot"));
    }

    // ------------------------------------------------------------ erasing and burning

    private const int CdRw = 3, DvdPlusR = 5;

    [AvaloniaFact]
    public async Task One_used_disc_is_erased_after_a_yes_which_is_not_the_likely_answer()
    {
        _machine.Drives.Add(APretendMachine.ADrive("/dev/sr0", blank: false, CdRw));
        Opened(withAGame: false);
        await Until(() => _window.Found<Button>("EraseADisc").IsEffectivelyEnabled, "the drive to be found");

        _window.Press("EraseADisc");
        (await Box<WorthAsking>()).Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(_machine.Did);

        _window.Press("EraseADisc");
        (await Box<WorthAsking>()).Press("TheOtherWay");
        await Until(() => _machine.Did.Count > 0, "the erase");
        Assert.Equal(["erased /dev/sr0"], _machine.Did);
    }

    [AvaloniaFact]
    public async Task With_two_drives_nothing_is_picked_for_anybody()
    {
        _machine.Drives.Add(APretendMachine.ADrive("/dev/sr0", blank: false, CdRw));
        _machine.Drives.Add(APretendMachine.ADrive("/dev/sr1", blank: false, CdRw));
        Opened(withAGame: false);
        await Until(() => _window.Found<Button>("EraseADisc").IsEffectivelyEnabled, "the drives to be found");

        _window.Press("EraseADisc");
        PickOne which = await Box<PickOne>();
        Assert.False(which.Found<Button>("TakeThatOne").IsEffectivelyEnabled);
        which.Found<ListBox>("Choices").SelectedIndex = 1;
        which.Press("TakeThatOne");

        await Until(() => _machine.Did.Count > 0, "the erase");
        Assert.Equal(["erased /dev/sr1"], _machine.Did);
    }

    [AvaloniaFact]
    public async Task What_was_built_is_burned_and_how_it_went_stays_under_the_buttons()
    {
        _machine.Drives.Add(APretendMachine.ADrive("/dev/sr0", blank: true, DvdPlusR));
        Opened();
        _window.Press("MakeTheDisc");
        (await Box<WorthAsking>()).Press("TheOtherWay");
        await Until(() => _window.Found<Button>("BurnIt").IsEffectivelyEnabled, "Burn to a disc");

        _machine.Fails = new InvalidOperationException("planted");
        _window.Press("BurnIt");
        Assert.Contains("planted", (await Box<SayingSo>()).Because);
        Assert.StartsWith("burned ", _machine.Did[^1], StringComparison.Ordinal);
    }

    // ------------------------------------------------------------ the stick

    private sealed class SticksToTry : ISticks, IOpenImages
    {
        public IReadOnlyList<Stick> All() => [new("/media/one", "ONE", "vfat", 1000, 900, 512), new("/media/two", "", "exfat", 1000, 900, 512)];

        public bool IsThere(string path) => false;

        /// <summary>Whether the image opens, and then copies until somebody stops it.</summary>
        public bool Copies { get; init; }

        public string Copy(Func<Stream> from, string onto, Action<long> read, CancellationToken ct)
        {
            ct.WaitHandle.WaitOne(TimeSpan.FromSeconds(30));
            throw new OperationCanceledException(ct);
        }

        public void Write(string path, string text) => throw new NotSupportedException();

        public string ReadBack(string path, Action<long> read, CancellationToken ct) => throw new NotSupportedException();

        public void TakeAway(IReadOnlyList<string> files, IReadOnlyList<string> folders)
        {
        }

        public Outcome<IOpenedImage> Open(string image) => Copies
            ? new Outcome<IOpenedImage>.Ok(new OneFile())
            : new Outcome<IOpenedImage>.No(new Refusal("It would not open", "planted"));

        private sealed class OneFile : IOpenedImage
        {
            public IReadOnlyList<FileOnADisc> Files { get; } = [new("autorun.inf", 10)];

            public Stream Read(FileOnADisc file) => new MemoryStream();

            public void Dispose()
            {
            }
        }
    }

    [AvaloniaFact]
    public async Task Closed_while_it_copies_it_asks_and_stops_the_copy_first()
    {
        // Joined before the window is on the screen, as the program does it.
        SticksToTry sticks = new() { Copies = true };
        _screen = _machine.Screen();
        _window = TheWindow.Showing(
            _screen, _desktop, before: window => JoinedForClosing(window, AStickOnTheScreen.Of(_screen, sticks, sticks)));
        AddAlpha();
        _window.Press("MakeTheDisc");
        (await Box<WorthAsking>()).Press("TheOtherWay");
        await Until(() => _window.Found<Button>("CopyToAStick").IsEffectivelyEnabled, "the stick's link");
        _window.Press("CopyToAStick");
        PickOne which = await Box<PickOne>();
        which.Found<ListBox>("Choices").SelectedIndex = 0;
        which.Press("TakeThatOne");
        await Until(() => _screen.Work.Doing.StartsWith("Copying file", StringComparison.Ordinal), "the copy");

        _window.Close();
        WorthAsking asked = await Box<WorthAsking>();
        Assert.Contains("Stop the copy", asked.Found<TextBlock>("Headline").Text, StringComparison.Ordinal);
        asked.Press("TheLikelyOne");
        Dispatcher.UIThread.RunJobs();
        Assert.True(_window.IsVisible);
        Assert.True(_screen.Work.IsWorking);

        _window.Close();
        (await Box<WorthAsking>()).Press("TheOtherWay");
        await Until(() => !_window.IsVisible, "the window to close");
        Assert.False(_screen.Work.IsWorking);
    }

    // ------------------------------------------------------------ closing during a run

    // As App.axaml.cs joins it.
    private void JoinedForClosing(MainWindow window, CopyingToAStick copying)
    {
        ClosingDuringARun runs = ClosingOnTheScreen.Of(_screen, copying);
        window.TheFoot.Stick = copying;
        window.TheFoot.Leaving = runs;
        BeforeItCloses.Watch(window, _screen, runs, () => { });
    }

    private void OpenedToBeClosed(bool withAGame)
    {
        SticksToTry sticks = new();
        Opened(withAGame);
        JoinedForClosing(_window, AStickOnTheScreen.Of(_screen, sticks, sticks));
    }

    private async Task<WorthAsking> Question(string headline)
    {
        WorthAsking? found = null;
        await Until(
            () => (found = _window.OwnedWindows.OfType<WorthAsking>().FirstOrDefault(each => each.Headline == headline)) is not null,
            headline);

        return found!;
    }

    [AvaloniaFact]
    public async Task Closed_during_a_build_it_asks_and_closes_once_the_build_is_stopped()
    {
        _machine.NeverFinishes = true;
        OpenedToBeClosed(withAGame: true);
        _window.Press("MakeTheDisc");
        await Until(() => _machine.Did.Count > 0, "the image to begin");

        // Closing the question stays, and so does its own first answer.
        _window.Close();
        WorthAsking asked = await Box<WorthAsking>();
        Assert.Equal("Stop and close", asked.TheOtherWay);

        // Closed again from the taskbar while it asks: one question is enough.
        _window.Close();
        Assert.Single(_window.OwnedWindows);
        asked.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((true, true), (_window.IsVisible, _screen.Work.IsWorking));

        // Left, it stops the build, and then asks about the disc nobody saved.
        _window.Close();
        (await Box<WorthAsking>()).Press("TheOtherWay");
        BeforeItCloses unsaved = await Box<BeforeItCloses>();
        Assert.False(_screen.Work.IsWorking);
        unsaved.Press("CloseWithoutSaving");
        await Until(() => !_window.IsVisible, "the window to close");
    }

    [AvaloniaFact]
    public async Task A_build_that_ends_behind_the_question_is_kept_and_the_window_just_closes()
    {
        TaskCompletionSource image = new();
        _machine.Takes = image.Task;
        OpenedToBeClosed(withAGame: true);
        _window.Press("MakeTheDisc");
        await Until(() => _screen.Building.BeforeLeavingIt() is not null, "the build");

        _window.Close();
        WorthAsking asked = await Box<WorthAsking>();
        image.SetResult();
        (await Question("The disc is ready in:")).Press("TheOtherWay");
        Assert.True(_window.IsVisible);

        asked.Press("TheOtherWay");
        await Until(() => !_window.IsVisible, "the window to close");
        Assert.Single(_machine.Did);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Closed_during_an_erase_it_waits_for_the_disc_and_stays_if_that_went_wrong(bool goesWrong)
    {
        TaskCompletionSource blank = new();
        _machine.Takes = blank.Task;
        _machine.Drives.Add(APretendMachine.ADrive("/dev/sr0", blank: false, CdRw));
        OpenedToBeClosed(withAGame: false);
        await Until(() => _window.Found<Button>("EraseADisc").IsEffectivelyEnabled, "the drive to be found");
        _window.Press("EraseADisc");
        (await Box<WorthAsking>()).Press("TheOtherWay");
        await Until(() => _machine.Did.Count > 0, "the erase");

        _window.Close();
        WorthAsking asked = await Box<WorthAsking>();
        Assert.Equal("Close when it is done", asked.TheOtherWay);
        asked.Press("TheOtherWay");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((true, true), (_window.IsVisible, _screen.Work.IsWorking));

        _machine.Fails = goesWrong ? new InvalidOperationException("planted") : null;
        blank.SetResult();

        if (goesWrong)
        {
            SayingSo why = await Box<SayingSo>();
            Assert.True(_window.IsVisible);
            why.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.True(_window.IsVisible);
        }
        else
        {
            await Until(() => !_window.IsVisible, "the window to close");
        }
    }

    [AvaloniaFact]
    public async Task Closed_while_a_disc_is_written_it_waits_and_stays_open_because_the_disc_could_not_be_read_back()
    {
        _machine.Drives.Add(APretendMachine.ADrive("/dev/sr0", blank: true, DvdPlusR));
        OpenedToBeClosed(withAGame: true);
        _window.Press("MakeTheDisc");
        (await Box<WorthAsking>()).Press("TheOtherWay");
        await Until(() => _window.Found<Button>("BurnIt").IsEffectivelyEnabled, "Burn to a disc");

        TaskCompletionSource written = new();
        _machine.Takes = written.Task;
        _window.Press("BurnIt");
        await Until(() => _machine.Did[^1].StartsWith("burned", StringComparison.Ordinal), "the write");

        _window.Close();
        (await Question("Close when the disc is done?")).Press("TheOtherWay");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((true, true), (_window.IsVisible, _screen.Work.IsWorking));

        written.SetResult();
        await Until(() => !_screen.Work.IsWorking, "the burn to end");
        Dispatcher.UIThread.RunJobs();
        Assert.True(_window.IsVisible);
    }

    [AvaloniaFact]
    public async Task The_stick_is_offered_once_there_is_something_to_copy_and_says_which()
    {
        Opened();
        Assert.Throws<InvalidOperationException>(() => _window.Press("CopyToAStick"));

        SticksToTry sticks = new();
        _window.TheFoot.Stick = AStickOnTheScreen.Of(_screen, sticks, sticks);
        Dispatcher.UIThread.RunJobs();
        Assert.False(_window.Found<Button>("CopyToAStick").IsEffectivelyEnabled);

        _window.Press("MakeTheDisc");
        (await Box<WorthAsking>()).Press("TheOtherWay");
        await Until(() => _window.Found<Button>("CopyToAStick").IsEffectivelyEnabled, "the stick's link");

        _window.Press("CopyToAStick");
        PickOne which = await Box<PickOne>();
        Assert.False(which.Found<Button>("TakeThatOne").IsEffectivelyEnabled);
        Assert.Equal(2, which.Found<ListBox>("Choices").ItemCount);
        which.Found<ListBox>("Choices").SelectedIndex = 0;
        which.Press("TakeThatOne");
        Assert.Contains("planted", (await Box<SayingSo>()).Because);
    }
}
