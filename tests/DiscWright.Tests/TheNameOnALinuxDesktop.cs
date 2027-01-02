using DiscWright.Core;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// The tick for the disc's name and icon on a Linux desktop, on the screen
/// and in the project file: who is offered it, and that whoever is not makes
/// the disc they always made.
/// </summary>
/// <remarks>
/// What is then written onto the disc is <c>ADiscNamedForLinux</c>, which
/// draws and reads pictures and so runs on Linux.
/// </remarks>
public class TheNameOnALinuxDesktop
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_new_disc_starts_with_it_where_it_is_offered_and_nowhere_else(bool offered)
    {
        MakeADisc screen = AScreenOverAFolder.Of("out", offered);

        Assert.Equal(offered, screen.OnLinux.IsNamed);
        Assert.Equal(offered, screen.AsAProject().Options.LinuxNameAndIcon);
        Assert.False(new DiscOptions().LinuxNameAndIcon);
    }

    [Fact]
    public void Taken_off_it_is_off_the_disc_and_the_window_hears_once()
    {
        MakeADisc screen = AScreenOverAFolder.Of("out", namesDiscsForLinux: true);
        int told = 0;
        screen.OnLinux.PropertyChanged += (_, _) => told++;

        screen.OnLinux.IsNamed = false;
        screen.OnLinux.IsNamed = false;

        Assert.Equal(1, told);
        Assert.Equal(new DiscOptions(), screen.Options);
    }

    [Fact]
    public void Where_it_is_not_offered_nothing_puts_it_on()
    {
        MakeADisc screen = AScreenOverAFolder.Of("out");

        screen.OnLinux.IsNamed = true;

        Assert.False(screen.AsAProject().Options.LinuxNameAndIcon);
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void A_project_opened_says_for_itself_as_far_as_it_is_offered(bool offered, bool saved, bool then)
    {
        MakeADisc screen = AScreenOverAFolder.Of("out", offered);
        List<string?> told = [];
        screen.OnLinux.PropertyChanged += (_, what) => told.Add(what.PropertyName);

        screen.OpenThis(new Reopened(
            new DiscProject("A DISC", [], new DiscOptions(Checksums: false, LinuxNameAndIcon: saved)), null, null, [], []));

        // Only this one thing of the project is ever left behind.
        Assert.Equal(new DiscOptions(Checksums: false, LinuxNameAndIcon: then), screen.Options);
        Assert.Contains(nameof(TheNameOnLinux.IsNamed), told);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_project_file_says_it_under_the_key_it_always_had(bool named)
    {
        string json = TheProjectAsJson.Of(
            new DiscProject("A DISC", [], new DiscOptions(LinuxNameAndIcon: named)), "2.6.0", "DVD5", "out", DateTimeOffset.UnixEpoch);

        Assert.Contains($"\"LinuxInfo\": {(named ? "true" : "false")}", json, StringComparison.Ordinal);
    }
}
