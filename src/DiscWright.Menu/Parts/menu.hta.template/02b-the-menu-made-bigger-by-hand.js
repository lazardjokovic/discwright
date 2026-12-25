// ----------------------------------- the menu made bigger or smaller by hand
//
// Ctrl with + or - or the wheel makes the menu a size bigger or smaller, and
// Ctrl with 0 puts it back to the size it opened at, as in every browser.
// xniwo, discwright#98, 25 December 2026: "Perhaps even a hotkey on a
// finished menu could be used to scale in or out on any monitor". Which size
// comes next, and that it is never one the screen has no room for, is
// menu.js's to say: see theNextSizeOfTheMenu.
//
// The engine zooms a page by the same keys itself. That made its inside
// another size, keepTheMenuFillingItsWindow put it right a moment later, and
// nothing came of it but a flicker. So the keys are kept from it, whether or
// not there is another size to go to.

// Answers whether the key was one of these, which nothing else is to hear.
function aKeyChangedTheSize(e) {
    var what = whatAKeyDoesToTheSize(e.keyCode, e.ctrlKey, e.altKey);

    if (!what || ARRANGING) {
        return false;
    }

    makeTheMenu(what);

    return true;
}

function theWheelChangedTheSize(e) {
    if (!e || !e.ctrlKey || ARRANGING) {
        return false;
    }

    makeTheMenu(e.wheelDelta < 0 ? "smaller" : "bigger");

    return true;
}

function makeTheMenu(what) {
    makeTheMenuThisBig(what === "back"
        ? howBigItOpensHere()
        : theNextSizeOfTheMenu(DRAWN_AT, what === "bigger", screen.availWidth, screen.availHeight, howMuchWindowsScales(screen.deviceXDPI), 760, 480));
}

// The window round it goes with it, about its own middle. Not while it waits
// off the screen for its shape. What is measured is the inside, and what is
// asked for is the frame round it, so the frame is what is between them.
function makeTheMenuThisBig(size) {
    var inside = document.documentElement, was = DRAWN_AT, wide, high, frameWide, frameHigh, left, top;

    if (size === DRAWN_AT || (typeof WAITING_TO_BE_DRAWN !== "undefined" && WAITING_TO_BE_DRAWN)) {
        return;
    }

    try {
        wide = Math.round(760 * size);
        high = Math.round(480 * size);
        frameWide = Math.max(0, window.outerWidth - inside.clientWidth) || 0;
        frameHigh = Math.max(0, window.outerHeight - inside.clientHeight) || 0;
        left = whereAGrownWindowGoes(window.screenX, inside.clientWidth + frameWide, wide + frameWide, screen.availWidth);
        top = whereAGrownWindowGoes(window.screenY, inside.clientHeight + frameHigh, high + frameHigh, screen.availHeight);

        window.resizeTo(wide + frameWide, high + frameHigh);
        window.moveTo(left, top);
    } catch (cannotSize) {
        return;
    }

    DRAWN_AT = size;
    WINDOW_WIDE = wide;
    WINDOW_HIGH = high;
    drawTheMenuAtItsSize();

    // Without its shape made bigger it goes back to the size it was, rather
    // than show a corner of itself.
    if (!cutTheWindowAgain() && size > was) {
        makeTheMenuThisBig(was);
    }
}

// A window cut to its border's shape, or round at its corners, is cut again
// when it is another size, since the shape was made for the size it was.
// Answers whether the window is as it should be: any without a shape is.
function cutTheWindowAgain() {
    return !DESIGNED || !theWindowIsCut(DESIGN, DISC.look) || cutTheWindowToItsShape();
}
