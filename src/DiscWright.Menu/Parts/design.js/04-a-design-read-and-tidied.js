// The design a disc was given, tidied, or null when it has none. anywhere is
// true only while somebody is arranging it: see aFileOfTheDesign.
function theDesignOf(disc, anywhere) {
    var given = disc ? disc.design : null;
    var design, panel, buttons, at, picture, box, file, high, became = [], groups;

    if (!given || typeof given !== "object") {
        return null;
    }

    design = {
        border: aFileOfTheDesign(given.border, anywhere),
        video: aVideoOfTheDesign(given.video, anywhere),
        shaped: given.shaped === true,
        panel: null,
        headingAlign: oneWordOf(given.headingAlign, ["left", "center", "right"]),
        headingSize: theHeadingSizeOf(given.headingSize),
        words: theWordsOfTheButtons(given.words),
        buttons: null,
        corner: null,
        windowButtons: null,
        icons: theIconsOfTheDesign(given.icons, anywhere),
        heading: null,
        actions: null,
        exit: null,
        list: null,
        pictures: []
    };

    withEveryRow(theRowsOfADesign(), design, given);

    // The menu's heading as typed on the page that arranges, only there and
    // only where it was said. It is the window's, not the design's: the page
    // hands it to the window, which keeps it with the menu's other words, and
    // a design read anywhere else passes over it. See putTheWordsOn.
    if (typeof given.menuHeading === "string") {
        design.menuHeading = aHeadingAsTyped(given.menuHeading);
    }

    // The colour of the letters, the window's as well, and only from the page
    // that arranges: see theRulesOfLettersPutBack.
    if (typeof given.menuInk === "string") {
        design.menuInk = aColourOrNothing(given.menuInk);
    }

    // The font, the window's as well, and only from the page that arranges:
    // see theRulesOfTheFont.
    if (theFontOf(given.menuFont)) {
        design.menuFont = theFontOf(given.menuFont);
    }

    // The rest of the look chosen there, the window's as well: see theLookOf.
    if (theLookOf(given.menuLook)) {
        design.menuLook = theLookOf(given.menuLook);
    }

    // Whether the menu's window has a frame, the window's as well, and only
    // from the page that arranges: see edTheFrameFollows.
    if (given.menuFrame === "none" || given.menuFrame === "window") {
        design.menuFrame = given.menuFrame;
    }

    // How the background is framed, only where it was said: see
    // theBackgroundKeptOf.
    if (given.backgroundKept) {
        design.backgroundKept = theBackgroundKeptOf(given.backgroundKept);
    }

    // The heading out of the panel, somewhere of its own. Its height is
    // its words'; only where it starts and how wide it may run are kept.
    if (given.heading && typeof given.heading === "object") {
        box = aNumberWithin(given.heading.width, 80, STAGE_WIDE, 240);
        design.heading = {
            left: aNumberWithin(given.heading.left, 0, STAGE_WIDE - box, 0),
            top: aNumberWithin(given.heading.top, 0, STAGE_HIGH - 20, 0),
            width: box
        };
    }

    // What sits under the list on every screen, Manual, Extras, Back and
    // Exit, out of the panel and in a box of their own: down it, or along
    // it. In a row the width is each button's.
    if (given.actions && typeof given.actions === "object") {
        box = aNumberWithin(given.actions.width, 60, 400, 200);
        design.actions = {
            left: aNumberWithin(given.actions.left, 0, STAGE_WIDE - box, 0),
            top: aNumberWithin(given.actions.top, 0, STAGE_HIGH - 30, 0),
            width: box,
            row: given.actions.row === true
        };
    }

    // Exit alone, away from the other three. It is the one of them that is
    // on every screen, so it is the one that can have a single place.
    if (given.exit && typeof given.exit === "object") {
        box = aNumberWithin(given.exit.width, 60, 400, 200);
        design.exit = {
            left: aNumberWithin(given.exit.left, 0, STAGE_WIDE - box, 0),
            top: aNumberWithin(given.exit.top, 0, STAGE_HIGH - 30, 0),
            width: box
        };
    }

    // The line the disc talks on, out from under the buttons: how far its
    // check has got and what it found, and on a set which disc it wants.
    // Under the buttons it lay over whatever somebody had put down there,
    // and nothing showed it would until a disc was checked (xniwo,
    // 12 December 2026). Room for two lines of it above the menu's foot.
    if (given.line && typeof given.line === "object") {
        box = aNumberWithin(given.line.width, 120, STAGE_WIDE, 260);
        design.line = {
            left: aNumberWithin(given.line.left, 0, STAGE_WIDE - box, 0),
            top: aNumberWithin(given.line.top, 0, STAGE_HIGH - 32, 0),
            width: box
        };
    }

    // The list out of the panel, in a box of its own: the games under "Pick
    // a game" on the main menu, and on a game's own screen Install or Play
    // with its add-ons under them. How wide its buttons are and how much it
    // shows before it scrolls are the box's. The room a scrollbar stands in
    // is kept clear to its right, see whereAListsBarStands, because whether
    // it scrolls is the disc's to say and not the design's.
    //
    // The owner, 7 December 2026: "can pick a game menu be resized?" It
    // could not: the list was as wide as the panel and as tall as whatever
    // the panel had left.
    if (given.list && typeof given.list === "object") {
        design.list = aListsBoxTidied(given.list);

        // And a place of its own on a game's screen, for a list that has
        // one at all. The one box held the games on the main menu and, on
        // a game's screen, Install with whatever adds to the game: sized
        // for the first, it left the second a button at the top of a box
        // far too tall, and the buttons under it could come no nearer than
        // its foot (xniwo, 13 December 2026).
        if (given.listOfAGame && typeof given.listOfAGame === "object") {
            design.listOfAGame = aListsBoxTidied(given.listOfAGame);
        }
    }

    panel = aBoxOnTheStage(given.panel, 150, 120, null);

    if (panel) {
        panel.colour = aColourOrNothing(given.panel.colour) || "#060E11";
        panel.opacity = aNumberWithin(given.panel.opacity, 0, 100, 58);
        design.panel = howThePanelFades(panel, given.panel);
    }

    if (given.buttons && typeof given.buttons === "object") {
        buttons = given.buttons;
        design.buttons = {
            height: aNumberWithin(buttons.height, 24, 64, 38),
            gap: aNumberWithin(buttons.gap, 0, 30, 9),
            align: oneWordOf(buttons.align, ["left", "center", "right"]),
            picture: aFileOfTheDesign(buttons.picture, anywhere),
            pictureLit: aFileOfTheDesign(buttons.pictureLit, anywhere),
            colour: aColourOrNothing(buttons.colour) || "#122026",
            opacity: aNumberWithin(buttons.opacity, 0, 100, 22),
            edge: buttons.edge === "" || buttons.edge === "none" ? "" : aColourOrNothing(buttons.edge) || "#27353B"
        };

        // The games' words, the ring a lit button wears, how thick it is
        // and the push: none of them said is as the menu comes, the words and
        // the ring in the look's own colour and the ring a pixel wide.
        // xniwo, discwright#98, 20 December 2026: "A game's text colour
        // in the menu could have a different colour to it's box border",
        // a colour "for any menu option when highlighted", "the
        // thickness of the border ... when they are highlighted", and a
        // "visual effect option even for buttons".
        withEveryRow(theRowsOfTheButtons(), design.buttons, buttons);
    }

    if (theSmallButtonsOwn(given.smallButtons)) {
        design.smallButtons = theSmallButtonsOwn(given.smallButtons);
    }

    if (theSmallButtonsOwn(given.gamesButtons)) {
        design.gamesButtons = theSmallButtonsOwn(given.gamesButtons);
    }

    if (given.corner && typeof given.corner === "object") {
        design.corner = {
            left: aNumberWithin(given.corner.left, 0, STAGE_WIDE - 30, 16),
            top: aNumberWithin(given.corner.top, 0, STAGE_HIGH - 30, 16),
            column: given.corner.column === true
        };
    }

    if (given.windowButtons && typeof given.windowButtons === "object") {
        design.windowButtons = {
            left: aNumberWithin(given.windowButtons.left, 0, STAGE_WIDE - 52, STAGE_WIDE - 58),
            top: aNumberWithin(given.windowButtons.top, 0, STAGE_HIGH - 23, 6)
        };
    }

    for (at = 0; given.pictures && at < given.pictures.length && design.pictures.length < MOST_PICTURES; at++) {
        picture = given.pictures[at];
        file = picture ? aFileOfTheDesign(picture.file, anywhere) : "";
        box = file ? aPicturesBox(picture) : null;
        became[at] = box ? design.pictures.length : -1;

        if (box) {
            box.file = file;
            design.pictures.push(box);
        }
    }

    // Only where somebody grouped some: see theGroupsOf.
    groups = theGroupsOf(given.groups, became);

    if (groups.length > 0) {
        design.groups = groups;
    }

    // The games' screens' own places, when they have them. The list's second
    // box is one of them then, and is not said twice.
    if (theScreensArePlacedApart(given)) {
        design.onAGame = thePlacesOnAGame(given.onAGame);
        delete design.listOfAGame;

        if (given.gameInFront === true) {
            design.gameInFront = true;
        }
    }

    // And each game's that was laid out on its own.
    groups = theOwnPlacesOfGames(given.ofGames, given.oneGameInFront);

    if (groups.length > 0) {
        design.ofGames = groups;

        if (theOwnPlacesAt(design, given.oneGameInFront) >= 0) {
            design.oneGameInFront = given.oneGameInFront;
        }
    }

    design.bar = theBarOf(given.bar);
    design.progress = theInstallBarOf(given.progress);

    // Where the line is when it has no place of its own: in its corner, or
    // under the buttons. Said in a word by whoever chose. Unsaid, a design
    // that arranges nothing is a menu as it comes, whose line is in its
    // corner, and one that arranges something was made before the corner
    // was the rule and keeps its line under the buttons, where whoever
    // arranged it saw it.
    design.lineIn = design.line ? ""
        : given.lineIn === "corner" || given.lineIn === "panel" ? given.lineIn
        : aDesignArrangesNothing(design) ? "corner" : "panel";

    return design;
}

// Whether a tidied design arranges nothing at all: a menu as it comes.
function aDesignArrangesNothing(design) {
    return !design.border && !design.panel && !design.buttons && !design.corner && !design.windowButtons
        && design.pictures.length === 0 && design.headingAlign === "left" && !(design.headingSize > 0)
        && !design.words && !design.icons && !design.heading && !design.actions && !design.exit && !design.line
        && !design.list && !design.bar && !design.onAGame && !design.ofGames && !design.gamesButtons && !(design.wordShadow > 0) && !(design.headingTurned > 0);
}

// A design with its line where it goes: the corner worked out from where
// the panel sits, for a line that is in its corner, so everything that
// asks where the line is finds a place as if somebody had put it there.
// rowAtTheFoot is whether the small buttons' row is along the foot.
function withTheLineInItsCorner(design, sits, rowAtTheFoot) {
    if (design && !design.line && design.lineIn === "corner") {
        design.line = theCornerTheLineTakes(sits.left, sits.width, !!design.border, rowAtTheFoot);
    }

    return design;
}

