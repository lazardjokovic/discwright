using System.ComponentModel;
using DiscWright.Core;
using DiscWright.Core.Staging;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// The artwork: the disc's icon, the menu's background, the cover, the disc
/// face and the menu's own font file.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> Every picture somebody puts on a disc,
/// and the one font file. The icon is what This PC shows for the disc and
/// what the menu wears. The background is the picture the menu is drawn on,
/// or a plain colour instead, with how it fits, how far it is zoomed and
/// which part of it is kept. The cover and the disc face go onto the disc
/// exactly as they were given, for printing later. The font file is a face
/// of somebody's own, or one installed on this machine, carried onto the
/// disc so the menu wears it anywhere.
/// </para>
/// <para>
/// <strong>What it owns.</strong> All of it. The artwork itself lives here,
/// one <see cref="DiscArtwork"/>, or nothing when nothing is chosen, and so
/// do the colour box's text exactly as typed, the search through the
/// installed fonts, and what was said about a picture or a font that was
/// turned away. The screen reads <see cref="Current"/> when it saves a
/// project or builds, and hands a project's artwork back when one is opened.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The machine's pictures, to check a file
/// can be read and to measure a background, the machine's fonts, to check a
/// font file and read what its maker says, and the list of fonts installed
/// on this machine.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never plans, builds or previews,
/// never touches the games, the music, the manual or the drives, and never
/// reaches into another area. After every change it says one of two things
/// back to the screen: a file changed, so the plan has to be made again, or
/// only how a picture sits changed, so what the plan shows is said again. A
/// new font file is the third thing it says, because the line under the
/// fonts and the menu's sample both depend on it, and both belong elsewhere.
/// </para>
/// <para>
/// Taken out of <c>MakeADisc</c> on 9 December 2026, the third area, moved
/// as it was with nothing it does changed.
/// </para>
/// </remarks>
public sealed class TheArtwork : INotifyPropertyChanged
{
    private readonly IImages _pictures;
    private readonly IFonts? _fonts;
    private readonly IInstalledFonts? _installedFontsOnThisMachine;
    private readonly Action _aFileChanged;
    private readonly Action _onlyHowItSitsChanged;
    private readonly Action _theFontFileChanged;

    private DiscArtwork? _artwork;

    /// <summary>
    /// The colour box's raw text, kept apart from the artwork so the box
    /// never fights the person typing in it.
    /// </summary>
    private string _backgroundColourText = string.Empty;

    /// <summary>The artwork, handed what it reads and what to say after a change.</summary>
    /// <param name="pictures">The machine's pictures, to check and measure one.</param>
    /// <param name="fonts">The machine's fonts, to check a font file. Nothing in tests that need none.</param>
    /// <param name="installedFonts">The fonts installed on this machine, or nothing where they cannot be listed.</param>
    /// <param name="aFileChanged">After a picture or the font file changed: the plan is made again.</param>
    /// <param name="onlyHowItSitsChanged">After anything else changed: what the plan shows is said again.</param>
    /// <param name="theFontFileChanged">After the font file changed, for what depends on it elsewhere.</param>
    internal TheArtwork(
        IImages pictures,
        IFonts? fonts,
        IInstalledFonts? installedFonts,
        Action aFileChanged,
        Action onlyHowItSitsChanged,
        Action theFontFileChanged)
    {
        _pictures = pictures;
        _fonts = fonts;
        _installedFontsOnThisMachine = installedFonts;
        _aFileChanged = aFileChanged;
        _onlyHowItSitsChanged = onlyHowItSitsChanged;
        _theFontFileChanged = theFontFileChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The artwork as it stands, or nothing when nothing is chosen.</summary>
    internal DiscArtwork? Current => _artwork;

    /// <summary>
    /// Takes the artwork back from a project that was opened. Says nothing
    /// yet: the screen says everything once the whole project is back, with
    /// <see cref="TellEverything"/>.
    /// </summary>
    internal void TakeBack(DiscArtwork? was)
    {
        _artwork = was;

        // The box shows the colour the project carries, so a project opened
        // and saved again keeps it without anybody retyping it.
        _backgroundColourText = was?.BackgroundColour ?? string.Empty;
    }

    /// <summary>Says every part of the artwork again, as a project just opened needs.</summary>
    internal void TellEverything()
    {
        foreach (string named in ThePicturesOnIt)
        {
            Tell(named);
        }
    }

    /// <summary>Clears every picture, the font file and the colour, for a new disc.</summary>
    internal void StartAgain()
    {
        _backgroundColourText = string.Empty;
        ChangeTheArtwork(new DiscArtwork());
    }

    private void Tell(string? name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    /// <summary>The picture the disc wears in This PC and on the menu.</summary>
    public string? DiscIcon
    {
        get => _artwork?.IconPath;
        set => ChangeTheArtwork(Art() with { IconPath = Tidy(value) });
    }

    /// <summary>The picture the menu is drawn on.</summary>
    /// <remarks>
    /// A picture and a colour cannot both be the backdrop, so choosing one
    /// takes the other off, in both directions, rather than leaving two
    /// choices on the window and letting the build pick quietly.
    /// </remarks>
    public string? Background
    {
        get => _artwork?.BackgroundPath;
        set
        {
            string? path = Tidy(value);

            if (path is not null)
            {
                _backgroundColourText = string.Empty;
            }

            // Which part is kept belongs to the picture it was framed on, and
            // so does which way it is turned. Another picture starts in the
            // middle and the right way round, as every picture does.
            bool theSamePicture = string.Equals(path, Art().BackgroundPath, StringComparison.OrdinalIgnoreCase);

            ChangeTheArtwork(Art() with
            {
                BackgroundPath = path,
                BackgroundColour = path is null ? Art().BackgroundColour : null,
                Kept = theSamePicture ? Art().Kept : null,
                Flipped = theSamePicture ? Art().Flipped : BackgroundFlip.None,
            });

            Tell(nameof(BackgroundColourText));
            Tell(nameof(WhatTheColourSays));
        }
    }

    /// <summary>
    /// The colour the menu is drawn on instead of a picture, as typed,
    /// discwright#98: "a solid color option by choosing a hex value".
    /// </summary>
    /// <remarks>
    /// The raw text, so the box never fights the person typing in it. What
    /// actually reaches the disc is only ever what <see cref="SolidColour"/>
    /// makes of it: a colour, or nothing while the text is half typed or
    /// wrong, with <see cref="WhatTheColourSays"/> saying so.
    /// </remarks>
    public string BackgroundColourText
    {
        get => _backgroundColourText;
        set
        {
            _backgroundColourText = value ?? string.Empty;

            string? colour = SolidColour.Tidied(_backgroundColourText);

            ChangeTheArtwork(Art() with
            {
                BackgroundColour = colour,
                BackgroundPath = colour is null ? Art().BackgroundPath : null,

                // The part kept and the flip go with the picture.
                Kept = colour is null ? Art().Kept : null,
                Flipped = colour is null ? Art().Flipped : BackgroundFlip.None,
            });

            Tell(nameof(BackgroundColourText));
            Tell(nameof(WhatTheColourSays));
        }
    }

    /// <summary>The colour as the disc will get it, or nothing.</summary>
    public string? BackgroundColour => _artwork?.BackgroundColour;

    /// <summary>
    /// Why the typed text is not a colour yet, or nothing while it is one or
    /// there is none.
    /// </summary>
    public string? WhatTheColourSays =>
        _backgroundColourText.Trim().Length > 0 && !SolidColour.Fits(_backgroundColourText)
            ? "Not a colour yet. Six hex figures name one, like 1B3A4B."
            : null;

    /// <summary>
    /// A handful of colours that suit the menu's panel, for the swatches
    /// beside the box. Every one of them must satisfy SolidColour, which a
    /// test holds.
    /// </summary>
    public IReadOnlyList<string> TheColoursOffered { get; } =
        ["#0e2430", "#1b3a4b", "#2e1f3a", "#143321", "#3a2a1b", "#3a1b24"];

    /// <summary>
    /// Whether the background is stretched to fit exactly rather than cropped.
    /// </summary>
    public bool BackgroundAsIs
    {
        get => _artwork?.BackgroundAsIs == true;
        set => ChangeTheArtwork(Art().Fitting(value ? BackgroundFit.Stretch : BackgroundFit.Fill));
    }

    /// <summary>
    /// Every way a background can be made to cover the menu, for the list.
    /// </summary>
    public IReadOnlyList<AWayToFit> TheWaysABackgroundFits { get; } = WaysToFit.All;

    /// <summary>
    /// How the background covers the menu, as the row of the list that
    /// stands for it: fill, fit, stretch or tile, discwright#98.
    /// </summary>
    public AWayToFit? HowTheBackgroundFits
    {
        get => WaysToFit.For(Art().HowItFits);
        set
        {
            // A list empties its choice for a moment whenever its rows are
            // read again, and that is not somebody choosing nothing.
            if (value is not null)
            {
                ChangeTheArtwork(Art().Fitting(value.How));
            }
        }
    }

    /// <summary>
    /// Whether the background picture is turned over left to right, xniwo,
    /// discwright#98, 20 December 2026. See <see cref="BackgroundFlip"/>.
    /// </summary>
    public bool FlipAcross
    {
        get => Art().Flipped.HasFlag(BackgroundFlip.Across);
        set => FlipTheBackground(value ? Art().Flipped | BackgroundFlip.Across : Art().Flipped & ~BackgroundFlip.Across);
    }

    /// <summary>Whether the background picture is turned upside down.</summary>
    public bool FlipDown
    {
        get => Art().Flipped.HasFlag(BackgroundFlip.Down);
        set => FlipTheBackground(value ? Art().Flipped | BackgroundFlip.Down : Art().Flipped & ~BackgroundFlip.Down);
    }

    /// <summary>Whether there is a picture to turn over: a colour has no sides.</summary>
    public bool TheBackgroundCanBeFlipped => Art().BackgroundPath is not null;

    /// <summary>Which way the background picture is turned, for a look to keep.</summary>
    public BackgroundFlip TheFlip() => Art().Flipped;

    /// <summary>
    /// The background turned as asked, for a look put on. Nothing is turned
    /// without a picture, so a look of a colour cannot leave a flip behind
    /// for the next picture chosen.
    /// </summary>
    public void FlipTheBackground(BackgroundFlip flipped) =>
        ChangeTheArtwork(Art() with { Flipped = Art().BackgroundPath is null ? BackgroundFlip.None : flipped });

    /// <summary>
    /// The background picture as the window draws it, turned as asked, or
    /// nothing. The small picture, its tiles and its frame all draw this, so
    /// the part dragged into the frame is a part of what is seen.
    /// </summary>
    public APictureTurned? TheBackgroundShown =>
        Art().BackgroundPath is string path ? new APictureTurned(path, Art().Flipped) : null;

    /// <summary>What the way chosen does, in a sentence for under the list.</summary>
    public string WhatThatFitDoes => WaysToFit.For(Art().HowItFits).WhatItDoes;

    /// <summary>
    /// How the small picture in the dialog is drawn, so it looks like the
    /// way chosen: all of it inside for Fit, pulled for Stretch, at its own
    /// size for Tile.
    /// </summary>
    /// <remarks>
    /// It was filled and cropped whatever the list said, and from the left
    /// at that, so a wide picture fitted inside showed its left third in
    /// the dialog and all of itself on the disc. Seen in the real window on
    /// 2026-11-20. Filled, the frame draws it instead, and this is not read.
    /// </remarks>
    public string HowTheSmallPictureIsDrawn => Art().HowItFits switch
    {
        BackgroundFit.Fit => "Uniform",
        BackgroundFit.Stretch => "Fill",
        BackgroundFit.Tile => "None",
        _ => "UniformToFill",
    };

    /// <summary>
    /// Whether the small picture is drawn as a picture in one piece: fitted
    /// inside or stretched. Filled, the frame draws it, and tiled, the tiles do.
    /// </summary>
    public bool TheSmallPictureIsInOnePiece =>
        Art().BackgroundPath is not null && Art().HowItFits is BackgroundFit.Fit or BackgroundFit.Stretch;

    /// <summary>Whether the small picture is drawn as tiles.</summary>
    public bool TheSmallPictureIsTiled =>
        Art().BackgroundPath is not null && Art().HowItFits == BackgroundFit.Tile;

    /// <summary>
    /// One tile of the small picture, in the small picture's own pixels: the
    /// background at a quarter of its size, from the top left, which is the
    /// menu's 760 by 480 drawn at 190 by 120.
    /// </summary>
    /// <remarks>
    /// The small picture showed one copy of a tiled background, at whatever
    /// size it had been read at, while the menu repeated it. The owner, on
    /// the recording of the four ways to fit, 2026-11-20: what the list is
    /// changed to should show here as well as in the preview. A picture
    /// that cannot be read is one tile the size of the frame.
    /// </remarks>
    public Kept TheTileInTheSmallPicture
    {
        get
        {
            (int width, int height) = TheSizeOfTheBackground();

            return width > 0 && height > 0
                ? new Kept(0, 0, width / TheSmallPictureIsThisMuchSmaller, height / TheSmallPictureIsThisMuchSmaller)
                : new Kept(0, 0, CopyTheArtworkStep.MenuWidth / TheSmallPictureIsThisMuchSmaller, CopyTheArtworkStep.MenuHeight / TheSmallPictureIsThisMuchSmaller);
        }
    }

    /// <summary>The menu is 760 by 480 and the small picture of it 190 by 120.</summary>
    public const double TheSmallPictureIsThisMuchSmaller = 4.0;

    /// <summary>
    /// Whether there is a part to choose: a picture, filled and cropped.
    /// Every other way to fit shows all of the picture or none of the
    /// choice, and a colour has no parts.
    /// </summary>
    public bool TheBackgroundCanBeFramed =>
        Art().BackgroundPath is not null && Art().HowItFits == BackgroundFit.Fill;

    /// <summary>
    /// How far into the background the menu is zoomed, from 1, which is the
    /// least that covers it, to <see cref="KeptPart.MostZoom"/>. Reddit, 20
    /// November 2026: "the option to select the area that gets cropped".
    /// </summary>
    public double BackgroundZoom
    {
        get => Art().WhatIsKept.Zoom;
        set => Keep(Art().WhatIsKept with { Zoom = value });
    }

    /// <summary>
    /// Where the menu's frame sits across the background, 0 for its left
    /// edge to 1 for its right.
    /// </summary>
    public double BackgroundAcross
    {
        get => Art().WhatIsKept.Across;
        set => Keep(Art().WhatIsKept with { Across = value });
    }

    /// <summary>The same from the top, 0, to the bottom, 1.</summary>
    public double BackgroundDown
    {
        get => Art().WhatIsKept.Down;
        set => Keep(Art().WhatIsKept with { Down = value });
    }

    /// <summary>
    /// The part of the background the menu will show, as four fractions of
    /// the picture, for the small frame to show the same part.
    /// </summary>
    /// <remarks>
    /// Worked out from the picture's real size by the same sum the disc is
    /// drawn with, so what the frame shows is what the menu gets. All of it
    /// when the picture cannot be read: the picker has already said why.
    /// </remarks>
    public Kept WhatTheMenuKeeps
    {
        get
        {
            (int width, int height) = TheSizeOfTheBackground();

            return Art().WhatIsKept
                .In(width, height, CopyTheArtworkStep.MenuWidth, CopyTheArtworkStep.MenuHeight)
                .AsFractionsOf(width, height);
        }
    }

    /// <summary>
    /// How far the background is turned, in degrees clockwise, for the small
    /// frame to turn it as much. Chosen on the page that arranges.
    /// </summary>
    public double HowFarTheBackgroundIsTurned => Art().WhatIsKept.Tidied().Turned;

    /// <summary>
    /// Where the part kept is drawn, in fractions of the small frame: the
    /// whole of it, or round it as far as its corners reach when turned.
    /// </summary>
    public Kept WhereThatLiesInTheFrame
    {
        get
        {
            (double width, double height) = Art().WhatIsKept.TheRoomItTakes(CopyTheArtworkStep.MenuWidth, CopyTheArtworkStep.MenuHeight);
            double wide = width / CopyTheArtworkStep.MenuWidth, high = height / CopyTheArtworkStep.MenuHeight;

            return new Kept((1 - wide) / 2, (1 - high) / 2, wide, high);
        }
    }

    /// <summary>Whether the part kept is anything but the middle, which is when there is something to put back.</summary>
    public bool TheBackgroundIsFramed => Art().Kept is not null;

    /// <summary>
    /// The picture dragged under the frame, by a fraction of the frame each
    /// way. A drag in a direction with nothing more to show changes nothing.
    /// </summary>
    public void DragTheBackground(double across, double down)
    {
        if (!TheBackgroundCanBeFramed)
        {
            return;
        }

        (int width, int height) = TheSizeOfTheBackground();

        Keep(Art().WhatIsKept.Dragged(
            across, down, width, height, CopyTheArtworkStep.MenuWidth, CopyTheArtworkStep.MenuHeight));
    }

    /// <summary>The middle of the picture at no zoom again.</summary>
    public void KeepTheMiddleOfTheBackground() => Keep(null);

    /// <summary>
    /// How the background is framed, zoomed and moved, for a look to keep and
    /// put back: the same framing the zoom, the drag and the arranging page
    /// set. Nothing put on is the middle.
    /// </summary>
    /// <remarks>
    /// Methods and not a property: the window binds the zoom and the two
    /// places, which announce themselves, and this is only for a look.
    /// </remarks>
    public KeptPart TheFraming() => Art().WhatIsKept;

    /// <summary>The same, put on; nothing is the middle.</summary>
    public void FrameTheBackground(KeptPart? framing) => Keep(framing ?? KeptPart.TheMiddle);

    /// <summary>
    /// Takes how the arranging page framed the background, from the file it
    /// saves into: the same framing this area's zoom and drag set, so the
    /// two never disagree. Nothing said, or nothing that can be read, changes
    /// nothing.
    /// </summary>
    /// <remarks>
    /// Handed every save of the page, most of which move a button and leave
    /// the background as it was: only a framing that differs is kept, so
    /// those change nothing here.
    /// </remarks>
    public void TakeTheFramingFrom(string? saved)
    {
        if (TheBackgroundWhole.FramedIn(saved) is KeptPart framed && framed != Art().WhatIsKept.Tidied())
        {
            Keep(framed);
        }
    }

    private void Keep(KeptPart? part)
    {
        // Nothing to frame, nothing kept: a slider moved over a colour or a
        // tiled picture must not leave a crop waiting for the next picture.
        ChangeTheArtwork(Art().Keeping(TheBackgroundCanBeFramed ? part : null));
    }

    private (string Path, int Width, int Height)? _theBackgroundMeasured;

    /// <summary>
    /// How big the background really is, asked once for each picture. A
    /// drag asks for it on every move of the pointer, and reading a file
    /// each time would make the picture trail the hand.
    /// </summary>
    private (int Width, int Height) TheSizeOfTheBackground()
    {
        string? path = Art().BackgroundPath;

        if (path is null)
        {
            return (0, 0);
        }

        if (_theBackgroundMeasured is not { } measured
            || !string.Equals(measured.Path, path, StringComparison.OrdinalIgnoreCase))
        {
            ImageFacts facts = _pictures.Read(path);

            measured = facts.Readable ? (path, facts.Width, facts.Height) : (path, 0, 0);
            _theBackgroundMeasured = measured;
        }

        return (measured.Width, measured.Height);
    }

    /// <summary>The picture for the printed cover.</summary>
    public string? Cover
    {
        get => _artwork?.CoverPath;
        set => ChangeTheArtwork(Art() with { CoverPath = Tidy(value) });
    }

    /// <summary>The picture for the printed disc face.</summary>
    public string? DiscFace
    {
        get => _artwork?.DiscFacePath;
        set => ChangeTheArtwork(Art() with { DiscFacePath = Tidy(value) });
    }

    /// <summary>
    /// A font file of somebody's own for the menu, or nothing. The owner,
    /// 2026-11-20: the list of faces stays, and this goes beside it.
    /// </summary>
    /// <remarks>
    /// It goes onto the disc, so the menu wears it on a machine that has
    /// never had it. The face chosen in the list is what a machine too old
    /// to load it falls back to.
    /// </remarks>
    public string? MenuFontFile
    {
        get => _artwork?.MenuFontPath;
        set
        {
            ChangeTheArtwork(Art() with { MenuFontPath = Tidy(value) });

            // What was said about a font that was turned away is about a
            // choice that is over once another is made, or none.
            NothingIsSaidAboutAFont();
            _theFontFileChanged();
        }
    }

    private IReadOnlyList<AnInstalledFont>? _installedFonts;

    /// <summary>
    /// The fonts installed on this machine that the menu can wear, this
    /// user's own first. Read once, when the list is first shown.
    /// </summary>
    /// <remarks>
    /// xniwo, discwright#98, 26 November 2026: "an option to select from
    /// installed system fonts. This would prevent someone who has a system
    /// font they wish to use having to download and select it externally."
    /// One chosen is a font file of one's own like any other: it goes onto
    /// the disc, and the face from the list is the fallback.
    /// </remarks>
    public IReadOnlyList<AnInstalledFont> TheInstalledFonts =>
        _installedFonts ??= _installedFontsOnThisMachine?.List() ?? [];

    private string _fontSought = string.Empty;

    private (string Sought, IReadOnlyList<AnInstalledFont> Found)? _fontsFound;

    /// <summary>
    /// What somebody typed to find an installed font by, which is any part
    /// of its name: see <see cref="TheFontsFound"/>. It chooses nothing. The
    /// list beside it holds what was found, and the menu wears what it wore.
    /// </summary>
    public string TheFontSought
    {
        get => _fontSought;
        set
        {
            string now = value ?? string.Empty;

            if (string.Equals(now, _fontSought, StringComparison.Ordinal))
            {
                return;
            }

            _fontSought = now;
            Tell(nameof(TheFontSought));
            Tell(nameof(TheInstalledFontsFound));
            Tell(nameof(HowManyFontsWereFound));

            // The list has new rows, and has to be told again which of them
            // the menu wears, or that none of them is.
            Tell(nameof(TheInstalledFont));
        }
    }

    /// <summary>
    /// The installed fonts found by what was typed, and all of them when
    /// nothing was. The same list until what was typed changes, so the
    /// window's list is not emptied and filled again each time it looks.
    /// </summary>
    public IReadOnlyList<AnInstalledFont> TheInstalledFontsFound
    {
        get
        {
            if (_fontsFound is not { } found || !string.Equals(found.Sought, _fontSought, StringComparison.Ordinal))
            {
                found = (_fontSought, TheFontsFound.Among(TheInstalledFonts, _fontSought));
                _fontsFound = found;
            }

            return found.Found;
        }
    }

    /// <summary>How many that is, for beside the box.</summary>
    public string HowManyFontsWereFound =>
        TheFontsFound.InWords(TheInstalledFontsFound.Count, TheInstalledFonts.Count, _fontSought);

    /// <summary>
    /// The installed font the menu wears, or nothing when it wears none, or
    /// a file that is not one of them.
    /// </summary>
    public AnInstalledFont? TheInstalledFont
    {
        get => MenuFontFile is string chosen
            ? TheInstalledFonts.FirstOrDefault(each => string.Equals(each.Path, chosen, StringComparison.OrdinalIgnoreCase))
            : null;
        set
        {
            // The one the menu wears already, shown again by a list that
            // was put back to it: nothing is chosen, and what was said about
            // the font that was turned away stays said.
            if (value is not null && string.Equals(value.Path, MenuFontFile, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // A list empties its choice for a moment whenever its rows are
            // read again, and that is not somebody choosing nothing. A file
            // that cannot be the menu's font says why, as one picked does.
            if (value is not null && ThatFontIsUsable(value.Path))
            {
                MenuFontFile = value.Path;
            }
            else
            {
                Tell(nameof(TheInstalledFont));
            }
        }
    }

    /// <summary>
    /// What the chosen font's maker says about putting it on a disc, when
    /// that is no, or nothing: see <see cref="AFontForTheMenu.WhatItsMakerSays"/>.
    /// </summary>
    public string? WhatThatFontsMakerSays =>
        MenuFontFile is string chosen ? _fonts?.WhatItsMakerSays(chosen) : null;

    /// <summary>
    /// What to know about how the menu will draw the chosen font, or nothing:
    /// see <see cref="AFontForTheMenu.HowTheMenuDrawsIt"/>.
    /// </summary>
    public string? HowTheMenuDrawsThatFont =>
        MenuFontFile is string chosen ? _fonts?.HowTheMenuDrawsIt(chosen) : null;

    /// <summary>
    /// Looks at a font file before it is accepted, and says why not if not.
    /// </summary>
    public bool ThatFontIsUsable(string path)
    {
        WhyNotThatFont = _fonts?.WhyNot(path);
        Tell(nameof(WhyNotThatFont));

        return WhyNotThatFont is null;
    }

    /// <summary>Why the last font file picked was turned away, or nothing.</summary>
    public string? WhyNotThatFont { get; private set; }

    /// <summary>
    /// Takes down what was said about a font that was turned away.
    /// </summary>
    /// <remarks>
    /// xniwo, discwright#98, 8 December 2026: "When changing disc count
    /// (coincidence, possibly unrelated) I received a font related error".
    /// It was said once and never taken down: it outlived Clear, and the
    /// window being closed and opened again, so it was read long after the
    /// font it was about, beside a row that said nothing was chosen.
    /// </remarks>
    public void NothingIsSaidAboutAFont()
    {
        if (WhyNotThatFont is null)
        {
            return;
        }

        WhyNotThatFont = null;
        Tell(nameof(WhyNotThatFont));
    }
    /// <summary>
    /// Why a picture cannot be used, or nothing.
    /// </summary>
    /// <remarks>
    /// Asked the moment a file is picked rather than at build time. The icon
    /// used to be checked when it was chosen and the background never was, so
    /// a file Windows cannot decode sailed through the whole window and failed
    /// at the end as "A generic error occurred in GDI+", which tells somebody
    /// nothing about which file is at fault.
    /// </remarks>
    public string? WhyNotThatPicture { get; private set; }

    private DiscArtwork Art() => _artwork ?? new DiscArtwork();

    /// <summary>
    /// Everything a picture can be chosen for, which is announced together.
    /// </summary>
    /// <remarks>
    /// One record holds all five, so any change to it moves all five as far as
    /// the window is concerned. Named here rather than in each place that has
    /// to say so, because the second place that had to say so did not.
    /// </remarks>
    private static readonly string[] ThePicturesOnIt =
        [nameof(DiscIcon), nameof(Background), nameof(BackgroundAsIs), nameof(Cover), nameof(DiscFace),
         nameof(BackgroundColour), nameof(BackgroundColourText), nameof(WhatTheColourSays),
         nameof(HowTheBackgroundFits), nameof(WhatThatFitDoes),
         nameof(TheBackgroundCanBeFramed), nameof(BackgroundZoom), nameof(BackgroundAcross),
         nameof(BackgroundDown), nameof(WhatTheMenuKeeps), nameof(TheBackgroundIsFramed),
         nameof(HowFarTheBackgroundIsTurned), nameof(WhereThatLiesInTheFrame),
         nameof(MenuFontFile), nameof(TheInstalledFont), nameof(WhatThatFontsMakerSays), nameof(HowTheMenuDrawsThatFont),
         nameof(FlipAcross), nameof(FlipDown), nameof(TheBackgroundCanBeFlipped), nameof(TheBackgroundShown),
         nameof(HowTheSmallPictureIsDrawn), nameof(TheSmallPictureIsInOnePiece),
         nameof(TheSmallPictureIsTiled), nameof(TheTileInTheSmallPicture)];

    private void ChangeTheArtwork(DiscArtwork now)
    {
        DiscArtwork before = Art();

        _artwork = now.IsAnything || now.HowItFits != BackgroundFit.Fill ? now : null;

        foreach (string named in ThePicturesOnIt)
        {
            Tell(named);
        }

        // Another file is another size, and the plan is made again for it. A
        // background being dragged is the same file, many times a second.
        if (before.IconPath != now.IconPath || before.BackgroundPath != now.BackgroundPath
            || before.CoverPath != now.CoverPath || before.DiscFacePath != now.DiscFacePath
            || before.MenuFontPath != now.MenuFontPath)
        {
            _aFileChanged();
        }
        else
        {
            _onlyHowItSitsChanged();
        }
    }

    /// <summary>
    /// Looks at a picture before it is accepted, and says why not if not.
    /// </summary>
    public bool ThatPictureIsUsable(string path)
    {
        ImageFacts facts = _pictures.Read(path);

        WhyNotThatPicture = facts.Readable ? null : facts.Why;
        Tell(nameof(WhyNotThatPicture));

        return facts.Readable;
    }

    private static string? Tidy(string? path) =>
        string.IsNullOrWhiteSpace(path) ? null : path;
}
