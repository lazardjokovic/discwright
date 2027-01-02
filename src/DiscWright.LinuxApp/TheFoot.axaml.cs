using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.Core;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// The foot of the window: what will be made, anything worth saying about it,
/// and the buttons that erase, burn, stop and build. The twin of TheFoot in
/// the Windows app, which says more about why.
/// </summary>
/// <remarks>
/// Every method here asks the person or the system something, and hands the
/// answer over. What is right is decided where a test can ask it.
/// </remarks>
public partial class TheFoot : UserControl
{
    public TheFoot()
    {
        InitializeComponent();
        TheStickLine.ACopyIsOver += (_, _) => CloseIfThatWasAsked();
    }

    /// <summary>A way out was taken that is about where the discs go. The box and its picker are the window's.</summary>
    internal event EventHandler? WantsAFolder;

    /// <summary>A way out was taken that is about the name. The box it is typed in is the window's.</summary>
    internal event EventHandler? WantsAName;

    /// <summary>What shuts a drive's tray, handed over by the window as it is made.</summary>
    internal IWorkTheTray? Tray { get; set; }

    /// <summary>What opens a folder. The window's, handed over as it opens.</summary>
    internal IAskTheDesktop Desktop { get; set; } = null!;

    /// <summary>
    /// Why no image could be made on this machine, or nothing. Nothing can be
    /// missing on Windows, which makes them itself.
    /// </summary>
    internal Func<Refusal?> WhyNoImageCouldBeMade { get; set; } = () => null;

    /// <summary>Copying to a USB stick, for the line that offers it.</summary>
    internal CopyingToAStick Stick { set => TheStickLine.Offer(value); }

    /// <summary>What knows that somebody closed the window during a run, handed over as the program starts.</summary>
    internal ClosingDuringARun? Leaving { get; set; }

    private MakeADisc Screen => (MakeADisc)DataContext!;

    private Window TheWindow => (Window)TopLevel.GetTopLevel(this)!;

    /// <summary>
    /// Erases a disc and nothing else. Everything it can go wrong with is a
    /// refusal with a sentence, never an exception shown raw.
    /// </summary>
    private async void EraseADisc(object? sender, RoutedEventArgs e)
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
            await Explain(Refusals.SomethingNobodyExpected("erasing the disc", wrong.Message));
            return;
        }

        if (Screen.Work.ItWentWrong is Refusal refusal)
        {
            await Explain(refusal);
        }
    }

    /// <summary>
    /// Does whatever the refusal on the window says would put it right. What
    /// this window cannot carry out is never offered, so there is nothing
    /// here that can be pressed and do nothing.
    /// </summary>
    private void TakeTheWayOut(object? sender, RoutedEventArgs e)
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

    /// <summary>The worry's way out, which is always about the name.</summary>
    private void TakeTheWorrysWayOut(object? sender, RoutedEventArgs e)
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
    private async void StopTheBuild(object? sender, RoutedEventArgs e)
    {
        if (Screen.Building.WhatStoppingWouldLose() is AQuestion losing && await Ask(losing))
        {
            Screen.Building.StopTheBuild();
        }
    }

    private async void MakeTheDisc(object? sender, RoutedEventArgs e)
    {
        await Make();
        CloseIfThatWasAsked();
    }

    private async Task Make()
    {
        // Before any question, and before gigabytes are copied for an image
        // that then cannot be made.
        if (WhyNoImageCouldBeMade() is Refusal missing)
        {
            await Explain(missing);
            return;
        }

        // Whether it will fit comes first: there is no point agreeing to
        // delete an earlier build for one that is then not started.
        if (Screen.WhetherThereIsRoom() is AQuestion tight && !await Ask(tight))
        {
            return;
        }

        if (Screen.Building.WhatBuildingHereReplaces() is AQuestion replacing && !await Ask(replacing))
        {
            return;
        }

        try
        {
            await Screen.Building.MakeIt();
        }
        catch (Exception wrong)
        {
            await Explain(Refusals.SomethingNobodyExpected("building the discs", wrong.Message));
            return;
        }

        if (Screen.Work.ItWentWrong is Refusal refusal)
        {
            await Explain(refusal);
            return;
        }

        // Somebody waiting for the window to close is not asked whether to
        // open the folder.
        if (Leaving?.IsWaitingToClose != true && Screen.Building.Made is not null)
        {
            await SayWhatWasMade();
        }
    }

    /// <summary>
    /// Writes an image to a disc, and reads the disc back. Everything that
    /// needs a person to answer it is handed in from here: which drive,
    /// whether a disc may be erased, and getting the tray shut again.
    /// </summary>
    private async void BurnIt(object? sender, RoutedEventArgs e)
    {
        await Burn();
        CloseIfThatWasAsked();
    }

    private async Task Burn()
    {
        // A set is written as a set: disc 1, then ask, disc 2, then ask.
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
                string? image = await WhichImage();

                if (image is null)
                {
                    return;
                }

                await Screen.Burning.BurnIt(image, ChooseADrive, WhichToErase, ShutTheTray);
            }
        }
        catch (Exception wrong)
        {
            await Explain(Refusals.SomethingNobodyExpected("burning the disc", wrong.Message));
            return;
        }

        // How the disc or the set came out is HowTheBurnWent, a line under
        // the buttons that stays. A set's line already carries the reason it
        // stopped, so a refusal is explained on its own only for a disc
        // burned on its own.
        if (Screen.Burning.HowTheSetWent is null && Screen.Work.ItWentWrong is Refusal refusal)
        {
            await Explain(refusal);
        }
    }

    /// <summary>Asks whether to carry on part way through a set, or start it again. Offered, never assumed.</summary>
    private Task<bool> CarryOnFromDisc(int number, int ofDiscs) =>
        Ask(WhatASetAsks.WhetherToCarryOn(number, ofDiscs));

    /// <summary>Asks for the next blank, between the discs of a set.</summary>
    private Task<bool> TheNextBlankPlease(int number, int ofDiscs, Recorder drive, Medium? atLeast) =>
        Ask(WhatASetAsks.ForTheNextBlank(new WhichDisc.OfASet(number, ofDiscs), drive.Drive, atLeast));

    /// <summary>Which image to burn, asked only when there is more than one.</summary>
    private async Task<string?> WhichImage()
    {
        IReadOnlyList<string> images = Screen.Burning.TheImages;

        if (images.Count <= 1)
        {
            return images.Count == 1 ? images[0] : null;
        }

        return await PickOne.From(
            TheWindow,
            "Which disc of the set?",
            "The output folder holds more than one image. They are meant to be burned in order.",
            images,
            image => Path.GetFileNameWithoutExtension(image));
    }

    private Task<Recorder?> ChooseADrive(IReadOnlyList<Recorder> ready) =>
        PickOne.From(
            TheWindow,
            "Which drive?",
            "More than one drive has a blank disc in it. Nothing is written until you say which.",
            ready,
            drive => drive.ToString());

    /// <summary>
    /// Which disc to erase, out of the ones an erase would make usable.
    /// Never decided on somebody's behalf, because whatever is on the disc
    /// goes and cannot be got back.
    /// </summary>
    private async Task<Recorder?> WhichToErase(IReadOnlyList<Recorder> could)
    {
        // The yes-or-no form only on a machine with one writer, where there
        // is no "which" to answer. With two, naming the drive in a sentence
        // is not the same as being asked to choose one.
        if (could.Count == 1 && Screen.InTheDrives.Drives.Count <= 1)
        {
            Recorder only = could[0];

            return await Ask(WhatTheWindowAsks.ToErase(only.Holding, only.Drive)) ? null : only;
        }

        return await PickOne.From(
            TheWindow,
            "Which disc should be erased?",
            could.Count == 1
                ? "Everything on it goes, and it cannot be got back. A quick erase takes under a minute, and "
                    + "then the disc can be written to again."
                : "Everything on the one you choose goes, and it cannot be got back. A quick erase takes "
                    + "under a minute, and then the disc can be written to again.",
            could,
            disc => $"{disc.Drive}  the {disc.Holding} in the {disc.Name}",

            // Nothing chosen to begin with: it is answered by somebody
            // rather than defaulted to whichever drive came first.
            pickTheFirst: false);
    }

    /// <summary>
    /// Gets the tray shut again so the disc can be read, and says whether it
    /// is. The drive is asked first, because a drive that can shut its own
    /// tray should not make somebody walk over to it.
    /// </summary>
    private async Task<bool> ShutTheTray(Recorder drive) =>
        Tray?.ShutIt(drive) == true || await Ask(WhatTheWindowAsks.ToPushTheTrayShut(drive.Drive));

    private async Task SayWhatWasMade()
    {
        // The words and the folder are the screen's, which knows whether
        // the disc folder is still there to be opened.
        if (Screen.Building.WhatToSayOfWhatWasMade() is not (string words, string folder))
        {
            return;
        }

        AQuestion open = new(words, folder + "\n\nOpen the folder?", "Yes", "No");

        if (await Ask(open) && !await Desktop.Open(folder))
        {
            await SayingSo.Tell(TheWindow, "Nothing here opens a folder.", folder);
        }
    }

    /// <summary>Hides the worry until it says something else.</summary>
    private void PutTheNoticeAside(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string which })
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
    private Task<bool> Ask(AQuestion question) => WorthAsking.Ask(TheWindow, question);

    private Task Explain(Refusal refusal) => SayingSo.Explain(TheWindow, refusal);
}
