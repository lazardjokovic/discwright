namespace DiscWright.Core;

/// <summary>
/// A game a project names whose folder was not there when it was opened,
/// kept whole, with the add-ons that belonged to it, exactly as the file
/// had them.
/// </summary>
/// <remarks>
/// <para>
/// xniwo, on discwright#98, 12 December 2026: a game that has been moved
/// should stay on the list, in red, with a way to say where it is now.
/// </para>
/// <para>
/// <strong>Kept whole because a save writes it back.</strong> A game that did
/// not come back used to be only a path in a sentence, so saving the project
/// wrote it without that game, for good, while the sentence said the saved
/// file still named it. As the entry it was read from, it goes back into the
/// file unchanged until somebody finds it or leaves it off.
/// </para>
/// </remarks>
/// <param name="Game">The game's entry, as the file had it.</param>
/// <param name="AddOns">Its add-ons' entries, as the file had them.</param>
public sealed record AGameNotFound(ProjectEntry Game, IReadOnlyList<ProjectEntry> AddOns)
{
    /// <summary>The name it goes by: the one the file kept, or else its folder's.</summary>
    public string Name => Game.Name is { Length: > 0 } named
        ? named
        : System.IO.Path.GetFileName(Game.Folder.TrimEnd('\\', '/'));

    /// <summary>Where the project left it.</summary>
    public string Folder => Game.Folder;

    /// <summary>
    /// Why its folder is not a game any more, when the folder itself is where
    /// it was: emptied, or one Windows will not open. Null when it is gone.
    /// </summary>
    public Refusal? CannotBeRead { get; init; }

    /// <summary>What its row says of that, or null.</summary>
    public string? WhyNot => CannotBeRead is null
        ? null
        : $"The folder is there, but it could not be read as a game: {CannotBeRead.Headline}.";

    /// <summary>
    /// Where the games before it on the list were, so that it goes back in
    /// its own place when it is found. Nothing when nobody knows, and then it
    /// goes at the end.
    /// </summary>
    public IReadOnlyList<string>? After { get; init; }

    /// <summary>
    /// A game that was on the list and whose folder has gone since, as a
    /// project file would have had it, so it can wait in red like one a
    /// project did not find.
    /// </summary>
    /// <remarks>
    /// xniwo, on discwright#98, 20 December 2026: a game removed while it is
    /// on the list stopped the build without saying which, and a preview said
    /// nothing at all. The same entries a save writes for it, so finding it
    /// again and writing it back go the road they already go.
    /// </remarks>
    /// <param name="game">The game, as it was on the list.</param>
    /// <param name="itsAddOns">The add-ons that belonged to it.</param>
    /// <param name="keptForIt">What a save was keeping for it though it had gone already.</param>
    public static AGameNotFound Of(GameFolder game, IEnumerable<AddOn> itsAddOns, IEnumerable<KeptThoughGone> keptForIt)
    {
        ArgumentNullException.ThrowIfNull(game);
        KeptThoughGone[] kept = [.. keptForIt];

        return new AGameNotFound(
            new ProjectEntry(
                game.Path,
                game.Name,
                game.MatchName,
                game.Installer is null ? null : System.IO.Path.Combine(game.Path, game.Installer.RelativePath),
                IsAnAddOn: false,
                BelongsTo: -1,
                WasAGogDownload: game.Kind == GameKind.GogInstaller,
                Own: [.. game.OwnOrNone, .. kept.Where(each => each.Own is not null).Select(each => each.Own!)],
                Beside: TheProjectAsJson.WhatIsBesideTheInstallerOf(game, kept),
                LeftOff: game.LeftOff,
                StartedBy: game.WhatStartsIt)
            {
                Under = game.Under,
                InstallerWasChosen = game.InstallerWasChosen
            },
            [
                .. itsAddOns.Select(addOn => new ProjectEntry(
                    System.IO.Path.GetDirectoryName(addOn.Path) ?? addOn.Path, addOn.Name, addOn.Name, addOn.Path,
                    IsAnAddOn: true, BelongsTo: 0, WasAGogDownload: true)),
                .. kept.Where(each => each.AddOn is not null).Select(each => each.AddOn!)
            ]);
    }
}

/// <summary>A game that was not found, read again from where it is now.</summary>
/// <param name="Game">The game, read from its new folder, under the name the file kept.</param>
/// <param name="AddOns">Its add-ons that were found, each belonging to game 0.</param>
/// <param name="StillGone">What belonged to it and was not found beside it.</param>
public sealed record AGameFoundAgain(GameFolder Game, IReadOnlyList<AddOn> AddOns, IReadOnlyList<string> StillGone)
{
    /// <summary>What is still gone, as the file had it, so a save writes it back.</summary>
    public IReadOnlyList<KeptThoughGone> Kept { get; init; } = [];
}
