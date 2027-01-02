using DiscWright.Core;

namespace DiscWright.Machine;

/// <summary>The most a picture may weigh and measure, the same whichever system reads it.</summary>
public static class HowBigAPictureMayBe
{
    /// <summary>
    /// The most a picture somebody chooses may weigh. It is made smaller for
    /// the menu when it has to be: see <see cref="APictureMadeToFit"/>. The
    /// same as a look's may, and the same on the website.
    /// </summary>
    public const long MostAChosenPictureWeighs = ALookFile.MostABackgroundWeighs;

    /// <summary>The most pixels one may have, or reading it would take gigabytes: 200 million, twice the best camera's.</summary>
    public const long MostPixelsOfAChosenPicture = 200_000_000;

    /// <summary>The most a picture of a menu's design may weigh on the disc: far more than any needs.</summary>
    public const long MostAPictureOfADesignWeighs = DiscOverhead.MostAPictureOnTheDiscWeighs;

    /// <summary>
    /// The most it may measure either way. A menu is 760 by 480, and a
    /// picture many times that is read off a disc for nothing.
    /// </summary>
    public const int MostAPictureOfADesignMeasures = 4096;
}
