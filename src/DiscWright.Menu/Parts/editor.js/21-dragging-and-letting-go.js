function edMoved() {
    var held = arranging.held, at, dx, dy, box, part, others, lines;

    if (!held) {
        return;
    }

    at = edPoint();
    dx = at.x - held.x;
    dy = at.y - held.y;

    if (!held.moved && Math.abs(dx) < 3 && Math.abs(dy) < 3) {
        return;
    }

    if (held.around) {
        held.moved = true;
        edDrawTheBox(held, at);
        return;
    }

    if (held.part === "background") {
        held.moved = true;
        theDesign().backgroundKept = theBackgroundDragged(DISC.backgroundWhole, held.kept, dx, dy);
        wearTheDesign();
        edSay();
        return;
    }

    // A button or the heading taken hold of and dragged is the panel moved:
    // they live in it.
    part = edMoves(held.part) ? held.part : "panel";

    if (!held.moved && part !== arranging.part) {
        arranging.part = part;
        edDrawTools();
    }

    held.moved = true;

    if (held.handle === "turn") {
        edTurnThePictureInHand(held, at);
        return;
    }

    // With Alt held nothing pulls and nothing is drawn. Otherwise the other
    // parts are looked for afresh on every move: taking a small button out
    // of its row, or the heading out of the panel, moves what is left.
    others = window.event.altKey ? null : edWhatElseIsThere(part);

    if (held.handle) {
        // A picture by its corner keeps its shape, and is pulled to nothing.
        at = part.indexOf("picture") === 0 && !window.event.shiftKey;
        box = part === "panel"
            ? aBoxStretched(held.box, held.handle, dx, dy, 150, 120, false, others && edBoxesOf(others), arranging.grid)
            : part === "list"
                ? aBoxStretched(held.box, held.handle, dx, dy, 80, 38, false, others && edBoxesOf(others), arranging.grid)
                : part === "bar"
                ? aBoxStretched(held.box, held.handle, dx, dy, BAR_NARROWEST, BAR_SHORTEST, false, others && edBoxesOf(others), arranging.grid)
                : part === "line"
                ? aBoxStretched(held.box, held.handle, dx, 0, LINE_NARROWEST, 8, false, others && edBoxesOf(others), arranging.grid)
                : aBoxStretched(held.box, held.handle, dx, dy, 8, 8, at, others && edBoxesOf(others), arranging.grid, part.indexOf("picture") === 0);

        // The list ends on a whole button, unless Alt is held, which leaves
        // every part exactly where it is put. And it keeps clear of its
        // scrollbar's room, before anything is said of what it lines up with.
        if (part === "list") {
            box = aListsBoxClearOfItsBar(
                others ? aListsBoxOfWholeButtons(box, held.handle, edAboveTheList(), edHowTallAButtonIs(), theGapUnderAButton(DESIGN)) : box,
                held.handle);
        }

        lines = others && !(at && held.handle.length === 2) ? whatLinesUp(box, edBoxesOf(others), theSidesAHandleMoves(held.handle)) : null;
    } else {
        box = held.each
            ? severalMoved(held.each, held.box, dx, dy, !!others, edBoxesOf(others), arranging.grid)
            : aBoxMoved(held.box, dx, dy, !!others, edBoxesOf(others), arranging.grid, part.indexOf("picture") === 0);

        if (part === "list") {
            box = aListsBoxClearOfItsBar(box, "");
        }

        lines = others ? whatLinesUp(box, edBoxesOf(others)) : null;

        // Back where it came from in the panel, near enough: it is drawn
        // there, and let go there it goes back in. Not with Alt held, which
        // leaves every part exactly where it is put.
        // The bar by where the drag would have it, not where the menu's
        // edge stops it: made wider than the list's own, it can no longer
        // be put as far right as that one stands, and could never go back.
        // Seen on the test machine, a bar of 27 stopped ten short of home.
        held.goesBack = !!held.home && part === held.part && !window.event.altKey
            && isNearWhereItCameFrom(part === "bar" ? { left: held.box.left + dx, top: held.box.top + dy } : box, held.home);

        if (held.goesBack) {
            box = { left: held.home.left, top: held.home.top, width: held.home.width, height: held.home.height };

            // The bar is shown what it comes back to: the lines it shares
            // with the list it stands beside.
            lines = part === "bar" && others ? whatLinesUp(box, edBoxesOf(others)) : null;
        }

        arranging.note = !held.goesBack ? ""
            : part === "bar" ? "<b>Back beside the list</b> &nbsp; Let go here and it is the list's own bar again, where it always stood."
            : part === "line" && theDesign().lineIn === "corner" ? "<b>Back in its corner</b> &nbsp; Let go here and it goes back where it came from."
            : "<b>Back in the panel</b> &nbsp; Let go here and it goes back where it came from.";
    }

    edDrawLines(lines, others);

    if (held.each) {
        edPutEach(held.each, box.left - held.box.left, box.top - held.box.top);
    } else {
        edPut(part, box, !!held.handle);
    }

    wearTheDesign();
    edDrawChosen();
    edSay(box, lines, others);
}

function edLetGo() {
    var held = arranging.held;

    if (!held) {
        return;
    }

    arranging.held = null;

    try {
        el("edGlass").releaseCapture();
    } catch (notHeld) {
    }

    edDrawLines(null);

    if (held.around) {
        arranging.note = "";
        edChooseThese(held.moved ? held.takes : held.had);
        return;
    }

    if (held.moved) {
        if (held.goesBack) {
            theDesign()[held.part] = null;

            // As its button does: a box for a game's screen alone waits for
            // nothing, and came back with the next box the list was given.
            if (held.part === "list") {
                theDesign().listOfAGame = null;
            }

            arranging.note = "";
        }

        // What was said while it turned is not said of the picture at rest.
        if (held.handle === "turn") {
            arranging.note = "";
        }

        edChanged(held.before);
        edDrawChosen();
        edSay();
        return;
    }

    // Pressed with Ctrl or Shift: one more was chosen as it was pressed, or
    // one that was already chosen is taken out now.
    if (held.oneMore) {
        if (held.takesOut) {
            edChooseAsWell(held.takesOut);
        }

        return;
    }

    if (held.alone) {
        edChoose(held.alone);
    }

    // A row that was already chosen, pressed and let go without moving:
    // that is choosing the one button under the pointer. Dragging it then
    // takes it out of the row; dragging the row moves them all.
    if (held.already && (held.part === "corner" || held.part === "windowButtons") && edIconAt(held.x, held.y)) {
        edChoose("icon." + edIconAt(held.x, held.y).name);
    }

    // The same for Exit among the other three.
    if (held.already && held.part === "actions" && isIn(edExit(), held.x, held.y)) {
        edChoose("exit");
    }

    // And for the list among the buttons: the buttons already chosen, and
    // one of the list's pressed again, is the list chosen, to be dragged or
    // stretched out of the panel. Dragging by a button still moves the panel.
    if (held.already && held.part === "buttons" && isIn(edTheList(), held.x, held.y)) {
        edChoose("list");
    }

    // And two presses at the same place close together are a double click,
    // which changes words under the pointer where they are. Counted here
    // and not left to the page's own double click, which never comes: the
    // glass holds the mouse from each press to its letting go. Seen on the
    // VM on 11 December 2026, where the buttons were chosen and no box came.
    if (edIsTheSecondOfTwo(held.x, held.y, new Date().getTime())) {
        edRenameWhatIsAt(held.x, held.y);
    }
}

// Whether a press let go here and now is the second of two that make a
// double click: within half a second of the last, and a few pixels of it.
// A third is the first of the next two.
var A_DOUBLE_CLICK_WITHIN = 500;

function edIsTheSecondOfTwo(x, y, when) {
    var last = arranging.lastLetGo;

    if (last && when - last.when <= A_DOUBLE_CLICK_WITHIN && Math.abs(x - last.x) <= 4 && Math.abs(y - last.y) <= 4) {
        arranging.lastLetGo = null;
        return true;
    }

    arranging.lastLetGo = { x: x, y: y, when: when };
    return false;
}

// The words at a point changed where they are, or the line under the menu
// saying where a game's name is changed.
function edRenameWhatIsAt(x, y) {
    var words = edWordsAt(x, y);

    if (words && words.what === "a game") {
        edSayOnly("<b>" + edHtml(words.says) + "</b> &nbsp; A game's name is changed in DiscWright's window: double click it in the list of games there.");
    } else if (words) {
        edRename(words);
    }
}

// Where a part that can be taken out of the panel stands in it: its box
// there, found by putting it back for a moment, with nothing drawn between.
// Dragged back near it, the part goes back in. xniwo, 12 December 2026: a
// part dragged back to where it was came out of the panel all the same, and
// the way back in was a button that showed only once it was chosen.
var THE_PARTS_THAT_GO_BACK = { heading: 1, list: 1, actions: 1, exit: 1, line: 1, bar: 1 };

//
// Not a list a game's screen has for its own. The way back is one for both
// screens, and taking it dropped the main menu's list back in the panel as
// well, out of sight. Its tools have "The same place as on the main menu".
function edWhereItGoesBack(part) {
    var design = theDesign(), was, home;

    if (!THE_PARTS_THAT_GO_BACK[part] || (part === "list" && edWhichListIsInSight(design) === "listOfAGame")) {
        return null;
    }

    was = design[part];

    if (!was) {
        return edBoxOfPart(part);
    }

    design[part] = null;
    wearTheDesign();
    home = edBoxOfPart(part);
    design[part] = was;
    wearTheDesign();
    return home;
}

// Near enough to where it came from to be going back: as near as a part
// is pulled to an edge.
function isNearWhereItCameFrom(box, home) {
    return !!box && !!home && Math.abs(box.left - home.left) <= SNAP_WITHIN && Math.abs(box.top - home.top) <= SNAP_WITHIN;
}

// A part put where a box says, in the design.
function edPut(part, box, stretched) {
    var design = theDesign(), was, at, first;

    if (part === "panel") {
        was = design.panel || {};
        design.panel = howThePanelFades({
            left: box.left, top: box.top, width: box.width, height: box.height,
            colour: was.colour || "#060E11",
            opacity: was.opacity === undefined ? 58 : was.opacity
        }, was);
    } else if (part === "corner") {
        // The row is placed by its first button, and the box moved is the
        // box around all of them.
        design.corner = { left: box.left, top: box.top, column: !!(design.corner && design.corner.column) };
    } else if (part === "windowButtons") {
        // The pair is placed by Minimise, and Close stands beside it. With
        // Minimise somewhere of its own the box moved is Close's alone.
        design.windowButtons = { left: box.left - (edIsApart("tuck") && !edIsApart("shut") ? CLOSE_STANDS_IN : 0), top: box.top };
    } else if (part === "heading") {
        design.heading = { left: box.left, top: box.top, width: design.heading ? design.heading.width : box.width };
    } else if (part === "actions") {
        // In a row the box is as wide as all its buttons, and the width
        // kept is one button's.
        design.actions = {
            left: box.left, top: box.top,
            width: design.actions ? design.actions.width : box.width,
            row: !!(design.actions && design.actions.row)
        };
    } else if (part === "exit") {
        design.exit = { left: box.left, top: box.top, width: design.exit ? design.exit.width : box.width };
    } else if (part === "line") {
        // Moved, it keeps its width; stretched by a side, it takes the new one.
        design.line = { left: box.left, top: box.top, width: design.line && !stretched ? design.line.width : box.width };
    } else if (part === "list") {
        // The box in sight: a game's own while its screen shows and has one.
        design[edWhichListIsInSight(design)] = aListsBoxClearOfItsBar({ left: box.left, top: box.top, width: box.width, height: box.height }, "");
    } else if (part === "bar") {
        was = edBarOf(design);
        design.bar = {
            left: box.left, top: box.top, height: box.height,
            width: Math.max(BAR_NARROWEST, Math.min(BAR_WIDEST, box.width)),
            track: was.track, face: was.face, round: was.round === true
        };
    } else if (edIconNamed(part)) {
        was = edIconOf(design, edIconNamed(part).name);
        was.left = box.left;
        was.top = box.top;
    } else if (part.indexOf("picture") === 0) {
        at = Number(part.substring(7));
        first = design.pictures[at];
        design.pictures[at] = wearingWhatAPictureWore({ file: first.file, left: box.left, top: box.top, width: box.width, height: box.height }, first);
    }
}

