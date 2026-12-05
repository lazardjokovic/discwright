namespace DiscWright.Core;

/// <summary>
/// A background that moves: which of its pictures go onto the disc, and how
/// long each one shows.
/// </summary>
/// <remarks>
/// <para>
/// The owner, 5 December 2026, after the animated WebP test showed only its
/// first picture: "why dont we have animated backgrounds?" xniwo asked for
/// them in discwright#98, 30 November, with two of their own made at the
/// menu's exact size, 64 and 44 pictures at ten a second.
/// </para>
/// <para>
/// The menu's engine can show neither WebP nor an animated PNG, and an
/// animated GIF of its own would cost the picture its colours and stops when
/// Esc is pressed, which is the menu's key for going back. So each picture
/// goes onto the disc as a JPEG of its own and the menu's script changes
/// which one the stage wears. The first is still written as the menu's
/// ordinary background as well, so the menu is drawn at once and anything
/// that cannot run the script still shows the picture.
/// </para>
/// <para>
/// Bounded, because every disc of a set carries the menu and a CD reads a few
/// megabytes a second: no more than <see cref="MostPictures"/> pictures and,
/// written, no more than <see cref="MostBytes"/>. A longer animation keeps
/// pictures evenly spread through it and each kept one shows for as long as
/// those it stands for did, so it runs at its own speed with fewer steps.
/// </para>
/// </remarks>
public static class MovingBackground
{
    /// <summary>The most pictures a moving background keeps.</summary>
    /// <remarks>
    /// Each one is held whole in memory by the menu's engine once loaded,
    /// 760 by 480 at four bytes a pixel, so a hundred is about 140 MB.
    /// </remarks>
    public const int MostPictures = 100;

    /// <summary>
    /// The most a moving background may take on the disc, which is also what
    /// the disc's plan sets aside for it.
    /// </summary>
    public const long MostBytes = 16L * 1024 * 1024;

    /// <summary>
    /// How long a picture shows when its file says it should not show at all.
    /// </summary>
    /// <remarks>
    /// A GIF saying 0 or 1 hundredths of a second means "as fast as you like",
    /// and every browser has shown those at a tenth of a second for twenty
    /// years, so that is what somebody who made one has seen it do.
    /// </remarks>
    public const int WhenItSaysNothing = 100;

    /// <summary>
    /// The pictures to keep from an animation whose pictures show for these
    /// times, in milliseconds, or none when it does not move.
    /// </summary>
    public static IReadOnlyList<KeptPicture> Keeping(IReadOnlyList<int> milliseconds)
    {
        if (milliseconds.Count < 2)
        {
            return [];
        }

        int[] times = [.. milliseconds.Select(time => time <= 10 ? WhenItSaysNothing : time)];
        int keep = Math.Min(times.Length, MostPictures);
        List<KeptPicture> kept = [];

        for (int at = 0; at < keep; at++)
        {
            // Spread evenly: the first picture always, and each kept one
            // standing for itself and those after it up to the next.
            int from = (int)((long)at * times.Length / keep);
            int upTo = (int)((long)(at + 1) * times.Length / keep);
            int shows = 0;

            for (int each = from; each < upTo; each++)
            {
                shows += times[each];
            }

            kept.Add(new KeptPicture(from, shows));
        }

        return kept;
    }

    /// <summary>What a kept picture is called beside the menu, counting from one.</summary>
    public static string NameOf(int number) =>
        "background-" + number.ToString("000", System.Globalization.CultureInfo.InvariantCulture) + ".jpg";
}

/// <summary>One picture of a moving background that goes onto the disc.</summary>
/// <param name="From">Which picture of the original it is, counting from nought.</param>
/// <param name="Milliseconds">How long it shows before the next.</param>
public sealed record KeptPicture(int From, int Milliseconds);
