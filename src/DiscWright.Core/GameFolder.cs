namespace DiscWright.Core;

/// <summary>
/// What a folder turned out to be.
/// </summary>
/// <param name="Path">The folder it was read from.</param>
/// <param name="Kind">Which of the four shapes it is.</param>
/// <param name="Name">
/// What to call it on the menu and the cover. Taken from the installer's own
/// version information where there is one, because "The Witcher: Enhanced
/// Edition" is what somebody expects to see and
/// "setup_the_witcher_enhanced_edition_directors_cut_1.5" is not.
/// </param>
/// <param name="MatchName">
/// The name the disc's menu hands to its "is this game installed" lookup.
/// </param>
/// <param name="Installer">
/// The program that installs it, for a <see cref="GameKind.GogInstaller"/> and
/// for an <see cref="GameKind.AnotherInstaller"/>. Null otherwise.
/// </param>
/// <param name="Files">
/// Exactly what goes on the disc. For a GOG download that is the installer and
/// its own numbered parts and nothing else in the folder. For a folder of game
/// files it is everything, subfolders and all, because that shape is the game.
/// </param>
/// <param name="LauncherCandidates">
/// For a folder of game files, the executables that might start it, largest
/// first. <strong>The recogniser never picks one.</strong> Which executable
/// starts a game is a question for the person, and guessing it wrong produces a
/// disc whose only button does nothing.
/// </param>
/// <param name="Warning">
/// Something true and worth saying that is not a refusal. An unfinished
/// download is the one that matters: it builds a clean looking ISO that only
/// fails when somebody runs the installer off the burned disc, which is the
/// worst possible place to find out.
/// </param>
/// <param name="Own">
/// Its own manual and extras, chosen rather than found, or none. Last and
/// optional, the way the disc's artwork came, so every place a game is made
/// did not have to change for it.
/// </param>
public sealed record GameFolder(
    string Path,
    GameKind Kind,
    string Name,
    string MatchName,
    ListedFile? Installer,
    IReadOnlyList<ListedFile> Files,
    IReadOnlyList<ListedFile> LauncherCandidates,
    string? Warning,
    IReadOnlyList<GameExtra>? Own = null)
{
    /// <summary>
    /// What its folder holds and the disc does not, because somebody unticked
    /// it or took it off, by the path inside the folder. The project file
    /// keeps the names, so that opening it does not put them on again.
    /// </summary>
    public IReadOnlyList<string> LeftOff { get; init; } = [];

    /// <summary>
    /// The words of the menu button it shares with other versions of the same
    /// game, or nothing for a game with a button of its own.
    /// </summary>
    /// <remarks>
    /// Several builds of one game, or a remaster beside the original: one
    /// button on the main menu, and a button for each behind it. ShaMana999,
    /// 30 December 2026. Each stays a game of its own in every other way.
    /// </remarks>
    public string? Under { get; init; }

    /// <summary>
    /// Whether somebody chose this installer out of several of one game kept
    /// in the same folder, so that reading the folder again must not go back
    /// to the heaviest: see <see cref="AVersionOfItsOwn"/>.
    /// </summary>
    public bool InstallerWasChosen { get; init; }

    /// <summary>
    /// The program that starts a game of files, by its path inside the
    /// folder, or nothing while there is none or nobody has said which.
    /// </summary>
    public string? WhatStartsIt => LauncherCandidates.Count == 1 ? LauncherCandidates[0].RelativePath : null;

    /// <summary>Its own manual and extras, or none.</summary>
    public IReadOnlyList<GameExtra> OwnOrNone => Own ?? [];

    /// <summary>Everything that will go on the disc, summed.</summary>
    public long Bytes => Files.Sum(file => file.Bytes);

    /// <summary>
    /// The same game with one of its files taken off, by the path the file
    /// has inside the folder.
    /// </summary>
    /// <remarks>
    /// The installer is deliberately not treated as special. Leaving it off is
    /// allowed, because this program refuses by explaining rather than by
    /// greying things out, and the window says out loud that a disc without it
    /// will not install the game.
    /// </remarks>
    /// <remarks>
    /// One of the game's own manual or extras comes off the same way, by its
    /// full path, which no file inside the folder can carry.
    /// </remarks>
    public GameFolder Without(string relativePath)
    {
        GameExtra[] own =
        [
            .. OwnOrNone.Where(each => !string.Equals(each.Path, relativePath, StringComparison.OrdinalIgnoreCase))
        ];

        // The installer takes its numbered parts with it. They are one
        // thing in the list, and parts left on a disc with no installer to
        // read them are gigabytes of nothing.
        HashSet<string> going = new(StringComparer.OrdinalIgnoreCase) { relativePath };

        if (Installer is not null && string.Equals(Installer.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase))
        {
            going.UnionWith(ThePartsOfItsInstaller.Select(part => part.RelativePath));
        }

        return this with
        {
            Files = [.. Files.Where(file => !going.Contains(file.RelativePath))],
            LeftOff = [.. LeftOff.Where(path => !going.Contains(path)), .. Files.Select(file => file.RelativePath).Where(going.Contains)],
            Own = own.Length > 0 ? own : null
        };
    }

    /// <summary>
    /// The numbered parts that belong to this game's installer: the
    /// <c>-1.bin</c>, <c>-2.bin</c> beside it. Nothing when there is no
    /// installer or it came in one piece.
    /// </summary>
    /// <remarks>
    /// GOG's installer is a small program and, for anything of size, a row
    /// of parts that hold the game itself. Without every one of them the
    /// program installs nothing. Found the same way an add-on's are.
    /// </remarks>
    public IReadOnlyList<ListedFile> ThePartsOfItsInstaller =>
        Installer is null ? [] : AddOn.PartsOf(Installer, Files);

    /// <summary>
    /// The same folder, with one of its programs said to be what installs the
    /// game rather than what starts it.
    /// </summary>
    /// <remarks>
    /// Everything in the folder still goes on the disc. Another shop's
    /// installer keeps its data beside it under names of its own, and nothing
    /// here can tell which of them it reads. Nothing is left to start it by:
    /// the game is not in this folder but where the installer puts it, and
    /// the menu finds that once it has run.
    /// </remarks>
    public GameFolder InstalledBy(ListedFile program) => this with
    {
        Kind = GameKind.AnotherInstaller,
        Installer = program,
        LauncherCandidates = []
    };

    /// <summary>
    /// Whether a file is among the game's files, by the path it has inside
    /// the folder, the same way <see cref="Without"/> finds one to take off.
    /// </summary>
    public bool Holds(string relativePath) =>
        Files.Any(file => string.Equals(file.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The largest single file, which is what the ISO9660 ceiling is measured
    /// against and what decides whether one file is too big for a whole disc.
    /// </summary>
    public long LargestFile => Files.Count == 0 ? 0 : Files.Max(file => file.Bytes);
}

/// <summary>The four shapes a folder of a game can take.</summary>
public enum GameKind
{
    /// <summary>A GOG download: one <c>setup_*.exe</c> and its numbered parts.</summary>
    GogInstaller,

    /// <summary>
    /// Game files with at least one executable among them. Somebody still has to
    /// say which executable starts it.
    /// </summary>
    FilesWithLauncher,

    /// <summary>
    /// Game files with nothing to run. Not a failure: the disc's menu offers the
    /// folder instead, and the disc is still a disc.
    /// </summary>
    FilesOnly,

    /// <summary>
    /// A folder holding an installer that is not GOG's, which somebody said it
    /// is. It opens in its own window, and the whole folder goes on the disc.
    /// </summary>
    AnotherInstaller
}
