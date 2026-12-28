
// ------------------------------------- a panel that fades to one side
//
// The panel was one colour from edge to edge, so on a picture it was always a
// box with a hard side. xniwo, discwright#98, 28 December 2026, asked for one
// that fades out to one side, as the menus of old installers had.
//
// It is drawn as a picture of no size, an SVG written into the style: the
// menu's engine has no gradients of its own, not even in this mode, and does
// draw these. An engine too old for that has the whole colour, as before.

// The sides a panel can fade to, by what they are called in a design.
var SIDES_A_PANEL_FADES_TO = ["left", "right", "top", "bottom"];

// How much of the panel the fade takes until somebody says, in hundredths,
// and the least it takes: under ten it is an edge again.
var A_PANEL_FADES_OVER = 50;
var A_PANEL_FADES_OVER_AT_LEAST = 10;

// What a design's file says of it put on the panel: nothing at all for a
// panel that does not fade, so one nobody faded is written as it always was.
function howThePanelFades(panel, given) {
    var at;

    for (at = 0; at < SIDES_A_PANEL_FADES_TO.length; at++) {
        if (given && given.fadeTo === SIDES_A_PANEL_FADES_TO[at]) {
            panel.fadeTo = SIDES_A_PANEL_FADES_TO[at];
            panel.fadeOver = aNumberWithin(given.fadeOver, A_PANEL_FADES_OVER_AT_LEAST, 100, A_PANEL_FADES_OVER);
        }
    }

    return panel;
}

function thePanelFades(design) {
    return !!(design && design.panel && howThePanelFades({}, design.panel).fadeTo);
}

// The panel's colour as that picture. Five steps along a curve rather than
// one straight line, whose two ends can be seen as lines of their own.
function aPanelsFadeAsAPicture(panel) {
    var side = panel.fadeTo, over = panel.fadeOver / 100, share = panel.opacity / 100, stops = "", at, along;
    var ends = side === "left" ? "x1='0' y1='0' x2='1' y2='0'" : side === "right" ? "x1='1' y1='0' x2='0' y2='0'"
        : side === "top" ? "x1='0' y1='0' x2='0' y2='1'" : "x1='0' y1='1' x2='0' y2='0'";

    for (at = 0; at <= 4; at++) {
        along = at / 4;
        stops += "<stop offset='" + aShortNumber(along * over) + "' stop-color='" + panel.colour + "' stop-opacity='"
            + aShortNumber(share * along * along * (3 - 2 * along)) + "'/>";
    }

    return "url(\"data:image/svg+xml," + encodeURIComponent("<svg xmlns='http://www.w3.org/2000/svg' width='100%' height='100%' viewBox='0 0 100 100' preserveAspectRatio='none'>"
        + "<linearGradient id='f' " + ends + ">" + stops + "</linearGradient><rect width='100' height='100' fill='url(#f)'/></svg>").replace(/'/g, "%27").replace(/\(/g, "%28").replace(/\)/g, "%29") + "\")";
}

function aShortNumber(number) {
    return String(Math.round(number * 1000) / 1000);
}
