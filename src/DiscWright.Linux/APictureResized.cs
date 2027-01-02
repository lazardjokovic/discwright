namespace DiscWright.Linux;

/// <summary>
/// A picture made another size, smooth and sharp as Windows makes one.
/// </summary>
/// <remarks>
/// Skia's own cubic looks at sixteen pixels however much smaller the picture
/// gets, and passes over all the others: a photograph brought down to the size
/// of a menu came out with every thin line broken. Here each new pixel is made
/// of all the old ones under it, which is what Windows' best way does.
/// </remarks>
internal static class APictureResized
{
    /// <summary>
    /// A part of a picture at another size. Past its edge a picture is taken
    /// to go on as itself folded back, so the rim keeps the picture's own
    /// colour and does not go half see-through.
    /// </summary>
    /// <param name="pixels">Alpha, red, green and blue in one number each, the colour not multiplied by the alpha.</param>
    public static int[] Of(int[] pixels, int wide, int high, double left, double top, double partWide, double partHigh, int toWide, int toHigh)
    {
        (int From, float[] Share)[] across = Shares(left, partWide, toWide);
        (int From, float[] Share)[] down = Shares(top, partHigh, toHigh);
        int firstRow = down.Min(each => each.From), lastRow = down.Max(each => each.From + each.Share.Length);
        float[][] rows = new float[lastRow - firstRow][];

        // Across first, one row of the old picture at a time, in numbers
        // multiplied by the alpha: what is see-through has no say in a colour.
        Parallel.For(0, rows.Length, row =>
        {
            int start = Folded(firstRow + row, high) * wide;
            float[] made = new float[toWide * 4];

            for (int x = 0; x < toWide; x++)
            {
                (int from, float[] share) = across[x];
                float alpha = 0, red = 0, green = 0, blue = 0;

                for (int each = 0; each < share.Length; each++)
                {
                    int pixel = pixels[start + Folded(from + each, wide)];
                    float there = share[each] * ((pixel >>> 24) & 0xFF);
                    alpha += there;
                    red += there * ((pixel >> 16) & 0xFF);
                    green += there * ((pixel >> 8) & 0xFF);
                    blue += there * (pixel & 0xFF);
                }

                (made[x * 4], made[(x * 4) + 1], made[(x * 4) + 2], made[(x * 4) + 3]) = (alpha, red, green, blue);
            }

            rows[row] = made;
        });

        int[] whole = new int[toWide * toHigh];

        Parallel.For(0, toHigh, y =>
        {
            (int from, float[] share) = down[y];

            for (int x = 0; x < toWide; x++)
            {
                float alpha = 0, red = 0, green = 0, blue = 0;

                for (int each = 0; each < share.Length; each++)
                {
                    float[] row = rows[from + each - firstRow];
                    alpha += share[each] * row[x * 4];
                    red += share[each] * row[(x * 4) + 1];
                    green += share[each] * row[(x * 4) + 2];
                    blue += share[each] * row[(x * 4) + 3];
                }

                if (alpha >= 0.5f)
                {
                    whole[(y * toWide) + x] = (Byte(alpha) << 24) | (Byte(red / alpha) << 16) | (Byte(green / alpha) << 8) | Byte(blue / alpha);
                }
            }
        });

        return whole;
    }

    private static int Byte(float value) => (int)Math.Clamp(value + 0.5f, 0, 255);

    private static int Folded(int at, int length)
    {
        at = (int)((uint)(at < 0 ? -at - 1 : at) % (uint)(length * 2));

        return at < length ? at : (length * 2) - 1 - at;
    }

    /// <summary>Which old pixels each new one is made of, and how much of each.</summary>
    private static (int From, float[] Share)[] Shares(double start, double length, int to)
    {
        double step = length / to;
        bool grows = step < 1;
        double wide = grows ? 1.1 : step, reach = 2 * wide;
        (int, float[])[] shares = new (int, float[])[to];

        for (int each = 0; each < to; each++)
        {
            double middle = start + ((each + 0.5) * step);
            int from = (int)Math.Floor(middle - reach + 0.5), until = (int)Math.Ceiling(middle + reach - 0.5);
            double[] share = new double[until - from + 1];

            for (int at = 0; at < share.Length; at++)
            {
                share[at] = Curve((from + at + 0.5 - middle) / wide, grows ? 0.1 : 0, grows ? 0.6 : 1);
            }

            double all = share.Sum();
            shares[each] = (from, [.. share.Select(one => (float)(one / all))]);
        }

        return shares;
    }

    /// <summary>
    /// How much a pixel that far away counts.
    /// </summary>
    /// <remarks>
    /// The well known family of cubic curves. Which of them Windows uses was
    /// found by fitting what it drew, 2 January 2027: soft 0 and sharp 1 when
    /// a picture gets smaller, 0.22 of 255 off on a photograph, and about 0.1
    /// and 0.6, a tenth wider, when it grows, 1.4 off on a picture of hard
    /// edges made seven times as big.
    /// </remarks>
    private static double Curve(double far, double soft, double sharp)
    {
        far = Math.Abs(far);

        return far < 1
                ? ((((12 - (9 * soft) - (6 * sharp)) * far) - 18 + (12 * soft) + (6 * sharp)) * far * far / 6) + 1 - (soft / 3)
            : far < 2
                ? (((((((-soft - (6 * sharp)) * far) + (6 * soft) + (30 * sharp)) * far) - (12 * soft) - (48 * sharp)) * far) + (8 * soft) + (24 * sharp)) / 6
            : 0;
    }
}
