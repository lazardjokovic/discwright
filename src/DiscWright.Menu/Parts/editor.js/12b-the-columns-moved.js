// ------------------------------------------- the two columns, and moved
//
// The rules are in whereAColumnIs and whereAColumnGoes. Here is drawing them
// there, and the title over each that one is dragged by.

// What each column is, and the title it goes by.
function edTheColumn(which) {
    return which === "parts" ? { box: el("edParts"), head: el("edPartsHead"), name: "The menu" }
        : { box: el("edTools"), head: el("edToolsHead"), name: arranging.desk.columns === 2 ? "What is chosen" : "Tools" };
}

// Both of them, or neither while a screen is looked at. With room for one
// column it is the one on the right, and the parts take turns in it.
function edPlaceTheColumns() {
    edPlaceAColumn("parts", arranging.desk.columns === 2 && !arranging.preview);
    edPlaceAColumn("tools", !arranging.preview);
    edPlaceThePanels();
}

function edPlaceAColumn(which, there) {
    var desk = arranging.desk, column = edTheColumn(which), head = ED_HEAD_HIGH * desk.tools, wide = ED_TOOLS_WIDE * desk.tools;
    var folded = arranging.columnsFolded[which], at = whereAColumnIs(which, arranging.columnsAt[which], desk, edTheZoomsHeight(), folded);

    column.head.style.display = there ? "block" : "none";
    column.box.style.display = there && !folded ? "block" : "none";
    column.head.className = "edHead" + (at.moved ? " moved" : "") + (folded ? " folded" : "");
    column.box.className = (at.moved ? "moved" : "") + (arranging.helped ? " helped" : "");
    column.head.innerHTML = "<span class=\"edGrip\"></span>" + column.name + (at.moved ? "<a class=\"edB edBackOne\" href=\"#\" onclick=\"edPutTheColumnBack('" + which + "'); return false;\">Put back</a>" : "") + (folded ? "" : edTheHelpSign()) + edTheFoldingSign(which);
    edPutATool(column.head, at.left, at.top, wide, head, desk.tools);
    edPutATool(column.box, at.left, at.top + head, wide, at.moved ? 0 : at.high - head, desk.tools);
    column.box.style.maxHeight = ((at.high - head) / desk.tools) + "px";
}

// The zoom under the right column, when there is one.
function edTheZoomsHeight() {
    return arranging.sizes.length > 1 || edIsAnythingMoved() ? ED_ZOOM_HIGH * arranging.desk.tools : 0;
}

function edPlaceTheZoom() {
    var desk = arranging.desk, zoom = edTheZoomsHeight();

    edPutATool(el("edZoom"), desk.toolsLeft, desk.high - zoom, ED_TOOLS_WIDE * desk.tools, zoom, desk.tools);
}

// There since a column was moved or folded, or gone since it was put back.
function edTheZoomIsThereOrNot() {
    edPlaceTheZoom();
    edDrawTheZoom();
}

// The titles made with the page, each taking its own presses. A press on
// a button in one is that button's.
function edMakeTheHeads() {
    var both = ["parts", "tools"], at;

    for (at = 0; at < both.length; at++) {
        edMakeAHead(both[at]);
    }
}

function edMakeAHead(which) {
    var head = document.createElement("div");

    head.id = which === "parts" ? "edPartsHead" : "edToolsHead";
    head.title = "Drag to move this column. Double click to put it back, and again for where it was.";
    head.onmousedown = function () { edTakeAColumn(which, head); };
    head.onmousemove = edDragAColumn;
    head.onmouseup = head.onlosecapture = edLetAColumnGo;
    head.ondblclick = function () { if (window.event.srcElement.tagName !== "A") { edPutTheColumnBackOrOut(which); } };
    document.body.appendChild(head);
}

function edTakeAColumn(which, head) {
    var at = whereAColumnIs(which, arranging.columnsAt[which], arranging.desk, edTheZoomsHeight(), arranging.columnsFolded[which]);

    if (arranging.keysShown || window.event.srcElement.tagName === "A") {
        return;
    }

    arranging.column = { which: which, head: head, left: at.left, top: at.top, from: edOnTheWindow(), moved: false };
    head.setCapture();
}

// Not until it has gone a few pixels, or a press to double click it would
// have moved it.
function edDragAColumn() {
    var held = arranging.column, at = edOnTheWindow(), across, down;

    if (!held) {
        return;
    }

    across = at.x - held.from.x;
    down = at.y - held.from.y;

    if (!held.moved && Math.abs(across) <= 3 && Math.abs(down) <= 3) {
        return;
    }

    held.moved = true;
    arranging.columnsAt[held.which] = whereAColumnGoes(held.which, held.left + across, held.top + down, arranging.desk, edWhereTheOtherColumnIs(held.which), arranging.columnsFolded[held.which]);
    edBringTheColumnForward(held.which);
    edPlaceAColumn(held.which, true);
}

function edLetAColumnGo() {
    var held = arranging.column;

    if (held) {
        arranging.column = null;
        held.head.releaseCapture();

        if (held.moved) {
            edTheColumnsAreOtherwise();
        }
    }
}

// Where the other one is drawn, as tall as it is drawn, or null when there
// is only one: for this one to be pulled to.
function edWhereTheOtherColumnIs(which) {
    var other = edTheColumn(which === "parts" ? "tools" : "parts"), head, box;

    if (arranging.desk.columns !== 2) {
        return null;
    }

    head = other.head.getBoundingClientRect();
    box = other.box.getBoundingClientRect();

    return { left: head.left, top: head.top, high: (arranging.columnsFolded[which === "parts" ? "tools" : "parts"] ? head.bottom : box.bottom) - head.top };
}

// Two presses on its title: at its own edge, and from there where it last
// was. xniwo, discwright#98, 28 December 2026.
function edPutTheColumnBackOrOut(which) {
    if (arranging.columnsAt[which] || !arranging.columnsWere[which]) {
        edPutTheColumnBack(which);
        return;
    }

    arranging.columnsAt[which] = arranging.columnsWere[which];
    edBringTheColumnForward(which);
    edTheColumnsAreOtherwise();
}

function edPutTheColumnBack(which) {
    arranging.columnsWere[which] = arranging.columnsAt[which] || arranging.columnsWere[which];
    arranging.columnsAt[which] = null;
    edTheColumnsAreOtherwise();
}

// The one moved last is over the other, where one is put on the other.
function edBringTheColumnForward(which) {
    var both = ["parts", "tools"], at, column;

    for (at = 0; at < both.length; at++) {
        column = edTheColumn(both[at]);
        column.head.style.zIndex = column.box.style.zIndex = both[at] === which ? 62 : 61;
    }
}
