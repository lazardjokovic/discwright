// ------------------- a picture made brighter or darker, paler, or softer
//
// xniwo, discwright#98, 30 December 2026, asked for brightness, saturation
// and blur, for a background words are hard to read on. The menu's engine can
// draw none of the three by itself, so a disc carries the picture already
// changed: PictureChange.cs, when it is built. Here is the same, by the pixel,
// for a page that arranges and for Try it, where it is chosen and seen. The
// sums are the app's to the last pixel, and a test holds the two together.

// What is asked of a picture: light from -100, black, to 100, white; vivid
// from 0, grey, through 100, as it is, to 200; and blur in the menu's pixels.
// Null when it is nothing.
function howAPictureIsChanged(light, vivid, blur) {
    var how = { light: Number(light) || 0, vivid: typeof vivid === "number" ? vivid : 100, blur: Number(blur) || 0 };

    return how.light === 0 && how.vivid === 100 && !(how.blur > 0) ? null : how;
}

// The softening of one edge: how far each of the three passes reaches, in the
// picture's own pixels, which are this many to one of the menu's.
function howFarItIsSoftened(blur, pixels) {
    return Math.floor(blur * pixels / 2 + 0.5);
}

// The pixels changed where they are: four numbers each, red, green, blue and
// how solid. The colour first and then the softening.
function changeThePixels(px, wide, high, how, across, down) {
    var count = wide * high * 4, share = how.vivid / 100, light = how.light / 100, towards = light > 0 ? 255 : 0, much = Math.abs(light), at, one, grey, value, clear = false;

    if (how.light !== 0 || how.vivid !== 100) {
        for (at = 0; at < count; at += 4) {
            grey = 0.299 * px[at] + 0.587 * px[at + 1] + 0.114 * px[at + 2];

            for (one = at; one < at + 3; one++) {
                value = grey + (px[one] - grey) * share;
                value = value < 0 ? 0 : value > 255 ? 255 : value;
                px[one] = Math.floor(value + (towards - value) * much + 0.5);
            }
        }
    }

    if (!(across > 0) && !(down > 0)) {
        return;
    }

    // What is see-through weighs as much as is seen of it, or its colour,
    // which nobody ever saw, would come out along every edge.
    for (at = 3; at < count && !clear; at += 4) {
        clear = px[at] !== 255;
    }

    for (at = 0; clear && at < count; at += 4) {
        for (one = at; one < at + 3; one++) {
            px[one] = Math.floor(px[one] * px[at + 3] / 255 + 0.5);
        }
    }

    for (at = 0; across > 0 && at < high; at++) {
        softenALine(px, at * wide * 4, 4, wide, across);
    }

    for (at = 0; down > 0 && at < wide; at++) {
        softenALine(px, at * 4, wide * 4, high, down);
    }

    for (at = 0; clear && at < count; at += 4) {
        for (one = at; one < at + 3; one++) {
            value = px[at + 3] === 0 ? 0 : Math.floor(px[one] * 255 / px[at + 3] + 0.5);
            px[one] = value > 255 ? 255 : value;
        }
    }
}

// One line of the picture, its four colours one after another: each pixel the
// middle of those round it, three times over, which is as good as nobody can
// tell from a lens. Past its end a line goes on as its last pixel.
function softenALine(px, start, step, count, reach) {
    var from = [], to = [], one, at, pass, sum, last = count - 1, whole = 2 * reach + 1, swap;

    for (one = 0; one < 4; one++) {
        for (at = 0; at < count; at++) {
            from[at] = px[start + at * step + one];
        }

        for (pass = 0; pass < 3; pass++) {
            sum = from[0] * (reach + 1);

            for (at = 1; at <= reach; at++) {
                sum += from[at < last ? at : last];
            }

            for (at = 0; at < count; at++) {
                to[at] = sum / whole;
                sum += from[at + reach + 1 < last ? at + reach + 1 : last] - from[at > reach ? at - reach : 0];
            }

            swap = from;
            from = to;
            to = swap;
        }

        for (at = 0; at < count; at++) {
            px[start + at * step + one] = Math.floor(from[at] + 0.5);
        }
    }
}
