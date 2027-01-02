using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// The right side of the window: what the disc is called, its size, which
/// drive, where it is saved, and More options. What it shows is the screen's,
/// and the areas' <c>TheDrives</c>, <c>ThePlan</c> and <c>TheBlanksOwned</c>
/// through it.
/// </summary>
public partial class TheDiscItself : UserControl
{
    public TheDiscItself() => InitializeComponent();

    /// <summary>What asks for a folder. The window's, handed over as it opens.</summary>
    internal IAskTheDesktop Desktop { get; set; } = null!;

    private MakeADisc Screen => (MakeADisc)DataContext!;

    private Window TheWindow => (Window)TopLevel.GetTopLevel(this)!;

    /// <summary>The window of artwork, music and extras, which the page a menu is arranged on may ask for too.</summary>
    internal Task OpenArtwork() => new WhatElseGoesOnIt(Screen, Desktop, TheWindow).ShowDialog(TheWindow);

    private async void WhatElseGoesOnIt(object? sender, RoutedEventArgs e) => await OpenArtwork();

    /// <summary>
    /// Puts the cursor in the name and selects what is there, so that typing
    /// replaces it. FocusField is what every remedy about a name asks for.
    /// </summary>
    internal void PutTheCursorOnTheName()
    {
        TheName.Focus();
        TheName.SelectAll();
    }

    /// <summary>Asks for the folder the discs go in, for Browse and for a way out of a refusal about it.</summary>
    internal async void ChooseWhereItGoes(object? sender, RoutedEventArgs e)
    {
        if (await Desktop.ForAFolder(TheWindow, "Where should the discs go?") is string folder)
        {
            Screen.OutputFolder = folder;
        }
    }

    /// <summary>One of the lines that can be hidden was hidden, by its small cross.</summary>
    private void PutTheNoticeAside(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string which })
        {
            Screen.Notices.PutAside(which);
        }
    }
}
