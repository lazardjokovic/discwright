// ----------------------------------------------------- changing and undoing

// After every change: what it was is kept to go back to, and what it is now
// is saved beside the page.
function edChanged(before) {
    if (before !== undefined && before !== theDesignWritten(theDesign())) {
        // What was said about the last part used was about the menu before this.
        arranging.told = "";
        edDrawLines(null);
        arranging.undo.push(before);
        arranging.redo = [];

        if (arranging.undo.length > 200) {
            arranging.undo.shift();
        }
    }

    edTheFrameFollows();
    wearTheDesign();
    edTheLookFollows();

    // A button another width than the names on a game's screen were cut
    // for: that screen is drawn again, as it is when it is come to. A drag
    // has worn the design all the way, so it is what was last drawn that is
    // asked and not what the width was a moment ago.
    if (edHowWideAButtonIs() !== arranging.cutFor && theScreenShowing() !== "chooserScreen") {
        edDrawAGamesScreen();
        wearTheDesign();
    }

    edDrawChosen();
    edDrawTools();
    edDrawTheOutside();
    edSave();
    edSay();
}

// How wide a button is as the page has it, which is what a name is cut by.
function edHowWideAButtonIs() {
    return DISC.look && DISC.look.buttonWidth !== undefined ? String(DISC.look.buttonWidth) : "";
}

// A game's screen drawn, and how wide a button was when it was. The screen
// cuts the names of its add-ons to that width as it is drawn and not again,
// so a list made wider went on showing names cut for the narrow one until
// the screen was left and come back to. See edChanged.
//
// It is the game shown that is drawn, which is the first until a check's
// Show goes to another's, and then that one while it is looked at.
function edDrawAGamesScreen() {
    showGame(edTheGameShown());
    edShowTheSmallButtons();
    arranging.cutFor = edHowWideAButtonIs();
}

// One change made by a function handed the design.
function edDo(change) {
    var before = theDesignWritten(theDesign());

    change(theDesign());
    edChanged(before);
}

function edUndo() {
    if (arranging.undo.length === 0) {
        return;
    }

    arranging.redo.push(theDesignWritten(theDesign()));
    DISC.design = whatAFileSays(arranging.undo.pop());
    edAfterGoingBack();
}

function edRedo() {
    if (arranging.redo.length === 0) {
        return;
    }

    arranging.undo.push(theDesignWritten(theDesign()));
    DISC.design = whatAFileSays(arranging.redo.pop());
    edAfterGoingBack();
}

function edAfterGoingBack() {
    theDesign();

    // A picture chosen that is no longer there is nothing chosen.
    if (arranging.part.indexOf("picture") === 0 && !theDesign().pictures[Number(arranging.part.substring(7))]) {
        arranging.part = "";
    }

    edChanged();
}

function edSave() {
    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");
        var writing = files.CreateTextFile(onTheDisc(theDisc(), "AUTORUN/design.json"), true, true);

        writing.Write(theDesignWritten(theDesign()));
        writing.Close();
        arranging.unsaved = "";
    } catch (cannotSave) {
        arranging.unsaved = "This could not be saved: " + cannotSave.message;
    }
}

// --------------------------------------------------------------- the keys

function edKey() {
    var e = window.event, key = e.keyCode, step = e.shiftKey ? 10 : 1, from = e.srcElement, box, part = arranging.part, size = whatAKeyDoesToTheSize(key, e.ctrlKey, e.altKey);

    // Not even from a box: it would lose what could be undone.
    if (aKeyWouldLoadThePageAgain(key)) { return false; }

    if (edAKeyWhileTheyAreShown()) { return false; }

    // Typing in a box is typing.
    if (from && from.tagName === "INPUT") {
        if (key === 13) { from.blur(); return false; }
        return true;
    }

    // Nor while the pointer has hold of something: Page Up or an Undo then
    // put another part under it.
    if (arranging.held || arranging.column || arranging.menuHeld) { return false; }

    // What a right click offered is there until something is chosen, or Esc.
    if (arranging.offered) { if (key === 27) { edShutTheOffers(); } return false; }

    // So is choosing from the list of games.
    if (arranging.picking !== null) { edKeyOnTheGames(key); return false; }

    // And from the list of fonts.
    if (arranging.fonting !== null) { edKeyOnTheFonts(key); return false; }

    // After a box typed in and a list open, which can be what a step has lit.
    if (edAKeyOnTheWayRound(key)) { return false; }

    // Another screen is looked at, not arranged on: only the way back, and
    // how big the menu opens there.
    if (arranging.preview) {
        if (key === 27) { edStopThePreview(); }
        if (size) { edOpensAtByHand(size); }
        return false;
    }

    // The keys that make a finished menu bigger are the zoom's here.
    if (size) { edZoomByAKey(size); return false; }

    if (e.ctrlKey && key === 90) { edUndo(); return false; }
    if (e.ctrlKey && key === 89) { edRedo(); return false; }
    if (e.ctrlKey && key === 71) { if (e.shiftKey) { edUngroupTheChosen(); } else { edGroupTheChosen(); } return false; }
    if (key === 27) { edChoose(""); return false; }
    if (edDidWhatAKeyIsFor(key, e.ctrlKey, e.altKey, e.shiftKey)) { return false; }

    if (key === 46 && part === "several") {
        edTakeOffThePicturesChosen();
        return false;
    }

    if (key >= 37 && key <= 40 && part === "several") {
        box = howFarTheyMayGo(edEachToMove(), key === 37 ? -step : key === 39 ? step : 0, key === 38 ? -step : key === 40 ? step : 0);
        edDo(function () { edPutEach(edEachToMove(), box.x, box.y); });
        edShowWhatLinesUp(part);
        return false;
    }

    if (key === 46 && part.indexOf("picture") === 0) {
        edTakeOffPicture(Number(part.substring(7)));
        return false;
    }

    if (key >= 37 && key <= 40 && edMoves(part)) {
        box = edBoxOfPart(part);

        if (box) {
            box = aBoxMoved(box, key === 37 ? -step : key === 39 ? step : 0, key === 38 ? -step : key === 40 ? step : 0, false, null, 0, part.indexOf("picture") === 0);
            edDo(function () { edPut(part, box); });
            edShowWhatLinesUp(part);
        }

        return false;
    }

    // Nothing else reaches the menu's own keys: Enter must not press Install.
    return false;
}

