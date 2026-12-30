using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The line that says what is new, once, after an update.
/// </summary>
/// <remarks>
/// Whether it is said and in which words is <see cref="TheNewsSaidOnce"/>'s. This
/// shows it, opens its page and passes the cross on.
/// </remarks>
public partial class TheNewsLine : UserControl
{
    public TheNewsLine() => InitializeComponent();

    /// <summary>What is new. Handed over as the program starts.</summary>
    internal void Say(TheNewsSaidOnce news)
    {
        TheNews.DataContext = news;
        TheNews.Visibility = Shown(news);
        news.PropertyChanged += (_, _) => TheNews.Visibility = Shown(news);
    }

    private TheNewsSaidOnce News => (TheNewsSaidOnce)TheNews.DataContext;

    private static Visibility Shown(TheNewsSaidOnce news) => news.IsShown ? Visibility.Visible : Visibility.Collapsed;

    private void PutTheNewsAside(object sender, RoutedEventArgs e) => News.PutAside();

    /// <summary>
    /// Opens this version's page. A browser that will not open is not worth
    /// losing the address over, so it is said instead.
    /// </summary>
    private void SeeEverythingNew(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(News.Page) { UseShellExecute = true });
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(
                Window.GetWindow(this)!,
                "No browser would open. The page is:" + Environment.NewLine + Environment.NewLine + News.Page,
                "DiscWright",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
