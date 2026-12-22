// Whether a point is in a box.
function isIn(box, x, y) {
    return !!box && x >= box.left && x < box.left + box.width && y >= box.top && y < box.top + box.height;
}

// The box that holds all of some boxes, or null for none.
function theBoxAround(boxes) {
    var left = null, top, right, bottom, at;

    for (at = 0; at < boxes.length; at++) {
        if (!boxes[at]) {
            continue;
        }

        if (left === null) {
            left = boxes[at].left; top = boxes[at].top;
            right = boxes[at].left + boxes[at].width; bottom = boxes[at].top + boxes[at].height;
        } else {
            left = Math.min(left, boxes[at].left); top = Math.min(top, boxes[at].top);
            right = Math.max(right, boxes[at].left + boxes[at].width);
            bottom = Math.max(bottom, boxes[at].top + boxes[at].height);
        }
    }

    return left === null ? null : { left: left, top: top, width: right - left, height: bottom - top };
}

// Which pixels of a picture are outside the window it shapes: the
// see-through ones that can be reached from its edge. alphaAt answers how
// solid a pixel is, 0 to 255. The same rule the helper that shapes the real
// window follows, so what is shown cut away here is what is cut away there.
function whatIsOutside(wide, high, alphaAt) {
    var outside = [], todo = [], at, x, y;

    for (at = 0; at < wide * high; at++) {
        outside[at] = 0;
    }

    for (x = 0; x < wide; x++) { todo.push(x); todo.push((high - 1) * wide + x); }
    for (y = 0; y < high; y++) { todo.push(y * wide); todo.push(y * wide + wide - 1); }

    while (todo.length > 0) {
        at = todo.pop();

        if (outside[at] === 1 || alphaAt(at) >= 128) {
            continue;
        }

        outside[at] = 1;
        x = at % wide;
        y = (at - x) / wide;

        if (x > 0) { todo.push(at - 1); }
        if (x < wide - 1) { todo.push(at + 1); }
        if (y > 0) { todo.push(at - wide); }
        if (y < high - 1) { todo.push(at + wide); }
    }

    return outside;
}

// Which pixels a window's corners cut round take away, the same way: 1 for
// each cut, 0 for each kept, row by row. A pixel is cut when its middle is
// beyond the circle of its corner, which is near enough to what Windows cuts
// to show where the corners go. A radius bigger than half the menu is half.
function whatRoundCornersCut(wide, high, radius) {
    var outside = [], r = Math.min(radius, wide / 2, high / 2), x, y, across, down;

    for (y = 0; y < high; y++) {
        down = y < r ? r - y - 0.5 : y >= high - r ? y - (high - r) + 0.5 : 0;

        for (x = 0; x < wide; x++) {
            across = x < r ? r - x - 0.5 : x >= wide - r ? x - (wide - r) + 0.5 : 0;
            outside.push(across > 0 && down > 0 && across * across + down * down > r * r ? 1 : 0);
        }
    }

    return outside;
}

