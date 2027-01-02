using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;

using DiscWright.Core;
using DiscWright.Machine;

namespace DiscWright.LinuxApp;

/// <summary>
/// Any colour at all, for the backdrop and for the menu's letters. In place
/// of WindowsColourDialog in the Windows app: same start, same answer, same
/// sixteen colours kept from one run to the next.
/// </summary>
/// <remarks>
/// What it gives back is a colour <see cref="SolidColour"/> wrote, so the box
/// and the disc only ever get six hex figures.
/// </remarks>
public partial class AnyColour : Window
{
    /// <summary>The sixteen, for as long as the program runs.</summary>
    private static IReadOnlyList<int> _sixteen = TheColoursSomebodyKept.NoneYet;

    private static ANoteOfTheColoursKept? _note;

    /// <summary>While this window changes its own box or row, which is nobody choosing.</summary>
    private bool _byItself;

    private AnyColour(string? startingAt)
    {
        InitializeComponent();
        DataContext = this;

        TheSpectrum.ColorChanged += (_, _) => ShowTheColour();
        ShowTheRow();

        // White when the box holds no colour, as Windows begins with black:
        // on black the slider is at its end and every colour looks the same.
        TheSpectrum.Color = Color.TryParse(SolidColour.Tidied(startingAt), out Color colour) ? colour : Colors.White;
        ShowTheColour();
    }

    /// <summary>Says where the sixteen are written down, and puts what was written there last time back in the row.</summary>
    internal static void TheyAreKeptIn(ANoteOfTheColoursKept note)
    {
        _note = note;
        _sixteen = note.Recalled();
    }

    /// <summary>Shows it over the window given, and says the colour chosen, or nothing when it was cancelled.</summary>
    internal static Task<string?> Ask(Window owner, string? startingAt) => new AnyColour(startingAt).ShowDialog<string?>(owner);

    private string Chosen => SolidColour.Tidied($"{TheSpectrum.Color.R:X2}{TheSpectrum.Color.G:X2}{TheSpectrum.Color.B:X2}")!;

    private void ShowTheColour()
    {
        TheColourItself.Background = new SolidColorBrush(TheSpectrum.Color);

        // Not while somebody is typing that very colour.
        if (SolidColour.Tidied(InFigures.Text) != Chosen)
        {
            _byItself = true;
            InFigures.Text = Chosen;
            _byItself = false;
        }
    }

    private void TypedInFigures(object? sender, TextChangedEventArgs e)
    {
        if (!_byItself && Color.TryParse(SolidColour.Tidied(InFigures.Text), out Color typed))
        {
            TheSpectrum.Color = typed;
        }
    }

    private void TookOneThatWasKept(object? sender, SelectionChangedEventArgs e)
    {
        if (!_byItself && TheRow.SelectedItem is string kept && Color.TryParse(kept, out Color colour))
        {
            TheSpectrum.Color = colour;
        }
    }

    /// <summary>In the place pressed last, or else the first one still white, or else the first.</summary>
    private void KeepIt(object? sender, RoutedEventArgs e)
    {
        int at = TheRow.SelectedIndex >= 0 ? TheRow.SelectedIndex : Math.Max(0, _sixteen.ToList().IndexOf(TheColoursSomebodyKept.White));

        _sixteen = [.. _sixteen.Select((each, place) => place == at ? SolidColour.ToWindows(Chosen) : each)];

        // At once: a colour kept and the window then cancelled is still a
        // colour somebody kept.
        _note?.Keep(_sixteen);
        ShowTheRow();
    }

    private void ShowTheRow()
    {
        _byItself = true;
        TheRow.ItemsSource = _sixteen.Select(SolidColour.FromWindows).ToList();
        TheRow.SelectedIndex = -1;
        _byItself = false;
    }

    private void UseIt(object? sender, RoutedEventArgs e) => Close(Chosen);

    private void NoneOfThem(object? sender, RoutedEventArgs e) => Close();
}
