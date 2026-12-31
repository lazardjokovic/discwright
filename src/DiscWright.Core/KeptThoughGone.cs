namespace DiscWright.Core;

/// <summary>
/// A manual, an extra or an add-on of a game that did come back, which was
/// not itself where the project left it when the project was opened.
/// </summary>
/// <remarks>
/// <para>
/// <strong>Kept so that a save writes it back.</strong> Until 14 December
/// 2026 such a thing was only a path in the amber line, and the line ended
/// "Saving before then leaves it out of the file": a manual on a drive that
/// was unplugged for an afternoon was gone from the project for good at the
/// next Ctrl+S. The games not found were given this on 13 December, as
/// <see cref="AGameNotFound"/>; this is the same for what belongs to a game
/// that was found.
/// </para>
/// <para>
/// <strong>Held by its game's folder, not by where the game sits.</strong>
/// The list can be put in another order, and a game taken off it, between
/// opening and saving. A game taken off the list takes these with it.
/// </para>
/// <para>
/// Never built: it is not there to put on a disc.
/// </para>
/// </remarks>
/// <param name="OfTheGameIn">The folder of the game it belongs to.</param>
/// <param name="Own">The game's own manual or extra, as the file had it; or none.</param>
/// <param name="AddOn">The add-on's entry, as the file had it; or none.</param>
/// <param name="Beside">A file kept beside the game's installer, by its path inside the folder; or none.</param>
public sealed record KeptThoughGone(string OfTheGameIn, GameExtra? Own = null, ProjectEntry? AddOn = null, string? Beside = null)
{
    /// <summary>Where the project left it.</summary>
    public string Path => Own?.Path ?? AddOn?.Installer ?? (Beside is null ? string.Empty : System.IO.Path.Combine(OfTheGameIn, Beside));

    /// <summary>
    /// The installer of the game it belongs to, when that was chosen out of
    /// several in its folder: two versions of a game are in one folder, and a
    /// thing of one would be written back for both.
    /// </summary>
    public string? OfItsInstaller { get; init; }

    /// <summary>The same, held for this very game.</summary>
    public KeptThoughGone For(GameFolder game) =>
        this with { OfItsInstaller = game.InstallerWasChosen ? game.Installer?.RelativePath : null };

    /// <summary>Whether it belongs to this game.</summary>
    public bool IsOf(GameFolder game) =>
        string.Equals(OfTheGameIn.TrimEnd('\\', '/'), game.Path.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase)
            && (OfItsInstaller is null || string.Equals(OfItsInstaller, game.Installer?.RelativePath, StringComparison.OrdinalIgnoreCase));
}
