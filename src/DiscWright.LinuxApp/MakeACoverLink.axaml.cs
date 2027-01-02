using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.Core;

namespace DiscWright.LinuxApp;

/// <summary>The link to the cover maker on DiscWright's site.</summary>
public partial class MakeACoverLink : UserControl
{
    public MakeACoverLink() => InitializeComponent();

    /// <summary>What opens things. The window's, handed over as it opens.</summary>
    internal IAskTheDesktop Desktop { get; set; } = null!;

    private async void MakeACover(object? sender, RoutedEventArgs e) =>
        await APageInTheBrowser.Open(this, Desktop, WhereCoversAreMade.Page);
}
