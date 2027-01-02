using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// One step of the short guide, and its buttons. What it says is
/// <see cref="TheShortGuide"/>'s, and where it stands is
/// <see cref="TheGuideOnTheWindow"/>'s.
/// </summary>
public partial class TheGuideBubble : UserControl
{
    private readonly TheShortGuide _guide;

    public TheGuideBubble(TheShortGuide guide)
    {
        _guide = guide;
        InitializeComponent();
        TheStep.DataContext = guide;
        Loaded += (_, _) => ReadTheStepOut();
    }

    /// <summary>
    /// Takes the keyboard and has a screen reader say the step. The bubble
    /// itself and not its button, which would only say "Next". When it has
    /// the keyboard already, its name changing is what is said.
    /// </summary>
    internal void ReadTheStepOut()
    {
        AutomationProperties.SetName(this, _guide.ReadOut);
        Focus();
    }

    /// <summary>Enter on the bubble goes on, as its button does.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.Enter && ReferenceEquals(e.Source, this))
        {
            e.Handled = true;
            _guide.GoOn();
        }
    }

    private void GoOn(object? sender, RoutedEventArgs e) => _guide.GoOn();

    private void GoBack(object? sender, RoutedEventArgs e) => _guide.GoBack();

    private void Leave(object? sender, RoutedEventArgs e) => _guide.Close();
}
