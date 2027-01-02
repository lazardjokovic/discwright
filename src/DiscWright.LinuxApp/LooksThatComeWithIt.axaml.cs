using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;

using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>A look as a row shows it.</summary>
public sealed record ALookAsARow(ALookThatComesWithIt Look, IImage Picture)
{
    public string Name => Look.Name;

    public string InWords => Look.InWords;
}

/// <summary>
/// Which of the looks DiscWright comes with, shown rather than named, and
/// whether all of it or only its border. The twin of LooksThatComeWithIt in
/// the Windows app, which says why nothing is chosen for anybody.
/// </summary>
public partial class LooksThatComeWithIt : Window
{
    private LooksThatComeWithIt(Window owner)
    {
        Looks = [.. TheLooksThatComeWithIt.All.Select(each => new ALookAsARow(each, PictureOf(each)))];

        InitializeComponent();
        DataContext = this;

        TheList.SelectedIndex = -1;
        TheButton.IsEnabled = TheBorderButton.IsEnabled = false;
        OnThisScreen.NoLargerThanTheScreen(this, owner);
    }

    public IReadOnlyList<ALookAsARow> Looks { get; }

    /// <summary>
    /// Asks, and answers with the look chosen and whether only its border
    /// was wanted, or nothing when nobody chose.
    /// </summary>
    internal static async Task<(ALookThatComesWithIt Look, bool OnlyItsBorder)?> Ask(Window owner)
    {
        // Written down like every other question the program asks.
        WorthAsking.Log.Write("Asked: Looks that come with DiscWright");

        (ALookThatComesWithIt Look, bool OnlyItsBorder)? answer =
            await new LooksThatComeWithIt(owner).ShowDialog<(ALookThatComesWithIt, bool)?>(owner);

        WorthAsking.Log.Write(answer is (ALookThatComesWithIt taken, bool border)
            ? "Answered: " + taken.Name + (border ? ", only its border" : string.Empty)
            : "Answered: none of them");

        return answer;
    }

    private static Bitmap PictureOf(ALookThatComesWithIt look)
    {
        using Stream from = look.ThePicture();

        return new Bitmap(from);
    }

    private void UseAllOfIt(object? sender, RoutedEventArgs e) => Take(onlyItsBorder: false);

    private void UseOnlyItsBorder(object? sender, RoutedEventArgs e) => Take(onlyItsBorder: true);

    private void Take(bool onlyItsBorder)
    {
        // A double click on the empty part of the list chooses nothing.
        if (TheList.SelectedItem is ALookAsARow row)
        {
            Close((row.Look, onlyItsBorder));
        }
    }

    private void NoneOfThem(object? sender, RoutedEventArgs e) => Close();

    /// <summary>Lets the two buttons through once there is a look to use.</summary>
    private void SomethingWasChosen(object? sender, SelectionChangedEventArgs e)
    {
        // Heard while the window is still being made, before its buttons are there.
        TheButton?.IsEnabled = TheList.SelectedIndex >= 0;
        TheBorderButton?.IsEnabled = TheList.SelectedIndex >= 0;
    }
}
