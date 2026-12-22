// Whether the menu's window has no frame, discwright#98: a menu that is all
// picture, with no title bar and no edge. Only the one word says so, so a
// disc with no look at all, which is every disc built before this, keeps
// the window it always had.
function theWindowHasNoFrame(look) {
    return !!look && String(look.frame).toLowerCase() === "none";
}

// How far down the panel its first line starts. 28 pixels, as it always
// was, except under the cross of a menu with no frame: the cross ends 28
// pixels down, which is exactly where the first button began, and with no
// heading between them the two touched. The owner's screenshot, 20
// November 2026, one game, no frame and no heading: the cross sat on the
// corner of Play. Only when the list is under the cross; on the left it is
// the picture that is under it.
function howFarDownTheListStarts(look) {
    return theWindowHasNoFrame(look) && !listIsOnTheLeft(look) ? 40 : 28;
}

// Where a window ends up when it is dragged: as far from where it was as
// the pointer is from where it took hold. Whole pixels, because moveTo
// takes nothing else.
function whereADragLeavesTheWindow(held, pointerX, pointerY) {
    return {
        left: Math.round(held.left + (pointerX - held.x)),
        top: Math.round(held.top + (pointerY - held.y))
    };
}

// Whether a press on this is a press on something that answers for itself:
// a button, a link, a small corner button, or anything inside one. A drag
// that started on a button would move the window and then press the button,
// or press nothing, and either is a button that has stopped being one.
function isSomethingToPress(node) {
    var steps = 0;

    while (node && steps < 12) {
        var tag = String(node.tagName || "").toUpperCase();
        var wears = " " + String(node.className || "") + " ";

        if (tag === "A" || tag === "BUTTON" || tag === "INPUT" || tag === "SELECT"
                || wears.indexOf(" corner ") >= 0 || wears.indexOf(" btn ") >= 0
                || String(node.id || "") === "shut" || String(node.id || "") === "tuck"
                || String(node.id || "") === "bar") {
            return true;
        }

        node = node.parentNode;
        steps++;
    }

    return false;
}

// Whether a press at this point across the page lands on a scrollbar: of the
// thing pressed, or of anything it is in.
//
// A menu with no frame is moved by its picture, so a press on anything that
// is not a button takes hold of the window. A list's scrollbar is not a
// button and is not an element either: a press on it reports the list
// itself. xniwo, discwright#98, 23 November 2026, a list of more games than
// show: "with the borderless window frame enabled, I am unable to scroll
// down a game list". Measured in the real menu the same day: four presses
// on the bar's arrow scrolled nothing where they scroll 67 pixels with a
// frame, and dragging its thumb dragged the window.
//
// drawnAt is how big the menu is drawn: the box is read off the screen and
// the widths off the menu, and a bar drawn at 150% is 150% as wide.
function isOnAScrollBar(node, pointerX, drawnAt) {
    var steps = 0;

    while (node && steps < 12) {
        if (aBarOfItsOwnIsUnder(node, pointerX, drawnAt)) {
            return true;
        }

        node = node.parentNode;
        steps++;
    }

    return false;
}

// A bar is what lies between the end of what an element shows and its own
// right edge, when that is wider than any border: 17 pixels in an HTA.
function aBarOfItsOwnIsUnder(node, pointerX, drawnAt) {
    var shows = Number(node.clientWidth), size = drawnAt > 0 ? drawnAt : 1;
    var at;

    if (!(shows > 0)) {
        return false;
    }

    try {
        at = node.getBoundingClientRect();
    } catch (notOnThePage) {
        return false;
    }

    var whereItStarts = Number(at.left) + ((Number(node.clientLeft) || 0) + shows) * size;

    return Number(at.right) - whereItStarts >= 12 * size && pointerX >= whereItStarts && pointerX <= Number(at.right);
}

// Whether the corner has a button that opens the disc in Explorer. Only a
// real true says so, so a disc with no look, or a word in its place, has none.
function thereIsAButtonThatOpensTheDisc(look) {
    return !!look && look.openTheDisc === true;
}

// The top of the disc as Explorer wants it: with its backslash. A drive
// letter and a colon alone means wherever that drive was last left, which
// for a disc is the top anyway and for the folder a preview or a test sits
// in is not.
function theTopOfTheDisc(root) {
    var top = String(root || "");

    if (top.length === 0) {
        return "";
    }

    return top.charAt(top.length - 1) === BACKSLASH ? top : top + BACKSLASH;
}

// Whether a path is certainly a folder. False when it cannot be told.
function isAFolder(path) {
    try {
        return new ActiveXObject("Scripting.FileSystemObject").FolderExists(String(path));
    } catch (cannotLook) {
        return false;
    }
}

