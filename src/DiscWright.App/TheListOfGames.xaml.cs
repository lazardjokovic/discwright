using System.IO;
using System.Windows;
using System.Windows.Controls;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Platform;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

using Microsoft.Win32;

namespace DiscWright.App;

/// <summary>
/// The left side of the window: the games and what else goes on the disc,
/// added, renamed, moved about and taken off again.
/// </summary>
/// <remarks>
/// <para>
/// Its own file so that MainWindow gets smaller, the third panel of the split
/// agreed on 17 December 2026. What it shows and what may be done is the
/// screen's, and the areas' through it.
/// </para>
/// <para>
/// Every method here is what it is in the window: only the gestures. Seeing
/// the menu and arranging it follow a page after it has opened, so those two
/// buttons are handed to the window.
/// </para>
/// </remarks>
public partial class TheListOfGames : UserControl
{
    public TheListOfGames() => InitializeComponent();

    /// <summary>
    /// The check of the files, its link on the line that adds the list up and
    /// what it found under that. Handed over as the program starts.
    /// </summary>
    internal void Offer(DiscWright.ViewModels.Areas.CheckingTheFiles checking)
    {
        TheFilesChecked.Offer(checking);
        WhatTheCheckSays.DataContext = checking;
    }

    /// <summary>What reads a folder as a game. The window's, handed over as it opens.</summary>
    internal GameFolderReader Reader { get; set; } = null!;

    /// <summary>The disk the folders are on. The window's, handed over as it opens.</summary>
    internal IFileSystem Disk { get; set; } = null!;

    /// <summary>Raised when somebody asks to see the menu.</summary>
    internal event RoutedEventHandler? WantsToSeeTheMenu;

    /// <summary>Raised when somebody asks to arrange the menu.</summary>
    internal event RoutedEventHandler? WantsToArrangeTheMenu;

    private MakeADisc Screen => (MakeADisc)DataContext;

    private Window TheWindow => Window.GetWindow(this)!;

    private void PreviewTheMenu(object sender, RoutedEventArgs e) => WantsToSeeTheMenu?.Invoke(this, e);

    private void ArrangeTheMenu(object sender, RoutedEventArgs e) => WantsToArrangeTheMenu?.Invoke(this, e);

    // --------------------------------------------- renaming a game in place
    //
    // The window's share is only the gestures: a double click, F2 or Rename
    // on a game's right click opens the row the screen allows, Enter and
    // Escape close it, and wandering off commits like Enter does. Who may
    // rename and what a name is are the screen's decisions.
    //
    // F2 and the right click since 9 December 2026, when the owner asked for
    // a way to rename a game on the menu: the double click had done it all
    // along, and nothing on the window said so.

    private void RenameWhatIsPicked(object sender, System.Windows.Input.MouseButtonEventArgs e) =>
        Screen.Renaming.BeginRenaming(Screen.WhatIsSelected);

    /// <summary>The versions of a game, on its right click.</summary>
    private void AskAboutItsVersions(object sender, RoutedEventArgs e) =>
        OneButtonForSeveralWindow.Ask(TheWindow, Screen, (sender as FrameworkElement)?.DataContext as AThingOnTheDisc);

    /// <summary>
    /// Whether what is carried would go somewhere, let go over a row: a game
    /// or an add-on into another place, a manual or an extra to another game.
    /// </summary>
    private bool MayLandOn(AThingOnTheDisc carried, AThingOnTheDisc? over) =>
        Screen.Order.MayBeLetGoOver(carried, over) || Screen.Attaching.MayBeGivenTo(carried, over);

    /// <summary>A manual or an extra goes to another game, as one step to undo, and stays picked there.</summary>
    private void GiveItTo(AThingOnTheDisc carried, AThingOnTheDisc? over)
    {
        AThingOnTheDisc? there;

        using (Screen.Undo.OneStep())
        {
            there = Screen.Attaching.GiveTo(carried, over);
        }

        KeepPicked(there);
    }

    /// <summary>
    /// The games a manual or an extra could go to, a line for each on its
    /// right click. The line from the markup says so when there is none,
    /// which on a disc of one game is always.
    /// </summary>
    private void ListTheGamesItCouldGoTo(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.ContextMenu { DataContext: AThingOnTheDisc row } menu)
        {
            return;
        }

        while (menu.Items.Count > 1)
        {
            menu.Items.RemoveAt(1);
        }

        foreach (AThingOnTheDisc game in Screen.Attaching.TheGamesItCouldGoTo(row))
        {
            // As text of its own, so that an underscore in a name is not
            // taken for the letter to press.
            string says = "Move to " + game.Name;
            System.Windows.Controls.MenuItem one = new() { Header = new System.Windows.Controls.TextBlock { Text = says } };
            System.Windows.Automation.AutomationProperties.SetName(one, says);
            one.Click += (_, _) => GiveItTo(row, game);
            menu.Items.Add(one);
        }

        ((UIElement)menu.Items[0]).Visibility = menu.Items.Count > 1 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Rename, on a game's right click.</summary>
    private void RenameThisGame(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not AThingOnTheDisc row)
        {
            return;
        }

        // After the menu has gone. Closing, it hands the focus back to where
        // it was, and a rename box that had already taken it would lose it at
        // once and shut as if Enter had been pressed.
        _ = Dispatcher.InvokeAsync(
            () =>
            {
                KeepPicked(row);
                Screen.Renaming.BeginRenaming(row);
            },
            System.Windows.Threading.DispatcherPriority.Background);
    }

    /// <summary>
    /// The menu key, on its way up. Opened on its way down, the menu was
    /// gone again by the time anybody looked, on the test machine, and the
    /// key coming up is when Windows opens a menu for it.
    /// </summary>
    private void TheListKeysLetGo(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Apps && OpenWhatThePickedGameOffers(e))
        {
            e.Handled = true;
        }
    }

    /// <summary>The keyboard's other way of asking for a right click.</summary>
    private static bool IsShiftAndF10(System.Windows.Input.KeyEventArgs e) =>
        e.Key == System.Windows.Input.Key.System
        && e.SystemKey == System.Windows.Input.Key.F10
        && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Shift;

    /// <summary>
    /// What a right click on the picked game opens, opened from the keys,
    /// under the game's line. WPF looks for a menu on the row that has the
    /// focus and on what holds it, and a game's menu is on its own line
    /// inside the row, where a file's right click cannot reach it, so on
    /// the test machine the keys opened nothing at all. A file has no menu,
    /// and nothing opens for it.
    /// </summary>
    private bool OpenWhatThePickedGameOffers(System.Windows.Input.KeyEventArgs e)
    {
        if (e.OriginalSource is not System.Windows.Controls.TreeViewItem picked
            || TheLineWithAMenu(picked) is not { ContextMenu: { } menu } line)
        {
            return false;
        }

        menu.PlacementTarget = line;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.Closed += PutBackWhereAMenuOpens;
        menu.IsOpen = true;
        return true;
    }

    /// <summary>
    /// The line of a row that carries a menu: a game's own, and never one of
    /// the rows under it, which are not walked into.
    /// </summary>
    private static FrameworkElement? TheLineWithAMenu(DependencyObject row)
    {
        for (int at = 0; at < System.Windows.Media.VisualTreeHelper.GetChildrenCount(row); at++)
        {
            DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(row, at);

            if (child is System.Windows.Controls.TreeViewItem)
            {
                continue;
            }

            if (child is FrameworkElement { ContextMenu: not null } line)
            {
                return line;
            }

            if (TheLineWithAMenu(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>
    /// A menu the keys opened, put back to open where the pointer is, so the
    /// next right click on the row does not open it under the row instead.
    /// </summary>
    private void PutBackWhereAMenuOpens(object? sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.ContextMenu menu)
        {
            menu.Closed -= PutBackWhereAMenuOpens;
            menu.ClearValue(System.Windows.Controls.ContextMenu.PlacementProperty);
            menu.ClearValue(System.Windows.Controls.ContextMenu.PlacementTargetProperty);
        }
    }

    /// <summary>
    /// The box waking up: it takes the name as it stands, so a rename
    /// abandoned last time leaves nothing stale, and the whole name is
    /// selected because the commonest rename replaces all of it.
    /// </summary>
    private void AwakenTheRenameBox(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is System.Windows.Controls.TextBox box
            && box.IsVisible
            && box.DataContext is AThingOnTheDisc row)
        {
            // The width the name it stands in for would have had. Declared
            // in the markup it would be summed by the row width guard beside
            // a column that is never shown at the same time.
            box.Width = row.HowWideTheNameIsIn(Games.ActualWidth);
            box.Text = row.Name;
            box.Focus();
            box.SelectAll();
        }
    }

    private void TheRenameKeys(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (sender is not System.Windows.Controls.TextBox box || box.DataContext is not AThingOnTheDisc row)
        {
            return;
        }

        if (e.Key == System.Windows.Input.Key.Enter)
        {
            Screen.Renaming.FinishRenaming(row, box.Text);
            e.Handled = true;
        }
        else if (e.Key == System.Windows.Input.Key.Escape)
        {
            Screen.Renaming.CancelRenaming(row);
            e.Handled = true;
        }
    }

    private void TheRenameBoxLostItsFocus(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.TextBox box
            && box.DataContext is AThingOnTheDisc row
            && row.IsBeingRenamed)
        {
            Screen.Renaming.FinishRenaming(row, box.Text);
        }
    }

    private void AddAGame(object sender, RoutedEventArgs e)
    {
        OpenFolderDialog asking = new()
        {
            Title = "Which folder is the game in?",
            Multiselect = true
        };

        if (asking.ShowDialog(TheWindow) != true)
        {
            return;
        }

        Add(asking.FolderNames);
    }

    /// <summary>
    /// Whether a drop would land, said while the drag is still in the air.
    /// </summary>
    /// <remarks>
    /// The pointer wears no-entry over the list during a run, for the same
    /// reason every box is held then: a list that cannot be changed must not
    /// look like it can.
    /// </remarks>
    private void SayWhetherADropWouldLand(object sender, DragEventArgs e)
    {
        // A row of this list being carried lands only where it would move:
        // no-entry everywhere else, so a game alone in the list, or an
        // add-on held over another game, says so before it is let go.
        e.Effects = !Screen.NothingIsRunning ? DragDropEffects.None
            : e.Data.GetData(AGameBeingMoved) is AThingOnTheDisc carried
                ? (MayLandOn(carried, e.OriginalSource is DependencyObject over ? TheRowAt(over) : null)
                    ? DragDropEffects.Move
                    : DragDropEffects.None)
            : e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>
    /// Folders dropped onto the list, discwright#98. What a drop means is
    /// WhatWasDropped's judgement; everything after that is the same road
    /// Add a game takes, questions and all.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>Handled the moment it arrives, whatever becomes of it.</strong>
    /// The list sits inside the panel and both take drops with this same
    /// handler, and Drop bubbles: left unhandled, a drop over the list ran
    /// here twice, once for the list and again for the panel. xniwo found it
    /// on 2.0.1, discwright#98: every folder dragged in was added twice, ten
    /// games meant ten "already on the disc" boxes, and "Add all separately"
    /// seemed to come back, because the second run asked its own question.
    /// A drop on the panel below the rows ran once, which is why it was not
    /// every time.
    /// </para>
    /// </remarks>
    private void SomethingWasDropped(object sender, DragEventArgs e)
    {
        e.Handled = true;

        // A game of this list, let go over another: it goes before that
        // one when let go over its upper half, and after it over its lower.
        if (Screen.NothingIsRunning && e.Data.GetData(AGameBeingMoved) is AThingOnTheDisc carried)
        {
            // It takes the place of whatever it was let go over, which is
            // the screen's to work out: the window only says which row.
            if (e.OriginalSource is DependencyObject over)
            {
                if (AttachingToAGame.WhatADragCarries(carried) is not null)
                {
                    GiveItTo(carried, TheRowAt(over));
                }
                else
                {
                    KeepPicked(Screen.Order.LetGoOver(carried, TheRowAt(over)));
                }
            }

            return;
        }

        if (!Screen.NothingIsRunning || e.Data.GetData(DataFormats.FileDrop) is not string[] dropped)
        {
            return;
        }

        ALookHandedOver.TakeApart(TheWindow, Screen, dropped, rest => Screen.Adding.TakeTheDrop(WhatWasDropped.Read(rest, Disk.FolderExists), Add));
    }

    /// <summary>
    /// Adds folders somebody named on the command line, so DiscWright can be
    /// opened with a game rather than opened and then pointed at one, or with a look.
    /// </summary>
    /// <remarks>
    /// Anything that is neither is ignored rather than complained about.
    /// A program started with a switch it does not know should open, not stop.
    /// </remarks>
    internal void AddWhatWeWereOpenedWith(IEnumerable<string> arguments) =>
        ALookHandedOver.TakeApart(TheWindow, Screen, arguments, rest => Add([.. rest.Where(Disk.FolderExists)]));

    private void Add(IEnumerable<string> folders)
    {
        // Which folders are games, which hold games, what is asked about each
        // and in what order all live in TakingFoldersOn, where a test can
        // reach them. What is left here is the translation: a question becomes
        // a dialog, and a step becomes a change to the screen.
        //
        // The steps arrive one at a time, so a game appears on the list before
        // the next folder is asked about, and one Undo takes them all back.
        using IDisposable one = Screen.Undo.OneStep();
        TakingFoldersOn.TheQuestions asking = new(
            AddingThemSeparately,
            game => Ask(WhatTheWindowAsks.AboutAnAddOnOnItsOwn(game.Installer?.Name)),
            (game, left, after) => WhatElseIsInThere.Ask(TheWindow, game, left, after),
            WhicheverStartsIt,
            Ask);

        foreach (TakingFoldersOn.WhatToDo step in LookingThrough.Through(TheWindow, Disk, [.. folders]) is IFileSystem looked ? new TakingFoldersOn(looked, Reader).From(folders, asking, Screen.Adding.IsOnAlready) : [])
        {
            switch (step)
            {
                case TakingFoldersOn.WhatToDo.PutItOn(GameFolder game, IReadOnlyList<LeftBehind> asAddOns):
                    Screen.Adding.Add(game, asAddOns);
                    break;

                case TakingFoldersOn.WhatToDo.AlsoOnTheDisc(IReadOnlyList<string> paths):
                    Screen.Adding.AlsoOnTheDisc(paths);
                    break;

                case TakingFoldersOn.WhatToDo.ItIsOnAlready(GameFolder game, IReadOnlyList<LeftBehind> left):
                    OfferBackWhatIsMissing(game, left);
                    break;

                case TakingFoldersOn.WhatToDo.Explain(Refusal refusal):
                    Explain(refusal);
                    break;
            }
        }
    }

    /// <summary>
    /// A folder that is on the list already: offers back whatever it holds
    /// that the disc does not, or says that there is nothing more in it.
    /// </summary>
    /// <remarks>
    /// What is missing and the words are the screen's, so a test can read
    /// them. What is left here is one dialog, and the one answer that puts
    /// things back.
    /// </remarks>
    private void OfferBackWhatIsMissing(GameFolder game, IReadOnlyList<LeftBehind> left)
    {
        if (Screen.Adding.WhatIsMissingFrom(game, left) is not TheSameFolderAgain missing)
        {
            return;
        }

        if (missing.NothingIsMissing)
        {
            Explain(missing.AlreadyWhole);
        }
        else if (Ask(missing.Question))
        {
            Screen.Adding.PutBack(missing);
        }
    }

    private void WhatIsPickedChanged(object sender, RoutedPropertyChangedEventArgs<object> e) =>
        Screen.WhatIsSelected = e.NewValue as AThingOnTheDisc;

    private void TakeOffThisRow(object sender, RoutedEventArgs e)
    {
        // The row whose cross was pressed, which is the row the button was
        // drawn on: no selection in between, so there is no way to press one
        // row's cross and lose a different row.
        if (sender is FrameworkElement pressed && pressed.DataContext is AThingOnTheDisc row)
        {
            Screen.Adding.TakeOff(row);
        }
    }

    private void MoveTheGameUp(object sender, RoutedEventArgs e) => KeepPicked(Screen.Order.MoveThePicked(-1));

    private void MoveTheGameDown(object sender, RoutedEventArgs e) => KeepPicked(Screen.Order.MoveThePicked(1));

    /// <summary>
    /// A way to sort was chosen from the list: asks first when that would
    /// lose an order somebody arranged, sorts, and empties the list's choice
    /// so it says what it is for again and the same way can be chosen twice.
    /// </summary>
    private void SortTheGames(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (WaysToSort.SelectedItem is not AWayToSort way)
        {
            return;
        }

        SortThem(way.How);
        WaysToSort.SelectedItem = null;
    }

    /// <summary>The heading over the names, pressed.</summary>
    private void SortByTheNames(object sender, RoutedEventArgs e) => SortThem(Screen.Order.WhatPressingTheNamesDoes());

    /// <summary>The heading over the sizes, pressed.</summary>
    private void SortByTheSizes(object sender, RoutedEventArgs e) => SortThem(Screen.Order.WhatPressingTheSizesDoes());

    private void SortThem(HowToSort how)
    {
        if (Screen.Order.WhatSortingWouldLose(how) is not AQuestion losing || Ask(losing))
        {
            KeepPicked(Screen.Order.SortTheGames(how));
        }
    }

    // ------------------------------------------------ dragging a game about
    //
    // The owner, on the recording of 2026-11-20: a game should be moved by
    // taking hold of it. The links and Alt with an arrow stay, for a
    // keyboard and for one place at a time. Which game goes where is the
    // screen's; this only says which row was taken hold of and which it
    // was let go over.

    private const string AGameBeingMoved = "DiscWright.AGameBeingMoved";

    private Point? _heldFrom;
    private AThingOnTheDisc? _heldGame;

    private void AGameMayBeTakenHoldOf(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _heldFrom = null;
        _heldGame = null;

        // Not from a tick box, a cross or a name being typed: those are
        // pressed for their own sake, and a drag from one would take the
        // press away from it.
        if (!Screen.NothingIsRunning
            || e.OriginalSource is not DependencyObject pressed
            || IsInside<System.Windows.Controls.Primitives.ButtonBase>(pressed)
            || IsInside<System.Windows.Controls.TextBox>(pressed)
            || TheRowAt(pressed) is not AThingOnTheDisc row)
        {
            return;
        }

        _heldFrom = e.GetPosition(Games);
        _heldGame = TheOrder.WhatADragCarries(row) ?? AttachingToAGame.WhatADragCarries(row);
    }

    private void AGameIsDragged(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_heldFrom is not Point from || _heldGame is not AThingOnTheDisc game
            || e.LeftButton != System.Windows.Input.MouseButtonState.Pressed)
        {
            return;
        }

        // Only once the pointer has really travelled, so a click that
        // wobbles is still a click.
        Vector moved = e.GetPosition(Games) - from;

        if (Math.Abs(moved.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(moved.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        _heldFrom = null;
        _heldGame = null;

        DragDrop.DoDragDrop(Games, new DataObject(AGameBeingMoved, game), DragDropEffects.Move);
    }

    /// <summary>
    /// The four-way arrow while a game is carried, the one the picture in
    /// the artwork window wears while it is dragged.
    /// </summary>
    private void WearTheMovingPointer(object sender, GiveFeedbackEventArgs e)
    {
        if (e.Effects.HasFlag(DragDropEffects.Move))
        {
            e.UseDefaultCursors = false;
            System.Windows.Input.Mouse.SetCursor(System.Windows.Input.Cursors.SizeAll);
            e.Handled = true;
        }
    }

    /// <summary>
    /// Where a row is drawn, however deep in the list it is: a game is the
    /// list's own, and an add-on is two folders down.
    /// </summary>
    /// <remarks>
    /// <strong>Down the one path that leads to it, drawing each step if it
    /// has to.</strong> A branch that has just been built again may have no
    /// rows drawn under it yet, and a row that is not found is a row that
    /// is not picked again, so the next press of an arrow would move
    /// whatever Windows picked instead. Nobody waited to see that happen:
    /// the real window, 20 November 2026, keeps a moved add-on and a moved
    /// game picked through arrow after arrow with this in place.
    /// </remarks>
    private static System.Windows.Controls.TreeViewItem? TheDrawnRowOf(
        System.Windows.Controls.ItemsControl within, AThingOnTheDisc row)
    {
        foreach (object each in within.Items)
        {
            if (each is not AThingOnTheDisc thing || !thing.EveryRow().Any(inside => ReferenceEquals(inside, row)))
            {
                continue;
            }

            System.Windows.Controls.TreeViewItem? drawn =
                within.ItemContainerGenerator.ContainerFromItem(each) as System.Windows.Controls.TreeViewItem;

            if (drawn is null)
            {
                within.UpdateLayout();
                drawn = within.ItemContainerGenerator.ContainerFromItem(each) as System.Windows.Controls.TreeViewItem;
            }

            if (drawn is null)
            {
                return null;
            }

            if (ReferenceEquals(thing, row))
            {
                return drawn;
            }

            drawn.IsExpanded = true;
            drawn.UpdateLayout();

            return TheDrawnRowOf(drawn, row);
        }

        return null;
    }

    /// <summary>The row something in the list belongs to, or nothing.</summary>
    private static AThingOnTheDisc? TheRowAt(DependencyObject from)
    {
        for (DependencyObject? at = from; at is not null; at = Above(at))
        {
            if (at is System.Windows.Controls.TreeViewItem { DataContext: AThingOnTheDisc row })
            {
                return row;
            }
        }

        return null;
    }

    private static bool IsInside<T>(DependencyObject from)
        where T : DependencyObject
    {
        for (DependencyObject? at = from; at is not null and not System.Windows.Controls.TreeViewItem; at = Above(at))
        {
            if (at is T)
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? Above(DependencyObject at) =>
        at is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D
            ? System.Windows.Media.VisualTreeHelper.GetParent(at)
            : LogicalTreeHelper.GetParent(at);

    /// <summary>
    /// Picks a game's row in the tree again after it has changed places.
    /// </summary>
    /// <remarks>
    /// The tree lets go of a row whose place in the list is given to
    /// another, so a game moved up once had nothing picked and could not be
    /// moved up again without clicking it first. The row is the same row;
    /// only what the tree draws it in is new, and that exists once the tree
    /// has laid itself out.
    /// </remarks>
    internal void KeepPicked(AThingOnTheDisc? row)
    {
        if (row is null)
        {
            return;
        }

        Games.UpdateLayout();

        if (TheDrawnRowOf(Games, row) is System.Windows.Controls.TreeViewItem drawn)
        {
            drawn.IsSelected = true;
            drawn.BringIntoView();
            drawn.Focus();
        }
    }

    private void TheListKeys(object sender, System.Windows.Input.KeyEventArgs e)
    {
        // Alt and an arrow walks what is picked up or down: a game among
        // the games, an add-on among its own game's add-ons. With
        // Alt held the key arrives as System, and the arrow is in SystemKey.
        if (e.Key == System.Windows.Input.Key.System
            && e.SystemKey is System.Windows.Input.Key.Up or System.Windows.Input.Key.Down
            && e.OriginalSource is not System.Windows.Controls.TextBox)
        {
            KeepPicked(Screen.Order.MoveThePicked(e.SystemKey == System.Windows.Input.Key.Up ? -1 : 1));
            e.Handled = true;
            return;
        }

        // F2 renames the picked game, as it renames a file in Explorer. Only
        // a game's row claims it, and never from inside the rename box.
        if (e.Key == System.Windows.Input.Key.F2
            && e.OriginalSource is not System.Windows.Controls.TextBox
            && Screen.Renaming.CanRename(Screen.WhatIsSelected))
        {
            Screen.Renaming.BeginRenaming(Screen.WhatIsSelected);
            e.Handled = true;
            return;
        }

        // Shift and F10 opens what a right click on the picked game opens, on
        // its way down, and the menu key does on its way up, in
        // TheListKeysLetGo: when Windows opens a menu for each of them.
        if (IsShiftAndF10(e) && OpenWhatThePickedGameOffers(e))
        {
            e.Handled = true;
            return;
        }

        // Delete takes the picked row off, the keyboard's half of the cross
        // on the row. Not from inside the rename box, where Delete is an
        // editing key: the box handles it itself, but a handled key still
        // bubbles here when the box leaves it alone at the end of its text.
        if (e.Key == System.Windows.Input.Key.Delete
            && e.OriginalSource is not System.Windows.Controls.TextBox
            && Screen.CanTakeSomethingOff)
        {
            Screen.Adding.TakeOff(Screen.WhatIsSelected);
            e.Handled = true;
        }
    }

    private void TakeOffWhatIsLeftOff(object sender, RoutedEventArgs e) =>
        Screen.Adding.TakeOffWhatIsLeftOff();

    /// <summary>One of a game's own, turned from its manual into an extra or back.</summary>
    private void SwapWhatItIs(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is AThingOnTheDisc row)
        {
            Screen.Attaching.SwapWhatItIs(row);
        }
    }

    /// <summary>
    /// Hides an amber line until it says something else, so a warning somebody
    /// has read and decided about stops taking a line of the window.
    /// </summary>
    private void PutTheNoticeAside(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string which })
        {
            Screen.Notices.PutAside(which);
        }
    }

    /// <summary>
    /// Which file starts a folder of game files, when more than one could.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>Nothing used to ask.</strong> The recogniser deliberately
    /// never picks one, and no part of the program asked either, so the menu
    /// ran a game only when a folder happened to hold exactly one plausible
    /// executable. Two behaved identically to none: it copied the folder and
    /// opened it, and nothing anywhere said so.
    /// </para>
    /// <para>
    /// The answer narrows the candidates to the one chosen, which is all the
    /// menu has ever looked at, so nothing downstream had to change.
    /// </para>
    /// <para>
    /// Not asked for one candidate, because there is nothing to choose
    /// between, and not asked for none, because there is nothing to choose.
    /// Saying no is allowed and leaves the disc copying the folder, which the
    /// window then says out loud.
    /// </para>
    /// </remarks>
    private GameFolder WhicheverStartsIt(GameFolder game) =>
        PickOne.From(
            TheWindow,
            $"Which file starts {game.Name}?",
            "Nothing is guessed here. A disc whose only button runs the wrong file is worse than one that "
                + "installs the folder and opens it, which is what this does if you would rather not say. "
                + "If one of them is the game's installer, pick that one.",
            game.LauncherCandidates,
            file => file.RelativePath) is ListedFile chosen
            ? game with { LauncherCandidates = [chosen] }
            : game;

    private bool AddingThemSeparately(string folder, IReadOnlyList<string> inside, int loose, IReadOnlyList<string> noGames) =>
        Ask(TakingFoldersOn.AboutTheGamesInside(folder, inside, loose, noGames));

    private bool Ask(AQuestion question) => WorthAsking.Ask(TheWindow, question);

    private void Explain(Refusal refusal) => ABoxThatSaysWhyNot.Show(TheWindow, refusal);
}
