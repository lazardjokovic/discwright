using System.Windows;
using System.Windows.Controls;

using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The link that opens the short guide.
/// </summary>
public partial class TheGuideLink : UserControl
{
    public TheGuideLink() => InitializeComponent();

    /// <summary>What it opens. Handed over as the program starts.</summary>
    internal TheShortGuide? Guide { get; set; }

    private void ShowMeRound(object sender, RoutedEventArgs e) => Guide?.Open();
}
