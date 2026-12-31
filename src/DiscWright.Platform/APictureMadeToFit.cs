using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace DiscWright.Platform;

/// <summary>
/// What a picture too big for a menu is made smaller to, and how.
/// </summary>
/// <remarks>
/// Until 2.6.0 one over 20 MB or 4,096 pixels was refused, and somebody had to
/// go and make it smaller elsewhere. xniwo, discwright#98, 20 December 2026,
/// met it with animations of 39.7 MB. Now any picture up to 200 MB is taken,
/// and what the menu wears is made to fit. The person's own file is only read.
/// </remarks>
public static class APictureMadeToFit
{
    /// <summary>The most pixels a moving picture made smaller keeps: a menu drawn at twice its size, which is what a hundred of them may take.</summary>
    public const double MostOfAMovingOne = 1520.0 * 960;

    /// <summary>
    /// How much of its size a picture keeps so neither side is over the most,
    /// and a moving one is not more than an old engine can hold. One, or less.
    /// </summary>
    public static double ByItsSides(int wide, int high, int mostEitherWay, bool moves)
    {
        double by = Math.Min(1, (double)mostEitherWay / Math.Max(wide, high));

        return moves && by < 1 ? Math.Min(by, Math.Sqrt(MostOfAMovingOne / ((double)wide * high))) : by;
    }

    /// <summary>
    /// How much of its size one keeps that would weigh this much and may weigh
    /// that much. A little under what the numbers say, since a smaller picture
    /// packs a little worse.
    /// </summary>
    public static double ByItsWeight(long weighs, long most) =>
        weighs <= most ? 1 : Math.Sqrt((double)most / weighs) * 0.94;

    /// <summary>A side made that much smaller, and never nothing.</summary>
    public static int Side(int side, double by) => Math.Max(1, (int)Math.Round(side * by));

    /// <summary>A still picture drawn smaller, as fine as Windows draws one.</summary>
    public static Bitmap Drawn(Image original, double by)
    {
        int wide = Side(original.Width, by);
        int high = Side(original.Height, by);
        Bitmap smaller = new(wide, high, PixelFormat.Format32bppPArgb);

        using Graphics drawing = Graphics.FromImage(smaller);
        using ImageAttributes edges = new();

        // Copied rather than laid on, so what is see-through stays so, and
        // the edge pulls in no black from outside the picture.
        drawing.CompositingMode = CompositingMode.SourceCopy;
        drawing.InterpolationMode = InterpolationMode.HighQualityBicubic;
        drawing.PixelOffsetMode = PixelOffsetMode.HighQuality;
        edges.SetWrapMode(WrapMode.TileFlipXY);
        drawing.DrawImage(original, new Rectangle(0, 0, wide, high), 0, 0, original.Width, original.Height, GraphicsUnit.Pixel, edges);

        return smaller;
    }

    /// <summary>
    /// One picture of an animation drawn smaller: every new pixel is what the
    /// old ones under it come to, as alpha, red, green and blue in one number.
    /// </summary>
    /// <remarks>
    /// What is see-through counts for how much of a pixel is there and nothing
    /// for its colour, or a dark rim would grow round everything. A GIF's
    /// pixel is there or not, so half there is there.
    /// </remarks>
    public static int[] Averaged(int[] pixels, int wide, int high, int toWide, int toHigh)
    {
        int[] made = new int[toWide * toHigh];

        Parallel.For(0, toHigh, y =>
        {
            int top = (int)((long)y * high / toHigh);
            int bottom = Math.Max(top + 1, (int)((long)(y + 1) * high / toHigh));

            for (int x = 0; x < toWide; x++)
            {
                int left = (int)((long)x * wide / toWide);
                int right = Math.Max(left + 1, (int)((long)(x + 1) * wide / toWide));
                long there = 0;
                long red = 0;
                long green = 0;
                long blue = 0;

                for (int row = top; row < bottom; row++)
                {
                    for (int at = (row * wide) + left; at < (row * wide) + right; at++)
                    {
                        int pixel = pixels[at];
                        int alpha = (pixel >>> 24) & 0xFF;
                        there += alpha;
                        red += alpha * ((pixel >> 16) & 0xFF);
                        green += alpha * ((pixel >> 8) & 0xFF);
                        blue += alpha * (pixel & 0xFF);
                    }
                }

                if (there * 2 >= 255L * (bottom - top) * (right - left))
                {
                    long half = there / 2;
                    made[(y * toWide) + x] = unchecked((int)0xFF000000)
                        | ((int)((red + half) / there) << 16) | ((int)((green + half) / there) << 8) | (int)((blue + half) / there);
                }
            }
        });

        return made;
    }
}
