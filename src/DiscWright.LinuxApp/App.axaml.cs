using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.Machine;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.LinuxApp;

/// <summary>
/// Where the program is joined together for Linux, the twin of App.xaml.cs in
/// the Windows app, and the only place that knows the answers are Linux ones.
/// </summary>
public partial class App : Application
{
    public override void Initialize()
    {
        // Before any word is shown, because some of them name the system.
        TheSystemHere.RunsOn(TheSystemHere.Linux);

        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Under a test there is no desktop to put a window on, and the test
        // opens the window it wants to look at.
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Read back before any window exists, so that the first thing
            // anybody sees already wears the right look. Only here, because a
            // test must not be dressed by a note on the machine it runs on.
            ANoteAboutTheLook keptLook = ANoteAboutTheLook.ForThisUser();
            ChoosingTheLook look = new(keptLook.Recalled(), keptLook.Keep);
            WearingTheTheme.Follow(this, look);

            // Next, so that everything after it has somewhere to write. One
            // file a day, never sent anywhere.
            TheLogOnDisk log = new(WhereLinuxKeepsThings.TheLog(Environment.GetEnvironmentVariable));

            // Before the first line is written, which would make the folder.
            ANoteOfTheVersion opened = ANoteOfTheVersion.ForThisUser();
            bool wasHereBefore = opened.AnythingWasHere(log.Folder);

            log.Write($"DiscWright {ThisBuild.Version()} started.");
            WorthAsking.Log = log;

            AnyColour.TheyAreKeptIn(ANoteOfTheColoursKept.ForThisUser());

            // Kept for as long as the program runs.
            _ = AFaultNobodyExpected.IsHeardBy(Dispatcher.UIThread, log, () => desktop.MainWindow);

            TheMachine machine = TheLinuxMachine.Composed(log, ANoteAboutTheBlanks.ForThisUser());
            MakeADisc screen = new(machine);

            // Everything the window says, as it says it.
            WhatTheLogHears.Listen(screen, log);

            // Previews nobody has looked at in a week.
            TidyingOldPreviews.In(Path.GetTempPath(), DateTime.Now);

            MainWindow window = new(
                screen, TheLinuxMachine.TheReaderOfFolders(), new WindowsFileSystem(), machine.Tray, look, new TheDesktop());

            // A disc put in or taken out is looked at as it happens.
            _ = HearingTheDrives.Start(
                () => Dispatcher.UIThread.Post(() => _ = screen.InTheDrives.LookAtTheDrives()));

            window.TheTopLine.Log = log;
            window.TheTopLine.News = new TheNewsSaidOnce(ThisBuild.Version(), opened.Recalled(), wasHereBefore, opened.Keep);

            ANoteOfBeingTold toldNote = ANoteOfBeingTold.ForThisUser();
            ToldOfANewVersion told = new(toldNote.Recalled(), toldNote.Keep, () => screen.Updating.LookForOneAsItOpens());
            window.TheTopLine.Told = told;

            ANoteOfTheGuide guideNote = ANoteOfTheGuide.ForThisUser();
            TheShortGuide guide = new(guideNote.Recalled(), wasHereBefore, guideNote.Keep);
            window.TheTopLine.Guide = guide;
            TheGuideOnTheWindow.Watch(window, guide);

            window.TheListOfGames.Offer(AFileCheckOnTheScreen.Of(
                screen, File.Exists, Directory.Exists, path => new FileInfo(path).Length, log.Write));

            window.TheFoot.Stick = AStickOnTheScreen.Of(screen, TheLinuxMachine.Sticks(log), new ImagesReadHere());

            // Closed with a disc on it that is kept nowhere as it stands, it
            // asks first.
            BeforeItCloses.Watch(window, screen, window.Menus.Arranged.TakeWhatItSaved);

            window.TheFoot.WhyNoImageCouldBeMade = TheLinuxMachine.WhyNoImageCouldBeMade;

            desktop.MainWindow = window;

            // Once the window is up, because what this asks about needs a
            // window to sit in front of.
            Dispatcher.UIThread.Post(() => window.TheListOfGames.AddWhatWeWereOpenedWith(desktop.Args ?? []));

            // And then this, which shows there what it found.
            Dispatcher.UIThread.Post(() => told.LookAsItOpens());
        }

        base.OnFrameworkInitializationCompleted();
    }
}
