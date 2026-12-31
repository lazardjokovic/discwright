namespace DiscWright.Core;

/// <summary>
/// One game's screen laid out for that game alone. xniwo, discwright#98,
/// asked for a layout for each game; the page's ofGames.
/// </summary>
/// <param name="Game">The name the menu knows the game by, whatever it is called there: <see cref="DesignPicture.Game"/>, the same.</param>
/// <param name="Places">Where the parts sit on its screen, and nothing else: <see cref="MenuDesign.OnlyItsPlaces"/>.</param>
public sealed record DesignOfAGame(string Game, MenuDesign Places)
{
    /// <summary>Each game once, by a name a game can have, and no more than a menu holds pictures: the page's theOwnPlacesOfGames.</summary>
    internal static IReadOnlyList<DesignOfAGame>? Tidied(IReadOnlyList<DesignOfAGame>? given)
    {
        HashSet<string> had = new(StringComparer.Ordinal);

        DesignOfAGame[] tidy = [.. (given ?? [])
            .Where(own => !string.IsNullOrWhiteSpace(own.Game) && own.Game.Length <= DesignPicture.LongestName && had.Add(own.Game))
            .Take(MenuDesign.MostPictures)
            .Select(own => own with { Places = own.Places.OnlyItsPlaces() })];

        return tidy.Length == 0 ? null : tidy;
    }
}
