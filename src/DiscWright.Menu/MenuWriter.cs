using DiscWright.Core;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace DiscWright.Menu;

/// <summary>
/// Makes the two files the disc's menu is: the logic, and the shell that
/// carries this disc's own facts.
/// </summary>
/// <remarks>
/// <para>
/// It returns text and writes nothing. Whoever asked for it decides where it
/// goes, which is what keeps this testable without a disk and keeps a disc's
/// layout out of a file that is about wording and markup.
/// </para>
/// <para>
/// <c>menu.js</c> comes back untouched, exactly as it sits in the source tree.
/// That is the arrangement's whole value: the file the tests run under
/// <c>cscript</c> and the file that ends up on the disc are the same bytes.
/// </para>
/// </remarks>
public static class MenuWriter
{
    /// <summary>
    /// A placeholder left in a built menu is a disc that opens to nothing, and
    /// it cannot be fixed afterwards. This is what the test looks for.
    /// </summary>
    public const string PlaceholderPattern = "%%[A-Z_]+%%";

    private static readonly string Template = Resource("menu.hta.template");

    private static readonly string Script = Resource("menu.js");

    private static readonly string TheWayIn = Resource("start-here.hta");

    private static readonly byte[] TheOwnIcon = Bytes("menu.ico");

    private static readonly string TheArranging = Resource("editor.js");

    private static readonly string TheDesigning = Resource("design.js");

    private static readonly byte[] TheShaper = Bytes("shape.exe");

    /// <summary>The logic, identical on every disc.</summary>
    public static string MenuScript() => Script;

    /// <summary>
    /// DiscWright's own icon, for a disc that chose none.
    /// </summary>
    /// <remarks>
    /// Trimmed to the sizes a window actually shows, 16 up to 64. The full set
    /// is 363 KB and almost all of that is a 256 pixel frame that nothing on a
    /// disc will ever ask for.
    /// </remarks>
    public static byte[] TheIconToFallBackOn() => TheOwnIcon;

    /// <summary>
    /// What a preview is arranged with. Beside a preview somebody opened to
    /// arrange, and never on a disc: a disc's menu is not for changing.
    /// </summary>
    public static string TheScriptThatArranges() => TheArranging;

    /// <summary>
    /// The small program that cuts a menu's window to the outline of its
    /// border, for a design that asked. Its source is beside it, Shaper.cs.
    /// </summary>
    public static byte[] WhatShapesTheWindow() => TheShaper;

    /// <summary>
    /// Everything a page does with a design, in a file of its own. Beside a
    /// page only when its menu was arranged or is being: a disc nobody
    /// arranged does not carry it, and menu.js is the same without it.
    /// </summary>
    public static string TheScriptOfADesign() => TheDesigning;

    /// <summary>What that file is called, beside the menu.</summary>
    public const string TheScriptOfADesignIsCalled = "design.js";

    /// <summary>What the page a preview is arranged in is called, beside the menu.</summary>
    public const string ThePageThatArranges = "arrange.hta";

    /// <summary>
    /// The menu with its window's frame the other way, beside the page that
    /// arranges: the frame can be changed there, and the tag that takes it
    /// off is read before any script runs, so Try it opens this one.
    /// </summary>
    public const string TheMenuFramedTheOtherWay = "menu-other-frame.hta";

    /// <summary>
    /// The launcher that sits at the top of the disc, for when AutoRun is off.
    /// </summary>
    /// <remarks>
    /// Identical on every disc, and carries no facts about one: it finds the
    /// menu beside itself and starts it. Nothing to fill in means nothing that
    /// can be left unfilled.
    /// </remarks>
    public static string TheWayInWithoutAutorun() => TheWayIn;

    /// <summary>
    /// One add-on as the page carries it. Its parts are written only when it
    /// has them, so an add-on that is one file is written as it always was.
    /// </summary>
    /// <summary>
    /// What the menu needs to install a game without GOG's window, written
    /// only for a game that can be: every other game's line is as it was.
    /// </summary>
    /// <remarks>
    /// Figures of this program's own, never a project file's. See
    /// <see cref="AQuietInstall"/> for what each is and where it came from.
    /// </remarks>
    private static (string Name, string Value)[] InstalledQuietly(AQuietInstall? quietly) =>
        quietly is null
            ? []
            :
            [
                ("quiet", "1"),
                ("reads", JScript.Number(quietly.ReadsInHundredths)),
                ("bytes", JScript.Number(quietly.InstallerBytes)),
                .. quietly.InstalledBytes > 0 ? [("needs", JScript.Number(quietly.InstalledBytes))] : Array.Empty<(string, string)>(),
                .. quietly.Parts > 0 ? [("parts", JScript.Number(quietly.Parts))] : Array.Empty<(string, string)>(),
                .. quietly.FromAnotherShop ? [("other", "1")] : Array.Empty<(string, string)>(),
            ];

    // An add-on's parts are already told as where each one is, which a set
    // needs, so how many a quiet install wants is told as "bins".
    private static string AnAddOn(MenuAddOn addOn) =>
        JScript.Fields(
        [
            ("name", JScript.Literal(addOn.Name)),
            ("runs", JScript.Literal(addOn.Runs)),
            .. addOn.Parts is { Count: > 0 } parts ? [("parts", JScript.ListOf(parts))] : Array.Empty<(string, string)>(),
            .. addOn.Quietly is null
                ? []
                : new[]
                {
                    ("quiet", "1"),
                    ("reads", JScript.Number(addOn.Quietly.ReadsInHundredths)),
                    ("bytes", JScript.Number(addOn.Quietly.InstallerBytes)),
                    ("bins", JScript.Number(addOn.Quietly.Parts)),
                },

            .. addOn.IsFiles ? [("files", "1")] : Array.Empty<(string, string)>(),

            // Only a patch has steps, and only one whose file says how many.
            .. addOn.Quietly is { Steps: > 0 } patch ? [("steps", JScript.Number(patch.Steps))] : Array.Empty<(string, string)>(),
        ]);

    /// <summary>
    /// The shell, carrying this disc's own facts and nothing else generated.
    /// </summary>
    public static string MenuPage(MenuFacts facts)
    {
        StringBuilder data = new();
        data.Append("{\n");
        data.Append("    game: ").Append(JScript.Literal(facts.GameName)).Append(",\n");
        data.Append("    discNumber: ").Append(JScript.Number(facts.DiscNumber)).Append(",\n");
        data.Append("    discsInSet: ").Append(JScript.Number(facts.DiscsInSet)).Append(",\n");
        data.Append("    buttons: ").Append(JScript.ListOf(facts.Buttons)).Append(",\n");
        data.Append("    manual: ").Append(JScript.Literal(facts.Manual ?? string.Empty)).Append(",\n");
        data.Append("    extras: ").Append(JScript.Literal(facts.Extras ?? string.Empty)).Append(",\n");

        // What the menu plays behind itself, or nothing at all. The
        // picker that asks for it is called "What plays behind the menu",
        // and until this line existed the file was copied onto every disc
        // of every set and nothing ever played a note of it.
        data.Append("    music: ").Append(JScript.Literal(facts.Music ?? string.Empty)).Append(",\n");

        // Its sounds, for moving to a button and for pressing one, or nothing
        // for a silent menu: see CopyTheMenusSoundsStep.
        data.Append("    moveSound: ").Append(JScript.Literal(facts.MoveSound ?? string.Empty)).Append(",\n");
        data.Append("    pressSound: ").Append(JScript.Literal(facts.PressSound ?? string.Empty)).Append(",\n");

        // How loud each plays, out of the player's 100: figures this
        // program chose for the step somebody picked, never one a file
        // gave. discwright#98, 8 December 2026.
        data.Append("    musicVolume: ")
            .Append(MenuLoudnesses.For((facts.Look ?? MenuLook.Plain).MusicLoudness).ForMusic.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Append(",\n");
        data.Append("    soundsVolume: ")
            .Append(MenuLoudnesses.For((facts.Look ?? MenuLook.Plain).SoundsLoudness).ForSounds.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Append(",\n");
        data.Append("    icon: ").Append(JScript.Literal(facts.IconOnTheDisc)).Append(",\n");

        // A background that moves: its pictures beside the page, how long
        // each shows and how many times round, nought for for ever. Empty for
        // a still one. Only names and numbers this program wrote: see
        // MovingBackground.
        IReadOnlyList<string> pictures = facts.BackdropFile is not null ? facts.BackdropPictures ?? [] : [];
        data.Append("    backdropPictures: ").Append(JScript.ListOf(pictures)).Append(",\n");
        data.Append("    backdropTimes: [")
            .Append(string.Join(", ", (pictures.Count > 0 ? facts.BackdropTimes ?? [] : []).Select(JScript.Number)))
            .Append("],\n");
        data.Append("    backdropLoops: ").Append(JScript.Number(Math.Max(0, facts.BackdropLoops))).Append(",\n");

        // Only beside a page that arranges: the background written whole, and
        // how it is framed now, for the page and Try it to frame it live. A
        // disc's is cropped already and says nothing of it.
        if (facts.WholeBackdrop is TheBackgroundWhole whole && facts.BackdropFile is not null)
        {
            KeptPart kept = (facts.BackdropKept ?? KeptPart.TheMiddle).Tidied();

            data.Append("    backgroundWhole: ").Append(string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"{{ width: {whole.Width}, height: {whole.Height}, softPast: {whole.SoftPast:0.####}, across: {kept.Across:0.####}, down: {kept.Down:0.####}, zoom: {kept.Zoom:0.####}{(kept.Turned == 0 ? string.Empty : ", turned: " + kept.Turned)}, moves: {(pictures.Count > 0 ? "true" : "false")} }}"))
                .Append(",\n");
        }

        // Only to a page that arranges: the heading's size as the look gives
        // it, which the page shows until the heading has a size of its own.
        if (facts.Arranging && !facts.OnlyOneAtATime)
        {
            data.Append("    theLooksHeadingSize: ").Append(JScript.Number(TheSize(facts).HeadingPixels)).Append(",\n");
        }

        // So the script can refuse to start things that are not there. A
        // preview stages the menu and the artwork and nothing else.
        data.Append("    onADisc: ").Append(facts.OnlyOneAtATime ? "true" : "false").Append(",\n");

        // Whether the disc will carry a list to be checked against. A real
        // disc looks for the file itself; this is for a preview, which has
        // no disc to look at and still has to show the button where it
        // will sit.
        data.Append("    checksums: ").Append(facts.CarriesAChecksumList ? "true" : "false").Append(",\n");

        // The disc's own files, so that copying a game off the root does not
        // carry the menu and the autorun with it. Written from the one list
        // that decides what belongs to a disc rather than from a second copy
        // of it here, which would drift.
        //
        // THE ICON HAS TO BE ADDED TO IT, because that list cannot name it: an
        // icon is named after the disc it sits on, so there is no constant to
        // put into a list of constants. Without this the icon was the one thing
        // of the disc's own that a copy carried into somebody's game folder,
        // while "disc.ico" sat in the list naming a file no build has written
        // since the icon started being named after the disc. Found on a real
        // disc on 2026-11-05, in the same case that found the root copy.
        data.Append("    oursNotTheGame: ")
            .Append(JScript.ListOf(TheDiscsOwnNames(facts))).Append(",\n");

        // Where the list sits and which corner the small buttons take. Two
        // words each, written by this program alone, so nothing a project
        // file says can reach the page as anything else.
        MenuLook look = facts.Look ?? MenuLook.Plain;
        data.Append("    look: ").Append(JScript.Fields(
            ("listOn", JScript.Literal(look.ListOn == MenuSide.Left ? "left" : "right")),
            ("corner", JScript.Literal(look.CornerAtTheBottom ? "bottom" : "top")),
            ("discsOwn", JScript.Literal(look.TheDiscsOwnInAWord switch
            {
                "SmallButtons" => "small",
                "Manual" => "manual",
                "Extras" => "extras",
                _ => "list",
            })),
            ("openTheDisc", look.OpenTheDiscButton ? "true" : "false"),

            // Tidied here as well as where it is typed and read, because
            // this is the last place before the disc and costs nothing.
            ("heading", JScript.Literal(MenuLook.TidiedHeading(look.Heading) ?? string.Empty)),
            ("headingHidden", look.HeadingHidden ? "true" : "false"),

            // What the page does about having no frame: its own way out and
            // a way to be moved. The frame itself is taken off in the tag
            // at the top, which is read before any script runs.
            ("frame", JScript.Literal(look.NoFrame ? "none" : "window")),

            // A number of this program's own, never a project file's: the
            // tightest squeeze of a long word is a pixel under it.
            ("buttonSize", TheSize(facts).ButtonPixels.ToString(System.Globalization.CultureInfo.InvariantCulture)),

            // The same: how wide a button is, from the step chosen, for how
            // many letters a name keeps before it is cut.
            ("buttonWidth", MenuColumnWidths.For(look.ColumnWidth).ButtonPixels.ToString(System.Globalization.CultureInfo.InvariantCulture)),

            // The letters the games' names are written in, as one of this
            // program's own words, never a project file's. Last, after
            // everything the page was told before 2.3.0.
            ("names", JScript.Literal(MenuNamesChoices.For(look.Names).ForThePage)))).Append(",\n");

        // Where the parts sit when somebody arranged them. Not written at all
        // for a menu nobody arranged, so such a disc's page is the page it
        // always was. Tidied here too, the last place before the disc.
        if (facts.Design?.Tidied().OrNothingWhenPlain() is MenuDesign design)
        {
            data.Append("    design: ").Append(TheDesign(design)).Append(",\n");
        }

        // Only the page a preview is arranged in says so, and the page
        // believes it only when it is not on a disc.
        if (facts.Arranging && !facts.OnlyOneAtATime)
        {
            data.Append("    arranging: true,\n");

            // The colour chosen for the letters, so that Start again can put
            // back letters that would be lost on the menu's own dark panel.
            if (SolidColour.Tidied(facts.Look?.Ink) is string ink)
            {
                data.Append("    ink: ").Append(JScript.Literal(ink)).Append(",\n");
            }

            // The font the page is written in, nothing when it is a file of
            // somebody's own, and every one it can be changed to, each at
            // the sizes a disc is written in it at.
            MenuLook written = facts.Look ?? MenuLook.Plain;
            data.Append("    font: ").Append(JScript.Literal(facts.HasAFontOfItsOwn ? string.Empty : MenuFonts.For(written.Font).InWords)).Append(",\n");
            data.Append("    fonts: ").Append(JScript.ArrayOf(MenuFonts.All.Select(each =>
            {
                return JScript.Fields(
                    ("says", JScript.Literal(each.InWords)),
                    ("sizes", TheSizesOf(written with { Font = each.Which }, null)));
            }))).Append(",\n");

            if (facts.HasAFontOfItsOwn)
            {
                data.Append("    ownSizes: ").Append(TheSizesOf(written, facts.OwnFontsCapHeight)).Append(",\n");
            }

            // The rest of the look that can be changed there, in this
            // program's own words: see TheLookSaidOnThePage.
            data.Append("    menuLook: ")
                .Append(JScript.Fields([.. TheLookSaidOnThePage.InWords(written).Select(each => (each.Name, JScript.Literal(each.Word)))]))
                .Append(",\n");
            data.Append("    backgroundFits: ").Append(JScript.Literal(facts.BackdropFits.ToString())).Append(",\n");
        }
        data.Append("    games: ").Append(
            JScript.ArrayOf(facts.GamesOrTheOne.Select(game => JScript.Fields(
            [
                ("name", JScript.Literal(game.Name)),

                // What to look up, which the menu needs and nobody reads.
                ("match", JScript.Literal(game.MatchName ?? game.Name)),
                ("runs", JScript.Literal(game.Runs)),
                ("folder", JScript.Literal(game.Folder)),
                ("plays", JScript.Literal(game.Plays)),
                ("manual", JScript.Literal(game.Manual)),
                ("extras", JScript.Literal(game.Extras)),

                // What under the game's folder is not what installs it: its
                // own manual and extras, on a set several games share. The
                // menu works out which discs a game needs from everything
                // under its folder but these.
                ("apart", JScript.ListOf(game.Apart ?? [])),
                ("addOns", JScript.ArrayOf(game.AddOns.Select(AnAddOn))),

                // Only for one of several versions of a game, so every other
                // disc's page is as it was.
                .. game.Under is string under ? [("under", JScript.Literal(under))] : Array.Empty<(string, string)>(),
                .. InstalledQuietly(game.Quietly),
            ])))).Append('\n');
        data.Append('}');

        // The page somebody arranges has a frame whatever the menu will have:
        // it is a tool's window, moved and closed like one.
        bool arranging = facts.Arranging && !facts.OnlyOneAtATime;

        return Template
            // Asked for only by a page with a design to draw. Without the
            // line the page is the menu as it always was: see DESIGNED there.
            .Replace(
                "%%DESIGN%%",
                facts.Design is not null || arranging ? "<script language=\"JScript\" src=\"design.js\"></script>" : string.Empty,
                StringComparison.Ordinal)
            .Replace(
                "%%EDITOR%%",
                arranging ? "<script language=\"JScript\" src=\"editor.js\"></script>" : string.Empty,
                StringComparison.Ordinal)
            .Replace("%%TITLE%%", Markup(facts.GameName), StringComparison.Ordinal)
            .Replace("%%APPNAME%%", Markup(facts.ApplicationName), StringComparison.Ordinal)
            // The picture the menu is drawn on, the colour instead, or
            // nothing at all.
            //
            // Written as a rule rather than always present and sometimes
            // pointing at a missing file, because a background-image that
            // does not resolve leaves the panel floating on whatever the
            // browser decides, and the disc looks broken rather than plain.
            //
            // The colour goes through SolidColour on its way into a style
            // rule on the page, so nothing that is not exactly a colour can
            // ride a project file into the disc's own markup. The picture
            // wins when a file somebody edited carries both.
            .Replace(
                "%%BACKDROP%%",
                facts.BackdropFile is string picture
                    ? "background-image: url(\"" + picture + "\"); background-repeat: no-repeat;" + TheSharperOneOver(picture, facts.SharpBackdropFile)
                    : SolidColour.Tidied(facts.BackdropColour) is string colour
                        ? "background: " + colour + ";"
                        : string.Empty,
                StringComparison.Ordinal)
            // One of six lines this program wrote, chosen by name. Never
            // text from a project file: it lands inside the page's style.
            // The disc's own font first when it carries one, under a name
            // no machine has, and after it the face from the list for a
            // machine that cannot load it. Both are words this program
            // wrote: the file's own name never reaches the page.
            .Replace(
                "%%FONT%%",
                (facts.HasAFontOfItsOwn ? "\"" + AFontForTheMenu.FamilyOnThePage + "\", " : string.Empty)
                    + MenuFonts.For((facts.Look ?? MenuLook.Plain).Font).AsThePageAsksForIt,
                StringComparison.Ordinal)
            .Replace(
                "%%OWNFONT%%",
                facts.HasAFontOfItsOwn
                    ? "@font-face { font-family: \"" + AFontForTheMenu.FamilyOnThePage + "\"; src: url(\""
                        + AFontForTheMenu.FileName + "\") format(\"woff\"); }"
                    : string.Empty,
                StringComparison.Ordinal)
            // The window's title bar and its edge, which only the tag at
            // the top of the page can take off: mshta reads it once, before
            // the page has a script to ask.
            .Replace("%%CAPTION%%", (facts.Look ?? MenuLook.Plain).NoFrame && !arranging ? "no" : "yes", StringComparison.Ordinal)
            // And only the arranging page's edge can be taken hold of: a
            // menu is the size it is drawn at.
            .Replace("%%BORDER%%", arranging ? "thick" : (facts.Look ?? MenuLook.Plain).NoFrame ? "none" : "thin", StringComparison.Ordinal)
            .Replace("%%MAXIMIZE%%", arranging ? "yes" : "no", StringComparison.Ordinal)
            // What the heading and the buttons are written in. Tidied here
            // as well, the last place before the disc, so only ever six hex
            // figures reach the page's style.
            .Replace(
                "%%INK%%",
                SolidColour.Tidied((facts.Look ?? MenuLook.Plain).Ink) ?? MenuLook.TheHeadingsOwnInk,
                StringComparison.Ordinal)
            .Replace(
                "%%BUTTONINK%%",
                SolidColour.Tidied((facts.Look ?? MenuLook.Plain).Ink) ?? MenuLook.TheButtonsOwnInk,
                StringComparison.Ordinal)
            // "Pick a game" and the other small lines: the colour chosen, or
            // the heading's own, a little dimmer. See MenuLook.TheHintsStyle.
            .Replace("%%HINTINK%%", MenuLook.TheHintsStyle((facts.Look ?? MenuLook.Plain).Ink), StringComparison.Ordinal)
            // What the disc says while it works, readable over any picture.
            .Replace("%%MESSAGEINK%%", MenuLook.TheMessagesStyle((facts.Look ?? MenuLook.Plain).Ink), StringComparison.Ordinal)
            // And the menu's notes, as the small lines are. See MenuLook.TheNotesStyle.
            .Replace("%%NOTEINK%%", MenuLook.TheNotesStyle((facts.Look ?? MenuLook.Plain).Ink), StringComparison.Ordinal)
            // The size of the heading and the buttons, as numbers this
            // program chose from four, so nothing a file says is written
            // into the page's style.
            .Replace("%%HEADSIZE%%", Pixels(TheSize(facts).HeadingPixels), StringComparison.Ordinal)
            .Replace("%%HEADLINE%%", Pixels(TheSize(facts).HeadingLinePixels), StringComparison.Ordinal)
            .Replace("%%BUTTONSIZE%%", Pixels(TheSize(facts).ButtonPixels), StringComparison.Ordinal)
            // The column's width, one of four this program chose.
            .Replace(
                "%%PANELWIDTH%%",
                Pixels(MenuColumnWidths.For((facts.Look ?? MenuLook.Plain).ColumnWidth).Pixels),
                StringComparison.Ordinal)
            // The small buttons' corners and what is behind them, each one
            // of a few this program wrote out.
            .Replace(
                "%%CORNERRADIUS%%",
                MenuButtonShapes.For((facts.Look ?? MenuLook.Plain).ButtonShape).CornerRadius,
                StringComparison.Ordinal)
            .Replace(
                "%%WINDOWRADIUS%%",
                MenuButtonShapes.For((facts.Look ?? MenuLook.Plain).ButtonShape).WindowButtonRadius,
                StringComparison.Ordinal)
            .Replace(
                "%%BUTTONBACKING%%",
                MenuButtonBackings.For((facts.Look ?? MenuLook.Plain).ButtonBacking).AsTheStyleHasIt,
                StringComparison.Ordinal)
            .Replace("%%SINGLE%%", facts.OnlyOneAtATime ? "yes" : "no", StringComparison.Ordinal)
            .Replace("%%ICON%%", Markup(facts.Icon), StringComparison.Ordinal)
            .Replace("%%PRIMARY%%", Markup(facts.PrimaryButton), StringComparison.Ordinal)
            .Replace("%%DATA%%", data.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    /// A design as the page carries it: numbers, a few words, colours and the
    /// names of files, each written by this program from a design it tidied.
    /// </summary>
    private static string TheDesign(MenuDesign design, string? game = null)
    {
        List<(string Name, string Value)> parts = [];

        // Whose screen it is, for one laid out for a game alone.
        if (game is not null)
        {
            parts.Add(("game", JScript.Literal(game)));
        }

        if (design.Border is string border)
        {
            parts.Add(("border", JScript.Literal(border)));
        }

        if (design.Video is string video)
        {
            parts.Add(("video", JScript.Literal(video)));
        }

        if (design.Shaped)
        {
            parts.Add(("shaped", "true"));
        }

        parts.AddRange(TheRows(DesignRows.OfTheMenu, design));

        if (design.Panel is DesignPanel panel)
        {
            parts.Add(("panel", JScript.Fields(
            [
                ("left", JScript.Number(panel.Left)),
                ("top", JScript.Number(panel.Top)),
                ("width", JScript.Number(panel.Width)),
                ("height", JScript.Number(panel.Height)),
                ("colour", JScript.Literal(panel.Colour)),
                ("opacity", JScript.Number(panel.Opacity)),

                // Only of a panel that fades, so any other is written as it was.
                .. panel.FadeTo is string side
                    ? [("fadeTo", JScript.Literal(side)), ("fadeOver", JScript.Number(panel.FadeOver))]
                    : Array.Empty<(string, string)>(),
            ])));
        }

        if (design.HeadingAlign != DesignAlign.Left)
        {
            parts.Add(("headingAlign", JScript.Literal(MenuDesign.InAWord(design.HeadingAlign))));
        }

        if (design.HeadingSize > 0)
        {
            parts.Add(("headingSize", JScript.Number(design.HeadingSize)));
        }

        if (design.WordsOrNone.Count > 0)
        {
            parts.Add(("words", JScript.Fields([.. MenuDesign.WordsAMenuSays
                .Where(design.WordsOrNone.ContainsKey)
                .Select(own => (JScript.Literal(own), JScript.Literal(design.WordsOrNone[own])))])));
        }

        if (design.Buttons is DesignButtons buttons)
        {
            List<(string Name, string Value)> fields =
            [
                ("height", JScript.Number(buttons.Height)),
                ("gap", JScript.Number(buttons.Gap)),
                ("align", JScript.Literal(MenuDesign.InAWord(buttons.Align))),
                ("picture", JScript.Literal(buttons.Picture ?? string.Empty)),
                ("pictureLit", JScript.Literal(buttons.PictureLit ?? string.Empty)),
                ("colour", JScript.Literal(buttons.Colour)),
                ("opacity", JScript.Number(buttons.Opacity)),
                ("edge", JScript.Literal(buttons.Edge ?? "none")),
            ];

            // The games' letters, the lit ring and how thick it is, only when
            // a design said, so a disc that never did is written as it was.
            // #485 kept them in the design and left them off every disc.
            fields.AddRange(TheRows(DesignRows.OfTheButtons, buttons));

            parts.Add(("buttons", JScript.Fields([.. fields])));
        }

        if (design.SmallButtons is DesignSmallButtons small)
        {
            parts.Add(("smallButtons", ColoursOfItsOwn(small)));
        }

        if (design.GamesButtons is DesignSmallButtons games)
        {
            parts.Add(("gamesButtons", ColoursOfItsOwn(games)));
        }

        if (design.Corner is DesignCorner corner)
        {
            parts.Add(("corner", JScript.Fields(
                ("left", JScript.Number(corner.Left)),
                ("top", JScript.Number(corner.Top)),
                ("column", corner.Column ? "true" : "false"))));
        }

        if (design.WindowButtons is DesignPlace windowButtons)
        {
            parts.Add(("windowButtons", JScript.Fields(
                ("left", JScript.Number(windowButtons.Left)),
                ("top", JScript.Number(windowButtons.Top)))));
        }

        // What a picture wears besides its place only when it wears it, as
        // the design's own file has it: a disc nobody turned a picture on
        // is written as it always was.
        parts.Add(("pictures", ThePictures(design)));

        if (design.Icons is DesignIcons icons)
        {
            parts.Add(("icons", JScript.Fields([.. icons.ByName
                .Where(each => each.Icon is not null)
                .Select(each => (each.Name, AnIcon(each.Icon!)))])));
        }

        if (design.Heading is DesignHeading heading)
        {
            parts.Add(("heading", JScript.Fields(
                ("left", JScript.Number(heading.Left)),
                ("top", JScript.Number(heading.Top)),
                ("width", JScript.Number(heading.Width)))));
        }

        if (design.Actions is DesignActions actions)
        {
            parts.Add(("actions", JScript.Fields(
                ("left", JScript.Number(actions.Left)),
                ("top", JScript.Number(actions.Top)),
                ("width", JScript.Number(actions.Width)),
                ("row", actions.Row ? "true" : "false"))));
        }

        if (design.Exit is DesignExit exit)
        {
            parts.Add(("exit", JScript.Fields(
                ("left", JScript.Number(exit.Left)),
                ("top", JScript.Number(exit.Top)),
                ("width", JScript.Number(exit.Width)))));
        }

        if (design.Line is DesignLine line)
        {
            parts.Add(("line", JScript.Fields(
                ("left", JScript.Number(line.Left)),
                ("top", JScript.Number(line.Top)),
                ("width", JScript.Number(line.Width)))));
        }
        else if (design.LineIn is MenuDesign.LineInItsCorner or MenuDesign.LineUnderTheButtons)
        {
            // One of two words this program holds, never a file's own text.
            parts.Add(("lineIn", JScript.Literal(design.LineIn)));
        }

        if (design.List is DesignList list)
        {
            parts.Add(("list", JScript.Fields(
                ("left", JScript.Number(list.Left)),
                ("top", JScript.Number(list.Top)),
                ("width", JScript.Number(list.Width)),
                ("height", JScript.Number(list.Height)))));
        }

        if (design.ListOfAGame is DesignList ofAGame)
        {
            parts.Add(("listOfAGame", JScript.Fields(
                ("left", JScript.Number(ofAGame.Left)),
                ("top", JScript.Number(ofAGame.Top)),
                ("width", JScript.Number(ofAGame.Width)),
                ("height", JScript.Number(ofAGame.Height)))));
        }

        if (design.Bar is DesignBar bar)
        {
            parts.Add(("bar", JScript.Fields(
            [
                ("left", JScript.Number(bar.Left)),
                ("top", JScript.Number(bar.Top)),
                ("height", JScript.Number(bar.Height)),
                ("width", JScript.Number(bar.Width)),
                ("track", JScript.Literal(bar.Track)),
                ("face", JScript.Literal(bar.Face)),
                .. bar.Round ? [("round", "true")] : Array.Empty<(string, string)>(),
                .. TheRows(DesignRows.OfTheBar, bar),
            ])));
        }

        if (design.Progress is DesignProgress progress)
        {
            parts.Add(("progress", JScript.Fields(
            [
                ("fill", JScript.Literal(progress.Fill)),
                ("track", JScript.Literal(progress.Track)),
                ("height", JScript.Number(progress.Height)),
                .. progress.Round ? [("round", "true")] : Array.Empty<(string, string)>(),
            ])));
        }

        if (design.OnAGame is MenuDesign onAGame)
        {
            parts.Add(("onAGame", TheDesign(onAGame)));
        }

        if (design.OfGames is { Count: > 0 } ofGames)
        {
            parts.Add(("ofGames", JScript.ArrayOf(ofGames.Select(own => TheDesign(own.Places, own.Game)))));
        }

        // Only a page that arranges has any: AsADiscCarriesIt leaves them out.
        if (design.Groups is { Count: > 0 } groups)
        {
            parts.Add(("groups", JScript.ArrayOf(groups.Select(JScript.Literal))));
        }

        return JScript.Fields([.. parts]);
    }

    /// <summary>The pictures placed about the menu, as the page carries them.</summary>
    private static string ThePictures(MenuDesign design) =>
        JScript.ArrayOf(design.PicturesOrNone.Select(picture => JScript.Fields(
        [
            ("file", JScript.Literal(picture.File)),
            ("left", JScript.Number(picture.Left)),
            ("top", JScript.Number(picture.Top)),
            ("width", JScript.Number(picture.Width)),
            ("height", JScript.Number(picture.Height)),
            .. TheRows(DesignRows.OfAPicture, picture),
            .. picture.ShownOnTidied is string shownOn ? [("shownOn", JScript.Literal(shownOn))] : Array.Empty<(string, string)>(),
            .. picture.GameTidied is string game ? [("game", JScript.Literal(game))] : Array.Empty<(string, string)>(),
        ])));

    /// <summary>What a part's own colours say, and only what they say.</summary>
    private static string ColoursOfItsOwn(DesignSmallButtons own) => JScript.Fields(
    [
        .. new[] { ("colour", own.Colour), ("edge", own.Edge), ("words", own.Words) }
            .Where(each => each.Item2 is not null)
            .Select(each => (each.Item1, JScript.Literal(each.Item2!))),
        .. own.Opacity is int share ? [("opacity", JScript.Number(share))] : Array.Empty<(string, string)>(),
    ]);

    /// <summary>The settings that are one row, each only when it says something, so any other disc is written as it was.</summary>
    private static IEnumerable<(string Name, string Value)> TheRows<T>(IEnumerable<DesignRow<T>> rows, T of) =>
        rows.Where(row => row.Says(of)).Select(row => (row.Name, row.Of(of) switch
        {
            int number => JScript.Number(number),
            string colour => JScript.Literal(colour),
            _ => "true",
        }));

    /// <summary>One small button as the page carries it: a place only when it has one of its own.</summary>
    private static string AnIcon(DesignIcon icon)
    {
        List<(string Name, string Value)> parts = [];

        if (icon.Picture is string picture)
        {
            parts.Add(("picture", JScript.Literal(picture)));
            parts.Add(("pictureLit", JScript.Literal(icon.PictureLit ?? string.Empty)));
            parts.Add(("pictureOff", JScript.Literal(icon.PictureOff ?? string.Empty)));
            parts.Add(("size", JScript.Number(icon.Size)));
        }

        if (icon.Place is DesignPlace place)
        {
            parts.Add(("left", JScript.Number(place.Left)));
            parts.Add(("top", JScript.Number(place.Top)));
        }

        return JScript.Fields([.. parts]);
    }

    /// <summary>
    /// Everything at the root of this disc that belongs to the disc rather than
    /// to the game on it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The constant names, plus this disc's own icon, which is not one of them
    /// because it is named after the disc.
    /// </para>
    /// <para>
    /// <strong>An icon beside the menu rather than at the root adds nothing.</strong>
    /// That is the fallback icon, written into the menu's own folder, and the
    /// folder is named in the list already. Only a bare name is a name at the
    /// root, which is the only place this question is asked.
    /// </para>
    /// </remarks>
    /// <para>
    /// <strong>And every other disc's icon of the set.</strong> A set's file
    /// lists every disc's files and is read once, from the first disc that
    /// goes in, so disc 2's icon was the one row of a disc's own that this
    /// disc could not recognise, and it was copied in beside the game. Found
    /// by the owner on 2026-11-10, HOLLOWKNIGHT2.ico in the folder his set was
    /// put back together in.
    /// </para>
    private static IEnumerable<string> TheDiscsOwnNames(MenuFacts facts) =>
    [
        .. ReservedDiscNames.All,
        .. new[] { facts.IconOnTheDisc }
            .Concat(facts.IconsOfTheSet ?? [])
            .Where(icon => icon.Length > 0 && !icon.Contains('/', StringComparison.Ordinal))
            .Distinct(StringComparer.OrdinalIgnoreCase)
    ];
    /// <summary>
    /// For text that lands in markup rather than in script: a title, a caption,
    /// the words on a button.
    /// </summary>
    /// <remarks>
    /// Anything past plain ASCII is written as a numbered character reference,
    /// for the reason <see cref="JScript.Literal"/> gives: the menu has no
    /// charset, so mshta reads its bytes in the machine's ANSI codepage, and a
    /// name with an accent or a trademark sign in it came out as the bytes of
    /// its UTF-8 read one by one. By character rather than by UTF-16 unit, so
    /// a character outside the first plane is one reference and not two
    /// halves of one, which markup does not accept.
    /// </remarks>
    // A font at each of the text sizes: the heading's and the buttons'.
    private static string TheSizesOf(MenuLook look, double? ownFontsCapHeight) =>
        JScript.Fields([.. MenuTextSizes.All.Select(each =>
        {
            AMenuTextSize size = MenuTextSizes.ForTheLetters(look with { TextSize = each.Which }, ownFontsCapHeight);

            return (each.Which.ToString(), "[" + JScript.Number(size.HeadingPixels) + ", " + JScript.Number(size.ButtonPixels) + "]");
        })]);

    private static AMenuTextSize TheSize(MenuFacts facts) =>
        MenuTextSizes.ForTheLetters(facts.Look ?? MenuLook.Plain, facts.HasAFontOfItsOwn ? facts.OwnFontsCapHeight : null);

    /// <summary>
    /// The sharper background drawn over the small one, or nothing without
    /// one: see <see cref="TheBackgroundSharp"/>.
    /// </summary>
    /// <remarks>
    /// A second rule naming both pictures, so an engine too old to size a
    /// picture, which takes neither line, keeps the first rule and the small
    /// one; and every other engine shows the small one until this has loaded.
    /// </remarks>
    private static string TheSharperOneOver(string small, string? sharp) =>
        sharp is null
            ? string.Empty
            : " background-image: url(\"" + sharp + "\"), url(\"" + small + "\"); background-size: 760px 480px;";

    private static string Pixels(int how) => how.ToString(System.Globalization.CultureInfo.InvariantCulture) + "px";

    private static string Markup(string value)
    {
        StringBuilder safe = new(value.Length);

        foreach (Rune character in value.EnumerateRunes())
        {
            switch (character.Value)
            {
                case '&':
                    safe.Append("&amp;");
                    break;

                case '<':
                    safe.Append("&lt;");
                    break;

                case '>':
                    safe.Append("&gt;");
                    break;

                case '"':
                    safe.Append("&quot;");
                    break;

                case > 0x7E:
                    safe.Append(CultureInfo.InvariantCulture, $"&#{character.Value};");
                    break;

                default:
                    safe.Append(character.ToString());
                    break;
            }
        }

        return safe.ToString();
    }

    /// <summary>
    /// An embedded file that is not text.
    /// </summary>
    private static byte[] Bytes(string name)
    {
        Assembly assembly = typeof(MenuWriter).Assembly;
        string full = "DiscWright.Menu." + name;

        using Stream? stream = assembly.GetManifestResourceStream(full)
            ?? throw new InvalidOperationException(
                $"{full} is not an embedded resource. Found: "
                + string.Join(", ", assembly.GetManifestResourceNames()));

        using MemoryStream all = new();
        stream.CopyTo(all);

        return all.ToArray();
    }

    private static string Resource(string name)
    {
        Assembly assembly = typeof(MenuWriter).Assembly;
        string full = "DiscWright.Menu." + name;

        using Stream? stream = assembly.GetManifestResourceStream(full)
            ?? throw new InvalidOperationException(
                $"{full} is not an embedded resource. Found: "
                + string.Join(", ", assembly.GetManifestResourceNames()));

        using StreamReader reader = new(stream, new UTF8Encoding(false));

        return reader.ReadToEnd();
    }
}

/// <summary>
/// What one disc's menu needs to know about itself.
/// </summary>
/// <param name="GameName">As it will be shown, already decided by the recogniser.</param>
/// <param name="ApplicationName">
/// What Windows uses to tell one running menu from another.
/// </param>
/// <param name="DiscNumber">From one.</param>
/// <param name="DiscsInSet">One for a disc on its own.</param>
/// <param name="PrimaryButton">The one thing to do next, and the only coloured button.</param>
/// <param name="Buttons">Every button, in the order they appear.</param>
/// <param name="Games">
/// Every game on the disc, in order. One name for the ordinary disc and several
/// for a compilation. The chooser that lets somebody pick between them is still
/// to be written; the names are carried so the disc already holds what it needs
/// when it is.
/// </param>
/// <param name="OnlyOneAtATime">
/// <para>Whether a second copy of this menu refocuses the first instead of opening.</para>
/// <para>
/// True for a disc, false for a preview. In v1 every preview of every disc
/// shared one application name with singleinstance on, so previewing a second
/// disc silently refocused the first one's stale window and the new menu was
/// never built. Measured: with it on, only the first background loaded.
/// </para>
/// </param>
/// <param name="Icon">
/// The icon the menu window wears, relative to the menu itself. The disc's own
/// when one was chosen, and DiscWright's otherwise, because the alternative is
/// the blank default and a menu that looks like nobody finished it.
/// </param>
/// <param name="BackdropFile">
/// The picture the menu is drawn on, named relative to the page, or nothing
/// when there is none. It sits beside menu.hta, so it is a bare file name.
///
/// Until this existed the background was copied onto every disc and the page
/// never referred to it, so a picture somebody chose was written, carried and
/// never once shown.
/// </param>
/// <param name="IconOnTheDisc">
/// The same icon, written from the root of the disc with forward slashes, for
/// the script to turn into a path. An HTA's icon attribute does not resolve a
/// relative one, so the attribute alone leaves the window wearing Windows'
/// default.
/// </param>
/// <param name="IconsOfTheSet">
/// Every disc of the set's own icon name, when the set has one, so a copy off
/// any disc leaves all of them behind.
/// </param>
/// <param name="Manual">Where the manual is on the disc, or nothing.</param>
/// <param name="Extras">Where the extras folder is, or nothing.</param>
/// <param name="Look">How the menu is laid out, or nothing for the menu as it comes.</param>
/// <param name="Design">
/// Where the menu's parts sit when somebody arranged them, with every file
/// named as the page will ask for it, or nothing for the menu as it comes.
/// </param>
/// <param name="SharpBackdropFile">
/// The background with more of the picture in it, for a menu drawn bigger, or
/// nothing when there is no more: see <see cref="TheBackgroundSharp"/>.
/// </param>
/// <param name="Arranging">
/// Whether this page is the one a preview is arranged in. Never on a disc.
/// </param>
/// <param name="CarriesAChecksumList">
/// Whether the disc is being made with a checksum list, which is what the
/// check button checks against.
/// </param>
public sealed record MenuFacts(
    string GameName,
    string ApplicationName,
    int DiscNumber,
    int DiscsInSet,
    string PrimaryButton,
    IReadOnlyList<string> Buttons,
    bool OnlyOneAtATime,
    IReadOnlyList<MenuGame>? Games = null,
    string? BackdropFile = null,
    string Icon = "menu.ico",
    string IconOnTheDisc = "AUTORUN/menu.ico",
    string? Manual = null,
    string? Extras = null,
    string? Music = null,
    string? BackdropColour = null,
    IReadOnlyList<string>? IconsOfTheSet = null,
    MenuLook? Look = null,
    bool CarriesAChecksumList = false,
    bool HasAFontOfItsOwn = false,
    double? OwnFontsCapHeight = null,
    string? MoveSound = null,
    string? PressSound = null,
    IReadOnlyList<string>? BackdropPictures = null,
    IReadOnlyList<int>? BackdropTimes = null,
    int BackdropLoops = 0,
    MenuDesign? Design = null,
    bool Arranging = false,
    TheBackgroundWhole? WholeBackdrop = null,
    KeptPart? BackdropKept = null,
    string? SharpBackdropFile = null,
    BackgroundFit BackdropFits = BackgroundFit.Fill)
{
    /// <summary>The games, or one standing for the disc when none were given.</summary>
    public IReadOnlyList<MenuGame> GamesOrTheOne => Games ?? [new MenuGame(GameName, string.Empty, string.Empty)];
}

/// <summary>One game, as its own disc's menu sees it.</summary>
/// <param name="Name">What the chooser shows, and what the game's screen is titled.</param>
/// <param name="Runs">
/// What the Install button runs, relative to the root of the disc, or empty for
/// a game with nothing to install. Empty is not a failure: the menu offers to
/// copy the folder and play it from there instead, because a game run off a
/// read only disc cannot save.
/// </param>
/// <param name="Folder">
/// Where the game's files sit on the disc, or empty when the game has the disc
/// to itself and its files are at the root.
/// </param>
/// <param name="Given">
/// What goes under this game, in the order it should be offered. Dead on the
/// menu until the game itself is installed.
/// </param>
/// <param name="MatchName">
/// The name the game is registered under, which is not always the name on the
/// disc. A folder can be renamed and a project can be given a name somebody
/// typed; what GOG wrote in the registry stays as it was, and that is what the
/// menu has to ask about.
/// </param>
/// <param name="Plays">
/// What starts the game once it has been copied, relative to the game's own
/// folder, or empty when the disc does not know. Only ever set when there was
/// exactly one candidate: guessing which of six executables starts a game is
/// how somebody ends up running an uninstaller.
/// </param>
/// <param name="Manual">
/// What the game's own Manual button opens, from the root of the disc: its
/// one manual, or the folder holding several. Empty when it has none, and then
/// its screen offers the disc's.
/// </param>
/// <param name="Extras">
/// The folder of the game's own extras, from the root of the disc, or empty.
/// </param>
public sealed record MenuGame(
    string Name,
    string Runs,
    string Folder,
    IReadOnlyList<MenuAddOn>? Given = null,
    string? MatchName = null,
    string Plays = "",
    string Manual = "",
    string Extras = "",
    IReadOnlyList<string>? Apart = null,
    AQuietInstall? Quietly = null)
{
    /// <summary>Its add-ons, or none.</summary>
    public IReadOnlyList<MenuAddOn> AddOns => Given ?? [];

    /// <summary>The words of the main menu's button it shares with other versions of the game, or nothing.</summary>
    public string? Under { get; init; }
}

/// <summary>One add-on, as the menu sees it.</summary>
/// <param name="Name">What the button says.</param>
/// <param name="Runs">What it runs, relative to the root of the disc.</param>
/// <param name="Parts">
/// The files beside it that it cannot run without, the way a GOG installer
/// has its -1.bin, as paths on the disc. On a set they may be on another disc
/// than the installer, and the menu has to know before it starts one.
/// </param>
/// <param name="Quietly">
/// What the menu needs to install it without a window of GOG's, or nothing
/// when its button opens the add-on's own installer.
/// </param>
public sealed record MenuAddOn(string Name, string Runs, IReadOnlyList<string>? Parts = null, AQuietInstall? Quietly = null)
{
    /// <summary>
    /// Whether it is a patch made of files: <see cref="Runs"/> is the folder
    /// they are in, and they are copied over the game.
    /// </summary>
    public bool IsFiles { get; init; }
}
