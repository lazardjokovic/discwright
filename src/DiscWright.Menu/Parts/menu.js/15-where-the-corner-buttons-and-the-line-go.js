// Which edge the list of buttons sits against, discwright#98, 16 November:
// "positioning the main menu on the left or right", so a logo painted into
// one side of a wallpaper is not under it. Anything but the one word is the
// right, where it has always been, so a disc with no look at all, which is
// every disc built before this, is drawn as it was.
function listIsOnTheLeft(look) {
    return !!look && String(look.listOn).toLowerCase() === "left";
}

// Where the line the disc talks on goes when nobody put it anywhere: the
// bottom corner away from the panel, so the buttons never move when the
// disc says something. Under the buttons the list gave way to it each time,
// Exit rose with the list, and on a panel with no room to give it ran off
// the foot (the test machine, 14 December 2026; the owner's rule of
// 16 December). Three lines' room above the foot, clear of a border when
// there is one and of the small buttons when their row is at the foot.
// Nothing when neither side of the panel has room for words: it stays
// under the buttons then.
function theCornerTheLineTakes(panelLeft, panelWide, bordered, rowAtTheFoot) {
    var edge = bordered ? 40 : 24, foot = bordered ? 60 : 24;
    var onTheLeft = panelLeft, onTheRight = 760 - panelLeft - panelWide;
    var toTheLeft = onTheLeft >= onTheRight;
    var wide = Math.min(400, (toTheLeft ? onTheLeft : onTheRight) - 2 * edge);

    if (wide < 120) {
        return null;
    }

    return {
        left: toTheLeft ? edge : panelLeft + panelWide + edge,
        top: 480 - foot - 48 - (rowAtTheFoot ? 46 : 0),
        width: wide
    };
}

function cornerIsAtTheBottom(look) {
    return !!look && String(look.corner).toLowerCase() === "bottom";
}

// Where one of the small corner buttons goes on the 760 by 480 page.
//
// They sit in a row in a corner AWAY from the list, because they are about
// the window rather than about a game, and the list's own side holds its
// heading at the top and its last button at the bottom. The first is always
// nearest the outside edge when the list is on the right, and the row is
// pushed against the right edge when the list is on the left, so the order
// reads the same either way. A box is 28 with a border of one all round,
// sixteen from the edges and six from its neighbour, which is where the two
// of them have always been on a menu with its list on the right.
//
// On a menu with no frame the window's own cross is in the top right corner,
// 24 wide and 6 from the edge, so a row there stops short of it and of the
// dash beside it. Before that it sat on the cross: the owner, 24 November
// 2026, "button X goes over small buttons". There the row's top is level
// with theirs: see howFarDownTheWindowsButtonsSit.
function whereACornerButtonGoes(look, place, howMany, design) {
    // Where a design put them, when one did: see whereADesignPutsACornerButton.
    if (design && design.corner) {
        return whereADesignPutsACornerButton(design, place, howMany);
    }

    var box = 30;
    var edge = 16;
    var step = box + 6;
    var right = 760 - edge - (theCrossIsInTheCorner(look) ? CLEAR_OF_THE_CROSS : 0);
    var top = cornerIsAtTheBottom(look) ? 480 - edge - box : edge;

    if (theRowSharesTheWindowsCorner(look)) {
        top = WHERE_THE_WINDOWS_BUTTONS_SIT_BESIDE_A_ROW;
    }

    return {
        left: listIsOnTheLeft(look)
            ? right - box - step * (howMany - 1 - place)
            : edge + step * place,
        top: top
    };
}

// How much further in from the right a row in the top right corner sits on
// a menu with no frame: the cross is 6 from the edge and 24 wide, the dash
// that minimises 4 from it and 24 wide, and the row keeps 16 from that, so
// it ends 74 from the edge where it ended 16. Sixteen rather than the six
// between the row's own boxes, so the window's two read as a pair of their
// own: xniwo's picture of it, discwright#98, 26 November 2026.
var CLEAR_OF_THE_CROSS = 58;

// Whether a row against the right edge would share the top right corner
// with the cross of a menu with no frame. Only a row whose list is on the
// left is ever against the right edge, so that is the only row it moves.
function theCrossIsInTheCorner(look) {
    return theWindowHasNoFrame(look) && !cornerIsAtTheBottom(look);
}

// Whether the row of small buttons shares the top right corner with the
// cross and the dash of a menu with no frame: no frame, the row at the top,
// and the list on the left, which puts the row against the right edge.
function theRowSharesTheWindowsCorner(look) {
    return theCrossIsInTheCorner(look) && listIsOnTheLeft(look);
}

// How far down the cross, the dash and the row beside them sit when they
// share the top right corner.
//
// Their TOPS are level, not their middles: the owner, 29 November 2026,
// "they should be aligned by the top not the middle, minimize and x stay
// where they are". So the cross and the dash stay at 20, where 2.0.7 first
// put them to centre them on the row, and the row comes down to 20 from 16
// to meet them, although it is 30 tall and they are 23. Before 2.0.7 the two
// sat at 6, fourteen pixels above the row's middle: xniwo, discwright#98,
// 26 November 2026, "Icons don't align very well when 'no window frame' is
// enabled".
var WHERE_THE_WINDOWS_BUTTONS_SIT_BESIDE_A_ROW = 20;

// How far down the cross and the dash of a menu with no frame sit: six from
// the top, as a window keeps its own, unless the row of small buttons shares
// their corner.
//
// A row a design put somewhere is not in that corner, whatever the ticks
// say, so then they stay at six. Before that the list's side, which an
// arranged menu otherwise ignores, still moved the cross 14 pixels.
function howFarDownTheWindowsButtonsSit(look, design) {
    if (design && design.corner) {
        return 6;
    }

    return theRowSharesTheWindowsCorner(look) ? WHERE_THE_WINDOWS_BUTTONS_SIT_BESIDE_A_ROW : 6;
}

