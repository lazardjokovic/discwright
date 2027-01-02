using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using DiscWright.Core;
using DiscWright.Machine;
using DiscWright.Platform;

namespace DiscWright.Tests;

/// <summary>
/// One damaged picture is that picture's trouble and no other's.
/// </summary>
/// <remarks>
/// xniwo, discwright#98, 20 December 2026: "the editor was not able to add
/// any additional images until I restarted. No errors, just nothing showing."
/// And on the 25th, how: "testing out random web gif creations until it
/// bugged out with any image". Of 449 odd GIFs made that day four made the
/// decoder say something nothing caught, and each of the four stopped every
/// picture chosen after it.
/// </remarks>
public sealed class APictureThatIsDamaged : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwbad_" + Guid.NewGuid().ToString("N")[..8]);
    private readonly string _page;

    public APictureThatIsDamaged()
    {
        _page = Path.Combine(_folder, "AUTORUN");
        Directory.CreateDirectory(_page);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Where the GIF that moves says how big it is, and where its second picture says where it goes and how big that is.</summary>
    private const int TheSize = 6, TheSecondPicture = 158;

    /// <summary>And where the second says whether it clears itself away after it shows.</summary>
    private const int TheSecondPicturesWay = 152;

    /// <summary>The GIF of two pictures that every test of a moving one uses, with one thing in it wrong.</summary>
    private string Damaged(string how)
    {
        byte[] gif = Convert.FromBase64String(AMovingBackground.AGifThatMoves);

        void Say(int at, params int[] numbers)
        {
            foreach (int number in numbers)
            {
                gif[at++] = (byte)number;
                gif[at++] = (byte)(number >> 8);
            }
        }

        // Left, top, wide and high of the second picture, 24, 12, 16 and 16.
        switch (how)
        {
            case "a picture of nothing": Say(TheSecondPicture, 0, 0, 0, 0); break;
            case "a picture bigger than anything": Say(TheSecondPicture, 0, 0, 65535, 65535); break;
            case "a picture past the edge": Say(TheSecondPicture, 900, 900, 16, 16); break;
            case "a picture half past the edge": Say(TheSecondPicture, 56, 32, 16, 16); break;
            case "a picture past the side that clears itself":
                Say(TheSecondPicture, 900, 24, 16, 16);
                gif[TheSecondPicturesWay] = 2 << 2;
                break;
            case "bigger than anything": Say(TheSize, 65535, 65535); break;
            case "wider than a menu takes": Say(TheSize, 5000, 40); break;
            case "of no size": Say(TheSize, 0, 0); break;
            case "cut short": gif = gif[..(TheSecondPicture + 20)]; break;
            case "cut to its name": gif = gif[..6]; break;
            case "nothing in it": gif = []; break;
            default: throw new ArgumentException(how, nameof(how));
        }

        string path = Path.Combine(_folder, how + ".gif");

        File.WriteAllBytes(path, gif);
        return path;
    }

    private string AGoodOne()
    {
        string path = Path.Combine(_folder, "good.png");
        using Bitmap picture = new(4, 3, PixelFormat.Format32bppArgb);

        picture.Save(path, ImageFormat.Png);
        return path;
    }

    private void PageAsks(int number, string path)
    {
        string asked = Path.Combine(_page, PicturesThePageAsksFor.AskedFolder);

        Directory.CreateDirectory(asked);
        File.WriteAllText(Path.Combine(asked, number + ".txt"), path, Encoding.Unicode);
    }

    private string Answers => Path.Combine(_page, PicturesThePageAsksFor.CheckedFolder);

    private string[] TheAsksLeft => Directory.GetFiles(Path.Combine(_page, PicturesThePageAsksFor.AskedFolder));

    [Theory]
    [InlineData("a picture of nothing", true)]
    [InlineData("a picture bigger than anything", true)]
    [InlineData("a picture past the edge", true)]
    [InlineData("a picture past the side that clears itself", true)]
    [InlineData("a picture half past the edge", true)]
    [InlineData("bigger than anything", true)]
    [InlineData("wider than a menu takes", true)]
    [InlineData("of no size", true)]
    [InlineData("cut short", true)]
    [InlineData("cut to its name", false)]
    [InlineData("nothing in it", false)]
    public void Whatever_is_wrong_with_one_it_is_answered_and_so_is_the_next(string how, bool taken)
    {
        PicturesThePageAsksFor answering = new(new WindowsImages());

        PageAsks(1, Damaged(how));
        PageAsks(2, AGoodOne());
        answering.Answer(_page);

        // One taken is one a menu can show; one that is not says why.
        Assert.Equal(taken, File.Exists(Path.Combine(Answers, "1.gif")));
        Assert.Equal(!taken, File.Exists(Path.Combine(Answers, "1.no")));
        Assert.True(File.Exists(Path.Combine(Answers, "2.png")), "The good picture chosen after it was never answered.");
        Assert.Empty(TheAsksLeft);

        if (taken)
        {
            Assert.True(new WindowsImages().Read(Path.Combine(Answers, "1.gif")).Readable);
        }
        else
        {
            Assert.StartsWith("That ", File.ReadAllText(Path.Combine(Answers, "1.no")), StringComparison.Ordinal);
        }
    }

    // What the decoder says next year is not known today. Whatever it is,
    // it is that file's trouble: refused in words, and the next one taken.
    [Theory]
    [InlineData(typeof(IndexOutOfRangeException))]
    [InlineData(typeof(OverflowException))]
    [InlineData(typeof(FileFormatException))]
    [InlineData(typeof(DivideByZeroException))]
    [InlineData(typeof(NullReferenceException))]
    [InlineData(typeof(OutOfMemoryException))]
    public void Whatever_the_decoder_says_of_one_it_is_refused_and_the_next_one_is_taken(Type said)
    {
        PicturesThePageAsksFor answering = new(new ADecoderThatSays(said));

        PageAsks(1, Damaged("a picture of nothing"));
        PageAsks(2, AGoodOne());
        answering.Answer(_page);

        Assert.Equal("That file would not open as a picture", File.ReadAllText(Path.Combine(Answers, "1.no")));
        Assert.True(File.Exists(Path.Combine(Answers, "2.png")));
        Assert.Empty(TheAsksLeft);
    }

    // The one kind that is left for the next look: a file another program
    // has only just let go of.
    [Fact]
    public void One_that_is_held_is_left_for_the_next_look_and_not_refused()
    {
        PicturesThePageAsksFor answering = new(new ADecoderThatSays(typeof(IOException)));

        PageAsks(1, Damaged("a picture of nothing"));
        PageAsks(2, AGoodOne());
        answering.Answer(_page);

        Assert.False(File.Exists(Path.Combine(Answers, "1.no")));
        Assert.Single(TheAsksLeft);
        Assert.True(File.Exists(Path.Combine(Answers, "2.png")));
    }

    [Theory]
    [InlineData("a picture of nothing")]
    [InlineData("a picture past the edge")]
    [InlineData("a picture past the side that clears itself")]
    [InlineData("a picture bigger than anything")]
    public void A_damaged_picture_in_the_middle_leaves_what_was_there_and_the_rest_go_on(string how)
    {
        string copy = Path.Combine(_folder, "again.gif");

        Assert.True(new WindowsImages().WriteAgain(Damaged(how), copy));

        // Still two pictures, the second as the first left it: green where
        // the magenta square would have been.
        IReadOnlyList<int> times = new WindowsImages().MotionOf(copy)!.Milliseconds;

        Assert.Equal(2, times.Count);
        Assert.Equal(200, times[0]);

        using Image read = Image.FromFile(copy);
        read.SelectActiveFrame(FrameDimension.Time, 1);
        using Bitmap second = new(read);

        Assert.Equal(Color.FromArgb(255, 0, 200, 0).ToArgb(), second.GetPixel(32, 20).ToArgb());
    }

    // A look somebody was sent is unpacked with this, and a picture in it
    // that cannot be read is left out. It has to say so and not throw.
    [Theory]
    [InlineData("cut to its name", ".gif")]
    [InlineData("cut to its name", ".png")]
    [InlineData("nothing in it", ".gif")]
    public void One_that_cannot_be_written_again_says_so_and_leaves_nothing(string how, string kind)
    {
        string copy = Path.Combine(_folder, "again" + kind);

        Assert.False(new WindowsImages().WriteAgain(Damaged(how), copy));
        Assert.False(File.Exists(copy));
    }

    [Fact]
    public void One_half_past_the_edge_shows_the_half_that_is_on_it()
    {
        string copy = Path.Combine(_folder, "again.gif");

        Assert.True(new WindowsImages().WriteAgain(Damaged("a picture half past the edge"), copy));

        using Image read = Image.FromFile(copy);
        read.SelectActiveFrame(FrameDimension.Time, 1);
        using Bitmap second = new(read);

        Assert.Equal(new Size(64, 40), second.Size);
        Assert.Equal(Color.FromArgb(255, 220, 0, 220).ToArgb(), second.GetPixel(60, 36).ToArgb());
        Assert.Equal(Color.FromArgb(255, 0, 200, 0).ToArgb(), second.GetPixel(55, 36).ToArgb());
    }

    [Fact]
    public void One_that_says_it_is_bigger_than_anything_is_a_still_and_is_never_drawn_at_that_size()
    {
        // Sixteen gigabytes, if anybody had tried to draw it.
        string huge = Damaged("bigger than anything");
        WindowsImages images = new();
        // Of this thread alone. Of the whole program, it counted what the tests
        // running beside it took, and failed for them now and then.
        long before = GC.GetAllocatedBytesForCurrentThread();

        Assert.Null(images.MotionOf(huge));
        Assert.True(images.WriteAgain(huge, Path.Combine(_folder, "again.gif")));
        Assert.True(GC.GetAllocatedBytesForCurrentThread() - before < 64 * 1024 * 1024);
    }

    [Theory]
    [InlineData("a picture of nothing")]
    [InlineData("a picture past the edge")]
    [InlineData("a picture past the side that clears itself")]
    [InlineData("a picture bigger than anything")]
    [InlineData("a picture half past the edge")]
    public void As_a_background_it_moves_as_far_as_it_can_and_the_disc_is_made(string how)
    {
        string damaged = Damaged(how);
        WindowsImages images = new();
        IReadOnlyList<KeptPicture> kept = MovingBackground.Keeping(images.MotionOf(damaged)!.Milliseconds);

        images.WriteMovingBackground(
            damaged, kept, number => Path.Combine(_folder, number + ".jpg"), 76, 48, BackgroundFit.Fill);

        Assert.Equal(2, kept.Count);
        Assert.True(File.Exists(Path.Combine(_folder, "1.jpg")));
        Assert.True(File.Exists(Path.Combine(_folder, "2.jpg")));
    }

    /// <summary>Windows' own reading of pictures, but for a GIF, of which it says what it is told to.</summary>
    private sealed class ADecoderThatSays(Type said) : IImages
    {
        private readonly WindowsImages _windows = new();

        public ImageFacts Read(string path) => _windows.Read(path);

        public PictureMotion? MotionOf(string path) => null;

        public void WriteIcon(string source, string destination) => _windows.WriteIcon(source, destination);

        public void WriteBackground(
            string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null) =>
            _windows.WriteBackground(source, destination, width, height, how, kept);

        public bool WriteAgain(string source, string destination) =>
            source.EndsWith(".gif", StringComparison.Ordinal)
                ? throw (Exception)Activator.CreateInstance(said)!
                : _windows.WriteAgain(source, destination);
    }
}
