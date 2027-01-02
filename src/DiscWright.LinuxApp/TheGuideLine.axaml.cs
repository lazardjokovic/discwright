using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>The line that offers the short guide, once. Whether and in which words is <see cref="TheShortGuide"/>'s.</summary>
public partial class TheGuideLine : UserControl
{
    public TheGuideLine() => InitializeComponent();

    /// <summary>What it offers. Handed over as the program starts.</summary>
    internal void Offer(TheShortGuide guide)
    {
        TheOffer.DataContext = guide;
        TheOffer.IsVisible = guide.IsOffered;
        guide.PropertyChanged += (_, _) => TheOffer.IsVisible = guide.IsOffered;
    }

    private TheShortGuide Guide => (TheShortGuide)TheOffer.DataContext!;

    private void ShowMe(object? sender, RoutedEventArgs e) => Guide.Open();

    private void NoThankYou(object? sender, RoutedEventArgs e) => Guide.NoThankYou();
}
