using DiscWright.Core;

namespace DiscWright.Machine;

/// <summary>
/// An animation on the menu, written as a GIF that an old engine can hold.
/// Whoever reads the pictures hands them over, so it is the same file of them
/// on both systems.
/// </summary>
public static class AnAnimationMadeToFit
{
    /// <summary>
    /// An animation written at the most of its own size that a menu may have,
    /// or false when it has not two pictures.
    /// </summary>
    /// <param name="each">Hands over the pixels of each picture asked for, in turn, lent for the call only.</param>
    public static bool Write(
        string destination,
        int wide,
        int high,
        int mostEitherWay,
        long mostBytes,
        IReadOnlyList<int> milliseconds,
        int loops,
        Action<int[], int, int>? change,
        Action<IReadOnlySet<int>, Action<int, int[]>> each)
    {
        double by = APictureMadeToFit.ByItsSides(wide, high, mostEitherWay, moves: true);

        while (true)
        {
            int toWide = APictureMadeToFit.Side(wide, by);
            int toHigh = APictureMadeToFit.Side(high, by);
            IReadOnlyList<KeptPicture> kept = MovingBackground.Keeping(milliseconds, MovingBackground.MostPicturesOf(toWide, toHigh));
            Dictionary<int, int> shows = kept.ToDictionary(picture => picture.From, picture => picture.Milliseconds);

            // A few of them first, spread through it, which say what all of
            // them will weigh: a long one is not written whole to be thrown away.
            const int AFew = 6;
            HashSet<int> few = [.. Enumerable.Range(0, Math.Min(AFew, kept.Count)).Select(n => kept[n * kept.Count / Math.Min(AFew, kept.Count)].From)];

            if (kept.Count > AFew * 2)
            {
                long some = Written(few).LongLength;
                double less = APictureMadeToFit.ByItsWeight(some * kept.Count / few.Count, mostBytes);

                if (less < 1)
                {
                    by = Smaller(by * less);
                    continue;
                }
            }

            byte[] written = Written(shows.Keys.ToHashSet());

            if (written.Length == 0)
            {
                return false;
            }

            if (written.LongLength > mostBytes)
            {
                by = Smaller(by * APictureMadeToFit.ByItsWeight(written.LongLength, mostBytes));
                continue;
            }

            File.WriteAllBytes(destination, written);
            return true;

            // Made smaller at all, it is also made to what an old engine can hold.
            double Smaller(double to) => Math.Min(to, Math.Sqrt(APictureMadeToFit.MostOfAMovingOne / ((double)wide * high)));

            byte[] Written(HashSet<int> wanted)
            {
                List<AGifWritten.APicture> pictures = [];

                each(wanted, (at, lent) =>
                {
                    int[] pixels = toWide == wide && toHigh == high ? (int[])lent.Clone() : APictureMadeToFit.Averaged(lent, wide, high, toWide, toHigh);
                    change?.Invoke(pixels, toWide, toHigh);
                    pictures.Add(new AGifWritten.APicture(pixels, shows[at] / 10));
                });

                return pictures.Count < 2 ? [] : AGifWritten.Of(toWide, toHigh, pictures, loops);
            }
        }
    }
}
