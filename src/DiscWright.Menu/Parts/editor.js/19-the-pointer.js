// ------------------------------------------------------------ the pointer

function edPoint() {
    var stage = el("stage").getBoundingClientRect();

    return {
        x: onTheMenu(window.event.clientX - stage.left, arranging.size),
        y: onTheMenu(window.event.clientY - stage.top, arranging.size)
    };
}

function edPressed() {
    var at = edPoint(), from = window.event.srcElement, part, handle = "";

    // A press anywhere on the menu while words are being typed keeps them,
    // as Enter would. The menu cannot take the focus from the box, so the
    // box would otherwise stay open under everything that is done next.
    if (arranging.renaming) {
        edStopRenaming(true);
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

    handle = handle || "";
    from = part === arranging.part;

    if (!from) {
        edChoose(part);
    }

    if (!part) {
        return false;
    }

    arranging.held = {
        already: from,
        part: part,
        handle: handle,
        x: at.x,
        y: at.y,
        box: edBoxOfPart(edMoves(part) ? part : "panel"),
        before: theDesignWritten(theDesign()),
        kept: part === "background" ? edBackgroundKept() : null,
        home: handle ? null : edWhereItGoesBack(part),
        goesBack: false,
        moved: false
    };

    el("edGlass").setCapture();
    return false;
}

// Two presses quickly, one on the other. This engine gives no word of the
// second press going down, only that there were two, so a row pressed twice
// in a hurry chose nothing and the drag that followed moved nothing: seen
// on the VM, on the cross. Two quick presses on a small button choose it
// alone, which is what the second slow press does.
function edPressedTwice() {
    var at = edPoint(), icon = edIconAt(at.x, at.y);

    if (icon) {
        edChoose("icon." + icon.name);
    } else if (isIn(edExit(), at.x, at.y)) {
        edChoose("exit");
    } else if (isIn(edTheList(), at.x, at.y)) {
        edChoose("list");
    }

    return false;
}

