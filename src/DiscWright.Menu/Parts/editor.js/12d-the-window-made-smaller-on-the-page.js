// ----------------------------------- the window made another size by hand
//
// The rules are in theRoomThereIs. Here is telling somebody's hand on the
// window's edge from what the page asked for and from what Windows does when
// the screen changes, and laying the desk out again in what there is.

// Once Windows says the window is another size. One the page asked for is the
// desk's own, and with the screen changed it was Windows: see
// edKeepTheDeskFillingItsWindow, which also puts right one made too small.
function edTheWindowWasResized() {
    var desk = arranging.desk, inside = document.documentElement, wide = inside.clientWidth, high = inside.clientHeight, itFitted, size, least;

    if (!desk || arranging.asking || edTheRoom() !== arranging.room || !theWindowWasMadeAnotherSize(wide, high, desk.wide, desk.high)) {
        return;
    }

    least = theSmallestWindow(desk.tools);

    if (wide < 200 || high < 100) {
        return;
    }

    itFitted = arranging.size === arranging.fits;
    arranging.windowMade = { wide: Math.max(least.wide, wide), high: Math.max(least.high, high) };
    arranging.windowMadeAt = new Date().getTime();
    edLookWhichSizesFit();
    size = theSizeInThisWindow(arranging.preview ? arranging.preview.size : arranging.size, itFitted && !arranging.preview, arranging.sizes, arranging.fits);

    // Drawn while the edge is still in hand, so the window is not asked to
    // be anything yet.
    arranging.asking = true;

    if (arranging.preview) {
        arranging.preview.size = size;
        edPlaceTheDesk(size);
        edDrawThePreview();
    } else {
        edPlaceTheDesk(size);
        edDrawChosen();
        edDrawTools();
        edSay();
    }

    arranging.asking = false;
}

// What there is room for now, as theRoomThereIs gives it.
function edRoomNow() {
    return theRoomThereIs(arranging.windowMade, screen.availWidth, screen.availHeight);
}

// Where everything is at this size in it.
function edTheDeskAt(size) {
    var room = edRoomNow();

    return theDeskAt(size, room.wide, room.high, room.tools);
}

// A size taken a moment before the screen changed was Windows' doing, and
// one that is a second old is kept for the next page.
function edSettleTheWindow() {
    if (!arranging.windowMadeAt) {
        return;
    }

    if (edTheRoom() !== arranging.room) {
        arranging.windowMade = arranging.windowBefore;
        arranging.windowMadeAt = 0;
    } else if (new Date().getTime() - arranging.windowMadeAt >= 1000) {
        arranging.windowBefore = arranging.windowMade;
        arranging.windowMadeAt = 0;
        edKeepTheDesk();
    }
}

