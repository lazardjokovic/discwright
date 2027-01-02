namespace DiscWright.Linux;

/// <summary>
/// A picture made for a printer, in four inks, as it looks on a screen.
/// </summary>
/// <remarks>
/// A cover somebody had made for printing says how much cyan, magenta, yellow
/// and black goes on the paper. Taken at their word those come out glaring: on
/// paper, cyan is a calm blue. Windows knows how the inks look. Here the
/// sixteen ways of printing each ink wholly or not at all are kept as Windows
/// shows them, and what is in between is mixed from those. Over 6,561 mixtures
/// that is 5 of 255 beside Windows, and taking the inks at their word is 21.
/// </remarks>
internal static class ThePrintersColours
{
    /// <summary>Red, green and blue of each, by which inks are on it: 8 is cyan, 4 magenta, 2 yellow, 1 black.</summary>
    private static readonly int[] OnPaper =
    [
        0xFFFFFE, 0x181717, 0xFFF010, 0x020000, 0xE82583, 0x0E0E0F, 0xE5322C, 0x120D0B,
        0x009ED6, 0x13130E, 0x009641, 0x0E0F0C, 0x422874, 0x0B0B0E, 0x413328, 0x020000,
    ];

    /// <summary>A little black darkens less than its share, which was measured too.</summary>
    private static readonly float[] Black = [.. Enumerable.Range(0, 256).Select(each => MathF.Pow(each / 255f, 1.2f))];

    /// <summary>One pixel as the screen shows it, from how much of each ink there is, 255 being all of it.</summary>
    public static int OnAScreen(byte cyan, byte magenta, byte yellow, byte black)
    {
        float c = cyan / 255f, m = magenta / 255f, y = yellow / 255f, k = Black[black];
        float red = 0, green = 0, blue = 0;

        for (int inks = 0; inks < OnPaper.Length; inks++)
        {
            float share = ((inks & 8) != 0 ? c : 1 - c) * ((inks & 4) != 0 ? m : 1 - m)
                * ((inks & 2) != 0 ? y : 1 - y) * ((inks & 1) != 0 ? k : 1 - k);

            if (share > 0)
            {
                int colour = OnPaper[inks];
                red += share * (colour >> 16);
                green += share * ((colour >> 8) & 0xFF);
                blue += share * (colour & 0xFF);
            }
        }

        return unchecked((int)0xFF000000) | ((int)(red + 0.5f) << 16) | ((int)(green + 0.5f) << 8) | (int)(blue + 0.5f);
    }
}
