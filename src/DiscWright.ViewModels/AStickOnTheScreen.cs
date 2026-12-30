using DiscWright.Core;
using DiscWright.ViewModels.Areas;

namespace DiscWright.ViewModels;

/// <summary>
/// Copying to a USB stick, joined to the screen it is offered on.
/// </summary>
/// <remarks>
/// Outside the areas and outside the screen, because the screen is never to
/// grow and an area never names it.
/// </remarks>
public static class AStickOnTheScreen
{
    /// <summary>The area, handed what it reads from this screen and what it says back.</summary>
    public static CopyingToAStick Of(MakeADisc screen, ISticks sticks, IOpenImages images)
    {
        CopyingToAStick copying = new(
            sticks, images, screen.Work,
            () => screen.Burning.TheImages.Count > 0,
            () => screen.Label,
            screen.Say,
            screen.Started);

        // The images are burning's, and whether anything runs is the work's,
        // which every kind of run says.
        screen.Burning.PropertyChanged += (_, said) => TellWhen(said.PropertyName == nameof(BurningADisc.TheImages));
        screen.Work.PropertyChanged += (_, said) => TellWhen(said.PropertyName == nameof(TheWork.IsWorking));

        void TellWhen(bool itMatters)
        {
            if (itMatters)
            {
                copying.TellCanCopy();
            }
        }

        return copying;
    }
}
