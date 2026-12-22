using DiscWright.Core;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The screens faded in and the buttons pushed in, as the app keeps them
/// between the page that arranges and the disc.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "A visual selection effect for
/// when you go back and fourth between menu screens ... eg a simple fade",
/// and "There could be a separate visual effect option even for buttons".
/// </remarks>
public sealed class TheFadeAndThePush
{
    [Fact]
    public void What_the_page_wrote_is_read_and_written_again_as_it_was()
    {
        MenuDesign read = MenuDesign.Read("""{"format": 2, "fade": true, "buttons": {"height": 38, "pushed": true}}""")!;

        Assert.True(read.Fade);
        Assert.True(read.Buttons!.Pushed);
        Assert.Contains("\"fade\": true", read.Written(), StringComparison.Ordinal);
        Assert.Contains("\"pushed\": true", read.Written(), StringComparison.Ordinal);
        Assert.Equal(read, MenuDesign.Read(read.Written()));
    }

    [Fact]
    public void A_design_that_never_said_is_written_as_it_always_was()
    {
        MenuDesign read = MenuDesign.Read("""{"format": 1, "buttons": {"height": 38}}""")!;

        Assert.False(read.Fade);
        Assert.False(read.Buttons!.Pushed);
        Assert.DoesNotContain("\"fade\"", read.Written(), StringComparison.Ordinal);
        Assert.DoesNotContain("\"pushed\"", read.Written(), StringComparison.Ordinal);
        Assert.Equal(1, read.TheFormatItNeeds);
    }

    [Fact]
    public void Either_is_written_as_the_newer_format()
    {
        Assert.Equal(MenuDesign.TheNewestFormat, new MenuDesign(Fade: true).TheFormatItNeeds);
        Assert.Equal(MenuDesign.TheNewestFormat, new MenuDesign(Buttons: new DesignButtons(Pushed: true)).TheFormatItNeeds);
        Assert.Equal(1, new MenuDesign(Buttons: new DesignButtons()).TheFormatItNeeds);
    }

    [Fact]
    public void Tidying_keeps_them_and_two_designs_that_differ_only_in_them_are_two()
    {
        Assert.True(new MenuDesign(Fade: true).Tidied().Fade);
        Assert.True(new MenuDesign(Buttons: new DesignButtons(Pushed: true)).Tidied().Buttons!.Pushed);
        Assert.NotEqual(new MenuDesign(), new MenuDesign(Fade: true));
        Assert.NotEqual(new MenuDesign(Buttons: new DesignButtons()), new MenuDesign(Buttons: new DesignButtons(Pushed: true)));
        Assert.NotNull(new MenuDesign(Fade: true).OrNothingWhenPlain());
    }
}
