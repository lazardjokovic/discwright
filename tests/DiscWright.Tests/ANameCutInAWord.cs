using DiscWright.Core;
using DiscWright.Core.Recognisers;

namespace DiscWright.Tests;

/// <summary>
/// A name GOG's installer cut at 60 letters, in the middle of a word. The
/// first is Oblivion Deluxe as it was read on 2 January 2027.
/// </summary>
public class ANameCutInAWord
{
    private const string Cut = "The Elder Scrolls IV - Oblivion - Game of the Year Edition D";
    private const string Deluxe = "setup_the_elder_scrolls_iv_oblivion_goty_deluxe_1.2.0416_gog_v4_(95015).exe";

    [Fact]
    public void The_game_is_shown_by_its_whole_name_and_looked_for_by_the_one_the_installer_gives()
    {
        GameFolder game = Read(Deluxe, Cut);

        Assert.Equal(Cut + "eluxe", game.Name);
        Assert.Equal(Cut, game.MatchName);
    }

    [Fact]
    public void A_version_chosen_in_the_folder_is_shown_by_its_whole_name_too()
    {
        const string larger = "setup_the_elder_scrolls_iv_oblivion_goty_1.2.0416_gog_v4_(95015).exe";
        FolderListing folder = new(@"C:\g\Oblivion", [new(larger, 9000), new(Deluxe, 5000)]);
        GameFolder read = Assert.IsType<Outcome<GameFolder>.Ok>(new GogDownloadRecogniser(new Says(Cut)).Recognise(folder)).Value;
        Assert.Equal(larger, read.Installer!.Name);

        GameFolder game = AVersionOfItsOwn.Remembered(read, folder, Deluxe, new Says(Cut))!;

        Assert.Equal(Cut + "eluxe", game.Name);
        Assert.Equal(Cut, game.MatchName);
    }

    [Theory]

    // One letter less or more is not where GOG cuts.
    [InlineData("The Elder Scrolls 4 - Oblivion - Game of the Year Edition D", Deluxe)]
    [InlineData("The Elder Scrolls III - Oblivion - Game of the Year Edition D", Deluxe)]

    // Whole already, or ending in something the file does not say.
    [InlineData("The Elder Scrolls - Oblivion Game of the Year Edition Deluxe", Deluxe)]
    [InlineData("The Elder Scrolls IV - Oblivion - Game of the Year Edition X", Deluxe)]
    [InlineData(Cut, "setup_the_elder_scrolls_iv_oblivion_goty_1.2.0416_gog_v4_(95015).exe")]
    [InlineData(Cut, "oblivion_deluxe.exe")]
    public void Any_other_name_stays_as_the_installer_gives_it(string name, string file) =>
        Assert.Equal(name, ANameCutShort.Whole(name, file));

    private static GameFolder Read(string installer, string says) =>
        Assert.IsType<Outcome<GameFolder>.Ok>(new GogDownloadRecogniser(new Says(says))
            .Recognise(new FolderListing(@"C:\g\Oblivion", [new(installer, 5000)]))).Value;

    private sealed class Says(string name) : IFileFacts
    {
        public string? ProductNameOf(string path) => name;
    }
}
