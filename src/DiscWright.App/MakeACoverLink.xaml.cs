using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

using DiscWright.Core;

namespace DiscWright.App;

/// <summary>
/// The link to the cover maker on DiscWright's site.
/// </summary>
public partial class MakeACoverLink : UserControl
{
    public MakeACoverLink() => InitializeComponent();

    /// <summary>
    /// Opens the page. A browser that will not open is not worth losing the
    /// address over, so it is said instead.
    /// </summary>
    private void MakeACover(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(WhereCoversAreMade.Page) { UseShellExecute = true });
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(
                Window.GetWindow(this)!,
                "No browser would open. The page is:" + Environment.NewLine + Environment.NewLine + WhereCoversAreMade.Page,
                "DiscWright",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
