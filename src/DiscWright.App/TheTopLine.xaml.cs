using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;

using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Platform;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

using Microsoft.Win32;

namespace DiscWright.App;

/// <summary>
/// The top line of the window: the program's own links, and starting a disc,
/// opening one or saving it for later.
/// </summary>
/// <remarks>
/// <para>
/// Its own file so that MainWindow gets smaller, the last panel of the split
/// agreed on 17 December 2026. What it shows and what may be done is the
/// screen's, and the areas' through it.
/// </para>
/// <para>
/// A page that is arranging the disc on the window is followed by the window,
/// so before another disc takes its place the window is told.
/// </para>
/// </remarks>
public partial class TheTopLine : UserControl
{
    public TheTopLine() => InitializeComponent();

    /// <summary>What reads a folder as a game. The window's, handed over as it opens.</summary>
    internal GameFolderReader Reader { get; set; } = null!;

    /// <summary>The disk a project's games are on. The window's, handed over as it opens.</summary>
    internal IFileSystem Disk { get; set; } = null!;

    /// <summary>
    /// The program's own look, light or dark. The one control here not about
    /// the disc being made reads its words from this, not from the screen.
    /// </summary>
    internal ChoosingTheLook Look
    {
        get => (ChoosingTheLook)HowItDresses.DataContext;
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

    private MakeADisc Screen => (MakeADisc)DataContext;

    private Window TheWindow => Window.GetWindow(this)!;

    private void ChooseTheNextLook(object sender, RoutedEventArgs e) => Look.Next();

    /// <summary>
    /// Opens a disc that was built before, from the file it carries.
    /// </summary>
    /// <remarks>
    /// The file is read as bytes and handed over as text, because every one of
    /// them starts with a byte order mark and the reader is the thing that
    /// knows what to do about that.
    /// </remarks>
    private void OpenADisc(object sender, RoutedEventArgs e)
    {
        OpenFileDialog asking = new()
        {
            Title = "Which disc?",
            Filter = "A disc DiscWright made (discproject.json)|discproject.json|Any project file|*.json",
            CheckFileExists = true
        };

        if (asking.ShowDialog(TheWindow) != true)
        {
            return;
        }

        // Read before anybody is asked to give anything up for it. A file
        // this cannot open, the PowerShell DiscWright's among them, is refused
        // here with the window untouched and nobody having said yes to
        // replacing an afternoon's work with it.
        Outcome<OpenedProject> read = AProjectFile.Read(
            System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(asking.FileName)));

        if (read is Outcome<OpenedProject>.No refused)
        {
            Explain(refused.Refusal);
            return;
        }

        // Asked before anything is replaced, because what is on the window may
        // be somebody's afternoon. Anything at all, the same rule Start a new
        // disc keeps: a name typed, a cover chosen and a manual attached are an
        // afternoon too, and this asked only once a game was on the list.
        if (Screen.HasAnythingOnIt && !Ask(WhatTheWindowAsks.ToReplaceWhatIsHere()))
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
            Explain(Refusals.NothingOnThatDiscIsWhereItWas(back.Gone));
            return;
        }

        // A page still open to arrange the disc that was here would go on
        // handing what it saves to the disc now opened.
        AnotherDiscIsComing?.Invoke(this, EventArgs.Empty);

        // Opened even when something is missing, and the screen says what.
        // Refusing a whole disc over one game somebody moved would be a poor
        // answer to the commonest thing that happens to a project a year
        // later, and the news lands as a line under the list rather than in
        // a box, because a box is gone at OK while the games are still gone
        // an hour later.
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
    /// Asks whether anything newer has been released, or opens the page for
    /// the newer one that the last ask found.
    /// </summary>
    /// <remarks>
    /// <para>
    /// One link doing both, because they are one thought: it offers the ask,
    /// and once it has an answer worth acting on it offers the page. Which of
    /// the two it is doing is the screen's decision, handed over as a page or
    /// as nothing, so nothing in this file judges a version.
    /// </para>
    /// <para>
    /// It offers the page and never fetches anything. Replacing a running
    /// program is a far bigger thing than reading a number, and doing it to an
    /// unsigned one Windows already distrusts would be worse than not
    /// offering it at all.
    /// </para>
    /// </remarks>
    private async void CheckForANewVersion(object sender, RoutedEventArgs e)
    {
        // Once asking has found an update this copy can take, the same link
        // fetches it. What it does is the screen's decision, including
        // refusing while a burn runs, so the window only routes the press.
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

        OpenTheReleasePage(page);
    }

    /// <summary>What's new, beside Update, so the release page is never lost to the button.</summary>
    private void OpenWhatsNew(object sender, RoutedEventArgs e)
    {
        if (Screen.Updating.TheVersionPage is string page)
        {
            OpenTheReleasePage(page);
        }
    }

    private void OpenTheReleasePage(string page)
    {
        try
        {
            Process.Start(new ProcessStartInfo(page) { UseShellExecute = true });
        }
        catch (Exception wrong) when (wrong is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // A browser that will not open is not worth losing the address
            // over, so the address itself is the fallback.
            MessageBox.Show(
                TheWindow,
                "No browser would open. The page is:" + Environment.NewLine + Environment.NewLine + page,
                "DiscWright",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    /// <summary>
    /// Clears the screen and starts a new disc.
    /// </summary>
    /// <remarks>
    /// Asked first, but only when there is something to lose. Confirming an
    /// empty screen is how somebody learns to click through the question that
    /// matters, and the question that matters here is the one about erasing a
    /// disc.
    /// </remarks>
    private void StartANewDisc(object sender, RoutedEventArgs e)
    {
        if (Screen.HasAnythingOnIt && Ask(WhatTheWindowAsks.ToStartANewDisc()))
        {
            return;
        }

        // The same, for a page arranging the disc that is going.
        AnotherDiscIsComing?.Invoke(this, EventArgs.Empty);

        Screen.StartAgain();
    }

    /// <summary>
    /// The recipe without the discs. The screen decides everything; this is
    /// only the press.
    /// </summary>
    private void SaveItForLater(object sender, RoutedEventArgs e) => Screen.Saving.SaveItForLater();

    private bool Ask(AQuestion question) => WorthAsking.Ask(TheWindow, question);

    private void Explain(Refusal refusal) => ABoxThatSaysWhyNot.Show(TheWindow, refusal);
}
