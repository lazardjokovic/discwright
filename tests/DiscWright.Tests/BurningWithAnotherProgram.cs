using System.Xml.Linq;

namespace DiscWright.Tests;

/// <summary>
/// "Burn with...": the image handed to a program of somebody's own, which
/// Windows asks for. discwright#98.
/// </summary>
/// <remarks>
/// The box is Windows' and no test can press it. What is held here is what
/// would be wrong without anybody noticing: that it is asked to run what is
/// chosen and never to make it the default. The link is hidden for now, and
/// what is behind it is kept right for the day it is shown again.
/// </remarks>
public class BurningWithAnotherProgram
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    private static string Code(params string[] at) => File.ReadAllText(Repository.File(["src", .. at])).Replace("\r\n", "\n", StringComparison.Ordinal);

    [Fact]
    public void Windows_is_asked_to_run_it_and_not_to_make_it_the_default()
    {
        string code = Code("DiscWright.Platform", "OpeningWith.cs");

        Assert.Contains("private const int RunIt = 0x4;", code, StringComparison.Ordinal);
        Assert.Contains("private const int NoAlways = 0x20;", code, StringComparison.Ordinal);

        // And never 0x1 or 0x2, which offer "Always" and do it.
        Assert.Contains("Flags = RunIt | NoAlways }", code, StringComparison.Ordinal);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(code, "Flags = "));

        // On a thread of its own, or the window is "not responding" while
        // somebody chooses, which is how it was first tried.
        Assert.Contains("asking.SetApartmentState(ApartmentState.STA);", code, StringComparison.Ordinal);
    }

    [Fact]
    public void It_hands_over_the_image_and_asks_which_when_there_are_several()
    {
        string code = Code("DiscWright.App", "BurnWithLink.xaml.cs");

        Assert.Contains("images.Count == 1\n            ? images[0]\n            : PickOne.From(", code, StringComparison.Ordinal);
        Assert.Contains("await OpeningWith.AProgramOfTheirs(new WindowInteropHelper(window).Handle, image)", code, StringComparison.Ordinal);
    }

    /// <summary>
    /// Hidden until people ask for it: no link, no gap where it stood, and
    /// no stop for Tab. This goes when the Visibility in TheFoot does.
    /// </summary>
    [Fact]
    public void It_is_not_offered_for_now()
    {
        XDocument foot = XDocument.Load(Repository.File("src", "DiscWright.App", "TheFoot.xaml"));
        XElement link = Assert.Single(foot.Descendants(), each => each.Name.LocalName == "BurnWithLink");

        Assert.Equal("Collapsed", (string?)link.Attribute("Visibility"));
    }

    /// <summary>Right under the button it is another way of doing, and the buttons still in one line.</summary>
    [Fact]
    public void Its_place_is_under_Burn_to_a_disc()
    {
        XDocument foot = XDocument.Load(Repository.File("src", "DiscWright.App", "TheFoot.xaml"));
        XElement link = Assert.Single(foot.Descendants(), each => each.Name.LocalName == "BurnWithLink");
        XElement[] buttons = [.. link.Parent!.Elements(Wpf + "Button")];

        Assert.Equal(
            ["EraseADisc", "BurnIt", "StopTheBuild", "MakeTheDisc"],
            buttons.Select(each => (string?)each.Attribute("AutomationProperties.AutomationId")));
        Assert.Equal([null, "1", "2", "3"], buttons.Select(each => (string?)each.Attribute("Grid.Column")));
        Assert.All(buttons, each => Assert.Null(each.Attribute("Grid.Row")));
        Assert.Equal(("1", "1"), ((string?)link.Attribute("Grid.Row"), (string?)link.Attribute("Grid.Column")));
    }
}
