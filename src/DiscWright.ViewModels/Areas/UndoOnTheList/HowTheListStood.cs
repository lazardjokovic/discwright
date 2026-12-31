using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>One game as it stood: what was found, its row, and what of it was not ticked.</summary>
/// <param name="Game">The game as found, under the name it had then.</param>
/// <param name="Row">
/// Its branch of the tree. The branch itself, so a game put back has open
/// what it had open.
/// </param>
/// <param name="Off">The rows under it that were not ticked.</param>
internal sealed record AGameAsItStood(GameFolder Game, AThingOnTheDisc Row, IReadOnlySet<AThingOnTheDisc> Off)
{
    /// <summary>Whether nothing about the game is different, whichever rows it is drawn in.</summary>
    internal bool IsTheSameAs(AGameAsItStood other) =>
        (ReferenceEquals(Game, other.Game) || TheSameGame(Game, other.Game)) && TheSameTicks(other);

    private static bool TheSameGame(GameFolder one, GameFolder other) =>
        string.Equals(one.Path, other.Path, StringComparison.OrdinalIgnoreCase)
        && one.Name == other.Name
        && one.Under == other.Under
        && one.Kind == other.Kind
        && one.Installer == other.Installer
        && one.Files.SequenceEqual(other.Files)
        && one.OwnOrNone.SequenceEqual(other.OwnOrNone);

    // By the rows themselves when they are the same rows, and by where each
    // is when the branch was built again: that makes new rows of old things.
    private bool TheSameTicks(AGameAsItStood other) =>
        ReferenceEquals(Row, other.Row)
            ? Off.SetEquals(other.Off)
            : Off.Count == other.Off.Count
              && Off.Select(each => each.ItsPath).ToHashSet(StringComparer.OrdinalIgnoreCase)
                  .SetEquals(other.Off.Select(each => each.ItsPath));
}

/// <summary>
/// The whole list as it stood at one moment: the games in their order, what
/// is attached to them, the red rows, and what the disc was called.
/// </summary>
internal sealed record HowTheListStood(
    IReadOnlyList<AGameAsItStood> Games,
    IReadOnlyList<AddOn> AddOns,
    IReadOnlyList<string> Loose,
    IReadOnlyList<AGameNotFound> NotFound,
    IReadOnlyList<AsItStood> Others,
    string Label,
    string Folder)
{
    /// <summary>
    /// Whether nothing somebody would call a change to the list lies between
    /// the two. What the disc is called is not the list's.
    /// </summary>
    internal bool IsTheSameAs(HowTheListStood other) =>
        Games.Count == other.Games.Count
        && Games.Zip(other.Games).All(pair => pair.First.IsTheSameAs(pair.Second))
        && AddOns.Count == other.AddOns.Count
        && AddOns.Zip(other.AddOns).All(pair => TheSameAddOn(pair.First, pair.Second))
        && Loose.SequenceEqual(other.Loose, StringComparer.OrdinalIgnoreCase)
        && WhatCounts.SequenceEqual(other.WhatCounts, ReferenceEqualityComparer.Instance);

    /// <summary>The manuals, extras and add-ons not found, that a save still writes back.</summary>
    internal IEnumerable<KeptThoughGone> Kept => WhatCounts.OfType<KeptThoughGone>();

    private IEnumerable<object> WhatCounts => Others.SelectMany(each => each.WhatCounts);

    /// <summary>
    /// Whether a game went by itself between this and what came after: one
    /// that is red now and was not. Nobody presses anything for that. Its
    /// folder is not there any more, and undoing it would only list a game
    /// that cannot be read.
    /// </summary>
    internal bool AGameWentBefore(HowTheListStood after) =>
        after.NotFound.Any(each => !NotFound.Contains(each, ReferenceEqualityComparer.Instance));

    internal static bool TheSameAddOn(AddOn one, AddOn other) =>
        one.BelongsTo == other.BelongsTo
        && string.Equals(one.Path, other.Path, StringComparison.OrdinalIgnoreCase)
        && one.Name == other.Name
        && one.IsFiles == other.IsFiles
        && one.PartsOrNone.SequenceEqual(other.PartsOrNone);
}
