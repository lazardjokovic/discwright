namespace DiscWright.Machine;

/// <summary>
/// The pictures of a GIF, each laid on what came before it as the GIF says.
/// </summary>
/// <remarks>
/// What a picture leaves for the next is its disposal: left where it is
/// (0 and 1), cleared to nothing (2), or put back as it was before it was
/// drawn (3). Cleared to nothing rather than to the GIF's background colour,
/// which is what browsers do and so what its maker saw.
/// </remarks>
public static class AGifsPictures
{
    /// <summary>
    /// The most a GIF's own size may come to, in pixels, before it is taken
    /// to be damaged. An 8K screen is half of it. A GIF says its size in its
    /// first ten bytes, up to 65,535 either way, and one byte gone wrong
    /// there asked for sixteen gigabytes to draw it in.
    /// </summary>
    private const long MostOfACanvas = 64L * 1024 * 1024;

    /// <summary>Whether a GIF says a size nobody can draw it in.</summary>
    public static bool IsBeyondDrawing((int Wide, int High) size) => (long)size.Wide * size.High > MostOfACanvas;

    /// <summary>What one picture of a GIF puts on the whole of it, and what it leaves behind.</summary>
    public sealed record APatch(int[] Pixels, int Left, int Top, int Wide, int High, int Disposal);

    /// <summary>
    /// Each picture as the pixels themselves: alpha, red, green and blue in one
    /// number each, a row after a row. The pixels are lent for the call only.
    /// </summary>
    /// <remarks>
    /// A picture in the middle that cannot be read leaves what was there
    /// before it, and the rest go on, as a browser shows such a GIF. xniwo,
    /// discwright#98, 25 December 2026: "testing out random web gif creations
    /// until it bugged out with any image". One of nothing by nothing pixels
    /// threw out of here, past everything that takes a picture, and so did
    /// one put past the edge of its own GIF.
    /// </remarks>
    public static void Lay(int pictures, int width, int height, Func<int, APatch?> stored, Action<int, int[], int, int> each)
    {
        int[] canvas = new int[width * height];

        for (int at = 0; at < pictures; at++)
        {
            if (stored(at) is not APatch patch)
            {
                each(at, canvas, width, height);
                continue;
            }

            int[]? before = patch.Disposal == 3 ? (int[])canvas.Clone() : null;

            // Only where the patch is not see-through: a GIF's pixel is
            // either there or not, so this is all the blending it needs.
            for (int y = 0; y < patch.High; y++)
            {
                for (int x = 0; x < patch.Wide; x++)
                {
                    int pixel = patch.Pixels[(y * patch.Wide) + x];

                    if (((pixel >>> 24) & 0xFF) != 0)
                    {
                        canvas[((patch.Top + y) * width) + patch.Left + x] = pixel;
                    }
                }
            }

            each(at, canvas, width, height);

            if (patch.Disposal == 2)
            {
                for (int y = 0; y < patch.High; y++)
                {
                    Array.Clear(canvas, ((patch.Top + y) * width) + patch.Left, patch.Wide);
                }
            }
            else if (before is not null)
            {
                canvas = before;
            }
        }
    }
}
