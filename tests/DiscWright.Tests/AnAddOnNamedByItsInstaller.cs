using DiscWright.Core;
using DiscWright.ViewModels;

namespace DiscWright.Tests;

/// <summary>
/// A DLC's button says what its installer calls itself, not its file name.
/// </summary>
/// <remarks>
/// The owner, 21 December 2026, on the two DLC of Metro Exodus: their
/// buttons read "sams story" and "the two colonels", from the files'
/// names, where the installers report "Metro Exodus - Sam's Story" and
/// "Metro Exodus - The Two Colonels". A patch is left alone: every GOG patch
/// reports the name of the game it patches, which is why the rule before
/// this was never to look inside a file at all.
/// </remarks>
public class AnAddOnNamedByItsInstaller
{
    private const string Folder = @"C:\games\metro";

    private static readonly GameFolder Metro = new(
        Folder, GameKind.GogInstaller, "Metro Exodus", "Metro Exodus",
        new ListedFile("setup_metro_exodus_1.0.8.39_(64bit)_(62346).exe", 1000),
        [new ListedFile("setup_metro_exodus_1.0.8.39_(64bit)_(62346).exe", 1000)], [], null);

    private const string Sam = "setup_metro_exodus_-_sams_story_1.0.8.39_(64bit)_(62346).exe";
    private const string SamAgain = "setup_metro_exodus_-_sams_story_3.0.8.39_(64bit)_(62413).exe";
    private const string Colonels = "setup_metro_exodus_-_the_two_colonels_1.0.8.39_(64bit)_(62346).exe";
    private const string Patch = "patch_metro_exodus_1.0.8.39_(62346)_to_3.0.8.39_(62413).exe";

    private static readonly WhatFilesSay Said = new(new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
    {
        [APath.Combine(Folder, Sam)] = "Metro Exodus - Sam's Story",
        [APath.Combine(Folder, SamAgain)] = "Metro Exodus - Sam's Story",
        [APath.Combine(Folder, Colonels)] = "Metro Exodus - The Two Colonels",
        [APath.Combine(Folder, Patch)] = "Metro Exodus",
        [APath.Combine(Folder, "setup_metro_exodus_soundtrack.exe")] = "Metro Exodus",
        [APath.Combine(Folder, "setup_metro_exodus_artbook.exe")] = "   ",
        [APath.Combine(Folder, "extra_thing.exe")] = "Something Else Entirely",
    });

    [Fact]
    public void A_dlc_takes_the_name_its_installer_reports()
    {
        Assert.Equal("Metro Exodus - Sam's Story", AnAddOnsName.For(APath.Combine(Folder, Sam), Metro, Said));
        Assert.Equal("Metro Exodus - The Two Colonels", AnAddOnsName.For(APath.Combine(Folder, Colonels), Metro, Said));
    }

    [Fact]
    public void A_patch_is_named_from_its_file_whatever_it_reports()
    {
        // Every GOG patch reports the game it patches.
        Assert.Equal(AddOn.NameFor(Patch), AnAddOnsName.For(APath.Combine(Folder, Patch), Metro, Said));
        Assert.StartsWith("Update ", AnAddOnsName.For(APath.Combine(Folder, Patch), Metro, Said), StringComparison.Ordinal);
    }

    [Theory]
    // Reports the game's own name, which tells nobody which add-on it is.
    [InlineData("setup_metro_exodus_soundtrack.exe")]
    // Reports nothing worth reading.
    [InlineData("setup_metro_exodus_artbook.exe")]
    // Reports nothing at all.
    [InlineData("setup_metro_exodus_wallpapers.exe")]
    // Not named as an installer of GOG's, so what it says of itself is anybody's.
    [InlineData("extra_thing.exe")]
    public void One_that_reports_nothing_of_its_own_is_named_from_its_file(string file)
    {
        Assert.Equal(AddOn.NameFor(file), AnAddOnsName.For(APath.Combine(Folder, file), Metro, Said));
    }

    [Fact]
    public void The_games_name_as_it_was_registered_counts_as_the_games_name_too()
    {
        GameFolder renamed = Metro with { Name = "Metro: the third one" };

        Assert.Equal(
            AddOn.NameFor("setup_metro_exodus_soundtrack.exe"),
            AnAddOnsName.For(APath.Combine(Folder, "setup_metro_exodus_soundtrack.exe"), renamed, Said));
    }

    [Fact]
    public void Two_that_report_the_same_name_both_keep_their_files_names()
    {
        // Two builds of one DLC report the same words, and two buttons that
        // read alike cannot be told apart. Their file names differ, by the
        // version, and the menu keeps a version where two would read alike:
        // so both go back to their file's name, not only the second.
        AddOn first = new(0, APath.Combine(Folder, Sam), "Metro Exodus - Sam's Story", 10);
        AddOn colonels = new(0, APath.Combine(Folder, Colonels), "Metro Exodus - The Two Colonels", 10);
        AddOn ofAnotherGame = new(1, @"C:\games\other\setup_other_dlc.exe", "Metro Exodus - Sam's Story", 10);
        AddOn second = new(0, APath.Combine(Folder, SamAgain), "Metro Exodus - Sam's Story", 10);

        Assert.Equal(
            [
                first with { Name = AddOn.NameFor(Sam) },
                colonels,
                // Another game's add-on is nothing to do with it.
                ofAnotherGame,
                second with { Name = AddOn.NameFor(SamAgain) },
            ],
            AnAddOnsName.WithOneMore([first, colonels, ofAnotherGame], second, Said));

        // One that somebody named themselves keeps the name they gave it.
        AddOn typed = first with { Name = "metro exodus - sam's story", Path = APath.Combine(Folder, Colonels) };

        Assert.Equal(
            [typed, second with { Name = AddOn.NameFor(SamAgain) }],
            AnAddOnsName.WithOneMore([typed], second, Said));

        // And one with a name of its own simply joins.
        Assert.Equal([first, colonels], AnAddOnsName.WithOneMore([first], colonels, Said));
    }

    [Fact]
    public void With_nothing_to_ask_a_file_with_it_is_named_from_its_file()
    {
        Assert.Equal(AddOn.NameFor(Sam), AnAddOnsName.For(APath.Combine(Folder, Sam), Metro, null));
    }

    [Fact]
    public void What_a_folder_holds_beside_its_game_is_offered_under_those_names()
    {
        FolderListing listing = new(Folder,
        [
            Metro.Installer!,
            new ListedFile(Sam, 10), new ListedFile(SamAgain, 10), new ListedFile(Colonels, 10), new ListedFile(Patch, 10),
        ]);

        IReadOnlyList<LeftBehind> left = WhatWasLeftBehind.In(listing, Metro, Said);

        Assert.Equal(
            [
                // Two builds of one DLC: both keep their files' names.
                AddOn.NameFor(Sam),
                AddOn.NameFor(SamAgain),
                "Metro Exodus - The Two Colonels",
                AddOn.NameFor(Patch),
            ],
            left.Select(each => each.AsAnAddOn));

        // And that is the name it goes onto the list under, and through the
        // question that gathers folders into one row.
        Assert.Equal("Metro Exodus - The Two Colonels", left[2].AttachedTo(0, Folder).Name);
        Assert.Equal("Metro Exodus - The Two Colonels", WhatWasLeftBehind.Gathered(left)[2].AsAnAddOn);

        // Asked without anything to read a file with, as before.
        Assert.Equal(AddOn.NameFor(Colonels), WhatWasLeftBehind.In(listing, Metro)[2].AsAnAddOn);
    }

    [Fact]
    public void One_attached_by_hand_takes_its_installers_name_and_a_second_build_of_it_its_files()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New(
            disk: new ADiskWithTheGames(), reader: GameFolderReader.InTheUsualOrder(Said));

        window.Adding.Add(Metro);
        window.WhatIsSelected = window.WhatGoesOnIt[0].Inside[0];

        window.Attaching.AttachToThePickedGame([APath.Combine(Folder, Sam), APath.Combine(Folder, Colonels), APath.Combine(Folder, Patch)]);

        Assert.Equal(
            ["Metro Exodus - Sam's Story", "Metro Exodus - The Two Colonels", AddOn.NameFor(Patch)],
            window.AsAProject().AddOnsOrNone.Select(addOn => addOn.Name));

        // A second build of the first one, attached later: both go back to
        // their files' names, which are what tell them apart.
        window.WhatIsSelected = window.WhatGoesOnIt[0].Inside[0];
        window.Attaching.AttachToThePickedGame([APath.Combine(Folder, SamAgain)]);

        Assert.Equal(
            [AddOn.NameFor(Sam), "Metro Exodus - The Two Colonels", AddOn.NameFor(Patch), AddOn.NameFor(SamAgain)],
            window.AsAProject().AddOnsOrNone.Select(addOn => addOn.Name));
    }

    [Fact]
    public void One_put_back_beside_another_build_of_itself_leaves_both_called_by_their_files()
    {
        MakeADisc window = TheMainWindowWithoutAWindow.New(
            disk: new ADiskWithTheGames(), reader: GameFolderReader.InTheUsualOrder(Said));
        LeftBehind sam = new(new ListedFile(Sam, 10), LeftBehindKind.LooksLikeAnAddOn) { Called = "Metro Exodus - Sam's Story" };
        LeftBehind again = new(new ListedFile(SamAgain, 10), LeftBehindKind.LooksLikeAnAddOn) { Called = "Metro Exodus - Sam's Story" };
        LeftBehind colonels = new(new ListedFile(Colonels, 10), LeftBehindKind.LooksLikeAnAddOn) { Called = "Metro Exodus - The Two Colonels" };

        window.Adding.Add(Metro, [sam]);
        Assert.Equal(["Metro Exodus - Sam's Story"], window.AsAProject().AddOnsOrNone.Select(addOn => addOn.Name));

        window.Adding.PutBack(Assert.IsType<TheSameFolderAgain>(window.Adding.WhatIsMissingFrom(Metro, [sam, again, colonels])));

        Assert.Equal(
            [AddOn.NameFor(Sam), AddOn.NameFor(SamAgain), "Metro Exodus - The Two Colonels"],
            window.AsAProject().AddOnsOrNone.Select(addOn => addOn.Name));
    }

    [Fact]
    public void The_reader_says_what_it_reads_files_with()
    {
        Assert.Same(Said, GameFolderReader.InTheUsualOrder(Said).Facts);
    }

    private sealed class WhatFilesSay(Dictionary<string, string?> said) : IFileFacts
    {
        public string? ProductNameOf(string path) => said.GetValueOrDefault(path);
    }

    private sealed class ADiskWithTheGames : IFileSystem
    {
        public bool FolderExists(string path) => path.StartsWith(@"C:\games", StringComparison.OrdinalIgnoreCase);

        public FolderListing List(string path) => new(path, []);
    }
}
