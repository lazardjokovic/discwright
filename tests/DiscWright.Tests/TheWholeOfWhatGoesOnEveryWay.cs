using DiscWright.Core;
using DiscWright.Staging;

namespace DiscWright.Tests;

/// <summary>
/// How much goes onto the discs in all, every way a disc can be made up:
/// one game or several, on one disc, on a set or a disc each, with and
/// without music, a manual, extras, a game's own extras and an add-on, on a
/// small disc and a big one. See <see cref="TheWholeOfWhatGoesOn"/> for the
/// sums said one at a time.
/// </summary>
/// <remarks>
/// The owner, 8 December 2026: "write every single test you can". The sum
/// here is added up from the project itself, not from what the planner was
/// asked, so a part forgotten on the way to the planner is a part missing
/// from the figure. And whatever the sum, it has to go on the discs it
/// names: no disc is said to carry more than a disc holds.
/// </remarks>
public class TheWholeOfWhatGoesOnEveryWay
{
    /// <summary>What the menu is counted at with nothing chosen for it.</summary>
    private const long TheMenu = 2L * 1024 * 1024;

    private const long Music = 5000;
    private const long Manual = 300;
    private const long Extras = 700;
    private const long OwnExtras = 400;
    private const long AnAddOn = 620;

    /// <summary>One way of making a disc up, as the bits of a number and two more.</summary>
    public static TheoryData<int, int, long> EveryWay()
    {
        TheoryData<int, int, long> rows = [];

        foreach (long room in new long[] { 4000, 9000, 20000, 60000 })
        {
            for (int games = 1; games <= 3; games++)
            {
                for (int with = 0; with < 128; with++)
                {
                    rows.Add(games, with, room);
                }
            }
        }

        return rows;
    }

    [Theory]
    [MemberData(nameof(EveryWay))]
    public void The_sum_is_every_part_of_the_project_on_every_disc_that_carries_it(int games, int with, long room)
    {
        (DiscProject project, Way way) = AProject(games, with);

        if (Planned(project, room) is not PlannedBuild planned)
        {
            // Refused, and there is no figure to be wrong.
            return;
        }

        long expected = 0;

        foreach (PlannedOutput output in planned.Outputs)
        {
            bool hasTheFirst = output.Games.Any(game => game.Name == "Game 1");
            long own = way.OwnExtras && hasTheFirst ? OwnExtras : 0;
            long addOn = way.AnAddOn && hasTheFirst ? AnAddOn : 0;
            long files = output.Games.Sum(game => game.Files.Sum(file => file.Bytes)) + addOn;

            long ridesEveryDisc = (way.Manual ? Manual : 0) + (way.Extras ? Extras : 0);

            if (output.Layout.EachGamesOwnIsPlaced)
            {
                // Put down once, with its game.
                files += own;
            }
            else
            {
                ridesEveryDisc += own;
            }

            long everyDisc = TheMenu + (way.Music ? Music : 0) + ridesEveryDisc;

            expected += files + (output.Layout.Discs.Count * everyDisc);
        }

        Assert.Equal(expected, planned.Bytes);
    }

    [Theory]
    [MemberData(nameof(EveryWay))]
    public void No_disc_is_said_to_carry_more_than_a_disc_holds(int games, int with, long room)
    {
        (DiscProject project, _) = AProject(games, with);

        if (Planned(project, room) is not PlannedBuild planned)
        {
            return;
        }

        long holds = TheMenu + room;

        foreach (PlannedOutput output in planned.Outputs)
        {
            Assert.All(output.Layout.Discs, disc => Assert.InRange(disc.Bytes + output.OnEveryDisc, 0, holds));
            Assert.InRange(output.Bytes, 1, output.Layout.Discs.Count * holds);
        }

        Assert.InRange(planned.Bytes, 1, planned.Discs * holds);
    }

    [Theory]
    [MemberData(nameof(EveryWay))]
    public void The_sum_is_never_less_than_the_games_and_the_menu_on_every_disc(int games, int with, long room)
    {
        (DiscProject project, _) = AProject(games, with);

        if (Planned(project, room) is not PlannedBuild planned)
        {
            return;
        }

        long theGames = project.Games.Sum(game => game.Files.Sum(file => file.Bytes));

        Assert.True(planned.Bytes >= theGames + (planned.Discs * TheMenu));
        Assert.Equal(planned.Outputs.Sum(output => output.Bytes), planned.Bytes);
    }

    [Theory]
    [MemberData(nameof(EveryWay))]
    public void The_line_says_the_sum_and_for_one_disc_what_the_disc_holds(int games, int with, long room)
    {
        (DiscProject project, _) = AProject(games, with);

        if (Planned(project, room) is not PlannedBuild planned)
        {
            return;
        }

        Medium disc = ADisc(room);
        string line = planned.HowMuchInWords(disc);

        Assert.StartsWith($"About {ByteSize.Describe(planned.Bytes)} ", line, StringComparison.Ordinal);
        Assert.EndsWith(".", line, StringComparison.Ordinal);

        if (planned.Discs == 1)
        {
            Assert.EndsWith($"of the {ByteSize.Describe(disc.Capacity)} the disc holds.", line, StringComparison.Ordinal);
        }
        else
        {
            Assert.Contains("in all", line, StringComparison.Ordinal);
            Assert.DoesNotContain("the disc holds", line, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Most_of_the_ways_are_ways_a_disc_can_be_made()
    {
        // The four above pass over what is refused, so that has to be the lesser part.
        int made = 0;
        int refused = 0;
        int sets = 0;
        int several = 0;

        foreach (long room in new long[] { 4000, 9000, 20000, 60000 })
        {
            for (int games = 1; games <= 3; games++)
            {
                for (int with = 0; with < 128; with++)
                {
                    (DiscProject project, _) = AProject(games, with);

                    if (Planned(project, room) is PlannedBuild planned)
                    {
                        made++;
                        sets += planned.Discs > planned.Outputs.Count ? 1 : 0;
                        several += planned.Outputs.Count > 1 ? 1 : 0;
                    }
                    else
                    {
                        refused++;
                    }
                }
            }
        }

        Assert.True(made > refused * 2, $"{made} made and {refused} refused");
        Assert.True(sets > 100, $"{sets} with a set among them");
        Assert.True(several > 100, $"{several} of several things made");
    }

    // ---------------------------------------------------------------- helpers

    private sealed record Way(bool Music, bool Manual, bool Extras, bool OwnExtras, bool AnAddOn, bool TwoFiles, bool ADiscEach);

    private static (DiscProject Project, Way Way) AProject(int games, int with)
    {
        Way way = new(
            Music: (with & 1) != 0,
            Manual: (with & 2) != 0,
            Extras: (with & 4) != 0,
            OwnExtras: (with & 8) != 0,
            AnAddOn: (with & 16) != 0,
            TwoFiles: (with & 32) != 0,
            ADiscEach: (with & 64) != 0);

        List<GameFolder> list = [];

        for (int at = 1; at <= games; at++)
        {
            GameFolder game = way.TwoFiles ? AGame($"Game {at}", 3000, 3000) : AGame($"Game {at}", 3000);

            if (at == 1 && way.OwnExtras)
            {
                game = game with { Own = [new GameExtra(@"C:\games\Game 1\art.zip", GameExtraKind.Extra)] };
            }

            list.Add(game);
        }

        DiscProject project = new("EVERY WAY", list, new DiscOptions { ADiscForEachGame = way.ADiscEach })
        {
            Extras = new DiscExtras(
                ManualPath: way.Manual ? @"C:\extras\how.pdf" : null,
                ExtrasFolderPath: way.Extras ? @"C:\extras\more" : null,
                MusicPath: way.Music ? @"C:\music\tune.wav" : null),
            AddOns = way.AnAddOn ? [new AddOn(0, @"C:\games\Game 1\patch_game_1.exe", "Update", AnAddOn)] : null,
        };

        return (project, way);
    }

    private static Medium ADisc(long room) => new("TEST", "a test disc", TheMenu + room);

    private static PlannedBuild? Planned(DiscProject project, long room) =>
        WhatWouldBeMade.For(project, ADisc(room), Sizes) is Outcome<PlannedBuild>.Ok made ? made.Value : null;

    private static long Sizes(string path) =>
        path.EndsWith("tune.wav", StringComparison.Ordinal) ? Music
        : path.EndsWith("how.pdf", StringComparison.Ordinal) ? Manual
        : path.EndsWith("more", StringComparison.Ordinal) ? Extras
        : path.EndsWith("art.zip", StringComparison.Ordinal) ? OwnExtras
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
