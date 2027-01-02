using System.Globalization;
using System.Text.RegularExpressions;

using SkiaSharp;

namespace DiscWright.Linux.ThePage;

/// <summary>A part of a window that is kept, in real points from its top left corner.</summary>
public readonly record struct APieceOfAWindow(int Left, int Top, int Wide, int High);

/// <summary>
/// Which of a menu's window is kept when it takes the shape of its border or
/// has round corners. The twin of Shaper.cs in DiscWright.Menu, the small
/// program every such disc carries, which does it on Windows.
/// </summary>
/// <remarks>
/// Worked out the same way to the pixel, so that a menu seen here ends where
/// it will end on a Windows PC. A test asks that program and this one the
/// same things.
/// </remarks>
public sealed partial class TheShapeOfAWindow
{
    /// <summary>A pixel less solid than this is see-through.</summary>
    private const int Solid = 128;

    private readonly string _from;
    private readonly int _pageWide;
    private readonly int _pageHigh;

    private TheShapeOfAWindow(string from, int pageWide, int pageHigh) =>
        (_from, _pageWide, _pageHigh) = (from, pageWide, pageHigh);

    /// <summary>The picture it is cut to, or nothing when only its corners are cut round.</summary>
    public string? Picture => Radius is null ? _from : null;

    private int? Radius =>
        _from.StartsWith("round:", StringComparison.Ordinal)
            && int.TryParse(_from["round:".Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int radius) ? radius : null;

    /// <summary>What the line asks for that starts that program on Windows, or nothing when it is another line.</summary>
    public static TheShapeOfAWindow? Asked(string line)
    {
        Match said = TheLine().Match(line);

        return said.Success
            && int.TryParse(said.Groups["wide"].Value, CultureInfo.InvariantCulture, out int wide) && wide > 0
            && int.TryParse(said.Groups["high"].Value, CultureInfo.InvariantCulture, out int high) && high > 0
            ? new TheShapeOfAWindow(PathsInThePage.OutOf(said.Groups["from"].Value), wide, high)
            : null;
    }

    /// <summary>What is kept of a window as big as this inside, or nothing when the picture cannot be read.</summary>
    public IReadOnlyList<APieceOfAWindow>? KeptOf(int wide, int high)
    {
        if (Radius is int radius)
        {
            return Rounded(radius, wide, high, _pageWide, _pageHigh);
        }

        using SKBitmap? picture = SKBitmap.Decode(_from);

        if (picture is null)
        {
            return null;
        }

        bool[] solid = [.. picture.Pixels.Select(pixel => pixel.Alpha >= Solid)];

        return Kept(Inside(solid, picture.Width, picture.Height), picture.Width, picture.Height, wide, high);
    }

    /// <summary>
    /// Everything but the see-through pixels that can be reached from the
    /// picture's edge. A hole in the middle of a frame is where the background
    /// shows, and stays part of the window.
    /// </summary>
    internal static bool[] Inside(bool[] solid, int w, int h)
    {
        bool[] inside = new bool[w * h];
        Array.Fill(inside, true);
        Stack<int> todo = new();

        for (int x = 0; x < w; x++)
        {
            todo.Push(x);
            todo.Push(((h - 1) * w) + x);
        }

        for (int y = 0; y < h; y++)
        {
            todo.Push(y * w);
            todo.Push((y * w) + w - 1);
        }

        while (todo.TryPop(out int at))
        {
            if (!inside[at] || solid[at])
            {
                continue;
            }

            inside[at] = false;
            (int y, int x) = Math.DivRem(at, w);

            if (x > 0) { todo.Push(at - 1); }
            if (x < w - 1) { todo.Push(at + 1); }
            if (y > 0) { todo.Push(at - w); }
            if (y < h - 1) { todo.Push(at + w); }
        }

        return inside;
    }

    /// <summary>
    /// The picture, w by h, laid over an inside of wide by high. A pixel of
    /// the window is kept when its middle is in a pixel of the picture that is.
    /// </summary>
    public static List<APieceOfAWindow> Kept(bool[] inside, int w, int h, int wide, int high)
    {
        List<APieceOfAWindow> pieces = [];

        for (int y = 0; y < h; y++)
        {
            int top = From(y, h, high), bottom = From(y + 1, h, high), x = 0;

            while (bottom > top && x < w)
            {
                if (!inside[(y * w) + x])
                {
                    x++;
                    continue;
                }

                int from = x;

                while (x < w && inside[(y * w) + x])
                {
                    x++;
                }

                int left = From(from, w, wide), right = From(x, w, wide);

                if (right > left)
                {
                    pieces.Add(new APieceOfAWindow(left, top, right - left, bottom - top));
                }
            }
        }

        return pieces;
    }

    /// <summary>Its corners cut round. The radius is in the page's own pixels and grows with the page.</summary>
    internal static List<APieceOfAWindow> Rounded(int radius, int wide, int high, int pageWide, int pageHigh)
    {
        double across = Math.Min((double)radius * wide / pageWide, wide / 2.0), down = Math.Min((double)radius * high / pageHigh, high / 2.0);
        List<APieceOfAWindow> pieces = [];

        for (int y = 0; y < high; y++)
        {
            // How far this row's middle is into the corner, 0 where it ends and 1 at the very edge.
            double into = down > 0 ? Math.Max(0, 1 - (Math.Min(y + 0.5, high - y - 0.5) / down)) : 0;
            int cut = (int)Math.Ceiling((across * (1 - Math.Sqrt(1 - (into * into)))) - 0.5);

            if (wide > 2 * cut)
            {
                pieces.Add(new APieceOfAWindow(cut, y, wide - (2 * cut), 1));
            }
        }

        return pieces;
    }

    /// <summary>The first pixel of the window whose middle is at or past this edge of the picture's.</summary>
    private static int From(int edge, int of, int over) => (int)Math.Ceiling(((double)edge * over / of) - 0.5);

    [GeneratedRegex("^\"[^\"]*shape\\.exe\" \"[^\"]*\" \"(?<from>[^\"]+)\" (?<wide>\\d+) (?<high>\\d+)$", RegexOptions.IgnoreCase)]
    private static partial Regex TheLine();
}
