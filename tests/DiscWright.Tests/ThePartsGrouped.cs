using DiscWright.Core;

using Xunit;

namespace DiscWright.Tests;

/// <summary>
/// Parts of a menu somebody grouped, as the app keeps them between the page
/// that arranges, the project and a template, and off every disc.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "Also consider a manual
/// group-ungroup option."
/// </remarks>
public sealed class ThePartsGrouped
{
    private static readonly DesignPicture One = new("one.png", 1, 2, 30, 40), Two = new("two.png", 5, 6, 30, 40);

    [Fact]
    public void Groups_are_written_and_read_again_and_count_as_a_change()
    {
        MenuDesign design = new(Pictures: [One, Two], Groups: ["panel picture1", "corner icon.sound"]);
        MenuDesign read = MenuDesign.Read(design.Written())!;

        Assert.Equal(design.Groups, read.Groups);
        Assert.Equal(design, read);
        Assert.NotEqual(design, design with { Groups = null });
        Assert.NotEqual(design, design with { Groups = ["panel picture0", "corner icon.sound"] });
        Assert.DoesNotContain("groups", (design with { Groups = null }).Written(), StringComparison.Ordinal);
    }

    [Fact]
    public void Grouping_alone_is_something_to_keep_and_nothing_a_disc_carries()
    {
        MenuDesign design = new(Groups: ["heading corner"], LineIn: MenuDesign.LineInItsCorner);

        Assert.NotNull(design.OrNothingWhenPlain());
        Assert.Null(design.AsADiscCarriesIt().OrNothingWhenPlain());
    }

    [Fact]
    public void An_older_app_still_opens_a_design_with_groups()
    {
        // Nothing is drawn by them, so there is nothing it would draw wrong.
        Assert.Equal(1, new MenuDesign(Groups: ["heading corner"]).TheFormatItNeeds);
    }

    [Theory]
    [InlineData("panel heading|corner list", "panel heading|corner list")]
    [InlineData("panel heading panel|heading list corner", "panel heading|list corner")]
    [InlineData("panel nonsense|heading", "")]
    [InlineData("picture0 picture2|picture1 panel", "picture0 picture1")]
    [InlineData("picture9 panel heading|picture picture-1 picture100", "panel heading")]
    [InlineData("icon.sound icon.nobody icon.close", "icon.sound icon.close")]
    public void Only_parts_there_are_each_in_one_group_and_none_alone(string given, string kept)
    {
        // The second picture has no name and is not taken, so the third
        // becomes the second and the group follows it.
        MenuDesign tidy = new MenuDesign(Pictures: [One, new DesignPicture("", 1, 2, 30, 40), Two], Groups: given.Split('|')).Tidied();

        Assert.Equal(kept, string.Join('|', tidy.Groups ?? []));
        Assert.Equal(tidy, tidy.Tidied());
    }

    [Theory]
    [InlineData("{\"groups\": \"panel heading\"}")]
    [InlineData("{\"groups\": [7, null, {}, [\"panel heading\"]]}")]
    public void Groups_that_are_not_a_list_of_words_are_none(string file)
    {
        Assert.Null(MenuDesign.Read(file));
    }
}
