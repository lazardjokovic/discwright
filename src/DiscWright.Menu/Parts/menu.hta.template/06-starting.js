function start() {
    // Before anything is drawn, so that no button can be pressed in a
    // preview before the script has been told it is one.
    if (!DISC.onADisc) {
        thisIsAPreview();
    }

    drawTheMenuAtItsSize();
    fitTheWindow();

    if (!ARRANGING) {
        window.setInterval(keepTheMenuFillingItsWindow, 1000);
    }

    wearTheRightIcon();
    putTheListOnItsSide();

    // No tune while somebody arranges: it is a tool's window then.
    if (!ARRANGING) {
        startTheMusic();
    }
    loadTheSounds();
    startTheBackground();
    showTheCheck();
    showTheWayIntoTheDisc();
    showTheWindowsOwnWayOut();
    placeTheCornerButtons();
    if (DESIGNED) {
        wearTheDesign();
        takeTheShapeOfTheBorder();
    }

    // With no design, whether or not design.js came: a preview brings it
    // for a menu nobody arranged, and is to look as the disc will.
    if (!DESIGN) {
        putTheLineInItsCorner();
    }

    // Read once, before anything is drawn. A disc of a set draws its button
    // and its line from it. Before the title too, which names a disc of a
    // set and not a whole set that sits on one stick.
    SET = loadTheSet();
    document.title = discTitle(DISC.game, DISC.discNumber, SET ? DISC.discsInSet : 1);

    if (whichScreenToOpenOn(DISC.games) === "chooser") {
        showChooser();
    } else {
        showGame(0);
    }

    // A menu cut to its border's shape is still off the screen: it comes on
    // once the screen just chosen has drawn. See design.js.
    if (DESIGNED) {
        comeOnTheScreenOnceDrawn();
    }

    document.onkeydown = function () { return !aKeyWouldLoadThePageAgain(window.event.keyCode) && !aKeyChangedTheSize(window.event) && !aKeyWasPressed(window.event.keyCode, window.event.repeat); };
    document.onmousewheel = function () { return !theWheelChangedTheSize(window.event) && !theWheelTurnedAList(window.event); };
    theArrowsTurnTheListsAButtonAPress();
    // Through a picture drawn on top, to the button under it.
    document.onmousemove = function () {
        var e = window.event;

        theMouseMoved(e.screenX, e.screenY, DESIGNED ? throughAPictureOnTop(e.srcElement, e.clientX, e.clientY) : e.srcElement);
    };

    // On the way down rather than on the way back up, so the sound of a press
    // comes before what the button does: an alert would otherwise hold it
    // until it was closed, and Exit would close the window before it played.
    // Internet Explorer 8 and older have no such thing, and asking them stopped
    // the page with a script error on every disc opened there; they hear the
    // press on its way up instead.
    if (document.addEventListener) {
        document.addEventListener("click", function (pressed) { aPressWasHeard(pressed.target); }, true);
    } else {
        document.attachEvent("onclick", function () { aPressWasHeard(window.event.srcElement); });
    }

    // Last, when the menu is all there to be arranged.
    if (ARRANGING && typeof startArranging === "function") {
        startArranging();
    }
}

