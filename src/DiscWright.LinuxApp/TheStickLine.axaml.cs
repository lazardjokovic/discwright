using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

using DiscWright.Core;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// The line that copies the disc to a USB stick. What it knows is
/// <see cref="CopyingToAStick"/>'s, which the program hands it as it starts.
/// </summary>
public partial class TheStickLine : UserControl
{
    private bool _closing;

    public TheStickLine() => InitializeComponent();

    internal void Offer(CopyingToAStick copying)
    {
        TheStick.DataContext = copying;
        TheStick.IsVisible = true;
        TheWindow.Closing += AskBeforeItCloses;
    }

    private CopyingToAStick Copying => (CopyingToAStick)TheStick.DataContext!;

    private MakeADisc Screen => (MakeADisc)DataContext!;

    /// <summary>
    /// The window this stands in, looked for by what holds what. It is asked
    /// for before the window is on the screen, and Avalonia's own way knows
    /// none until then.
    /// </summary>
    private Window TheWindow => this.FindLogicalAncestorOfType<Window>()!;

    private async void AskBeforeItCloses(object? sender, WindowClosingEventArgs closing)
    {
        if (closing.Cancel || Copying.BeforeLeavingIt() is not AQuestion asked)
        {
            return;
        }

        // Before the question, which is answered long after this returns.
        closing.Cancel = true;

        if (!await WorthAsking.Ask(TheWindow, asked))
        {
            _closing = true;
            Copying.StopTheCopy();
        }
    }

    private async void CopyIt(object? sender, RoutedEventArgs e)
    {
        // A set goes on whole, because its menu finds the rest beside it.
        IReadOnlyList<string> images = Screen.Burning.TheSetToBurn;

        if (images.Count < 2)
        {
            if (await WhichImage() is not string one)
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
            await SayingSo.Explain(TheWindow, refusal);
        }
    }

    private void StopTheCopy(object? sender, RoutedEventArgs e) => Copying.StopTheCopy();

    private async Task<string?> WhichImage()
    {
        IReadOnlyList<string> images = Screen.Burning.TheImages;

        return images.Count == 1
            ? images[0]
            : await PickOne.From(
                TheWindow,
                "Which disc?",
                "The output folder holds more than one image, and a stick holds one disc.",
                images,
                image => Path.GetFileNameWithoutExtension(image));
    }

    private Task<Stick?> WhichStick(IReadOnlyList<Stick> sticks) =>
        PickOne.From(
            TheWindow,
            "Copy to which one?",
            "What is on it stays, and nothing there is written over.",
            sticks,
            stick => stick.InWords,
            pickTheFirst: false);
}
