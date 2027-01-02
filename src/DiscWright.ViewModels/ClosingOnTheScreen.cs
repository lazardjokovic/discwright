using DiscWright.ViewModels.Areas;

namespace DiscWright.ViewModels;

/// <summary>
/// Closing during a run, joined to everything on the screen that runs.
/// </summary>
/// <remarks>
/// Outside the areas and outside the screen, like <see cref="AStickOnTheScreen"/>.
/// Something new that runs is added to this list, and then closing asks about
/// it too, in the words it has for it.
/// </remarks>
public static class ClosingOnTheScreen
{
    /// <summary>The area, handed every run there is.</summary>
    public static ClosingDuringARun Of(MakeADisc screen, CopyingToAStick copying)
    {
        ArgumentNullException.ThrowIfNull(screen);

        return new([screen.Building, screen.Burning, screen.Erasing, copying]);
    }
}
