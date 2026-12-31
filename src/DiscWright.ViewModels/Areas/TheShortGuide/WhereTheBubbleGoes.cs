namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Where the guide's bubble stands beside what it is about.
/// </summary>
/// <remarks>
/// Here and not in the window, so a test can try every size of window: a
/// bubble half out of a small one cannot be read, and its buttons not pressed.
/// </remarks>
/// <param name="Left">Its left edge.</param>
/// <param name="Top">Its top edge.</param>
/// <param name="PointsAt">Where along its edge the little arrow is, from the window's left.</param>
/// <param name="IsUnder">Whether it is under what it is about, and points up.</param>
public readonly record struct WhereTheBubbleGoes(double Left, double Top, double PointsAt, bool IsUnder)
{
    /// <summary>What stays free between it and the window's edge.</summary>
    public const double Margin = 12;

    /// <summary>What stays free between it and what it is about, for the arrow.</summary>
    public const double Gap = 14;

    private const double FromTheCorner = 20;

    /// <summary>Under what it is about when there is room, above it when not, and never out of the window.</summary>
    public static WhereTheBubbleGoes Beside(
        (double Left, double Top, double Right, double Bottom) about, double wide, double high, double windowWide, double windowHigh)
    {
        double middle = (about.Left + about.Right) / 2;
        double left = Within(middle - (wide / 2), windowWide - wide);
        bool under = about.Bottom + Gap + high <= windowHigh - Margin
            || windowHigh - about.Bottom >= about.Top;
        double top = Within(under ? about.Bottom + Gap : about.Top - Gap - high, windowHigh - high);

        return new(left, top, Math.Clamp(middle, left + FromTheCorner, left + wide - FromTheCorner), under);
    }

    private static double Within(double at, double most) => Math.Max(Margin, Math.Min(at, most - Margin));
}
