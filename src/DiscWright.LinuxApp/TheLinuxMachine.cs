using DiscWright.Core;
using DiscWright.Linux;
using DiscWright.Machine;
using DiscWright.Staging;
using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// Everything the screen needs from the computer it runs on, as a Linux one
/// has it: the twin of the list App.xaml.cs makes in the Windows app.
/// </summary>
/// <remarks>
/// Most answers are the same class on both. Nothing here chooses between
/// systems while it runs: each program is joined for the one it was built for.
/// </remarks>
public static class TheLinuxMachine
{
    /// <param name="log">Where everything is written down.</param>
    /// <param name="blanks">
    /// Where the count of blanks is kept. Handed in, so that no test writes
    /// into the home folder of whoever runs it.
    /// </param>
    /// <param name="closesIt">
    /// What closes the program once a new one is in. Without it this copy is
    /// never updated, only offered the page, which is what a test wants.
    /// </param>
    public static TheMachine Composed(IKeepALog log, IKeepTheBlanks? blanks = null, Action? closesIt = null)
    {
        LinuxFileSystem disk = new();
        LinuxStageWriter writer = new();
        SkiaImages pictures = new();
        WindowsFonts fonts = new();
        RunningPrograms programs = new();
        AskingADrive drives = new();
        WhereADiscIsOpened opened = new(programs, log);
        LinuxRecorders recorders = new(programs, drives, log);
        LinuxBurner burner = new(programs, recorders, drives, opened, log);

        return new TheMachine(
            new WindowsAutorunEncoding(),

            // A folder here can hold two names Windows takes for one, and the
            // image keeps a little less of a name than a disc from Windows.
            new DiscBuilder(
                disk, writer, pictures, new Sha256Hasher(), ThisBuild.Version(), fonts: fonts,
                anyNameMayBeInAFolder: true, whatTheImageLoses: NamesAnIsoImageLoses.Why),
            Images(disk),
            new TheDrivesWrittenDown(recorders, log),
            burner,
            burner,
            disk,
            new Sha256Hasher(),
            new ANoteOnDisk(),
            new LinuxTray(drives, opened),
            new WhatGitHubHasReleased(),
            new APreviewOfTheMenu(writer, pictures, fonts),
            pictures,
            ThisBuild.Version(),
            HowBigAThingIs.On(disk),
            FoldersToBuildIn.OnThisMachine(TheSyncedFolders()),
            Remover: writer,
            Blanks: blanks,
            Fonts: fonts,
            InstalledFonts: new LinuxInstalledFonts(),
            Reader: TheReaderOfFolders(),
            Updater: closesIt is null ? null : new TheUpdateWrittenDown(Updating(programs, closesIt), log),
            NamesDiscsForLinux: true);
    }

    /// <summary>A newer DiscWright fetched, and put in the way this one was.</summary>
    private static UpdatingFromGitHub Updating(RunningPrograms programs, Action closesIt)
    {
        UpdatingFromGitHub updating = new(
            HowThisCopyCameHere.Looked(Environment.GetEnvironmentVariable, Environment.ProcessPath, programs), closesIt);

        // What an earlier update fetched, which nothing else would delete.
        updating.ClearWhatAnEarlierUpdateLeft();

        return updating;
    }

    /// <summary>The sticks that are in, and a copy onto one.</summary>
    public static LinuxSticks Sticks(IKeepALog log)
    {
        RunningPrograms programs = new();
        return new LinuxSticks(programs, new WhereADiscIsOpened(programs, log), log);
    }

    private static XorrisoImageMaker Images(LinuxFileSystem disk) => new(disk, new RunningPrograms());

    /// <summary>Why no image could be made here, or nothing, for asking before a build begins.</summary>
    public static Refusal? WhyNoImageCouldBeMade() => Images(new LinuxFileSystem()).WhyNot();

    private static IReadOnlyList<string> TheSyncedFolders() =>
        FoldersThatAreSynced.Of(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));

    /// <summary>What reads a folder as a game, with an installer's name read out of its own bytes.</summary>
    public static GameFolderReader TheReaderOfFolders() =>
        GameFolderReader.InTheUsualOrder(new VersionResourceFacts());
}
