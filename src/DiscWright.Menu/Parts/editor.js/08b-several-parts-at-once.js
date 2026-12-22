// Several parts chosen at once, and moved as one. xniwo, discwright#98,
// 20 December 2026: "To have a multi-select option such as shift or ctrl.
// Holding down a button and with the mouse selecting more than one item could
// show a border on each one. Then they can move together."

// What a part sits in and is carried along by until it has a place of its
// own, or nothing. onAGame is whether the list in sight is a game's.
function whatItRidesIn(design, part, onAGame) {
    var at;

    if (part === "heading") { return design.heading ? "" : "panel"; }
    if (part === "list") { return theListsBoxOn(design, onAGame) ? "" : "panel"; }
    if (part === "actions") { return design.actions ? "" : "panel"; }
    if (part === "exit") { return design.exit ? "" : "actions"; }
    if (part === "bar") { return design.bar ? "" : "list"; }
    if (part === "line") { return design.line || design.lineIn === "corner" ? "" : "panel"; }

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if (part === "icon." + ICONS_OF_A_MENU[at].name && !anIconSitsApart(design, ICONS_OF_A_MENU[at].id)) {
            return ICONS_OF_A_MENU[at].ofTheWindow ? "windowButtons" : "corner";
        }
    }

    return "";
}

function isAmong(names, name) {
    var at;

    for (at = 0; at < names.length; at++) {
        if (names[at] === name) {
            return true;
        }
    }

    return false;
}

// Of some parts, those that have to be moved for all of them to move. One
// carried by another of them is left to it: moved as well, the heading would
// be taken out of the very panel it was moving with.
function thoseNotCarried(design, names, onAGame) {
    var left = [], at, by;

    for (at = 0; at < names.length; at++) {
        by = whatItRidesIn(design, names[at], onAGame);

        while (by && !isAmong(names, by)) {
            by = whatItRidesIn(design, by, onAGame);
        }

        if (!by) {
            left.push(names[at]);
        }
    }

    return left;
}

// How far some parts may go together, asked to go so far: until the first of
// them meets what would stop it alone, and then they all stop. Each stopped
// by itself, they would close up against the edge and never open out again.
// each are { name, box }.
function howFarTheyMayGo(each, dx, dy) {
    var least = { x: -STAGE_WIDE * 3, y: -STAGE_HIGH * 3 }, most = { x: STAGE_WIDE * 3, y: STAGE_HIGH * 3 };
    var at, box, hangs, wide;

    for (at = 0; at < each.length; at++) {
        box = each[at].box;
        hangs = each[at].name.indexOf("picture") === 0;
        wide = each[at].name === "list" ? STAGE_WIDE - BESIDE_THE_BUTTONS : STAGE_WIDE;

        least.x = Math.max(least.x, (hangs ? -Math.floor(box.width / 2) : 0) - box.left);
        least.y = Math.max(least.y, (hangs ? -Math.floor(box.height / 2) : 0) - box.top);
        most.x = Math.min(most.x, wide - (hangs ? Math.ceil(box.width / 2) : box.width) - box.left);
        most.y = Math.min(most.y, STAGE_HIGH - (hangs ? Math.ceil(box.height / 2) : box.height) - box.top);
    }

    // One past an edge already is not pulled back by the others being moved.
    return {
        x: Math.max(Math.min(least.x, 0), Math.min(Math.max(most.x, 0), dx)),
        y: Math.max(Math.min(least.y, 0), Math.min(Math.max(most.y, 0), dy))
    };
}

// The box round several parts moved by so much, pulled as one part is.
function severalMoved(each, around, dx, dy, snapping, others, grid) {
    var box = aBoxMoved(around, dx, dy, snapping, others, grid, true);
    var far = howFarTheyMayGo(each, box.left - around.left, box.top - around.top);

    return { left: around.left + far.x, top: around.top + far.y, width: around.width, height: around.height };
}

// The box between two points, whichever way it was drawn.
function theBoxBetween(x, y, toX, toY) {
    return { left: Math.min(x, toX), top: Math.min(y, toY), width: Math.abs(toX - x), height: Math.abs(toY - y) };
}

// Which of some parts are wholly inside a box. Wholly, since the panel is
// most of the menu: touched would be the panel nearly every time.
function thoseWhollyInside(others, around) {
    var names = [], at, box;

    for (at = 0; at < others.length; at++) {
        box = others[at].box;

        if (box.left >= around.left && box.top >= around.top && box.left + box.width <= around.left + around.width
            && box.top + box.height <= around.top + around.height) {
            names.push(others[at].name);
        }
    }

    return names;
}

