using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

using DiscWright.Core;
using DiscWright.LinuxApp;
using DiscWright.Machine;
using DiscWright.ViewModels;

namespace DiscWright.LinuxAppTests;

/// <summary>
/// The list of games with real folders on it: added, asked about, renamed,
/// moved with the keys and the mouse, sorted, taken off and taken back.
/// </summary>
public sealed class TheListOnLinux : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dw-list").FullName;
    private readonly ALogToRead _log = new();
    private readonly ADesktopThatAnswers _desktop = new();
    private readonly MakeADisc _screen = TheWindow.AScreen();
    private readonly MainWindow _window;

    public TheListOnLinux()
    {
        WorthAsking.Log = _log;
        _window = TheWindow.Showing(_screen, _desktop);
    }

    public void Dispose()
    {
        WorthAsking.Log = new NothingIsLogged();
        Directory.Delete(_folder, recursive: true);
    }

    private string AGame(string name, params string[] besides)
    {
        string folder = Directory.CreateDirectory(Path.Combine(_folder, name)).FullName;
        File.WriteAllText(Path.Combine(folder, $"setup_{name.ToLowerInvariant().Replace(' ', '_')}_1.0.exe"), "MZ" + new string('x', name.Length * 2000));
        besides.ToList().ForEach(each => File.WriteAllText(Path.Combine(folder, each), "x"));

        return folder;
    }

    private void Add(params string[] folders)
    {
        _desktop.WillPick = folders;
        _window.Press("AddAGame");
        _window.UpdateLayout();
    }

    private void AddThree() => Add(AGame("Alpha"), AGame("Beta Two"), AGame("Gamma The Third"));

    private string[] Names => [.. _screen.Games.Select(each => each.Name)];

    private AThingOnTheDisc[] Rows => [.. _screen.WhatGoesOnIt.Where(each => each.IsAWholeGame)];

    private TreeViewItem Row(string name)
    {
        _window.UpdateLayout();

        return _window.GetVisualDescendants().OfType<TreeViewItem>().Single(each => each.DataContext is AThingOnTheDisc row && row.Name == name);
    }

    private T In<T>(string name, string? id = null)
        where T : Control =>
        Row(name).GetVisualDescendants().OfType<T>().First(each =>
            each.FindAncestorOfType<TreeViewItem>() == Row(name)
            && (id is null || Avalonia.Automation.AutomationProperties.GetAutomationId(each) == id));

    private Point Middle(Visual of) => of.TranslatePoint(new Point(of.Bounds.Width / 2, of.Bounds.Height / 2), _window)!.Value;

    private TextBlock Written(string name) => In<TextBlock>(name);

    private void Click(Visual on, MouseButton with = MouseButton.Left)
    {
        _window.MouseDown(Middle(on), with);
        _window.MouseUp(Middle(on), with);
        Dispatcher.UIThread.RunJobs();
    }

    private void Key(PhysicalKey key, RawInputModifiers held = RawInputModifiers.None)
    {
        _window.KeyPressQwerty(key, held);
        _window.KeyReleaseQwerty(key, held);
        Dispatcher.UIThread.RunJobs();
    }

    // ------------------------------------------------------------- adding

    [AvaloniaFact]
    public void Nothing_is_on_it_then_three_games_are_and_one_Undo_takes_all_three_back()
    {
        Assert.True(_window.Found<TextBlock>("NothingYet").CanBeSeen());
        Assert.False(_window.Found<Button>("UndoOnTheList").IsEffectivelyEnabled);

        AddThree();

        Assert.Equal("Which folder is the game in?", _desktop.AskedFor[^1].Title);
        Assert.Equal(["Alpha", "Beta Two", "Gamma The Third"], Names);
        Assert.False(_window.Found<TextBlock>("NothingYet").CanBeSeen());
        Assert.Equal(_screen.WhatIsOnIt, _window.Found<TextBlock>("WhatIsOnIt").Text);

        _window.Press("UndoOnTheList");
        Assert.Empty(Names);

        _window.Press("RedoOnTheList");
        Assert.Equal(3, Names.Length);
    }

    [AvaloniaFact]
    public void Picking_no_folder_changes_nothing()
    {
        Add();

        Assert.Empty(Names);
        Assert.False(_screen.Undo.CanUndo);
    }

    [AvaloniaFact]
    public void What_was_beside_a_game_is_asked_about_in_the_middle_of_adding_and_goes_on_with_it()
    {
        _window.Soon<WhatElseIsInThere>(box =>
        {
            // The game behind the question is not on the list yet.
            Assert.Empty(Names);
            box.Press("TakeThem");
        });

        Add(AGame("Alpha", "manual.pdf"), AGame("Beta"));

        Assert.Equal(["Alpha", "Beta"], Names);
        Assert.Contains(Rows[0].EveryRow(), each => each.Name.Contains("manual", StringComparison.Ordinal));
    }

    [AvaloniaFact]
    public void The_same_folder_again_is_said_and_not_added_twice()
    {
        string alpha = AGame("Alpha");
        Add(alpha);

        _window.Soon<SayingSo>(box => box.Close());
        Add(alpha);

        Assert.Equal(["Alpha"], Names);
    }

    [AvaloniaFact]
    public void Folders_named_as_it_opens_go_on_and_what_is_not_there_is_passed_over()
    {
        _window.TheListOfGames.AddWhatWeWereOpenedWith([AGame("Alpha"), "--nonsense", Path.Combine(_folder, "gone")]);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["Alpha"], Names);
    }

    // ----------------------------------------------------------- renaming

    [AvaloniaTheory]
    [InlineData("F2", PhysicalKey.Enter, "Another name")]
    [InlineData("F2", PhysicalKey.Escape, "Alpha")]
    [InlineData("double click", PhysicalKey.Enter, "Another name")]
    [InlineData("right click", PhysicalKey.Enter, "Another name")]
    [InlineData("F2", null, "Another name")]
    public void A_game_is_renamed_in_place(string how, PhysicalKey? ends, string comesTo)
    {
        AddThree();
        Click(Written("Alpha"));

        switch (how)
        {
            case "F2":
                Key(PhysicalKey.F2);
                break;
            case "double click":
                Click(Written("Alpha"));
                break;
            default:
                Offered("Alpha").Items.OfType<MenuItem>().First().RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                break;
        }

        TextBox box = In<TextBox>("Alpha", "RenameBox");
        Assert.True(box.CanBeSeen());
        Assert.True(box.IsFocused);
        Assert.Equal("Alpha", box.SelectedText);

        _window.KeyTextInput("Another name");

        if (ends is { } key)
        {
            Key(key);
        }
        else
        {
            Click(Written("Beta Two"));
        }

        Assert.Equal(comesTo, Names[0]);

        // The keys go on working from where they were. A double click has shut
        // the row as well, as it does on Windows.
        Key(PhysicalKey.ArrowDown);
        Assert.Equal(ends is null ? "setup_beta_two_1.0.exe" : how == "double click" ? "Beta Two" : "setup_alpha_1.0.exe", _screen.WhatIsSelected?.Name);
        Assert.False(Rows[0].IsBeingRenamed);
    }

    private ContextMenu Offered(string name)
    {
        Click(Written(name), MouseButton.Right);
        ContextMenu menu = Row(name).GetVisualDescendants().OfType<StackPanel>().First(each => each.ContextMenu is not null).ContextMenu!;
        Assert.True(menu.IsOpen);

        return menu;
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.ContextMenu, RawInputModifiers.None)]
    [InlineData(PhysicalKey.F10, RawInputModifiers.Shift)]
    public void The_keys_open_what_a_right_click_does(PhysicalKey key, RawInputModifiers held)
    {
        AddThree();
        Click(Written("Beta Two"));
        Key(key, held);

        ContextMenu menu = Row("Beta Two").GetVisualDescendants().OfType<StackPanel>().First(each => each.ContextMenu is not null).ContextMenu!;
        Assert.True(menu.IsOpen);
        Assert.Equal(["_Rename", "Several _versions, one button..."], menu.Items.OfType<MenuItem>().Select(each => each.Header));
    }

    [AvaloniaFact]
    public void A_manual_is_given_to_another_game_from_its_right_click()
    {
        _window.Soon<WhatElseIsInThere>(box => box.Press("TakeThem"));
        Add(AGame("Alpha", "manual.pdf"), AGame("Under_score"));
        AThingOnTheDisc manual = Rows[0].EveryRow().Single(each => each.CanBeEither);
        Rows[0].EveryRow().ToList().ForEach(each => each.IsOpened = true);

        MenuItem[] lines = [.. Offered(manual.Name).Items.OfType<MenuItem>().Where(each => each.IsVisible)];
        Assert.Equal(["Move to Under Score"], lines.Select(each => ((TextBlock)each.Header!).Text));

        lines[0].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.DoesNotContain(Rows[0].EveryRow(), each => each.CanBeEither);
        Assert.Contains(Rows[1].EveryRow(), each => each.CanBeEither);
        Assert.Equal(manual.Name, _screen.WhatIsSelected?.Name);
    }

    // ------------------------------------------------- picked, moved, sorted

    [AvaloniaFact]
    public void Alt_and_an_arrow_moves_the_picked_game_and_it_stays_picked()
    {
        AddThree();
        Click(Written("Alpha"));

        Key(PhysicalKey.ArrowDown, RawInputModifiers.Alt);
        Key(PhysicalKey.ArrowDown, RawInputModifiers.Alt);
        Assert.Equal(["Beta Two", "Gamma The Third", "Alpha"], Names);
        Assert.Equal("Alpha", _screen.WhatIsSelected?.Name);

        _window.Press("MoveTheGameUp");
        Assert.Equal(["Beta Two", "Alpha", "Gamma The Third"], Names);

        Key(PhysicalKey.Z, RawInputModifiers.Control);
        Assert.Equal(["Beta Two", "Gamma The Third", "Alpha"], Names);
        Key(PhysicalKey.Y, RawInputModifiers.Control);
        Assert.Equal(["Beta Two", "Alpha", "Gamma The Third"], Names);
    }

    [AvaloniaFact]
    public void An_arrow_alone_only_picks_the_next_one()
    {
        AddThree();
        Click(Written("Alpha"));
        Key(PhysicalKey.ArrowDown);

        // Its installer, the next line there is.
        Assert.Equal("setup_alpha_1.0.exe", _screen.WhatIsSelected?.Name);
        Assert.Equal(["Alpha", "Beta Two", "Gamma The Third"], Names);
    }

    [AvaloniaFact]
    public void A_game_dragged_with_the_mouse_lands_where_it_is_let_go_and_a_wobble_is_a_click()
    {
        AddThree();
        Point from = Middle(Written("Alpha")), to = Middle(Written("Gamma The Third"));

        Rows[0].IsOpened = false;

        // At the very top of a game's line, so that a wobble of three ends on
        // the game above, where a drag would have moved it.
        Point top = Row("Beta Two").TranslatePoint(new Point(60, 1), _window)!.Value;
        _window.MouseDown(top, MouseButton.Left);
        _window.MouseMove(top - new Point(0, 3), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        _window.MouseMove(top - new Point(1, 3), RawInputModifiers.LeftMouseButton);
        _window.MouseUp(top - new Point(1, 3), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["Alpha", "Beta Two", "Gamma The Third"], Names);

        _window.MouseDown(from, MouseButton.Left);
        _window.MouseMove(from + new Point(0, 12), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        _window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        _window.MouseUp(to, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["Beta Two", "Gamma The Third", "Alpha"], Names);
    }

    [AvaloniaFact]
    public void The_list_sorts_asks_before_it_loses_an_order_and_the_same_way_can_be_chosen_twice()
    {
        AddThree();
        ComboBox ways = _window.Found<ComboBox>("SortTheGames");

        _window.Press("SortByTheSizes");
        Assert.Equal(["Gamma The Third", "Beta Two", "Alpha"], Names);

        Click(Written("Alpha"));
        _window.Press("MoveTheGameUp");
        string[] arranged = Names;

        // No, and nothing happened. Yes, and it is sorted.
        _window.Soon<WorthAsking>(box => box.Press("TheOtherWay"));
        ways.SelectedIndex = 0;
        Assert.Equal(arranged, Names);
        Assert.Null(ways.SelectedItem);

        _window.Soon<WorthAsking>(box => box.Press("TheLikelyOne"));
        ways.SelectedIndex = 0;
        Assert.NotEqual(arranged, Names);
        Assert.Null(ways.SelectedItem);
    }

    // ------------------------------------------------- ticked and taken off

    [AvaloniaFact]
    public void A_row_goes_by_its_cross_which_is_only_there_under_the_pointer_and_by_Delete()
    {
        AddThree();
        Button cross = In<Button>("Beta Two", "TakeOffThisRow");
        Assert.Equal(0, cross.Opacity);
        Assert.False(cross.IsHitTestVisible);

        _window.MouseMove(Middle(Written("Beta Two")));
        Assert.Equal(1, cross.Opacity);
        Assert.Equal(0, In<Button>("Alpha", "TakeOffThisRow").Opacity);
        Click(cross);
        Assert.Equal(["Alpha", "Gamma The Third"], Names);

        Click(Written("Alpha"));
        Key(PhysicalKey.Delete);
        Assert.Equal(["Gamma The Third"], Names);
    }

    [AvaloniaFact]
    public void A_tick_is_on_or_off_and_what_is_left_off_is_cleared_with_one_press()
    {
        _window.Soon<WhatElseIsInThere>(box => box.Press("TakeThem"));
        Add(AGame("Alpha", "manual.pdf"), AGame("Beta"));
        CheckBox tick = In<CheckBox>("Alpha");

        // Half of it off: the box is mixed, and a click makes it on or off, never mixed.
        Rows[0].EveryRow().Single(each => each.CanBeEither).IsOn = false;
        Assert.Null(tick.IsChecked);
        Click(tick);
        Assert.NotNull(tick.IsChecked);

        Click(In<CheckBox>("Beta"));
        Assert.False(Rows[1].IsOn);
        _window.Press("TakeOffWhatIsLeftOff");
        Assert.DoesNotContain("Beta", Names);
    }

    [AvaloniaFact]
    public void The_names_take_the_room_there_is_and_the_sizes_stand_in_one_column()
    {
        AddThree();
        double before = Written("Alpha").Width;
        double[] Ends() => [.. Rows.Select(each => Row(each.Name).GetVisualDescendants().OfType<TextBlock>()
            .First(text => text.Text == each.HowBig)).Select(text => text.TranslatePoint(new Point(text.Bounds.Width, 0), _window)!.Value.X)];
        Assert.Single(Ends().Distinct());

        _window.Width += 200;
        _window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        _window.UpdateLayout();

        Assert.Equal(before + 200, Written("Alpha").Width, 1.0);
        Assert.Single(Ends().Distinct());
        Assert.Equal(TextTrimming.CharacterEllipsis, Written("Alpha").TextTrimming);
    }

    // ------------------------------------------------------- dropped from outside

    private void Drop(params string[] what)
    {
        DataTransfer carried = new();
        what.ToList().ForEach(each => carried.Add(DataTransferItem.CreateFile(
            Directory.Exists(each)
                ? _window.StorageProvider.TryGetFolderFromPathAsync(new Uri(each)).ComesTo()!
                : _window.StorageProvider.TryGetFileFromPathAsync(new Uri(each)).ComesTo()!)));
        Point over = Middle(_window.Found<TreeView>("Games"));

        foreach (RawDragEventType each in (RawDragEventType[])[RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop])
        {
            _window.DragDrop(over, each, carried, DragDropEffects.Copy | DragDropEffects.Move, RawInputModifiers.None);
        }

        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Folders_dropped_on_it_go_on_once_and_their_questions_are_asked_after_the_drop()
    {
        int asked = 0;
        _window.Soon<WhatElseIsInThere>(box =>
        {
            asked++;
            box.Press("TakeThem");
        });

        Drop(AGame("Alpha", "manual.pdf"), AGame("Beta"));

        Assert.Equal(1, asked);
        Assert.Equal(["Alpha", "Beta"], Names);
    }

    [AvaloniaFact]
    public void An_installer_dropped_by_itself_brings_its_folder()
    {
        Drop(Directory.GetFiles(AGame("Alpha"))[0]);

        Assert.Equal(["Alpha"], Names);
    }

    [AvaloniaFact]
    public void What_is_dropped_while_a_question_is_open_does_not_start_a_second_round()
    {
        string late = AGame("Late");
        _window.Soon<WhatElseIsInThere>(box =>
        {
            Drop(late);
            box.Press("NoneOfThem");
        });

        Add(AGame("Alpha", "manual.pdf"), AGame("Beta"));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["Alpha", "Beta"], Names);
    }

    // ------------------------------------------------------------ what moved

    private void OpenedAfterMoving(params string[] names)
    {
        string[] folders = [.. names.Select(each => AGame(each))];
        Add(folders);
        _screen.Label = "MOVED";
        _screen.OutputFolder = _folder;
        _window.Press("SaveItForLater");
        _screen.StartAgain();
        Dispatcher.UIThread.RunJobs();

        string now = Directory.CreateDirectory(Path.Combine(_folder, "now")).FullName;
        folders.ToList().ForEach(each => Directory.Move(each, Path.Combine(now, Path.GetFileName(each))));

        _desktop.WillPick = [Path.Combine(_folder, "discproject.json")];
        _window.Press("OpenADisc");
        _window.UpdateLayout();
    }

    private Button[] EachOfThem(string id) => [.. _window.Found<Control>("GamesNotFound").GetVisualDescendants().OfType<Button>()
        .Where(each => Avalonia.Automation.AutomationProperties.GetAutomationId(each) == id)];

    [AvaloniaFact]
    public void Games_that_moved_are_red_rows_and_are_found_all_at_once()
    {
        OpenedAfterMoving("Alpha", "Beta");
        Assert.True(_window.Found<Control>("GamesNotFound").CanBeSeen());
        Assert.Equal(2, EachOfThem("FindIt").Length);

        _desktop.WillPick = [Path.Combine(_folder, "now")];
        _window.Press("FindThemAll");

        Assert.Equal("Which folder are your games in now?", _desktop.AskedFor[^1].Title);
        Assert.Equal(_folder, _desktop.Near);
        Assert.Equal(["Alpha", "Beta"], Names);
        Assert.False(_window.Found<Control>("GamesNotFound").CanBeSeen());
    }

    [AvaloniaFact]
    public void One_that_moved_is_found_by_itself_or_left_off_and_the_wrong_folder_is_said()
    {
        OpenedAfterMoving("Alpha", "Beta");

        string empty = Directory.CreateDirectory(Path.Combine(_folder, "empty")).FullName;
        _desktop.WillPick = [empty];
        EachOfThem("FindIt")[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        TheWindow.TheBoxOver<SayingSo>(_window).Close();
        Assert.Empty(Names);

        EachOfThem("LeaveItOff")[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        _desktop.WillPick = [Path.Combine(_folder, "now", "Alpha")];
        EachOfThem("FindIt").Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["Alpha"], Names);
        Assert.False(_window.Found<Control>("GamesNotFound").CanBeSeen());
    }

    // ------------------------------------------------------- the small panels

    [AvaloniaFact]
    public void The_picked_games_own_links_add_to_it_and_say_why_not()
    {
        AddThree();
        Click(Written("Beta Two"));
        Assert.Equal("Beta Two:", _window.Found<TextBlock>("ThePickedGame").Text);

        string manual = Path.Combine(_folder, "THE MANUAL.PDF");
        File.WriteAllText(manual, "x");
        _desktop.WillPick = [manual];
        _window.Press("AddAManual");

        (string title, IReadOnlyList<AKindOfFile> kinds) = _desktop.AskedFor[^1];
        Assert.Equal("The manual of Beta Two", title);
        Assert.Contains("*.PDF", kinds[0].Patterns);
        Assert.Equal(["*"], kinds[^1].Patterns);
        Assert.Contains(Rows[1].EveryRow(), each => each.CanBeEither);

        _desktop.WillPick = [Directory.CreateDirectory(Path.Combine(_folder, "art")).FullName];
        _window.Press("AddExtras");
        Assert.Equal("An extra of Beta Two, one folder at a time", _desktop.AskedFor[^1].Title);
    }

    [AvaloniaTheory]
    [InlineData("It")]
    [InlineData("A Folder Game")]
    [InlineData("A Folder Game With A Name That Goes On And On And On")]
    public void At_the_smallest_width_every_link_is_inside_the_list_whatever_the_name(string name)
    {
        string folder = Directory.CreateDirectory(Path.Combine(_folder, name)).FullName;
        File.WriteAllText(Path.Combine(folder, "game.exe"), "MZ");
        File.WriteAllText(Path.Combine(folder, "data.pak"), "x");
        Add(AGame("Alpha"), folder);
        _window.Width = _window.MinWidth;
        Click(Written(name));
        _window.UpdateLayout();

        ThePickedGamesOwn line = _window.GetVisualDescendants().OfType<ThePickedGamesOwn>().Single();
        double Right(Visual of) => of.TranslatePoint(new Point(of.Bounds.Width, 0), _window)!.Value.X;
        Button last = _window.Found<Button>("AddAPatch");

        Assert.True(last.CanBeSeen() && _window.Found<Button>("AskAboutVersions").CanBeSeen());
        Assert.True(Right(last) <= Right(line), $"{Right(last)} is past {Right(line)}");
        Assert.True(_window.Found<TextBlock>("ThePickedGame").Bounds.Width > 10);
    }

    [AvaloniaFact]
    public async Task The_files_are_checked_and_one_that_has_gone_is_said()
    {
        _window.TheListOfGames.Offer(AFileCheckOnTheScreen.Of(_screen, File.Exists, Directory.Exists, path => new FileInfo(path).Length, _log.Write));
        AddThree();
        Directory.Delete(Path.Combine(_folder, "Alpha"), recursive: true);

        _window.Press("CheckTheFiles");
        for (int tries = 0; tries < 500 && _window.Found<TextBlock>("WhatTheCheckFound").Text is null or "" or "Looking..."; tries++)
        {
            await Task.Delay(10);
        }

        TextBlock said = _window.Found<TextBlock>("WhatTheCheckFound");
        Assert.Contains("Alpha", said.Text);
        Assert.Contains("AWorry", said.Classes);
    }
}
