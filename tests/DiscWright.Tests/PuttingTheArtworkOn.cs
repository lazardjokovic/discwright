using DiscWright.Core;
using DiscWright.Core.Staging;

namespace DiscWright.Tests;

public class PuttingTheArtworkOn
{
    [Fact]
    public async Task Turns_a_picture_into_the_icon_This_PC_shows()
    {
        RecordingImages drew = new();

        await Run(drew, new RecordingWriter(), new DiscArtwork(IconPath: @"C:\art\icon.png"));

        // Named after the disc, not "disc.ico". Explorer caches an icon by
        // its path, so one fixed name means the second disc into a drive
        // letter wears the first one's picture.
        Assert.Equal((@"C:\art\icon.png", @"C:\stage\HOLLOWKNIGHT.ico"), Assert.Single(drew.Icons));
    }

    [Fact]
    public async Task Writes_the_icon_once_and_leaves_no_second_copy()
    {
        RecordingImages drew = new();
        RecordingWriter wrote = new();

        await Run(drew, wrote, new DiscArtwork(IconPath: @"C:\art\icon.png"));

        // v1 writes a second copy beside the menu, on the grounds that an
        // HTA will not resolve an icon path climbing out of the page's own
        // folder. That was checked by rendering such a page and it is not
        // true here: it wears it. A second copy would be another third of
        // a megabyte on every disc for nothing.
        Assert.Single(drew.Icons);
        Assert.Empty(wrote.Copies);
    }

    [Fact]
    public async Task Fits_the_background_to_the_menu_rather_than_to_the_picture()
    {
        RecordingImages drew = new();

        await Run(drew, new RecordingWriter(), new DiscArtwork(BackgroundPath: @"C:\art\bg.jpg"));

        // The menu's own size, for the engines that draw a picture at its
        // own. The sharper one beside it is TheBackgroundSharp's.
        RecordingImages.Background made = drew.Backgrounds[0];

        Assert.Equal(760, made.Width);
        Assert.Equal(480, made.Height);
        Assert.Equal(@"C:\stage\AUTORUN\background.png", made.Destination);
    }

    [Fact]
    public async Task Crops_by_default_and_stretches_only_when_asked()
    {
        RecordingImages cropped = new();
        await Run(cropped, new RecordingWriter(), new DiscArtwork(BackgroundPath: @"C:\art\bg.jpg"));
        Assert.All(cropped.Backgrounds, each => Assert.Equal(BackgroundFit.Fill, each.How));

        RecordingImages stretched = new();
        await Run(stretched, new RecordingWriter(), new DiscArtwork(BackgroundPath: @"C:\art\bg.jpg", BackgroundAsIs: true));
        Assert.All(stretched.Backgrounds, each => Assert.Equal(BackgroundFit.Stretch, each.How));
    }

    [Theory]
    [InlineData(BackgroundFit.Fill)]
    [InlineData(BackgroundFit.Stretch)]
    [InlineData(BackgroundFit.Fit)]
    [InlineData(BackgroundFit.Tile)]
    public async Task Draws_the_background_the_way_the_project_says(BackgroundFit how)
    {
        RecordingImages drew = new();

        await Run(drew, new RecordingWriter(), new DiscArtwork(BackgroundPath: @"C:\art\bg.jpg").Fitting(how));

        // The sharper copy the same way as the small one, and none of a
        // tiled one, which is shown at its own size.
        Assert.Equal(how == BackgroundFit.Tile ? 1 : 2, drew.Backgrounds.Count);
        Assert.All(drew.Backgrounds, each => Assert.Equal(how, each.How));
    }

    [Fact]
    public async Task Hands_the_part_somebody_framed_to_whoever_draws_it()
    {
        // The screen can frame a picture all day and the disc still gets
        // the middle if this one line forgets to pass it on.
        RecordingImages drew = new();

        await Run(
            drew,
            new RecordingWriter(),
            new DiscArtwork(BackgroundPath: @"C:\art\bg.jpg").Keeping(new KeptPart(0.1, 0.9, 2)));

        Assert.Equal(2, drew.Backgrounds.Count);
        Assert.All(drew.Backgrounds, each => Assert.Equal(new KeptPart(0.1, 0.9, 2), each.Kept));
    }

    [Fact]
    public async Task And_nothing_where_nothing_was_framed()
    {
        RecordingImages drew = new();

        await Run(drew, new RecordingWriter(), new DiscArtwork(BackgroundPath: @"C:\art\bg.jpg"));

        Assert.All(drew.Backgrounds, each => Assert.Null(each.Kept));
    }

    [Fact]
    public async Task Carries_the_printable_artwork_as_ordinary_pictures()
    {
        RecordingWriter wrote = new();

        await Run(new RecordingImages(), wrote,
            new DiscArtwork(CoverPath: @"C:\art\sleeve.png", DiscFacePath: @"C:\art\face.jpg"));

        // Copied exactly as given, at whatever size they were given. Resizing
        // them would be deciding what somebody's printer can do, years early.
        Assert.Equal(
            [@"C:\stage\ARTWORK\cover.png", @"C:\stage\ARTWORK\disc face.jpg"],
            wrote.Copies.Select(copy => copy.To));
    }

    [Fact]
    public async Task Tells_whoever_finds_the_disc_how_to_print_it()
    {
        RecordingWriter wrote = new();

        await Run(new RecordingImages(), wrote, new DiscArtwork(CoverPath: @"C:\art\sleeve.png"));

        string readme = wrote.Texts.Single(text => text.Path.EndsWith("READ ME.txt", StringComparison.Ordinal)).Text;

        // The ten year promise made real: this folder needs a printer, and
        // nothing else. Written for somebody who has never heard of DiscWright,
        // because in ten years that is who is reading it.
        Assert.Contains("HOLLOW KNIGHT", readme, StringComparison.Ordinal);
        Assert.Contains("Nothing here needs the program that made this disc", readme, StringComparison.Ordinal);
        Assert.Contains("at their own size", readme, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Puts_the_printable_folder_on_without_being_asked()
    {
        RecordingWriter wrote = new();

        await Run(new RecordingImages(), wrote, new DiscArtwork(CoverPath: @"C:\art\sleeve.png"));

        // There is no asking any more. A cover and a label are small, and a
        // disc carrying them is one somebody can reprint the sleeve from in
        // ten years without still having the folder it was built from.
        // Making it a setting meant the usual answer was no, because the
        // usual answer to a setting nobody understands is to leave it alone.
        Assert.NotEmpty(wrote.Copies);
    }

    [Fact]
    public void Has_nothing_to_do_for_a_disc_with_no_pictures()
    {
        Assert.False(new CopyTheArtworkStep(new RecordingImages()).AppliesTo(Context(new RecordingWriter(), null)));
        Assert.False(new CopyTheArtworkStep(new RecordingImages()).AppliesTo(Context(new RecordingWriter(), new DiscArtwork())));
    }

    // ------------------------------------------------------------------ helpers

    [Fact]
    public async Task For_the_arranging_page_a_filled_background_is_written_whole_and_for_a_disc_cropped()
    {
        // 11 December 2026: the page zooms and moves the background live, so
        // it is given the whole picture at its covering size, a still one
        // twice that. A disc's is cropped as it always was.
        DiscArtwork framed = new(BackgroundPath: @"C:\art\bg.jpg", Kept: new KeptPart(0.2, 0.7, 2));

        RecordingImages forADisc = new();
        await new CopyTheArtworkStep(forADisc).Run(Context(new RecordingWriter(), framed), CancellationToken.None);
        RecordingImages.Background disc = forADisc.Backgrounds[0];
        Assert.Equal((760, 480, new KeptPart(0.2, 0.7, 2)), (disc.Width, disc.Height, disc.Kept));

        // And as much sharper as the half of it that is kept has in it.
        RecordingImages.Background sharp = forADisc.Backgrounds[1];
        Assert.Equal(
            (@"C:\stage\AUTORUN\background-large.png", 855, 540, new KeptPart(0.2, 0.7, 2)),
            (sharp.Destination, sharp.Width, sharp.Height, sharp.Kept));

        // 1920 by 1080 covers 760 by 480 at 760 / 1920, so 760 by 428 is
        // short: it is the height that covers, 854 by 480 rounded up, and twice that.
        RecordingImages forThePage = new();
        await new CopyTheArtworkStep(forThePage, whole: true).Run(Context(new RecordingWriter(), framed), CancellationToken.None);
        RecordingImages.Background page = Assert.Single(forThePage.Backgrounds);
        Assert.Equal((1708, 960, (KeptPart?)null), (page.Width, page.Height, page.Kept));

        // Fitted any other way there is nothing to frame: the page is given
        // what the disc gets.
        RecordingImages stretched = new();
        await new CopyTheArtworkStep(stretched, whole: true).Run(
            Context(new RecordingWriter(), framed with { Shape = BackgroundFit.Stretch }), CancellationToken.None);
        Assert.Equal([(760, 480), (1520, 960)], stretched.Backgrounds.Select(each => (each.Width, each.Height)));
    }

    private static Task Run(
        IImages images,
        IStageWriter writer,
        DiscArtwork artwork) =>
        new CopyTheArtworkStep(images).Run(
            Context(writer, artwork), CancellationToken.None);

    private static BuildContext Context(
        IStageWriter writer,
        DiscArtwork? artwork)
    {
        PlannedDisc disc = new(1, [], 0);

        return new BuildContext(
            new DiscProject(
                "HOLLOW KNIGHT",
                [],
                new DiscOptions(),
                artwork),
            new DiscLayout([disc], 1_000_000, false),
            disc,
            @"C:\stage",
            writer);
    }

    /// <summary>Draws nothing and remembers what it was asked to draw.</summary>
    private sealed class RecordingImages : IImages
    {
        public List<(string Source, string Destination)> Icons { get; } = [];

        public List<Background> Backgrounds { get; } = [];

        public ImageFacts Read(string path) => new(true, 1920, 1080, null);

        public void WriteIcon(string source, string destination) => Icons.Add((source, destination));

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null) =>
            Backgrounds.Add(new Background(source, destination, width, height, how, kept));

        public sealed record Background(
            string Source, string Destination, int Width, int Height, BackgroundFit How, KeptPart? Kept = null);
    }
}
