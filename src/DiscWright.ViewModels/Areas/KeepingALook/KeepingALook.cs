using System.ComponentModel;

using DiscWright.Core;

namespace DiscWright.ViewModels.Areas;

/// <summary>
/// Everything a look reads from a disc and puts back on one, each through the
/// same door a choice made by hand goes through.
/// </summary>
/// <param name="Look">The menu's look as the window chose it.</param>
/// <param name="WearLook">A whole look put on at once.</param>
/// <param name="Design">How the menu was arranged, or nothing.</param>
/// <param name="TakeDesign">An arrangement put on, or taken off with nothing.</param>
/// <param name="Background">The background picture, or nothing.</param>
/// <param name="SetBackground">A background chosen, checked as one picked by hand is.</param>
/// <param name="Fit">How the background covers the menu.</param>
/// <param name="SetFit">The same, chosen.</param>
/// <param name="Colour">A colour instead of a picture, as typed, or empty.</param>
/// <param name="SetColour">The same, typed.</param>
/// <param name="FontFile">The font file the menu wears, or nothing.</param>
/// <param name="SetFontFile">A font file chosen, checked as one picked by hand is.</param>
/// <param name="InstalledFont">The installed font the menu wears, or nothing.</param>
/// <param name="InstalledFonts">Every font this computer has installed.</param>
/// <param name="Framing">How the background is framed, zoomed and moved.</param>
/// <param name="SetFraming">The same, put on, or back to the middle with nothing.</param>
/// <param name="Flipped">Which way the background picture is turned over.</param>
/// <param name="SetFlipped">The same, put on.</param>
public sealed record WhatALookTouches(
    Func<MenuLook?> Look,
    Action<MenuLook> WearLook,
    Func<MenuDesign?> Design,
    Action<MenuDesign?> TakeDesign,
    Func<string?> Background,
    Action<string?> SetBackground,
    Func<BackgroundFit> Fit,
    Action<BackgroundFit> SetFit,
    Func<string> Colour,
    Action<string> SetColour,
    Func<string?> FontFile,
    Action<string?> SetFontFile,
    Func<AnInstalledFont?> InstalledFont,
    Func<IReadOnlyList<AnInstalledFont>> InstalledFonts,
    Func<KeptPart?>? Framing = null,
    Action<KeptPart?>? SetFraming = null,
    Func<BackgroundFlip>? Flipped = null,
    Action<BackgroundFlip>? SetFlipped = null,
    Func<ALooksSounds>? Sounds = null,
    Action<ALooksSounds>? SetSounds = null);

/// <summary>
/// A menu's whole look kept as a file of its own, and a kept look put on this
/// disc: the background, the arrangement, the font and every choice of the
/// window, in one go.
/// </summary>
/// <remarks>
/// <para>
/// <strong>What it is for.</strong> The owner, 10 December 2026: a look is the
/// whole look, one file only DiscWright opens, with Keep this look... and Use
/// a look... rather than a file association for now. The arranging page's
/// "template" stays the arrangement alone.
/// </para>
/// <para>
/// <strong>What it owns.</strong> What the last keeping or using came to, and
/// the rule for what of a disc a look carries: not the heading, which is the
/// game's own words, and not the music or the sounds, though how loud they
/// play is the look's.
/// </para>
/// <para>
/// <strong>What it reads.</strong> The files, through
/// <see cref="ILooksAsFiles"/>, and the disc's look through
/// <see cref="WhatALookTouches"/>, which the window makes from the screen.
/// </para>
/// <para>
/// <strong>What it never does.</strong> It never sets a part of the screen
/// except through the door a choice by hand goes through, so a background or
/// a font from a stranger's look is checked exactly as a chosen one is. It
/// never changes anything when a file is refused.
/// </para>
/// <para>
/// Made by the window that shows its buttons, because the screen is never to
/// grow. The window hands it the screen's doors, as the screen hands every
/// other area what it needs.
/// </para>
/// </remarks>
public sealed class KeepingALook : INotifyPropertyChanged
{
    private readonly ILooksAsFiles _looks;
    private readonly string _whereLooksGo;
    private readonly WhatALookTouches _disc;
    private string? _whatHappened;

    /// <param name="looks">What reads and writes the files.</param>
    /// <param name="whereLooksGo">A folder of the app's own, where each look used is unpacked and stays for as long as a project may name it.</param>
    /// <param name="disc">What a look reads from the disc and puts back on it.</param>
    public KeepingALook(ILooksAsFiles looks, string whereLooksGo, WhatALookTouches disc)
    {
        _looks = looks;
        _whereLooksGo = whereLooksGo;
        _disc = disc;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>What the last keeping or using came to, or nothing.</summary>
    public string? WhatHappened
    {
        get => _whatHappened;
        private set
        {
            _whatHappened = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(WhatHappened)));
        }
    }

    /// <summary>The look this disc wears now, as a file would keep it.</summary>
    public AKeptLook TheLookNow()
    {
        AnInstalledFont? installed = _disc.InstalledFont();
        string? background = _disc.Background();

        return new AKeptLook(
            _disc.Look() is MenuLook look ? look with { Heading = null } : null,
            _disc.Design(),
            background,
            _disc.Fit(),
            background is null && _disc.Colour().Length > 0 ? _disc.Colour() : null,
            installed is null ? _disc.FontFile() : null,
            installed?.Name,
            _disc.Framing?.Invoke(),
            background is null ? BackgroundFlip.None : _disc.Flipped?.Invoke() ?? BackgroundFlip.None);
    }

    /// <summary>
    /// Whether another look put on would replace anything somebody chose. A
    /// menu that is as it comes has nothing to lose, and is not asked about.
    /// </summary>
    public bool WouldReplaceSomething =>
        TheLookNow() is var now
        && (now.Design is not null || now.Background is not null || now.BackgroundColour is not null
            || now.FontFile is not null || now.InstalledFont is not null || (now.Look ?? MenuLook.Plain) != MenuLook.Plain);

    /// <summary>Keeps the look in a file, and says so either way.</summary>
    public void Keep(string file)
    {
        Refusal? refused = _looks.Keep(TheLookNow(), file);

        WhatHappened = refused is null
            ? "Kept as " + APath.GetFileName(file) + "."
            : refused.Headline + ". " + refused.Because;
    }

    /// <summary>
    /// Puts the look a file holds on this disc, all of it, or none of it when
    /// the file is refused, and says which.
    /// </summary>
    public void Use(string file)
    {
        if (Opened(file) is AKeptLook look)
        {
            Wear(look, "Wearing the look from " + APath.GetFileName(file) + ".");
        }
    }

    /// <summary>
    /// Puts a look DiscWright comes with on this disc: all of it, or only its
    /// border, with the menu kept as it is inside it.
    /// </summary>
    /// <param name="file">The look written out as a file, which whoever holds the looks does.</param>
    /// <param name="called">What the look is called, for what is said of it.</param>
    /// <param name="onlyItsBorder">Whether the rest of the menu stays as it is.</param>
    /// <remarks>
    /// Through the door a look from a file goes through, so it is unpacked
    /// and checked as a stranger's is. Only its border: the border, the
    /// window cut to it and no window frame, and the small buttons where the
    /// border leaves them room. The panel goes where the border leaves it
    /// room too, in the colour it had, and the disc's message with it,
    /// unless somebody had placed it. The background, the font, the colours
    /// and everything arranged stay.
    /// </remarks>
    public void UseOneThatComesWithIt(string file, string called, bool onlyItsBorder = false)
    {
        if (Opened(file) is not AKeptLook look)
        {
            return;
        }

        if (!onlyItsBorder)
        {
            Wear(look, "Wearing " + called + ", a look that comes with DiscWright.");
            return;
        }

        MenuDesign theirs = look.Design ?? new MenuDesign();
        MenuDesign mine = _disc.Design() ?? new MenuDesign();

        _disc.WearLook((_disc.Look() ?? MenuLook.Plain) with { NoFrame = true });
        _disc.TakeDesign(mine with
        {
            Border = theirs.Border,
            Shaped = theirs.Shaped,
            Corner = RoomInTheBorder(mine, theirs).Corner,
            WindowButtons = theirs.WindowButtons,
            Panel = RoomInTheBorder(mine, theirs).Panel,

            // And with the panel, where the disc's message goes: the panel
            // the border leaves room for is too short to hold it under a
            // game with an update, a manual and extras. See the looks' own
            // test. Not when somebody placed either, or said it stays under
            // the buttons: then it is theirs.
            Line = RoomInTheBorder(mine, theirs).Line,

            // The games' screens too, when they are placed on their own.
            OnAGame = mine.OnAGame is MenuDesign games ? RoomInTheBorder(games, theirs) : null,
            OfGames = mine.OfGames is { } own ? [.. own.Select(one => one with { Places = RoomInTheBorder(one.Places, theirs) })] : null,
        });

        WhatHappened = "Wearing the border of " + called + ". The rest of the menu is as it was.";
    }

    // A screen's small buttons moved into the room a border leaves, and its
    // panel and message too where nobody placed them.
    private static MenuDesign RoomInTheBorder(MenuDesign mine, MenuDesign theirs) => mine with
    {
        Corner = theirs.Corner,
        Panel = mine.Panel ?? (theirs.Panel is DesignPanel placed
            ? new DesignPanel(placed.Left, placed.Top, placed.Width, placed.Height)
            : null),
        Line = mine.Line ?? (mine.Panel is null && mine.LineIn != MenuDesign.LineUnderTheButtons ? theirs.Line : null),
    };

    // The look a file holds, unpacked, or nothing with the reason said.
    private AKeptLook? Opened(string file)
    {
        string into = APath.Combine(_whereLooksGo, Guid.NewGuid().ToString("N")[..12]);

        switch (_looks.Use(file, into))
        {
            case Outcome<AKeptLook>.Ok ok:
                return ok.Value;

            case Outcome<AKeptLook>.No no:
                WhatHappened = no.Refusal.Headline + ". " + no.Refusal.Because;
                return null;

            default:
                return null;
        }
    }

    // Everything a look covers put on the disc, and what is said of it.
    private void Wear(AKeptLook look, string said)
    {
        // The heading this disc has stays its own, and so do its music and
        // its sounds. What it has none of, a file that brings one fills:
        // a menu made on the website lost its heading on the way in.
        string? heading = _disc.Look()?.Heading;
        MenuLook worn = (look.Look ?? MenuLook.Plain) with { Heading = heading ?? look.Look?.Heading };
        List<string> came = heading is null && worn.Heading is not null ? ["its heading"] : [];

        _disc.WearLook(worn);
        _disc.TakeDesign(look.Design);
        _disc.SetBackground(look.Background);
        _disc.SetColour(look.Background is null ? look.BackgroundColour ?? string.Empty : string.Empty);
        _disc.SetFit(look.Fit);

        // After the picture and how it fits: a picture put on starts in the
        // middle, and only a filled one can be framed at all.
        _disc.SetFraming?.Invoke(look.Kept);
        _disc.SetFlipped?.Invoke(look.Flipped);

        string? missing = null;

        if (look.FontFile is not null)
        {
            _disc.SetFontFile(look.FontFile);
        }
        else if (look.InstalledFont is string name)
        {
            AnInstalledFont? found = _disc.InstalledFonts()
                .FirstOrDefault(each => string.Equals(each.Name, name, StringComparison.OrdinalIgnoreCase));

            _disc.SetFontFile(found?.Path);
            missing = found is null ? name : null;
        }
        else
        {
            _disc.SetFontFile(null);
        }

        if (look.Sounds is ALooksSounds theirs && _disc.Sounds?.Invoke() is ALooksSounds mine)
        {
            _disc.SetSounds?.Invoke(new ALooksSounds(mine.Music ?? theirs.Music, mine.Moving ?? theirs.Moving, mine.Pressing ?? theirs.Pressing));

            if (mine.Music is null && theirs.Music is not null)
            {
                came.Add("its music");
            }

            if ((mine.Moving is null && theirs.Moving is not null) || (mine.Pressing is null && theirs.Pressing is not null))
            {
                came.Add("its sounds");
            }
        }

        WhatHappened = said
            + (came.Count == 0
                ? string.Empty
                : " " + char.ToUpperInvariant(came[0][0]) + came[0][1..]
                    + (came.Count == 3 ? ", " + came[1] : string.Empty) + (came.Count > 1 ? " and " + came[^1] : string.Empty) + " came with it.")
            + (missing is null
                ? string.Empty
                : " It wants the font " + missing + ", which this computer does not have, so the menu wears "
                    + MenuFonts.For(worn.Font).InWords + " instead.");
    }
}
