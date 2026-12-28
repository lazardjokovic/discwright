// The icon, set from here as well as asked for in the tag above.
//
// An HTA does not resolve a relative icon path, and a disc has no idea which
// letter it will be given, so the attribute alone leaves this window wearing
// Windows' default. The absolute path comes from the page's own address, the
// same way the launcher at the top of the disc finds the menu.
// The window sized again, now that there is a body to measure.
//
// The head above asks for 760 by 480 so that mshta does not show its own
// default window first, and that is the outer size: the title bar comes out
// of it, and the bottom of the stage was under the frame by about 38 pixels
// on a real disc. The arithmetic is in menu.js, where cscript can check it.
function fitTheWindow(whereItIs) {
    try {
        // The document's client size, not the body's. Everything on this page
        // is positioned absolutely, so the body has no height of its own in
        // standards mode and answered 0: measured, that asked for a window
        // 960 tall, twice the stage.
        var viewport = document.documentElement && document.documentElement.clientHeight
            ? document.documentElement
            : document.body;
        var fit = sizeToShowAllOf(WINDOW_WIDE, WINDOW_HIGH, viewport.clientWidth, viewport.clientHeight);

        window.resizeTo(fit.width, fit.height);

        // Not while it waits off the screen for its shape.
        if (!SHAPED && whereItIs !== true) {
            window.moveTo(
                Math.max(0, Math.floor((screen.availWidth - fit.width) / 2)),
                Math.max(0, Math.floor((screen.availHeight - fit.height) / 2)));
        }
    } catch (cannotSize) {
        // Nothing turns on it. A window with its bottom under the frame still
        // works, which is how every disc before this one worked.
    }
}

// The menu drawn at its size. By a transform and not by zoom, as the
// arranging page draws it, so that nothing inside the menu is laid out
// again: every part keeps its own pixels and the drawing alone is bigger.
function drawTheMenuAtItsSize() {
    var stage = document.getElementById("stage");

    stage.style.msTransformOrigin = "0 0";
    stage.style.msTransform = DRAWN_AT === 1 ? "" : "scale(" + DRAWN_AT + ")";

    if (DESIGNED) {
        theLinesFollow(DRAWN_AT);
    }
}

// Once a second: the menu drawn again to fill its window, when Windows has
// made the window another size under it. See theWindowWasMadeAnotherSize.
// Not while the window waits off the screen for its shape.
//
// The window is left the size Windows made it, and what is inside it now is
// what the page asks of it from here on. Fitting the window round the menu
// again, as it is fitted when it opens, went round in circles on the test
// machine on 22 December 2026: after the scaling changed, a window asked
// for one size measured another inside, every time, and the menu shrank a
// little each second until it was half its size.
//
// A window with a shape kept the one it had, made for the size it was: on
// the test machine, 25 December 2026, it showed a corner of the menu after
// the scaling went up, and the page's edge round it after it went down.
function keepTheMenuFillingItsWindow() {
    var inside = document.documentElement;

    if ((typeof WAITING_TO_BE_DRAWN !== "undefined" && WAITING_TO_BE_DRAWN)
            || !theWindowWasMadeAnotherSize(inside.clientWidth, inside.clientHeight, WINDOW_WIDE, WINDOW_HIGH)) {
        return;
    }

    DRAWN_AT = theSizeThatFillsIt(inside.clientWidth, inside.clientHeight, 760, 480);
    WINDOW_WIDE = inside.clientWidth;
    WINDOW_HIGH = inside.clientHeight;
    drawTheMenuAtItsSize();
    cutTheWindowAgain();
}

// The list against the edge somebody chose. The panel is drawn on the right
// by its own rule, so there is only the other case to do anything about.
function putTheListOnItsSide() {
    if (!listIsOnTheLeft(DISC.look)) {
        return;
    }

    var panel = document.getElementById("panel");

    panel.style.right = "auto";
    panel.style.left = "0px";
}

// The line the disc talks on, in the bottom corner away from the panel, on
// a menu nobody arranged: see theCornerTheLineTakes for why it is not under
// the buttons. An arranged menu carries design.js, which does the same from
// the same corner and is asked instead. The panel holds the line, so it is
// placed from the panel's corner, and it brings the panel's own colour
// along behind its words, as any part off the panel does.
function putTheLineInItsCorner() {
    var panel = document.getElementById("panel");
    var under = document.getElementById("underAll");

    THE_LINES_CORNER = theCornerTheLineTakes(panel.offsetLeft, panel.offsetWidth, false, cornerIsAtTheBottom(DISC.look));

    if (THE_LINES_CORNER === null) {
        return;
    }

    under.className = "inItsCorner";
    under.style.left = (THE_LINES_CORNER.left - panel.offsetLeft) + "px";
    under.style.top = (THE_LINES_CORNER.top - panel.offsetTop) + "px";
    under.style.width = THE_LINES_CORNER.width + "px";
}

// Where the line has a place of its own, or nothing while it is under the
// buttons: the design's, on an arranged menu, and its corner on any other.
function whereTheLineIs() {
    if (DESIGNED && DESIGN) {
        return theLineSitsApart(DESIGN) ? DESIGN.line : null;
    }

    return THE_LINES_CORNER;
}

// The small buttons that are showing, in a row in their corner. Only the
// ones showing are counted, so the corner never has a gap where a control
// would be: a disc with a check and no music has the check where the music
// goes. Where each lands is menu.js's to say, where cscript can hold it.
var CORNER_BUTTONS = ["mute", "sums", "discManual", "discExtras", "openDisc"];

function placeTheCornerButtons() {
    var showing = [], i, button, at;

    for (i = 0; i < CORNER_BUTTONS.length; i++) {
        button = document.getElementById(CORNER_BUTTONS[i]);

        // One a design put somewhere of its own is not in the row.
        if (button && button.style.display === "block" && !(DESIGNED && anIconSitsApart(DESIGN, CORNER_BUTTONS[i]))) {
            showing.push(button);
        }
    }

    for (i = 0; i < showing.length; i++) {
        at = whereACornerButtonGoes(DISC.look, i, showing.length, DESIGN);
        showing[i].style.left = at.left + "px";
        showing[i].style.top = at.top + "px";
    }
}

// A menu with no frame has no title bar, and so no cross to close it by and
// nothing to take hold of. It gets a cross of its own in the top right
// corner, where every window keeps one, and is moved by its picture.
function showTheWindowsOwnWayOut() {
    if (!theWindowHasNoFrame(DISC.look)) {
        return;
    }

    var down = howFarDownTheWindowsButtonsSit(DISC.look, DESIGN) + "px";

    document.getElementById("shut").style.top = down;
    document.getElementById("tuck").style.top = down;
    document.getElementById("shut").style.display = "block";
    document.getElementById("tuck").style.display = "block";

    // Back where it was when it is the window in front again: see tuckAway.
    window.onfocus = function () {
        bringBack(window);
    };

    // Clear of the cross, when the list is the thing under it.
    document.getElementById("panel").style.paddingTop = howFarDownTheListStarts(DISC.look) + "px";

    // Somebody arranging the menu moves its parts by the picture, not the window.
    if (ARRANGING) {
        return;
    }

    var stage = document.getElementById("stage");

    stage.onmousedown = takeHoldOfTheWindow;
    stage.onmousemove = moveTheWindow;
    stage.onmouseup = letGoOfTheWindow;
    stage.onlosecapture = letGoOfTheWindow;
}

