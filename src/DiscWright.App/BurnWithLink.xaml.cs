using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

using DiscWright.Core;
using DiscWright.Platform;
using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// The link that hands an image to a burning program of somebody's own.
/// </summary>
/// <remarks>
/// It asks which image when the folder holds several, and Windows asks which
/// program. What that program does with it is that program's business, so
/// nothing here is marked as burned.
/// </remarks>
public partial class BurnWithLink : UserControl
{
    public BurnWithLink() => InitializeComponent();

    private async void BurnWithAnother(object sender, RoutedEventArgs e)
    {
        Window window = Window.GetWindow(this)!;
        IReadOnlyList<string> images = ((MakeADisc)DataContext).Burning.TheImages;

        string? image = images.Count == 1
            ? images[0]
            : PickOne.From(
                window,
                "Which disc?",
                "The output folder holds more than one image. Hand them over one at a time, in order.",
                images,
                System.IO.Path.GetFileNameWithoutExtension!);

        if (image is not null
            && await OpeningWith.AProgramOfTheirs(new WindowInteropHelper(window).Handle, image) is string wrong)
        {
            ABoxThatSaysWhyNot.Show(window, Refusals.SomethingNobodyExpected("asking which program to burn with", wrong));
        }
    }
}
