namespace DiscWright.Core;

/// <summary>
/// The background written a second time, with more of the picture in it, for a
/// menu drawn bigger than the 760 by 480 it is laid out at.
/// </summary>
/// <remarks>
/// <para>
/// What it is for. A menu opens bigger on a big screen, and Ctrl and + make
/// one bigger by hand, but its background was only ever written at 760 by
/// 480, so it was stretched and went soft. xniwo, discwright#98, 28 December
/// 2026, saw it the other way round: Try it, which draws the arranging page's
/// larger copy, did not match the finished menu.
/// </para>
/// <para>
/// Beside the small one and never instead of it. Internet Explorer 8 and
/// older draw a picture at its own size and nothing else, and would show a
/// corner of a big one: they are given the small one, and every newer one
/// wears it too until the big one has loaded from the disc.
/// </para>
/// <para>
/// What it never does: make up detail. A picture with no more in it than the
/// menu shows gets no second copy, and neither does one that is tiled, which
/// is shown at its own size, or one that moves, whose pictures would take
/// four times the room on the disc and in memory.
/// </para>
/// </remarks>
public static class TheBackgroundSharp
{
    /// <summary>What it is called, beside the page.</summary>
    public const string FileName = "background-large.png";

    /// <summary>How many times the menu's size it is written at most, each way.</summary>
    public const double AtMost = 2;

    /// <summary>
    /// The most it can take on a disc: every pixel of it different from the
    /// one beside it, which no picture is.
    /// </summary>
    public const long MostBytes = 5L * 1024 * 1024;

    /// <summary>With less than this much more in the picture nobody could tell the two apart.</summary>
    private const double WorthIt = 1.1;

    /// <summary>
    /// How big it is written, or nothing when the small one shows all there is.
    /// </summary>
    /// <remarks>
    /// The one place this is decided, for the step that writes the picture and
    /// the one that tells the page of it.
    /// </remarks>
    public static (int Width, int Height)? SizeFor(IImages images, DiscArtwork? artwork, int menuWidth, int menuHeight)
    {
        if (artwork?.BackgroundPath is not string path || artwork.HowItFits == BackgroundFit.Tile)
        {
            return null;
        }

        ImageFacts facts = images.Read(path);

        if (!facts.Readable || facts.Width <= 0 || facts.Height <= 0
            || MovingBackground.Keeping(images.MotionOf(path)?.Milliseconds ?? []).Count > 0)
        {
            return null;
        }

        double across = (double)facts.Width / menuWidth;
        double down = (double)facts.Height / menuHeight;

        // How many of the picture's own pixels are behind each of the menu's.
        double detail = artwork.HowItFits switch
        {
            BackgroundFit.Fill => Math.Min(across, down) / artwork.WhatIsKept.Tidied().Zoom,
            _ => Math.Max(across, down),
        };

        double bigger = Math.Min(AtMost, detail);

        return bigger < WorthIt
            ? null
            : ((int)Math.Round(menuWidth * bigger), (int)Math.Round(menuHeight * bigger));
    }
}
