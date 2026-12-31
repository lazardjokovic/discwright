// ------------------------------------------------ a picture turned by hand
//
// A picture could be turned a quarter at a time or by a number typed. The
// owner, 13 December 2026, agreed a handle to drag was worth having: a round
// one that stands off the picture's top and goes round it with the pointer.

var A_TURN_IS_PULLED_TO_EVERY = 15;
var A_TURN_IS_PULLED_WITHIN = 4;
var THE_TURNING_HANDLE_STANDS_OFF = 22;

// How far a picture is turned when its handle is dragged to here: the
// direction from its middle to the pointer, in whole degrees clockwise from
// straight up, pulled to every fifteenth when within four of it, unless
// freely. null with the pointer on the middle itself, which is no direction.
function howFarAPictureIsTurnedTo(box, x, y, freely) {
    var across = x - (box.left + box.width / 2), down = y - (box.top + box.height / 2), turned, near;

    if (Math.abs(across) < 2 && Math.abs(down) < 2) {
        return null;
    }

    turned = ((Math.round(Math.atan2(across, -down) * 180 / Math.PI) % 360) + 360) % 360;

    if (!freely) {
        near = Math.round(turned / A_TURN_IS_PULLED_TO_EVERY) * A_TURN_IS_PULLED_TO_EVERY;

        if (Math.abs(near - turned) <= A_TURN_IS_PULLED_WITHIN) {
            turned = near % 360;
        }
    }

    return turned;
}

// Where the middle of the turning handle is, on the menu: off the top of
// the picture by a little, round its middle by as far as it is turned, and
// never off the menu, where it could not be taken hold of.
function whereTheTurningHandleIs(box, turned, stageWide, stageHigh) {
    var far = box.height / 2 + THE_TURNING_HANDLE_STANDS_OFF, by = (Number(turned) || 0) * Math.PI / 180;
    var x = Math.round(box.left + box.width / 2 + far * Math.sin(by));
    var y = Math.round(box.top + box.height / 2 - far * Math.cos(by));

    return { x: Math.max(6, Math.min(stageWide - 6, x)), y: Math.max(6, Math.min(stageHigh - 6, y)) };
}

// Whether a point is in a box that is turned about its middle: the point
// turned back, in the box as it was.
function isInTurned(box, turned, x, y) {
    var back = -(Number(turned) || 0) * Math.PI / 180, across, down;

    if (!box) {
        return false;
    }

    across = x - (box.left + box.width / 2);
    down = y - (box.top + box.height / 2);

    return Math.abs(across * Math.cos(back) - down * Math.sin(back)) <= box.width / 2
        && Math.abs(across * Math.sin(back) + down * Math.cos(back)) <= box.height / 2;
}

// A box stretched by one of its eight handles, named by the compass: "nw",
// "n", "ne", "e", "se", "s", "sw", "w". Never smaller than it may be and
// never past the stage's edge. keepShape holds the box to the shape it had,
// which is what a picture wants from a corner.
//
// Given the other parts' boxes, even none, the edges being pulled are pulled
// onto lines as a moved box is, and onto the grid when one is given: see
// anEdgePulled. Not a corner that keeps its shape, where a pull one way would
// be undone by the shape the other.
//
// mayHang is a picture, which may hang off the menu: only the edges the
// handle pulls are stopped at the stage's, so one hanging off the left is
// not jumped back onto the menu by a pull at its right. One bigger than the
// menu has its edges past the menu's already, and they stop where they were.
function aBoxStretched(box, handle, dx, dy, leastWide, leastHigh, keepShape, others, grid, mayHang) {
    var left = box.left, top = box.top, right = box.left + box.width, bottom = box.top + box.height;
    var shape = box.width / box.height, wide, high;

    if (handle.indexOf("w") >= 0) { left += dx; }
    if (handle.indexOf("e") >= 0) { right += dx; }
    if (handle.indexOf("n") >= 0) { top += dy; }
    if (handle.indexOf("s") >= 0) { bottom += dy; }

    if (others && !(keepShape && handle.length === 2)) {
        if (handle.indexOf("w") >= 0) { left = anEdgePulled(left, STAGE_WIDE, theirSides(others, true), grid); }
        if (handle.indexOf("e") >= 0) { right = anEdgePulled(right, STAGE_WIDE, theirSides(others, true), grid); }
        if (handle.indexOf("n") >= 0) { top = anEdgePulled(top, STAGE_HIGH, theirSides(others, false), grid); }
        if (handle.indexOf("s") >= 0) { bottom = anEdgePulled(bottom, STAGE_HIGH, theirSides(others, false), grid); }
    }

    if (left < 0 && !(mayHang && handle.indexOf("w") < 0)) { left = box.width > STAGE_WIDE ? Math.max(left, Math.min(0, box.left)) : 0; }
    if (top < 0 && !(mayHang && handle.indexOf("n") < 0)) { top = box.height > STAGE_HIGH ? Math.max(top, Math.min(0, box.top)) : 0; }
    if (right > STAGE_WIDE && !(mayHang && handle.indexOf("e") < 0)) { right = box.width > STAGE_WIDE ? Math.min(right, Math.max(STAGE_WIDE, box.left + box.width)) : STAGE_WIDE; }
    if (bottom > STAGE_HIGH && !(mayHang && handle.indexOf("s") < 0)) { bottom = box.height > STAGE_HIGH ? Math.min(bottom, Math.max(STAGE_HIGH, box.top + box.height)) : STAGE_HIGH; }

    if (right - left < leastWide) {
        if (handle.indexOf("w") >= 0) { left = right - leastWide; } else { right = left + leastWide; }
    }

    if (bottom - top < leastHigh) {
        if (handle.indexOf("n") >= 0) { top = bottom - leastHigh; } else { bottom = top + leastHigh; }
    }

    if (keepShape && handle.length === 2) {
        // The wider of what was asked decides, and the other side follows.
        wide = right - left;
        high = bottom - top;

        if (wide / high > shape) {
            wide = high * shape;
        } else {
            high = wide / shape;
        }

        if (handle.indexOf("w") >= 0) { left = right - wide; } else { right = left + wide; }
        if (handle.indexOf("n") >= 0) { top = bottom - high; } else { bottom = top + high; }
    }

    return {
        left: Math.round(left),
        top: Math.round(top),
        width: Math.round(right - left),
        height: Math.round(bottom - top)
    };
}

// Which of a box's edges a handle pulls.
function theSidesAHandleMoves(handle) {
    return {
        left: handle.indexOf("w") >= 0, right: handle.indexOf("e") >= 0,
        top: handle.indexOf("n") >= 0, bottom: handle.indexOf("s") >= 0
    };
}

