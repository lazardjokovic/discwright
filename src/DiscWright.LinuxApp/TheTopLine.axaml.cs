using Avalonia.Controls;
using Avalonia.Interactivity;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Machine;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// The top line of the window: the program's own links, and starting a disc,
/// opening one or saving it for later. The twin of TheTopLine in the Windows
/// app, in the same order.
/// </summary>
public partial class TheTopLine : UserControl
{
    public TheTopLine() => InitializeComponent();

    /// <summary>What reads a folder as a game. The window's, handed over as it opens.</summary>
    internal GameFolderReader Reader { get; set; } = null!;

    /// <summary>The disk a project's games are on. The window's, handed over as it opens.</summary>
    internal IFileSystem Disk { get; set; } = null!;

    /// <summary>What asks for a file and opens a page. The window's, handed over as it opens.</summary>
    internal IAskTheDesktop Desktop
    {
        get;
        set => field = TheLogsLink.Desktop = TheNewsLine.Desktop = value;
    } = null!;

    /// <summary>The program's own look, light or dark, which the control for it reads its words from.</summary>
    internal ChoosingTheLook Look
    {
        get => (ChoosingTheLook)HowItDresses.DataContext!;
        set => HowItDresses.DataContext = value;
    }

    /// <summary>The log the app keeps, for the link that opens it.</summary>
    internal TheLogOnDisk? Log { set => TheLogsLink.Log = value; }

    /// <summary>What is new in this version, for the line that says it once.</summary>
    internal TheNewsSaidOnce News { set => TheNewsLine.Say(value); }

    /// <summary>The tick under the version's answer.</summary>
    internal ToldOfANewVersion Told { set => TheVersionTick.Offer(value); }

    /// <summary>The short guide: the line that offers it and the link that opens it.</summary>
    internal TheShortGuide Guide
    {
        set
        {
            TheGuideLine.Offer(value);
            TheGuideLink.Guide = value;
        }
    }

    /// <summary>Raised just before another disc takes the window: one opened, or an empty one.</summary>
    internal event EventHandler? AnotherDiscIsComing;

    private MakeADisc Screen => (MakeADisc)DataContext!;

    private Window TheWindow => (Window)TopLevel.GetTopLevel(this)!;

    private void ChooseTheNextLook(object? sender, RoutedEventArgs e) => Look.Next();

    /// <summary>Opens a disc that was built before, from the file it carries.</summary>
    private async void OpenADisc(object? sender, RoutedEventArgs e)
    {
        string? picked = await Desktop.ForAFile(TheWindow, "Which disc?",
        [
            new AKindOfFile("A disc DiscWright made (discproject.json)", ["discproject.json"]),
            new AKindOfFile("Any project file", ["*.json"]),
        ]);

        if (picked is null)
        {
            return;
        }

        // Read before anybody is asked to give anything up for it. As bytes,
        // because the file begins with a mark the reader knows about.
        Outcome<OpenedProject> read = AProjectFile.Read(
            System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(picked)));

        if (read is Outcome<OpenedProject>.No refused)
        {
            await SayingSo.Explain(TheWindow, refused.Refusal);
            return;
        }

        // Anything at all on the window may be somebody's afternoon.
        if (Screen.HasAnythingOnIt && !await WorthAsking.Ask(TheWindow, WhatTheWindowAsks.ToReplaceWhatIsHere()))
        {
            return;
        }

        Reopened back = ReopenAProject.From(
            ((Outcome<OpenedProject>.Ok)read).Value,
            Reader,
            Disk,
            path => Disk.FolderExists(path) ? Disk.List(path).Bytes : SizeOfOne(path));

        if (!back.AnythingToShow)
        {
            await SayingSo.Explain(TheWindow, Refusals.NothingOnThatDiscIsWhereItWas(back.Gone));
            return;
        }

        // A page still open to arrange the disc that was here would go on
        // handing what it saves to the disc now opened.
        AnotherDiscIsComing?.Invoke(this, EventArgs.Empty);

        // Opened even when something is missing, and the screen says what.
        Screen.OpenThis(back);
    }

    private static long SizeOfOne(string path)
    {
        try
        {
            return File.Exists(path) ? new FileInfo(path).Length : 0;
        }
        catch (IOException)
        {
            return 0;
        }
    }

    /// <summary>
    /// Asks whether anything newer has been released, fetches the one that was
    /// found, or opens its page. Which of them is the screen's decision.
    /// </summary>
    private async void CheckForANewVersion(object? sender, RoutedEventArgs e)
    {
        if (Screen.Updating.TheUpdateOnOffer)
        {
            await Screen.Updating.UpdateThisCopy();
            return;
        }

        if (Screen.Updating.TheVersionPage is not string page)
        {
            await Screen.Updating.CheckForANewVersion();
            return;
        }

        await APageInTheBrowser.Open(this, Desktop, page);
    }

    /// <summary>What's new, beside Update, so the release page is never lost to the button.</summary>
    private async void OpenWhatsNew(object? sender, RoutedEventArgs e)
    {
        if (Screen.Updating.TheVersionPage is string page)
        {
            await APageInTheBrowser.Open(this, Desktop, page);
        }
    }

    /// <summary>Clears the screen and starts a new disc, and asks first when there is something to lose.</summary>
    private async void StartANewDisc(object? sender, RoutedEventArgs e)
    {
        // The likely answer is to keep what is there.
        if (Screen.HasAnythingOnIt && await WorthAsking.Ask(TheWindow, WhatTheWindowAsks.ToStartANewDisc()))
        {
            return;
        }

        AnotherDiscIsComing?.Invoke(this, EventArgs.Empty);

        Screen.StartAgain();
    }

    private void SaveItForLater(object? sender, RoutedEventArgs e) => Screen.Saving.SaveItForLater();
}
