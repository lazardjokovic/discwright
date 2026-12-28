using System.Windows;
using System.Windows.Controls;

using DiscWright.ViewModels;

using Microsoft.Win32;

namespace DiscWright.App;

/// <summary>
/// The right side of the window: what the disc is called, its size, which
/// drive, where it is saved, and More options.
/// </summary>
/// <remarks>
/// <para>
/// Its own file so that MainWindow gets smaller, the second panel of the split
/// agreed on 17 December 2026. What it shows is the screen's, and the areas'
/// <c>TheDrives</c>, <c>ThePlan</c> and <c>TheBlanksOwned</c> through it.
/// </para>
/// <para>
/// Every method here is what it is in the window: ask the person or the
/// operating system something, and hand the answer over. What is right is
/// decided where a test can ask it.
/// </para>
/// </remarks>
public partial class TheDiscItself : UserControl
{
    public TheDiscItself() => InitializeComponent();

    private MakeADisc Screen => (MakeADisc)DataContext;

    private Window TheWindow => Window.GetWindow(this)!;

    /// <summary>The window of artwork, music and extras, which the page a menu is arranged on may ask for too.</summary>
    internal void WhatElseGoesOnIt(object sender, RoutedEventArgs e) =>
        new WhatElseGoesOnIt(Screen) { Owner = TheWindow }.ShowDialog();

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
    internal void ChooseWhereItGoes(object sender, RoutedEventArgs e)
    {
        OpenFolderDialog asking = new() { Title = "Where should the discs go?" };

        if (asking.ShowDialog(TheWindow) == true)
        {
            Screen.OutputFolder = asking.FolderName;
        }
    }

    /// <summary>One of the lines that can be hidden was hidden, by its small cross.</summary>
    private void PutTheNoticeAside(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string which })
        {
            Screen.Notices.PutAside(which);
        }
    }
}
