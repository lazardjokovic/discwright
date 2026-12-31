using System.ComponentModel;
using System.Runtime.CompilerServices;
using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// The menu's look: how the menu on the disc is laid out, headed, coloured,
/// lettered and how loud it plays.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Everything somebody chooses about how the
/// menu on the disc looks and sounds, apart from the pictures and the music
/// themselves: which side the list sits on, where the small buttons go and
/// what shape they are, the heading, the colour of the words, the face, the
/// size of the letters, the width of the column, the frame, and how loud the
/// music and the menu's own sounds are. It also draws the small sample in the
/// dialog, so a choice shows at once rather than at the next preview.
/// </para>
/// <para>
/// <strong>What it owns.</strong> The choosing. Each setting the window binds
/// to, the lists each one is chosen from, the text of the heading and colour
/// boxes exactly as typed, and the sample. It does not own the look itself:
/// the look is part of the disc being made, a <see cref="MenuLook"/> inside the
/// disc's options, because the build, the preview and the project file all read
/// it from there. This area is handed the look and hands back a changed one.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The look as the disc has it now, the font
/// file chosen for the menu if there is one (the artwork's, since a font file
/// goes onto the disc), and the machine's fonts, to measure that file's
/// capitals for the sample.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never builds, previews or saves
/// anything, never touches the games, the pictures, the music files or the
/// drives, and never reaches into another area or back into the screen. The
/// screen hears of a change through the one thing it handed over.
/// </para>
/// <para>
/// It was the first part taken out of <c>MakeADisc</c>, on 9 December 2026,
/// moved as it was with nothing it does changed. Most of these settings came
/// from xniwo's comments on discwright#98, which each one's own comment
/// quotes.
/// </para>
/// </remarks>
public sealed class TheMenusLook : INotifyPropertyChanged
{
    private readonly Func<MenuLook> _look;
    private readonly Action<MenuLook?> _change;
    private readonly Func<string?> _fontFile;
    private readonly IFonts? _fonts;

    /// <summary>
    /// The menu's heading as it sits in its box, spaces and all, so a space
    /// typed between two words is still there when the second word arrives.
    /// </summary>
    private string _menuHeadingText = string.Empty;

    /// <summary>The look, handed what it reads and where to hand a change.</summary>
    /// <param name="look">The look as the disc has it now, the menu's own when nothing was chosen.</param>
    /// <param name="change">Where a changed look goes: nothing for the menu's own.</param>
    /// <param name="fontFile">The font file chosen for the menu, or nothing.</param>
    /// <param name="fonts">The machine's fonts, to measure a font file's capitals. Nothing in tests that need none.</param>
    /// <param name="design">What was arranged by hand, or nothing: see <see cref="ColumnWidthCanBeChosen"/>.</param>
    /// <param name="disc">
    /// The disc being made, heard for a change of its options, which is where a
    /// design arrives from the arranging page, a project or a look kept as a
    /// file. Only heard, never asked anything.
    /// </param>
    internal TheMenusLook(
        Func<MenuLook> look,
        Action<MenuLook?> change,
        Func<string?> fontFile,
        IFonts? fonts,
        Func<MenuDesign?> design,
        INotifyPropertyChanged disc)
    {
        _look = look;
        _change = change;
        _fontFile = fontFile;
        _fonts = fonts;
        _design = design;
        disc.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is "Options" or null or "")
            {
                TellWhatArrangingTookOver();
            }
        };
    }

    private readonly Func<MenuDesign?> _design;

    /// <summary>What was arranged by hand, or nothing.</summary>
    private MenuDesign? Arranged => _design();

    // ---------------------------------------------------------------------
    // What arranging took over.
    //
    // Decided by the owner on 11 December 2026, for after 2.1.0. Some of the
    // layout choices here are older than arranging, and once a part is
    // arranged the menu draws it where it was put and not where the choice
    // says. Left as they were, a tick looked live and changed nothing: the
    // list stayed where it was put however "List of buttons on the left" was
    // set. So each is greyed out when, and only when, what it chose was
    // arranged, with a line saying where it is chosen now. They stay as they
    // are for everybody who never arranges, because for them a tick is still
    // the quickest way.
    //
    // Measured in the page, design.js and menu.js, on 13 December 2026:
    //   Column width: the panel's width is the design's once the panel was
    //     put somewhere (whereThePanelSits), and so is how wide a button is.
    //   List of buttons on the left: the panel's place is the design's too,
    //     but the side also says which corner the small buttons keep to, so
    //     it does nothing only when they were put somewhere as well
    //     (whereACornerButtonGoes, howFarDownTheWindowsButtonsSit).
    //   Small buttons in the bottom corner: nothing once they were put
    //     somewhere.
    //   No heading, and No window frame: still obeyed whatever was arranged.
    //     A heading put somewhere is still hidden by the tick, and a window
    //     cut to its border's shape needs the frame off. So neither is greyed.
    // ---------------------------------------------------------------------

    /// <summary>Whether the column's width is still the menu's to choose: not once the panel was arranged.</summary>
    public bool ColumnWidthCanBeChosen => Arranged?.Panel is null;

    /// <summary>
    /// Whether the side of the list still does anything: not once both the
    /// panel and the small buttons were arranged.
    /// </summary>
    public bool ListSideCanBeChosen => Arranged?.Panel is null || Arranged.Corner is null;

    /// <summary>Whether the small buttons' corner is still the menu's to choose: not once they were arranged.</summary>
    public bool CornerCanBeChosen => Arranged?.Corner is null;

    /// <summary>
    /// What arranging took over, in words, or nothing when it took nothing.
    /// Under the choices it greys out, so nobody wonders why they are grey.
    /// </summary>
    public string WhatArrangingTookOver
    {
        get
        {
            MenuDesign? arranged = Arranged;

            return (arranged?.Panel is not null, arranged?.Corner is not null) switch
            {
                (true, true) => "The panel and the small buttons were put where they are in Arrange the menu, so Column width, List of buttons on the left and Small buttons in the bottom corner are changed there now.",
                (true, false) => "The panel was put where it is in Arrange the menu, so its width is changed there now. List of buttons on the left only says which side the small buttons keep away from.",
                (false, true) => "The small buttons were put where they are in Arrange the menu, so Small buttons in the bottom corner is changed there now.",
                _ => string.Empty,
            };
        }
    }

    /// <summary>Says again everything that hangs on what was arranged.</summary>
    private void TellWhatArrangingTookOver()
    {
        Tell(nameof(ColumnWidthCanBeChosen));
        Tell(nameof(ListSideCanBeChosen));
        Tell(nameof(CornerCanBeChosen));
        Tell(nameof(WhatArrangingTookOver));
        Tell(nameof(WhereTheCornerButtonsSit));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The look as the disc has it now.</summary>
    private MenuLook Current => _look();

    /// <summary>
    /// Takes the look back from a project that was opened, and says
    /// everything about itself again.
    /// </summary>
    /// <remarks>
    /// The boxes show the heading and the colour the project carries, so a
    /// project opened and saved again keeps them without anybody retyping
    /// them.
    /// </remarks>
    internal void TakeBack()
    {
        _menuHeadingText = Current.Heading ?? string.Empty;
        _menuInkText = Current.Ink ?? string.Empty;
        Tell(nameof(ListOnTheLeft));
        Tell(nameof(CornerAtTheBottom));
        Tell(nameof(DiscsOwnAsSmallButtons));
        Tell(nameof(DiscManualAsASmallButton));
        Tell(nameof(DiscExtrasAsASmallButton));
        Tell(nameof(OpenTheDiscButton));
        Tell(nameof(MenuInkText));
        Tell(nameof(MenuInk));
        Tell(nameof(WhatTheInkSays));
        Tell(nameof(MenuHeading));
        Tell(nameof(MenuHeadingHidden));
        Tell(nameof(MenuHeadingCanBeTyped));
        Tell(nameof(HowNamesAreWritten));
        Tell(nameof(WhereTheCornerButtonsSit));
        TellTheSample();
    }

    /// <summary>
    /// Says the sample changed, because it is written in the font file and
    /// another was chosen.
    /// </summary>
    /// <summary>
    /// A whole look put on at once, as one kept as a file brings it, and
    /// every part of the window told, since any of it may have changed.
    /// </summary>
    public void Wear(MenuLook look)
    {
        _change(look);
        TakeBack();
        Tell(string.Empty);
    }

    /// <summary>
    /// The whole look as the disc would be written with it now. A method and
    /// not a property: the window binds the settings one by one, and this is
    /// only for the page that arranges.
    /// </summary>
    public MenuLook AllOfIt() => Current;

    internal void TheFontFileChanged()
    {
        Tell(nameof(TheSampleFont));
        Tell(nameof(TheSampleHeadingSize));
        Tell(nameof(TheSampleButtonSize));
    }

    private void Tell(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>
    /// Whether the menu's list of buttons sits against the left edge rather
    /// than the right, discwright#98.
    /// </summary>
    public bool ListOnTheLeft
    {
        get => Current.ListOn == MenuSide.Left;
        set => Switch(Current with { ListOn = value ? MenuSide.Left : MenuSide.Right });
    }

    /// <summary>
    /// Whether the menu's small buttons sit in the bottom corner rather than
    /// the top one.
    /// </summary>
    public bool CornerAtTheBottom
    {
        get => Current.CornerAtTheBottom;
        set => Switch(Current with { CornerAtTheBottom = value });
    }

    /// <summary>
    /// Where the small buttons will be, in words, because the side they take
    /// is decided by the list and nobody should have to work that out.
    /// </summary>
    /// <remarks>
    /// Arranged, they are where they were put, and a panel that was put
    /// somewhere is not on either side, so "away from the list" is only said
    /// while it is true.
    /// </remarks>
    public string WhereTheCornerButtonsSit =>
        Arranged?.Corner is not null
            ? "The small buttons, music and the disc check among them, sit where they were put in Arrange the menu."
            : "The small buttons, music and the disc check among them, sit "
                + (CornerAtTheBottom ? "bottom " : "top ")
                + (ListOnTheLeft ? "right" : "left")
                + (Arranged?.Panel is not null ? "." : ", away from the list.");

    /// <summary>
    /// Whether the disc's own manual and extras are small buttons in the
    /// corner of the main menu rather than rows in its list.
    /// </summary>
    public bool DiscsOwnAsSmallButtons
    {
        get => Current.DiscsOwnAsSmallButtons;
        set
        {
            Switch(Current with { DiscManualAsASmallButton = value, DiscExtrasAsASmallButton = value });
            Tell(nameof(DiscManualAsASmallButton));
            Tell(nameof(DiscExtrasAsASmallButton));
        }
    }

    /// <summary>
    /// Whether the disc's own manual is a small button in the corner of the
    /// main menu rather than a row in its list. A tick of its own since the
    /// owner asked on 2026-11-20.
    /// </summary>
    public bool DiscManualAsASmallButton
    {
        get => Current.DiscManualAsASmallButton;
        set
        {
            Switch(Current with { DiscManualAsASmallButton = value });
            Tell(nameof(DiscsOwnAsSmallButtons));
        }
    }

    /// <summary>The same for the disc's own extras folder.</summary>
    public bool DiscExtrasAsASmallButton
    {
        get => Current.DiscExtrasAsASmallButton;
        set
        {
            Switch(Current with { DiscExtrasAsASmallButton = value });
            Tell(nameof(DiscsOwnAsSmallButtons));
        }
    }

    /// <summary>Whether the corner has a button that opens the disc in Explorer.</summary>
    public bool OpenTheDiscButton
    {
        get => Current.OpenTheDiscButton;
        set => Switch(Current with { OpenTheDiscButton = value });
    }

    /// <summary>
    /// What the main menu is headed with, as typed. Empty for the disc's own
    /// name, discwright#98.
    /// </summary>
    public string MenuHeading
    {
        get => _menuHeadingText;
        set
        {
            _menuHeadingText = value ?? string.Empty;
            Switch(Current with { Heading = MenuLook.TidiedHeading(_menuHeadingText) });
        }
    }

    /// <summary>Every way the games' names can be written, for the list.</summary>
    public IReadOnlyList<AMenuNames> TheWaysToWriteNames { get; } = MenuNamesChoices.All;

    /// <summary>
    /// The letters the games' names are written in on the menu.
    /// </summary>
    /// <remarks>
    /// xniwo, 20 December 2026: the list said "Doom" and the menu said DOOM.
    /// The owner, 21 December: the menu shows a game's name as the list shows
    /// it, and anything else is chosen here, or by a look that comes with it.
    /// </remarks>
    public AMenuNames? HowNamesAreWritten
    {
        get => MenuNamesChoices.For(Current.Names);
        set
        {
            // As with the size: a list empties its choice for a moment.
            if (value is not null)
            {
                Switch(Current with { Names = value.Which });
            }
        }
    }

    /// <summary>Whether the main menu has no heading at all.</summary>
    public bool MenuHeadingHidden
    {
        get => Current.HeadingHidden;
        set
        {
            Switch(Current with { HeadingHidden = value });
            Tell(nameof(MenuHeadingCanBeTyped));
        }
    }

    /// <summary>
    /// Whether the heading's box is live: not while the menu is to have no
    /// heading, when whatever is typed in it goes nowhere.
    /// </summary>
    public bool MenuHeadingCanBeTyped => !MenuHeadingHidden;

    /// <summary>
    /// Whether the menu's window has no title bar and no edge, discwright#98.
    /// </summary>
    /// <remarks>
    /// For a menu that is all picture. It gets a cross of its own in the
    /// top right corner and is moved by dragging its picture, so nothing a
    /// window is for is lost with the frame.
    /// </remarks>
    public bool MenuWithoutAFrame
    {
        get => Current.NoFrame;
        set => Switch(Current with { NoFrame = value });
    }

    private string _menuInkText = string.Empty;

    /// <summary>
    /// The colour the menu's heading and buttons are written in, as typed.
    /// discwright#98: "more menu themes (layout / font / font colour)".
    /// </summary>
    /// <remarks>
    /// The raw text, so the box never fights the person typing in it. What
    /// reaches the disc is only ever a colour, or nothing while the text is
    /// half typed or wrong, with <see cref="WhatTheInkSays"/> saying so.
    /// Emptied, the menu is written in its own colours again.
    /// </remarks>
    public string MenuInkText
    {
        get => _menuInkText;
        set
        {
            _menuInkText = value ?? string.Empty;
            Switch(Current with { Ink = SolidColour.Tidied(_menuInkText) });
            Tell(nameof(MenuInkText));
            Tell(nameof(MenuInk));
            Tell(nameof(WhatTheInkSays));
        }
    }

    /// <summary>The colour as the disc will get it, or nothing.</summary>
    public string? MenuInk => Current.Ink;

    /// <summary>Why the typed text is not a colour yet, or nothing.</summary>
    public string? WhatTheInkSays =>
        _menuInkText.Trim().Length > 0 && !SolidColour.Fits(_menuInkText)
            ? "Not a colour yet. Six hex figures name one, like FFE9B0."
            : null;

    /// <summary>
    /// A handful of colours that read on a dark menu, for the swatches
    /// beside the box. Every one of them must satisfy SolidColour, which a
    /// test holds.
    /// </summary>
    public IReadOnlyList<string> TheInksOffered { get; } =
        ["#ffffff", "#ffe9b0", "#ffc46b", "#9fe3e8", "#c8f0b4", "#f6b6c8"];

    /// <summary>Every face the menu can be written in, for the list.</summary>
    public IReadOnlyList<AMenuFont> TheMenusFonts { get; } = MenuFonts.All;

    /// <summary>
    /// The face the menu is written in, as the row of the list that stands
    /// for it. discwright#98: "more menu themes (layout / font / font
    /// colour)".
    /// </summary>
    public AMenuFont? TheMenusFont
    {
        get => MenuFonts.For(Current.Font);
        set
        {
            // A list empties its choice for a moment whenever its rows are
            // read again, and that is not somebody choosing nothing.
            if (value is not null)
            {
                Switch(Current with { Font = value.Which });
            }
        }
    }

    /// <summary>Every size the menu's words can be, for the list.</summary>
    public IReadOnlyList<AMenuTextSize> TheMenusTextSizes { get; } = MenuTextSizes.All;

    /// <summary>
    /// How large the menu's heading and buttons are written. xniwo,
    /// discwright#98, 23 November 2026: some fonts come out "quite small".
    /// </summary>
    public AMenuTextSize? TheMenusTextSize
    {
        get => MenuTextSizes.For(Current.TextSize);
        set
        {
            // As with the face: a list empties its choice for a moment
            // whenever its rows are read again.
            if (value is not null)
            {
                Switch(Current with { TextSize = value.Which });
            }
        }
    }

    /// <summary>Every width the menu's column can be, for the list.</summary>
    public IReadOnlyList<AMenuColumnWidth> TheMenusColumnWidths { get; } = MenuColumnWidths.All;

    /// <summary>
    /// How wide the menu's column is. xniwo, discwright#98, 26 November
    /// 2026: "Being able to choose column width on the disc menu ... would
    /// be useful to suit the change in font size."
    /// </summary>
    public AMenuColumnWidth? TheMenusColumnWidth
    {
        get => MenuColumnWidths.For(Current.ColumnWidth);
        set
        {
            // As with the size: a list empties its choice for a moment.
            if (value is not null)
            {
                Switch(Current with { ColumnWidth = value.Which });
            }
        }
    }

    /// <summary>Every step of how loud the menu can play, for both lists.</summary>
    public IReadOnlyList<AMenuLoudness> TheMenusLoudnesses { get; } = MenuLoudnesses.All;

    /// <summary>
    /// How loud what plays behind the menu is. xniwo, discwright#98, 8
    /// December 2026: "Volume control for music/menu effects within
    /// settings ... so external volume editing isn't necessary."
    /// </summary>
    public AMenuLoudness? TheMusicsLoudness
    {
        get => MenuLoudnesses.For(Current.MusicLoudness);
        set
        {
            // As with the width: a list empties its choice for a moment.
            if (value is not null)
            {
                Switch(Current with { MusicLoudness = value.Which });
            }
        }
    }

    /// <summary>How loud the menu's own sounds are, for moving and for pressing alike.</summary>
    public AMenuLoudness? TheSoundsLoudness
    {
        get => MenuLoudnesses.For(Current.SoundsLoudness);
        set
        {
            if (value is not null)
            {
                Switch(Current with { SoundsLoudness = value.Which });
            }
        }
    }

    /// <summary>Every shape the small buttons can be, for the list.</summary>
    public IReadOnlyList<AMenuButtonShape> TheSmallButtonsShapes { get; } = MenuButtonShapes.All;

    /// <summary>
    /// The corners of the small buttons, the cross and the dash included.
    /// xniwo, discwright#98, 26 November 2026: "optional rounded corners".
    /// </summary>
    public AMenuButtonShape? TheSmallButtonsShape
    {
        get => MenuButtonShapes.For(Current.ButtonShape);
        set
        {
            // As with the size: a list empties its choice for a moment.
            if (value is not null)
            {
                Switch(Current with { ButtonShape = value.Which });
            }
        }
    }

    /// <summary>Every backing the small buttons can have, for the list.</summary>
    public IReadOnlyList<AMenuButtonBacking> TheSmallButtonsBackings { get; } = MenuButtonBackings.All;

    /// <summary>
    /// How much of the picture shows behind the small buttons. xniwo,
    /// discwright#98, 26 November 2026: "or custom transparency".
    /// </summary>
    public AMenuButtonBacking? TheSmallButtonsBacking
    {
        get => MenuButtonBackings.For(Current.ButtonBacking);
        set
        {
            if (value is not null)
            {
                Switch(Current with { ButtonBacking = value.Which });
            }
        }
    }

    /// <summary>
    /// Hands a changed look to the disc and says what moved with it.
    /// </summary>
    /// <remarks>
    /// A look with nothing changed from the menu's own is handed over as
    /// nothing, so a project saved without touching the look carries no
    /// look at all, as it always did.
    /// </remarks>
    private void Switch(MenuLook now, [CallerMemberName] string? name = null)
    {
        _change(now.OrNothingWhenPlain());
        Tell(name);
        Tell(nameof(WhereTheCornerButtonsSit));
        TellTheSample();
    }

    // ------------------------------------------- the menu's words, in small

    /// <summary>
    /// The colour the small picture's heading is written in: the one chosen,
    /// or the menu's own for a heading.
    /// </summary>
    /// <remarks>
    /// xniwo, discwright#98, 23 November 2026: a colour typed for the
    /// backdrop showed in the dialog at once and one typed for the text
    /// showed nowhere until the menu was previewed. The small picture now
    /// carries the list's panel with a heading and two buttons in it,
    /// written as the menu will write them.
    /// </remarks>
    public string TheSampleHeadingInk => MenuInk ?? MenuLook.TheHeadingsOwnInk;

    /// <summary>The same for a button, which has a colour of its own.</summary>
    public string TheSampleButtonInk => MenuInk ?? MenuLook.TheButtonsOwnInk;

    /// <summary>
    /// What the sample is written in: the font file somebody chose, by its
    /// path, or else the name of the face chosen in the list.
    /// </summary>
    public string TheSampleFont => _fontFile() ?? MenuFonts.For(Current.Font).Family;

    /// <summary>The side of the small picture the list's panel takes.</summary>
    public string TheSampleSide => ListOnTheLeft ? "Left" : "Right";

    /// <summary>Whether the sample has a heading, which the menu may not.</summary>
    public bool TheSampleHasAHeading => !MenuHeadingHidden;

    /// <summary>
    /// The sample heading's size: 9 at the menu's own 15, and as much larger
    /// or smaller as the menu's will be.
    /// </summary>
    /// <remarks>
    /// In the face's own pixels, as the menu's are, so a face with short
    /// capitals is drawn larger here too and the sample does not show a
    /// difference the menu no longer has.
    /// </remarks>
    public double TheSampleHeadingSize => 9.0 * TheMenusOwnSize.HeadingPixels / 15;

    /// <summary>The same for a button: 7.5 at the menu's own 11.</summary>
    public double TheSampleButtonSize => 7.5 * TheMenusOwnSize.ButtonPixels / 11;

    /// <summary>
    /// How wide the sample's panel is: a quarter of the menu's, as the
    /// small picture is a quarter of the menu each way, and the margin of 2
    /// the sample sits inside. 62 at the menu's own 240.
    /// </summary>
    public double TheSamplePanelWidth => (MenuColumnWidths.For(Current.ColumnWidth).Pixels / 4.0) + 2;

    /// <summary>The step as the menu will write it, in the face it will wear.</summary>
    private AMenuTextSize TheMenusOwnSize =>
        MenuTextSizes.ForTheLetters(Current, _fontFile() is string own ? CapHeightOf(own) : null);

    private (string Path, double? CapHeight)? _capitalsRead;

    /// <summary>A font file's capitals, read once for each file chosen rather than on every look.</summary>
    private double? CapHeightOf(string path)
    {
        if (_capitalsRead is not { } read || read.Path != path)
        {
            read = (path, _fonts?.CapHeight(path));
            _capitalsRead = read;
        }

        return read.CapHeight;
    }

    private void TellTheSample()
    {
        Tell(nameof(TheSampleHeadingInk));
        Tell(nameof(TheSampleButtonInk));
        Tell(nameof(TheSampleFont));
        Tell(nameof(TheSampleSide));
        Tell(nameof(TheSampleHasAHeading));
        Tell(nameof(TheSampleHeadingSize));
        Tell(nameof(TheSampleButtonSize));
        Tell(nameof(TheMenusTextSize));
        Tell(nameof(TheSamplePanelWidth));
        Tell(nameof(TheMenusColumnWidth));
        Tell(nameof(TheSmallButtonsShape));
        Tell(nameof(TheSmallButtonsBacking));
        Tell(nameof(TheMusicsLoudness));
        Tell(nameof(TheSoundsLoudness));
    }
}
