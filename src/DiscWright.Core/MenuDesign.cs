using System.Globalization;
using System.Text;
using System.Text.Json;

using DiscWright.Core.Video;

namespace DiscWright.Core;

/// <summary>Which way words sit in the space they have.</summary>
public enum DesignAlign
{
    /// <summary>Against the left, as the menu comes.</summary>
    Left,

    /// <summary>In the middle.</summary>
    Center,

    /// <summary>Against the right.</summary>
    Right,
}

/// <summary>Where the menu's panel was put, how big, and what is behind its words.</summary>
/// <param name="Opacity">How much of the colour, in parts of a hundred.</param>
/// <param name="FadeTo">The side it fades out to, one of <see cref="SidesItFadesTo"/>, or nothing for one colour from edge to edge.</param>
/// <param name="FadeOver">How much of the panel the fade takes, in parts of a hundred.</param>
public sealed record DesignPanel(
    int Left, int Top, int Width, int Height, string Colour = DesignPanel.TheColourItComesIn, int Opacity = 58,
    string? FadeTo = null, int FadeOver = DesignPanel.FadesOver)
{
    /// <summary>The page's SIDES_A_PANEL_FADES_TO.</summary>
    public static IReadOnlyList<string> SidesItFadesTo { get; } = ["left", "right", "top", "bottom"];

    /// <summary>How much of it a fade takes until somebody says: the page's A_PANEL_FADES_OVER.</summary>
    public const int FadesOver = 50;

    /// <summary>And the least it takes: under ten it is an edge again.</summary>
    public const int FadesOverAtLeast = 10;

    /// <summary>The panel's own colour, which a design keeps until it is given another.</summary>
    // In small letters, which is how tidying leaves a colour: in capitals, a
    // panel nobody recoloured was a different panel after one save.
    public const string TheColourItComesIn = "#060e11";
}

/// <summary>What the buttons of the list wear.</summary>
/// <param name="Picture">A picture stretched to each button, or nothing for a colour and an edge.</param>
/// <param name="PictureLit">The picture a button wears under the pointer and the keys.</param>
/// <param name="Edge">The colour of the line round a button, or nothing for no line.</param>
/// <param name="Words">The colour of the games' words, or nothing for the look's own.</param>
/// <param name="Lit">The colour of the ring a lit button wears, or nothing for the heading's.</param>
/// <param name="LitWidth">How thick that ring is, inside the edge, from one pixel to <see cref="DesignButtons.LitWidest"/>.</param>
/// <param name="Pushed">Whether a button looks pushed in while it is pressed.</param>
/// <param name="Shadow">How strong the shadow under each button is, 0 to 100, none for 0.</param>
/// <remarks>
/// Words, the ring and its width are xniwo's, discwright#98, 20 December 2026: the games'
/// words in a colour apart from their box, a colour for the highlighted one,
/// and how thick its border is. Pushed is theirs too: "There could be a
/// separate visual effect option even for buttons".
/// </remarks>
public sealed record DesignButtons(
    int Height = 38,
    int Gap = 9,
    DesignAlign Align = DesignAlign.Left,
    string? Picture = null,
    string? PictureLit = null,
    string Colour = "#122026",
    int Opacity = 22,
    string? Edge = "#27353b",
    string? Words = null,
    string? Lit = null,
    int LitWidth = 1,
    bool Pushed = false,
    int Shadow = 0)
{
    /// <summary>The thickest ring a lit button wears, as the page's LIT_WIDEST.</summary>
    public const int LitWidest = 4;
}

/// <summary>
/// Colours for the small buttons alone, each only when somebody chose it.
/// What is not said is as it was: from the list's buttons, or as the menu
/// comes. xniwo, discwright#98, 28 December 2026.
/// </summary>
/// <param name="Colour">What fills their boxes.</param>
/// <param name="Opacity">How much of it, in parts of a hundred.</param>
/// <param name="Edge">The line round each.</param>
/// <param name="Words">The sign inside.</param>
public sealed record DesignSmallButtons(string? Colour = null, int? Opacity = null, string? Edge = null, string? Words = null)
{
    /// <summary>With colours of six figures, or nothing when nothing is said: design.js, theSmallButtonsOwn.</summary>
    public DesignSmallButtons? Tidied()
    {
        DesignSmallButtons tidy = new(
            SolidColour.Tidied(Colour), Opacity is int share ? Math.Clamp(share, 0, 100) : null, SolidColour.Tidied(Edge), SolidColour.Tidied(Words));

        return tidy == new DesignSmallButtons() ? null : tidy;
    }
}

/// <summary>Where the first of the small buttons was put, and which way the rest run from it.</summary>
public sealed record DesignCorner(int Left, int Top, bool Column = false);

/// <summary>Where something that only moves was put.</summary>
public sealed record DesignPlace(int Left, int Top);

/// <summary>One of the menu's small buttons, when a design gave it a picture or a place of its own.</summary>
/// <param name="Picture">What it wears instead of its character, or nothing for the character.</param>
/// <param name="PictureLit">The picture under the pointer and the keys.</param>
/// <param name="PictureOff">The picture while it is off, which only the sound's button ever is.</param>
/// <param name="Size">How big the picture is drawn, each way, or nought for the box the button always had.</param>
/// <param name="Place">Where it sits apart from the row or the pair it would be in, or nothing to stay in it.</param>
public sealed record DesignIcon(
    string? Picture = null, string? PictureLit = null, string? PictureOff = null, int Size = 0, DesignPlace? Place = null);

/// <summary>
/// The small buttons a design says something of, each by what it is for.
/// </summary>
/// <remarks>
/// The owner, 6 December 2026: "what about each icon to be customizable like
/// minimaze, x, sound icon etc?" Seven names and no list, so a design cannot
/// name a button the menu does not have.
/// </remarks>
public sealed record DesignIcons(
    DesignIcon? Sound = null,
    DesignIcon? Check = null,
    DesignIcon? Manual = null,
    DesignIcon? Extras = null,
    DesignIcon? Open = null,
    DesignIcon? Minimise = null,
    DesignIcon? Close = null)
{
    /// <summary>Each by the name a design's file calls it, in the order they sit.</summary>
    public IReadOnlyList<(string Name, DesignIcon? Icon, bool OfTheWindow)> ByName =>
    [
        ("sound", Sound, false), ("check", Check, false), ("manual", Manual, false), ("extras", Extras, false),
        ("open", Open, false), ("minimise", Minimise, true), ("close", Close, true),
    ];

    /// <summary>The same icons, each changed or dropped by what is asked of it.</summary>
    public DesignIcons Each(Func<DesignIcon, bool, DesignIcon?> change) => new(
        Sound is null ? null : change(Sound, false),
        Check is null ? null : change(Check, false),
        Manual is null ? null : change(Manual, false),
        Extras is null ? null : change(Extras, false),
        Open is null ? null : change(Open, false),
        Minimise is null ? null : change(Minimise, true),
        Close is null ? null : change(Close, true));
}

/// <summary>Where the heading was put when it left the panel, and how wide its words may run.</summary>
public sealed record DesignHeading(int Left, int Top, int Width);

/// <summary>
/// Where Manual, Extras, Back and Exit were put when they left the panel:
/// down a box this wide, or along a row of buttons each this wide.
/// </summary>
public sealed record DesignActions(int Left, int Top, int Width, bool Row = false);

/// <summary>Where Exit was put when it left the other three, and how wide it is. It is on every screen, so one place serves them all.</summary>
public sealed record DesignExit(int Left, int Top, int Width);

/// <summary>
/// Where the line the disc talks on was put when it left the panel, and how
/// wide it is: how far a check has got and what it found, and on a set which
/// disc is wanted. Under the buttons it lay over whatever had been put down
/// there (xniwo, 12 December 2026).
/// </summary>
public sealed record DesignLine(int Left, int Top, int Width);

/// <summary>
/// The box the list was given when it left the panel: the games on the main
/// menu, and Install or Play with a game's add-ons on its own screen. Its
/// buttons are as wide as the box, and it shows as much as the box is tall
/// before it scrolls.
/// </summary>
public sealed record DesignList(int Left, int Top, int Width, int Height);

/// <summary>
/// A bar of the menu's own for a list that scrolls: where it stands, how
/// long and how wide it is, and its two colours. With one, a list has no bar
/// of Windows' beside it and this one moves whichever list is showing. The
/// owner, 13 December 2026: the bar "should be fully customizable and be able
/// to be moved anywhere".
/// </summary>
/// <param name="Track">The colour of what the slider runs in.</param>
/// <param name="Face">The colour of the slider.</param>
/// <param name="Round">Whether its ends are round.</param>
/// <param name="Hollow">Whether both are a line round the edge and nothing inside.</param>
public sealed record DesignBar(
    int Left, int Top, int Height, int Width = DesignBar.AsWideAsItComes, string Track = "#060e11", string Face = "#1b2a30", bool Round = false, bool Hollow = false)
{
    /// <summary>How wide a bar is when nobody said. The page's BAR_COMES.</summary>
    public const int AsWideAsItComes = 12;

    /// <summary>The narrowest a bar may be, which can still be taken hold of.</summary>
    public const int Narrowest = 6;

    /// <summary>The widest.</summary>
    public const int Widest = 30;

    /// <summary>The shortest, which still has room for a slider to move in.</summary>
    public const int Shortest = 40;
}

/// <summary>
/// The bar that fills while a game installs, as a design may have it: its two
/// colours, how thick it is and whether its ends are round. Where it is, a
/// design does not say: it sits over the disc's message and goes where that
/// goes. The owner, 18 December 2026: the progress bar "should be
/// customizable in arrange menu and default templates should have default
/// progress bars added to them". The page's progress.
/// </summary>
/// <remarks>
/// A DiscWright from before this reads such a design and draws the bar as it
/// always came, so a design needs no newer format for it.
/// </remarks>
/// <param name="Fill">The colour of the part that has filled.</param>
/// <param name="Track">The colour of what it fills.</param>
/// <param name="Height">How thick it is, in pixels.</param>
/// <param name="Round">Whether its ends are round.</param>
public sealed record DesignProgress(
    string Fill = DesignProgress.FillsIn, string Track = DesignProgress.RunsIn, int Height = DesignProgress.AsThickAsItComes, bool Round = false)
{
    /// <summary>The colour the bar fills in when nobody said. The page's INSTALL_BAR_FILLS_IN.</summary>
    public const string FillsIn = "#00bec8";

    /// <summary>The colour it runs in when nobody said.</summary>
    public const string RunsIn = "#1a2429";

    /// <summary>How thick the bar is when nobody said.</summary>
    public const int AsThickAsItComes = 4;

    /// <summary>The thinnest, which can still be seen.</summary>
    public const int Thinnest = 2;

    /// <summary>The thickest, which does not crowd the message under it.</summary>
    public const int Thickest = 16;
}

/// <summary>A picture placed on the menu, over the background and under the border.</summary>
/// <param name="File">Its file.</param>
/// <param name="Left">Where its left edge is.</param>
/// <param name="Top">Where its top is.</param>
/// <param name="Width">How wide it is drawn.</param>
/// <param name="Height">How high.</param>
/// <param name="Opacity">How solid it is, in hundredths: 100 hides what is under it.</param>
/// <param name="Turned">How far it is turned, in degrees clockwise.</param>
/// <param name="FlipAcross">Whether its left and right are changed over.</param>
/// <param name="FlipDown">Whether its top and bottom are.</param>
/// <param name="OnTop">
/// Whether it is drawn over everything, the panel, the border and the
/// buttons, rather than over the background and under the rest. xniwo,
/// discwright#98, 20 December 2026: "A way to keep the editor 'added image'
/// on top". The pointer goes through it to what is under it.
/// </param>
/// <param name="ShownOn">
/// The screens it is drawn on: <c>list</c> for the main menu only,
/// <c>games</c> for the games' screens only, or every screen when it is
/// anything else. A picture the size of the menu on the games' screens is
/// a second background. xniwo, discwright#98, 20 December 2026: "DW could
/// have a different background for the main menu and game menu." Or
/// <c>game</c>, for the screen of <paramref name="Game"/> and no other.
/// </param>
/// <param name="Game">
/// The one game it is for, by the name that game came with, which it keeps
/// however it is renamed and wherever it is in the list. A tester, 26
/// December 2026: "I figured that's how you'd add banners/other pictures to
/// each game separately". The page's theGameAPictureIsFor is the same rule.
/// </param>
/// <param name="Light">How much brighter or darker it is, -100 to 100: see <see cref="PictureChange"/>.</param>
/// <param name="Vivid">How strong its colours are, 0 to 200, 100 as they are.</param>
/// <param name="Blur">How soft it is, in the menu's pixels.</param>
/// <remarks>
/// The last four since xniwo asked, 12 December 2026, for a picture to be
/// turned, flipped and made see-through. Each is written only when it is
/// not as a picture comes, so a design that uses none reads as it always did.
/// </remarks>
public sealed record DesignPicture(
    string File, int Left, int Top, int Width, int Height,
    int Opacity = 100, int Turned = 0, bool FlipAcross = false, bool FlipDown = false, bool OnTop = false,
    string? ShownOn = null, string? Game = null, int Light = 0, int Vivid = 100, int Blur = 0)
{
    /// <summary>What is asked of its pixels, or nothing for a picture that is worn as it is.</summary>
    public PictureChange? Change => PictureChange.Of(Light, Vivid, Blur);

    /// <summary>The screens a picture may be kept to, as the page reads them.</summary>
    public static readonly IReadOnlyList<string> TheScreens = ["list", "games"];

    /// <summary>What <see cref="ShownOn"/> says of a picture for one game.</summary>
    public const string OnOneGame = "game";

    /// <summary>The longest name of a game a picture is kept to. The page's THE_LONGEST_NAME_OF_A_GAME.</summary>
    public const int LongestName = 300;

    /// <summary>Which screens it is kept to, or nothing for every one.</summary>
    public string? ShownOnTidied =>
        ShownOn is string on && TheScreens.Contains(on, StringComparer.Ordinal) ? on
        : GameTidied is not null ? OnOneGame
        : null;

    /// <summary>The one game it is for, or nothing for a picture that is not for one.</summary>
    public string? GameTidied =>
        ShownOn == OnOneGame && !string.IsNullOrWhiteSpace(Game) && Game.Length <= LongestName ? Game : null;
}

/// <summary>
/// Where the parts of a menu sit and what they wear, when somebody arranged
/// them in the preview rather than choosing from the lists.
/// </summary>
/// <remarks>
/// <para>
/// The prototype of December 2026. xniwo, discwright#98, asked for the
/// preview as an editor; the owner's plan for it, 5 December: "start from
/// the parts every menu is made of, the border, the background, the menu,
/// its items and the icons, and make each one something you can change
/// right there in the preview".
/// </para>
/// <para>
/// <strong>Every part is nothing until somebody moved it.</strong> A part
/// that is nothing is drawn as the menu comes, by the same rules as before
/// there was any of this, so a project nobody arranged has no design at all
/// and builds the disc it always built.
/// </para>
/// <para>
/// <strong>Nothing here is trusted on its way to a page.</strong> A design
/// arrives from a file: the project's, a template somebody else made, or the
/// one the preview saves. <see cref="Tidied"/> keeps every number on the
/// stage and every colour to six figures, and the page tidies it again
/// (<c>theDesignOf</c> in menu.js), because a design is the first thing in a
/// project that somebody may have downloaded.
/// </para>
/// </remarks>
/// <param name="Border">
/// A picture the size of the menu, drawn over the background and under
/// everything that is pressed, see-through where the background shows.
/// </param>
/// <param name="Shaped">
/// Whether the window is cut to the outline of the border, the way an old
/// installer's menu was. Only a menu with no frame can be.
/// </param>
/// <param name="Words">
/// Words chosen for the menu's own buttons, by the words they replace, or
/// nothing. See <see cref="WordsAMenuSays"/>.
/// </param>
/// <param name="HeadingSize">
/// The heading's own size in pixels, over the one the menu's text size gives
/// it, or 0 for that one. Last, so every design made before it is the same
/// design.
/// </param>
/// <param name="LineIn">
/// Where the disc's message rests when it has no place of its own:
/// <see cref="LineInItsCorner"/>, <see cref="LineUnderTheButtons"/>, or
/// nothing when whoever made the design never said. Unsaid, a design that
/// arranges something keeps the message under the buttons, where 2.1.0 put
/// it and whoever arranged the menu saw it; a menu nobody arranged has it in
/// its corner. The owner's rule of 16 December 2026. The page's lineIn.
/// </param>
/// <param name="Rounded">
/// How round the corners of a window with no frame are cut, in pixels of
/// the menu, or 0 for square, as every menu was. Not for a window that takes
/// its border's shape, which has its corners from the border. xniwo,
/// discwright#98, 20 December 2026: "Rounded corner options for a menu when
/// there is no border frame added". The page's rounded.
/// </param>
/// <param name="Fade">
/// Whether the main menu and a game's screen fade in when one gives way to
/// the other. xniwo, discwright#98, 20 December 2026: "A visual selection
/// effect for when you go back and fourth between menu screens ... eg a
/// simple fade". The page's fade.
/// </param>
/// <param name="OnAGame">
/// Where the parts sit on the games' screens when those are placed apart
/// from the main menu, or nothing when the two share their places. A design
/// that holds places and nothing else: see <see cref="OnlyItsPlaces"/>. xniwo,
/// discwright#98, 20 December 2026: "Making the Main Menu and Game menu
/// positioning completely independent". The page's onAGame.
/// </param>
/// <param name="OfGames">
/// Games whose screens are laid out for them alone, each by the name the menu
/// knows it by, over what the games share. The page's ofGames.
/// </param>
/// <param name="Video">
/// The video that plays behind the menu, over its background, or nothing. A
/// disc carries a copy without its sound: see <see cref="AVideoForTheMenu"/>.
/// </param>
/// <param name="Groups">
/// The parts somebody grouped, to be chosen and moved as one on the page that
/// arranges: each group its parts' names with a space between, a picture by
/// its place among <paramref name="Pictures"/>. Nothing is drawn by it, so a
/// disc does not carry it. xniwo, discwright#98, 20 December 2026: "Also
/// consider a manual group-ungroup option". The page's groups.
/// </param>
/// <param name="OpensAt">
/// How big the menu opens, in hundreds of what it is, one of
/// <see cref="SizesItOpensAt"/>, or 0 for as big as the screen has it. On a
/// screen with no room for that it opens as big as there is room for. xniwo,
/// discwright#98, 25 December 2026: "to be able to zoom in or out to set
/// their preferred default resolution for their menu". The page's opensAt.
/// </param>
/// <param name="Scanlines">
/// How strong the dark lines across the background, the border and the
/// pictures are, 0 to 100, none for 0. xniwo, discwright#98, 25 December
/// 2026: "A slider option for scanline strength". The page's scanlines.
/// </param>
/// <param name="SmallButtons">Colours for the small buttons alone, or nothing. The page's smallButtons.</param>
/// <param name="ExitOnMainOnly">
/// Whether Exit is on the main menu alone, and a game's screen has Back and
/// no Exit. A disc of one game has one screen, and keeps it. ShaMana999,
/// discussion 352, 30 December 2026: "having the exit there instead of the
/// back, felt a bit redundant". The page's exitOnMainOnly.
/// </param>
/// <param name="NoInstallAll">
/// Whether the list of games ends without Install all. xniwo, discwright#98,
/// 30 December 2026, looked for a way to have it off. The page's noInstallAll.
/// </param>
/// <param name="WordShadow">
/// How strong the shadow under the heading and the buttons' words is, 0 to
/// 100, none for 0. The page's wordShadow.
/// </param>
/// <param name="HeadingTurned">
/// How far the heading is turned about its middle, in degrees clockwise. One
/// of the places a screen has of its own. The page's headingTurned.
/// </param>
/// <param name="BackgroundLight">How much brighter or darker the background is, -100 to 100: see <see cref="PictureChange"/>.</param>
/// <param name="BackgroundVivid">How strong its colours are, 0 to 200, 100 as they are.</param>
/// <param name="BackgroundBlur">How soft it is, in the menu's pixels.</param>
/// <param name="GamesButtons">
/// Colours for the games' buttons alone, over those of every button, or
/// nothing. The same four the small buttons may have. The page's gamesButtons.
/// </param>
public sealed record MenuDesign(
    string? Border = null,
    bool Shaped = false,
    DesignPanel? Panel = null,
    DesignAlign HeadingAlign = DesignAlign.Left,
    DesignButtons? Buttons = null,
    DesignCorner? Corner = null,
    DesignPlace? WindowButtons = null,
    IReadOnlyList<DesignPicture>? Pictures = null,
    DesignIcons? Icons = null,
    DesignHeading? Heading = null,
    DesignActions? Actions = null,
    DesignExit? Exit = null,
    DesignList? List = null,
    int HeadingSize = 0,
    IReadOnlyDictionary<string, string>? Words = null,
    DesignLine? Line = null,
    DesignList? ListOfAGame = null,
    DesignBar? Bar = null,
    string? LineIn = null,
    DesignProgress? Progress = null,
    int Rounded = 0,
    bool Fade = false,
    MenuDesign? OnAGame = null,
    IReadOnlyList<string>? Groups = null,
    int OpensAt = 0,
    int Scanlines = 0,
    DesignSmallButtons? SmallButtons = null,
    bool ExitOnMainOnly = false,
    bool NoInstallAll = false,
    int WordShadow = 0,
    DesignSmallButtons? GamesButtons = null,
    int HeadingTurned = 0,
    int BackgroundLight = 0,
    int BackgroundVivid = 100,
    int BackgroundBlur = 0,
    IReadOnlyList<DesignOfAGame>? OfGames = null,
    string? Video = null)
{
    /// <summary>The sizes a menu can be told to open at, in hundreds. The page's SIZES_A_MENU_IS_GIVEN.</summary>
    public static IReadOnlyList<int> SizesItOpensAt { get; } = [100, 125, 150, 200, 250, 300, 400];

    /// <summary>The roundest the corners are cut, the page's ROUNDED_MOST.</summary>
    public const int RoundedMost = 40;

    /// <summary>The message in the bottom corner away from the panel, so the buttons never move when the disc speaks.</summary>
    public const string LineInItsCorner = "corner";

    /// <summary>The message under the buttons, in the panel, the list giving way to it.</summary>
    public const string LineUnderTheButtons = "panel";

    /// <summary>
    /// The words on the menu's own buttons that may be changed, the page's
    /// WORDS_A_MENU_SAYS. Only what a button says to do: what the menu says
    /// while it works keeps its meaning. Asked for by the owner on 11
    /// December 2026, who double clicked a button to rename it.
    /// </summary>
    public static IReadOnlyList<string> WordsAMenuSays { get; } =
        ["Copy and install", "Copy and play", "Install", "Manual", "Extras", "Play", "Back", "Exit"];

    /// <summary>The most a button's words may be, the page's LONGEST_WORDS: what a button holds before a name runs.</summary>
    public const int LongestWords = 26;

    /// <summary>The words chosen, or none.</summary>
    public IReadOnlyDictionary<string, string> WordsOrNone => Words ?? new Dictionary<string, string>();

    /// <summary>The smallest a heading of its own size may be. The page's HEADING_SMALLEST.</summary>
    public const int HeadingSmallest = 10;

    /// <summary>The largest, which still leaves the menu room for the rest. The page's HEADING_LARGEST.</summary>
    public const int HeadingLargest = 64;

    /// <summary>The newest way of writing a design this app knows.</summary>
    public const int TheNewestFormat = 6;

    /// <summary>
    /// Which way of writing this design needs: 1 when everything in it was
    /// known to 2.1.0, 2 when something in it came with 2.2.0, and 3 when
    /// something came after that.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <strong>A look that 2.1.0 would have shown wrong must be one it
    /// refuses.</strong> A reader takes what it knows from a design and leaves
    /// the rest, which is right for a design somebody's own app wrote. For a
    /// look or a template handed to somebody else it meant 2.1.0 opened one
    /// made here without a word and drew it without its moved bar, with its
    /// turned picture upright. It already says "made by a newer DiscWright"
    /// about a format above its own, so the file only has to say 2.
    /// </para>
    /// <para>
    /// <strong>Only when it has to.</strong> A design with none of this is
    /// still written as 1, so most looks made here still open there.
    /// </para>
    /// <para>
    /// What came after 2.1.0: the disc's message with a place of its own, the
    /// list with a place of its own on a game's screen, the list's bar as a
    /// part, and a picture turned, flipped, see-through or hanging off the
    /// menu's edge, where 2.1.0 pulled it back inside.
    /// </para>
    /// <para>
    /// What came after 2.2.0, which reads 2 and would drop these without a
    /// word: the games' screens placed apart, the corners cut round, the fade, the buttons' letters, ring
    /// and push, and a picture on top or kept to a screen. Not the install
    /// bar's look, which an older menu has no bar to wear, nor the groups, which draw nothing,
    /// nor how big it opens, which an older menu takes from the screen.
    /// </para>
    /// <para>
    /// What came after 2.3.0, which reads 3: the lines across the pictures, and a picture for one game.
    /// </para>
    /// <para>
    /// What came after 2.4.0, which reads 4: colours for the small buttons, and a panel that fades to one side.
    /// </para>
    /// <para>
    /// What came after 2.5.0, which reads 5: a game's screen without Exit, and a list without Install all. Anything new to a design goes here until the next release,
    /// and under a number of its own after it. The page's
    /// theFormatADesignNeeds is the same rule.
    /// </para>
    /// </remarks>
    public int TheFormatItNeeds =>
        Math.Max(
            Math.Max(Math.Max(DesignRows.OfTheMenu.FormatOf(this), OnAGame is null ? 1 : DesignRows.OfTheMenu.FormatOf(OnAGame)), Buttons is null ? 1 : DesignRows.OfTheButtons.FormatOf(Buttons)),
            Math.Max(TheFormatItsPartsNeed, PicturesOrNone.Select(TheFormatAPictureNeeds).DefaultIfEmpty(1).Max()));

    // What is more than a row: a part there or not, and a place of its own.
    private int TheFormatItsPartsNeed =>
        GamesButtons?.Tidied() is not null || PicturesOrNone.Count > MostPicturesBefore || (Bar is not null && DesignRows.OfTheBar.FormatOf(Bar) > 5)
            || OfGames is { Count: > 0 } || Video is not null || (OnAGame?.Bar is DesignBar theirs && DesignRows.OfTheBar.FormatOf(theirs) > 5) ? TheNewestFormat
        : SmallButtons?.Tidied() is not null || Panel?.FadeTo is not null || OnAGame?.Panel?.FadeTo is not null ? 5
        : OnAGame is not null ? 3
        : Line is not null || ListOfAGame is not null || Bar is not null ? 2
        : 1;

    private static int TheFormatAPictureNeeds(DesignPicture picture) =>
        Math.Max(
            picture.Width > StageWidth || picture.Height > StageHeight ? TheNewestFormat : DesignRows.OfAPicture.FormatOf(picture),
            picture.GameTidied is not null ? 4
            : picture.ShownOnTidied is not null ? 3
            : picture.Left < 0 || picture.Top < 0
                || picture.Left + picture.Width > StageWidth || picture.Top + picture.Height > StageHeight ? 2
            : 1);

    /// <summary>How wide the menu is, which every number of a design is inside.</summary>
    public const int StageWidth = 760;

    /// <summary>And how tall.</summary>
    public const int StageHeight = 480;

    /// <summary>The room kept clear to the right of a list in a box of its own, where its scrollbar stands. The page's BESIDE_THE_BUTTONS.</summary>
    public const int BesideAList = 22;

    /// <summary>The most pictures a design keeps, as the page keeps.</summary>
    public const int MostPictures = 60;

    /// <summary>The most a design kept before 2.6.0, which leaves the rest off without a word.</summary>
    private const int MostPicturesBefore = 20;

    /// <summary>How many times the menu's size a picture may be, which only what hangs off shows. The page's A_PICTURE_AT_MOST.</summary>
    public const int MostOfTheMenu = 3;

    /// <summary>What the file a preview saves its design in is called, beside the page.</summary>
    public const string FileName = "design.json";

    /// <summary>The folder a design's pictures are in on a disc, beside the page.</summary>
    public const string FolderOnTheDisc = "design";

    /// <summary>The pictures placed about the menu, or none.</summary>
    public IReadOnlyList<DesignPicture> PicturesOrNone => Pictures ?? [];

    /// <summary>
    /// Two designs are the same when their pictures are, one by one. Left to
    /// the compiler, two lists holding the same pictures are different lists,
    /// and a project opened and saved untouched would count as changed.
    /// </summary>
    public bool Equals(MenuDesign? other) =>
        other is not null
        && Border == other.Border
        && Shaped == other.Shaped
        && Panel == other.Panel
        && HeadingAlign == other.HeadingAlign
        && Buttons == other.Buttons
        && Corner == other.Corner
        && WindowButtons == other.WindowButtons
        && Icons == other.Icons
        && Heading == other.Heading
        && Actions == other.Actions
        && Exit == other.Exit
        && Line == other.Line
        && LineIn == other.LineIn
        && ListOfAGame == other.ListOfAGame
        && Bar == other.Bar
        && Progress == other.Progress
        && List == other.List
        && HeadingSize == other.HeadingSize
        && DesignRows.OfTheMenu.All(row => object.Equals(row.Of(this), row.Of(other)))
        && SmallButtons == other.SmallButtons
        && GamesButtons == other.GamesButtons
        && Equals(OnAGame, other.OnAGame)
        && (OfGames ?? []).SequenceEqual(other.OfGames ?? [])
        && Video == other.Video
        && (Groups ?? []).SequenceEqual(other.Groups ?? [])
        && WordsOrNone.Count == other.WordsOrNone.Count
        && WordsOrNone.All(each => other.WordsOrNone.TryGetValue(each.Key, out string? theirs) && theirs == each.Value)
        && PicturesOrNone.SequenceEqual(other.PicturesOrNone);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(Border, Shaped, Panel, HeadingAlign, Buttons, Corner, WindowButtons, HashCode.Combine(PicturesOrNone.Count, Icons, Heading, Actions, Exit, List, HeadingSize, WordsOrNone.Count));

    /// <summary>
    /// This design, or nothing when no part of it was arranged, which is how
    /// a project that never touched it stays equal to one never asked.
    /// </summary>
    /// <remarks>
    /// A design that says only that the message is in its corner arranges
    /// nothing either: that is where a menu as it comes has it.
    /// </remarks>
    public MenuDesign? OrNothingWhenPlain() =>
        Equals(new MenuDesign()) || Equals(new MenuDesign(LineIn: LineInItsCorner)) ? null : this;

    /// <summary>
    /// Every file the design draws with, each once, in the order they are
    /// numbered on a disc: the border, the buttons' two, the pictures, what
    /// the small buttons wear, and last the video, so a design from before
    /// any of them numbers its files as it always did.
    /// </summary>
    public IReadOnlyList<string> Files =>
    [
        .. new[] { Border, Buttons?.Picture, Buttons?.PictureLit }
            .Concat(PicturesOrNone.Select(picture => (string?)picture.File))
            .Concat((Icons?.ByName ?? []).SelectMany(each => new[] { each.Icon?.Picture, each.Icon?.PictureLit, each.Icon?.PictureOff }))
            .Append(Video)
            .Where(file => !string.IsNullOrEmpty(file))
            .Select(file => file!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
    ];

    /// <summary>The same design with every file called something else.</summary>
    public MenuDesign Naming(Func<string, string> rename) => this with
    {
        Border = Border is null ? null : rename(Border),
        Video = Video is null ? null : rename(Video),
        Buttons = Buttons is null
            ? null
            : Buttons with
            {
                Picture = Buttons.Picture is null ? null : rename(Buttons.Picture),
                PictureLit = Buttons.PictureLit is null ? null : rename(Buttons.PictureLit),
            },
        Pictures = Pictures is null ? null : [.. Pictures.Select(picture => picture with { File = rename(picture.File) })],
        Icons = Icons?.Each((icon, _) => icon with
        {
            Picture = icon.Picture is null ? null : rename(icon.Picture),
            PictureLit = icon.PictureLit is null ? null : rename(icon.PictureLit),
            PictureOff = icon.PictureOff is null ? null : rename(icon.PictureOff),
        }),
    };

    /// <summary>
    /// The design without the pictures for games that are not among these,
    /// which nothing on their disc would ever draw. When every game gets a
    /// disc of its own, each carries its own pictures and not the others'.
    /// </summary>
    /// <remarks>
    /// Before the files are numbered, so the step that copies them, the page
    /// and the room they are given all go by what is left. Nothing is grouped
    /// any more: a group goes by the pictures' numbers, and only the page that
    /// arranges, which is given the whole design, asks after them.
    /// </remarks>
    public MenuDesign ForTheGames(IEnumerable<string> games)
    {
        HashSet<string> there = new(games, StringComparer.Ordinal);

        MenuDesign kept = (OfGames ?? []).All(own => there.Contains(own.Game)) ? this : this with { OfGames = [.. OfGames!.Where(own => there.Contains(own.Game))] };

        return PicturesOrNone.All(picture => picture.GameTidied is not string game || there.Contains(game))
            ? kept
            : kept with { Pictures = [.. PicturesOrNone.Where(picture => picture.GameTidied is not string game || there.Contains(game))], Groups = null };
    }

    /// <summary>
    /// The design as a disc carries it: every file under the name it has
    /// there, which is a number and the kind of picture it is, and nothing of
    /// where it came from on somebody's machine. Nor of what is grouped,
    /// which only the page that arranges asks after.
    /// </summary>
    /// <param name="moves">
    /// Whether a picture moves, asked of whoever can read it, which decides
    /// what a WebP becomes: see <see cref="KindOf"/>. Without it every WebP
    /// is taken to be still.
    /// </param>
    public MenuDesign AsADiscCarriesIt(Func<string, bool>? moves = null)
    {
        IReadOnlyList<string> files = Files;

        // What is changed is changed in the copy a disc carries, so its menu
        // is told nothing of it: each such picture is a file of its own.
        Dictionary<int, string> changed = NamesOfTheChanged(moves).ToDictionary(each => each.At, each => each.Name);
        MenuDesign named = Naming(file => NameOnTheDisc(files, file, moves));

        return named with
        {
            Groups = null,
            BackgroundLight = 0,
            BackgroundVivid = 100,
            BackgroundBlur = 0,
            Pictures = changed.Count == 0
                ? named.Pictures
                : [.. named.PicturesOrNone.Select((picture, at) => changed.TryGetValue(at, out string? name)
                    ? picture with { File = name, Light = 0, Vivid = 100, Blur = 0 }
                    : picture)],
        };
    }

    /// <summary>What is asked of the background's pixels, or nothing when it is worn as it is.</summary>
    public PictureChange? BackgroundChange => PictureChange.Of(BackgroundLight, BackgroundVivid, BackgroundBlur);

    /// <summary>
    /// The placed pictures a disc carries brighter, paler or softer than
    /// their files, by their place in the design, and what each is called
    /// there. One picture placed twice may be changed two ways, so each has a
    /// file of its own.
    /// </summary>
    public IReadOnlyList<(int At, DesignPicture Picture, string Name)> NamesOfTheChanged(Func<string, bool>? moves = null) =>
    [
        .. PicturesOrNone
            .Select((picture, at) => (at, picture, FolderOnTheDisc + "/changed" + (at + 1).ToString(CultureInfo.InvariantCulture) + KindOf(picture.File, moves)))
            .Where(each => each.picture.Change is not null)
    ];

    /// <summary>The files a disc carries as they are, which a picture shown only changed is not one of.</summary>
    public IReadOnlyList<string> FilesAsTheyAre =>
        PicturesOrNone.All(picture => picture.Change is null)
            ? Files
            : (this with { Pictures = [.. PicturesOrNone.Where(picture => picture.Change is null)] }).Files;

    /// <summary>What one of the design's files is called on a disc, from beside the page.</summary>
    public static string NameOnTheDisc(IReadOnlyList<string> files, string file, Func<string, bool>? moves = null)
    {
        int at = 0;

        while (at < files.Count && !string.Equals(files[at], file, StringComparison.OrdinalIgnoreCase))
        {
            at++;
        }

        return FolderOnTheDisc + "/" + (at + 1).ToString(CultureInfo.InvariantCulture) + KindOf(file, moves);
    }

    /// <summary>
    /// The ending a picture keeps on a disc: one of the four the menu's
    /// engine draws, and .png for anything else, which then shows as a
    /// picture that is missing rather than as a name nobody chose.
    /// </summary>
    /// <remarks>
    /// A WebP is the one picture that is something else on purpose, because
    /// the menu's engine cannot show one at all: a GIF when it moves, so it
    /// still moves, and a PNG when it is still, so it keeps every colour it
    /// had. xniwo, discwright#98, 20 December 2026: "Adding 'webp' for 'add
    /// images'".
    /// </remarks>
    private static string KindOf(string file, Func<string, bool>? moves)
    {
        string ending = APath.GetExtension(file).ToLowerInvariant();

        return AVideoForTheMenu.IsOne(file) ? AVideoForTheMenu.Ending
            : ending is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" ? ending
            : ending == ".webp" && moves is not null && moves(file) ? ".gif"
            : ".png";
    }

    /// <summary>
    /// The design with every number on the stage, every colour six figures,
    /// and no more pictures than a menu keeps. The same rules as the page's.
    /// </summary>
    public MenuDesign Tidied()
    {
        DesignPanel? panel = null;

        if (Panel is not null)
        {
            (int left, int top, int width, int height) = OnTheStage(Panel.Left, Panel.Top, Panel.Width, Panel.Height, 150, 120);

            panel = new DesignPanel(
                left, top, width, height,
                SolidColour.Tidied(Panel.Colour) ?? DesignPanel.TheColourItComesIn,
                Math.Clamp(Panel.Opacity, 0, 100),
                DesignPanel.SidesItFadesTo.Contains(Panel.FadeTo) ? Panel.FadeTo : null,
                DesignPanel.SidesItFadesTo.Contains(Panel.FadeTo) ? Math.Clamp(Panel.FadeOver, DesignPanel.FadesOverAtLeast, 100) : DesignPanel.FadesOver);
        }

        DesignButtons? buttons = Buttons is null
            ? null
            : DesignRows.OfTheButtons.Tidied(new DesignButtons(
                Math.Clamp(Buttons.Height, 24, 64),
                Math.Clamp(Buttons.Gap, 0, 30),
                Buttons.Align,
                AFile(Buttons.Picture),
                AFile(Buttons.Picture) is null ? null : AFile(Buttons.PictureLit),
                SolidColour.Tidied(Buttons.Colour) ?? "#122026",
                Math.Clamp(Buttons.Opacity, 0, 100),
                Buttons.Edge is null ? null : SolidColour.Tidied(Buttons.Edge) ?? "#27353b",
                Buttons.Words,
                Buttons.Lit,
                Buttons.LitWidth,
                Buttons.Pushed,
                Buttons.Shadow));

        List<DesignPicture> pictures = [];

        // Which picture each has become, for the groups: one whose file is
        // not taken moves up all that follow it.
        List<int> became = [];

        foreach (DesignPicture picture in PicturesOrNone)
        {
            if (pictures.Count == MostPictures)
            {
                break;
            }

            became.Add(AFile(picture.File) is null ? -1 : pictures.Count);

            if (AFile(picture.File) is string file)
            {
                // A picture may hang off an edge so long as its middle stays
                // on the menu: see aPicturesBox in design.js, which this
                // must agree with to the pixel.
                int width = Math.Clamp(picture.Width, 8, MostOfTheMenu * StageWidth);
                int height = Math.Clamp(picture.Height, 8, MostOfTheMenu * StageHeight);
                int left = Math.Clamp(picture.Left, -(width / 2), StageWidth - ((width + 1) / 2));
                int top = Math.Clamp(picture.Top, -(height / 2), StageHeight - ((height + 1) / 2));

                // Never quite nothing, and turned by less than once round:
                // wearingWhatAPictureWore in design.js, to the number.
                pictures.Add(DesignRows.OfAPicture.Tidied(picture with
                {
                    File = file, Left = left, Top = top, Width = width, Height = height,
                    ShownOn = picture.ShownOnTidied,
                    Game = picture.GameTidied,
                }));
            }
        }

        string? border = AFile(Border);

        return DesignRows.OfTheMenu.Tidied(new MenuDesign(
            border,
            Shaped && border is not null,
            panel,
            HeadingAlign,
            buttons,
            Corner is null
                ? null
                : new DesignCorner(Math.Clamp(Corner.Left, 0, StageWidth - 30), Math.Clamp(Corner.Top, 0, StageHeight - 30), Corner.Column),
            WindowButtons is null
                ? null
                : new DesignPlace(Math.Clamp(WindowButtons.Left, 0, StageWidth - 52), Math.Clamp(WindowButtons.Top, 0, StageHeight - 23)),
            pictures.Count == 0 ? null : pictures,
            TidiedIcons(),
            TidiedHeading(),
            TidiedActions(),
            TidiedExit(),
            TidiedList(List),
            HeadingSize <= 0 ? 0 : Math.Clamp(HeadingSize, HeadingSmallest, HeadingLargest),
            TidiedWords(Words),
            TidiedLine(),

            // A game's screen has a box of its own for the list only when
            // the list has one at all: design.js, the same.
            List is null || OnAGame is not null ? null : TidiedList(ListOfAGame),
            TidiedBar(),

            // One of the two words, and only while the message has no place
            // of its own to make the word idle.
            Line is null && LineIn is LineInItsCorner or LineUnderTheButtons ? LineIn : null,
            TidiedProgress(),

            // Square for a window cut to its border, which has its corners from it.
            Shaped && border is not null ? 0 : Rounded,
            Fade,
            OnAGame?.OnlyItsPlaces(),
            TidiedGroups(became),
            OpensAt,
            Scanlines,
            SmallButtons?.Tidied(),
            ExitOnMainOnly,
            NoInstallAll,
            WordShadow,
            GamesButtons?.Tidied(),
            HeadingTurned,
            BackgroundLight,
            BackgroundVivid,
            BackgroundBlur,
            DesignOfAGame.Tidied(OfGames),
            AVideoForTheMenu.IsOne(Video) ? AFile(Video) : null));
    }

    // The names of the parts that may be grouped, the pictures aside: the
    // page's PARTS_THAT_GROUP and its small buttons.
    private static readonly HashSet<string> ThePartsThatGroup = new(
        new[] { "panel", "heading", "list", "actions", "exit", "line", "bar", "corner", "windowButtons" }
            .Concat(new DesignIcons().ByName.Select(each => "icon." + each.Name)),
        StringComparer.Ordinal);

    /// <summary>Only parts there are, each in one group, and no group of fewer than two: design.js, theGroupsOf.</summary>
    private string[]? TidiedGroups(List<int> became)
    {
        HashSet<string> had = new(StringComparer.Ordinal);

        string[] groups = [.. (Groups ?? [])
            .Select(group => group.Split(' ').Select(name => APartThatGroups(name, became)).OfType<string>().Where(had.Add).ToArray())
            .Where(names => names.Length > 1)
            .Select(names => string.Join(' ', names))];

        return groups.Length == 0 ? null : groups;
    }

    private static string? APartThatGroups(string name, List<int> became)
    {
        const string Picture = "picture";

        if (!name.StartsWith(Picture, StringComparison.Ordinal))
        {
            return ThePartsThatGroup.Contains(name) ? name : null;
        }

        return name.Length <= Picture.Length + 2
            && int.TryParse(name.AsSpan(Picture.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int at)
            && at < became.Count && became[at] >= 0
            ? Picture + became[at].ToString(CultureInfo.InvariantCulture)
            : null;
    }

    /// <summary>
    /// The places a screen has of its own, tidied, and nothing else: the
    /// page's PLACES_OF_A_SCREEN. A message nobody placed is said to be under
    /// the buttons unless the design says its corner, as the page has it.
    /// </summary>
    public MenuDesign OnlyItsPlaces() =>
        new MenuDesign(
            Panel: Panel, HeadingAlign: HeadingAlign, Heading: Heading, Actions: Actions, Exit: Exit, List: List,
            HeadingSize: HeadingSize, HeadingTurned: HeadingTurned, Line: Line, Bar: Bar, Corner: Corner,

            // Where each small button sits, and nothing of what it wears. The
            // window's two are the window's.
            Icons: Icons?.Each((icon, ofTheWindow) => ofTheWindow || icon.Place is null ? null : new DesignIcon(Place: icon.Place)),
            LineIn: LineIn == LineInItsCorner ? LineIn : LineUnderTheButtons).Tidied();

    /// <summary>The install bar in colours of six figures, no thinner or thicker than may be.</summary>
    private DesignProgress? TidiedProgress() =>
        Progress is null
            ? null
            : new DesignProgress(
                SolidColour.Tidied(Progress.Fill) ?? DesignProgress.FillsIn,
                SolidColour.Tidied(Progress.Track) ?? DesignProgress.RunsIn,
                Math.Clamp(Progress.Height, DesignProgress.Thinnest, DesignProgress.Thickest),
                Progress.Round);

    /// <summary>The bar kept on the stage, no narrower or shorter than can be used, in colours of six figures.</summary>
    private DesignBar? TidiedBar()
    {
        if (Bar is null)
        {
            return null;
        }

        int wide = Math.Clamp(Bar.Width, DesignBar.Narrowest, DesignBar.Widest);
        int high = Math.Clamp(Bar.Height, DesignBar.Shortest, StageHeight);

        return new DesignBar(
            Math.Clamp(Bar.Left, 0, StageWidth - wide),
            Math.Clamp(Bar.Top, 0, StageHeight - high),
            high,
            wide,
            SolidColour.Tidied(Bar.Track) ?? "#060e11",
            SolidColour.Tidied(Bar.Face) ?? "#1b2a30",
            Bar.Round,
            Bar.Hollow);
    }

    /// <summary>How big a small button is drawn when it wears a picture and nobody said.</summary>
    public static int HowBigAnIconComes(bool ofTheWindow) => ofTheWindow ? 24 : 30;

    /// <summary>
    /// Each small button with its numbers on the stage, and dropped when it
    /// says nothing a page would draw. The lit and the off pictures are other
    /// faces of the first, so with no first there are none.
    /// </summary>
    private DesignIcons? TidiedIcons()
    {
        DesignIcons? tidy = Icons?.Each((icon, ofTheWindow) =>
        {
            string? picture = AFile(icon.Picture);
            int size = picture is null || icon.Size == 0 ? 0 : Math.Clamp(icon.Size, 16, 64);
            int drawn = size == 0 ? HowBigAnIconComes(ofTheWindow) : size;

            DesignPlace? place = icon.Place is null
                ? null
                : new DesignPlace(Math.Clamp(icon.Place.Left, 0, StageWidth - drawn), Math.Clamp(icon.Place.Top, 0, StageHeight - drawn));

            return picture is null && place is null
                ? null
                : new DesignIcon(picture, picture is null ? null : AFile(icon.PictureLit), picture is null ? null : AFile(icon.PictureOff), size, place);
        });

        return tidy == new DesignIcons() ? null : tidy;
    }

    private DesignHeading? TidiedHeading()
    {
        if (Heading is null)
        {
            return null;
        }

        int wide = Math.Clamp(Heading.Width, 80, StageWidth);

        return new DesignHeading(Math.Clamp(Heading.Left, 0, StageWidth - wide), Math.Clamp(Heading.Top, 0, StageHeight - 20), wide);
    }

    private DesignActions? TidiedActions()
    {
        if (Actions is null)
        {
            return null;
        }

        int wide = Math.Clamp(Actions.Width, 60, 400);

        return new DesignActions(Math.Clamp(Actions.Left, 0, StageWidth - wide), Math.Clamp(Actions.Top, 0, StageHeight - 30), wide, Actions.Row);
    }

    // Room for two lines of it above the menu's foot: design.js, to the number.
    private DesignLine? TidiedLine()
    {
        if (Line is null)
        {
            return null;
        }

        int wide = Math.Clamp(Line.Width, 120, StageWidth);

        return new DesignLine(Math.Clamp(Line.Left, 0, StageWidth - wide), Math.Clamp(Line.Top, 0, StageHeight - 32), wide);
    }

    private DesignExit? TidiedExit()
    {
        if (Exit is null)
        {
            return null;
        }

        int wide = Math.Clamp(Exit.Width, 60, 400);

        return new DesignExit(Math.Clamp(Exit.Left, 0, StageWidth - wide), Math.Clamp(Exit.Top, 0, StageHeight - 30), wide);
    }

    /// <summary>The list's box kept on the stage, with the room its scrollbar stands in kept clear to its right, as the page keeps it.</summary>
    private static DesignList? TidiedList(DesignList? list)
    {
        if (list is null)
        {
            return null;
        }

        int wide = Math.Clamp(list.Width, 80, StageWidth - BesideAList);
        int high = Math.Clamp(list.Height, 38, StageHeight);

        return new DesignList(Math.Clamp(list.Left, 0, StageWidth - BesideAList - wide), Math.Clamp(list.Top, 0, StageHeight - high), wide, high);
    }

    /// <summary>A box kept on the stage: no smaller than it may be, no bigger than the stage, never off its edge.</summary>
    private static (int Left, int Top, int Width, int Height) OnTheStage(
        int left, int top, int width, int height, int leastWide, int leastHigh)
    {
        int wide = Math.Clamp(width, leastWide, StageWidth);
        int high = Math.Clamp(height, leastHigh, StageHeight);

        return (Math.Clamp(left, 0, StageWidth - wide), Math.Clamp(top, 0, StageHeight - high), wide, high);
    }

    /// <summary>
    /// A file's name, or nothing: nothing when it is empty, and nothing when
    /// it holds what would end the quotes a page writes it in.
    /// </summary>
    private static string? AFile(string? name) =>
        string.IsNullOrWhiteSpace(name) || name.Length > 400 || name.IndexOfAny(['"', '\'', '<', '>', '\r', '\n']) >= 0
            ? null
            : name;

    /// <summary>
    /// A design read from the text of a file, tidied, or nothing when the
    /// text is not a design or arranges nothing.
    /// </summary>
    /// <remarks>
    /// Whatever is wrong with the file, the answer is a menu as it comes
    /// rather than a refusal: a design is decoration, and a disc is not worth
    /// losing to a border.
    /// </remarks>
    public static MenuDesign? Read(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(
                text, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });

            return Read(document.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The same from a part of a file already read, as a project file holds one.</summary>
    public static MenuDesign? Read(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object ? AsTheFileHasIt(root).Tidied().OrNothingWhenPlain() : null;

    private static MenuDesign AsTheFileHasIt(JsonElement root)
    {
        DesignPanel? panel = Part(root, "panel") is JsonElement p
            ? new DesignPanel(
                Whole(p, "left", 0), Whole(p, "top", 0), Whole(p, "width", 240), Whole(p, "height", StageHeight),
                Text(p, "colour") ?? DesignPanel.TheColourItComesIn,
                Whole(p, "opacity", 58),
                Text(p, "fadeTo"),
                Whole(p, "fadeOver", DesignPanel.FadesOver))
            : null;

        DesignButtons? buttons = Part(root, "buttons") is JsonElement b
            ? DesignRows.OfTheButtons.ReadInto(new DesignButtons(
                Whole(b, "height", 38),
                Whole(b, "gap", 9),
                Align(Text(b, "align")),
                Text(b, "picture"),
                Text(b, "pictureLit"),
                Text(b, "colour") ?? "#122026",
                Whole(b, "opacity", 22),

                // No word about the edge is the edge the buttons come with;
                // "none", or anything that is not a colour's text, is no edge.
                !b.TryGetProperty("edge", out _) ? "#27353b" : Text(b, "edge") is string edge && edge != "none" ? edge : null), b)
            : null;

        DesignCorner? corner = Part(root, "corner") is JsonElement c
            ? new DesignCorner(Whole(c, "left", 16), Whole(c, "top", 16), Yes(c, "column"))
            : null;

        DesignPlace? windowButtons = Part(root, "windowButtons") is JsonElement w
            ? new DesignPlace(Whole(w, "left", StageWidth - 58), Whole(w, "top", 6))
            : null;

        List<DesignPicture> pictures = [];

        if (root.TryGetProperty("pictures", out JsonElement list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement each in list.EnumerateArray())
            {
                if (each.ValueKind == JsonValueKind.Object && Text(each, "file") is string file)
                {
                    pictures.Add(DesignRows.OfAPicture.ReadInto(new DesignPicture(
                        file, Whole(each, "left", 0), Whole(each, "top", 0), Whole(each, "width", 100), Whole(each, "height", 100),
                        ShownOn: Text(each, "shownOn"), Game: Text(each, "game")), each));
                }
            }
        }

        return DesignRows.OfTheMenu.ReadInto(new MenuDesign(
            Text(root, "border"),
            Yes(root, "shaped"),
            panel,
            Align(Text(root, "headingAlign")),
            buttons,
            corner,
            windowButtons,
            pictures.Count == 0 ? null : pictures,
            Part(root, "icons") is JsonElement icons
                ? new DesignIcons(
                    AnIcon(icons, "sound"), AnIcon(icons, "check"), AnIcon(icons, "manual"), AnIcon(icons, "extras"),
                    AnIcon(icons, "open"), AnIcon(icons, "minimise"), AnIcon(icons, "close"))
                : null,
            Part(root, "heading") is JsonElement h
                ? new DesignHeading(Whole(h, "left", 0), Whole(h, "top", 0), Whole(h, "width", 240))
                : null,
            Part(root, "actions") is JsonElement a
                ? new DesignActions(Whole(a, "left", 0), Whole(a, "top", 0), Whole(a, "width", 200), Yes(a, "row"))
                : null,
            Part(root, "exit") is JsonElement x
                ? new DesignExit(Whole(x, "left", 0), Whole(x, "top", 0), Whole(x, "width", 200))
                : null,
            Part(root, "list") is JsonElement l
                ? new DesignList(Whole(l, "left", 0), Whole(l, "top", 0), Whole(l, "width", 196), Whole(l, "height", 200))
                : null,
            Whole(root, "headingSize", 0),
            WordsIn(root),
            Part(root, "line") is JsonElement s
                ? new DesignLine(Whole(s, "left", 0), Whole(s, "top", 0), Whole(s, "width", 260))
                : null,
            Part(root, "listOfAGame") is JsonElement g
                ? new DesignList(Whole(g, "left", 0), Whole(g, "top", 0), Whole(g, "width", 196), Whole(g, "height", 200))
                : null,
            Part(root, "bar") is JsonElement r
                ? DesignRows.OfTheBar.ReadInto(new DesignBar(
                    Whole(r, "left", 0), Whole(r, "top", 0), Whole(r, "height", 200), Whole(r, "width", DesignBar.AsWideAsItComes),
                    Text(r, "track") ?? "#060e11", Text(r, "face") ?? "#1b2a30", Yes(r, "round")), r)
                : null,
            Text(root, "lineIn"),
            Part(root, "progress") is JsonElement fills
                ? new DesignProgress(
                    Text(fills, "fill") ?? DesignProgress.FillsIn, Text(fills, "track") ?? DesignProgress.RunsIn,
                    Whole(fills, "height", DesignProgress.AsThickAsItComes), Yes(fills, "round"))
                : null,
            OnAGame: Part(root, "onAGame") is JsonElement apart ? AsTheFileHasIt(apart).OnlyItsPlaces() : null,
            Video: Text(root, "video"),
            OfGames: root.TryGetProperty("ofGames", out JsonElement own) && own.ValueKind == JsonValueKind.Array
                ? [.. own.EnumerateArray().Where(each => each.ValueKind == JsonValueKind.Object).Select(each => new DesignOfAGame(Text(each, "game") ?? string.Empty, AsTheFileHasIt(each).OnlyItsPlaces()))]
                : null,
            Groups: root.TryGetProperty("groups", out JsonElement groups) && groups.ValueKind == JsonValueKind.Array
                ? [.. groups.EnumerateArray().Where(each => each.ValueKind == JsonValueKind.String).Select(each => each.GetString()!)]
                : null,
            SmallButtons: ColoursOfItsOwn(root, "smallButtons"),
            GamesButtons: ColoursOfItsOwn(root, "gamesButtons")), root);
    }

    private static void WriteColoursOfItsOwn(Utf8JsonWriter writing, string name, DesignSmallButtons? own)
    {
        if (own is null)
        {
            return;
        }

        writing.WriteStartObject(name);

        foreach ((string which, string? colour) in new[] { ("colour", own.Colour), ("edge", own.Edge), ("words", own.Words) })
        {
            if (colour is not null)
            {
                writing.WriteString(which, colour);
            }
        }

        if (own.Opacity is int share)
        {
            writing.WriteNumber("opacity", share);
        }

        writing.WriteEndObject();
    }

    private static DesignSmallButtons? ColoursOfItsOwn(JsonElement root, string name) =>
        Part(root, name) is JsonElement own
            ? new DesignSmallButtons(
                Text(own, "colour"), IsANumber(own, "opacity") ? Whole(own, "opacity", 0) : null, Text(own, "edge"), Text(own, "words"))
            : null;

    /// <summary>One small button as a file has it. Apart only when the file gives both numbers of a place.</summary>
    private static DesignIcon? AnIcon(JsonElement icons, string name) =>
        Part(icons, name) is JsonElement icon
            ? new DesignIcon(
                Text(icon, "picture"),
                Text(icon, "pictureLit"),
                Text(icon, "pictureOff"),
                Whole(icon, "size", 0),
                IsANumber(icon, "left") && IsANumber(icon, "top") ? new DesignPlace(Whole(icon, "left", 0), Whole(icon, "top", 0)) : null)
            : null;

    private static bool IsANumber(JsonElement of, string name) =>
        of.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number;

    /// <summary>
    /// The design as a file holds it, in the words the page reads: only the
    /// parts somebody arranged, so a design of nothing is a file that says so.
    /// </summary>
    public string Written()
    {
        using MemoryStream held = new();

        using (Utf8JsonWriter writing = new(held, new JsonWriterOptions { Indented = true, NewLine = "\r\n" }))
        {
            WriteTo(writing);
        }

        return Encoding.UTF8.GetString(held.ToArray());
    }

    /// <summary>The same into a file being written, as one of its parts.</summary>
    public void WriteTo(Utf8JsonWriter writing)
    {
        writing.WriteStartObject();
        writing.WriteNumber("format", TheFormatItNeeds);
        WritePartsTo(writing);
        writing.WriteEndObject();
    }

    private void WritePartsTo(Utf8JsonWriter writing)
    {
        if (Border is not null)
        {
            writing.WriteString("border", Border);
        }

        if (Video is not null)
        {
            writing.WriteString("video", Video);
        }

        if (Shaped)
        {
            writing.WriteBoolean("shaped", true);
        }

        foreach (DesignRow<MenuDesign> row in DesignRows.OfTheMenu)
        {
            row.Write(writing, this);
        }

        if (Panel is not null)
        {
            writing.WriteStartObject("panel");
            writing.WriteNumber("left", Panel.Left);
            writing.WriteNumber("top", Panel.Top);
            writing.WriteNumber("width", Panel.Width);
            writing.WriteNumber("height", Panel.Height);
            writing.WriteString("colour", Panel.Colour);
            writing.WriteNumber("opacity", Panel.Opacity);

            if (Panel.FadeTo is not null)
            {
                writing.WriteString("fadeTo", Panel.FadeTo);
                writing.WriteNumber("fadeOver", Panel.FadeOver);
            }

            writing.WriteEndObject();
        }

        if (HeadingAlign != DesignAlign.Left)
        {
            writing.WriteString("headingAlign", InAWord(HeadingAlign));
        }

        if (HeadingSize > 0)
        {
            writing.WriteNumber("headingSize", HeadingSize);
        }

        if (WordsOrNone.Count > 0)
        {
            writing.WriteStartObject("words");

            // In the menu's own order, so a design written twice is the same file.
            foreach (string own in WordsAMenuSays.Where(WordsOrNone.ContainsKey))
            {
                writing.WriteString(own, WordsOrNone[own]);
            }

            writing.WriteEndObject();
        }

        if (Buttons is not null)
        {
            writing.WriteStartObject("buttons");
            writing.WriteNumber("height", Buttons.Height);
            writing.WriteNumber("gap", Buttons.Gap);
            writing.WriteString("align", InAWord(Buttons.Align));
            writing.WriteString("picture", Buttons.Picture ?? string.Empty);
            writing.WriteString("pictureLit", Buttons.PictureLit ?? string.Empty);
            writing.WriteString("colour", Buttons.Colour);
            writing.WriteNumber("opacity", Buttons.Opacity);
            writing.WriteString("edge", Buttons.Edge ?? "none");

            // Only when said, so a design that never had them is written as
            // it always was.
            foreach (DesignRow<DesignButtons> row in DesignRows.OfTheButtons)
            {
                row.Write(writing, Buttons);
            }

            writing.WriteEndObject();
        }

        WriteColoursOfItsOwn(writing, "smallButtons", SmallButtons);
        WriteColoursOfItsOwn(writing, "gamesButtons", GamesButtons);

        if (Corner is not null)
        {
            writing.WriteStartObject("corner");
            writing.WriteNumber("left", Corner.Left);
            writing.WriteNumber("top", Corner.Top);
            writing.WriteBoolean("column", Corner.Column);
            writing.WriteEndObject();
        }

        if (WindowButtons is not null)
        {
            writing.WriteStartObject("windowButtons");
            writing.WriteNumber("left", WindowButtons.Left);
            writing.WriteNumber("top", WindowButtons.Top);
            writing.WriteEndObject();
        }

        if (PicturesOrNone.Count > 0)
        {
            writing.WriteStartArray("pictures");

            foreach (DesignPicture picture in PicturesOrNone)
            {
                writing.WriteStartObject();
                writing.WriteString("file", picture.File);
                writing.WriteNumber("left", picture.Left);
                writing.WriteNumber("top", picture.Top);
                writing.WriteNumber("width", picture.Width);
                writing.WriteNumber("height", picture.Height);

                foreach (DesignRow<DesignPicture> row in DesignRows.OfAPicture)
                {
                    row.Write(writing, picture);
                }

                if (picture.ShownOnTidied is string shownOn)
                {
                    writing.WriteString("shownOn", shownOn);
                }

                if (picture.GameTidied is string game)
                {
                    writing.WriteString("game", game);
                }

                writing.WriteEndObject();
            }

            writing.WriteEndArray();
        }

        if (Icons is not null)
        {
            writing.WriteStartObject("icons");

            foreach ((string name, DesignIcon? icon, bool _) in Icons.ByName)
            {
                if (icon is null)
                {
                    continue;
                }

                writing.WriteStartObject(name);

                if (icon.Picture is not null)
                {
                    writing.WriteString("picture", icon.Picture);
                    writing.WriteString("pictureLit", icon.PictureLit ?? string.Empty);
                    writing.WriteString("pictureOff", icon.PictureOff ?? string.Empty);
                    writing.WriteNumber("size", icon.Size);
                }

                if (icon.Place is not null)
                {
                    writing.WriteNumber("left", icon.Place.Left);
                    writing.WriteNumber("top", icon.Place.Top);
                }

                writing.WriteEndObject();
            }

            writing.WriteEndObject();
        }

        if (Heading is not null)
        {
            writing.WriteStartObject("heading");
            writing.WriteNumber("left", Heading.Left);
            writing.WriteNumber("top", Heading.Top);
            writing.WriteNumber("width", Heading.Width);
            writing.WriteEndObject();
        }

        if (Actions is not null)
        {
            writing.WriteStartObject("actions");
            writing.WriteNumber("left", Actions.Left);
            writing.WriteNumber("top", Actions.Top);
            writing.WriteNumber("width", Actions.Width);
            writing.WriteBoolean("row", Actions.Row);
            writing.WriteEndObject();
        }

        if (Exit is not null)
        {
            writing.WriteStartObject("exit");
            writing.WriteNumber("left", Exit.Left);
            writing.WriteNumber("top", Exit.Top);
            writing.WriteNumber("width", Exit.Width);
            writing.WriteEndObject();
        }

        if (Line is not null)
        {
            writing.WriteStartObject("line");
            writing.WriteNumber("left", Line.Left);
            writing.WriteNumber("top", Line.Top);
            writing.WriteNumber("width", Line.Width);
            writing.WriteEndObject();
        }
        else if (LineIn is not null)
        {
            writing.WriteString("lineIn", LineIn);
        }

        if (List is not null)
        {
            writing.WriteStartObject("list");
            writing.WriteNumber("left", List.Left);
            writing.WriteNumber("top", List.Top);
            writing.WriteNumber("width", List.Width);
            writing.WriteNumber("height", List.Height);
            writing.WriteEndObject();
        }

        if (ListOfAGame is not null)
        {
            writing.WriteStartObject("listOfAGame");
            writing.WriteNumber("left", ListOfAGame.Left);
            writing.WriteNumber("top", ListOfAGame.Top);
            writing.WriteNumber("width", ListOfAGame.Width);
            writing.WriteNumber("height", ListOfAGame.Height);
            writing.WriteEndObject();
        }

        if (Bar is not null)
        {
            writing.WriteStartObject("bar");
            writing.WriteNumber("left", Bar.Left);
            writing.WriteNumber("top", Bar.Top);
            writing.WriteNumber("height", Bar.Height);
            writing.WriteNumber("width", Bar.Width);
            writing.WriteString("track", Bar.Track);
            writing.WriteString("face", Bar.Face);

            if (Bar.Round)
            {
                writing.WriteBoolean("round", true);
            }

            foreach (DesignRow<DesignBar> row in DesignRows.OfTheBar)
            {
                row.Write(writing, Bar);
            }

            writing.WriteEndObject();
        }

        if (Progress is not null)
        {
            writing.WriteStartObject("progress");
            writing.WriteString("fill", Progress.Fill);
            writing.WriteString("track", Progress.Track);
            writing.WriteNumber("height", Progress.Height);

            if (Progress.Round)
            {
                writing.WriteBoolean("round", true);
            }

            writing.WriteEndObject();
        }

        if (OnAGame is not null)
        {
            writing.WriteStartObject("onAGame");
            OnAGame.WritePartsTo(writing);
            writing.WriteEndObject();
        }

        if (OfGames is { Count: > 0 })
        {
            writing.WriteStartArray("ofGames");

            foreach (DesignOfAGame own in OfGames)
            {
                writing.WriteStartObject();
                writing.WriteString("game", own.Game);
                own.Places.WritePartsTo(writing);
                writing.WriteEndObject();
            }

            writing.WriteEndArray();
        }

        if (Groups is { Count: > 0 })
        {
            writing.WriteStartArray("groups");

            foreach (string group in Groups)
            {
                writing.WriteStringValue(group);
            }

            writing.WriteEndArray();
        }
    }

    /// <summary>An alignment as a design's file and a page's style both say it.</summary>
    public static string InAWord(DesignAlign how) => how switch
    {
        DesignAlign.Center => "center",
        DesignAlign.Right => "right",
        _ => "left",
    };

    private static DesignAlign Align(string? word) => word?.Trim().ToLowerInvariant() switch
    {
        "center" or "centre" or "middle" => DesignAlign.Center,
        "right" => DesignAlign.Right,
        _ => DesignAlign.Left,
    };

    /// <summary>
    /// Words for the buttons as the page tidies them: only the menu's own,
    /// on one line, no longer than a button holds, and none that says what
    /// the button said anyway. Nothing for none.
    /// </summary>
    public static IReadOnlyDictionary<string, string>? TidiedWords(IReadOnlyDictionary<string, string>? given)
    {
        if (given is null)
        {
            return null;
        }

        Dictionary<string, string> words = new(StringComparer.Ordinal);

        foreach (string own in WordsAMenuSays)
        {
            if (!given.TryGetValue(own, out string? said) || said is null)
            {
                continue;
            }

            string oneLine = string.Join(' ', said.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            oneLine = (oneLine.Length <= LongestWords ? oneLine : oneLine[..LongestWords]).TrimEnd();

            if (oneLine.Length > 0 && oneLine != own)
            {
                words[own] = oneLine;
            }
        }

        return words.Count == 0 ? null : words;
    }

    /// <summary>The words a file gives the buttons, every one a string, before tidying.</summary>
    private static Dictionary<string, string>? WordsIn(JsonElement root)
    {
        if (Part(root, "words") is not JsonElement words)
        {
            return null;
        }

        Dictionary<string, string> given = new(StringComparer.Ordinal);

        foreach (JsonProperty each in words.EnumerateObject())
        {
            if (each.Value.ValueKind == JsonValueKind.String && each.Value.GetString() is string said)
            {
                given[each.Name] = said;
            }
        }

        return given;
    }

    private static JsonElement? Part(JsonElement of, string name) =>
        of.TryGetProperty(name, out JsonElement part) && part.ValueKind == JsonValueKind.Object ? part : null;

    internal static string? Text(JsonElement of, string name) =>
        of.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text
            ? text
            : null;

    internal static bool Yes(JsonElement of, string name) =>
        of.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.True;

    /// <summary>A whole number, rounded when the file has a fraction, or what it is otherwise.</summary>
    internal static int Whole(JsonElement of, string name, int otherwise) =>
        of.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetDouble(out double number)
        && number is > -100000 and < 100000
            ? (int)Math.Round(number)
            : otherwise;
}
