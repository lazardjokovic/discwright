using Avalonia.Controls;

using DiscWright.ViewModels;

namespace DiscWright.LinuxApp;

/// <summary>
/// The tick box on a row, which a click turns on or off and never into the
/// mixed state: see its twin in the Windows app.
/// </summary>
public sealed class ABoxThatGoesOnOrOff : CheckBox
{
    /// <summary>Drawn as any other tick box.</summary>
    protected override Type StyleKeyOverride => typeof(CheckBox);

    protected override void Toggle() =>
        SetCurrentValue(IsCheckedProperty, AThingOnTheDisc.WhatAClickMakes(IsChecked));
}
