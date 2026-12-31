// ------------------------------------------- letters put back to light
//
// The colour of the menu's letters is DiscWright's window's to choose, and
// is written into the page's style. The page that arranges changes it too,
// under the heading, since 31 December 2026, and Start again does by itself:
// it takes a pale panel away, and dark letters chosen
// for it could not be read on the dark one a menu comes with. Found on
// 27 December 2026 trying the templates, Slate and Parchment.
//
// Said beside the design as menuInk, as the heading is: the colour the page
// was opened with, one chosen there, or none for the letters' own. Only there. The window takes it, and a disc is written in whatever the window then has.

// The light colour is the heading's own, and is chosen, not left to each
// line's own: a menu nobody chose a colour for has the disc's message in a
// grey made for a dark picture, and over Slate's pale one it was hard to read.
var LETTERS_LIGHT = "#DFE9EE";
var THE_BUTTONS_OWN_LETTERS = "#CBD6DB";
var THE_NOTES_OWN_LETTERS = "#8FA3AA";
var THE_PANELS_OWN = "#060E11";
var LETTERS_CAN_BE_READ_FROM = 4.5;

// How much light a colour gives, 0 to 1, as the web's rules for letters that
// can be read count it.
function theLightOf(colour) {
    var said = aColourOrNothing(colour) || "#000000", share = [0.2126, 0.7152, 0.0722], light = 0, at, one;

    for (at = 0; at < 3; at++) {
        one = parseInt(said.substring(1 + at * 2, 3 + at * 2), 16) / 255;
        light += share[at] * (one <= 0.04045 ? one / 12.92 : Math.pow((one + 0.055) / 1.055, 2.4));
    }

    return light;
}

// Whether letters of a colour are lost on the dark panel a menu comes with:
// under the 4.5 to 1 those same rules ask of small letters. No colour chosen
// is the letters' own, which were made for it.
function areLostOnThePanel(colour) {
    return aColourOrNothing(colour) !== ""
        && (theLightOf(colour) + 0.05) / (theLightOf(THE_PANELS_OWN) + 0.05) < LETTERS_CAN_BE_READ_FROM;
}

// The rules that put the letters in the colour chosen over the one the page was
// written in, and none at all unless the design says one. The small lines are
// a little dimmer, as DiscWright writes them for any colour chosen, and for
// none each line goes back to its own: see MenuLook. A button that cannot be
// pressed keeps its look under the arrow keys, which the page's own order of
// rules gave it.
function theRulesOfLettersPutBack(design) {
    var ink, letters, ring;

    if (!design || typeof design.menuInk !== "string") {
        return "";
    }

    ink = aColourOrNothing(design.menuInk);
    letters = ink || LETTERS_LIGHT;
    ring = " { border-color: " + letters + "; box-shadow: inset 0 0 0 1px " + letters + "; }\n";

    return "body { color: " + letters + "; }\n"
        + ".btn, #whereSays { color: " + (ink || THE_BUTTONS_OWN_LETTERS) + "; }\n"
        + ".hint { color: " + letters + "; color: " + theLettersDimmer(letters) + "; }\n"
        + "#addOnNote, #whereNote { color: " + (ink || THE_NOTES_OWN_LETTERS) + "; " + (ink ? "color: " + theLettersDimmer(ink) + "; " : "") + "}\n"
        + ".btn[data-keys]" + ring
        + ".btn.dead[data-keys] { border-color: #1A2429; box-shadow: none; }\n"
        + "#mute[data-keys], #discManual[data-keys], #discExtras[data-keys], #openDisc[data-keys], #tuck[data-keys], #shut[data-keys]" + ring;
}

function theLettersDimmer(colour) {
    return "rgba(" + parseInt(colour.substring(1, 3), 16) + ", " + parseInt(colour.substring(3, 5), 16) + ", " + parseInt(colour.substring(5, 7), 16) + ", 0.8)";
}

