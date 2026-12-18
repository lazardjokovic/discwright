// ------------------------------------------------------- the install bar
//
// The bar that fills while a game installs, over the disc's message. It was
// one thin line of the same blue-green on every menu, whatever the menu had
// been made to look like. The owner, 18 December 2026: it "should be
// customizable in arrange menu and default templates should have default
// progress bars added to them".
//
// A design may say its two colours, how thick it is and whether its ends
// are round. Where it is, it does not say: it sits over the message and
// goes wherever the message is put. A design that says nothing of it has
// the bar as it always came.

var INSTALL_BAR_COMES = 4;
var INSTALL_BAR_THINNEST = 2;
var INSTALL_BAR_THICKEST = 16;
var INSTALL_BAR_FILLS_IN = "#00BEC8";
var INSTALL_BAR_RUNS_IN = "#1A2429";

// The install bar as a design may have it, or nothing: two colours, a
// thickness that can be seen and does not crowd the message, and its ends.
function theInstallBarOf(given) {
    if (!given || typeof given !== "object") {
        return null;
    }

    return {
        fill: aColourOrNothing(given.fill) || INSTALL_BAR_FILLS_IN,
        track: aColourOrNothing(given.track) || INSTALL_BAR_RUNS_IN,
        height: aNumberWithin(given.height, INSTALL_BAR_THINNEST, INSTALL_BAR_THICKEST, INSTALL_BAR_COMES),
        round: given.round === true
    };
}

// The rules the install bar is drawn by, as the text of a style sheet, or
// nothing for a design that says nothing of it. The page's own script only
// ever shows the bar and sets how far it is filled, so these stand.
function theRulesTheInstallBarWears(design) {
    var bar = design ? design.progress : null, round;

    if (!bar) {
        return "";
    }

    round = bar.round ? " border-radius: " + Math.ceil(bar.height / 2) + "px;" : "";

    return "#restoreBar { height: " + bar.height + "px; background: " + bar.track + "; font-size: 1px; overflow: hidden;" + round + " }\n"
        + "#restoreBarIn { height: " + bar.height + "px; background: " + bar.fill + ";" + round + " }\n";
}
