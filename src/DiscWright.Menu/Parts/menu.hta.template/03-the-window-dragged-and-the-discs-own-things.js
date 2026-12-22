// Where the pointer was when the window was taken hold of, and where the
// window was, or null while nothing is held.
var held = null;

function takeHoldOfTheWindow() {
    var e = window.event;
    var pressed = e && DESIGNED ? throughAPictureOnTop(e.srcElement, e.clientX, e.clientY) : e && e.srcElement;

    // Only the left button, and never from something that is pressed for
    // its own sake: a button dragged by mistake must still be a button, and
    // a list's scrollbar must still scroll the list.
    if (!e || e.button !== 1 && e.button !== 0 || isSomethingToPress(pressed)
            || isOnAScrollBar(pressed, e.clientX, DRAWN_AT)) {
        return;
    }

    held = { x: e.screenX, y: e.screenY, left: window.screenLeft, top: window.screenTop };

    // So the picture goes on hearing the pointer when it gets ahead of the
    // window, which it does on the first move of every drag.
    document.getElementById("stage").setCapture();
}

function moveTheWindow() {
    var e = window.event;

    if (!held || !e) {
        return;
    }

    var to = whereADragLeavesTheWindow(held, e.screenX, e.screenY);

    try {
        window.moveTo(to.left, to.top);
    } catch (cannotMove) {
        // Nothing turns on it: a window that will not move is still a menu.
    }
}

function letGoOfTheWindow() {
    if (held) {
        held = null;

        try {
            document.getElementById("stage").releaseCapture();
        } catch (notHeld) {
        }
    }
}

// The button that opens the disc in Explorer, when the disc was made with
// one. In a preview too, where pressing it says why nothing opens.
function showTheWayIntoTheDisc() {
    if (thereIsAButtonThatOpensTheDisc(DISC.look)) {
        document.getElementById("openDisc").style.display = "block";
    }
}

// The disc's own manual and extras as small buttons, on the main menu and
// nowhere else, and the corner laid out again around them.
function showTheDiscsOwn(onTheListOfGames) {
    document.getElementById("discManual").style.display =
        aSmallButtonForTheDiscsOwnShows(DISC.look, DISC.manual, DISC.games.length, onTheListOfGames, "manual") ? "block" : "none";
    document.getElementById("discExtras").style.display =
        aSmallButtonForTheDiscsOwnShows(DISC.look, DISC.extras, DISC.games.length, onTheListOfGames, "extras") ? "block" : "none";

    placeTheCornerButtons();
}

function openTheDiscItself() {
    if (aCopyIsReadingTheDisc()) {
        return;
    }

    var wrong = openTheFolder(theTopOfTheDisc(theDisc()));

    if (wrong) {
        alert(wrong);
    }
}

function wearTheRightIcon() {
    try {
        discwright.icon = onTheDisc(theDisc(), DISC.icon);
    } catch (cannotSetIt) {
        // Nothing turns on it. A window with the wrong icon still works.
    }
}

