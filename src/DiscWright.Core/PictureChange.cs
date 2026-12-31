namespace DiscWright.Core;

/// <summary>
/// A picture made brighter or darker, paler or stronger, or softer: xniwo,
/// discwright#98, 30 December 2026, for a background words are hard to read
/// on.
/// </summary>
/// <remarks>
/// The menu's engine can draw none of the three by itself, so a disc carries
/// the picture already changed. The page a menu is arranged in changes it the
/// same way while it is chosen, by the page's changeThePixels. The sums are
/// the same to the last pixel, and a test holds the two together.
/// </remarks>
/// <param name="Light">From -100, black, to 100, white. 0 is as it is.</param>
/// <param name="Vivid">From 0, grey, to 200. 100 is as it is.</param>
/// <param name="Blur">How soft, in the menu's pixels, 0 to <see cref="SoftestBlur"/>.</param>
public sealed record PictureChange(int Light = 0, int Vivid = 100, int Blur = 0)
{
    /// <summary>The most a picture is softened, in the menu's pixels. The page's own number is in its rows.</summary>
    public const int SoftestBlur = 20;

    /// <summary>Nothing for a picture that is left as it is.</summary>
    public static PictureChange? Of(int light, int vivid, int blur) =>
        light == 0 && vivid == 100 && blur <= 0 ? null : new PictureChange(light, vivid, blur);

    /// <summary>
    /// The pixels changed where they are, a whole number each: how solid,
    /// red, green and blue, from the top.
    /// </summary>
    /// <param name="shownWide">How wide the picture is on the menu, which is what a blur is measured in.</param>
    /// <param name="shownHigh">And how high.</param>
    public void Change(int[] pixels, int wide, int high, double shownWide, double shownHigh)
    {
        int across = Reach(shownWide > 0 ? wide / shownWide : 0), down = Reach(shownHigh > 0 ? high / shownHigh : 0);

        if (Light != 0 || Vivid != 100)
        {
            Parallel.For(0, high, row =>
            {
                for (int at = row * wide; at < (row + 1) * wide; at++)
                {
                    pixels[at] = Coloured(pixels[at]);
                }
            });
        }

        if (across == 0 && down == 0)
        {
            return;
        }

        // What is see-through weighs as much as is seen of it, or its colour,
        // which nobody ever saw, would come out along every edge.
        bool clear = Array.Exists(pixels, pixel => (uint)pixel >> 24 != 255);

        if (clear)
        {
            for (int at = 0; at < pixels.Length; at++)
            {
                int solid = (int)((uint)pixels[at] >> 24);
                pixels[at] = Each(pixels[at], one => Whole(one * solid / 255.0));
            }
        }

        if (across > 0)
        {
            Parallel.For(0, high, () => (new double[wide], new double[wide]), (row, _, room) =>
            {
                SoftenALine(pixels, row * wide, 1, wide, across, room.Item1, room.Item2);
                return room;
            }, _ => { });
        }

        if (down > 0)
        {
            Parallel.For(0, wide, () => (new double[high], new double[high]), (column, _, room) =>
            {
                SoftenALine(pixels, column, wide, high, down, room.Item1, room.Item2);
                return room;
            }, _ => { });
        }

        if (clear)
        {
            for (int at = 0; at < pixels.Length; at++)
            {
                int solid = (int)((uint)pixels[at] >> 24);
                pixels[at] = Each(pixels[at], one => solid == 0 ? 0 : Math.Min(255, Whole(one * 255.0 / solid)));
            }
        }
    }

    private int Reach(double pixels) => Whole(Blur * pixels / 2);

    private static int Whole(double number) => (int)Math.Floor(number + 0.5);

    private int Coloured(int pixel)
    {
        double red = (pixel >> 16) & 255, green = (pixel >> 8) & 255, blue = pixel & 255;
        double grey = (0.299 * red) + (0.587 * green) + (0.114 * blue);
        double share = Vivid / 100.0, much = Math.Abs(Light / 100.0), towards = Light > 0 ? 255 : 0;

        return (pixel & unchecked((int)0xFF000000)) | (One(red) << 16) | (One(green) << 8) | One(blue);

        int One(double colour)
        {
            double value = Math.Clamp(grey + ((colour - grey) * share), 0, 255);

            return Whole(value + ((towards - value) * much));
        }
    }

    private static int Each(int pixel, Func<int, int> to) =>
        (pixel & unchecked((int)0xFF000000)) | (to((pixel >> 16) & 255) << 16) | (to((pixel >> 8) & 255) << 8) | to(pixel & 255);

    // One line of the picture, its four colours one after another: each pixel
    // the middle of those round it, three times over. Past its end a line goes
    // on as its last pixel. The page's softenALine.
    private static void SoftenALine(int[] pixels, int start, int step, int count, int reach, double[] from, double[] to)
    {
        int last = count - 1, whole = (2 * reach) + 1;

        for (int colour = 0; colour < 32; colour += 8)
        {
            for (int at = 0; at < count; at++)
            {
                from[at] = (int)(((uint)pixels[start + (at * step)] >> colour) & 255);
            }

            for (int pass = 0; pass < 3; pass++)
            {
                double sum = from[0] * (reach + 1);

                for (int at = 1; at <= reach; at++)
                {
                    sum += from[Math.Min(at, last)];
                }

                for (int at = 0; at < count; at++)
                {
                    to[at] = sum / whole;
                    sum += from[Math.Min(at + reach + 1, last)] - from[Math.Max(at - reach, 0)];
                }

                (from, to) = (to, from);
            }

            for (int at = 0; at < count; at++)
            {
                int place = start + (at * step);
                pixels[place] = (int)(((uint)pixels[place] & ~(255u << colour)) | ((uint)Whole(from[at]) << colour));
            }
        }
    }
}
