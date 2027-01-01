namespace DiscWright.Machine;

/// <summary>
/// Where on the menu a picture is drawn that is almost never its shape.
/// </summary>
public static class WhereAPictureGoes
{
    /// <summary>
    /// Where a picture goes when it keeps its proportions: in the middle,
    /// grown or shrunk until it covers the frame, or until all of it is in.
    /// </summary>
    public static (int Left, int Top, int Wide, int High) InTheMiddle(int wide, int high, int width, int height, bool covering)
    {
        double across = (double)width / wide;
        double down = (double)height / high;
        double scale = covering ? Math.Max(across, down) : Math.Min(across, down);

        // Rounded up when covering, so a picture a hair short of the frame
        // never leaves a line of nothing down one side.
        int drawnWidth = covering
            ? (int)Math.Ceiling(wide * scale)
            : Math.Max(1, (int)Math.Round(wide * scale));
        int drawnHeight = covering
            ? (int)Math.Ceiling(high * scale)
            : Math.Max(1, (int)Math.Round(high * scale));

        return ((width - drawnWidth) / 2, (height - drawnHeight) / 2, drawnWidth, drawnHeight);
    }
}
