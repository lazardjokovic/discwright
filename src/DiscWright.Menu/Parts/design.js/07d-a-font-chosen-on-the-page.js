// ------------------------------------------- a font chosen while arranging
//
// The font is DiscWright's window's to choose, and is written into the
// page's style. ShaMana999, discussion 352, 30 December 2026, wanted it
// changed from the page a menu is arranged in and shown at once, and not in
// another window with the page opened again.
//
// Said beside the design as menuFont, as the letters' colour is, with the
// sizes DiscWright writes that font at: faces drawn at one size are not one
// size to the eye. Only from that page and to the menu Try it opens. A disc
// is written in whatever the window then has.

// The same six as DiscWright's own list, asked for the same way: see MenuFonts.
var FONTS_OF_A_MENU = [
    { says: "Tahoma", asks: "Tahoma, sans-serif" },
    { says: "Verdana", asks: "Verdana, Tahoma, sans-serif" },
    { says: "Trebuchet MS", asks: "'Trebuchet MS', Tahoma, sans-serif" },
    { says: "Georgia", asks: "Georgia, 'Times New Roman', serif" },
    { says: "Times New Roman", asks: "'Times New Roman', serif" },
    { says: "Courier New", asks: "'Courier New', monospace" }
];

// How a font is asked for, or nothing for one that is not in the list.
function howAFontIsAskedFor(says) {
    var at;

    for (at = 0; at < FONTS_OF_A_MENU.length; at++) {
        if (FONTS_OF_A_MENU[at].says === says) {
            return FONTS_OF_A_MENU[at].asks;
        }
    }

    return "";
}

// A font as the page may say it: one of the list with its two sizes, or no
// name at all, which is the font the page was written in when that is a file
// of somebody's own. Nothing for anything else.
function theFontOf(given) {
    if (!given || typeof given !== "object" || typeof given.says !== "string") {
        return null;
    }

    // Somebody's own has sizes only from a page that knows them.
    if (given.says === "" && !(Number(given.heading) > 0)) {
        return { says: "" };
    }

    return given.says !== "" && howAFontIsAskedFor(given.says) === "" ? null
        : { says: given.says, heading: aNumberWithin(given.heading, 6, 80, 15), button: aNumberWithin(given.button, 6, 80, 12) };
}

// The rules that write the menu in the font chosen and at its sizes, over what
// the page was written in. A font of somebody's own is asked for already.
function theRulesOfTheFont(design) {
    var font = design ? theFontOf(design.menuFont) : null;

    return !font || !(font.heading > 0) ? ""
        : (font.says === "" ? "" : "body { font-family: " + howAFontIsAskedFor(font.says) + "; }\n")
            + "h1 { font-size: " + font.heading + "px; line-height: " + theHeadingLineOf(font.heading) + "px; }\n"
            + ".btn { font-size: " + font.button + "px; }\n";
}
