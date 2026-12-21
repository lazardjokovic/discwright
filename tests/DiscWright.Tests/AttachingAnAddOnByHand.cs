using DiscWright.Core;
using DiscWright.Core.Staging;
using DiscWright.Staging;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// An add-on kept somewhere other than its game's folder, attached to the
/// game that is picked in the list.
/// </summary>
/// <remarks>
/// Reported against 2.0.4 on Reddit: add-ons in a separate folder were not
/// added under the game's Install button. Adding that folder made a game of
/// it, and the question that stops that said to "add the game first and
/// attach this to it" when nothing in the window attached anything.
/// </remarks>
public class AttachingAnAddOnByHand
{
    private const string Dlc = @"D:\DLC\setup_two_dlc.exe";

    [Fact]
    public void Attaches_nothing_with_no_game_picked()
    {
        MakeADisc window = TwoGames();

        Assert.Null(window.ThePickedGame);

        window.Attaching.AttachToThePickedGame([Dlc]);

        Assert.Empty(window.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public void Attaches_it_to_the_picked_game_and_to_no_other()
    {
        MakeADisc window = TwoGames();
        Pick(window, 1);

        window.Attaching.AttachToThePickedGame([Dlc]);

        AddOn attached = Assert.Single(window.AsAProject().AddOnsOrNone);

        Assert.Equal(1, attached.BelongsTo);
        Assert.Equal(Dlc, attached.Path);

        // Named the way every add-on is, from its file, and sized by asking
        // the machine, which answers a thousand in this rig.
        Assert.Equal("two dlc", attached.Name);
        Assert.Equal(1000, attached.Bytes);

        // And the line under the list is still on the game it went to,
        // ready for the next one.
        Assert.Equal("two", window.ThePickedGame);
    }

    [Fact]
    public void Brings_the_parts_beside_it_and_nobody_elses()
    {
        MakeADisc window = TwoGames();
        Pick(window, 1);

        window.Attaching.AttachToThePickedGame([Dlc]);

        Assert.Equal(
            [
                new AddOnPart(@"D:\DLC\setup_two_dlc-1.bin", 700),
                new AddOnPart(@"D:\DLC\setup_two_dlc-2.bin", 300)
            ],
            Assert.Single(window.AsAProject().AddOnsOrNone).PartsOrNone);
    }

    [Fact]
    public void Takes_several_at_once()
    {
        MakeADisc window = TwoGames();
        Pick(window, 0);

        window.Attaching.AttachToThePickedGame([Dlc, @"D:\DLC\patch_two_1.0_to_1.1.exe"]);

        Assert.Equal(
            [(0, "two dlc"), (0, "Update 1.1")],
            window.AsAProject().AddOnsOrNone.Select(addOn => (addOn.BelongsTo, addOn.Name)));
    }

    [Fact]
    public void Does_not_attach_one_twice_however_its_path_is_typed()
    {
        MakeADisc window = TwoGames();
        Pick(window, 1);

        window.Attaching.AttachToThePickedGame([Dlc, Dlc]);
        window.Attaching.AttachToThePickedGame([Dlc.ToUpperInvariant()]);

        Assert.Single(window.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public void Does_not_attach_a_game_s_own_installer_to_it()
    {
        MakeADisc window = TwoGames();
        Pick(window, 1);

        // It is the game. Attached to itself it would be on its own disc
        // twice, once to install from and once as a button that installs it
        // again.
        window.Attaching.AttachToThePickedGame([@"C:\games\two\setup_two.exe", @"C:\GAMES\TWO\SETUP_TWO-1.BIN"]);

        Assert.Empty(window.AsAProject().AddOnsOrNone);
    }

    [Fact]
    public void Does_not_attach_a_part_that_an_add_on_already_carries()
    {
        MakeADisc window = TwoGames();
        Pick(window, 1);

        // The picker's "Anything" lets a part be chosen. Its installer has
        // it already, and twice is two files wanting one name.
        window.Attaching.AttachToThePickedGame([Dlc]);
        window.Attaching.AttachToThePickedGame([@"D:\DLC\SETUP_TWO_DLC-1.bin"]);

        Assert.Equal(Dlc, Assert.Single(window.AsAProject().AddOnsOrNone).Path);
    }

    [Fact]
    public void Lets_two_games_have_the_same_one()
    {
        MakeADisc window = TwoGames();

        Pick(window, 0);
        window.Attaching.AttachToThePickedGame([Dlc]);
        Pick(window, 1);
        window.Attaching.AttachToThePickedGame([Dlc]);

        // What one game has says nothing about the other, whose Add-ons is
        // another folder.
        Assert.Equal([0, 1], window.AsAProject().AddOnsOrNone.Select(addOn => addOn.BelongsTo));
    }

    [Fact]
    public void Taken_off_one_game_it_stays_on_the_other()
    {
        // Found by a planted fault on 10 December 2026, when adding and
        // taking off moved into their own area: taking an add-on off went by
        // its path alone and took it off every game that had it, and nothing
        // noticed.
        MakeADisc window = TwoGames();
        Pick(window, 0);
        window.Attaching.AttachToThePickedGame([Dlc]);
        Pick(window, 1);
        window.Attaching.AttachToThePickedGame([Dlc]);

        window.Adding.TakeOff(Assert.Single(
            window.WhatGoesOnIt[1].EveryThing(), each => each.What == TheTreeOfWhatGoesOn.AnAddOn));

        Assert.Equal([0], window.AsAProject().AddOnsOrNone.Select(addOn => addOn.BelongsTo));
        Assert.Single(window.WhatGoesOnIt[0].EveryThing(), each => each.What == TheTreeOfWhatGoesOn.AnAddOn);
    }

    [Fact]
    public void Shows_it_as_a_ticked_row_that_can_be_left_off_or_taken_off()
    {
        MakeADisc window = TwoGames();
        Pick(window, 1);
        window.Attaching.AttachToThePickedGame([Dlc]);

        AThingOnTheDisc row = Assert.Single(
            window.WhatGoesOnIt[1].EveryThing(), each => each.What == TheTreeOfWhatGoesOn.AnAddOn);

        Assert.Equal(Dlc, row.ItsPath);
        Assert.True(row.IsOn);

        // All of it at one size, the installer's thousand and its parts.
        Assert.Equal(2000, row.Bytes);

        row.IsOn = false;
        Assert.Empty(window.AsAProject().AddOnsOrNone);

        row.IsOn = true;
        Assert.Single(window.AsAProject().AddOnsOrNone);

        window.Adding.TakeOff(row);
        Assert.Empty(window.AsAProject().AddOnsOrNone);
        Assert.DoesNotContain(window.WhatGoesOnIt[1].EveryThing(), each => each.What == TheTreeOfWhatGoesOn.AnAddOn);
    }

    [Fact]
    public void Lands_in_its_game_s_Add_ons_on_the_disc_with_its_parts()
    {
        MakeADisc window = TwoGames();
        Pick(window, 1);
        window.Attaching.AttachToThePickedGame([Dlc]);

        PlannedOutput output = Assert.Single(Assert.IsType<Outcome<PlannedBuild>.Ok>(
            WhatWouldBeMade.For(window.AsAProject(), new Medium("TEST", "a test disc", 100 * 1024 * 1024), _ => 0)).Value.Outputs);

        Assert.Equal(
            [
                (@"02 - two\Add-ons\setup_two_dlc-1.bin", @"D:\DLC\setup_two_dlc-1.bin"),
                (@"02 - two\Add-ons\setup_two_dlc-2.bin", @"D:\DLC\setup_two_dlc-2.bin"),
                (@"02 - two\Add-ons\setup_two_dlc.exe", Dlc)
            ],
            output.Layout.Discs.SelectMany(disc => disc.Files)
                .Where(file => file.RelativePath.Contains("Add-ons", StringComparison.Ordinal))
                .Select(file => (file.RelativePath, file.Source))
                .OrderBy(file => file.RelativePath, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Attaches_adds_and_swaps_nothing_while_a_disc_is_being_made()
    {
        // Found by planted faults on 10 December 2026, when attaching moved
        // into its own area: all three could be left working during a build
        // and no test noticed. The build reads the games' lists as it goes,
        // so changing them under it changes a disc half made.
        ABuilderThatWaits builder = new();
        MakeADisc window = TheMainWindowWithoutAWindow.New(builder: builder, disk: new ADiskWithADlcFolder());
        window.OutputFolder = @"C:\out";
        window.Adding.Add(TheMainWindowWithoutAWindow.AGame("one", 1000, parts: 1) with
        {
            Own = [new GameExtra(@"D:\goodies\manual.pdf", GameExtraKind.Manual, 40)]
        });
        window.Adding.Add(TheMainWindowWithoutAWindow.AGame("two", 1000, parts: 1));
        Pick(window, 1);
        AThingOnTheDisc manual = Everything(window.WhatGoesOnIt[0]).Single(row => row.CanBeEither);

        Task making = window.Building.MakeIt();
        await builder.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.True(window.Work.IsWorking);

        window.Attaching.AttachToThePickedGame([Dlc]);
        window.Attaching.AddTheGamesOwn([@"D:\goodies\Artbook"], GameExtraKind.Extra);
        window.Attaching.SwapWhatItIs(manual);

        Assert.Empty(window.AsAProject().AddOnsOrNone);
        Assert.Empty(window.AsAProject().Games[1].OwnOrNone);
        Assert.Equal(GameExtraKind.Manual, Assert.Single(window.AsAProject().Games[0].OwnOrNone).Kind);

        builder.LetItFinish();
        await making;

        // The same three once it is over, so what held them back was the
        // build and not the rig.
        Pick(window, 1);
        window.Attaching.AttachToThePickedGame([Dlc]);
        window.Attaching.AddTheGamesOwn([@"D:\goodies\Artbook"], GameExtraKind.Extra);
        window.Attaching.SwapWhatItIs(Everything(window.WhatGoesOnIt[0]).Single(row => row.CanBeEither));

        Assert.Single(window.AsAProject().AddOnsOrNone);
        Assert.Single(window.AsAProject().Games[1].OwnOrNone);
        Assert.Equal(GameExtraKind.Extra, Assert.Single(window.AsAProject().Games[0].OwnOrNone).Kind);
    }

    // ------------------------------------------------------------------ helpers

    private static MakeADisc TwoGames()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New(disk: new ADiskWithADlcFolder());

        window.Adding.Add(TheMainWindowWithoutAWindow.AGame("one", 1000, parts: 1));
        window.Adding.Add(TheMainWindowWithoutAWindow.AGame("two", 1000, parts: 1));

        return window;
    }

    /// <summary>Picks a row of the game, the way a click in the list does.</summary>
    private static void Pick(MakeADisc window, int game) =>
        window.WhatIsSelected = window.WhatGoesOnIt[game].Inside[0];

    private static IEnumerable<AThingOnTheDisc> Everything(AThingOnTheDisc row) =>
        row.Inside.SelectMany(inside => Everything(inside).Prepend(inside));

    /// <summary>A build that starts and then waits to be let finish.</summary>
    private sealed class ABuilderThatWaits : IBuildDiscs
    {
        private readonly TaskCompletionSource _go = new();

        internal TaskCompletionSource Started { get; } = new();

        internal void LetItFinish() => _go.TrySetResult();

        public async Task<Outcome<BuiltDiscs>> Build(
            DiscProject project, Medium medium, string outputFolder,
            IProgress<BuildProgress>? progress, CancellationToken ct)
        {
            Started.TrySetResult();
            await _go.Task;

            return new BuiltDiscs([]);
        }
    }

    private sealed class ADiskWithADlcFolder : IFileSystem
    {
        // The games on the list are there too, as a game on a list is: since
        // 21 December 2026 one that is not there is taken off it when a disc
        // is asked for.
        public bool FolderExists(string path) =>
            IsTheDlcFolder(path) || path.StartsWith(@"C:\games\", StringComparison.OrdinalIgnoreCase);

        private static bool IsTheDlcFolder(string path) => string.Equals(path, @"D:\DLC", StringComparison.OrdinalIgnoreCase);

        public FolderListing List(string path) => new(
            path,
            IsTheDlcFolder(path)
                ?
                [
                    new ListedFile("setup_two_dlc.exe", 2),
                    new ListedFile("setup_two_dlc-2.bin", 300),
                    new ListedFile("setup_two_dlc-1.bin", 700),
                    new ListedFile("setup_two_dlc_other-1.bin", 50),
                    new ListedFile("patch_two_1.0_to_1.1.exe", 30),
                    new ListedFile(@"deeper\setup_two_dlc-3.bin", 10)
                ]
                : []);
    }
}
