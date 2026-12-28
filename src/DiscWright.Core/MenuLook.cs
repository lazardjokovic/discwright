namespace DiscWright.Core;

/// <summary>Which edge of the menu its list of buttons sits against.</summary>
public enum MenuSide
{
    /// <summary>The right, where it has always been.</summary>
    Right,

    /// <summary>The left, for a picture whose subject is on the right.</summary>
    Left,
}

/// <summary>
/// How the disc's menu is laid out, where somebody wanted it otherwise than
/// it comes.
/// </summary>
/// <remarks>
/// <para>
/// Asked for on discwright#98, 16 November 2026: "could DW2 give the option
/// of positioning the main menu on the left or right? That way you can avoid
/// overlapping logos embedded on one side of a wallpaper". The list covers a
/// third of the picture, and which third matters is the picture's business.
/// </para>
/// <para>
/// <strong>The small buttons go to the other side.</strong> The music and the
/// disc check are about the window rather than about a game, and sit in a
/// corner away from the list. Which side that is follows the list, so the
/// only thing left to choose is top or bottom: a corner on the list's own
/// side would put them on top of its heading or its last button.
/// </para>
/// </remarks>
/// <param name="Ink">
/// The colour the menu's heading and buttons are written in, as
/// <see cref="SolidColour"/> keeps one, or nothing for the menu's own.
/// discwright#98, the first post: "more menu themes (layout / font / font
/// colour)". The quiet lines under the buttons and a button that is dead
/// keep their greys, which mean something.
/// </param>
/// <param name="ListOn">Which edge the list of buttons sits against.</param>
/// <param name="CornerAtTheBottom">
/// Whether the small buttons sit in the bottom corner rather than the top one.
/// </param>
/// <param name="DiscManualAsASmallButton">
/// <para>
/// Whether the disc's own manual, the one chosen in Artwork, music and
/// extras, is a small button in the corner of the main menu rather than a
/// row in its list.
/// </para>
/// <para>
/// discwright#98, 12 and 16 November: "they would only show on the main menu
/// as icons, and be completely separate from any game menus, since game
/// menus show their own manuals and extras", and "that way you can shorten
/// the main list". One tick for the two of them until the owner asked, on
/// the recording of 2026-11-20, for one each: somebody may want the manual
/// a click away in the list and the extras out of it.
/// </para>
/// </param>
/// <param name="DiscExtrasAsASmallButton">The same for the disc's own extras folder.</param>
/// <param name="OpenTheDiscButton">
/// Whether the corner has a button that opens the disc in Explorer,
/// discwright#98: "an icon in the corner of any disc menu to show the
/// related explorer directory (optional)". On every screen, because it is
/// about the disc.
/// </param>
/// <param name="Heading">
/// <para>
/// What the main menu is headed with, or nothing for the disc's own name.
/// Always as <see cref="TidiedHeading"/> leaves it.
/// </para>
/// <para>
/// discwright#98, 12 November: "I'd like to see a separate option for Disc
/// Label ('what is it called') and 'Menu Label' (final disc main menu)". The
/// disc's name is what This PC shows and is cut to what a disc can carry;
/// what is written across the top of the menu need not be the same words.
/// </para>
/// </param>
/// <param name="HeadingHidden">
/// Whether the main menu has no heading at all, discwright#98, 3 October and
/// again on 12 November: "can the text directly above the menu buttons be
/// hidden?", for a picture that already has the title painted into it. A
/// game's own screen on a disc of several keeps its name, which is how
/// anybody knows which game they are about to install.
/// </param>
/// <param name="ColumnWidth">
/// How wide the panel of the heading and the buttons is, on every screen:
/// see <see cref="MenuColumnWidth"/>.
/// </param>
/// <param name="ButtonShape">
/// The corners of the small buttons, and of the cross and the dash of a
/// menu with no frame: see <see cref="MenuButtonShape"/>.
/// </param>
/// <param name="ButtonBacking">
/// How much of the picture shows through behind the same buttons: see
/// <see cref="MenuButtonBacking"/>.
/// </param>
public sealed record MenuLook(
    MenuSide ListOn = MenuSide.Right,
    bool CornerAtTheBottom = false,
    bool DiscManualAsASmallButton = false,
    bool DiscExtrasAsASmallButton = false,
    bool OpenTheDiscButton = false,
    string? Heading = null,
    bool HeadingHidden = false,
    MenuFont Font = MenuFont.Tahoma,
    bool NoFrame = false,
    string? Ink = null,
    MenuTextSize TextSize = MenuTextSize.AsItIs,
    MenuColumnWidth ColumnWidth = MenuColumnWidth.AsItIs,
    MenuButtonShape ButtonShape = MenuButtonShape.Square,
    MenuButtonBacking ButtonBacking = MenuButtonBacking.AsItIs,

    // How loud the music plays and how loud the menu's own sounds, each by
    // itself: see MenuLoudness. Last, after everything that was here before.
    MenuLoudness MusicLoudness = MenuLoudness.AsItIs,
    MenuLoudness SoundsLoudness = MenuLoudness.AsItIs,

    // The letters the games' names are written in: see MenuNames.
    // Last, after everything that was here before.
    MenuNames Names = MenuNames.AsListed)
{
    /// <summary>What the heading is written in when nobody chose: nearly white.</summary>
    public const string TheHeadingsOwnInk = "#DFE9EE";

    /// <summary>What the buttons are written in when nobody chose: a shade quieter.</summary>
    public const string TheButtonsOwnInk = "#CBD6DB";

    /// <summary>How much of the chosen colour the small lines wear.</summary>
    public const double TheHintsShareOfTheInk = 0.8;

    /// <summary>
    /// The style the small lines such as "Pick a game" are written in: the
    /// colour chosen, a little dimmer, or the heading's own, as much dimmer,
    /// when nobody chose one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The grey was kept whatever colour was chosen, as a quiet line that
    /// meant "a hint", and on a busy picture it could not be read: xniwo,
    /// discwright#98, 30 November 2026. The owner chose that it follow the
    /// text colour rather than have a colour of its own.
    /// </para>
    /// <para>
    /// When nobody chose, it kept a dark grey made for a dark picture, and
    /// over a pale one it was all but gone: seen on 27 December 2026, trying
    /// Start again on the Slate template. The owner the same day: "yes make
    /// Pick a game lighter in both", here and on the website.
    /// </para>
    /// <para>
    /// The solid colour first and then the same through rgba, the way every
    /// see-through colour on the page is written, so an engine without rgba
    /// still has a colour. Only six hex figures this program tidied ever reach
    /// it, and the numbers are written in the invariant culture.
    /// </para>
    /// </remarks>
    public static string TheHintsStyle(string? ink) => InItsOwnGreyOr(SolidColour.Tidied(ink) ?? TheHeadingsOwnInk, TheHeadingsOwnInk);

    /// <summary>
    /// What the menu's notes are written in when nobody chose: the note under
    /// an add-on, and the one on a set's install page.
    /// </summary>
    public const string TheNotesOwnInk = "#8FA3AA";

    /// <summary>
    /// The style the menu's notes are written in: their own grey when nobody
    /// chose a colour, and the colour chosen, a little dimmer, when somebody
    /// did.
    /// </summary>
    /// <remarks>
    /// They kept their grey whatever was chosen, as the small lines did
    /// until 30 November 2026, and it is a pale grey made for a dark panel.
    /// On the two light looks that come with DiscWright, Parchment and
    /// Slate, what the disc says while it installs could hardly be read:
    /// seen on the test machine, 14 December 2026. The owner's rule for the
    /// small lines is the rule here: they follow the text colour.
    /// </remarks>
    public static string TheNotesStyle(string? ink) => InItsOwnGreyOr(ink, TheNotesOwnInk);

    /// <summary>
    /// The style of what the disc says while it works: the colour chosen, at
    /// its full strength, or light letters when nobody chose or when the one
    /// chosen would be lost on the dark patch behind them.
    /// </summary>
    /// <remarks>
    /// It was written as the notes are, a grey made for a dark picture, and
    /// over a pale one it could hardly be read. Nobody arranging a menu sees
    /// it before the disc is in use, so it has to be readable by itself. The
    /// owner, 28 December 2026. For an arranged menu design.js says the same
    /// of the panel it has, in theRulesOfTheMessage.
    /// </remarks>
    public static string TheMessagesStyle(string? ink) =>
        "color: " + (SolidColour.Tidied(ink) is string tidy && (LightOf(tidy) + 0.05) / (LightOf("#060E11") + 0.05) >= 4.5 ? tidy : TheHeadingsOwnInk) + ";";

    /// <summary>How much light a colour gives, 0 to 1, as the web's rules for letters that can be read count it.</summary>
    private static double LightOf(string colour)
    {
        double One(int at)
        {
            double part = Convert.ToInt32(colour.Substring(at, 2), 16) / 255.0;

            return part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * One(1)) + (0.7152 * One(3)) + (0.0722 * One(5));
    }

    private static string InItsOwnGreyOr(string? ink, string itsOwn)
    {
        if (SolidColour.Tidied(ink) is not string tidy)
        {
            return "color: " + itsOwn + ";";
        }

        int red = Convert.ToInt32(tidy.Substring(1, 2), 16);
        int green = Convert.ToInt32(tidy.Substring(3, 2), 16);
        int blue = Convert.ToInt32(tidy.Substring(5, 2), 16);

        return string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"color: {tidy}; color: rgba({red}, {green}, {blue}, {TheHintsShareOfTheInk});");
    }

    /// <summary>
    /// The longest heading the menu is given. Three lines of the panel in
    /// the menu's own capitals, past which it pushes the buttons down for
    /// nothing anybody reads.
    /// </summary>
    /// <summary>Whether both of the disc's own are small buttons.</summary>
    public bool DiscsOwnAsSmallButtons => DiscManualAsASmallButton && DiscExtrasAsASmallButton;

    /// <summary>
    /// How it is written down, in a project file and on the menu's page: one
    /// word for which of the two are small buttons. "SmallButtons" for both
    /// is what 2.0.5 wrote before there was one tick each.
    /// </summary>
    public string TheDiscsOwnInAWord =>
        (DiscManualAsASmallButton, DiscExtrasAsASmallButton) switch
        {
            (true, true) => "SmallButtons",
            (true, false) => "Manual",
            (false, true) => "Extras",
            _ => "InTheList",
        };

    public const int LongestHeading = 60;

    /// <summary>
    /// A heading as the menu will have it: without the spaces around it, no
    /// longer than <see cref="LongestHeading"/>, on one line, and nothing at
    /// all when there is nothing left.
    /// </summary>
    public static string? TidiedHeading(string? typed)
    {
        if (typed is null)
        {
            return null;
        }

        // A line break in a project file somebody edited would be a heading
        // of two lines the box it was typed in can never show.
        string oneLine = string.Join(' ', typed.Split(['\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries)).Trim();

        if (oneLine.Length == 0)
        {
            return null;
        }

        return oneLine.Length <= LongestHeading ? oneLine : oneLine[..LongestHeading].TrimEnd();
    }

    /// <summary>The menu as it comes, with nothing chosen.</summary>
    public static MenuLook Plain { get; } = new();

    /// <summary>
    /// This look, or nothing when it is the plain one, which is how a project
    /// that never touched it stays equal to one that was never asked.
    /// </summary>
    public MenuLook? OrNothingWhenPlain() => this == Plain ? null : this;
}
