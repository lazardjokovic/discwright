// ------------------------------------------------ the strip along the top

// How the menu is looked at while it is arranged, which is the same whatever
// is chosen, along the top with Undo, Redo and Try it. xniwo,
// discwright#98, 20 December 2026: "That way you can lock the positions of
// most editor options. This prevents a user having to scroll up and down too
// often."
function edTheStrip() {
    var bits = [edTheScreens()];

    if (arranging.preview) {
        return edThePreviewsStrip();
    }

    if (theStripHoldsAll(edTheStripsWidth())) {
        bits.push(edHowTheScreensArePlaced());
    }

    bits.push(edTheSizes());

    if (theStripHoldsAll(edTheStripsWidth())) {
        bits.push(edTheGridsTools());
        bits.push(edTheMessagesTools());
    }

    return edBitsInARow(edUndoRedoAndTryIt() + edB("Preview on...", "edPreviewOnAScreen()"), bits);
}

function edTheStripsWidth() {
    return arranging.desk ? arranging.desk.wide / arranging.desk.tools : 0;
}

// The first in the strip bigger than the rest, a line between one and the
// next, and nothing where one has nothing to offer.
function edBitsInARow(first, bits) {
    var html = "<span class=\"edBit edFirst\">" + first + "</span>", at, last = -1;

    for (at = 0; at < bits.length; at++) {
        last = bits[at] ? at : last;
    }

    for (at = 0; at < bits.length; at++) {
        if (bits[at]) {
            html += "<span class=\"edBit" + (at === last ? " edLast" : "") + "\">" + bits[at] + "</span>";
        }
    }

    return html;
}

// Undo, Redo and Try it, bigger than the other tools and always in view:
// Try it in the colour of a part chosen, as the one that shows the menu.
function edUndoRedoAndTryIt() {
    return edB("Undo", "edUndo()", false, arranging.undo.length === 0) + edB("Redo", "edRedo()", false, arranging.redo.length === 0)
        + "<a class=\"edB go\" href=\"#\" onclick=\"edTryIt(); return false;\">Try it</a>";
}

// Which screen is in sight, on a disc of several games.
function edTheScreens() {
    return !(DISC.games.length > 1) ? "" : edB("The main menu", "edShow('chooser')", theScreenShowing() === "chooserScreen")
        + edB("A game's screen", "edShow('game')", theScreenShowing() !== "chooserScreen");
}

// Whether the two screens share their places. What that means is said under
// the menu when it is changed, and on the word itself.
function edHowTheScreensArePlaced() {
    return !(DISC.games.length > 1) ? "" : "<label title=\"" + edHowThePlacesAreSaid(false) + "\">Placed</label>"
        + edB("Together", "edPlaceTheScreensApart(false); edSayOnly(edHowThePlacesAreSaid(false))", !theDesign().onAGame)
        + edB("Each its own way", "edPlaceTheScreensApart(true); edSayOnly(edHowThePlacesAreSaid(true))", !!theDesign().onAGame);
}

// What sharing them or not means, for the screen in sight.
function edHowThePlacesAreSaid(apart) {
    return !apart
        ? "The main menu and a game's screen share their places: a part moved on one moves on the other."
        : "The panel, the heading, the list and its bar, the buttons under it, the small buttons and the disc's message are moved here for "
            + (theScreenShowing() === "chooserScreen" ? "the main menu only." : "the games' screens only.")
            + " The border, the pictures and how the buttons look are the same on both. Together again keeps the places of the screen in sight.";
}

// The sizes the screen has room for, when there is more than one.
function edTheSizes() {
    var sizes = arranging.sizes, html = "", at;

    if (sizes.length > 1) {
        html += "<label>Drawn at</label>";

        for (at = 0; at < sizes.length; at++) {
            html += edB(aSizeInWords(sizes[at]), "edResize(" + sizes[at] + ")", sizes[at] === arranging.size);
        }
    }

    return html;
}

// The grid, which says under the menu what it does when it is turned on.
function edTheGridsTools() {
    return "<label title=\"" + edWhatTheGridDoes() + "\">Grid</label>" + edB("Off", "edGrid(0); edSayOnly('')", !(arranging.grid > 0))
        + edB("Points", "edGrid(" + GRID_EVERY + ", 'points'); edSayOnly(edWhatTheGridDoes())", arranging.grid > 0 && arranging.gridAs !== "squares")
        + edB("Squares", "edGrid(" + GRID_EVERY + ", 'squares'); edSayOnly(edWhatTheGridDoes())", arranging.grid > 0 && arranging.gridAs === "squares")
        + (arranging.grid > 0 ? edB("Fainter", "edGridFaint(" + !arranging.gridFaint + ")", arranging.gridFaint) : "");
}

function edWhatTheGridDoes() {
    return "Every " + GRID_EVERY + " pixels. A part dragged or stretched lands on it, unless an edge"
        + " or another part pulls it first. The arrow keys still go a pixel at a time, and with Shift one step of the grid.";
}

function edTheMessagesTools() {
    return "<label title=\"Whether the disc's message is shown here only while it is the part chosen, or always.\">Message</label>"
        + edB("When chosen", "edShowTheMessage(false)", !arranging.messageShown) + edB("Always", "edShowTheMessage(true)", arranging.messageShown);
}

// What a strip too short for all of it leaves, with the menu's parts, each
// on a line of its own.
function edWhatTheStripLeaves() {
    var bits, html = "", at;

    if (theStripHoldsAll(edTheStripsWidth())) {
        return "";
    }

    html += "<h3>While arranging</h3>";
    bits = [edHowTheScreensArePlaced(), edTheGridsTools(), edTheMessagesTools()];

    for (at = 0; at < bits.length; at++) {
        html += bits[at] ? "<div class=\"edRow edSizes\">" + bits[at] + "</div>" : "";
    }

    return html;
}
