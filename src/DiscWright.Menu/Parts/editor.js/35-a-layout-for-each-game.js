// ------------------------------------------- a layout for each game

// Whether what is moved on a game's screen is for every game or for that one
// alone. xniwo, discwright#98, asked for a layout for each game, and the
// owner agreed to this on 31 December 2026: chosen at the top, on a game's
// screen, and colours and letters stay the whole menu's.
//
// How a game's own places come to the front on its screen is design.js's:
// see putThePlacesInFront.

// How wide the strip has to be to hold this as well, beside all of the rest:
// measured with the longest name it says, which is cut at 18 letters.
var ED_ALL_WITH_A_LAYOUT = 1720;

function theStripHoldsTheLayout(wide, games) {
    return wide >= ED_ALL_WITH_A_LAYOUT + 14 * (String(games).length - 1);
}

function edThisGameHasItsOwn() {
    return theOwnPlacesAt(theDesign(), edTheGameInSight()) >= 0;
}

// The choice, on a game's screen of a disc with several. Going back drops
// what was arranged for that game, so it is asked there and then.
function edWhoTheLayoutIsFor() {
    var game = DISC.games && DISC.games.length > 1 && theScreenShowing() !== "chooserScreen" ? DISC.games[edTheGameShown()] : null, own;

    if (!game) {
        return "";
    }

    own = edThisGameHasItsOwn();

    if (own && arranging.dropping === edTheGameInSight()) {
        return "<label>Drop its own layout?</label>" + edB("Drop it", "edLayThisGameOut(false)") + edB("Keep it", "edAskToDropTheLayout(false)");
    }

    return "<label title=\"" + edPlain(edWhoItIsForInWords(false)) + "\">Layout for</label>"
        + edB("All games", own ? "edAskToDropTheLayout(true)" : "edSayOnly(edWhoItIsForInWords(false))", !own)
        + edB("Only " + edPlain(aNameCutShort(String(game.name || ""), 18)), "edLayThisGameOut(true)", own);
}

function edWhoItIsForInWords(own) {
    return own ? "What is moved or stretched here now is for this game's screen alone. Colours, letters and pictures are still the whole menu's."
        : "What is moved here moves on every game's screen, but for a game with a layout of its own.";
}

function edAskToDropTheLayout(asked) {
    arranging.dropping = asked ? edTheGameInSight() : "";
    edDrawTools();
}

function edLayThisGameOut(itsOwn) {
    var game = edTheGameInSight();

    arranging.dropping = "";

    if (itsOwn !== edThisGameHasItsOwn()) {
        edDo(function (design) { layOneGameOut(design, game, itsOwn); });
    }

    edDrawTools();
    edSayOnly(edWhoItIsForInWords(itsOwn));
}
