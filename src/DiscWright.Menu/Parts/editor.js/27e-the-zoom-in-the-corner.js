// ----------------------------------------------- the zoom in the corner

// How big the menu is drawn while it is arranged, in the bottom right corner,
// under the tools and never scrolled with them. It was along the top as
// "Drawn at", with the same 100%, 125% and 150% in the same place that
// Preview on has the scalings of a screen. xniwo, discwright#98, 25 December
// 2026: "this may confuse some people as to what the options are for.
// Relocating either may help, given most editing software often uses a zoom
// in a bottom left or right corner".
function edTheZoom() {
    var sizes = arranging.sizes, at = edWhichSizeItIs();

    return "<div class=\"edRow\"><label title=\"How big the menu is drawn while you arrange it. The disc's menu is not changed by it.\">Zoom</label>"
        + edB("&#8211;", "edZoomBy(-1)", false, at <= 0) + "<b>" + aSizeInWords(arranging.size) + "</b>"
        + edB("+", "edZoomBy(1)", false, at >= sizes.length - 1)
        + edB("Fit", "edFitTheMenu()", false, arranging.size === arranging.fits && !arranging.menuMoved)
        + edB("<span title=\"Every panel back in its column, the columns open and at their edges, and the menu in the middle at the size that fits. Your design is not touched.\">All back</span>",
            "edPutItAllBack()", false, !edIsAnythingMoved() && arranging.size === arranging.fits) + "</div>";
}

// Which of the sizes it is drawn at, counted from the smallest.
function edWhichSizeItIs() {
    var at, nearest = 0;

    for (at = 0; at < arranging.sizes.length; at++) {
        nearest = arranging.sizes[at] <= arranging.size ? at : nearest;
    }

    return nearest;
}

function edZoomBy(steps) {
    var at = edWhichSizeItIs() + steps;

    if (at >= 0 && at < arranging.sizes.length) {
        edResize(arranging.sizes[at]);
    }
}

// Ctrl with + and -, and with 0 for the one that fits.
function edZoomByAKey(what) {
    if (what !== "back") {
        edZoomBy(what === "bigger" ? 1 : -1);
    } else if (arranging.size !== arranging.fits || arranging.menuMoved) {
        edFitTheMenu();
    }
}

// The sizes this window has room for, and the one that fits it best, looked
// up again when the screen changes.
function edLookWhichSizesFit() {
    var room = edRoomNow();

    arranging.sizes = theSizesThatFit(room.wide, room.high, room.tools);
    arranging.fits = theSizeToArrangeAt(room.wide, room.high, room.tools);
}

// There only with a size to choose, and not while a screen is looked at,
// where nothing is zoomed.
function edIsTheZoomThere() {
    return (arranging.sizes.length > 1 || edIsAnythingMoved()) && !arranging.preview;
}

function edDrawTheZoom() {
    el("edZoom").style.display = edIsTheZoomThere() ? "block" : "none";
    el("edZoom").innerHTML = edIsTheZoomThere() ? edTheZoom() : "";
}
