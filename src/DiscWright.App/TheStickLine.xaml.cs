using System.Windows;
using System.Windows.Controls;

using DiscWright.Core;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The button that copies the disc to a USB stick, and what came of it.
/// </summary>
/// <remarks>
/// It asks which disc and which stick, and hands the answers over. Everything
/// else is <see cref="CopyingToAStick"/>'s.
/// </remarks>
public partial class TheStickLine : UserControl
{
    private bool _closing;

    public TheStickLine() => InitializeComponent();

    /// <summary>The copying it offers. Handed over as the program starts.</summary>
    internal void Offer(CopyingToAStick copying)
    {
        TheStick.DataContext = copying;
        TheStick.Visibility = Visibility.Visible;
        TheWindow.Closing += AskBeforeItCloses;
    }

    private CopyingToAStick Copying => (CopyingToAStick)TheStick.DataContext;

    private MakeADisc Screen => (MakeADisc)DataContext;

    private Window TheWindow => Window.GetWindow(this)!;

    /// <summary>
    /// Closing waits for a running copy to stop and tidy up, once somebody
    /// has said that is what they want.
    /// </summary>
    private void AskBeforeItCloses(object? sender, System.ComponentModel.CancelEventArgs closing)
    {
        if (closing.Cancel || Copying.BeforeLeavingIt() is not AQuestion asked)
        {
            return;
        }

        closing.Cancel = true;

        if (!WorthAsking.Ask(TheWindow, asked))
        {
            _closing = true;
            Copying.StopTheCopy();
        }
    }

    private async void CopyIt(object sender, RoutedEventArgs e)
    {
        // A set goes on whole, because its menu finds the rest beside it.
        IReadOnlyList<string> images = Screen.Burning.TheSetToBurn;

        if (images.Count < 2)
        {
            if (WhichImage() is not string one)
            {
                return;
            }

            images = [one];
        }

        await Copying.CopyIt(images, WhichStick);

        if (_closing)
        {
            TheWindow.Close();
            return;
        }

        if (Screen.Work.ItWentWrong is Refusal refusal)
        {
            ABoxThatSaysWhyNot.Show(TheWindow, refusal);
        }
    }

    private void StopTheCopy(object sender, RoutedEventArgs e) => Copying.StopTheCopy();

    private string? WhichImage()
    {
        IReadOnlyList<string> images = Screen.Burning.TheImages;

        return images.Count == 1
            ? images[0]
            : PickOne.From(
                TheWindow,
                "Which disc?",
                "The output folder holds more than one image, and a stick holds one disc.",
                images,
                System.IO.Path.GetFileNameWithoutExtension!);
    }

    private Task<Stick?> WhichStick(IReadOnlyList<Stick> sticks) =>
        Task.FromResult(PickOne.From(
            TheWindow,
            "Copy to which one?",
            "What is on it stays, and nothing there is written over.",
            sticks,
            stick => stick.InWords,
            pickTheFirst: false));
}
