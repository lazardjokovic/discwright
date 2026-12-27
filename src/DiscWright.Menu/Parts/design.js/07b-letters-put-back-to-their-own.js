// ------------------------------------------- letters put back to their own
//
// The colour of the menu's letters is DiscWright's window's to choose, and
// is written into the page's style. The page that arranges changes it in one
// place only: Start again takes a pale panel away, and dark letters chosen
// for it could not be read on the dark one a menu comes with. Found on
// 27 December 2026 trying the templates, Slate and Parchment.
//
// Said beside the design as menuInk, as the heading is: the colour the page
// was opened with, or nothing for the letters' own. Only there. The window
// takes it, and a disc is written in whatever the window then has.

var LETTERS_OWN = { heading: "#DFE9EE", buttons: "#CBD6DB", hints: "#5E727A", notes: "#8FA3AA" };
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

// The rules that put the letters back in their own colours over the ones the
// page was written in, and none at all unless the design says so. A button
// that cannot be pressed keeps its look under the arrow keys, which the
// page's own order of rules gave it.
function theRulesOfLettersPutBack(design) {
    var ring;

    if (!design || design.menuInk !== "") {
        return "";
    }

    ring = " { border-color: " + LETTERS_OWN.heading + "; box-shadow: inset 0 0 0 1px " + LETTERS_OWN.heading + "; }\n";

    return "body { color: " + LETTERS_OWN.heading + "; }\n"
        + ".btn, #whereSays { color: " + LETTERS_OWN.buttons + "; }\n"
        + ".hint { color: " + LETTERS_OWN.hints + "; }\n"
        + "#stillWanted, #addOnNote, #whereNote { color: " + LETTERS_OWN.notes + "; }\n"
        + ".btn[data-keys]" + ring
        + ".btn.dead[data-keys] { border-color: #1A2429; box-shadow: none; }\n"
        + "#mute[data-keys], #discManual[data-keys], #discExtras[data-keys], #openDisc[data-keys], #tuck[data-keys], #shut[data-keys]" + ring;
}

