namespace DiscWright.Core;

/// <summary>
/// Reading pictures, and writing the two the disc needs.
/// </summary>
/// <remarks>
/// A port, because decoding an image is the operating system's job and because
/// which formats work is a property of the machine rather than of this program.
/// </remarks>
public interface IImages
{
    /// <summary>
    /// How big a picture is, and whether it can be read at all.
    /// </summary>
    /// <remarks>
    /// Asked the moment a file is picked rather than at build time. The icon
    /// was validated when it was chosen and the background never was, so a
    /// corrupt or unsupported image sailed through the whole window and failed
    /// at the end as "A generic error occurred in GDI+", which tells somebody
    /// nothing about which file is at fault.
    /// </remarks>
    ImageFacts Read(string path);

    /// <summary>
    /// Writes a Windows icon file, with every size Explorer asks for.
    /// </summary>
    /// <remarks>
    /// A real <c>.ico</c> with several frames rather than one picture renamed.
    /// Explorer asks for 16 pixels in a list and 256 on the desktop, and given
    /// one size it scales the others itself, badly.
    /// </remarks>
    void WriteIcon(string source, string destination);

    /// <summary>
    /// Writes the picture the menu shows behind itself, at the menu's size.
    /// </summary>
    /// <param name="how">
    /// How it is made to cover a frame that is almost never its own shape:
    /// see <see cref="BackgroundFit"/>.
    /// </param>
    /// <param name="kept">
    /// Which part is kept when it is filled and cropped, or nothing for the
    /// middle. Read for <see cref="BackgroundFit.Fill"/> alone.
    /// </param>
    void WriteBackground(
        string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept = null);

    /// <summary>
    /// Writes the background as above, turned over first: see
    /// <see cref="BackgroundFlip"/>.
    /// </summary>
    /// <remarks>
    /// Not turned over by default, which is what anything that has not been
    /// taught to turn a picture over can do.
    /// </remarks>
    void WriteBackground(
        string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped) =>
        WriteBackground(source, destination, width, height, how, kept);

    /// <summary>
    /// Writes a picture again from its pixels alone, as the kind of picture
    /// the destination's name says. False when it cannot be read as a
    /// picture, or is far too big to be part of a menu: nothing is written.
    /// </summary>
    /// <remarks>
    /// <para>
    /// For the pictures of a menu's design, which may have come from a part
    /// or a template somebody else made. A disc's menu is drawn by the old
    /// Internet Explorer engine on every machine the disc is put into, and
    /// what that engine is handed should be a file this program wrote: the
    /// pixels and nothing else, with no notes, nothing after the end and
    /// nothing odd about how it is put together.
    /// </para>
    /// <para>
    /// Copied as it is by default, which is what anything that has not been
    /// taught to read pictures can do.
    /// </para>
    /// </remarks>
    bool WriteAgain(string source, string destination)
    {
        File.Copy(source, destination, overwrite: true);

        return true;
    }

    /// <summary>
    /// Writes a picture again as above, brighter, paler or softer than it is.
    /// </summary>
    /// <param name="shownWide">How wide it is on the menu, which is what a blur is measured in.</param>
    /// <param name="shownHigh">And how high.</param>
    /// <remarks>As it is by default, for anything that has not been taught to change one.</remarks>
    bool WriteAgain(string source, string destination, PictureChange change, double shownWide, double shownHigh) =>
        WriteAgain(source, destination);

    /// <summary>
    /// Writes the background as above, brighter, paler or softer than it is.
    /// </summary>
    void WriteBackground(
        string source, string destination, int width, int height, BackgroundFit how, KeptPart? kept, BackgroundFlip flipped, PictureChange? change) =>
        WriteBackground(source, destination, width, height, how, kept, flipped);

    /// <summary>
    /// How a picture moves, or nothing when it is still: an animated GIF or
    /// WebP. See <see cref="MovingBackground"/>.
    /// </summary>
    /// <remarks>
    /// Nothing by default, so a picture is still to anything that has not
    /// been taught otherwise. Asked every time the disc is planned, so an
    /// answer worth keeping is kept by whoever gives it.
    /// </remarks>
    PictureMotion? MotionOf(string path) => null;

    /// <summary>
    /// Writes the kept pictures of a moving background, each at the menu's
    /// size and made to cover it exactly as the still one is.
    /// </summary>
    /// <param name="named">Where each goes, by its number counting from one.</param>
    void WriteMovingBackground(
        string source,
        IReadOnlyList<KeptPicture> pictures,
        Func<int, string> named,
        int width,
        int height,
        BackgroundFit how,
        KeptPart? kept = null)
    {
    }

    /// <summary>
    /// Writes the pictures of a moving background as above, each turned over
    /// first as the still one is. Not turned over by default.
    /// </summary>
    void WriteMovingBackground(
        string source,
        IReadOnlyList<KeptPicture> pictures,
        Func<int, string> named,
        int width,
        int height,
        BackgroundFit how,
        KeptPart? kept,
        BackgroundFlip flipped) =>
        WriteMovingBackground(source, pictures, named, width, height, how, kept);

    /// <summary>
    /// And each brighter, paler or softer than it is. As they are by default.
    /// </summary>
    void WriteMovingBackground(
        string source,
        IReadOnlyList<KeptPicture> pictures,
        Func<int, string> named,
        int width,
        int height,
        BackgroundFit how,
        KeptPart? kept,
        BackgroundFlip flipped,
        PictureChange? change) =>
        WriteMovingBackground(source, pictures, named, width, height, how, kept, flipped);
}

/// <summary>How a picture moves.</summary>
/// <param name="Milliseconds">How long each of its pictures shows, in order.</param>
/// <param name="Loops">How many times it plays, or nought for for ever.</param>
public sealed record PictureMotion(IReadOnlyList<int> Milliseconds, int Loops);

/// <summary>What could be learned about a picture without opening the window.</summary>
/// <param name="Readable">False when Windows cannot decode it.</param>
/// <param name="Why">
/// Why not, in words somebody can act on. Deliberately not GDI+'s own text,
/// which reports "Out of memory" for any file it cannot decode and sends people
/// hunting a memory problem they do not have.
/// </param>
public sealed record ImageFacts(bool Readable, int Width, int Height, string? Why)
{
    /// <summary>An icon made from a picture that is not square gets cropped.</summary>
    public bool IsSquare => Width == Height;
}
