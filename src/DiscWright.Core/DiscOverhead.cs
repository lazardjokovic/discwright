using DiscWright.Core.Video;

namespace DiscWright.Core;

/// <summary>
/// What a disc carries before any of the game goes on it.
/// </summary>
/// <remarks>
/// Taken off the capacity once, up front, because every disc in a set carries
/// the same thing: the menu, the autorun, the icon, the artwork and the
/// checksum list. A file that will not fit one disc will not fit any of them.
/// </remarks>
public static class DiscOverhead
{
    /// <summary>
    /// The menu, the autorun file, the checksum list and room to be wrong in.
    /// </summary>
    /// <remarks>
    /// Carried over from v1. The menu and autorun are a few kilobytes between
    /// them, and the checksum list is roughly ninety bytes a file, so ten
    /// thousand files is under a megabyte. The rest is slack, and slack on a
    /// disc is cheaper than a build that fails at ninety nine per cent.
    /// </remarks>
    private const long TheMenuAndRoomToBeWrongIn = 2L * 1024 * 1024;

    /// <summary>
    /// How much of a disc is gone before the game is on it.
    /// </summary>
    /// <param name="sizeOf">
    /// How big a file is, asked of the caller rather than measured here,
    /// because this has to stay testable without a disk.
    /// </param>
    public static long For(DiscProject project, Func<string, long> sizeOf)
    {
        long bytes = TheMenuAndRoomToBeWrongIn;

        // Music is overhead rather than payload: it belongs to the menu, and
        // every disc of a set has a menu of its own to play it, so every disc
        // carries a copy. An OGG goes on as a WAV, many times its size, and
        // is asked about as that.
        if (project.Extras?.MusicPath is not null)
        {
            bytes += sizeOf(OggAsAWave.AskedAsAWave(project.Extras.MusicPath));
        }

        // The most the picture for Linux can be, and not what it will be,
        // which nobody knows before the icon is drawn.
        if (project.Options.LinuxNameAndIcon)
        {
            bytes += TheLinuxIcon.AtMost;
        }

        // The menu's sounds, on every disc for the same reason.
        if (project.Extras?.MoveSoundPath is string move)
        {
            bytes += sizeOf(OggAsAWave.AskedAsAWave(move));
        }

        if (project.Extras?.PressSoundPath is string press)
        {
            bytes += sizeOf(OggAsAWave.AskedAsAWave(press));
        }

        // A design's pictures, written again onto every disc.
        foreach (string file in project.DesignOnTheDisc?.Files ?? [])
        {
            bytes += OnceWritten(file, sizeOf(file));
        }

        // And those changed are written again, each beside the rest: twice
        // the source, for a picture that packs worse than it did.
        foreach ((_, DesignPicture picture, _) in project.DesignOnTheDisc?.NamesOfTheChanged() ?? [])
        {
            bytes += OnceWritten(picture.File, 2 * sizeOf(picture.File));
        }

        DiscArtwork? artwork = project.Artwork;

        if (artwork is null)
        {
            return bytes;
        }

        // Twice the source, because what lands on the disc is not the file that
        // was picked. An icon becomes a .ico with seven frames in it and a
        // background is redrawn at the menu's size, and either can come out
        // larger than it went in.
        if (artwork.IconPath is not null)
        {
            bytes += 2 * sizeOf(artwork.IconPath);
        }

        if (artwork.BackgroundPath is not null)
        {
            bytes += 2 * sizeOf(artwork.BackgroundPath);

            // And the most its pictures may take, when it moves. Twice the
            // file is not enough for them: xniwo's 2.3 MB WebP of 64 pictures
            // is 6 MB of JPEGs at the menu's size.
            if (artwork.BackgroundMoves)
            {
                bytes += MovingBackground.MostBytes;
            }
            else
            {
                // The sharper one beside it: see TheBackgroundSharp.
                bytes += TheBackgroundSharp.MostBytes;
            }
        }

        // The menu's own font, on every disc. At its own
        // size: wrapped for the disc it is squeezed and comes out smaller.
        if (artwork.MenuFontPath is not null)
        {
            bytes += sizeOf(artwork.MenuFontPath);
        }

        // The printable artwork is copied exactly as it was given, so it counts
        // once and at its own size. v1 left these out of the sum, which is fine
        // until somebody picks a 60 MB scan of a sleeve and the last disc of a
        // set comes up short.
        // Counted always, because it is copied always.
        {
            if (artwork.CoverPath is not null)
            {
                bytes += sizeOf(artwork.CoverPath);
            }

            if (artwork.DiscFacePath is not null)
            {
                bytes += sizeOf(artwork.DiscFacePath);
            }
        }

        return bytes;
    }

    /// <summary>The most a picture of a design may weigh once it is on a disc: a bigger one is made smaller first.</summary>
    public const long MostAPictureOnTheDiscWeighs = 20L * 1024 * 1024;

    /// <summary>
    /// What a design's picture may come to on the disc. One that may move is
    /// written with every picture of it whole, which is many times what its
    /// maker's file stores, and none is written bigger than the most.
    /// </summary>
    private static long OnceWritten(string file, long weighs) =>
        Math.Min(
            AVideoForTheMenu.IsOne(file) ? AVideoForTheMenu.MostBytes : MostAPictureOnTheDiscWeighs,
            APath.GetExtension(file).ToLowerInvariant() is ".gif" or ".webp" ? 10 * weighs : weighs);
}
