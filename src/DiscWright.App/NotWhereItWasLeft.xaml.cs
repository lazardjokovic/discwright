using System.Windows;
using System.Windows.Controls;

using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// What a project opened again named that did not come back, under the list.
/// </summary>
/// <remarks>
/// Its own file so that MainWindow does not grow. It reads the screen it sits
/// on through the window's DataContext, the same as the line did when it was
/// written straight into the window.
/// </remarks>
public partial class NotWhereItWasLeft : UserControl
{
    public NotWhereItWasLeft() => InitializeComponent();

    /// <summary>
    /// Hides the line until it says something else, as the window's other
    /// amber lines do. Its own copy, because a control's markup can only call
    /// into its own code.
    /// </summary>
    private void PutTheNoticeAside(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string which } && DataContext is MakeADisc screen)
        {
            screen.Notices.PutAside(which);
        }
    }
}
