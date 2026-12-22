using DiscWright.Core;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// A picture kept to the main menu or to the games' screens, as the app
/// keeps it between the page that arranges and the disc. One the size of the
/// menu on the games' screens is a second background.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "DW could have a different
/// background for the main menu and game menu."
/// </remarks>
public sealed class APictureKeptToAScreen
{
    [Theory]
    [InlineData("list")]
    [InlineData("games")]
    public void What_the_page_wrote_is_read_and_written_again_as_it_was(string on)
    {
        MenuDesign read = MenuDesign.Read("{\"format\": 2, \"pictures\": [{\"file\": \"a.png\", \"left\": 0, \"top\": 0, \"width\": 760, \"height\": 480, \"shownOn\": \"" + on + "\"}]}")!;

        Assert.Equal(on, Assert.Single(read.PicturesOrNone).ShownOnTidied);
        Assert.Contains("\"shownOn\": \"" + on + "\"", read.Written(), StringComparison.Ordinal);
        Assert.Equal(read, MenuDesign.Read(read.Written()));
        Assert.Equal(MenuDesign.TheNewestFormat, read.TheFormatItNeeds);
    }

    [Theory]
    [InlineData("\"menu\"")]
    [InlineData("\"List\"")]
    [InlineData("3")]
    [InlineData("null")]
    public void Anything_else_is_every_screen_and_written_as_it_always_was(string said)
    {
        MenuDesign read = MenuDesign.Read("{\"format\": 1, \"pictures\": [{\"file\": \"a.png\", \"left\": 0, \"top\": 0, \"width\": 30, \"height\": 40, \"shownOn\": " + said + "}]}")!;

        Assert.Null(Assert.Single(read.PicturesOrNone).ShownOnTidied);
        Assert.DoesNotContain("shownOn", read.Written(), StringComparison.Ordinal);
        Assert.Equal(1, read.TheFormatItNeeds);
    }

    [Fact]
    public void Tidying_keeps_a_screen_and_lets_go_of_anything_else()
    {
        MenuDesign kept = new(Pictures: [new DesignPicture("a.png", 0, 0, 30, 40, ShownOn: "games")]);
        MenuDesign odd = new(Pictures: [new DesignPicture("a.png", 0, 0, 30, 40, ShownOn: "somewhere")]);

        Assert.Equal("games", Assert.Single(kept.Tidied().PicturesOrNone).ShownOn);
        Assert.Null(Assert.Single(odd.Tidied().PicturesOrNone).ShownOn);
        Assert.NotEqual(new MenuDesign(Pictures: [new DesignPicture("a.png", 0, 0, 30, 40)]), kept);
    }
}
