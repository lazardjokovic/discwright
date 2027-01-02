using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// Undo and Redo over the list of games, and Ctrl+Z and Ctrl+Y anywhere on
/// the window but in a box somebody types in.
/// </summary>
public partial class UndoAndRedo : UserControl
{
    private TopLevel? _window;

    public UndoAndRedo() => InitializeComponent();

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _window = TopLevel.GetTopLevel(this);
        _window?.KeyDown += TheKeys;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _window?.KeyDown -= TheKeys;
        _window = null;

        base.OnDetachedFromVisualTree(e);
    }

    private void TakeItBack(object? sender, RoutedEventArgs e) => LookAt((DataContext as MakeADisc)?.Undo.Undo());

    private void DoItAgain(object? sender, RoutedEventArgs e) => LookAt((DataContext as MakeADisc)?.Undo.Redo());

    private void TheKeys(object? sender, KeyEventArgs e)
    {
        // A box somebody types in has an undo of its own.
        if (e.KeyModifiers != KeyModifiers.Control || e.Source is TextBox || DataContext is not MakeADisc screen)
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

    /// <summary>The row that was changed is picked and brought into view, so that it is seen what was undone.</summary>
    private void LookAt(AThingOnTheDisc? row) => this.FindAncestorOfType<TheListOfGames>()?.KeepPicked(row);
}
