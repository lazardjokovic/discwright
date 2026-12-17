// A menu's design: where its parts sit and what they wear, when somebody
// arranged them.
//
// This file is beside a page only when there is something for it to do: on a
// disc whose menu was arranged, and beside a preview somebody is arranging.
// A disc nobody arranged does not carry it, and its page asks for none of
// it: every call into this file from the page is behind DESIGNED, which is
// whether this file was read.
//
// It is apart from menu.js so that a change to how a design is drawn cannot
// disturb installing, playing or checking a disc, and so that menu.js stays
// what the Linux port lifts. It leans on menu.js for onTheDisc and the
// corner buttons' own rules, and on the page for DISC and DESIGN.
//
// The top half is rules with no page in them, which cscript checks. The
// bottom half puts them on the page.
//
// JScript, as menu.js is. No let, no const, no JSON, no trailing commas.

// A menu's design is where its parts sit and what they wear, when somebody
// arranged them rather than choosing from the lists: a border over the
// picture, the panel anywhere and any size, pictures placed about it, the
// buttons wearing a picture of their own. The prototype of December 2026,
// after xniwo's "preview as an editor", discwright#98.
//
// Everything a page does with a design goes through theDesignOf first, so
// nothing a file says reaches the page as anything but a number inside the
// stage, one of a few words, a colour of six figures or the name of a file
// beside the page. A disc with no design, which is every disc before this,
// answers null and is drawn exactly as it always was.

var STAGE_WIDE = 760;
var STAGE_HIGH = 480;

// A whole number between two others, or what it is otherwise.
function aNumberWithin(value, least, most, otherwise) {
    var number = Math.round(Number(value));

    if (value === null || value === undefined || value === "" || isNaN(number)) {
        return otherwise;
    }

    return number < least ? least : number > most ? most : number;
}

// A colour as the page writes one: a hash and six figures, in capitals, or
// nothing at all.
function aColourOrNothing(text) {
    var said = String(text === null || text === undefined ? "" : text);

    return /^#[0-9A-Fa-f]{6}$/.test(said) ? said.toUpperCase() : "";
}

// One of a few words, or the first of them.
function oneWordOf(said, words) {
    var word = String(said === null || said === undefined ? "" : said).toLowerCase(), at;

    for (at = 0; at < words.length; at++) {
        if (words[at] === word) {
            return word;
        }
    }

    return words[0];
}

// The name of a file of the design, or nothing. On a disc it is a name this
// program wrote, under the page's own folder: letters, figures, a dot, a dash
// and a slash, never two dots together and never a drive. While somebody is
// arranging the menu it may be any picture on their machine, and then the
// only thing kept out is what would end the quotes it is written in.
function aFileOfTheDesign(name, anywhere) {
    var said = String(name === null || name === undefined ? "" : name);

    if (said === "" || said.length > 400) {
        return "";
    }

    if (anywhere) {
        return /["'<>\r\n]/.test(said) ? "" : said;
    }

    return /^[A-Za-z0-9_\-\/]+\.[A-Za-z0-9]+$/.test(said) && said.indexOf("..") < 0 && said.charAt(0) !== "/" ? said : "";
}

// A box on the stage, kept on it: never narrower or shorter than it may be,
// never wider or taller than the stage, and never off its edge.
function aBoxOnTheStage(given, leastWide, leastHigh, otherwise) {
    if (!given || typeof given !== "object") {
        return otherwise || null;
    }

    var wide = aNumberWithin(given.width, leastWide, STAGE_WIDE, otherwise ? otherwise.width : leastWide);
    var high = aNumberWithin(given.height, leastHigh, STAGE_HIGH, otherwise ? otherwise.height : leastHigh);

    return {
        left: aNumberWithin(given.left, 0, STAGE_WIDE - wide, 0),
        top: aNumberWithin(given.top, 0, STAGE_HIGH - high, 0),
        width: wide,
        height: high
    };
}

// A picture's box: as any box on the stage in its size, and free to hang off
// an edge so long as its middle stays on the menu, across and down. What
// hangs off is cut away by what holds the pictures, which is the size of
// the menu and shows nothing past its own edge: #pictures in the page.
//
// xniwo, 12 December 2026: a picture could not be put slightly off the
// menu, for a corner piece or something coming in from an edge. The owner
// agreed, for pictures only: a button half off the menu cannot be pressed.
function aPicturesBox(given) {
    var box = aBoxOnTheStage(given, 8, 8, null);

    if (!box) {
        return null;
    }

    box.left = aNumberWithin(given.left, -Math.floor(box.width / 2), STAGE_WIDE - Math.ceil(box.width / 2), 0);
    box.top = aNumberWithin(given.top, -Math.floor(box.height / 2), STAGE_HIGH - Math.ceil(box.height / 2), 0);
    return wearingWhatAPictureWore(box, given);
}

// What a picture wears besides its place, carried from one telling of it to
// another: how solid it is, in hundredths, how far it is turned, in degrees
// clockwise, and whether it is flipped across or down. Each said only when
// it is not as a picture comes, solid, upright and the way it was drawn, so
// a design nobody turned anything in is written as it always was.
//
// xniwo, 12 December 2026, asked for a picture to be turned, flipped and
// made see-through, and the owner for all three at once. Never quite
// nothing: a picture nobody can see cannot be found again to be chosen.
function wearingWhatAPictureWore(onto, from) {
    var opacity = aNumberWithin(from.opacity, 5, 100, 100);
    var turned = ((aNumberWithin(from.turned, -36000, 36000, 0) % 360) + 360) % 360;

    if (opacity !== 100) { onto.opacity = opacity; }
    if (turned !== 0) { onto.turned = turned; }
    if (from.flipAcross === true) { onto.flipAcross = true; }
    if (from.flipDown === true) { onto.flipDown = true; }

    return onto;
}

// How far a picture is turned once it has been flipped as it is seen: the
// same amount the other way round. See edFlipPicture, which is in the page
// that arranges; here so that cscript can check the sum.
function aFlipTurnsItBack(turned) {
    return (360 - (((Number(turned) || 0) % 360) + 360) % 360) % 360;
}

// How a picture is turned and flipped, as the page's styles say it, or
// nothing for one that is neither. Flipped first and then turned, so that
// turning goes the same way round whichever way it is flipped.
function howAPictureIsTurned(picture) {
    var said = [];

    if (picture.turned) { said.push("rotate(" + picture.turned + "deg)"); }
    if (picture.flipAcross) { said.push("scaleX(-1)"); }
    if (picture.flipDown) { said.push("scaleY(-1)"); }

    return said.join(" ");
}

// The small buttons a menu has: what a design calls each, and what the page
// does. The first five sit in the row; the last two are the window's own,
// on a menu with no frame. The owner, 6 December 2026: "what about each
// icon to be customizable like minimaze, x, sound icon etc?"
var ICONS_OF_A_MENU = [
    { name: "sound", id: "mute" },
    { name: "check", id: "sums" },
    { name: "manual", id: "discManual" },
    { name: "extras", id: "discExtras" },
    { name: "open", id: "openDisc" },
    { name: "minimise", id: "tuck", ofTheWindow: true },
    { name: "close", id: "shut", ofTheWindow: true }
];

// How big a small button is drawn when it wears a picture and nobody said:
// the box it has always had.
function howBigAnIconComes(ofTheWindow) {
    return ofTheWindow ? 24 : 30;
}

// Whether a small button was put somewhere of its own, apart from the row
// or the pair it would sit in.
function sitsApart(icon) {
    return !!icon && typeof icon.left === "number" && typeof icon.top === "number";
}

// One small button as a design has it, tidied: the picture it wears, the
// one under the pointer, the one for when it is off, how big, and where it
// sits when it sits apart. Null when it says nothing a page would draw.
// What comes out can be handed back in and comes out the same.
function anIconOfTheDesign(given, ofTheWindow, anywhere) {
    var icon, size, apart;

    if (!given || typeof given !== "object") {
        return null;
    }

    icon = { picture: aFileOfTheDesign(given.picture, anywhere), pictureLit: "", pictureOff: "", size: 0 };

    // The other two are other faces of the first: with no first there is
    // no button drawn by picture at all.
    if (icon.picture) {
        icon.pictureLit = aFileOfTheDesign(given.pictureLit, anywhere);
        icon.pictureOff = aFileOfTheDesign(given.pictureOff, anywhere);

        // Nought is the size it comes in, and stays nought: tidied a second
        // time it used to come out sixteen, the least a size may be.
        icon.size = !given.size ? 0 : aNumberWithin(given.size, 16, 64, 0);
    }

    apart = sitsApart(given);

    if (apart) {
        size = icon.size || howBigAnIconComes(ofTheWindow);
        icon.left = aNumberWithin(given.left, 0, STAGE_WIDE - size, 0);
        icon.top = aNumberWithin(given.top, 0, STAGE_HIGH - size, 0);
    }

    return icon.picture || apart ? icon : null;
}

// Every small button a design says something of, by name, or null.
function theIconsOfTheDesign(given, anywhere) {
    var icons = null, at, icon;

    if (!given || typeof given !== "object") {
        return null;
    }

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        icon = anIconOfTheDesign(given[ICONS_OF_A_MENU[at].name], ICONS_OF_A_MENU[at].ofTheWindow === true, anywhere);

        if (icon) {
            icons = icons || {};
            icons[ICONS_OF_A_MENU[at].name] = icon;
        }
    }

    return icons;
}

// What a design says of the small button the page calls this, or null.
function theIconThePageCalls(design, id) {
    var at;

    for (at = 0; design && design.icons && at < ICONS_OF_A_MENU.length; at++) {
        if (ICONS_OF_A_MENU[at].id === id) {
            return design.icons[ICONS_OF_A_MENU[at].name] || null;
        }
    }

    return null;
}

// Whether the small button the page calls this sits apart from its row.
function anIconSitsApart(design, id) {
    return sitsApart(theIconThePageCalls(design, id));
}

// The design a disc was given, tidied, or null when it has none. anywhere is
// true only while somebody is arranging it: see aFileOfTheDesign.
function theDesignOf(disc, anywhere) {
    var given = disc ? disc.design : null;
    var design, panel, buttons, at, picture, box, file, high;

    if (!given || typeof given !== "object") {
        return null;
    }

    design = {
        border: aFileOfTheDesign(given.border, anywhere),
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

    // The menu's heading as typed on the page that arranges, only there and
    // only where it was said. It is the window's, not the design's: the page
    // hands it to the window, which keeps it with the menu's other words, and
    // a design read anywhere else passes over it. See putTheWordsOn.
    if (typeof given.menuHeading === "string") {
        design.menuHeading = aHeadingAsTyped(given.menuHeading);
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
        design.panel = panel;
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

    // No more than twenty, which is more than a menu this size has room for:
    // a list with no end is a page that never finishes loading from a CD.
    for (at = 0; given.pictures && at < given.pictures.length && design.pictures.length < 20; at++) {
        picture = given.pictures[at];
        file = picture ? aFileOfTheDesign(picture.file, anywhere) : "";
        box = file ? aPicturesBox(picture) : null;

        if (box) {
            box.file = file;
            design.pictures.push(box);
        }
    }

    design.bar = theBarOf(given.bar);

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
        && !design.list && !design.bar;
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

// A colour let through by so many parts in a hundred, both ways the page
// writes one: solid, for an engine with no rgba, and the same let through.
// At a hundred the two are the same, and at nought both are no colour at all.
function theSameColourThrough(colour, opacity) {
    var tidy = aColourOrNothing(colour) || "#000000";
    var share = aNumberWithin(opacity, 0, 100, 100);

    if (share === 0) {
        return { solid: "transparent", clear: "transparent" };
    }

    if (share === 100) {
        return { solid: tidy, clear: tidy };
    }

    return {
        solid: tidy,
        clear: "rgba("
            + parseInt(tidy.substring(1, 3), 16) + ", "
            + parseInt(tidy.substring(3, 5), 16) + ", "
            + parseInt(tidy.substring(5, 7), 16) + ", "
            + "0." + (share < 10 ? "0" : "") + share + ")"
    };
}

// The same as a style has it: the solid one first and then the one let
// through, so an engine that cannot read the second keeps the first.
function aColourLetThrough(colour, opacity) {
    var through = theSameColourThrough(colour, opacity);

    return through.solid === through.clear
        ? "background: " + through.solid + ";"
        : "background: " + through.solid + "; background: " + through.clear + ";";
}

// Where the panel sits: where its design put it, or against the edge the
// look chose and the whole height of the stage, as it always was. wide is
// the panel's own width when nobody arranged it.
function whereThePanelSits(design, look, wide) {
    if (design && design.panel) {
        return { left: design.panel.left, top: design.panel.top, width: design.panel.width, height: design.panel.height };
    }

    return { left: listIsOnTheLeft(look) ? 0 : STAGE_WIDE - wide, top: 0, width: wide, height: STAGE_HIGH };
}

// How wide a button is in a panel this wide: the panel less its padding of
// twenty-two each side. What lettersAButtonHolds cuts a name by.
function howWideAButtonIsIn(panelWidth) {
    return panelWidth - 44;
}

// The space under each button: nine pixels as it always was, or the design's.
function theGapUnderAButton(design) {
    return design && design.buttons ? design.buttons.gap : 9;
}

// Where one of the small buttons goes when a design placed them: in a row
// from where the first was put, or a column down from it. Kept on the stage
// whatever the count, so a row put near the right edge is pushed back in
// rather than run off it.
function whereADesignPutsACornerButton(design, place, howMany) {
    var step = 36, box = 30;
    var corner = design.corner;
    var left = corner.left, top = corner.top;
    var runs = step * (howMany - 1) + box;

    if (corner.column) {
        if (top + runs > STAGE_HIGH) {
            top = STAGE_HIGH - runs < 0 ? 0 : STAGE_HIGH - runs;
        }

        return { left: left, top: top + step * place };
    }

    if (left + runs > STAGE_WIDE) {
        left = STAGE_WIDE - runs < 0 ? 0 : STAGE_WIDE - runs;
    }

    return { left: left + step * place, top: top };
}

// The rules the buttons wear when a design dressed them, as the text of a
// style sheet, or nothing. Written after the page's own rules, so each of
// these wins by coming later and the page's own are untouched underneath.
//
// A button with a picture has no edge and no colour of its own: the picture
// is the button. The lit one is worn under the pointer and under the keys,
// which is how a picture shows where the keys are when there is no edge to
// ring. A dead button is the same picture, fainter.
function theRulesTheButtonsWear(design) {
    var buttons = design ? design.buttons : null;
    var rules = "", pad;

    if (design && design.headingAlign !== "left") {
        rules += "h1 { text-align: " + design.headingAlign + "; }\n";
    }

    // A size of its own, in pixels, over the one the menu's text size gave
    // it, and its line the same few pixels taller the page's own rule is.
    if (design && design.headingSize > 0) {
        rules += "h1 { font-size: " + design.headingSize + "px; line-height: " + theHeadingLineOf(design.headingSize) + "px; }\n";
    }

    if (!buttons) {
        return rules;
    }

    // Ten kept clear at an end the words do not start from. With none, a
    // name too long for its button ran from one edge of it to the other,
    // over the worked ends of a button that wears a picture: seen on the
    // stone design with long names, 8 December 2026. The page cuts what
    // does not fit with three dots of its own.
    pad = buttons.align === "left" ? "padding-left: 14px; padding-right: 0;"
        : buttons.align === "right" ? "padding-left: 10px; padding-right: 14px;"
        : "padding-left: 10px; padding-right: 10px;";

    rules += ".btn { height: " + buttons.height + "px; line-height: " + buttons.height + "px; margin-bottom: "
        + buttons.gap + "px; text-align: " + buttons.align + "; " + pad + " }\n";

    if (buttons.picture) {
        rules += ".btn, .btn.next, .btn.dead { background: url(\"" + asThePageAsksForAFile(buttons.picture) + "\") no-repeat center center;"
            + " background-size: 100% 100%; border: 0 none; box-shadow: none; }\n";
        rules += ".btn.next { color: #FFFFFF; }\n";
        rules += ".btn.dead { opacity: 0.45; }\n";

        if (buttons.pictureLit) {
            rules += ".btn:hover, .btn[data-keys] { background-image: url(\"" + asThePageAsksForAFile(buttons.pictureLit) + "\"); box-shadow: none; }\n";
            rules += ".btn.dead:hover, .btn.dead[data-keys] { background-image: url(\"" + asThePageAsksForAFile(buttons.picture) + "\"); }\n";
        }

        return rules;
    }

    rules += ".btn { " + aColourLetThrough(buttons.colour, buttons.opacity)
        + (buttons.edge ? " border: 1px solid " + buttons.edge + ";" : " border: 1px solid transparent;") + " }\n";

    return rules;
}

// The rules the small buttons wear when a design gave them pictures, as the
// text of a style sheet, or nothing.
//
// A small button with a picture has no edge, no backing and no character:
// the picture is the button. The character stays in the page, pushed out of
// sight, so a button whose picture did not arrive is still a thing with a
// name under the pointer. Every state the page puts a small button in is
// named here, because each has a rule of the page's own that would otherwise
// paint over the picture: the cross goes red under the pointer.
function theRulesTheIconsWear(design) {
    var rules = "", at, icon, id, size, picture;

    for (at = 0; design && design.icons && at < ICONS_OF_A_MENU.length; at++) {
        icon = design.icons[ICONS_OF_A_MENU[at].name];

        if (!icon || !icon.picture) {
            continue;
        }

        id = "#" + ICONS_OF_A_MENU[at].id;
        size = icon.size || howBigAnIconComes(ICONS_OF_A_MENU[at].ofTheWindow === true);
        picture = "url(\"" + asThePageAsksForAFile(icon.picture) + "\")";

        rules += id + ", " + id + ":hover, " + id + "[data-keys], " + id + ".off, " + id + ".busy, " + id + ".dead"
            + " { background: " + picture + " no-repeat center center; background-size: 100% 100%;"
            + " border: 0 none; box-shadow: none; text-indent: -999px; overflow: hidden;"
            + " width: " + size + "px; height: " + size + "px; }\n";

        if (icon.pictureLit) {
            rules += id + ":hover, " + id + "[data-keys] { background-image: url(\"" + asThePageAsksForAFile(icon.pictureLit) + "\"); }\n";
        }

        // Off, busy and dead come after lit, so the pointer over a button
        // that is off does not light it.
        if (icon.pictureOff) {
            rules += id + ".off, " + id + ".off:hover, " + id + ".off[data-keys] { background-image: url(\"" + asThePageAsksForAFile(icon.pictureOff) + "\"); }\n";
        } else {
            rules += id + ".off { opacity: 0.45; }\n";
        }

        rules += id + ".busy, " + id + ".dead { opacity: 0.45; }\n";

        if (icon.pictureLit) {
            rules += id + ".busy:hover, " + id + ".dead:hover, " + id + ".busy[data-keys], " + id + ".dead[data-keys] { background-image: " + picture + "; }\n";
        }
    }

    return rules;
}

// Whether what sits under the list was put in a box of its own.
function theActionsSitApart(design) {
    return !!design && !!design.actions;
}

// Whether Exit was put somewhere of its own, away from the other three.
function theExitSitsApart(design) {
    return !!design && !!design.exit;
}

// Whether the line the disc talks on was put somewhere of its own.
function theLineSitsApart(design) {
    return !!design && !!design.line;
}

// A list's box kept on the stage, with the room its scrollbar stands in
// kept clear to its right.
function aListsBoxTidied(given) {
    var wide = aNumberWithin(given.width, 80, STAGE_WIDE - BESIDE_THE_BUTTONS, 196);
    var high = aNumberWithin(given.height, 38, STAGE_HIGH, 200);

    return {
        left: aNumberWithin(given.left, 0, STAGE_WIDE - BESIDE_THE_BUTTONS - wide, 0),
        top: aNumberWithin(given.top, 0, STAGE_HIGH - high, 0),
        width: wide,
        height: high
    };
}

// The list's box on one of the two screens that have a list, or nothing
// when it is in the panel: the one it was given, unless a game's screen was
// given another.
function theListsBoxOn(design, onAGame) {
    if (!design || !design.list) {
        return null;
    }

    return onAGame && design.listOfAGame ? design.listOfAGame : design.list;
}

// Whether the list was put in a box of its own.
function theListSitsApart(design) {
    return !!design && !!design.list;
}

// Which of the two holds the line about a game's add-ons, "These add to the
// game, so install the game first." In the page it stands at the head of
// the buttons under the list, which is right under the add-ons for as long
// as both are in the panel. A design that took either somewhere else took
// the line away from what it speaks of: off to a corner of the menu with
// Back, as the stone design has had it since the prototype, or left behind
// on the panel when the list went. Both seen on 7 December 2026. So then it
// goes in with the list, under the add-ons, and the list makes room for it:
// see theRoomALineWithAListTakes.
function whatHoldsTheAddOnNote(design) {
    return theListSitsApart(design) || theActionsSitApart(design) ? "gameOwn" : "gameBelow";
}

// The line put where it goes, when it is not there already: last in what
// holds the list, or first among the buttons under it.
function putTheAddOnNoteIn(id) {
    var note = document.getElementById("addOnNote"), holds = document.getElementById(id);

    if (!note || !holds || note.parentNode === holds) {
        return;
    }

    if (id === "gameOwn") {
        holds.appendChild(note);
    } else {
        holds.insertBefore(note, holds.firstChild);
    }
}

// How far inside the panel's top edge its first part starts, as the page's
// padding has it. Where a heading taken out of the panel is drawn from.
var ABOVE_THE_HEADING = 28;

// The rules that take the heading, the list and what sits under the list
// out of the panel, when a design put them somewhere of their own. sits is
// where the panel is: each is placed from its corner, because they stay
// inside it in the page, so a screen that hides takes its own heading and
// its own list with it.
//
// Nothing still in the panel moves when a part leaves it. Taken out, a part
// was lifted out of the panel's flow, and everything under it closed up the
// gap: the list rose into the heading's place, Manual and Extras into the
// list's, and the list grew down over the buttons that left. xniwo, 12
// December 2026: a heading moved down left the list under it, and moved back
// it did not push the list down again. So the heading is drawn where it was
// put but keeps its room in the panel, on every screen as tall as its words
// there are; and the list and the buttons under it keep theirs, which the
// page works out as it fits the screen: see theRoomAListLeft and
// theRoomTakenUnderAList.
function theRulesOfWhatSitsApart(design, sits) {
    var rules = "", it, from;

    // Relative, from where the heading starts in the panel, which is the
    // same on every screen because it comes first.
    if (design && design.heading) {
        it = design.heading;
        rules += "h1 { position: relative; left: " + (it.left - sits.left - BESIDE_THE_BUTTONS) + "px; top: "
            + (it.top - sits.top - ABOVE_THE_HEADING) + "px; width: " + it.width + "px; }\n";
    }

    if (design && design.actions) {
        it = design.actions;
        rules += "#chooserBelow, #gameBelow { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; "
            + (it.row ? "width: " + STAGE_WIDE + "px;" : "width: " + it.width + "px;") + " }\n";

        if (it.row) {
            rules += "#chooserBelow .btn, #gameBelow .btn { float: left; width: " + it.width + "px; margin-right: "
                + theGapUnderAButton(design) + "px; box-sizing: border-box; }\n";
        }
    }

    // The list, on both screens that have one. What holds it is as wide as
    // its buttons: a scrollbar stands outside it, to its right, as it stands
    // outside the buttons of a list in the panel.
    if (design && design.list && !design.listOfAGame) {
        it = design.list;
        rules += "#chooserOwn, #gameOwn { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; width: "
            + it.width + "px; }\n";
    }

    // Each screen's list where that screen has it.
    if (design && design.list && design.listOfAGame) {
        it = design.list;
        rules += "#chooserOwn { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; width: "
            + it.width + "px; }\n";
        it = design.listOfAGame;
        rules += "#gameOwn { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; width: "
            + it.width + "px; }\n";
    }

    // The line the disc talks on, from the panel's corner, which holds it.
    // The gap that kept it off the buttons over it goes: it is where it was
    // put. The bar of a set copying keeps a gap of its own over the words.
    if (design && design.line) {
        it = design.line;
        rules += "#underAll { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; width: "
            + it.width + "px; }\n#stillWanted { margin-top: 0; }\n#restoreBar { margin: 0 0 12px 0; }\n";
    }

    // Exit is placed from the corner of whatever holds it in the page: the
    // box of the other three when that was taken out of the panel, since a
    // placed box is what its own buttons are measured from, and the panel
    // otherwise. Placed from the panel's corner inside a box that had moved,
    // Exit landed as far from where it was put as the box was from the panel.
    // Two names, so this wins over the rule a row gives every button in it.
    if (design && design.exit) {
        it = design.exit;
        from = design.actions || sits;
        rules += "#chooserBelow #chooserExit, #gameBelow #gameExit { position: absolute; float: none; left: " + (it.left - from.left)
            + "px; top: " + (it.top - from.top) + "px; width: " + it.width + "px; margin: 0; box-sizing: border-box; }\n";
    }

    return rules;
}

// One colour laid over another, each let through by so many parts in a
// hundred, as the one colour that looks the same: what a button shows when
// it stands on the panel, the panel's colour coming through its own. Both
// ways the page writes a colour, as theSameColourThrough has them.
function oneColourOverAnother(over, overShare, under, underShare) {
    var top = aColourOrNothing(over) || "#000000", below = aColourOrNothing(under) || "#000000";
    var a = aNumberWithin(overShare, 0, 100, 100) / 100, b = aNumberWithin(underShare, 0, 100, 100) / 100;
    var both = a + b * (1 - a), at, part, hex = "#", parts = [], share;

    if (both <= 0) {
        return { solid: "transparent", clear: "transparent" };
    }

    for (at = 1; at < 7; at += 2) {
        part = Math.round((parseInt(top.substring(at, at + 2), 16) * a + parseInt(below.substring(at, at + 2), 16) * b * (1 - a)) / both);
        parts.push(part);
        hex += (part < 16 ? "0" : "") + part.toString(16).toUpperCase();
    }

    share = Math.round(both * 100);

    if (share >= 100) {
        return { solid: hex, clear: hex };
    }

    return { solid: hex, clear: "rgba(" + parts.join(", ") + ", 0." + (share < 10 ? "0" : "") + share + ")" };
}

// The room a plate keeps around a list: what the panel keeps either side
// of its buttons, so a list's scrollbar, which stands in that room, ends
// where the plate does, as it ends where the panel does.
var AROUND_A_LIST = 22;

// The room a plate keeps around a heading's words.
var AROUND_A_HEADING = 12;

// ------------------------------------------------ the lists' scrollbars
//
// A list that scrolls has a bar in the panel's own dark colour, written into
// the page for the panel as it comes. Give the panel another colour and the
// bar stayed as it was: nearly black, down the side of a cream panel. The
// owner, 13 December 2026, asked for the bar to be the menu's to dress like
// the rest. So it wears the panel's colour: the same in its track, a shade
// off it in the part that slides, and further off again in its arrows,
// darker on a light panel and lighter on a dark one.

// How light a colour is, from 0 to 255, weighed as the eye weighs it.
function howLightAColourIs(colour) {
    var said = aColourOrNothing(colour) || "#000000";

    return Math.round(0.299 * parseInt(said.substring(1, 3), 16) + 0.587 * parseInt(said.substring(3, 5), 16)
        + 0.114 * parseInt(said.substring(5, 7), 16));
}

// One colour so many parts in a hundred of the way to another.
function aColourTowards(from, to, share) {
    var a = aColourOrNothing(from) || "#000000", b = aColourOrNothing(to) || "#000000";
    var by = aNumberWithin(share, 0, 100, 0) / 100, at, part, hex = "#";

    for (at = 1; at < 7; at += 2) {
        part = Math.round(parseInt(a.substring(at, at + 2), 16) * (1 - by) + parseInt(b.substring(at, at + 2), 16) * by);
        hex += (part < 16 ? "0" : "") + part.toString(16).toUpperCase();
    }

    return hex;
}

// The rules a scrolling list's bar wears, or none for a panel in the colour
// it comes in, whose bar the page already has, and for a panel that does not
// show at all, which has no colour to follow.
function theRulesTheScrollbarsWear(design) {
    var colour = design && design.panel ? aColourOrNothing(design.panel.colour) : "", towards;

    if (!colour || colour === "#060E11" || design.panel.opacity === 0) {
        return "";
    }

    towards = howLightAColourIs(colour) >= 128 ? "#000000" : "#FFFFFF";

    return "#gameList, #addOns, #underAll { scrollbar-face-color: " + aColourTowards(colour, towards, 22) + "; scrollbar-track-color: " + colour
        + "; scrollbar-arrow-color: " + aColourTowards(colour, towards, 62) + "; scrollbar-shadow-color: " + colour
        + "; scrollbar-highlight-color: " + colour + "; scrollbar-3dlight-color: " + colour + "; scrollbar-darkshadow-color: " + colour + "; }\n";
}

// The rules that make the rest of the buttons follow the colour a design
// gave the list's, as the text of a style sheet, or nothing.
//
// A design could colour the buttons of the list and nothing else. The one to
// press next kept the menu's own dark teal and white letters, and the small
// buttons, the cross and the dash kept their nearly black box, whatever the
// design: seen on 13 December 2026 on the first light templates, a cream
// menu with one dark green button and a black square in its corner. The
// owner wants templates that come with the app, and half of them are light.
//
//   the next one   the buttons' colour a step towards its letters, and never
//                  fainter than 70 in a hundred, with the letters' colour
//                  for its edge: still the one that stands out
//   a dead one     its letters and its edge most of the way back to the colour
//   a small one    the buttons' colour, as much of it as the look's backing
//                  draws, the edge of the list's buttons, letters that can be
//                  read on it
//
// Letters are the colour taken most of the way to black on a light button and
// to white on a dark one. Nothing is written for buttons in the colour they
// come in, which the page already dresses, nor for ones that wear a picture,
// and a small button with a picture of its own is left to it. The cross stays
// red under the pointer, by the page's own rule.
function theRulesTheOtherButtonsFollow(design, drawn) {
    var buttons = design ? design.buttons : null;
    var colour = buttons ? aColourOrNothing(buttons.colour) : "";
    var towards, ink, edge, faint, rules, at, id, icon, share;

    if (!colour || colour === "#122026" || buttons.picture) {
        return "";
    }

    towards = howLightAColourIs(colour) >= 128 ? "#000000" : "#FFFFFF";
    ink = aColourTowards(colour, towards, 82);
    edge = aColourOrNothing(buttons.edge) || aColourTowards(colour, towards, 35);
    faint = aColourTowards(colour, towards, 40);
    share = aNumberWithin(drawn, 0, 100, 85);

    rules = ".btn.next { " + aColourLetThrough(aColourTowards(colour, towards, 14), Math.max(buttons.opacity, 70))
        + " border-color: " + ink + "; color: " + ink + "; }\n";
    rules += ".btn.dead { " + aColourLetThrough(colour, Math.min(buttons.opacity, 18))
        + " border-color: " + aColourTowards(colour, towards, 14) + "; color: " + faint + "; }\n";

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        icon = design.icons ? design.icons[ICONS_OF_A_MENU[at].name] : null;

        if (icon && icon.picture) {
            continue;
        }

        id = "#" + ICONS_OF_A_MENU[at].id;
        rules += id + " { " + (share === 0 ? "" : aColourLetThrough(colour, share) + " ") + "border-color: " + edge + "; color: " + ink + "; }\n";
        rules += id + ".off, " + id + ".busy, " + id + ".dead { border-color: " + aColourTowards(colour, towards, 14) + "; color: " + faint + "; }\n";
    }

    if (!(design.icons && design.icons.minimise && design.icons.minimise.picture)) {
        rules += "#tuck:hover { background: " + aColourTowards(colour, towards, 22) + "; border-color: " + ink + "; color: " + ink + "; }\n";
    }

    return rules;
}

// How much of a small button's box the look draws, in parts of a hundred,
// read from the page's own rule for one: the look's backing is written into
// the page's style and told to nobody else. 85, as they come, when the rule
// cannot be read.
function howMuchOfASmallButtonIsDrawn() {
    var sheet, rules, at, said, parts;

    try {
        sheet = document.styleSheets[0];
        rules = sheet.rules || sheet.cssRules;

        for (at = 0; at < rules.length; at++) {
            if (String(rules[at].selectorText).toLowerCase() === ".corner") {
                said = String(rules[at].style.backgroundColor).toLowerCase();

                if (said === "transparent") {
                    return 0;
                }

                parts = /rgba\([^,]+,[^,]+,[^,]+,\s*([0-9.]+)\s*\)/.exec(said);

                return parts ? Math.round(parseFloat(parts[1]) * 100) : 100;
            }
        }
    } catch (cannotReadTheRules) {
        return 85;
    }

    return 85;
}

// ------------------------------------------------- a bar of the menu's own
//
// A list that scrolls had the bar Windows gives it: down the list's right
// side, the width Windows makes it, with arrows, and no other. #399 gave it
// the panel's colour. The owner, 13 December 2026: it "should be fully
// customizable and be able to be moved anywhere". Nothing of a list's own bar
// can be moved or sized in this engine, only coloured. So a design may say
// it has a bar of its own, and then:
//
//   no list has Windows' bar. Each still scrolls, by the wheel, by the keys
//   and by this.
//
//   one bar is drawn where the design put it: what the slider runs in, and
//   the slider. It moves whichever list is showing and has more than it
//   shows, and is not there at all while none has.
//
//   the slider is as much of the bar as the list shows of itself, and never
//   too small to take hold of. Dragged, it leaves the list on a whole
//   button, as the wheel does. A press on the bar above or below it turns
//   a page of whole buttons.
//
// A design with no bar is a menu exactly as it was.

var BAR_COMES = 12;
var BAR_NARROWEST = 6;
var BAR_WIDEST = 30;
var BAR_SHORTEST = 40;
var A_SLIDER_IS_AT_LEAST = 18;

// A bar as a design may have it, or nothing: on the stage, no narrower or
// shorter than can be used, in two colours.
function theBarOf(given) {
    var wide, high;

    if (!given || typeof given !== "object") {
        return null;
    }

    wide = aNumberWithin(given.width, BAR_NARROWEST, BAR_WIDEST, BAR_COMES);
    high = aNumberWithin(given.height, BAR_SHORTEST, STAGE_HIGH, 200);

    return {
        left: aNumberWithin(given.left, 0, STAGE_WIDE - wide, 0),
        top: aNumberWithin(given.top, 0, STAGE_HIGH - high, 0),
        height: high,
        width: wide,
        track: aColourOrNothing(given.track) || "#060E11",
        face: aColourOrNothing(given.face) || "#1B2A30",
        round: given.round === true
    };
}

// The two colours a bar starts in when it is first given a place of its own:
// the ones the list's own bar wore, so taking hold of it changes nothing
// but where it is. See theRulesTheScrollbarsWear.
function theColoursABarComesIn(design) {
    var colour = design && design.panel ? aColourOrNothing(design.panel.colour) : "";

    if (!colour || colour === "#060E11" || design.panel.opacity === 0) {
        return { track: "#060E11", face: "#1B2A30" };
    }

    return { track: colour, face: aColourTowards(colour, howLightAColourIs(colour) >= 128 ? "#000000" : "#FFFFFF", 22) };
}

// Where a list's own bar stands: against the room kept beside its buttons,
// as wide as Windows makes it, and as tall as the list.
function whereAListsOwnBarStands(buttonsRight, listTop, listHigh, beside, wide) {
    return { left: buttonsRight + beside - wide, top: listTop, width: wide, height: listHigh };
}

// Where the slider is in a bar this long, and how long it is, for a list
// that shows so much of all it holds and has been moved this far. null when
// the list shows all it holds: there is nothing to slide.
function whereTheSliderIs(barHigh, shows, all, at) {
    var high, most = all - shows;

    if (!(barHigh > 0) || !(shows > 0) || !(most > 0)) {
        return null;
    }

    high = Math.min(barHigh, Math.max(A_SLIDER_IS_AT_LEAST, Math.round(barHigh * shows / all)));

    return { top: Math.round((barHigh - high) * Math.max(0, Math.min(most, at)) / most), height: high };
}

// How far a list is moved when the slider's top is put here: as far down
// what it holds as the slider is down the bar, and then on a whole button,
// or at the very end when that is nearer than half a button.
function whereASliderLeavesAList(barHigh, sliderHigh, sliderTop, shows, all, step) {
    var most = all - shows, room = barHigh - sliderHigh, to;

    if (!(most > 0) || !(room > 0)) {
        return 0;
    }

    to = most * Math.max(0, Math.min(room, sliderTop)) / room;

    if (!(step > 0)) {
        return Math.round(to);
    }

    return to > most - step / 2 ? most : Math.min(most, Math.round(to / step) * step);
}

// How many buttons a press on the bar turns: as many whole ones as the list
// shows, up for a press above the slider and down for one below it, and
// none for a press on the slider itself.
function howManyButtonsAPressOnTheBarTurns(pressedAt, sliderTop, sliderHigh, shows, step) {
    var page = step > 0 ? Math.max(1, Math.floor(shows / step)) : 1;

    return pressedAt < sliderTop ? -page : pressedAt >= sliderTop + sliderHigh ? page : 0;
}

// The rules a bar of the menu's own is drawn by, and the one that takes
// Windows' bar off every list, as the text of a style sheet, or nothing.
function theRulesTheBarWears(design) {
    var bar = design ? design.bar : null, round;

    if (!bar) {
        return "";
    }

    round = bar.round ? " border-radius: " + Math.ceil(bar.width / 2) + "px;" : "";

    // Over what the page itself says of each list as it fits the screen.
    return "#gameList, #addOns, #underAll { overflow-y: hidden !important; }\n"
        + "#bar { position: absolute; left: " + bar.left + "px; top: " + bar.top + "px; width: " + bar.width + "px; height: " + bar.height
        + "px; background: " + bar.track + "; z-index: 6; display: none; font-size: 1px; overflow: hidden;" + round + " }\n"
        + "#barSlider { position: absolute; left: 0; top: 0; width: " + bar.width + "px; height: " + A_SLIDER_IS_AT_LEAST
        + "px; background: " + bar.face + "; font-size: 1px; cursor: default;" + round + " }\n"
        + "#barSlider:hover, #barSlider.held { background: "
        + aColourTowards(bar.face, howLightAColourIs(bar.face) >= 128 ? "#000000" : "#FFFFFF", 18) + "; }\n";
}

// The list the bar moves: the first that is showing and holds more than it
// shows, or nothing.
function theListTheBarMoves() {
    var names = typeof THE_LISTS_THAT_SCROLL === "undefined" ? ["gameList", "addOns", "underAll"] : THE_LISTS_THAT_SCROLL;
    var at, list;

    for (at = 0; at < names.length; at++) {
        list = document.getElementById(names[at]);

        if (list && list.offsetHeight > 0 && list.scrollHeight > list.clientHeight) {
            return list;
        }
    }

    return null;
}

var theSliderHeld = null;
var theBarIsWatched = false;

// The bar put on the stage the first time a design has one, and looked at
// a few times a second from then on: a list is filled, another screen is
// shown, and a set's disc is changed, with nothing told to the design.
function theBarIsThere() {
    var stage = document.getElementById("stage"), bar = document.getElementById("bar"), names, at, list;

    if (!DESIGN || !DESIGN.bar) {
        if (bar) {
            bar.style.display = "none";
        }

        return;
    }

    if (!bar && stage) {
        bar = document.createElement("div");
        bar.id = "bar";
        bar.innerHTML = "<div id=\"barSlider\"></div>";
        stage.appendChild(bar);
        bar.onmousedown = function () { return theBarWasPressed(window.event); };
        bar.onmousemove = function () { return theSliderWasMoved(window.event); };
        bar.onmouseup = function () { return theSliderWasLetGo(); };
        bar.onlosecapture = function () { theSliderHeld = null; };
    }

    if (!theBarIsWatched) {
        theBarIsWatched = true;
        names = typeof THE_LISTS_THAT_SCROLL === "undefined" ? [] : THE_LISTS_THAT_SCROLL;

        for (at = 0; at < names.length; at++) {
            list = document.getElementById(names[at]);

            if (list && list.attachEvent) {
                list.attachEvent("onscroll", theBarKeepsUp);
            }
        }

        window.setInterval(theBarKeepsUp, 300);
    }

    theBarKeepsUp();
}

// The bar shown or not, and its slider put where the list is.
function theBarKeepsUp() {
    var bar = document.getElementById("bar"), slider = document.getElementById("barSlider"), list, to;

    if (!bar || !slider) {
        return;
    }

    list = DESIGN && DESIGN.bar ? theListTheBarMoves() : null;
    to = list ? whereTheSliderIs(DESIGN.bar.height, list.clientHeight, list.scrollHeight, list.scrollTop) : null;

    // While somebody arranges, a bar the design has is there to be moved
    // whether or not this disc has enough games to need it.
    if (!to && DESIGN && DESIGN.bar && typeof ARRANGING !== "undefined" && ARRANGING) {
        to = { top: 0, height: Math.round(DESIGN.bar.height * 0.4) };
    }

    if (!to) {
        bar.style.display = "none";
        return;
    }

    slider.style.top = to.top + "px";
    slider.style.height = to.height + "px";
    bar.style.display = "block";
}

// How far down the bar a press was, in the menu's own pixels however big
// the menu is drawn.
function howFarDownTheBar(e) {
    var bar = document.getElementById("bar"), box = bar.getBoundingClientRect();
    var drawn = box.bottom - box.top;

    return drawn > 0 ? (e.clientY - box.top) * DESIGN.bar.height / drawn : 0;
}

// A press on the slider takes hold of it. One above or below turns a page.
function theBarWasPressed(e) {
    var bar = document.getElementById("bar"), slider = document.getElementById("barSlider"), list = theListTheBarMoves();
    var at, top, turns;

    if (!e || !list || !DESIGN || !DESIGN.bar || typeof ARRANGING !== "undefined" && ARRANGING) {
        return false;
    }

    at = howFarDownTheBar(e);
    top = parseInt(slider.style.top, 10) || 0;
    turns = howManyButtonsAPressOnTheBarTurns(at, top, slider.offsetHeight, list.clientHeight, theStepOfAList(list));

    if (turns === 0) {
        theSliderHeld = { by: at - top, list: list };
        slider.className = "held";
        bar.setCapture();
    } else {
        list.scrollTop = whereTheWheelLeavesAList(list.scrollTop, theStepOfAList(list), list.scrollHeight - list.clientHeight, turns);
        theBarKeepsUp();
    }

    e.cancelBubble = true;
    return false;
}

function theSliderWasMoved(e) {
    var held = theSliderHeld, slider = document.getElementById("barSlider"), list;

    if (!held || !e) {
        return true;
    }

    list = held.list;
    list.scrollTop = whereASliderLeavesAList(
        DESIGN.bar.height, slider.offsetHeight, howFarDownTheBar(e) - held.by, list.clientHeight, list.scrollHeight, theStepOfAList(list));
    theBarKeepsUp();

    return false;
}

function theSliderWasLetGo() {
    var bar = document.getElementById("bar"), slider = document.getElementById("barSlider");

    if (theSliderHeld) {
        theSliderHeld = null;
        slider.className = "";

        try {
            bar.releaseCapture();
        } catch (notHeld) {
        }
    }

    return false;
}

// The rules that give a part taken out of the panel the backing it had
// there, as the text of a style sheet, or nothing.
//
// A plain button is nearly see-through, and so are "Pick a game", the
// heading and the line about add-ons: all of them are read against the
// panel's dark backing and none of them has one of its own. Out of the panel
// they were left on the bare picture, and over a bright one could not be
// read: the grey add-ons and "Pick a game" over the test picture on
// 7 December 2026, and the first two games of a real disc with a lighthouse's
// beam behind them on 8 December. Somebody could give the buttons a colour,
// but only after noticing, and nothing could be given to the words.
//
// So each brings the panel's backing with it, without being asked:
//
//   the list      a plate behind all of it, "Pick a game" and the line about
//                 add-ons included, the panel's colour
//   the heading   a plate behind its words
//   a button      under the list or Exit, on its own or in a row: the colour
//                 it showed on the panel, the panel's coming through its own
//
// A plate is drawn as the part's own background and a shadow spread around
// it, so nothing is a pixel from where it was: what holds the list has the
// width of its buttons, and padding would have moved them. The buttons take
// the colour themselves because what holds them can be empty, on a disc
// with no manual and no extras whose Exit went somewhere else, and an empty
// plate is a dark box about nothing.
//
// Not when the buttons wear a picture, which is their backing and somebody's
// whole look, and not when the panel was made to show nothing: its colour
// let through by nought is no plate at all, which is how to have none.
//
// And not for a part that stands wholly on the panel, which is where sits
// says it is. The panel is still drawn under it, so a plate there was the
// backing twice: a heading, a list or a button taken out and put down on
// the panel again came out darker than it went in, the list's plate a
// band past its buttons. xniwo, 12 December 2026, over a photograph, where
// it shows most. Given no sits, as before: every part out brings it.
function theRulesOfABackingBroughtAlong(design, sits) {
    var rules = "", colour, share, plate, buttons, states, at, where, which, mixed, actionsOut, exitOut, exitAlone;

    if (!design || (design.buttons && design.buttons.picture)) {
        return "";
    }

    colour = design.panel ? design.panel.colour : "#060E11";
    share = design.panel ? design.panel.opacity : 58;

    if (share === 0) {
        return "";
    }

    plate = theSameColourThrough(colour, share);

    if (design.heading && !isWhollyOnThePanel(design.heading, sits)) {
        rules += "h1 { " + aColourLetThrough(colour, share) + " box-shadow: 0 0 0 " + AROUND_A_HEADING + "px " + plate.clear + "; }\n";
    }

    // Four up, because what holds a list ends a button's gap under its last
    // button: the plate keeps as much above "Pick a game" as under the list.
    //
    // And "Pick a game" is given a line of twelve pixels exactly. Left to
    // its lettering it is a fraction over, what holds the list then ends
    // part of the way down a pixel, and its background and the shadow
    // around it each paint that pixel in part: a line a shade lighter right
    // across the plate, under the list. Measured in the real mshta on
    // 8 December 2026: 51 parts in a hundred there for 58 everywhere else.
    if (design.list && !design.listOfAGame && !isWhollyOnThePanel(design.list, sits)) {
        rules += "#chooserOwn, #gameOwn { " + aColourLetThrough(colour, share) + " box-shadow: 0 -4px 0 " + AROUND_A_LIST + "px " + plate.clear + "; }\n"
            + "#chooserOwn .hint { line-height: 12px; }\n";
    }

    // Each screen's list by where that screen has it: one of them may be
    // on the panel and the other not.
    if (design.list && design.listOfAGame) {
        if (!isWhollyOnThePanel(design.list, sits)) {
            rules += "#chooserOwn { " + aColourLetThrough(colour, share) + " box-shadow: 0 -4px 0 " + AROUND_A_LIST + "px " + plate.clear + "; }\n"
                + "#chooserOwn .hint { line-height: 12px; }\n";
        }

        if (!isWhollyOnThePanel(design.listOfAGame, sits)) {
            rules += "#gameOwn { " + aColourLetThrough(colour, share) + " box-shadow: 0 -4px 0 " + AROUND_A_LIST + "px " + plate.clear + "; }\n";
        }
    }

    // The line the disc talks on, off the panel: its words alone, since
    // what holds them is there when they are not. Nothing above or below
    // them, so a line that says nothing is a plate of no height.
    if (design.line && !isWhollyOnThePanel(design.line, sits)) {
        rules += "#stillWanted { " + aColourLetThrough(colour, share) + " padding: 0 8px; }\n";
    }

    // Exit goes with the other three unless it was put somewhere of its own.
    actionsOut = !!design.actions && !isWhollyOnThePanel(design.actions, sits);
    exitOut = design.exit ? !isWhollyOnThePanel(design.exit, sits) : actionsOut;

    if (!actionsOut && !exitOut) {
        return rules;
    }

    // Every state the page gives a button a colour of its own for: as it
    // comes, the one to press next, and one that cannot be pressed.
    buttons = design.buttons;
    states = [
        ["", buttons ? buttons.colour : "#122026", buttons ? buttons.opacity : 22],
        [".next", "#103A3E", 55],
        [".dead", "#0A1114", 18]
    ];

    // Exit on its own when it is the only one out, or the only one still on
    // the panel: then it is written after the others, and wins by its names.
    exitAlone = exitOut !== actionsOut;

    for (at = 0; at < states.length; at++) {
        which = states[at][0];

        if (actionsOut) {
            where = "#chooserBelow .btn" + which + ", #gameBelow .btn" + which;
            mixed = oneColourOverAnother(states[at][1], states[at][2], colour, share);
            rules += where + " { background: " + mixed.solid + ";" + (mixed.clear !== mixed.solid ? " background: " + mixed.clear + ";" : "") + " }\n";
        }

        if (exitAlone) {
            where = "#chooserBelow #chooserExit" + which + ", #gameBelow #gameExit" + which;
            mixed = oneColourOverAnother(states[at][1], states[at][2], colour, exitOut ? share : 0);
            rules += where + " { background: " + mixed.solid + ";" + (mixed.clear !== mixed.solid ? " background: " + mixed.clear + ";" : "") + " }\n";
        }
    }

    return rules;
}

// Whether a part stands wholly on the panel: inside its edges, from its top
// to its bottom where it has one, and from its top alone where the page
// gives it the height of what is in it. Never, when where the panel sits
// was not said.
function isWhollyOnThePanel(part, sits) {
    if (!sits || !part) {
        return false;
    }

    return part.left >= sits.left && part.left + part.width <= sits.left + sits.width
        && part.top >= sits.top && (part.height > 0 ? part.top + part.height : part.top) <= sits.top + sits.height;
}

// Whether a file of the design is named from the top of a drive or a share
// rather than from beside the page: only ever while somebody is arranging.
function isNamedFromADrive(name) {
    var said = String(name || "");

    return /^[A-Za-z]:/.test(said) || said.substring(0, 2) === BACKSLASH + BACKSLASH;
}

// A file of the design as a page's markup and style ask for it. One beside
// the page is asked for by its name. One from somebody's own folders is
// written as an address, because a style reads a backslash as the start of
// something else and a path of them came out as no picture at all; a percent
// and a hash are written as their codes, since in an address they mean
// something a file's name does not.
//
// In the page a menu is arranged in, a picture from somebody's own folders is
// never asked for as it is: the page asks DiscWright for a copy written from
// its pixels alone and shows that, or nothing while it waits. The page that
// arranges puts what does that into showAPictureFromADrive as it loads; a
// disc's menu leaves it empty, and names its pictures beside itself, as
// DiscWright wrote them. Put there rather than asked for by name, because
// nothing a disc carries may lean on what arranges, which is never on one.
var showAPictureFromADrive = null;

function asThePageAsksForAFile(name) {
    var said = String(name || "");

    if (!isNamedFromADrive(said)) {
        return said;
    }

    if (showAPictureFromADrive) {
        said = showAPictureFromADrive(said);

        if (said === "") {
            return "";
        }
    }

    said = said.split("%").join("%25").split("#").join("%23").split(BACKSLASH).join("/");

    return said.charAt(0) === "/" ? "file:" + said : "file:///" + said;
}

// Where a file of the design is, as Windows wants a path: its own when it is
// named from a drive, and otherwise under the menu's folder on the disc.
function whereAFileOfTheDesignIs(discFolder, name) {
    return isNamedFromADrive(name) ? String(name) : onTheDisc(discFolder, "AUTORUN/" + name);
}

// Whether the window is cut to the outline of its border: only a menu with
// no frame, a border to take the outline from, and somebody having asked.
// A window with a frame cut to a shape loses its title bar in pieces.
function theWindowTakesTheBordersShape(design, look) {
    return !!design && design.shaped === true && design.border !== "" && theWindowHasNoFrame(look);
}

// What shapes the window, as the line a shell runs: the helper beside the
// page, told the window's title, the picture, and the size of the page.
// Every part in quotes of its own, and nothing in a part that could end
// them: the title is this page's own invention and the paths are the disc's.
function theLineThatShapesTheWindow(helper, title, picture) {
    return "\"" + helper + "\" \"" + title + "\" \"" + picture + "\" " + STAGE_WIDE + " " + STAGE_HIGH;
}

// What a file of a design says, read without running a word of it.
//
// A design's file is text somebody else may have written: a part of a menu
// or a whole template, passed from hand to hand. The quick way to read one
// in this engine is to run it, and a file that is run can do anything the
// person at the keyboard can. So it is read here a character at a time, and
// the only things that can come out are numbers, yes and no, text, lists and
// things with names. Anything else in the file, and the answer is null.
//
// Kept small on purpose as well: no file of a design is long, deep or has a
// thousand of anything, and one that is was not made by arranging a menu.
var MOST_A_DESIGNS_FILE_HOLDS = 200000;
var DEEPEST_A_DESIGNS_FILE_GOES = 8;
var MOST_IN_ONE_LIST = 100;

function whatAFileSays(text) {
    var said = String(text === null || text === undefined ? "" : text);
    var at = 0, deep = 0, value;

    function no() {
        throw new Error("not a design");
    }

    function space() {
        while (at < said.length && " \t\r\n".indexOf(said.charAt(at)) >= 0) {
            at++;
        }
    }

    function word(spelt, means) {
        if (said.substr(at, spelt.length) !== spelt) {
            no();
        }

        at += spelt.length;

        return means;
    }

    function number() {
        var found = /^-?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+\-]?[0-9]+)?/.exec(said.substr(at, 40));

        if (!found) {
            no();
        }

        at += found[0].length;

        return Number(found[0]);
    }

    function words() {
        var out = "", c, hex;

        at++;

        while (true) {
            if (at >= said.length) {
                no();
            }

            c = said.charAt(at++);

            if (c === "\"") {
                return out;
            }

            if (c.charCodeAt(0) < 32) {
                no();
            }

            if (c !== "\\") {
                out += c;
                continue;
            }

            c = said.charAt(at++);

            if (c === "u") {
                hex = said.substr(at, 4);

                if (!/^[0-9A-Fa-f]{4}$/.test(hex)) {
                    no();
                }

                out += String.fromCharCode(parseInt(hex, 16));
                at += 4;
            } else if (c === "\"" || c === "\\" || c === "/") {
                out += c;
            } else if (c === "n") {
                out += "\n";
            } else if (c === "r") {
                out += "\r";
            } else if (c === "t") {
                out += "\t";
            } else if (c === "b") {
                out += "\b";
            } else if (c === "f") {
                out += "\f";
            } else {
                no();
            }
        }
    }

    function anything() {
        var c, thing, name, held, count = 0;

        space();
        c = said.charAt(at);

        if (c === "{" || c === "[") {
            if (++deep > DEEPEST_A_DESIGNS_FILE_GOES) {
                no();
            }

            at++;
            thing = c === "{" ? {} : [];
            space();

            if (said.charAt(at) === (c === "{" ? "}" : "]")) {
                at++;
                deep--;

                return thing;
            }

            while (true) {
                if (++count > MOST_IN_ONE_LIST) {
                    no();
                }

                if (c === "{") {
                    space();

                    if (said.charAt(at) !== "\"") {
                        no();
                    }

                    name = words();
                    space();

                    if (said.charAt(at++) !== ":") {
                        no();
                    }

                    held = anything();

                    // A plain name only, and never one every thing already
                    // has, like toString: a file does not get to replace those.
                    if (/^[A-Za-z][A-Za-z0-9]{0,39}$/.test(name) && Object.prototype[name] === undefined) {
                        thing[name] = held;
                    }
                } else {
                    thing.push(anything());
                }

                space();
                held = said.charAt(at++);

                if (held === (c === "{" ? "}" : "]")) {
                    deep--;

                    return thing;
                }

                if (held !== ",") {
                    no();
                }
            }
        }

        if (c === "\"") {
            return words();
        }

        if (c === "t") {
            return word("true", true);
        }

        if (c === "f") {
            return word("false", false);
        }

        if (c === "n") {
            return word("null", null);
        }

        return number();
    }

    if (said.length > MOST_A_DESIGNS_FILE_HOLDS) {
        return null;
    }

    // The mark some programs put at the start of a file.
    if (said.charCodeAt(0) === 65279) {
        at = 1;
    }

    try {
        value = anything();
        space();

        if (at !== said.length) {
            no();
        }
    } catch (notADesign) {
        return null;
    }

    return value;
}

// ------------------------------------------------------- on the page
//
// Where the parts sit and what they wear when somebody arranged them: the
// rules are above (theDesignOf and what follows it), where cscript
// checks them, and here is only putting them on the page. Called once when
// the page starts and again, while somebody is arranging, after every change,
// so the menu they are looking at is drawn by the same lines a disc is.

// The panel as the page's own style left it, kept the first time so a
// design taken away again leaves the menu as it comes.
var PANEL_AS_IT_COMES = null;

// A design saved beside a preview is the one it wears. Arranging a menu
// saves here, and the menu opened to try it reads the same file, so what is
// tried is what was just arranged and not what the page was written with.
// Never on a disc: a disc's design is the one it was built with.
function takeTheDesignSavedBesideThePage() {
    if (DISC.onADisc === true) {
        return;
    }

    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");
        var saved = onTheDisc(theDisc(), "AUTORUN/design.json");

        if (!files.FileExists(saved)) {
            return;
        }

        var reading = files.OpenTextFile(saved, 1, false, -1);
        var text = reading.ReadAll();
        reading.Close();

        // Read, never run: see whatAFileSays.
        var said = whatAFileSays(text);

        if (said && typeof said === "object") {
            DISC.design = said;
        }
    } catch (cannotRead) {
        // The design the page was written with, then.
    }
}

// A colour and how much of it, on an element: solid for an engine with no
// rgba, and the same let through for one that has it.
function wearAColour(element, colour, opacity) {
    var through = theSameColourThrough(colour, opacity);

    element.style.background = through.solid;

    if (through.clear !== through.solid) {
        try {
            element.style.background = through.clear;
        } catch (noSuchColourHere) {
        }
    }
}

function wearTheDesign() {
    var panel = document.getElementById("panel");
    var border = document.getElementById("border");
    var held = document.getElementById("pictures");
    var rules = document.getElementById("designRules");
    var sits, at, picture, shown;

    if (PANEL_AS_IT_COMES === null) {
        PANEL_AS_IT_COMES = {
            width: panel.offsetWidth,
            paddingTop: panel.style.paddingTop,
            buttonWidth: DISC.look ? DISC.look.buttonWidth : ""
        };
    }

    DESIGN = theDesignOf(DISC, DISC.onADisc !== true);
    sits = whereThePanelSits(DESIGN, DISC.look, PANEL_AS_IT_COMES.width);
    DESIGN = withTheLineInItsCorner(DESIGN, sits, !(DESIGN && DESIGN.corner) && cornerIsAtTheBottom(DISC.look));

    panel.style.right = "auto";
    panel.style.left = sits.left + "px";
    panel.style.top = sits.top + "px";
    panel.style.width = sits.width + "px";
    panel.style.height = sits.height + "px";

    if (DESIGN && DESIGN.panel) {
        wearAColour(panel, DESIGN.panel.colour, DESIGN.panel.opacity);

        // Wherever it was put, it is not under the window's own cross.
        panel.style.paddingTop = "28px";

        if (DISC.look) {
            DISC.look.buttonWidth = String(howWideAButtonIsIn(sits.width));
        }
    } else {
        panel.style.background = "";
        panel.style.paddingTop = PANEL_AS_IT_COMES.paddingTop;

        if (DISC.look) {
            DISC.look.buttonWidth = PANEL_AS_IT_COMES.buttonWidth;
        }
    }

    // In a box of its own the list's buttons are as wide as the box, and a
    // long name is cut to fit that and not the panel. The names that are
    // cut are a game's add-ons, so the box is a game's screen's.
    if (DESIGN && DESIGN.list && DISC.look) {
        DISC.look.buttonWidth = String(theListsBoxOn(DESIGN, true).width);
    }

    putTheAddOnNoteIn(whatHoldsTheAddOnNote(DESIGN));

    // Asked by what is shown, not by the name in the design: in the page that
    // arranges a menu the same name is first nothing, while its copy is
    // checked, and then the copy.
    if (DESIGN && DESIGN.border && (shown = asThePageAsksForAFile(DESIGN.border)) !== "") {
        if (border.getAttribute("data-wears") !== shown) {
            border.src = shown;
            border.setAttribute("data-wears", shown);
        }

        border.style.display = "block";
    } else {
        border.style.display = "none";
        border.setAttribute("data-wears", "");
    }

    // The pictures placed about it. Each keeps its element from one drawing
    // to the next, and is asked for again only when it is another picture:
    // made anew on every move of a drag, a picture flickered as it went.
    while (held.children.length > (DESIGN ? DESIGN.pictures.length : 0)) {
        held.removeChild(held.lastChild);
    }

    for (at = 0; DESIGN && at < DESIGN.pictures.length; at++) {
        picture = held.children[at];

        if (!picture) {
            picture = document.createElement("img");
            held.appendChild(picture);
        }

        picture.id = "picture" + at;

        shown = asThePageAsksForAFile(DESIGN.pictures[at].file);

        if (shown !== "" && picture.getAttribute("data-wears") !== shown) {
            picture.src = shown;
            picture.setAttribute("data-wears", shown);
        }

        picture.style.visibility = shown === "" ? "hidden" : "visible";

        picture.style.left = DESIGN.pictures[at].left + "px";
        picture.style.top = DESIGN.pictures[at].top + "px";
        picture.style.width = DESIGN.pictures[at].width + "px";
        picture.style.height = DESIGN.pictures[at].height + "px";

        // Solid, upright and unflipped unless the design says otherwise.
        // Both names for the turning: this engine knows the first, and
        // anything newer the second.
        picture.style.opacity = DESIGN.pictures[at].opacity ? String(DESIGN.pictures[at].opacity / 100) : "";
        picture.style.msTransform = howAPictureIsTurned(DESIGN.pictures[at]);
        picture.style.transform = howAPictureIsTurned(DESIGN.pictures[at]);
    }

    try {
        if (rules.styleSheet) {
            rules.styleSheet.cssText = theRulesTheButtonsWear(DESIGN) + theRulesTheIconsWear(DESIGN) + theRulesOfWhatSitsApart(DESIGN, sits)
                + theRulesOfABackingBroughtAlong(DESIGN, sits) + theRulesTheScrollbarsWear(DESIGN)
                + theRulesTheOtherButtonsFollow(DESIGN, howMuchOfASmallButtonIsDrawn()) + theRulesTheBarWears(DESIGN);
        }
    } catch (cannotWriteRules) {
        // The buttons as they come, then: a menu all the same.
    }

    placeTheCornerButtons();
    placeTheWindowsButtons();
    theBarIsThere();

    // And the lists fitted again to a panel that may be another size. Not
    // before a screen is showing, which the first call is.
    try {
        fitThePanel();
    } catch (nothingToFitYet) {
    }

    // The menu's own buttons in the words chosen for them: see putTheWordsOn,
    // beside the buttons it names.
    if (typeof putTheWordsOn === "function") {
        putTheWordsOn();
    }

    // And the background framed, when it was given whole: see
    // frameTheBackground, beside the rest of what the stage wears.
    if (DISC.backgroundWhole && DISC.backgroundWhole.width > 0 && DISC.backgroundWhole.height > 0) {
        frameTheBackground(whereTheBackgroundSits(DISC.backgroundWhole, DESIGN && DESIGN.backgroundKept ? DESIGN.backgroundKept : DISC.backgroundWhole));
    }
}

// The cross and the dash of a menu with no frame, where a design put them,
// or where they always sit.
function placeTheWindowsButtons() {
    var shut = document.getElementById("shut");
    var tuck = document.getElementById("tuck");

    if (DESIGN && DESIGN.windowButtons) {
        tuck.style.right = "auto";
        shut.style.right = "auto";
        tuck.style.left = DESIGN.windowButtons.left + "px";
        shut.style.left = (DESIGN.windowButtons.left + 28) + "px";
        tuck.style.top = DESIGN.windowButtons.top + "px";
        shut.style.top = DESIGN.windowButtons.top + "px";
    } else {
        tuck.style.left = "";
        shut.style.left = "";
        tuck.style.right = "";
        shut.style.right = "";
        tuck.style.top = howFarDownTheWindowsButtonsSit(DISC.look, DESIGN) + "px";
        shut.style.top = howFarDownTheWindowsButtonsSit(DISC.look, DESIGN) + "px";
    }

    placeTheIconsThatSitApart();
}

// Each small button a design put somewhere of its own, put there. After the
// row and the pair are laid out, which leave these out: see anIconSitsApart.
function placeTheIconsThatSitApart() {
    var at, icon, button;

    for (at = 0; DESIGN && DESIGN.icons && at < ICONS_OF_A_MENU.length; at++) {
        icon = DESIGN.icons[ICONS_OF_A_MENU[at].name];
        button = document.getElementById(ICONS_OF_A_MENU[at].id);

        if (button && sitsApart(icon)) {
            button.style.right = "auto";
            button.style.left = icon.left + "px";
            button.style.top = icon.top + "px";
        }
    }
}

// The window cut to the outline of its border, the way an old installer's
// menu was. A page cannot do that itself, so a small program beside it does:
// it is told the window's title, which is made up here and worn for a
// moment so there is exactly one window it can mean. The window waits off
// the screen until it has its shape, so nobody sees the square it began as.
//
// Nothing turns on it. Where the helper will not run, on a machine too old
// for it or one that refuses a program nobody signed, the menu is the same
// menu in a square window.
function takeTheShapeOfTheBorder() {
    if (!SHAPED) {
        return;
    }

    try {
        var title = "DiscWright " + new Date().getTime();

        document.title = title;

        new ActiveXObject("WScript.Shell").Run(
            theLineThatShapesTheWindow(
                onTheDisc(theDisc(), "AUTORUN/shape.exe"),
                title,
                whereAFileOfTheDesignIs(theDisc(), DESIGN.border)),
            0, true);
    } catch (cannotShape) {
    }

    // Still off the screen: it comes on once it is drawn, from start(), by
    // comeOnTheScreenOnceDrawn below.
    SHAPED = false;
    WAITING_TO_BE_DRAWN = true;
}

// ------------------------------------------- on to the screen, drawn

// A menu cut to its border's shape waits off the screen while it is cut, and
// came on to the screen straight after, before it had drawn anything: filmed
// on 11 December 2026 from a real DVD-R, the window sat there in its shape,
// white, for 0.4 seconds before the picture appeared. The first thing anybody
// saw of a disc. It now waits off the screen for every picture it shows, and
// a moment to draw them, and then comes on. Never longer than this, so a
// picture that never arrives cannot keep the menu away.
var WAITING_TO_BE_DRAWN = false;
var ON_THE_SCREEN_AT_THE_LATEST = 2000;
var A_MOMENT_TO_DRAW = 60;

// Whether a menu waiting to be drawn may come on to the screen: every picture
// it shows has arrived, or failed, or it has waited as long as it may.
function theMenuMayComeOn(waited, arrived, pictures) {
    return arrived >= pictures || waited >= ON_THE_SCREEN_AT_THE_LATEST;
}

// The address in a style's url(...), or null.
function theAddressInAStyle(style) {
    var found = /url\(\s*["']?([^"')]+)["']?\s*\)/.exec(String(style || ""));

    return found ? found[1] : null;
}

// Every picture the page shows as it is: the <img> elements, and every
// background a style gives an element, each once.
function thePicturesThePageShows() {
    var all = document.getElementsByTagName("*"), seen = {}, found = [], i, address;

    for (i = 0; i < all.length; i++) {
        address = all[i].tagName === "IMG"
            ? all[i].src
            : theAddressInAStyle(all[i].currentStyle ? all[i].currentStyle.backgroundImage : "");

        if (address && !seen[address]) {
            seen[address] = true;
            found.push(address);
        }
    }

    return found;
}

function comeOnTheScreenOnceDrawn() {
    if (!WAITING_TO_BE_DRAWN) {
        return;
    }

    var addresses = thePicturesThePageShows(), arrived = 0, began = new Date().getTime(), i, picture;

    function oneMore() {
        arrived++;
    }

    for (i = 0; i < addresses.length; i++) {
        picture = new Image();
        picture.onload = oneMore;
        picture.onerror = oneMore;
        picture.src = addresses[i];

        // Already there: a picture the browser has decoded says so at once and
        // may never call onload.
        if (picture.complete) {
            picture.onload = null;
            picture.onerror = null;
            arrived++;
        }
    }

    function look() {
        if (!theMenuMayComeOn(new Date().getTime() - began, arrived, addresses.length)) {
            window.setTimeout(look, 50);
            return;
        }

        window.setTimeout(function () {
            WAITING_TO_BE_DRAWN = false;
            putTheWindowInTheMiddle();
        }, A_MOMENT_TO_DRAW);
    }

    look();
}

// ------------------------------------------------- the background, framed

// A number between two others that may have a fraction, or what to use when
// it is not a number at all. aNumberWithin rounds, which a zoom of 1.25
// cannot be.
function aFractionWithin(value, least, most, otherwise) {
    var number = Number(value);

    if (value === null || value === undefined || value === "" || isNaN(number)) {
        return otherwise;
    }

    return number < least ? least : number > most ? most : number;
}

// The most a background is zoomed: KeptPart.MostZoom.
var THE_MOST_ZOOM = 4;

// How a background is framed, as a design keeps it, tidied: across and down
// from 0 to 1, a half being the middle, and a zoom from 1, which just covers
// the menu, to THE_MOST_ZOOM. Null for nothing said.
function theBackgroundKeptOf(given) {
    if (!given || typeof given !== "object") {
        return null;
    }

    return {
        across: aFractionWithin(given.across, 0, 1, 0.5),
        down: aFractionWithin(given.down, 0, 1, 0.5),
        zoom: aFractionWithin(given.zoom, 1, THE_MOST_ZOOM, 1)
    };
}

// Where the whole of a background sits on the stage, framed: drawn at its
// covering size times the zoom, and moved by what is left over times how
// far across and down. The same arithmetic as KeptPart.In, which is what
// crops it when a disc is built, so the page and the disc agree.
function whereTheBackgroundSits(whole, kept) {
    var tidy = theBackgroundKeptOf(kept) || { across: 0.5, down: 0.5, zoom: 1 };
    var width = whole.width * tidy.zoom, height = whole.height * tidy.zoom;

    return {
        width: width,
        height: height,
        left: -(width - STAGE_WIDE) * tidy.across,
        top: -(height - STAGE_HIGH) * tidy.down
    };
}

// A framing from its three numbers, tidied.
function aFraming(across, down, zoom) {
    return theBackgroundKeptOf({ across: across, down: down, zoom: zoom });
}

// The heading's own size, in pixels, from the smallest a heading may be to
// the largest that still leaves the menu room for anything else. Nothing,
// 0, is the size the menu's text size gives it. Asked for by the owner on
// 11 December 2026: "can the size of the title be changed in the arrange
// menu?"
var HEADING_SMALLEST = 10;
var HEADING_LARGEST = 64;

function theHeadingSizeOf(given) {
    if (given === null || given === undefined || given === "" || given === 0 || given === "0") {
        return 0;
    }

    return aNumberWithin(given, HEADING_SMALLEST, HEADING_LARGEST, 0);
}

// A heading as typed, as the window's MenuLook.TidiedHeading leaves one: on
// one line, and no longer than LONGEST_HEADING. Empty is the menu's own.
var LONGEST_HEADING = 60;

function aHeadingAsTyped(typed) {
    var one = String(typed === null || typed === undefined ? "" : typed).replace(/[\s\u00A0]+/g, " ").replace(/^ +| +$/g, "");

    return one.length <= LONGEST_HEADING ? one : one.substring(0, LONGEST_HEADING).replace(/ +$/, "");
}

// The most a button's words may be: what a button holds before a name
// starts to run, and the window's MenuDesign.LongestWords.
var LONGEST_WORDS = 26;

// The words chosen for the menu's own buttons, by the words they replace,
// tidied: only the menu's own words, each on one line, no longer than a
// button holds, and none that says what the button said anyway. Null for
// none. See inTheWordsChosen, in menu.js.
function theWordsOfTheButtons(given) {
    var words = {}, some = false, i, own, said;

    if (!given || typeof given !== "object" || given instanceof Array) {
        return null;
    }

    for (i = 0; i < WORDS_A_MENU_SAYS.length; i++) {
        own = WORDS_A_MENU_SAYS[i];

        if (typeof given[own] !== "string") {
            continue;
        }

        said = given[own].replace(/[\s\u00A0]+/g, " ").replace(/^ +| +$/g, "").substring(0, LONGEST_WORDS).replace(/ +$/, "");

        if (said.length > 0 && said !== own) {
            words[own] = said;
            some = true;
        }
    }

    return some ? words : null;
}

// The heading's line for a size: MenuTextSize's HeadingLinePixels.
function theHeadingLineOf(size) {
    return Math.max(20, size + 5);
}
