using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>The line that says what is new, once, after an update. Whether and in which words is <see cref="TheNewsSaidOnce"/>'s.</summary>
public partial class TheNewsLine : UserControl
{
    public TheNewsLine() => InitializeComponent();

    /// <summary>What opens its page. The window's, handed over as it opens.</summary>
    internal IAskTheDesktop Desktop { get; set; } = null!;

    /// <summary>What is new. Handed over as the program starts.</summary>
    internal void Say(TheNewsSaidOnce news)
    {
        TheNews.DataContext = news;
        TheNews.IsVisible = news.IsShown;
        news.PropertyChanged += (_, _) => TheNews.IsVisible = news.IsShown;
    }

    private TheNewsSaidOnce News => (TheNewsSaidOnce)TheNews.DataContext!;

    private void PutTheNewsAside(object? sender, RoutedEventArgs e) => News.PutAside();

    private async void SeeEverythingNew(object? sender, RoutedEventArgs e) =>
        await APageInTheBrowser.Open(this, Desktop, News.Page);
}
