using System.Windows;
using System.Windows.Controls;

using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The line that offers the short guide, once.
/// </summary>
/// <remarks>
/// Whether it is offered and in which words is <see cref="TheShortGuide"/>'s.
/// This shows it and passes the answer on.
/// </remarks>
public partial class TheGuideLine : UserControl
{
    public TheGuideLine() => InitializeComponent();

    /// <summary>What it offers. Handed over as the program starts.</summary>
    internal void Offer(TheShortGuide guide)
    {
        TheOffer.DataContext = guide;
        TheOffer.Visibility = Shown(guide);
        guide.PropertyChanged += (_, _) => TheOffer.Visibility = Shown(guide);
    }

    private TheShortGuide Guide => (TheShortGuide)TheOffer.DataContext;

    private static Visibility Shown(TheShortGuide guide) => guide.IsOffered ? Visibility.Visible : Visibility.Collapsed;

    private void ShowMe(object sender, RoutedEventArgs e) => Guide.Open();

    private void NoThankYou(object sender, RoutedEventArgs e) => Guide.NoThankYou();
}
