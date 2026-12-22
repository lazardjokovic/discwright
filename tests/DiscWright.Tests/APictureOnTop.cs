using DiscWright.Core;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// A picture drawn on top of everything, as the app keeps it between the
/// page that arranges and the disc.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "A way to keep the editor 'added
/// image' on top".
/// </remarks>
public sealed class APictureOnTop
{
    private const string OnTop = """{"format": 2, "pictures": [{"file": "a.png", "left": 10, "top": 20, "width": 30, "height": 40, "onTop": true}]}""";

    [Fact]
    public void What_the_page_wrote_is_read_and_written_again_as_it_was()
    {
        MenuDesign read = MenuDesign.Read(OnTop)!;

        Assert.True(Assert.Single(read.PicturesOrNone).OnTop);
        Assert.Contains("\"onTop\": true", read.Written(), StringComparison.Ordinal);
        Assert.Equal(read, MenuDesign.Read(read.Written()));
    }

    [Fact]
    public void A_picture_that_never_said_is_behind_and_written_as_it_always_was()
    {
        MenuDesign read = MenuDesign.Read("""{"format": 1, "pictures": [{"file": "a.png", "left": 10, "top": 20, "width": 30, "height": 40}]}""")!;

        Assert.False(Assert.Single(read.PicturesOrNone).OnTop);
        Assert.DoesNotContain("\"onTop\"", read.Written(), StringComparison.Ordinal);
        Assert.Equal(1, read.TheFormatItNeeds);
    }

    [Fact]
    public void On_top_is_written_as_the_newer_format_and_kept_by_tidying()
    {
        MenuDesign design = new(Pictures: [new DesignPicture("a.png", 10, 20, 30, 40, OnTop: true)]);

        Assert.Equal(MenuDesign.TheNewestFormat, design.TheFormatItNeeds);
        Assert.True(Assert.Single(design.Tidied().PicturesOrNone).OnTop);
        Assert.NotEqual(new MenuDesign(Pictures: [new DesignPicture("a.png", 10, 20, 30, 40)]), design);
    }
}
