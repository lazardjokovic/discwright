using DiscWright.Core;
using DiscWright.ViewModels.Areas;

namespace DiscWright.ViewModels;

/// <summary>
/// Checking that every file is still there, joined to the screen it is
/// offered on.
/// </summary>
/// <remarks>
/// Outside the areas and outside the screen, as <see cref="AStickOnTheScreen"/>
/// is, because the screen is never to grow and an area never names it.
/// </remarks>
public static class AFileCheckOnTheScreen
{
    /// <summary>The area, handed what it reads from this screen and what it says back.</summary>
    /// <param name="screen">The screen.</param>
    /// <param name="fileThere">Whether a file is there.</param>
    /// <param name="folderThere">Whether a folder is.</param>
    /// <param name="howBig">The size of a file that is there.</param>
    /// <param name="write">Writes into the log.</param>
    public static CheckingTheFiles Of(MakeADisc screen, Func<string, bool> fileThere, Func<string, bool> folderThere, Func<string, long> howBig, Action<string> write)
    {
        CheckingTheFiles checking = new(
            () => AsItIsNow(screen.AsAProject()),
            (disc, far, stop) => WhatIsStillThere.On(disc, fileThere, folderThere, howBig, far, stop),
            () => screen.NothingIsRunning && screen.HasAnythingOnIt,
            () => screen.Reopening.AGameHasGone(),
            write);

        // What is on it is said again for many a reason, and only another
        // answer means that the list is another.
        string? was = screen.WhatIsOnIt;

        screen.PropertyChanged += (_, said) =>
        {
            if (said.PropertyName is nameof(MakeADisc.WhatIsOnIt) or nameof(MakeADisc.HasAnythingOnIt) && screen.WhatIsOnIt != was)
            {
                was = screen.WhatIsOnIt;
                checking.TheListChanged();
            }
            else if (said.PropertyName == nameof(MakeADisc.NothingIsRunning))
            {
                checking.TellWhetherItCanBePressed();
            }
        };

        // One that was named may be a manual or a picture, and choosing
        // another is what somebody does about it.
        screen.MusicAndExtras.PropertyChanged += (_, _) => checking.TheListChanged();
        screen.Artwork.PropertyChanged += (_, _) => checking.TheListChanged();

        return checking;
    }

    /// <summary>
    /// The disc with lists of its own: it is looked through away from the
    /// window, which goes on adding games and taking them off meanwhile.
    /// </summary>
    private static DiscProject AsItIsNow(DiscProject disc) => disc with
    {
        Games = [.. disc.Games],
        AddOns = disc.AddOns is null ? null : [.. disc.AddOns],
        Extras = disc.Extras is null ? null : disc.Extras with { LooseItems = [.. disc.Extras.Loose] }
    };
}
