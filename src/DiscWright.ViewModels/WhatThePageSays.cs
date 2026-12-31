using DiscWright.Core;

namespace DiscWright.ViewModels;

/// <summary>
/// What takes each save of the page a menu is arranged in: the design to the
/// menu's look, how the background was framed to the artwork, which keeps
/// the one framing both windows show, the heading typed there to the box it is
/// typed in here, and letters put back to light, their font and the window's
/// frame to the look, with the rest of it that is chosen there.
/// </summary>
/// <remarks>
/// <para>
/// The page says its heading and its framing in every save, starting from
/// what this window had when it was opened. Most saves are of something
/// else, so each is taken only when the page changed it since it last said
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

    // The colour of the letters as the page was opened with it, and as it
    // says it now: nothing is the letters' own.
    private string? _inkItOpenedWith;

    private string? _ink;

    // And whether the menu's window has no frame, the same two ways.
    private bool _hadNoFrame;

    private bool _hasNoFrame;

    // And the rest of the look that is chosen there, the same two ways.
    private MenuLook _lookItOpenedWith = MenuLook.Plain;

    private MenuLook _look = MenuLook.Plain;

    // And the font, the same two ways: by its name in the list, and by no
    // name for the file of somebody's own the page was opened in.
    private TheFontOfAMenu _fontItOpenedWith = new(MenuFont.Tahoma, null);

    private string _font = string.Empty;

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
        _inkItOpenedWith = _screen.Look.MenuInk;
        _ink = _inkItOpenedWith;
        _hadNoFrame = _screen.Look.MenuWithoutAFrame;
        _hasNoFrame = _hadNoFrame;
        _lookItOpenedWith = _screen.Look.AllOfIt();
        _look = _lookItOpenedWith;
        _fontItOpenedWith = TheWindowsFont();
        _font = _fontItOpenedWith.File is null ? MenuFonts.For(_fontItOpenedWith.Listed).InWords : string.Empty;
    }

    /// <summary>
    /// What the page would be written from if it were written now, to tell
    /// whether it has fallen behind the window.
    /// </summary>
    /// <remarks>
    /// A colour the page itself put back is counted as the one it was opened
    /// with, or Start again would make the page say the disc had moved on.
    /// Any other colour was chosen in the window, which the page cannot show.
    /// The frame and the font the same: one the page itself changed is counted as it was.
    /// </remarks>
    public string WhatItIsWrittenFrom() =>
        _screen.Preview.WhatAPageWouldBeWrittenFrom(
            look => TheLookSaidOnThePage.CountedAsItWasOpened(look, _look, _lookItOpenedWith) with
            {
                Ink = _screen.Look.MenuInk == _ink ? _inkItOpenedWith : _screen.Look.MenuInk,
                NoFrame = _screen.Look.MenuWithoutAFrame == _hasNoFrame ? _hadNoFrame : _screen.Look.MenuWithoutAFrame,
            },
            TheWindowsFont() == TheFontItSays(_font) ? _fontItOpenedWith : TheWindowsFont());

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

        if (TheInkSaidOnThePage.In(saved) is string said && said != (_ink ?? string.Empty))
        {
            // Chosen there, or started again, or that undone. A colour chosen
            // in the window since is somebody's own, and is left as it is.
            bool isStillThePages = _screen.Look.MenuInk == _ink;
            _ink = said.Length == 0 ? null : said;

            if (isStillThePages)
            {
                _screen.Look.MenuInkText = said;
            }
        }

        if (TheLookSaidOnThePage.In(saved, _look) is MenuLook look && look != _look)
        {
            MenuLook now = _screen.Look.AllOfIt(), taken = TheLookSaidOnThePage.Taken(now, _look, look);
            _look = look;

            if (taken != now)
            {
                _screen.Look.Wear(taken);
            }
        }

        if (TheFontSaidOnThePage.In(saved) is string font && font != _font)
        {
            // One chosen in the window since is left as it is, like a colour.
            bool isStillThePages = TheWindowsFont() == TheFontItSays(_font);
            _font = font;

            if (isStillThePages)
            {
                Wear(TheFontItSays(font));
            }
        }

        if (TheFrameSaidOnThePage.IsLeftOutIn(saved) is bool none && none != _hasNoFrame)
        {
            _hasNoFrame = none;
            _screen.Look.MenuWithoutAFrame = none;
        }
    }

    private TheFontOfAMenu TheWindowsFont() =>
        new(_screen.Look.TheMenusFont?.Which ?? MenuFont.Tahoma, _screen.Artwork.MenuFontFile);

    private TheFontOfAMenu TheFontItSays(string name) =>
        MenuFonts.Named(name) is MenuFont listed ? new(listed, null) : _fontItOpenedWith;

    private void Wear(TheFontOfAMenu font)
    {
        _screen.Look.TheMenusFont = MenuFonts.For(font.Listed);

        if (_screen.Artwork.MenuFontFile != font.File)
        {
            _screen.Artwork.MenuFontFile = font.File;
        }
    }

    /// <summary>
    /// Puts another picture behind the menu, chosen on the page, or takes the
    /// one there is off, for no path at all. A file that is not a picture
    /// changes nothing, and why is handed back to be said there.
    /// </summary>
    public string? TakeABackground(string path)
    {
        if (path.Length == 0)
        {
            _screen.Artwork.Background = null;
        }
        else if (_screen.Artwork.ThatPictureIsUsable(path))
        {
            _screen.Artwork.Background = path;
        }
        else
        {
            return _screen.Artwork.WhyNotThatPicture;
        }

        return null;
    }

    /// <summary>
    /// Has the background fit another way, chosen on the page. Any word but
    /// this program's own changes nothing.
    /// </summary>
    public string? TakeAWayToFit(string word)
    {
        if (WaysToFit.Named(word) is BackgroundFit how)
        {
            _screen.Artwork.HowTheBackgroundFits = WaysToFit.For(how);
        }

        return null;
    }

    /// <summary>
    /// Writes the menu in a font file of somebody's own, chosen on the page,
    /// and hands back what to say of it there: why it cannot be used, or what
    /// the window says beside it, about its licence and how it is drawn.
    /// </summary>
    public string? TakeAFont(string path)
    {
        if (!_screen.Artwork.ThatFontIsUsable(path))
        {
            string? why = _screen.Artwork.WhyNotThatFont;

            // It is said on the page, and is not still in the window later.
            _screen.Artwork.NothingIsSaidAboutAFont();

            return why;
        }

        _screen.Artwork.MenuFontFile = path;

        string toKnow = string.Join(" ", new[] { _screen.Artwork.WhatThatFontsMakerSays, _screen.Artwork.HowTheMenuDrawsThatFont }.Where(each => each is not null));

        return toKnow.Length == 0 ? null : toKnow;
    }

    private static bool IsTheSame(KeptPart one, KeptPart other) =>
        Math.Abs(one.Across - other.Across) < ASaysSo
            && Math.Abs(one.Down - other.Down) < ASaysSo
            && Math.Abs(one.Zoom - other.Zoom) < ASaysSo
            && one.Turned == other.Turned;
}
