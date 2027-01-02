using DiscWright.Core;

namespace DiscWright.Machine;

/// <summary>
/// The pictures of a moving background, written at the best quality that
/// keeps the lot within what the disc's plan set aside.
/// </summary>
public static class PicturesOfAMovingBackground
{
    /// <summary>
    /// The JPEG qualities a moving background is tried at, best first. Ninety
    /// kept xniwo's 64 pictures to 6 MB; lower is only for an animation of
    /// pictures that are noise all over, which no camera or game makes.
    /// </summary>
    private static readonly int[] TheQualitiesTried = [90, 80, 70, 60, 50, 40];

    /// <summary>Writes them.</summary>
    /// <param name="most">What they may take between them: <see cref="MovingBackground.MostBytes"/>.</param>
    /// <param name="named">Where each goes, by its number counting from one.</param>
    /// <param name="at">All of them as JPEG files of that quality.</param>
    public static void Write(long most, Func<int, string> named, Func<int, IReadOnlyList<byte[]>> at)
    {
        foreach (int quality in TheQualitiesTried)
        {
            IReadOnlyList<byte[]> written = at(quality);

            if (written.Sum(each => each.LongLength) <= most || quality == TheQualitiesTried[^1])
            {
                for (int each = 0; each < written.Count; each++)
                {
                    File.WriteAllBytes(named(each + 1), written[each]);
                }

                return;
            }
        }
    }
}
