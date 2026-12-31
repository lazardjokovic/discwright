using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// One step of the short guide, and its buttons.
/// </summary>
/// <remarks>
/// What it says is <see cref="TheShortGuide"/>'s, and where it stands is
/// <see cref="TheGuideOnTheWindow"/>'s.
/// </remarks>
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
    /// itself and not its button, which would only say "Next".
    /// </summary>
    internal void ReadTheStepOut()
    {
        AutomationProperties.SetName(this, _guide.ReadOut);

        // Already there, the keyboard has not moved and nothing would be
        // read, so the change is said.
        if (IsKeyboardFocused || !Focus())
        {
            UIElementAutomationPeer.CreatePeerForElement(this)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }

    /// <summary>Enter on the bubble goes on, as its button does.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.Enter && ReferenceEquals(e.OriginalSource, this))
        {
            e.Handled = true;
            _guide.GoOn();
        }
    }

    private void GoOn(object sender, RoutedEventArgs e) => _guide.GoOn();

    private void GoBack(object sender, RoutedEventArgs e) => _guide.GoBack();

    private void Leave(object sender, RoutedEventArgs e) => _guide.Close();
}
