// The small buttons a menu has: what a design calls each, and what the page
// does. The first five sit in the row; the last two are the window's own,
// on a menu with no frame. The owner, 6 December 2026: "what about each
// icon to be customizable like minimaze, x, sound icon etc?"
var ICONS_OF_A_MENU = [
    { name: "sound", id: "mute" },
    { name: "check", id: "sums" },
    { name: "manual", id: "discManual" },
    { name: "extras", id: "discExtras" },
    { name: "open", id: "openDisc" },
    { name: "minimise", id: "tuck", ofTheWindow: true },
    { name: "close", id: "shut", ofTheWindow: true }
];

// How big a small button is drawn when it wears a picture and nobody said:
// the box it has always had.
function howBigAnIconComes(ofTheWindow) {
    return ofTheWindow ? 24 : 30;
}

// Whether a small button was put somewhere of its own, apart from the row
// or the pair it would sit in.
function sitsApart(icon) {
    return !!icon && typeof icon.left === "number" && typeof icon.top === "number";
}

// One small button as a design has it, tidied: the picture it wears, the
// one under the pointer, the one for when it is off, how big, and where it
// sits when it sits apart. Null when it says nothing a page would draw.
// What comes out can be handed back in and comes out the same.
function anIconOfTheDesign(given, ofTheWindow, anywhere) {
    var icon, size, apart;

    if (!given || typeof given !== "object") {
        return null;
    }

    icon = { picture: aFileOfTheDesign(given.picture, anywhere), pictureLit: "", pictureOff: "", size: 0 };

    // The other two are other faces of the first: with no first there is
    // no button drawn by picture at all.
    if (icon.picture) {
        icon.pictureLit = aFileOfTheDesign(given.pictureLit, anywhere);
        icon.pictureOff = aFileOfTheDesign(given.pictureOff, anywhere);

        // Nought is the size it comes in, and stays nought: tidied a second
        // time it used to come out sixteen, the least a size may be.
        icon.size = !given.size ? 0 : aNumberWithin(given.size, 16, 64, 0);
    }

    apart = sitsApart(given);

    if (apart) {
        size = icon.size || howBigAnIconComes(ofTheWindow);
        icon.left = aNumberWithin(given.left, 0, STAGE_WIDE - size, 0);
        icon.top = aNumberWithin(given.top, 0, STAGE_HIGH - size, 0);
    }

    return icon.picture || apart ? icon : null;
}

// Every small button a design says something of, by name, or null.
function theIconsOfTheDesign(given, anywhere) {
    var icons = null, at, icon;

    if (!given || typeof given !== "object") {
        return null;
    }

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        icon = anIconOfTheDesign(given[ICONS_OF_A_MENU[at].name], ICONS_OF_A_MENU[at].ofTheWindow === true, anywhere);

        if (icon) {
            icons = icons || {};
            icons[ICONS_OF_A_MENU[at].name] = icon;
        }
    }

    return icons;
}

// What a design says of the small button the page calls this, or null.
function theIconThePageCalls(design, id) {
    var at;

    for (at = 0; design && design.icons && at < ICONS_OF_A_MENU.length; at++) {
        if (ICONS_OF_A_MENU[at].id === id) {
            return design.icons[ICONS_OF_A_MENU[at].name] || null;
        }
    }

    return null;
}

// Whether the small button the page calls this sits apart from its row.
function anIconSitsApart(design, id) {
    return sitsApart(theIconThePageCalls(design, id));
}

