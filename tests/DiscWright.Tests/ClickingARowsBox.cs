using System.Xml.Linq;

using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// A click on a row's tick box, folder or file, takes it off or puts it on.
/// </summary>
/// <remarks>
/// In 2.1.0 a ticked folder clicked stayed ticked: WPF's three-state box went
/// to mixed, and the row read mixed as all on. Found from xniwo's comment on
/// discwright#98, 12 December 2026, and measured on the test machine.
/// </remarks>
public class ClickingARowsBox
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(null, true)]
    public void A_click_takes_a_ticked_row_off_and_puts_any_other_on(bool? now, bool after) =>
        Assert.Equal(after, AThingOnTheDisc.WhatAClickMakes(now));

    [Fact]
    public void A_ticked_folder_clicked_comes_off_with_everything_in_it()
    {
        AThingOnTheDisc folder = AFolderOfThree();

        folder.IsOn = AThingOnTheDisc.WhatAClickMakes(folder.IsOn);

        Assert.False(folder.IsOn);
        Assert.All(folder.Inside, each => Assert.False(each.IsOn));
    }

    [Fact]
    public void A_folder_with_some_left_out_clicked_goes_all_on()
    {
        AThingOnTheDisc folder = AFolderOfThree();
        folder.Inside[1].IsOn = false;
        Assert.Null(folder.IsOn);

        folder.IsOn = AThingOnTheDisc.WhatAClickMakes(folder.IsOn);

        Assert.True(folder.IsOn);
        Assert.All(folder.Inside, each => Assert.True(each.IsOn));
    }

    [Fact]
    public void A_folder_taken_off_clicked_goes_back_on()
    {
        AThingOnTheDisc folder = AFolderOfThree();
        folder.IsOn = false;

        folder.IsOn = AThingOnTheDisc.WhatAClickMakes(folder.IsOn);

        Assert.True(folder.IsOn);
    }

    [Fact]
    public void The_list_s_rows_wear_the_box_that_asks_that()
    {
        // The box is the window's, which nothing here can reference, so what
        // is asked of it is that the list uses it, and that it asks the rule.
        XNamespace app = "clr-namespace:DiscWright.App";
        XDocument window = XDocument.Load(Repository.File("src", "DiscWright.App", "TheListOfGames.xaml"));

        XElement box = Assert.Single(window.Descendants(app + "ABoxThatGoesOnOrOff"));
        Assert.Equal("{Binding IsOn, Mode=TwoWay}", (string?)box.Attribute("IsChecked"));
        Assert.DoesNotContain(window.Descendants(), each => each.Name.LocalName == "CheckBox" && each.Attribute("IsThreeState") is not null);

        string code = File.ReadAllText(Repository.File("src", "DiscWright.App", "ABoxThatGoesOnOrOff.cs"));
        Assert.Contains("protected override void OnToggle()", code, StringComparison.Ordinal);
        Assert.Contains("SetCurrentValue(IsCheckedProperty, AThingOnTheDisc.WhatAClickMakes(IsChecked))", code, StringComparison.Ordinal);
    }

    private static AThingOnTheDisc AFolderOfThree()
    {
        AThingOnTheDisc folder = new("data", 0, null, "data");

        foreach (string name in new[] { "a.txt", "b.txt", "c.txt" })
        {
            folder.Holding(new AThingOnTheDisc(name, 10, null, Path.Combine("data", name)));
        }

        return folder;
    }
}
