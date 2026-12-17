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
