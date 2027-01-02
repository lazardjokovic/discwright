using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

using DiscWright.Core;
using DiscWright.Platform;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.App;

/// <summary>
/// The foot of the window: what will be made, anything worth saying about it,
/// and the buttons that erase, burn, stop and build.
/// </summary>
/// <remarks>
/// <para>
/// Its own file so that MainWindow gets smaller, the first panel of the split
/// agreed on 17 December 2026. It presses the areas <c>ThePlan</c>,
/// <c>BuildingTheDisc</c>, <c>BurningADisc</c> and <c>ErasingADisc</c> through
/// the screen it sits on.
/// </para>
/// <para>
/// Every method here is what it is in the window: ask the person or the
/// operating system something, and hand the answer over. What is right is
/// decided where a test can ask it.
/// </para>
/// </remarks>
public partial class TheFoot : UserControl
{
    public TheFoot()
    {
        InitializeComponent();
        TheStickLine.ACopyIsOver += (_, _) => CloseIfThatWasAsked();
    }

    /// <summary>
    /// A way out was taken that is about where the discs go. The box and its
    /// picker are the window's.
    /// </summary>
    internal event EventHandler? WantsAFolder;

    /// <summary>
    /// A way out was taken that is about the name. The box it is typed in is
    /// the window's.
    /// </summary>
    internal event EventHandler? WantsAName;

    /// <summary>What shuts a drive's tray, handed over by the window as it is made.</summary>
    internal IWorkTheTray? Tray { get; set; }

    /// <summary>Copying to a USB stick, for the line that offers it.</summary>
    internal CopyingToAStick Stick { set => TheStickLine.Offer(value); }

    /// <summary>What knows that somebody closed the window during a run, handed over as the program starts.</summary>
    internal ClosingDuringARun? Leaving { get; set; }

    private MakeADisc Screen => (MakeADisc)DataContext;

    private Window TheWindow => Window.GetWindow(this)!;

    /// <summary>
    /// Erases a disc and nothing else.
    /// </summary>
    /// <remarks>
    /// Its own button rather than something only reachable half way through a
    /// burn. Everything it can go wrong with is a refusal with a sentence,
    /// never an exception shown raw, which is what an error box full of
    /// machine words reads as.
    /// </remarks>
    private async void EraseADisc(object sender, RoutedEventArgs e)
    {
        await Erase();
        CloseIfThatWasAsked();
    }

    private async Task Erase()
    {
        try
        {
            await Screen.Erasing.EraseADisc(WhichToErase);
        }
        catch (Exception wrong)
        {
            // A sentence, never the exception's own words on their own. Raw
            // machine text in a box with a red cross reads as the program
            // falling over, and that is how "Attempt has been made to use a
            // COM object that does not have a backing class factory" reached
            // the owner. The refusal says what was happening and that nothing is
            // lost, and still carries what Windows said.
            Explain(Refusals.SomethingNobodyExpected("erasing the disc", wrong.Message));
            return;
        }

        if (Screen.Work.ItWentWrong is Refusal refusal)
        {
            Explain(refusal);
        }
    }

    /// <summary>
    /// Does whatever the refusal on the window says would put it right.
    /// </summary>
    /// <remarks>
    /// Which remedies are worth offering is the screen's judgement, handed
    /// over as a kind this window knows how to carry out. Anything else is
    /// not offered at all, so there is nothing here that can be pressed and
    /// do nothing.
    /// </remarks>
    private void TakeTheWayOut(object sender, RoutedEventArgs e)
    {
        switch (Screen.TheWayOut)
        {
            case RemedyKind.PickFolder:
                WantsAFolder?.Invoke(this, EventArgs.Empty);
                break;

            case RemedyKind.FocusField:
                WantsAName?.Invoke(this, EventArgs.Empty);
                break;

            case RemedyKind.ChangeMedium:
                Screen.UseTheLargerDisc();
                break;
        }
    }

    /// <summary>
    /// The worry's way out, which is always about the name: Windows cannot
    /// show it, and the fix is to type another.
    /// </summary>
    private void TakeTheWorrysWayOut(object sender, RoutedEventArgs e)
    {
        if (Screen.Worry?.Remedy is { Kind: RemedyKind.FocusField })
        {
            WantsAName?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Stops the build that is running, after asking: what it has written
    /// is deleted, and that is not a thing to do on one press.
    /// </summary>
    private void StopTheBuild(object sender, RoutedEventArgs e)
    {
        if (Screen.Building.WhatStoppingWouldLose() is AQuestion losing && Ask(losing))
        {
            Screen.Building.StopTheBuild();
        }
    }

    private async void MakeTheDisc(object sender, RoutedEventArgs e)
    {
        await Make();
        CloseIfThatWasAsked();
    }

    private async Task Make()
    {
        // Started from an event handler, where WPF has nowhere to put a Task.
        // Everything it can throw is caught here rather than left to take the
        // program down.
        //
        // Asked first, and here, because a question is the window's to put
        // up: the folder already holds an earlier build of this disc, and
        // building deletes it.
        // Whether it will fit comes first: there is no point agreeing to
        // delete an earlier build for one that is then not started.
        if (Screen.WhetherThereIsRoom() is AQuestion tight && !Ask(tight))
        {
            return;
        }

        if (Screen.Building.WhatBuildingHereReplaces() is AQuestion replacing && !Ask(replacing))
        {
            return;
        }

        try
        {
            await Screen.Building.MakeIt();
        }
        catch (Exception wrong)
        {
            // A sentence, never the exception's own words on their own. Raw
            // machine text in a box with a red cross reads as the program
            // falling over, and that is how "Attempt has been made to use a
            // COM object that does not have a backing class factory" reached
            // the owner. The refusal says what was happening and that nothing is
            // lost, and still carries what Windows said.
            Explain(Refusals.SomethingNobodyExpected("building the discs", wrong.Message));
            return;
        }

        if (Screen.Work.ItWentWrong is Refusal refusal)
        {
            Explain(refusal);
            return;
        }

        // Somebody waiting for the window to close is not asked whether to
        // open the folder.
        if (Leaving?.IsWaitingToClose != true && Screen.Building.Made is BuiltDiscs made)
        {
            Say(made);
        }
    }

    /// <summary>
    /// Writes an image to a disc, and reads the disc back.
    /// </summary>
    /// <remarks>
    /// Everything that needs a person to answer it is handed in from here, and
    /// only from here: which drive, whether a disc may be erased, and getting
    /// the tray shut again. The screen asks; it never decides.
    /// </remarks>
    private async void BurnIt(object sender, RoutedEventArgs e)
    {
        await Burn();
        CloseIfThatWasAsked();
    }

    private async Task Burn()
    {
        // A set is written as a set: disc 1, then ask, disc 2, then ask.
        // Burning one disc of three and calling it done is the thing most
        // likely to go wrong, so it is not offered.
        IReadOnlyList<string> set = Screen.Burning.TheSetToBurn;

        try
        {
            if (set.Count > 1)
            {
                await Screen.Burning.BurnTheSet(
                    set, ChooseADrive, WhichToErase, ShutTheTray,
                    (number, ofDiscs, drive) => TheNextBlankPlease(
                        number, ofDiscs, drive, Screen.Burning.TheSmallestSizeFor(set[number - 1])),
                    CarryOnFromDisc);
            }
            else
            {
                string? image = WhichImage();

                if (image is null)
                {
                    return;
                }

                await Screen.Burning.BurnIt(image, ChooseADrive, WhichToErase, ShutTheTray);
            }
        }
        catch (Exception wrong)
        {
            // A sentence, never the exception's own words on their own. Raw
            // machine text in a box with a red cross reads as the program
            // falling over, and that is how "Attempt has been made to use a
            // COM object that does not have a backing class factory" reached
            // the owner. The refusal says what was happening and that nothing is
            // lost, and still carries what Windows said.
            Explain(Refusals.SomethingNobodyExpected("burning the disc", wrong.Message));
            return;
        }

        // How the disc or the set came out is HowTheBurnWent, a line under
        // the buttons that stays, rather than a box that is gone at OK. A
        // set's line already carries the reason it stopped, so a refusal is
        // explained on its own only for a disc burned on its own.
        if (Screen.Burning.HowTheSetWent is null && Screen.Work.ItWentWrong is Refusal refusal)
        {
            Explain(refusal);
        }
    }

    /// <summary>
    /// Asks whether to carry on part way through a set, or start it again.
    /// </summary>
    /// <remarks>
    /// Offered, never assumed. The note beside the discs says they were
    /// written and read back clean, which is true and is still not the same as
    /// them being in the room: they may have been thrown away, or somebody may
    /// be making a second copy on purpose. Both are ordinary things.
    /// </remarks>
    private Task<bool> CarryOnFromDisc(int number, int ofDiscs) =>
        Task.FromResult(Ask(WhatASetAsks.WhetherToCarryOn(number, ofDiscs)));

    /// <summary>
    /// Asks for the next blank, between the discs of a set.
    /// </summary>
    /// <remarks>
    /// The disc just written is still in the drive, and on most drives it has
    /// been ejected. Saying which disc is next and how many there are is what
    /// stops somebody losing count halfway through a set of four.
    /// </remarks>
    private Task<bool> TheNextBlankPlease(int number, int ofDiscs, Recorder drive, Medium? atLeast) =>
        Task.FromResult(Ask(WhatASetAsks.ForTheNextBlank(new WhichDisc.OfASet(number, ofDiscs), drive.Drive, atLeast)));

    /// <summary>
    /// Which image to burn, asked only when there is more than one.
    /// </summary>
    private string? WhichImage()
    {
        IReadOnlyList<string> images = Screen.Burning.TheImages;

        if (images.Count <= 1)
        {
            return images.Count == 1 ? images[0] : null;
        }

        return PickOne.From(
            TheWindow,
            "Which disc of the set?",
            "The output folder holds more than one image. They are meant to be burned in order.",
            images,
            System.IO.Path.GetFileNameWithoutExtension);
    }

    private Task<Recorder?> ChooseADrive(IReadOnlyList<Recorder> ready) =>
        Task.FromResult(PickOne.From(
            TheWindow,
            "Which drive?",
            "More than one drive has a blank disc in it. Nothing is written until you say which.",
            ready,
            drive => drive.ToString()));

    /// <summary>
    /// Which disc to erase, out of the ones an erase would make usable.
    /// </summary>
    /// <remarks>
    /// With one there is a question to answer, and with two there is a choice
    /// to make. Neither is a decision to take on somebody's behalf, because
    /// whatever is on the disc goes and cannot be got back.
    /// </remarks>
    private Task<Recorder?> WhichToErase(IReadOnlyList<Recorder> could)
    {
        // The yes-or-no form only on a machine with one writer, where there
        // is no "which" to answer. With two, naming the drive in a sentence
        // is not the same as being asked to choose one: the owner pressed Erase a
        // second time and it went to E: without him feeling he had picked it.
        if (could.Count == 1 && Screen.InTheDrives.Drives.Count <= 1)
        {
            Recorder only = could[0];

            return Task.FromResult(Ask(WhatTheWindowAsks.ToErase(only.Holding, only.Drive)) ? null : only);
        }

        return Task.FromResult(PickOne.From(
            TheWindow,
            "Which disc should be erased?",
            could.Count == 1
                ? "Everything on it goes, and it cannot be got back. A quick erase takes under a minute, and "
                    + "then the disc can be written to again."
                : "Everything on the one you choose goes, and it cannot be got back. A quick erase takes "
                    + "under a minute, and then the disc can be written to again.",
            could,
            disc => $"{disc.Drive}  the {disc.Holding} in the {disc.Name}",

            // Nothing chosen to begin with. Everything on whichever disc
            // this names goes and cannot be got back, so it is answered by
            // somebody rather than defaulted to whichever drive came first.
            pickTheFirst: false));
    }

    /// <summary>
    /// Gets the tray shut again so the disc can be read, and says whether it
    /// is.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The drive is asked first, because a drive that can shut its own tray
    /// should not make somebody walk over to it. Most slim drives cannot, and
    /// then it is a person's job.
    /// </para>
    /// <para>
    /// Asked through <see cref="WorthAsking"/> like every other question, so
    /// the log has it and the moment it was answered. It was a bare message
    /// box, the one question the log never heard, and on an older laptop the
    /// log showed ten minutes of nothing between a burn and its check with
    /// no way to tell whether that was the box waiting or the drive.
    /// </para>
    /// <para>
    /// Waiting for the drive to read the disc in is not here any more. It is
    /// <see cref="WaitingForTheDiscToComeBack"/>, which says the wait as it
    /// goes and never asks the drive on this thread.
    /// </para>
    /// </remarks>
    private Task<bool> ShutTheTray(Recorder drive) =>
        Task.FromResult(Tray?.ShutIt(drive) == true || Ask(WhatTheWindowAsks.ToPushTheTrayShut(drive.Drive)));

    private void Say(BuiltDiscs made)
    {
        // The words and the folder are the screen's, which knows whether
        // the disc folder is still there to be opened.
        if (Screen.Building.WhatToSayOfWhatWasMade() is not (string words, string folder))
        {
            return;
        }

        MessageBoxResult open = MessageBox.Show(
            TheWindow,
            words + Environment.NewLine + folder + Environment.NewLine + Environment.NewLine + "Open the folder?",
            "DiscWright",
            MessageBoxButton.YesNo,
            MessageBoxImage.Information);

        if (open == MessageBoxResult.Yes)
        {
            Process.Start(new ProcessStartInfo("explorer.exe", Quoted(folder)) { UseShellExecute = true });
        }
    }

    /// <summary>
    /// A path in quotes, for handing to something else.
    /// </summary>
    /// <remarks>
    /// Built from a character code rather than typed, because a quotation mark
    /// written into generated code has a habit of arriving halved.
    /// </remarks>
    private static string Quoted(string path)
    {
        char quote = (char)34;

        return quote + path + quote;
    }

    /// <summary>
    /// Hides the worry until it says something else, so a warning somebody
    /// has read and decided about stops taking a line of the window.
    /// </summary>
    private void PutTheNoticeAside(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string which })
        {
            Screen.Notices.PutAside(which);
        }
    }

    /// <summary>
    /// A run is over and has said what it had to say: the window closes if
    /// somebody asked for that while it ran.
    /// </summary>
    private void CloseIfThatWasAsked()
    {
        if (Leaving?.ClosesNow() == true)
        {
            TheWindow.Close();
        }
    }

    /// <summary>Asks a question the screen worded, and answers true for the likely one.</summary>
    private bool Ask(AQuestion question) => WorthAsking.Ask(TheWindow, question);

    private void Explain(Refusal refusal) => ABoxThatSaysWhyNot.Show(TheWindow, refusal);
}
