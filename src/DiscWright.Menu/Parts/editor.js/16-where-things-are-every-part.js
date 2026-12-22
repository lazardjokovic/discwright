// Everything else on the stage that a part could be lined up with, each with
// its name and its box as it is drawn now. Not the part itself. And not what
// is carried along when it moves: the heading, the list and the buttons
// under it ride in the panel until they are given places of their own, so a
// panel being dragged would find them exactly where it left them, every
// time, and be told it was lined up with its own insides. Of several, none
// of them: they keep their places among themselves.
function edWhatElseIsThere(part) {
    var design = theDesign(), tidy = theDesignOf(DISC, true), all = [], at;
    var mine = part === "several" ? edTheChosen() : [part], carried = isAmong(mine, "panel");

    function there(name, box) {
        if (box && !isAmong(mine, name)) {
            all.push({ name: name, box: box });
        }
    }

    there("panel", edBoxOfPart("panel"));

    if (!carried || design.heading) { there("heading", theBoxAround(edHeadings())); }
    if (!carried || design.list) { there("list", edTheList()); }
    if (!carried || design.actions) { there("actions", edActions()); }
    if (design.exit) { there("exit", edExit()); }

    there("corner", theBoxAround(edCornerButtons()));
    there("windowButtons", theBoxAround(edWindowButtons()));

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if (anIconSitsApart(tidy, ICONS_OF_A_MENU[at].id)) {
            there("icon." + ICONS_OF_A_MENU[at].name, edBoxOf(el(ICONS_OF_A_MENU[at].id)));
        }
    }

    for (at = 0; at < design.pictures.length; at++) {
        there("picture" + at, edBoxOfPart("picture" + at));
    }

    if (design.bar) { there("bar", edTheBar()); }

    return all;
}

// Their boxes alone, which is all the rules want of them.
function edBoxesOf(others) {
    var boxes = [], at;

    for (at = 0; others && at < others.length; at++) {
        boxes.push(others[at].box);
    }

    return boxes;
}

// The box of a part, as it is drawn now.
function edBoxOfPart(part) {
    // The background is under everything and as big as the menu: no box is
    // drawn round it, and it is said in words. See edSay.
    if (part === "background") { return null; }
    if (part === "several") { return theBoxAround(edBoxesOf(edEachChosen())); }
    if (part === "panel") { return edBoxOf(el("panel")); }
    if (part === "corner") { return theBoxAround(edCornerButtons()); }
    if (part === "windowButtons") { return theBoxAround(edWindowButtons()); }
    if (part === "actions") { return edActions(); }
    if (part === "exit") { return edExit(); }
    if (part === "line") { return edTheLine(); }
    if (part === "list") { return edTheList(); }
    if (part === "bar") { return edTheBar(); }
    if (edIconNamed(part)) { return edBoxOf(el(edIconNamed(part).id)); }
    if (part === "buttons") { return theBoxAround(edButtons()); }
    if (part === "heading") { return theBoxAround(edHeadings()); }
    if (part === "border") { return theDesign().border ? { left: 0, top: 0, width: STAGE_WIDE, height: STAGE_HIGH } : null; }
    // Where the design has it, and not where the page drew it: turned, a
    // picture's own box on the page is the one round its corners, and
    // dragging that would move and size something it is not.
    if (part.indexOf("picture") === 0) { return edBoxOfAPicture(Number(part.substring(7))); }

    return null;
}

// Which part is under a point of the stage: what is on top first.
function edPartAt(x, y) {
    var at, boxes;

    // A picture already chosen is the one taken hold of, wherever it lies:
    // one that sits behind the panel could otherwise never be moved out
    // from behind it, because the panel would answer first.
    boxes = edEachChosen();

    for (at = 0; at < boxes.length; at++) {
        if (boxes[at].name.indexOf("picture") === 0 && isIn(boxes[at].box, x, y)) {
            return boxes[at].name;
        }
    }

    // A picture drawn on top of everything answers before everything, the
    // last drawn first, as it is seen.
    for (at = theDesign().pictures.length - 1; at >= 0; at--) {
        if (theDesign().pictures[at].onTop === true && isIn(edBoxOfPart("picture" + at), x, y)) {
            return "picture" + at;
        }
    }

    // A small button on its own answers for itself, and so does the one
    // already chosen. Any other answers for the row or the pair it is in,
    // so a row is taken hold of and moved whole: see edLetGo for how one
    // of a row is chosen alone.
    boxes = edIconAt(x, y);

    if (boxes) {
        return anIconSitsApart(theDesignOf(DISC, true), boxes.id) || edIsChosen("icon." + boxes.name)
            ? "icon." + boxes.name
            : boxes.ofTheWindow ? "windowButtons" : "corner";
    }

    // Exit answers for itself when it has a place of its own, and when it is
    // the part already chosen. Otherwise it answers for the box it is in, as
    // a small button does for its row.
    if ((theDesign().exit || edIsChosen("exit")) && isIn(edExit(), x, y)) { return "exit"; }

    // The bar a list scrolls by: the menu's own wherever it was put, and the
    // list's own while it shows or is the part chosen, which is how it is
    // taken hold of the first time.
    if ((theDesign().bar || edIsChosen("bar") || theListTheBarMoves()) && isIn(edTheBar(), x, y)) { return "bar"; }

    // The disc's line answers while it has words to press: its example,
    // which shows while it is the part chosen, or the disc's own.
    if (el("stillWanted").style.display !== "none" && el("stillWanted").innerText !== "" && isIn(edBoxOf(el("stillWanted")), x, y)) { return "line"; }

    // Outside the panel when a design put them there, so asked before it.
    if (theDesign().heading) {
        boxes = edHeadings();

        for (at = 0; at < boxes.length; at++) {
            if (isIn(boxes[at], x, y)) { return "heading"; }
        }
    }

    if (theDesign().actions && isIn(edActions(), x, y)) { return "actions"; }

    // The list answers for itself once it has a box of its own, and when it
    // is the part already chosen. In the panel a press on one of its
    // buttons is a press on the buttons, as it always was, so the panel can
    // still be taken hold of by them: see edLetGo for how the list is
    // chosen from there.
    if ((theDesign().list || edIsChosen("list")) && isIn(edTheList(), x, y)) { return "list"; }

    if (isIn(edBoxOfPart("panel"), x, y)) {
        if (isIn(edActions(), x, y)) { return "actions"; }

        boxes = edButtons();

        for (at = 0; at < boxes.length; at++) {
            if (isIn(boxes[at], x, y)) { return "buttons"; }
        }

        boxes = edHeadings();

        for (at = 0; at < boxes.length; at++) {
            if (isIn(boxes[at], x, y)) { return "heading"; }
        }

        return "panel";
    }

    for (at = theDesign().pictures.length - 1; at >= 0; at--) {
        if (isIn(edBoxOfPart("picture" + at), x, y)) { return "picture" + at; }
    }

    return theDesign().border ? "border" : "";
}

// Whether a part is one that is moved about, and whether it is stretched.
function edMoves(part) {
    return part === "several" || part === "panel" || part === "corner" || part === "windowButtons" || part.indexOf("picture") === 0
        || part === "heading" || part === "actions" || part === "exit" || part === "line" || part === "list" || part === "bar" || !!edIconNamed(part);
}

function edStretches(part) {
    return part === "panel" || part === "list" || part === "bar" || part === "line" || part.indexOf("picture") === 0;
}

// Which of a chosen part's squares stretch it: the disc's message only by
// its sides, since it has a width and runs down as far as its words go.
// xniwo, discwright#98, 20 December 2026: adjustable by the mouse like the
// other parts.
function edStretchesBy(part, handle) {
    return edStretches(part) && (part !== "line" || handle === "e" || handle === "w");
}

// The narrowest the message is stretched to: a few words a line.
var LINE_NARROWEST = 120;

