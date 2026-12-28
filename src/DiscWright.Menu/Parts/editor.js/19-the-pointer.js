// ------------------------------------------------------------ the pointer

// The pointer in the window's own pixels, for the tools: a slider, a column.
function edOnTheWindow() {
    return { x: window.event.clientX, y: window.event.clientY };
}

// And in the menu's, for everything that is done to the menu.
function edPoint() {
    var at = edOnTheWindow(), stage = el("stage").getBoundingClientRect();

    return {
        x: onTheMenu(at.x - stage.left, arranging.size),
        y: onTheMenu(at.y - stage.top, arranging.size)
    };
}

function edPressed() {
    var at = edPoint(), from = window.event.srcElement, part, handle = "", its;

    // Beside the keys F1 shows, a press only puts them away.
    if (arranging.keysShown) {
        return false;
    }

    // A press anywhere on the menu while words are being typed keeps them,
    // as Enter would. The menu cannot take the focus from the box, so the
    // box would otherwise stay open under everything that is done next.
    if (arranging.renaming) {
        edStopRenaming(true);
    }

    // Another screen is looked at, not arranged on.
    if (arranging.preview) {
        return false;
    }

    arranging.note = "";

    if (window.event.button !== 1 && window.event.button !== 0) {
        return false;
    }

    if (from && from.className === "edHandle") {
        handle = from.id.substring(3);
        part = arranging.part;
    } else {
        part = edPartAt(at.x, at.y);

        // The background chosen, and pressed where no other part is: it is
        // the background that is taken hold of and moved.
        if (arranging.part === "background" && (part === "" || part === "border") && DISC.backgroundWhole) {
            part = "background";
        }
    }

    if (!handle && edOneMoreIsHeld()) {
        edPressedForOneMore(part, at);
        return false;
    }

    // One of several is all of them taken hold of. Let go where it was
    // pressed, it is that one chosen alone.
    if (arranging.part === "several" && part && part !== "border" && edIsChosen(edMoves(part) ? part : "panel")) {
        edTakeHoldOf("several", "", at, false);
        arranging.held.alone = part;
        return false;
    }

    from = part === arranging.part;

    // One of a group, not the part chosen alone already: all of the group.
    if (!from && !handle && part && part !== "border" && part !== "background") {
        its = edWithItsGroup(edMoves(part) ? part : "panel");

        if (its.length > 1) {
            edChooseThese(its);
            edTakeHoldOf("several", "", at, false);
            return false;
        }
    }

    if (!from) {
        edChoose(part);
    }

    if (!part) {
        edBeginABox(at, []);
        return false;
    }

    edTakeHoldOf(part, handle, at, from);
    return false;
}

// A part in hand: which, by which square or none, where the pointer was, and
// whether it was the part chosen already.
function edTakeHoldOf(part, handle, at, from) {
    arranging.held = {
        already: from,
        part: part,
        handle: handle,
        x: at.x,
        y: at.y,
        box: edBoxOfPart(edMoves(part) ? part : "panel"),
        each: part === "several" ? edEachToMove() : null,
        before: theDesignWritten(theDesign()),
        kept: part === "background" ? edBackgroundKept() : null,
        home: handle ? null : edWhereItGoesBack(part),
        goesBack: false,
        moved: false
    };

    el("edGlass").setCapture();
}

// Two presses quickly, one on the other. This engine gives no word of the
// second press going down, only that there were two, so a row pressed twice
// in a hurry chose nothing and the drag that followed moved nothing: seen
// on the VM, on the cross. Two quick presses on a small button choose it
// alone, which is what the second slow press does.
function edPressedTwice() {
    var at = edPoint(), icon = edIconAt(at.x, at.y);

    if (arranging.preview || edOneMoreIsHeld()) {
        return false;
    }

    if (icon) {
        edChoose("icon." + icon.name);
    } else if (isIn(edExit(), at.x, at.y)) {
        edChoose("exit");
    } else if (isIn(edTheList(), at.x, at.y)) {
        edChoose("list");
    }

    return false;
}

