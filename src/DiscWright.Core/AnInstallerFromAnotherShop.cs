using System.Text.RegularExpressions;

namespace DiscWright.Core;

/// <summary>
/// An installer that is not GOG's: how a program is suspected of being one,
/// and how the one somebody named is found again in a project.
/// </summary>
/// <remarks>
/// <para>
/// Every executable in a folder of game files used to be taken for something
/// that starts the game. Another shop's download is often one setup program,
/// and the disc made of it copied that program to the machine, called it the
/// game, and Play ran the installer again every time.
/// </para>
/// <para>
/// Only ever suspected here. Which it is, somebody says: a small old game has
/// a <c>setup.exe</c> that chooses its sound card.
/// </para>
/// </remarks>
public static partial class AnInstallerFromAnotherShop
{
    /// <summary>Whether a file is called what installers are called.</summary>
    public static bool IsCalledOne(string fileName) =>
        NamedAsOne().IsMatch(System.IO.Path.GetFileNameWithoutExtension(fileName));

    /// <summary>
    /// Whether a file is a Windows Installer package that could be a game's.
    /// </summary>
    /// <remarks>
    /// There is nothing to suspect or to ask about one of these: an
    /// <c>.msi</c> installs, and does nothing else. Such a game used to be
    /// taken for a folder with no program in it, so its disc copied the
    /// package to the PC and called that installed. What games bring with
    /// them comes the same way, and is never the game.
    /// </remarks>
    public static bool IsAWindowsInstaller(ListedFile file) =>
        file.Extension == ".msi" && !BroughtAlong().IsMatch(file.NameWithoutExtension);

    /// <summary>Whether any of what a program says about itself says it installs something.</summary>
    public static bool IsSaidToInstall(IEnumerable<string?> whatItSays) =>
        whatItSays.Any(says => says is not null && SaysSo().IsMatch(says));

    /// <summary>
    /// Whether a program is nearly all there is in its folder, so that
    /// nothing around it says which of the two it is.
    /// </summary>
    /// <remarks>
    /// A game that is one file and an installer that is one file look exactly
    /// alike. A game among its data does not: nothing is asked about that.
    /// </remarks>
    public static bool IsNearlyAllThereIs(GameFolder game, ListedFile program) =>
        program.Bytes >= game.Bytes * 0.9;

    /// <summary>
    /// The installer a project named for a folder of files, while it is still
    /// in the folder, or null.
    /// </summary>
    public static ListedFile? TheOneRemembered(ProjectEntry entry, GameFolder found) =>
        entry.WasAGogDownload || found.Installer is not null || string.IsNullOrEmpty(entry.Installer)
            ? null
            : found.Files.FirstOrDefault(file => string.Equals(
                System.IO.Path.Combine(found.Path, file.RelativePath), entry.Installer, StringComparison.OrdinalIgnoreCase));

    // As a word of its own, or at the end of one: setup.exe, setup-game.exe,
    // GameSetup.exe, game_installer.exe. Not inside one: "setupapi" and
    // "reinstalled" are neither.
    [GeneratedRegex("(^|[^a-z])(setup|install|installer)([^a-z]|$)|(setup|installer)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NamedAsOne();

    [GeneratedRegex("redist|^vc_|directx|dotnet|physx|^xna|openal|oalinst|gfwlive|webview|prereq", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BroughtAlong();

    [GeneratedRegex(@"\b(setup|installer|installation|installshield|nsis|nullsoft)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SaysSo();
}
