namespace DiscWright.Core;

/// <summary>
/// Whether an installer from another shop is one the menu can run without its
/// window: one made with Inno Setup, told from the installer's own file when
/// the disc is made.
/// </summary>
/// <remarks>
/// <para>
/// GOG's installers are made with Inno Setup, and so are a great many others.
/// The switches that silence them are Inno Setup's own and not GOG's, so they
/// mean the same in every one of them, and so does the one that says which
/// folder the game goes in.
/// </para>
/// <para>
/// Only the versions that were really run that way: 5.5 and 5.6, which are
/// GOG's two, and 6, tried on 28 December 2026 on the test machine with
/// Widelands 1.3.1, a real game, and with one made here. Any other, and
/// anything not made with Inno Setup, opens its own window as it always did.
/// </para>
/// </remarks>
public static class AnInnoSetupInstaller
{
    /// <summary>
    /// What the menu is told to install this game without a window, or
    /// nothing. See <see cref="AGogInstallersKind.HowMuchOfTheFrontToRead"/>
    /// for how much of the installer is wanted.
    /// </summary>
    public static AQuietInstall? HowItInstallsQuietly(GameFolder game, ReadOnlySpan<byte> theFrontOfItsInstaller)
    {
        if (game.Kind != GameKind.AnotherInstaller || game.Installer is not ListedFile installer
            || !string.Equals(installer.Extension, ".exe", StringComparison.OrdinalIgnoreCase)
            || AGogInstallersKind.TheVersionOfInnoSetupIn(theFrontOfItsInstaller) is not string version
            || !WasTried(version)
            || !ThePartsAreNamedAsTheMenuLooksForThem(installer, game.ThePartsOfItsInstaller))
        {
            return null;
        }

        // How much of itself it reads is anybody's guess: it depends on how
        // whoever made it packed it. So the bar has no figure.
        return new AQuietInstall(
            installer.Bytes + game.ThePartsOfItsInstaller.Sum(part => part.Bytes),
            ReadsInHundredths: 0,
            Parts: game.ThePartsOfItsInstaller.Count,
            FromAnotherShop: true);
    }

    /// <summary>
    /// Whether the parts are setup-1.bin, setup-2.bin and so on, with none
    /// missing.
    /// </summary>
    /// <remarks>
    /// Inno Setup also names them setup-1a.bin and setup-1b.bin when it is
    /// told to. The menu looks for every part by its number before it starts
    /// a quiet installer, so such a game was refused as not all there, at
    /// every press, with no way left to its own window.
    /// </remarks>
    private static bool ThePartsAreNamedAsTheMenuLooksForThem(ListedFile installer, IReadOnlyList<ListedFile> parts) =>
        Enumerable.Range(1, parts.Count).All(number => parts.Any(part => string.Equals(
            part.Name, FormattableString.Invariant($"{installer.NameWithoutExtension}-{number}.bin"), StringComparison.OrdinalIgnoreCase)));

    private static bool WasTried(string version) =>
        version.StartsWith("5.5.", StringComparison.Ordinal)
        || version.StartsWith("5.6.", StringComparison.Ordinal)
        || version.StartsWith("6.", StringComparison.Ordinal);
}
