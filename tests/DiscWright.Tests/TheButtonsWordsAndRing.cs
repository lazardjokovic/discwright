using DiscWright.Core;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// The games' words, the ring a lit button wears and how thick it is, as the
/// app keeps them between the page that arranges and the disc.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "A game's text colour in the menu
/// could have a different colour to it's box border", a border colour "for
/// any menu option when highlighted", and its thickness. The page writes the
/// design; the app reads it into the project and writes it into the disc's
/// page, so a field the app does not carry never reaches a disc.
/// </remarks>
public sealed class TheButtonsWordsAndRing
{
    [Fact]
    public void What_the_page_wrote_is_read_and_written_again_as_it_was()
    {
        MenuDesign read = MenuDesign.Read(
            """{"format": 1, "buttons": {"height": 38, "edge": "#123456", "words": "#ff8800", "lit": "#00ff66", "litWidth": 3}}""")!;

        Assert.Equal("#ff8800", read.Buttons!.Words);
        Assert.Equal("#00ff66", read.Buttons.Lit);
        Assert.Equal(3, read.Buttons.LitWidth);
        Assert.Equal(read, MenuDesign.Read(read.Written()));
    }

    [Fact]
    public void A_design_that_never_said_them_is_written_as_it_always_was()
    {
        MenuDesign read = MenuDesign.Read("""{"format": 1, "buttons": {"height": 38}}""")!;
        string written = read.Written();

        Assert.Null(read.Buttons!.Words);
        Assert.Null(read.Buttons.Lit);
        Assert.Equal(1, read.Buttons.LitWidth);
        Assert.DoesNotContain("\"words\"", written, StringComparison.Ordinal);
        Assert.DoesNotContain("\"lit\"", written, StringComparison.Ordinal);
        Assert.DoesNotContain("\"litWidth\"", written, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "", 1, null, null, 1)]
    [InlineData("orange", "bright", 0, null, null, 1)]
    [InlineData("#FF8800", "#00FF66", 9, "#ff8800", "#00ff66", 4)]
    public void Tidied_a_word_that_is_no_colour_is_none_and_the_ring_is_one_to_four(
        string words, string lit, int width, string? wordsAfter, string? litAfter, int widthAfter)
    {
        DesignButtons tidied = new MenuDesign(Buttons: new DesignButtons(Words: words, Lit: lit, LitWidth: width)).Tidied().Buttons!;

        Assert.Equal(wordsAfter, tidied.Words);
        Assert.Equal(litAfter, tidied.Lit);
        Assert.Equal(widthAfter, tidied.LitWidth);
    }

    [Fact]
    public void The_widest_ring_is_the_pages()
    {
        string design = File.ReadAllText(TheMenusFiles.AsBuilt("design.js"));

        Assert.Contains("var LIT_WIDEST = " + DesignButtons.LitWidest + ";", design, StringComparison.Ordinal);
    }
}
