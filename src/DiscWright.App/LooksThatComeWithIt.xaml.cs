using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// Which of the looks DiscWright comes with, shown rather than named, and
/// whether all of it or only its border.
/// </summary>
/// <remarks>
/// It decides nothing. What is chosen goes back to the window that asked,
/// which hands it to <see cref="KeepingALook"/>, and closing it without
/// choosing changes nothing.
/// </remarks>
public partial class LooksThatComeWithIt : Window
{
    /// <summary>A look as a row shows it.</summary>
    public sealed record ARow(ALookThatComesWithIt Look, ImageSource Picture)
    {
        public string Name => Look.Name;

        public string InWords => Look.InWords;
    }

    private LooksThatComeWithIt()
    {
        Looks = [.. TheLooksThatComeWithIt.All.Select(each => new ARow(each, PictureOf(each)))];

        InitializeComponent();
        DataContext = this;

        // Nothing is chosen for anybody: a look replaces the background, the
        // colours and everything arranged, so Enter on a window just opened
        // must not put one on.
        TheList.SelectedIndex = -1;
        SomethingWasChosen(this, null);
    }

    public IReadOnlyList<ARow> Looks { get; }

    private ALookThatComesWithIt? Chosen { get; set; }

    private bool OnlyItsBorder { get; set; }

    /// <summary>
    /// Asks, and answers with the look chosen and whether only its border
    /// was wanted, or nothing when nobody chose.
    /// </summary>
    internal static (ALookThatComesWithIt Look, bool OnlyItsBorder)? Ask(Window owner)
    {
        LooksThatComeWithIt asking = new() { Owner = owner };

        // Written down like every other question the program asks.
        WorthAsking.Log.Write("Asked: Looks that come with DiscWright");

        (ALookThatComesWithIt, bool)? answer = asking.ShowDialog() == true && asking.Chosen is ALookThatComesWithIt look
            ? (look, asking.OnlyItsBorder)
            : null;

        WorthAsking.Log.Write(answer is (ALookThatComesWithIt taken, bool border)
            ? "Answered: " + taken.Name + (border ? ", only its border" : string.Empty)
            : "Answered: none of them");

        return answer;
    }

    // Read whole before the stream is let go, so the row holds a picture and
    // not a file that is open for as long as the window is.
    private static BitmapImage PictureOf(ALookThatComesWithIt look)
    {
        using Stream from = look.ThePicture();

        BitmapImage picture = new();

        picture.BeginInit();
        picture.CacheOption = BitmapCacheOption.OnLoad;
        picture.StreamSource = from;
        picture.EndInit();
        picture.Freeze();

        return picture;
    }

    private void UseAllOfIt(object sender, RoutedEventArgs e) => Take(onlyItsBorder: false);

    private void UseOnlyItsBorder(object sender, RoutedEventArgs e) => Take(onlyItsBorder: true);

    private void Take(bool onlyItsBorder)
    {
        Chosen = (TheList.SelectedItem as ARow)?.Look;
        OnlyItsBorder = onlyItsBorder;

        // A double click on the empty part of the list chooses nothing.
        if (Chosen is not null)
        {
            DialogResult = true;
        }
    }

    private void NoneOfThem(object sender, RoutedEventArgs e) => DialogResult = false;

    /// <summary>Lets the two buttons through once there is a look to use.</summary>
    private void SomethingWasChosen(object sender, System.Windows.Controls.SelectionChangedEventArgs? e)
    {
        TheButton.IsEnabled = TheList.SelectedIndex >= 0;
        TheBorderButton.IsEnabled = TheList.SelectedIndex >= 0;
    }
}
