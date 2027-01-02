using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

using DiscWright.LinuxApp;
using DiscWright.Tests;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The small links, ticks and crosses of the main window, each pressed once in
/// the real window to see that it does what it is there for.
/// </summary>
/// <remarks>
/// <see cref="TheTwoWindowsAreTheSame"/> holds that each is there and is
/// joined to the same name as on Windows. A handler with that name that did
/// nothing would pass it.
/// </remarks>
public sealed class TheSmallThingsPressed : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-small").FullName;
    private readonly ADesktopThatAnswers _desktop = new();
    private readonly APretendMachine _machine = new();
    private readonly MakeADisc _screen;
    private readonly MainWindow _window;

    public TheSmallThingsPressed()
    {
        _machine.Drives.Add(APretendMachine.ADrive("/dev/sr0", blank: true, kind: 2));
        _machine.Drives.Add(APretendMachine.ADrive("/dev/sr1", blank: true, kind: 2));
        _screen = _machine.Screen();
        _window = TheWindow.Showing(_screen, _desktop);
    }

    public void Dispose()
    {
        _window.Close();
        Directory.Delete(_folder, recursive: true);
    }

    private string AFolder(string name, params string[] files)
    {
        string folder = Directory.CreateDirectory(Path.Combine(_folder, name)).FullName;

        foreach (string file in files)
        {
            File.WriteAllText(Path.Combine(folder, file), "MZ" + new string('x', 2000));
        }

        return folder;
    }

    private void Add(params string[] folders)
    {
        _desktop.WillPick = folders;
        _window.Press("AddAGame");
        _window.UpdateLayout();
    }

    private void AddTwo() => Add(AFolder("b", "setup_beta_1.0.exe"), AFolder("a", "setup_alpha_1.0.exe"));

    private void Pick(int game)
    {
        _window.GetVisualDescendants().OfType<TreeView>().Single().SelectedItem = _screen.WhatGoesOnIt[game];
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    private string[] Names => [.. _screen.Games.Select(each => each.Name)];

    private AThingOnTheDisc TheInstaller => _screen.WhatGoesOnIt[0].EveryRow().First(each => each.WhatItSays == "the installer");

    private int[] RowsUnderEach() => [.. _screen.WhatGoesOnIt.Select(each => each.EveryRow().Count())];

    private bool Seen(string id) => _window.Found<Control>(id).CanBeSeen();

    // ------------------------------------------------------ the crosses

    /// <summary>What has to happen for each amber line to be said.</summary>
    private void Until(string line)
    {
        switch (line)
        {
            case "WhatTheDownloadsSay":
                Add(AFolder("gap", "setup_gap_1.0.exe", "setup_gap_1.0-1.bin", "setup_gap_1.0-3.bin"));
                break;
            case "APatchWithNothingToPatch":
                Add(AFolder("a", "setup_alpha_1.0.exe"));
                Pick(0);
                _desktop.WillPick = [Path.Combine(AFolder("more", "a_dlc.exe"), "a_dlc.exe")];
                _window.Press("AttachAnAddOn");
                TheInstaller.IsOn = false;
                break;
            case "WhoWearsTheSameName":
                Add(AFolder("one", "setup_same_1.0.exe"), AFolder("two", "setup_same_1.0.exe"));
                break;
            case "WhyThatMatters":
                Add(AFolder("a", "setup_alpha_1.0.exe"));
                TheInstaller.IsOn = false;
                break;
            case "AboutTheDiscInTheDrive":
                Add(AFolder("a", "setup_alpha_1.0.exe"));
                _window.Found<ComboBox>("DiscSize").SelectedIndex = 3;
                break;
            case "WhatDidNotComeBack":
                AProjectWithoutItsManual();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(line), line, null);
        }

        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();
    }

    private void AProjectWithoutItsManual()
    {
        Add(AFolder("a", "setup_alpha_1.0.exe"));
        Pick(0);
        string manual = Path.Combine(AFolder("papers", "Manual.pdf"), "Manual.pdf");
        _desktop.WillPick = [manual];
        _window.Press("AddAManual");
        _screen.OutputFolder = _folder;
        _window.Press("SaveItForLater");
        _screen.StartAgain();
        File.Delete(manual);
        _desktop.WillPick = [Path.Combine(_folder, "discproject.json")];
        _window.Press("OpenADisc");
    }

    [AvaloniaTheory]
    [InlineData("WhatTheDownloadsSay")]
    [InlineData("APatchWithNothingToPatch")]
    [InlineData("WhoWearsTheSameName")]
    [InlineData("WhyThatMatters")]
    [InlineData("AboutTheDiscInTheDrive")]
    [InlineData("WhatDidNotComeBack")]
    public void The_cross_of_an_amber_line_hides_that_line_and_what_was_said_stays_true(string line)
    {
        Until(line);
        Assert.True(Seen(line), line);
        string said = _window.Found<TextBlock>(line).Text!;
        Assert.NotEmpty(said);

        _window.Press("PutAside" + line);
        _window.UpdateLayout();

        Assert.False(Seen(line), line);
        Assert.Equal(said, _window.Found<TextBlock>(line).Text);
    }

    [AvaloniaFact]
    public void What_did_not_come_back_is_left_off_for_good_with_one_press()
    {
        Until("WhatDidNotComeBack");

        _window.Press("LeaveTheRestOff");
        _window.UpdateLayout();

        Assert.False(Seen("WhatDidNotComeBack"));
        _window.Press("SaveItForLater");
        Assert.DoesNotContain("Manual.pdf", File.ReadAllText(Path.Combine(_folder, "discproject.json")), StringComparison.Ordinal);
    }

    // ------------------------------------------------------ the picked game

    [AvaloniaFact]
    public void An_add_on_is_attached_to_the_picked_game_and_to_no_other()
    {
        AddTwo();
        Pick(1);
        int[] before = RowsUnderEach();
        _desktop.WillPick = [Path.Combine(AFolder("more", "a_dlc.exe"), "a_dlc.exe")];

        _window.Press("AttachAnAddOn");

        Assert.Equal($"An add-on of {Names[1]}: a DLC, a patch, a mod", _desktop.AskedFor[^1].Title);
        Assert.Contains("*.exe", _desktop.AskedFor[^1].Kinds[0].Patterns);
        Assert.Equal(before[0], RowsUnderEach()[0]);
        Assert.True(RowsUnderEach()[1] > before[1]);
    }

    [AvaloniaFact]
    public void A_patch_of_files_goes_on_and_the_games_own_folder_is_refused_in_words()
    {
        string game = AFolder("files", "game.exe", "read.txt");
        Add(game);
        Pick(0);
        int rows = _screen.WhatGoesOnIt[0].EveryRow().Count();

        _desktop.WillPick = [game];
        _window.Press("AddAPatch");
        TheWindow.TheBoxOver<SayingSo>(_window).Close();
        Assert.Equal(rows, _screen.WhatGoesOnIt[0].EveryRow().Count());

        _desktop.WillPick = [AFolder("patch 1.1", "read.txt")];
        _window.Press("AddAPatch");
        Assert.Contains(_screen.WhatGoesOnIt[0].EveryRow(), each => each.Name == "patch 1.1");
    }

    [AvaloniaFact]
    public void A_manual_is_made_an_extra_and_a_manual_again_on_its_own_row()
    {
        Add(AFolder("a", "setup_alpha_1.0.exe"));
        Pick(0);
        _desktop.WillPick = [Path.Combine(AFolder("papers", "Manual.pdf"), "Manual.pdf")];
        _window.Press("AddAManual");

        foreach (string becomes in new[] { "an extra", "the manual" })
        {
            foreach (AThingOnTheDisc row in _screen.WhatGoesOnIt[0].EveryRow())
            {
                row.IsOpened = true;
            }

            Dispatcher.UIThread.RunJobs();
            _window.UpdateLayout();
            Button swap = _window.GetVisualDescendants().OfType<Button>()
                .Single(each => AutomationProperties.GetAutomationId(each) == "SwapWhatItIs" && each.CanBeSeen());
            swap.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(becomes, _screen.WhatGoesOnIt[0].EveryRow().Single(each => each.CanBeEither).WhatItSays);
        }
    }

    [AvaloniaFact]
    public void Versions_are_asked_about_from_the_link_and_left_as_they_are()
    {
        AddTwo();
        Pick(0);

        _window.Press("AskAboutVersions");
        TheWindow.TheBoxOver<OneButtonForSeveralWindow>(_window).Press("LeaveTheVersions");

        Assert.Empty(_window.OwnedWindows);
        Assert.All(_screen.Games, each => Assert.Null(each.Under));
    }

    // ------------------------------------------------------ the order

    [AvaloniaFact]
    public void The_arrows_move_the_picked_game_and_the_heading_sorts_by_name()
    {
        AddTwo();
        Pick(0);
        string first = Names[0], second = Names[1];

        _window.Press("MoveTheGameDown");
        Assert.Equal([second, first], Names);
        _window.Press("MoveTheGameUp");
        Assert.Equal([first, second], Names);

        // Moved by hand, so it asks before it sorts.
        // The press comes back only once that is answered.
        _window.Soon<WorthAsking>(box => box.Press("TheLikelyOne"));
        _window.Press("SortByTheNames");
        Assert.Equal(Names.Order(), Names);
    }

    // ------------------------------------------------------ the disc

    [AvaloniaFact]
    public void The_ticks_and_the_drive_of_the_right_side_reach_the_disc()
    {
        AddTwo();
        CheckBox cut = _window.Found<CheckBox>("CutFiles"), each = _window.Found<CheckBox>("ADiscForEachGame");
        Assert.True(each.CanBeSeen());

        cut.IsChecked = true;
        each.IsChecked = true;
        Assert.True(_screen.CutFiles);
        Assert.True(_screen.ADiscForEachGame);

        ComboBox drives = _window.Found<ComboBox>("WhichDrive");
        Assert.Equal(2, drives.ItemCount);
        drives.SelectedIndex = 1;
        Assert.Equal("/dev/sr1", _screen.InTheDrives.TheDrive?.Drive);
    }

    [AvaloniaFact]
    public void The_smallest_size_that_fits_says_why_it_is_that_one()
    {
        AddTwo();
        Assert.False(Seen("WhyThatSize"));

        _window.Found<CheckBox>("ChooseTheSizeForMe").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();

        Assert.True(Seen("WhyThatSize"));
        Assert.Equal(_screen.WhyThatSize, _window.Found<TextBlock>("WhyThatSize").Text);
    }
}
