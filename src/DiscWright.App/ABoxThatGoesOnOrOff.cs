using System.Windows.Controls;

using DiscWright.ViewModels;

namespace DiscWright.App;

/// <summary>
/// The tick box on a row of what goes on the disc, which a click turns on or
/// off and never into the mixed state.
/// </summary>
/// <remarks>
/// A folder's box has to show mixed when some of it is left out, which needs
/// WPF's three-state box, and that box's own click goes ticked, mixed, off.
/// Mixed is not something anybody sets; the row read it as all on, so a
/// ticked folder clicked stayed ticked. What a click makes is decided by
/// <see cref="AThingOnTheDisc.WhatAClickMakes"/>, where a test can reach it.
/// </remarks>
internal sealed class ABoxThatGoesOnOrOff : CheckBox
{
    protected override void OnToggle() =>
        SetCurrentValue(IsCheckedProperty, AThingOnTheDisc.WhatAClickMakes(IsChecked));
}
