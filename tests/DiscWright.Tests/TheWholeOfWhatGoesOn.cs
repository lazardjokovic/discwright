using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Staging;
using DiscWright.ViewModels;
using DiscWright.ViewModels.Areas;

namespace DiscWright.Tests;

/// <summary>
/// How much goes onto the discs in all, said beside how many discs it
/// takes. xniwo, discwright#98, 8 December 2026: "it would be good to be
/// able to always view the true disc data total (which takes in all menu
/// extras) and not only the game data total ... It may just say 'one disc'
/// and show the game list total, but not the true total that includes all
/// the menu extras (checked by adding 5 GB wav audio)."
/// </summary>
/// <remarks>
/// The figure under the list is the games' files. Everything else was
/// counted in the plan, so the number of discs was right, and said only in
/// a refusal. The sums are held here to the byte, on the plan; the window
/// is held to showing what the plan says.
/// </remarks>
public class TheWholeOfWhatGoesOn
{
    /// <summary>What the menu is counted at with nothing chosen for it.</summary>
    private const long TheMenu = 2L * 1024 * 1024;

    [Fact]
    public void A_game_with_nothing_else_is_its_files_and_the_menu()
    {
        PlannedBuild planned = Planned(new DiscProject("ONE", [AGame("One", 3000)], new DiscOptions()), 10000);

        Assert.Equal(1, planned.Discs);
        Assert.Equal(3000 + TheMenu, planned.Bytes);
    }

    [Fact]
    public void Music_for_the_menu_is_counted_though_the_disc_count_does_not_move()
    {
        DiscProject project = new("ONE", [AGame("One", 3000)], new DiscOptions())
        {
            Extras = new DiscExtras(MusicPath: @"C:\music\tune.wav")
        };

        PlannedBuild planned = Planned(project, 10000);

        Assert.Equal(1, planned.Discs);
        Assert.Equal("one disc", planned.InWords);
        Assert.Equal(3000 + TheMenu + 5000, planned.Bytes);
    }

    [Fact]
    public void The_manual_and_the_extras_are_counted()
    {
        DiscProject project = new("ONE", [AGame("One", 3000)], new DiscOptions())
        {
            Extras = new DiscExtras(ManualPath: @"C:\extras\how.pdf", ExtrasFolderPath: @"C:\extras\more")
        };

        Assert.Equal(3000 + TheMenu + 300 + 700, Planned(project, 10000).Bytes);
    }

    [Fact]
    public void What_rides_every_disc_of_a_set_is_counted_for_every_disc()
    {
        // Music of 5000 leaves 4000 of each disc for files: two discs.
        DiscProject project = new("SET", [AGame("Big", 3000, 3000)], new DiscOptions())
        {
            Extras = new DiscExtras(MusicPath: @"C:\music\tune.wav")
        };

        PlannedBuild planned = Planned(project, 9000);

        Assert.Equal(2, planned.Discs);
        Assert.Equal(6000 + (2 * (TheMenu + 5000)), planned.Bytes);

        // And a manual with it, which rides every disc too.
        project = project with { Extras = project.Extras! with { ManualPath = @"C:\extras\how.pdf" } };
        planned = Planned(project, 9000);

        Assert.Equal(2, planned.Discs);
        Assert.Equal(6000 + (2 * (TheMenu + 5000 + 300)), planned.Bytes);
    }

    [Fact]
    public void A_games_own_extras_on_a_set_several_games_share_are_counted_once()
    {
        DiscProject project = new(
            "TWO",
            [
                AGame("One", 3000) with { Own = [new GameExtra(@"C:\games\One\art.zip", GameExtraKind.Extra)] },
                AGame("Two", 3000),
            ],
            new DiscOptions());

        PlannedBuild planned = Planned(project, 4000);

        Assert.Equal(2, planned.Discs);
        Assert.Single(planned.Outputs);
        Assert.Equal(3000 + 400 + 3000 + (2 * TheMenu), planned.Bytes);
    }

    [Fact]
    public void On_a_set_several_games_share_only_the_discs_own_manual_rides_every_disc()
    {
        DiscProject project = new(
            "TWO",
            [
                AGame("One", 3000) with { Own = [new GameExtra(@"C:\games\One\art.zip", GameExtraKind.Extra)] },
                AGame("Two", 3000),
            ],
            new DiscOptions())
        {
            Extras = new DiscExtras(ManualPath: @"C:\extras\how.pdf")
        };

        PlannedBuild planned = Planned(project, 4000);

        Assert.Equal(2, planned.Discs);
        Assert.Single(planned.Outputs);
        Assert.Equal(3000 + 400 + 3000 + (2 * (TheMenu + 300)), planned.Bytes);
    }

    [Fact]
    public void A_disc_for_each_game_is_each_games_own_sum()
    {
        DiscProject project = new(
            "TWO",
            [
                AGame("One", 3000) with { Own = [new GameExtra(@"C:\games\One\art.zip", GameExtraKind.Extra)] },
                AGame("Two", 3000),
            ],
            new DiscOptions { ADiscForEachGame = true })
        {
            Extras = new DiscExtras(ManualPath: @"C:\extras\how.pdf", MusicPath: @"C:\music\tune.wav")
        };

        // 9500 of room: both games and the music are more than one disc.
        PlannedBuild planned = Planned(project, 9500);

        Assert.Equal(2, planned.Outputs.Count);
        Assert.Equal(3000 + 400 + 300 + TheMenu + 5000, planned.Outputs[0].Bytes);
        Assert.Equal(3000 + 300 + TheMenu + 5000, planned.Outputs[1].Bytes);
        Assert.Equal(planned.Outputs[0].Bytes + planned.Outputs[1].Bytes, planned.Bytes);
    }

    [Fact]
    public void One_disc_is_said_against_what_the_disc_holds()
    {
        PlannedBuild planned = Planned(new DiscProject("ONE", [AGame("One", 3_000_000_000)], new DiscOptions()), 20_000_000_000, _ => 5_000_000_000);
        Medium disc = ADisc(20_000_000_000);

        Assert.Equal(
            $"About {ByteSize.Describe(3_000_000_000 + TheMenu)} with the menu and all the rest, "
                + $"of the {ByteSize.Describe(disc.Capacity)} the disc holds.",
            planned.HowMuchInWords(disc));

        // With his 5 GB of music it is another figure, on the same one disc.
        DiscProject withMusic = new("ONE", [AGame("One", 3_000_000_000)], new DiscOptions())
        {
            Extras = new DiscExtras(MusicPath: @"C:\music\tune.wav")
        };
        PlannedBuild louder = Planned(withMusic, 20_000_000_000, _ => 5_000_000_000);

        Assert.Equal("one disc", louder.InWords);
        Assert.Equal(
            $"About {ByteSize.Describe(8_000_000_000 + TheMenu)} with the menu and all the rest, "
                + $"of the {ByteSize.Describe(disc.Capacity)} the disc holds.",
            louder.HowMuchInWords(disc));
        Assert.NotEqual(planned.HowMuchInWords(disc), louder.HowMuchInWords(disc));
    }

    [Fact]
    public void Several_discs_are_said_in_all()
    {
        DiscProject project = new("SET", [AGame("Big", 3_000_000_000, 3_000_000_000)], new DiscOptions());
        PlannedBuild planned = Planned(project, 4_000_000_000);

        Assert.Equal(2, planned.Discs);
        Assert.Equal(
            $"About {ByteSize.Describe(6_000_000_000 + (2 * TheMenu))} in all, with the menu and all the rest on every disc.",
            planned.HowMuchInWords(ADisc(4_000_000_000)));
    }

    // ------------------------------------------------------------ the window

    [Fact]
    public void The_window_says_it_with_the_disc_count_and_says_it_again_when_something_is_chosen()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.OutputFolder = @"C:\out";
        screen.Medium = ADisc(2_000_000_000);

        Assert.Equal(string.Empty, screen.Plan.HowMuchThatIs);

        screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("One", 500_000_000));

        Assert.Equal("one disc", screen.Plan.WhatItWillMake);
        Assert.Equal(
            $"About {ByteSize.Describe(500_000_000 + TheMenu)} with the menu and all the rest, "
                + $"of the {ByteSize.Describe(TheMenu + 2_000_000_000)} the disc holds.",
            screen.Plan.HowMuchThatIs);

        List<string?> told = [];
        PropertyChangedEventHandler heard203 = (_, changed) => told.Add(changed.PropertyName);
        screen.PropertyChanged += heard203;
        screen.Work.PropertyChanged += heard203;
        screen.Plan.PropertyChanged += heard203;

        screen.MusicAndExtras.Music = @"C:\music\tune.wav";

        Assert.Contains(nameof(ThePlan.HowMuchThatIs), told);
    }

    [Fact]
    public void The_window_says_nothing_of_it_when_nothing_would_be_made()
    {
        MakeADisc screen = TheMainWindowWithoutAWindow.New();
        screen.OutputFolder = @"C:\out";
        screen.Medium = ADisc(2000);
        screen.Adding.Add(TheMainWindowWithoutAWindow.AGame("One", 1000));

        Assert.NotEqual(string.Empty, screen.Plan.HowMuchThatIs);

        // A file bigger than the disc, and nothing may be cut: refused.
        screen.Medium = ADisc(500);

        Assert.NotNull(screen.WhyNot);
        Assert.Equal(string.Empty, screen.Plan.WhatItWillMake);
        Assert.Equal(string.Empty, screen.Plan.HowMuchThatIs);
    }

    [Fact]
    public void The_window_has_the_line_under_what_it_will_make_and_not_while_it_works()
    {
        System.Xml.Linq.XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        System.Xml.Linq.XElement window = System.Xml.Linq.XDocument
            .Load(Repository.File("src", "DiscWright.App", "MainWindow.xaml")).Root!;

        string? Id(System.Xml.Linq.XElement each) => (string?)each.Attribute("AutomationProperties.AutomationId");

        System.Xml.Linq.XElement line = Assert.Single(window.Descendants(xaml + "TextBlock"), each => Id(each) == "HowMuchThatIs");

        Assert.Equal("{Binding Plan.HowMuchThatIs}", (string?)line.Attribute("Text"));
        Assert.Equal("{Binding Plan.HowMuchThatIs, Converter={StaticResource WhenAnything}}", (string?)line.Attribute("Visibility"));
        Assert.Equal("{Binding Work.IsWorking, Converter={StaticResource WhenNot}}", (string?)line.Parent!.Attribute("Visibility"));

        List<string?> order = [.. window.Descendants().Select(Id).Where(each => each is "WhatItWillMake" or "HowMuchThatIs" or "Doing")];

        Assert.Equal(["WhatItWillMake", "HowMuchThatIs", "Doing"], order);
    }

    // ---------------------------------------------------------------- helpers

    private static Medium ADisc(long room) => new("TEST", "a test disc", TheMenu + room);

    private static PlannedBuild Planned(DiscProject project, long room, Func<string, long>? sizeOf = null) =>
        Assert.IsType<Outcome<PlannedBuild>.Ok>(WhatWouldBeMade.For(project, ADisc(room), sizeOf ?? Sizes)).Value;

    private static long Sizes(string path) =>
        path.EndsWith("tune.wav", StringComparison.Ordinal) ? 5000
        : path.EndsWith("how.pdf", StringComparison.Ordinal) ? 300
        : path.EndsWith("more", StringComparison.Ordinal) ? 700
        : path.EndsWith("art.zip", StringComparison.Ordinal) ? 400
        : 0;

    /// <summary>A GOG download that is only a list: an installer and its parts, of these sizes.</summary>
    private static GameFolder AGame(string name, params long[] sizes)
    {
        string tidied = name.ToLowerInvariant().Replace(' ', '_');

        ListedFile[] listed =
        [
            .. sizes.Select((bytes, at) => new ListedFile(at == 0 ? $"setup_{tidied}.exe" : $"setup_{tidied}-{at}.bin", bytes))
        ];

        return new GameFolder(@"C:\games\" + name, GameKind.GogInstaller, name, name, listed[0], listed, [], null);
    }
}
