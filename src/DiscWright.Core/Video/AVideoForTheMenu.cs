namespace DiscWright.Core.Video;

/// <summary>What a video is, as far as the menu cares.</summary>
/// <param name="Width">How wide it is shown, in pixels.</param>
/// <param name="Height">How high it is shown.</param>
/// <param name="Seconds">How long it goes on before it begins again.</param>
/// <param name="Pictures">How many pictures it is made of.</param>
public sealed record VideoFacts(int Width, int Height, double Seconds, int Pictures);

/// <summary>
/// A video for behind the menu: whether the menu can play it, and the copy of
/// it that goes on a disc.
/// </summary>
/// <remarks>
/// <para>
/// The menu's engine plays one kind of video, H.264 with ordinary colour in an
/// MP4. Anything else gives an error, or a black picture and no error at all,
/// measured on 31 December 2026. So the file is read here first, and somebody
/// is told in words before it is ever on a disc.
/// </para>
/// <para>
/// What goes on the disc is a file written here, with the pictures in it and
/// nothing else: no sound, since the menu has its own, no place where it was
/// filmed, and nothing a stranger's file may have hidden. Its table comes
/// first, so a slow drive reads it from the front and does not go to the end
/// of the file and back before the first picture.
/// </para>
/// <para>
/// The pictures are carried as they are and not made again. The file is
/// somebody's, and one inside a look is a stranger's, so whatever is wrong
/// with it the answer is <see cref="InvalidDataException"/>, whose message is
/// a sentence's beginning for somebody to read.
/// </para>
/// </remarks>
public static class AVideoForTheMenu
{
    /// <summary>The endings one may have. A disc carries it as <see cref="Ending"/>, the only one the menu plays.</summary>
    public static IReadOnlyList<string> Endings { get; } = [".mp4", ".m4v", ".mov"];

    /// <summary>What it ends in on a disc.</summary>
    public const string Ending = ".mp4";

    /// <summary>The widest one may be. The menu is 760 wide, and at 4K the engine took more than two cores of a PC.</summary>
    public const int Widest = 1920;

    /// <summary>The highest one may be. An upright one may be this wide and that high.</summary>
    public const int Highest = 1080;

    /// <summary>The most one may weigh, the same as a picture, so a look or a part kept in a file holds either.</summary>
    public const long MostBytes = ALookFile.MostABackgroundWeighs;

    /// <summary>Whether a file is one, by its name.</summary>
    public static bool IsOne(string? path) =>
        path is not null && Endings.Any(ending => path.EndsWith(ending, StringComparison.OrdinalIgnoreCase));

    /// <summary>What the video is, when the menu can play it.</summary>
    /// <exception cref="InvalidDataException">It cannot, and the message says why.</exception>
    public static VideoFacts Read(Stream video)
    {
        ThePicturesOfAnMp4 its = ThePicturesOfAnMp4.In(video);

        return new VideoFacts(its.Width, its.Height, its.Seconds, its.Sizes.Length);
    }

    /// <summary>Writes the copy a disc carries.</summary>
    /// <exception cref="InvalidDataException">The menu could not play it, and the message says why.</exception>
    public static void Write(Stream video, Stream onto, CancellationToken ct = default) => AnMp4Written.Write(video, ThePicturesOfAnMp4.In(video), onto, ct);
}
