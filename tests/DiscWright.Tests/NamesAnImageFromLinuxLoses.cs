using DiscWright.Core;

namespace DiscWright.Tests;

/// <summary>
/// The names an image made on Linux does not keep, each as Windows 11 read it
/// back on 2 January 2027.
/// </summary>
public sealed class NamesAnImageFromLinuxLoses
{
    [Theory]
    [InlineData("setup_duke (64bit).exe")]
    [InlineData("plus+ =,[]{}~!@#$%^&().txt")]
    [InlineData("Caf\u00e9 \u0104\u0141 \u65e5\u672c.txt")]
    [InlineData("game \ud83c\udfae.txt")]
    public void Most_names_come_back_as_they_were(string name) => Assert.Null(NamesAnIsoImageLoses.Why(name));

    [Fact]
    public void A_name_is_kept_up_to_103_characters()
    {
        Assert.Null(NamesAnIsoImageLoses.Why(new string('a', 103)));
        Assert.Equal(
            "is 104 characters long, and an image made on this system holds 103",
            NamesAnIsoImageLoses.Why(new string('a', 104)));
    }

    [Fact]
    public void A_semicolon_is_not_kept() =>
        Assert.Equal("has ; in its name, which an image made on this system cannot hold", NamesAnIsoImageLoses.Why("a;b.txt"));

    [Fact]
    public void They_are_said_with_the_others_and_only_where_asked()
    {
        string[] files = ["Data;1/one.txt", "Data;1/two.txt", "what?.txt"];

        Assert.Equal(["what?.txt"], NamesWindowsCannotOpen.In(files).Select(each => each.RelativePath));
        Assert.Equal(["Data;1", "what?.txt"], NamesWindowsCannotOpen.In(files, NamesAnIsoImageLoses.Why).Select(each => each.RelativePath));
    }

    [Fact]
    public void On_Windows_a_folder_on_the_disc_keeps_its_semicolon() =>
        Assert.Equal("Steins;Gate", OnTheDisc.Tidied("Steins;Gate"));
}
