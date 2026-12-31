// ------------------------------------------- the menu moved about
//
// The rules are in howFarTheMenuGoes. Here is the right button that does it.
// Two quick presses of it, or Fit beside the zoom, put it in the middle. One,
// let go where it was pressed, offers what can be done with a part: see 27n.

// Any press on the page: the list of games shut by one elsewhere, and the
// menu taken hold of by the right button. With the keys shown over it all, a
// press beside them only puts them away.
function edPressedAnywhere() {
    if (arranging.keysShown) {
        edShutTheKeysIfElsewhere(window.event.srcElement);
        return;
    }

    edShutTheGamesIfElsewhere(window.event.srcElement);
    edShutTheFontsIfElsewhere(window.event.srcElement);
    edShutTheOffersIfElsewhere(window.event.srcElement, window.event.button);
    edTakeTheMenu();
}

function edTakeTheMenu() {
    var by = arranging.menuMoved, now = new Date().getTime();

    if (window.event.button !== 2 || arranging.held || arranging.column || arranging.preview || arranging.picking !== null || arranging.fonting !== null) {
        return;
    }

    if (arranging.renaming) {
        edStopRenaming(true);
    }

    arranging.menuHeld = { across: by ? by.across : 0, down: by ? by.down : 0, from: edOnTheWindow(), on: window.event.srcElement, moved: false, again: now - arranging.menuPressed <= A_DOUBLE_CLICK_WITHIN };
    arranging.menuPressed = now;
    el("edGlass").setCapture();
}

function edDragTheMenu() {
    var held = arranging.menuHeld, at, across, down;

    if (!held) {
        return;
    }

    at = edOnTheWindow();
    across = at.x - held.from.x;
    down = at.y - held.from.y;

    if (!held.moved && Math.abs(across) <= 3 && Math.abs(down) <= 3) {
        return;
    }

    held.moved = true;
    el("edGlass").style.cursor = "move";
    edPutTheMenu(howFarTheMenuGoes(held.across + across, held.down + down, edTheDeskAt(arranging.size)));
}

function edLetTheMenuGo() {
    var held = arranging.menuHeld;

    if (!held) {
        return;
    }

    arranging.menuHeld = null;
    el("edGlass").style.cursor = "";

    try {
        el("edGlass").releaseCapture();
    } catch (notHeld) {
    }

    if (held.moved) {
        // A drag is not the first of two presses.
        arranging.menuPressed = 0;
    } else if (held.again) {
        edPutTheMenu(null);
    } else {
        edOfferWhatCanBeDone(held.on, held.from);
        return;
    }

    edDrawTheZoom();
    edKeepTheDesk();
}

function edPutTheMenu(by) {
    arranging.menuMoved = by;
    edPlaceTheDesk(arranging.size);
}

// What Fit does: the size that fits, in the middle.
function edFitTheMenu() {
    arranging.menuMoved = null;
    edResize(arranging.fits);
}

