using System.Windows.Controls;

using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The tick that has DiscWright look for a newer version as it opens.
/// </summary>
public partial class TheVersionTick : UserControl
{
    public TheVersionTick() => InitializeComponent();

    /// <summary>What it turns on and off. Handed over as the program starts.</summary>
    internal void Offer(ToldOfANewVersion told) => TheTick.DataContext = told;
}
