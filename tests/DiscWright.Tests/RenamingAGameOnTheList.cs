using System.ComponentModel;
using System.Xml.Linq;
using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// Renaming a game in place on the list, the companion discwright#98's
/// duplicate name notice was waiting for.
/// </summary>
/// <remarks>
/// A notice that two games answer to one name is only half an answer while
/// the way to act on it is to take a game off and add it again. Only a
/// game's own row renames: a file keeps the name it has on disk whatever
/// the list says, and the registered match name is never touched, because
/// what GOG wrote in the registry does not change when somebody retitles a
/// menu button.
/// </remarks>
public class RenamingAGameOnTheList
{
    [Fact]
    public void Renames_the_game_everywhere_at_once()
    {
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];

        screen.Renaming.BeginRenaming(row);
        Assert.True(row.IsBeingRenamed);

        screen.Renaming.FinishRenaming(row, "  Sword of Doom  ");

        Assert.False(row.IsBeingRenamed);
        Assert.Equal("Sword of Doom", row.Name);
        Assert.Equal("Sword of Doom", screen.AsAProject().Games[0].Name);
    }

    [Fact]
    public void A_rename_survives_the_next_tick()
    {
        // The ticks rebuild the games from the list as found, so a rename
        // that only touched the built list would be quietly undone by the
        // next checkbox anybody pressed.
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];

        screen.Renaming.BeginRenaming(row);
        screen.Renaming.FinishRenaming(row, "Sword of Doom");

        row.Inside[^1].IsOn = false;

        Assert.Equal("Sword of Doom", screen.AsAProject().Games[0].Name);
    }

    [Fact]
    public void Nothing_typed_keeps_the_old_name()
    {
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];

        screen.Renaming.BeginRenaming(row);
        screen.Renaming.FinishRenaming(row, "   ");

        Assert.False(row.IsBeingRenamed);
        Assert.Equal("Hollow Knight", row.Name);
        Assert.Equal("Hollow Knight", screen.AsAProject().Games[0].Name);
    }

    [Fact]
    public void Escape_keeps_the_old_name()
    {
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];

        screen.Renaming.BeginRenaming(row);
        screen.Renaming.CancelRenaming(row);

        Assert.False(row.IsBeingRenamed);
        Assert.Equal("Hollow Knight", row.Name);
    }

    [Fact]
    public void Only_a_games_own_row_ever_opens()
    {
        // A file keeps the name it has on disk whatever the list says, so
        // its row never opens, however it is asked.
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight"));
        AThingOnTheDisc file = screen.WhatGoesOnIt[0].Inside[0];

        screen.Renaming.BeginRenaming(file);

        Assert.False(file.IsBeingRenamed);
    }

    [Fact]
    public void The_duplicate_name_notice_follows_a_rename()
    {
        // The whole reason this exists: the notice says two games answer
        // alike, and renaming is how somebody acts on it without taking a
        // game off.
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight", @"C:\games\one"));
        screen.Adding.Add(AGame("Celeste", @"C:\games\two"));
        Assert.Null(screen.WhoWearsTheSameName);

        AThingOnTheDisc second = screen.WhatGoesOnIt[1];
        screen.Renaming.BeginRenaming(second);
        screen.Renaming.FinishRenaming(second, "Hollow Knight");

        Assert.NotNull(screen.WhoWearsTheSameName);

        screen.Renaming.BeginRenaming(second);
        screen.Renaming.FinishRenaming(second, "Celeste Again");

        Assert.Null(screen.WhoWearsTheSameName);
    }

    [Fact]
    public void The_registered_name_is_never_touched()
    {
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];

        screen.Renaming.BeginRenaming(row);
        screen.Renaming.FinishRenaming(row, "Sword of Doom");

        Assert.Equal("Hollow Knight", screen.AsAProject().Games[0].MatchName);
    }

    [Fact]
    public void The_window_hears_the_rows_new_name_and_the_notice_that_follows()
    {
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight", @"C:\games\one"));
        screen.Adding.Add(AGame("Celeste", @"C:\games\two"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[1];

        List<string> rowSaid = [];
        row.PropertyChanged += (_, moved) => rowSaid.Add(moved.PropertyName!);
        List<string> screenSaid = [];
        PropertyChangedEventHandler heard148 = (_, moved) => screenSaid.Add(moved.PropertyName!);
        screen.PropertyChanged += heard148;
        screen.Work.PropertyChanged += heard148;

        screen.Renaming.BeginRenaming(row);
        screen.Renaming.FinishRenaming(row, "Hollow Knight");

        Assert.Contains(nameof(AThingOnTheDisc.IsBeingRenamed), rowSaid, StringComparer.Ordinal);
        Assert.Contains(nameof(AThingOnTheDisc.Name), rowSaid, StringComparer.Ordinal);
        Assert.Contains(nameof(MakeADisc.WhoWearsTheSameName), screenSaid, StringComparer.Ordinal);
    }

    [Fact]
    public void A_saved_project_carries_the_new_name()
    {
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];

        screen.Renaming.BeginRenaming(row);
        screen.Renaming.FinishRenaming(row, "Sword of Doom");

        string written = TheProjectAsJson.Of(
            screen.AsAProject(), "2.0.0", "DVD5", @"C:\out", DateTimeOffset.UtcNow);

        Assert.Contains("Sword of Doom", written, StringComparison.Ordinal);
    }

    // ------------------------------------------------- finding out it can
    //
    // The owner, 9 December 2026: "option to rename each game in the menu,
    // does that make sense?" A double click had renamed a game since the
    // first version, and nothing on the window said so. F2 and a right click
    // do it now too, and a game's hover says how.

    [Fact]
    public void F2_and_the_right_click_are_for_a_games_own_row_and_nothing_else()
    {
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight", @"C:\games\one"));
        screen.Adding.Add(AGame("Celeste", @"C:\games\two"));
        AThingOnTheDisc game = screen.WhatGoesOnIt[1];

        MakeADisc another = TheScreen();
        another.Adding.Add(AGame("Hollow Knight", @"C:\games\one"));

        Assert.True(screen.Renaming.CanRename(screen.WhatGoesOnIt[0]));
        Assert.True(screen.Renaming.CanRename(game));
        Assert.False(screen.Renaming.CanRename(game.Inside[0]));
        Assert.False(screen.Renaming.CanRename(game.Inside[^1]));
        Assert.False(screen.Renaming.CanRename(null));
        Assert.False(screen.Renaming.CanRename(another.WhatGoesOnIt[0]));

        // And what it says is what opening does, for the game, every row
        // under it, and another disc's game, so both answers are held.
        List<bool> answers = [];

        foreach (AThingOnTheDisc each in new[] { game }.Concat(Under(game)).Append(another.WhatGoesOnIt[0]))
        {
            bool may = screen.Renaming.CanRename(each);
            answers.Add(may);

            screen.Renaming.BeginRenaming(each);
            Assert.Equal(may, each.IsBeingRenamed);
            screen.Renaming.CancelRenaming(each);
            another.Renaming.CancelRenaming(each);
        }

        Assert.Contains(true, answers);
        Assert.Contains(false, answers);
    }

    [Fact]
    public async Task Nothing_is_renamed_while_a_disc_is_being_made()
    {
        ABuilderThatWaits waits = new();
        MakeADisc screen = TheScreen(waits);
        screen.OutputFolder = @"C:\out";
        screen.Adding.Add(AGame("Hollow Knight"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];

        Task building = screen.Building.MakeIt();
        await waits.Started.Task;

        Assert.False(screen.Renaming.CanRename(row));
        screen.Renaming.BeginRenaming(row);
        Assert.False(row.IsBeingRenamed);

        waits.LetGo.SetResult();
        await building;

        Assert.True(screen.Renaming.CanRename(row));
        screen.Renaming.BeginRenaming(row);
        Assert.True(row.IsBeingRenamed);
    }

    [Fact]
    public void A_games_hover_says_how_to_rename_it_and_nothing_under_it_does()
    {
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight", @"C:\games\one"));
        AThingOnTheDisc game = screen.WhatGoesOnIt[0];

        Assert.Equal(
            "Hollow Knight" + (char)10 + @"C:\games\one" + (char)10 + (char)10
                + "Double-click it, press F2 or right-click it to rename it on the menu. Its files keep their own names.",
            game.OnHover);
        Assert.Equal(game.InFull + (char)10 + (char)10 + AThingOnTheDisc.HowAGameIsRenamed, game.OnHover);

        // Every row under it, at every depth, and there is one: EveryThing
        // gives only the rows at the ends, which under a game of one
        // installer is that installer, and skipping the game's own place in
        // it left nothing to look at. A rename line planted on every row
        // passed.
        AThingOnTheDisc[] under = [.. Under(game)];
        Assert.NotEmpty(under);
        Assert.All(under, each => Assert.False(each.IsAWholeGame));
        Assert.All(under, each => Assert.Equal(each.InFull, each.OnHover));
        Assert.All(under, each => Assert.DoesNotContain("F2", each.OnHover, StringComparison.Ordinal));
    }

    private static IEnumerable<AThingOnTheDisc> Under(AThingOnTheDisc row) =>
        row.Inside.SelectMany(each => new[] { each }.Concat(Under(each)));

    [Fact]
    public void After_a_rename_the_hover_says_the_new_name()
    {
        // Pointed at after a rename, the row went on saying the old name:
        // only the name itself was said to have changed.
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight", @"C:\games\one"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];

        List<string> rowSaid = [];
        row.PropertyChanged += (_, moved) => rowSaid.Add(moved.PropertyName!);

        screen.Renaming.BeginRenaming(row);
        screen.Renaming.FinishRenaming(row, "Sword of Doom");

        Assert.StartsWith("Sword of Doom" + (char)10 + @"C:\games\one", row.InFull, StringComparison.Ordinal);
        Assert.StartsWith("Sword of Doom" + (char)10, row.OnHover, StringComparison.Ordinal);
        Assert.Contains(nameof(AThingOnTheDisc.InFull), rowSaid, StringComparer.Ordinal);
        Assert.Contains(nameof(AThingOnTheDisc.OnHover), rowSaid, StringComparer.Ordinal);
    }

    [Fact]
    public void A_rename_that_changes_nothing_says_nothing()
    {
        MakeADisc screen = TheScreen();
        screen.Adding.Add(AGame("Hollow Knight"));
        AThingOnTheDisc row = screen.WhatGoesOnIt[0];

        List<string> rowSaid = [];
        row.PropertyChanged += (_, moved) => rowSaid.Add(moved.PropertyName!);

        screen.Renaming.BeginRenaming(row);
        screen.Renaming.FinishRenaming(row, " Hollow Knight ");

        Assert.Equal([nameof(AThingOnTheDisc.IsBeingRenamed), nameof(AThingOnTheDisc.IsBeingRenamed)], rowSaid);
    }

    // ---------------------------------------------------------- the window

    private static readonly System.Xml.Linq.XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly System.Xml.Linq.XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static System.Xml.Linq.XDocument Markup(string file) =>
        System.Xml.Linq.XDocument.Load(Repository.File("src", "DiscWright.App", file));

    private static string TheWindowsCode =>
        File.ReadAllText(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml.cs")).Replace("\r\n", "\n", StringComparison.Ordinal);

    [Fact]
    public void A_right_click_on_a_games_row_offers_Rename_with_its_key()
    {
        System.Xml.Linq.XElement tree = Assert.Single(Markup("TheListOfGames.xaml").Descendants(Wpf + "TreeView"));
        System.Xml.Linq.XElement menu = tree.Elements(Wpf + "TreeView.Resources").Elements(Wpf + "ContextMenu").First();

        Assert.Equal("WhatAGameOffers", (string?)menu.Attribute(X + "Key"));
        Assert.Equal("False", (string?)menu.Attribute(X + "Shared"));

        System.Xml.Linq.XElement item = Assert.Single(menu.Elements(), each => (string?)each.Attribute("Click") == "RenameThisGame");
        Assert.Equal(Wpf + "MenuItem", item.Name);
        Assert.Equal("_Rename", (string?)item.Attribute("Header"));
        Assert.Equal("F2", (string?)item.Attribute("InputGestureText"));
        Assert.Equal("RenameThisGame", (string?)item.Attribute("Click"));
        Assert.Equal("RenameThisGame", (string?)item.Attribute("AutomationProperties.AutomationId"));

        // Before the rows that use it, which is where a StaticResource looks.
        Assert.Same(tree.Elements().First(), menu.Parent);
    }

    [Fact]
    public void Only_a_games_own_row_carries_its_menu_and_a_file_under_it_cannot_reach_it()
    {
        // On the row's content, and not on the tree's row: the tree's row
        // holds the rows under it, and a right click looks upward for a
        // menu, so a file would have found its game's.
        System.Xml.Linq.XElement tree = Assert.Single(Markup("TheListOfGames.xaml").Descendants(Wpf + "TreeView"));
        System.Xml.Linq.XElement row = tree.Descendants(Wpf + "HierarchicalDataTemplate").Single().Elements(Wpf + "StackPanel").Single();

        System.Xml.Linq.XElement trigger = row.Elements(Wpf + "StackPanel.Style").Descendants(Wpf + "DataTrigger").First();
        Assert.Equal("{Binding IsAWholeGame}", (string?)trigger.Attribute("Binding"));
        Assert.Equal("True", (string?)trigger.Attribute("Value"));

        System.Xml.Linq.XElement setter = Assert.Single(trigger.Elements(Wpf + "Setter"));
        Assert.Equal("ContextMenu", (string?)setter.Attribute("Property"));
        Assert.Equal("{StaticResource WhatAGameOffers}", (string?)setter.Attribute("Value"));

        // And the menu is put nowhere else.
        Assert.Single(
            Markup("TheListOfGames.xaml").Descendants(),
            each => each.Attributes().Any(a => a.Value.Contains("WhatAGameOffers", StringComparison.Ordinal))
                && each.Name != Wpf + "ContextMenu");

        // A manual and an extra have one of their own, and nothing else has.
        System.Xml.Linq.XElement other = Assert.Single(
            tree.Descendants(Wpf + "Setter"),
            each => (string?)each.Attribute("Property") == "ContextMenu" && each != setter);
        Assert.Equal("{StaticResource WhatOneOfItsOwnOffers}", (string?)other.Attribute("Value"));
        Assert.Equal("{Binding CanBeEither}", (string?)other.Parent!.Attribute("Binding"));
        Assert.DoesNotContain(tree.Descendants(), each => each.Name.LocalName.EndsWith(".ContextMenu", StringComparison.Ordinal));
    }

    [Fact]
    public void The_name_on_the_row_says_the_hover_and_a_reader_hears_it()
    {
        System.Xml.Linq.XElement name = Markup("TheListOfGames.xaml")
            .Descendants(Wpf + "HierarchicalDataTemplate").Single()
            .Descendants(Wpf + "TextBlock")
            .First(each => (string?)each.Attribute("Text") == "{Binding Name}");

        Assert.Equal("{Binding OnHover}", (string?)name.Attribute("ToolTip"));
        Assert.Equal("{Binding OnHover}", (string?)name.Attribute("AutomationProperties.HelpText"));
    }

    [Fact]
    public void Rename_on_the_right_click_opens_the_row_once_the_menu_has_gone()
    {
        string code = TheWindowsCode;
        int start = code.IndexOf("private void RenameThisGame(object sender, RoutedEventArgs e)", StringComparison.Ordinal);
        Assert.True(start >= 0);
        string body = code[start..code.IndexOf("\n    }\n", start, StringComparison.Ordinal)];

        Assert.Contains("(sender as FrameworkElement)?.DataContext is not AThingOnTheDisc row", body, StringComparison.Ordinal);
        Assert.Contains("_ = Dispatcher.InvokeAsync(", body, StringComparison.Ordinal);
        Assert.Contains("System.Windows.Threading.DispatcherPriority.Background);", body, StringComparison.Ordinal);

        // Picked first, so the line under the list names the game being
        // renamed, as a double click's first press would have.
        int picked = body.IndexOf("KeepPicked(row);", StringComparison.Ordinal);
        int opened = body.IndexOf("Screen.Renaming.BeginRenaming(row);", StringComparison.Ordinal);
        Assert.True(picked > body.IndexOf("InvokeAsync", StringComparison.Ordinal) && opened > picked);
    }

    [Fact]
    public void F2_opens_the_picked_games_row_from_the_list_and_never_from_the_box()
    {
        string code = TheWindowsCode;

        Assert.Contains(
            "        if (e.Key == System.Windows.Input.Key.F2\n"
            + "            && e.OriginalSource is not System.Windows.Controls.TextBox\n"
            + "            && Screen.Renaming.CanRename(Screen.WhatIsSelected))\n"
            + "        {\n"
            + "            Screen.Renaming.BeginRenaming(Screen.WhatIsSelected);\n"
            + "            e.Handled = true;\n"
            + "            return;\n"
            + "        }",
            code,
            StringComparison.Ordinal);

        int keys = code.IndexOf("private void TheListKeys(", StringComparison.Ordinal);
        int f2 = code.IndexOf("System.Windows.Input.Key.F2", StringComparison.Ordinal);
        Assert.True(keys >= 0 && f2 > keys && f2 < code.IndexOf("private void TakeOffWhatIsLeftOff(", StringComparison.Ordinal));
    }

    [Fact]
    public void A_double_click_opens_the_picked_row_Enter_takes_the_name_and_Escape_keeps_the_old_one()
    {
        // Found by planted faults on 10 December 2026, when renaming moved
        // into its own area: the double click could open nothing, and Enter
        // and Escape could swap, with every test still passing. The test
        // machine's list job drives the real keys; this reads the handlers.
        string code = TheWindowsCode;

        Assert.Contains(
            "    private void RenameWhatIsPicked(object sender, System.Windows.Input.MouseButtonEventArgs e) =>\n"
            + "        Screen.Renaming.BeginRenaming(Screen.WhatIsSelected);\n",
            code,
            StringComparison.Ordinal);

        int start = code.IndexOf("private void TheRenameKeys(", StringComparison.Ordinal);
        Assert.True(start >= 0);
        string keys = code[start..code.IndexOf("\n    }\n", start, StringComparison.Ordinal)];

        Assert.Contains(
            "        if (e.Key == System.Windows.Input.Key.Enter)\n"
            + "        {\n"
            + "            Screen.Renaming.FinishRenaming(row, box.Text);\n",
            keys,
            StringComparison.Ordinal);
        Assert.Contains(
            "        else if (e.Key == System.Windows.Input.Key.Escape)\n"
            + "        {\n"
            + "            Screen.Renaming.CancelRenaming(row);\n",
            keys,
            StringComparison.Ordinal);

        // And the window really hands them those gestures.
        string xaml = File.ReadAllText(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml"));
        Assert.Contains("MouseDoubleClick=\"RenameWhatIsPicked\"", xaml, StringComparison.Ordinal);
        Assert.Contains("KeyDown=\"TheRenameKeys\"", xaml, StringComparison.Ordinal);
    }

    // Seen on the test machine, 9 December 2026: Shift and F10 on a picked
    // game opened nothing. WPF looks for a menu on the focused row and what
    // holds it, and the game's is on its line inside the row.
    [Fact]
    public void Shift_F10_opens_the_picked_games_menu_on_its_way_down()
    {
        string code = TheWindowsCode;

        Assert.Contains(
            "        if (IsShiftAndF10(e) && OpenWhatThePickedGameOffers(e))\n"
            + "        {\n"
            + "            e.Handled = true;\n"
            + "            return;\n"
            + "        }",
            code,
            StringComparison.Ordinal);

        // F10 with Shift arrives as a System key, with F10 in SystemKey, and
        // only Shift: Ctrl and Shift and F10 is something else.
        Assert.Contains(
            "        e.Key == System.Windows.Input.Key.System\n"
            + "        && e.SystemKey == System.Windows.Input.Key.F10\n"
            + "        && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Shift;",
            code,
            StringComparison.Ordinal);

        int keys = code.IndexOf("private void TheListKeys(", StringComparison.Ordinal);
        int asked = code.IndexOf("if (IsShiftAndF10(e)", StringComparison.Ordinal);
        Assert.True(keys >= 0 && asked > keys && asked < code.IndexOf("private void TakeOffWhatIsLeftOff(", StringComparison.Ordinal));
    }

    // Seen on the test machine, 9 December 2026: opened as the menu key went
    // down, the menu was gone again by the time anybody looked.
    [Fact]
    public void The_menu_key_opens_it_on_its_way_up_and_only_there()
    {
        string code = TheWindowsCode;
        int start = code.IndexOf("private void TheListKeysLetGo(object sender, System.Windows.Input.KeyEventArgs e)", StringComparison.Ordinal);
        Assert.True(start >= 0);
        string body = code[start..code.IndexOf("\n    }\n", start, StringComparison.Ordinal)];

        Assert.Contains("if (e.Key == System.Windows.Input.Key.Apps && OpenWhatThePickedGameOffers(e))", body, StringComparison.Ordinal);
        Assert.Contains("e.Handled = true;", body, StringComparison.Ordinal);

        // And nowhere on the way down.
        int keys = code.IndexOf("private void TheListKeys(", StringComparison.Ordinal);
        string down = code[keys..code.IndexOf("private void TakeOffWhatIsLeftOff(", StringComparison.Ordinal)];
        Assert.DoesNotContain("Key.Apps", down, StringComparison.Ordinal);

        System.Xml.Linq.XElement tree = Assert.Single(Markup("TheListOfGames.xaml").Descendants(Wpf + "TreeView"));
        Assert.Equal("TheListKeysLetGo", (string?)tree.Attribute("KeyUp"));
        Assert.Equal("TheListKeys", (string?)tree.Attribute("KeyDown"));
    }

    [Fact]
    public void The_keys_open_the_menu_of_the_focused_row_under_its_line_and_nothing_for_a_file()
    {
        string code = TheWindowsCode;
        int start = code.IndexOf("private bool OpenWhatThePickedGameOffers(System.Windows.Input.KeyEventArgs e)", StringComparison.Ordinal);
        Assert.True(start >= 0);
        string body = code[start..code.IndexOf("\n    }\n", start, StringComparison.Ordinal)];

        Assert.Contains(
            "        if (e.OriginalSource is not System.Windows.Controls.TreeViewItem picked\n"
            + "            || TheLineWithAMenu(picked) is not { ContextMenu: { } menu } line)\n"
            + "        {\n"
            + "            return false;\n"
            + "        }",
            body,
            StringComparison.Ordinal);

        int target = body.IndexOf("menu.PlacementTarget = line;", StringComparison.Ordinal);
        int under = body.IndexOf("menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;", StringComparison.Ordinal);
        int putBack = body.IndexOf("menu.Closed += PutBackWhereAMenuOpens;", StringComparison.Ordinal);
        int open = body.IndexOf("menu.IsOpen = true;", StringComparison.Ordinal);
        Assert.True(target > 0 && under > target && putBack > under && open > putBack);
        Assert.EndsWith("return true;", body.TrimEnd(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_keys_find_a_games_own_line_and_never_walk_into_the_rows_under_it()
    {
        string code = TheWindowsCode;
        int start = code.IndexOf("private static FrameworkElement? TheLineWithAMenu(DependencyObject row)", StringComparison.Ordinal);
        Assert.True(start >= 0);
        string body = code[start..code.IndexOf("\n    }\n", start, StringComparison.Ordinal)];

        // A row under it is passed over before anything else is asked of it,
        // so a file's line is never found for its game, and a file's own row
        // has no menu to find.
        int skipped = body.IndexOf("if (child is System.Windows.Controls.TreeViewItem)", StringComparison.Ordinal);
        int found = body.IndexOf("if (child is FrameworkElement { ContextMenu: not null } line)", StringComparison.Ordinal);
        int deeper = body.IndexOf("if (TheLineWithAMenu(child) is { } found)", StringComparison.Ordinal);
        Assert.True(skipped > 0 && found > skipped && deeper > found);
        Assert.Contains("continue;", body[skipped..found], StringComparison.Ordinal);
    }

    [Fact]
    public void A_menu_the_keys_opened_opens_at_the_pointer_again_on_the_next_right_click()
    {
        string code = TheWindowsCode;
        int start = code.IndexOf("private void PutBackWhereAMenuOpens(object? sender, RoutedEventArgs e)", StringComparison.Ordinal);
        Assert.True(start >= 0);
        string body = code[start..code.IndexOf("\n    }\n", start, StringComparison.Ordinal)];

        Assert.Contains("menu.Closed -= PutBackWhereAMenuOpens;", body, StringComparison.Ordinal);
        Assert.Contains("menu.ClearValue(System.Windows.Controls.ContextMenu.PlacementProperty);", body, StringComparison.Ordinal);
        Assert.Contains("menu.ClearValue(System.Windows.Controls.ContextMenu.PlacementTargetProperty);", body, StringComparison.Ordinal);
    }

    [Fact]
    public void The_right_click_menu_wears_the_palette_in_both_looks()
    {
        System.Xml.Linq.XDocument look = Markup("Look.xaml");

        System.Xml.Linq.XElement menu = Assert.Single(
            look.Root!.Elements(Wpf + "Style"), each => (string?)each.Attribute("TargetType") == "ContextMenu");
        System.Xml.Linq.XElement item = Assert.Single(
            look.Root!.Elements(Wpf + "Style"), each => (string?)each.Attribute("TargetType") == "MenuItem");

        string Set(System.Xml.Linq.XElement style, string property) =>
            (string)style.Elements(Wpf + "Setter").Single(each => (string?)each.Attribute("Property") == property).Attribute("Value")!;

        Assert.Equal("{DynamicResource Panel}", Set(menu, "Background"));
        Assert.Equal("{DynamicResource Edge}", Set(menu, "BorderBrush"));
        Assert.Equal("{DynamicResource Ink}", Set(menu, "Foreground"));
        Assert.Equal("{StaticResource Face}", Set(menu, "FontFamily"));
        Assert.Equal("{DynamicResource Ink}", Set(item, "Foreground"));

        string template = item.ToString();
        Assert.Contains("Value=\"{DynamicResource Page}\"", template, StringComparison.Ordinal);
        Assert.Contains("Value=\"{DynamicResource Dead}\"", template, StringComparison.Ordinal);
        Assert.Contains("Foreground=\"{DynamicResource Quiet}\"", template, StringComparison.Ordinal);
        Assert.Contains("Text=\"{TemplateBinding InputGestureText}\"", template, StringComparison.Ordinal);
        Assert.Contains("RecognizesAccessKey=\"True\"", template, StringComparison.Ordinal);

        // Nothing in either drawn from the palette once and for ever.
        Assert.DoesNotContain("{StaticResource Panel}", menu.ToString() + template, StringComparison.Ordinal);
        Assert.DoesNotContain("{StaticResource Ink}", menu.ToString() + template, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------- helpers

    private static GameFolder AGame(string name, string path = @"C:\games\somewhere")
    {
        ListedFile setup = new($"setup_{name}.exe", 1000);
        ListedFile part = new($"setup_{name}-1.bin", 2000);

        return new GameFolder(path, GameKind.GogInstaller, name, name, setup, [setup, part], [], null);
    }

    private static MakeADisc TheScreen(IBuildDiscs? builder = null) =>
        new(new TheMachine(
            new NoEncoding(),
            builder ?? new ABuilderThatDoesNothing(),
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
        public string AsAutorunWillSeeIt(string text) => text;
    }

    private sealed class ABuilderThatDoesNothing : IBuildDiscs
    {
        public Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct) =>
            Task.FromResult<Outcome<BuiltDiscs>>(new BuiltDiscs([]));
    }

    /// <summary>A build that does not finish until it is let go.</summary>
    private sealed class ABuilderThatWaits : IBuildDiscs
    {
        internal TaskCompletionSource Started { get; } = new();

        internal TaskCompletionSource LetGo { get; } = new();

        public async Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct)
        {
            Started.TrySetResult();
            await LetGo.Task;
            return new BuiltDiscs([]);
        }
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
        // The games these tests put on the list are there, as a game on a
        // list is. Since 21 December 2026 one that is not there is taken off
        // it when a disc or a preview is asked for.
        public bool FolderExists(string path) => path.StartsWith(@"C:\games\", StringComparison.OrdinalIgnoreCase);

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
