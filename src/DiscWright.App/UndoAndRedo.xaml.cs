using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// Undo and Redo over the list of games, and Ctrl+Z and Ctrl+Y anywhere in
/// the window they are in.
/// </summary>
/// <remarks>
/// It decides nothing: what a step is and what is put back are
/// <c>Areas/UndoOnTheList</c>'s, through the screen it sits on. This presses
/// them, and has the window pick the row that is to be looked at.
/// </remarks>
public partial class UndoAndRedo : UserControl
{
    private Window? _window;

    public UndoAndRedo()
    {
        InitializeComponent();

        Loaded += (_, _) =>
        {
            _window = Window.GetWindow(this);

            if (_window is not null)
            {
                _window.KeyDown += TheKeys;
            }
        };

        Unloaded += (_, _) =>
        {
            if (_window is not null)
            {
                _window.KeyDown -= TheKeys;
                _window = null;
            }
        };
    }

    private void TakeItBack(object sender, RoutedEventArgs e) => LookAt((DataContext as MakeADisc)?.Undo.Undo());

    private void DoItAgain(object sender, RoutedEventArgs e) => LookAt((DataContext as MakeADisc)?.Undo.Redo());

    /// <summary>
    /// Ctrl+Z and Ctrl+Y, wherever in the window the focus is, except in a
    /// box that is typed into: there they are the box's own, and one with
    /// nothing typed to take back must not take a game back instead.
    /// </summary>
    private void TheKeys(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control || e.OriginalSource is TextBoxBase || DataContext is not MakeADisc screen)
        {
            return;
        }

        if (e.Key == Key.Z)
        {
            LookAt(screen.Undo.Undo());
            e.Handled = true;
        }
        else if (e.Key == Key.Y)
        {
            LookAt(screen.Undo.Redo());
            e.Handled = true;
        }
    }

    private void LookAt(AThingOnTheDisc? row) => (_window as MainWindow)?.TheListOfGames.KeepPicked(row);
}
