using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// What takes each save of the page a menu is arranged in: the design to the
/// menu's look, how the background was framed to the artwork, which keeps
/// the one framing both windows show, and the heading typed there to the box
/// it is typed in here.
/// </summary>
/// <remarks>
/// <para>
/// The page says its heading and its framing in every save, starting from
/// what this window had when it was opened. Most saves are of something
/// else, so either is taken only when the page changed it since it last said
/// one. Taken whenever it differed from what is here, a heading typed or a
/// background zoomed in this window while the page is open was put back by
/// the page's next save of a button moved.
/// </para>
/// <para>
/// The first save has nothing said before it to be held against, so what
/// this window had as the page was opened is kept: see <see cref="Opened"/>.
/// </para>
/// </remarks>
public sealed class WhatThePageSays
{
    // The page writes four figures after the point, so what it hands back
    // of a framing it never touched is not quite the one it was given.
    private const double ASaysSo = 0.0002;

    private readonly MakeADisc _screen;

    private string? _heading;

    private KeptPart _framed = KeptPart.TheMiddle;

    /// <summary>What takes the saves of a page opened about now.</summary>
    public WhatThePageSays(MakeADisc screen)
    {
        _screen = screen;
        Opened();
    }

    /// <summary>A page has just been opened from what is on the window: that is what it starts by saying.</summary>
    public void Opened()
    {
        _heading = MenuLook.TidiedHeading(_screen.Look.MenuHeading);
        _framed = _screen.Artwork.TheFraming().Tidied();
    }

    /// <summary>Takes one save of the page.</summary>
    public void Take(string saved)
    {
        _screen.TakeTheDesign(saved);

        if (TheBackgroundWhole.FramedIn(saved) is KeptPart framed && !IsTheSame(framed, _framed))
        {
            _framed = framed;
            _screen.Artwork.TakeTheFramingFrom(saved);
        }

        if (TheHeadingTypedOnThePage.In(saved) is string typed && MenuLook.TidiedHeading(typed) != _heading)
        {
            _heading = MenuLook.TidiedHeading(typed);

            if (_heading != MenuLook.TidiedHeading(_screen.Look.MenuHeading))
            {
                _screen.Look.MenuHeading = typed;
            }
        }
    }

    private static bool IsTheSame(KeptPart one, KeptPart other) =>
        Math.Abs(one.Across - other.Across) < ASaysSo
            && Math.Abs(one.Down - other.Down) < ASaysSo
            && Math.Abs(one.Zoom - other.Zoom) < ASaysSo;
}
