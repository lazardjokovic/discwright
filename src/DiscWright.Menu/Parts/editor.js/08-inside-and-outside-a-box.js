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

