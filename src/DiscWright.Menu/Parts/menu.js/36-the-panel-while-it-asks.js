// ===========================================================================
// The panel while the menu asks something: where a game goes, or whether it
// is to be uninstalled.
//
// The page that asks is drawn in the panel, and a design can make the panel
// any height that Install and Play fit in. The page needs more, some 300
// pixels, and the panel does not cut off what runs past its foot: on a panel
// of 164 the page's own Install stood under the end of the menu, where nobody
// could press it. Seen on the test machine, 23 December 2026. A menu made
// before any game was installed from this page has such a panel and nobody
// was ever told, so the panel makes room for as long as the page is up.

// Where the panel stands and how high it is while it asks. ends is where the
// last of the page is, from the panel's top; menuHigh is the menu's height.
//
// As it is, when the page fits in what of it is on the menu. Otherwise as
// high as the page and the room every panel keeps under its last button,
// down to the foot of the menu first and up from there for the rest.
function thePanelWhileItAsks(top, high, ends, menuHigh) {
    var shows = Math.min(high, menuHigh - top), tall;

    if (ends + 8 <= shows) {
        return { top: top, high: high };
    }

    tall = Math.min(menuHigh, Math.max(high, ends + 28));

    return { top: Math.max(0, Math.min(top, menuHigh - tall)), high: tall };
}
