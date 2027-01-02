using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// The left side of the window: the games and what else goes on the disc,
/// added, renamed, moved about and taken off again. The twin of
/// TheListOfGames in the Windows app, which says more about why.
/// </summary>
/// <remarks>
/// Only the gestures are here. What the list shows and what may be done is
/// the screen's, and the areas' through it.
/// </remarks>
public partial class TheListOfGames : UserControl
{
    /// <summary>A row of this list while it is carried. It means nothing to another program, so none is told.</summary>
    private static readonly DataFormat<AThingOnTheDisc> AGameBeingMoved =
        DataFormat.CreateInProcessFormat<AThingOnTheDisc>("DiscWright.AGameBeingMoved");

    private PointerPressedEventArgs? _heldBy;
    private AThingOnTheDisc? _heldGame;

    /// <summary>Folders are being added, and questions about them may be open.</summary>
    private bool _isAdding;

    public TheListOfGames()
    {
        InitializeComponent();

        // On the way down, before the tree hears them: it would take an arrow
        // with Alt for an arrow, and the press that starts a drag for its own.
        Games.AddHandler(KeyDownEvent, TheListKeys, RoutingStrategies.Tunnel);
        Games.AddHandler(PointerPressedEvent, AGameMayBeTakenHoldOf, RoutingStrategies.Tunnel);
        Games.AddHandler(PointerMovedEvent, AGameIsDragged, RoutingStrategies.Tunnel);

        // Also when the row has heard it, which opens or shuts itself with a
        // double click, as on Windows.
        Games.AddHandler(DoubleTappedEvent, RenameWhatIsPicked, handledEventsToo: true);

        // Heard here, once, whatever on the panel it was let go over.
        DragDrop.AddDragOverHandler(this, SayWhetherADropWouldLand);
        DragDrop.AddDropHandler(this, SomethingWasDropped);
    }

    /// <summary>
    /// The check of the files, its link on the line that adds the list up and
    /// what it found under that. Handed over as the program starts.
    /// </summary>
    internal void Offer(CheckingTheFiles checking)
    {
        TheFilesChecked.Offer(checking);
        WhatTheCheckSays.DataContext = checking;
    }

    /// <summary>What reads a folder as a game. The window's, handed over as it opens.</summary>
    internal GameFolderReader Reader { get; set; } = null!;

    /// <summary>The disk the folders are on. The window's, handed over as it opens.</summary>
    internal IFileSystem Disk { get; set; } = null!;

    /// <summary>What asks for files and folders. The window's, handed over as it opens.</summary>
    internal IAskTheDesktop Desktop { get; set; } = null!;

    /// <summary>Raised when somebody asks to see the menu.</summary>
    internal event EventHandler<RoutedEventArgs>? WantsToSeeTheMenu;

    /// <summary>Raised when somebody asks to arrange the menu.</summary>
    internal event EventHandler<RoutedEventArgs>? WantsToArrangeTheMenu;

    private MakeADisc Screen => (MakeADisc)DataContext!;

    private Window TheWindow => (Window)TopLevel.GetTopLevel(this)!;

    private void PreviewTheMenu(object? sender, RoutedEventArgs e) => WantsToSeeTheMenu?.Invoke(this, e);

    private void ArrangeTheMenu(object? sender, RoutedEventArgs e) => WantsToArrangeTheMenu?.Invoke(this, e);

    // --------------------------------------------- renaming a game in place
    //
    // The window's share is only the gestures: a double click, F2 or Rename
    // on a game's right click opens the row the screen allows, Enter and
    // Escape close it, and wandering off commits like Enter does.

    private void RenameWhatIsPicked(object? sender, TappedEventArgs e) =>
        Screen.Renaming.BeginRenaming(Screen.WhatIsSelected);

    /// <summary>Rename, on a game's right click.</summary>
    private void RenameThisGame(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: AThingOnTheDisc row })
        {
            return;
        }

        // After the menu has gone. Closing, it hands the focus back to where
        // it was, and a rename box that had already taken it would lose it at
        // once and shut as if Enter had been pressed.
        Dispatcher.UIThread.Post(
            () =>
            {
                KeepPicked(row);
                Screen.Renaming.BeginRenaming(row);
            },
            DispatcherPriority.Background);
    }

    /// <summary>
    /// The box waking up: it takes the name as it stands, so a rename
    /// abandoned last time leaves nothing stale, and the whole name is
    /// selected because the commonest rename replaces all of it.
    /// </summary>
    private void AwakenTheRenameBox(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty
            && sender is TextBox { IsVisible: true, DataContext: AThingOnTheDisc { IsBeingRenamed: true } row } box)
        {
            box.Width = row.HowWideTheNameIsIn(Games.Bounds.Width);
            box.Text = row.Name;
            box.Focus();
            box.SelectAll();
        }
    }

    private void TheRenameKeys(object? sender, KeyEventArgs e)
    {
        if (sender is not TextBox { DataContext: AThingOnTheDisc row } box)
        {
            return;
        }

        if (e.Key == Key.Enter)
        {
            Screen.Renaming.FinishRenaming(row, box.Text ?? string.Empty);
        }
        else if (e.Key == Key.Escape)
        {
            Screen.Renaming.CancelRenaming(row);
        }
        else
        {
            return;
        }

        // The keys belong to the row again. Windows sees to that by itself,
        // and here they would belong to nobody once the box is gone.
        KeepPicked(row);
        e.Handled = true;
    }

    private void TheRenameBoxLostItsFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox { DataContext: AThingOnTheDisc { IsBeingRenamed: true } row } box)
        {
            Screen.Renaming.FinishRenaming(row, box.Text ?? string.Empty);
        }
    }

    // ------------------------------------------------------- the right click

    /// <summary>The versions of a game, on its right click.</summary>
    private async void AskAboutItsVersions(object? sender, RoutedEventArgs e) =>
        await OneButtonForSeveralWindow.Ask(TheWindow, Screen, (sender as Control)?.DataContext as AThingOnTheDisc);

    /// <summary>
    /// The games a manual or an extra could go to, a line for each on its
    /// right click. The line from the markup says so when there is none,
    /// which on a disc of one game is always.
    /// </summary>
    private void ListTheGamesItCouldGoTo(object? sender, RoutedEventArgs e)
    {
        if (sender is not ContextMenu { DataContext: AThingOnTheDisc row } menu)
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
            MenuItem one = new() { Header = new TextBlock { Text = says } };
            AutomationProperties.SetName(one, says);
            one.Click += (_, _) => GiveItTo(row, game);
            menu.Items.Add(one);
        }

        ((Control)menu.Items[0]!).IsVisible = menu.Items.Count == 1;
    }

    /// <summary>
    /// The menu key, or Shift and F10: what a right click on the picked row
    /// opens, under its line. Avalonia asks the row that has the focus and
    /// what holds it, and the menu is on the line inside the row, where a
    /// file's right click cannot reach it.
    /// </summary>
    private void TheKeysAskForAMenu(object? sender, ContextRequestedEventArgs e)
    {
        if (!e.TryGetPosition(this, out _) && OpenWhatThisRowOffers(e.Source as Visual))
        {
            e.Handled = true;
        }
    }

    /// <summary>Opens a row's menu under its line. Nothing opens for a file, which has none.</summary>
    private static bool OpenWhatThisRowOffers(Visual? inside)
    {
        if (inside?.FindAncestorOfType<TreeViewItem>(includeSelf: true) is not TreeViewItem picked
            || TheLineWithAMenu(picked) is not { ContextMenu: { } menu } line)
        {
            return false;
        }

        // Under the line while the keys open it, and where the pointer is for
        // the next right click.
        menu.PlacementTarget = line;
        menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
        menu.Closed += BackToThePointer;
        menu.Open(line);
        return true;

        void BackToThePointer(object? sender, RoutedEventArgs e)
        {
            menu.Closed -= BackToThePointer;
            menu.ClearValue(ContextMenu.PlacementProperty);
            menu.ClearValue(ContextMenu.PlacementTargetProperty);
        }
    }

    /// <summary>The line of a row that carries a menu, and never one of the rows under it.</summary>
    private static Control? TheLineWithAMenu(Visual row)
    {
        foreach (Visual child in row.GetVisualChildren())
        {
            if (child is TreeViewItem)
            {
                continue;
            }

            if (child is Control { ContextMenu: not null } line)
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

    // ---------------------------------------------------------- adding games

    private async void AddAGame(object? sender, RoutedEventArgs e)
    {
        if (await Desktop.ForFolders(TheWindow, "Which folder is the game in?") is { Count: > 0 } picked)
        {
            Add(picked);
        }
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
        ALookHandedOver.TakeApart(TheWindow, Screen, Desktop, arguments, rest => Add([.. rest.Where(Disk.FolderExists)]));

    private void Add(IEnumerable<string> folders)
    {
        // The window behind a question does not answer on Windows. Here a
        // folder can still be dropped on it, and a second round of questions
        // inside the first would mix the two up.
        if (_isAdding)
        {
            return;
        }

        _isAdding = true;

        try
        {
            // The steps arrive one at a time, so a game appears on the list
            // before the next folder is asked about, and one Undo takes them
            // all back.
            using IDisposable one = Screen.Undo.OneStep();
            TakingFoldersOn.TheQuestions asking = new(
                AddingThemSeparately,
                game => Ask(WhatTheWindowAsks.AboutAnAddOnOnItsOwn(game.Installer?.Name)),
                (game, left, after) => WhatElseIsInThere.Ask(TheWindow, game, left, after).Now(),
                WhicheverStartsIt,
                Ask);

            if (LookingThrough.Through(TheWindow, Disk, [.. folders]).Now() is not IFileSystem looked)
            {
                return;
            }

            foreach (TakingFoldersOn.WhatToDo step in new TakingFoldersOn(looked, Reader).From(folders, asking, Screen.Adding.IsOnAlready))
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
        finally
        {
            _isAdding = false;
        }
    }

    /// <summary>
    /// A folder that is on the list already: offers back whatever it holds
    /// that the disc does not, or says that there is nothing more in it.
    /// </summary>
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

    /// <summary>
    /// Which file starts a folder of game files, when more than one could.
    /// The answer narrows the candidates to the one chosen. Saying no is
    /// allowed and leaves the disc copying the folder, which the window then
    /// says out loud.
    /// </summary>
    private GameFolder WhicheverStartsIt(GameFolder game) =>
        PickOne.From(
            TheWindow,
            $"Which file starts {game.Name}?",
            "Nothing is guessed here. A disc whose only button runs the wrong file is worse than one that "
                + "installs the folder and opens it, which is what this does if you would rather not say. "
                + "If one of them is the game's installer, pick that one.",
            game.LauncherCandidates,
            file => file.RelativePath).Now() is ListedFile chosen
            ? game with { LauncherCandidates = [chosen] }
            : game;

    private bool AddingThemSeparately(string folder, IReadOnlyList<string> inside, int loose, IReadOnlyList<string> noGames) =>
        Ask(TakingFoldersOn.AboutTheGamesInside(folder, inside, loose, noGames));

    private bool Ask(AQuestion question) => WorthAsking.Ask(TheWindow, question).Now();

    private void Explain(Refusal refusal) => SayingSo.Explain(TheWindow, refusal).AndThen();

    // ------------------------------------------------------ picked and taken off

    private void WhatIsPickedChanged(object? sender, SelectionChangedEventArgs e) =>
        Screen.WhatIsSelected = Games.SelectedItem as AThingOnTheDisc;

    private void TakeOffThisRow(object? sender, RoutedEventArgs e)
    {
        // The row whose cross was pressed: no selection in between, so there
        // is no way to press one row's cross and lose a different row.
        if (sender is Control { DataContext: AThingOnTheDisc row })
        {
            Screen.Adding.TakeOff(row);
        }
    }

    private void TakeOffWhatIsLeftOff(object? sender, RoutedEventArgs e) => Screen.Adding.TakeOffWhatIsLeftOff();

    /// <summary>One of a game's own, turned from its manual into an extra or back.</summary>
    private void SwapWhatItIs(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: AThingOnTheDisc row })
        {
            Screen.Attaching.SwapWhatItIs(row);
        }
    }

    /// <summary>Hides an amber line until it says something else.</summary>
    private void PutTheNoticeAside(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string which })
        {
            Screen.Notices.PutAside(which);
        }
    }

    private void TheListKeys(object? sender, KeyEventArgs e)
    {
        // Inside the rename box they are keys for writing.
        if (e.Source is TextBox)
        {
            return;
        }

        // Alt and an arrow walks what is picked up or down: a game among the
        // games, an add-on among its own game's add-ons.
        if (e.KeyModifiers.HasFlag(KeyModifiers.Alt) && e.Key is Key.Up or Key.Down)
        {
            KeepPicked(Screen.Order.MoveThePicked(e.Key == Key.Up ? -1 : 1));
            e.Handled = true;
        }
        else if (e.Key == Key.F2 && Screen.Renaming.CanRename(Screen.WhatIsSelected))
        {
            Screen.Renaming.BeginRenaming(Screen.WhatIsSelected);
            e.Handled = true;
        }
        else if (e.Key == Key.F10 && e.KeyModifiers == KeyModifiers.Shift && OpenWhatThisRowOffers(e.Source as Visual))
        {
            // Avalonia knows the menu key by itself, and not this one.
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && Screen.CanTakeSomethingOff)
        {
            Screen.Adding.TakeOff(Screen.WhatIsSelected);
            e.Handled = true;
        }
    }

    // ------------------------------------------------------------- the order

    private void MoveTheGameUp(object? sender, RoutedEventArgs e) => KeepPicked(Screen.Order.MoveThePicked(-1));

    private void MoveTheGameDown(object? sender, RoutedEventArgs e) => KeepPicked(Screen.Order.MoveThePicked(1));

    /// <summary>
    /// A way to sort was chosen from the list. Its choice is emptied after,
    /// so it says what it is for again and the same way can be chosen twice.
    /// </summary>
    private void SortTheGames(object? sender, SelectionChangedEventArgs e)
    {
        if (WaysToSort.SelectedItem is not AWayToSort way)
        {
            return;
        }

        SortThem(way.How);
        WaysToSort.SelectedItem = null;
    }

    /// <summary>The heading over the names, pressed.</summary>
    private void SortByTheNames(object? sender, RoutedEventArgs e) => SortThem(Screen.Order.WhatPressingTheNamesDoes());

    /// <summary>The heading over the sizes, pressed.</summary>
    private void SortByTheSizes(object? sender, RoutedEventArgs e) => SortThem(Screen.Order.WhatPressingTheSizesDoes());

    /// <summary>Asks first when sorting would lose an order somebody arranged.</summary>
    private void SortThem(HowToSort how)
    {
        if (Screen.Order.WhatSortingWouldLose(how) is not AQuestion losing || Ask(losing))
        {
            KeepPicked(Screen.Order.SortTheGames(how));
        }
    }

    // ------------------------------------------------ dragging a game about
    //
    // Which game goes where is the screen's; this only says which row was
    // taken hold of and which it was let go over.

    private void AGameMayBeTakenHoldOf(object? sender, PointerPressedEventArgs e)
    {
        _heldBy = null;
        _heldGame = null;

        // Not from a tick box, a cross or a name being typed: those are
        // pressed for their own sake, and a drag from one would take the
        // press away from it.
        if (!Screen.NothingIsRunning
            || !e.GetCurrentPoint(Games).Properties.IsLeftButtonPressed
            || e.Source is not Visual pressed
            || IsInside<Button>(pressed)
            || IsInside<TextBox>(pressed)
            || TheRowAt(pressed) is not AThingOnTheDisc row)
        {
            return;
        }

        _heldBy = e;
        _heldGame = TheOrder.WhatADragCarries(row) ?? AttachingToAGame.WhatADragCarries(row);
    }

    private async void AGameIsDragged(object? sender, PointerEventArgs e)
    {
        if (_heldBy is not PointerPressedEventArgs held || _heldGame is not AThingOnTheDisc game
            || !e.GetCurrentPoint(Games).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // Only once the pointer has really travelled, so a click that
        // wobbles is still a click.
        Point moved = e.GetPosition(Games) - held.GetPosition(Games);

        if (Math.Abs(moved.X) < ItHasReallyMoved && Math.Abs(moved.Y) < ItHasReallyMoved)
        {
            return;
        }

        _heldBy = null;
        _heldGame = null;

        DataTransfer carried = new();
        carried.Add(DataTransferItem.Create(AGameBeingMoved, game));

        await DragDrop.DoDragDropAsync(held, carried, DragDropEffects.Move);
    }

    /// <summary>As far as Windows wants it, in the same units.</summary>
    private const double ItHasReallyMoved = 4;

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
    /// Whether a drop would land, said while the drag is still in the air: a
    /// list that cannot be changed must not look like it can, and a row of
    /// this list lands only where it would move.
    /// </summary>
    private void SayWhetherADropWouldLand(object? sender, DragEventArgs e)
    {
        e.DragEffects = !Screen.NothingIsRunning || _isAdding ? DragDropEffects.None
            : e.DataTransfer.TryGetValue(AGameBeingMoved) is AThingOnTheDisc carried
                ? (MayLandOn(carried, e.Source is Visual over ? TheRowAt(over) : null)
                    ? DragDropEffects.Move
                    : DragDropEffects.None)
            : e.DataTransfer.Contains(DataFormat.File) ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>
    /// A row of this list let go over another, or folders from a file
    /// window. What a drop means is WhatWasDropped's judgement; everything
    /// after that is the same road Add a game takes, questions and all.
    /// </summary>
    private void SomethingWasDropped(object? sender, DragEventArgs e)
    {
        e.Handled = true;

        if (!Screen.NothingIsRunning)
        {
            return;
        }

        if (e.DataTransfer.TryGetValue(AGameBeingMoved) is AThingOnTheDisc carried)
        {
            if (e.Source is Visual over)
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

        string[] dropped = [.. (e.DataTransfer.TryGetFiles() ?? []).Select(each => each.TryGetLocalPath()).OfType<string>()];

        if (dropped.Length == 0)
        {
            return;
        }

        // Once the drop is over. The file window it came from waits until it
        // is answered, and the questions may stay open a while.
        Dispatcher.UIThread.Post(() => ALookHandedOver.TakeApart(
            TheWindow, Screen, Desktop, dropped, rest => Screen.Adding.TakeTheDrop(WhatWasDropped.Read(rest, Disk.FolderExists), Add)));
    }

    /// <summary>
    /// Where a row is drawn, however deep in the list it is, down the one
    /// path that leads to it, drawing each step if it has to. A branch that
    /// has just been built again may have no rows drawn under it yet, and a
    /// row that is not found is a row that is not picked again.
    /// </summary>
    private static TreeViewItem? TheDrawnRowOf(ItemsControl within, AThingOnTheDisc row)
    {
        foreach (object? each in within.Items)
        {
            if (each is not AThingOnTheDisc thing || !thing.EveryRow().Any(inside => ReferenceEquals(inside, row)))
            {
                continue;
            }

            if (within.ContainerFromItem(thing) is not TreeViewItem drawn)
            {
                within.UpdateLayout();

                if (within.ContainerFromItem(thing) is not TreeViewItem now)
                {
                    return null;
                }

                drawn = now;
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
    private static AThingOnTheDisc? TheRowAt(Visual from) =>
        from.FindAncestorOfType<TreeViewItem>(includeSelf: true)?.DataContext as AThingOnTheDisc;

    private static bool IsInside<T>(Visual from)
        where T : Visual =>
        from.GetSelfAndVisualAncestors().TakeWhile(each => each is not TreeViewItem).OfType<T>().Any();

    /// <summary>
    /// Picks a row in the tree again after it has changed places. The tree
    /// lets go of a row whose place in the list is given to another, so a
    /// game moved up once could not be moved up again without clicking it.
    /// </summary>
    internal void KeepPicked(AThingOnTheDisc? row)
    {
        if (row is null)
        {
            return;
        }

        Games.UpdateLayout();

        if (TheDrawnRowOf(Games, row) is TreeViewItem drawn)
        {
            drawn.IsSelected = true;
            drawn.BringIntoView();
            drawn.Focus();
        }
    }
}
