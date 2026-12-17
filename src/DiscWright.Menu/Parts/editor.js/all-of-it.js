// Arranging the menu: the preview as an editor.
//
// This file is NEVER on a disc. It sits beside a preview that was opened to
// be arranged, and the page includes it only then. What it changes is the
// disc's design, DISC.design, and after every change the page draws itself
// again with wearTheDesign, the same lines a disc is drawn by, so what
// somebody arranges is the menu and not a drawing of one.
//
// Every change is saved as it is made, to design.json beside the page. There
// is no Save: the program that opened the preview reads the file, and Undo
// is for the change somebody did not mean.
//
// Like menu.js, the top of this file is rules with no page in them, which
// cscript can check: where a dragged box ends up, what it snaps to, how a
// design is written down. Everything that touches the page comes after.
//
// JScript, as menu.js is. No let, no const, no JSON, no trailing commas.

// ------------------------------------------------------------------- rules

// How near an edge or the middle a dragged thing is pulled onto it.
var SNAP_WITHIN = 6;

// The tools in groups: each heading and whatever follows it, up to the next
// heading, in a box of its own, with the heading drawn on the box's edge.
// What comes before the first heading is left outside every box.
//
// xniwo, discwright#98, 8 December 2026: "If the list of choices on the
// right ever becomes long (alot of options as text) consider ... Using simple
// borders around text for a group of functions". The headings had a rule
// over them and nothing under, so where one part's choices ended and the
// next began was read from the words alone.
//
// A heading here is only ever one the tools wrote. The one thing somebody
// chose that the tools write out is a file's name, see edFileName, which
// turns its brackets into words, and Windows refuses them in a name anyway.
function inGroups(html) {
    var parts = String(html).split("<h3>"), out = parts[0], at;

    for (at = 1; at < parts.length; at++) {
        out += "<div class=\"edGroup\"><h3>" + parts[at] + "</div>";
    }

    return out;
}

// How far apart the lines of the grid are, in the menu's own pixels, when
// the grid is on. 760 and 480 are whole tens and so are their halves, so the
// grid has a line along every edge of the menu and through its middle both
// ways, which are the lines a part is pulled onto already.
//
// xniwo, discwright#98, 8 December 2026: "Object grid snap alignment might
// help avoid object overlap issues". Parts put down by eye a pixel or two
// apart sat a pixel or two over each other, and nothing showed it.
var GRID_EVERY = 10;

// The line of a grid nearest a point, with a point halfway between two going
// to the further one along. No grid, every of 0 or none given, leaves the
// point where it is.
function onTheGrid(at, every) {
    return every > 0 ? Math.round(at / every) * every : at;
}

// The better of the best pull so far and one more: a line, and the point of
// the box that would be put on it, so far along from where the box starts.
// Only a nearer one takes over, so of two as near the one tried first wins.
function theNearerOf(best, line, start, along) {
    var far = Math.abs(line - (start + along));

    return far <= SNAP_WITHIN && far < best.far ? { far: far, start: line - along, line: line } : best;
}

// One side of a box, across the stage or down it, pulled onto a line when it
// is near enough to one. start is where the box begins along that side and
// size how far it runs. Its beginning, its middle and its end are each tried
// against the stage's two edges and its middle, any with any, as they always
// were. And against every other part's: edge with edge and middle with
// middle, since a middle on somebody's edge lines up nothing anyone can see.
// theirs are the other parts along the same side, each { start, size }.
//
// The nearest line within reach wins, and the stage's before a part's.
//
// The owner, 7 December 2026: "when people move parts around is there a
// change color indication like it's aligned with something else". There was
// the pull to the stage's own edges and middle and none to any other part,
// so a heading could not be put square over the buttons by hand, nor one
// picture level with another.
function aSidePulled(start, size, stageSize, theirs) {
    var mine = [0, size / 2, size], stage = [0, stageSize / 2, stageSize];
    var best = { far: SNAP_WITHIN + 1, start: start, line: null };
    var m, s, t, its;

    for (m = 0; m < mine.length; m++) {
        for (s = 0; s < stage.length; s++) {
            best = theNearerOf(best, stage[s], start, mine[m]);
        }
    }

    for (t = 0; theirs && t < theirs.length; t++) {
        its = theirs[t];
        best = theNearerOf(best, its.start, start, 0);
        best = theNearerOf(best, its.start + its.size, start, 0);
        best = theNearerOf(best, its.start, start, size);
        best = theNearerOf(best, its.start + its.size, start, size);
        best = theNearerOf(best, its.start + its.size / 2, start, size / 2);
    }

    return { start: best.start, line: best.line };
}

// One edge of a box being stretched, pulled onto the stage's edges and its
// middle and onto the edges of the other parts. Never onto a middle of
// theirs. Stretching pulled to nothing at all before, so a panel could not
// be made exactly as wide as the picture over it except by typing numbers.
//
// With a grid, an edge no line pulls goes to the grid's nearest line: a line
// of the stage or of another part is the one somebody can see, so it wins.
function anEdgePulled(at, stageSize, theirs, grid) {
    var best = { far: SNAP_WITHIN + 1, start: at, line: null }, t;

    best = theNearerOf(best, 0, at, 0);
    best = theNearerOf(best, stageSize / 2, at, 0);
    best = theNearerOf(best, stageSize, at, 0);

    for (t = 0; theirs && t < theirs.length; t++) {
        best = theNearerOf(best, theirs[t].start, at, 0);
        best = theNearerOf(best, theirs[t].start + theirs[t].size, at, 0);
    }

    return best.line === null ? onTheGrid(at, grid) : best.start;
}

// Other parts' boxes as one side sees them: where each begins and how far it
// runs, across the stage or down it.
function theirSides(others, across) {
    var sides = [], at;

    for (at = 0; others && at < others.length; at++) {
        sides.push(across ? { start: others[at].left, size: others[at].width } : { start: others[at].top, size: others[at].height });
    }

    return sides;
}

// A box moved by so much and kept on the stage. With snapping, its edges and
// its middle are pulled onto the stage's own edges and middle, and onto
// those of the other parts when their boxes are given: see aSidePulled.
// Which lines it took are said. What the page draws it asks whatLinesUp for,
// which finds every line the box ends up sharing and not only the one that
// pulled it.
//
// With a grid as well, a side that no line pulls starts on the grid's
// nearest line. Its start and not its end, so that a box moved along keeps
// the same side on the grid and does not hop from one to the other.
//
// mayHang is a picture: it may hang off an edge so long as its middle stays
// on the menu, see aPicturesBox.
function aBoxMoved(box, dx, dy, snapping, others, grid, mayHang) {
    var left = box.left + dx, top = box.top + dy;
    var across = { line: null }, down = { line: null };
    var offLeft = mayHang ? Math.floor(box.width / 2) : 0, offRight = mayHang ? box.width - Math.ceil(box.width / 2) : 0;
    var offTop = mayHang ? Math.floor(box.height / 2) : 0, offBottom = mayHang ? box.height - Math.ceil(box.height / 2) : 0;

    if (snapping) {
        across = aSidePulled(left, box.width, STAGE_WIDE, theirSides(others, true));
        down = aSidePulled(top, box.height, STAGE_HIGH, theirSides(others, false));
        left = across.line === null ? onTheGrid(left, grid) : across.start;
        top = down.line === null ? onTheGrid(top, grid) : down.start;
    }

    left = Math.round(left);
    top = Math.round(top);

    if (left > STAGE_WIDE - box.width + offRight) { left = STAGE_WIDE - box.width + offRight; }
    if (top > STAGE_HIGH - box.height + offBottom) { top = STAGE_HIGH - box.height + offBottom; }
    if (left < -offLeft) { left = -offLeft; }
    if (top < -offTop) { top = -offTop; }

    return { left: left, top: top, width: box.width, height: box.height, across: across.line, down: down.line };
}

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
// not jumped back onto the menu by a pull at its right.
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

    if (left < 0 && !(mayHang && handle.indexOf("w") < 0)) { left = 0; }
    if (top < 0 && !(mayHang && handle.indexOf("n") < 0)) { top = 0; }
    if (right > STAGE_WIDE && !(mayHang && handle.indexOf("e") < 0)) { right = STAGE_WIDE; }
    if (bottom > STAGE_HIGH && !(mayHang && handle.indexOf("s") < 0)) { bottom = STAGE_HIGH; }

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

// One shared line added to those found: a new one, or more of one that is
// there already, reaching as far as the furthest of them. part is which of
// the other parts shares it, or -1 for the stage.
function aLineNoted(found, across, at, from, to, part) {
    var line = null, n, p;

    for (n = 0; n < found.length; n++) {
        if ((across ? found[n].across : found[n].down) === at) {
            line = found[n];
        }
    }

    if (line === null) {
        line = across ? { across: at, from: from, to: to, stage: false, parts: [] } : { down: at, from: from, to: to, stage: false, parts: [] };
        found.push(line);
    } else {
        line.from = Math.min(line.from, from);
        line.to = Math.max(line.to, to);
    }

    if (part < 0) {
        line.stage = true;
        return;
    }

    for (p = 0; p < line.parts.length; p++) {
        if (line.parts[p] === part) {
            return;
        }
    }

    line.parts.push(part);
}

// The lines one side of a box shares with the stage and with the other
// parts. start and size are the box along that side, from and runs the box
// along the other, which is the way the line is drawn. asked is which of its
// beginning, middle and end are asked about.
function theLinesShared(found, across, start, size, from, runs, stageSize, stageRuns, others, asked) {
    var mine = [start, start + size / 2, start + size], stage = [0, stageSize / 2, stageSize];
    var m, s, t, k, its, theirs;

    for (m = 0; m < mine.length; m++) {
        if (!asked[m]) {
            continue;
        }

        for (s = 0; s < stage.length; s++) {
            if (Math.abs(mine[m] - stage[s]) <= 0.5) {
                aLineNoted(found, across, stage[s], 0, stageRuns, -1);
            }
        }

        for (t = 0; others && t < others.length; t++) {
            its = across
                ? { start: others[t].left, size: others[t].width, from: others[t].top, runs: others[t].height }
                : { start: others[t].top, size: others[t].height, from: others[t].left, runs: others[t].width };
            theirs = m === 1 ? [its.start + its.size / 2] : [its.start, its.start + its.size];

            for (k = 0; k < theirs.length; k++) {
                if (Math.abs(mine[m] - theirs[k]) <= 0.5) {
                    aLineNoted(found, across, theirs[k], Math.min(from, its.from), Math.max(from + runs, its.from + its.runs), t);
                }
            }
        }
    }
}

// Every line a box shares with the stage or with another part, for the page
// to draw, so that somebody sees what it is lined up with and not only feels
// the pull: an edge of its own on an edge of theirs, its middle on theirs,
// and any of the three on the stage's edges and middle. Half a pixel counts
// as the same line, since a box of an odd width has its middle between two.
//
// Each is { across: x, from: y, to: y } for a line that runs down the stage,
// or { down: y, from: x, to: x } for one that runs across it, reaching from
// the top of the higher of the two boxes to the foot of the lower. stage
// says the line is one of the stage's own, which run from edge to edge, and
// parts which of the others share it, by where they are in the list given.
//
// sides, when given, is which of the box's edges are asked about: every
// line of a box that was moved, and only the edges being pulled of one that
// is stretched, whose other edges have not moved.
function whatLinesUp(box, others, sides) {
    var found = [];

    theLinesShared(found, true, box.left, box.width, box.top, box.height, STAGE_WIDE, STAGE_HIGH, others,
        sides ? [!!sides.left, false, !!sides.right] : [true, true, true]);
    theLinesShared(found, false, box.top, box.height, box.left, box.width, STAGE_HIGH, STAGE_WIDE, others,
        sides ? [!!sides.top, false, !!sides.bottom] : [true, true, true]);

    return found;
}

// How many buttons a list this tall shows whole, under whatever stands over
// it in its box. One at least, as a list is never given less.
function howManyAListShows(high, above, button, gap) {
    var many = Math.floor((high - above + gap) / (button + gap));

    return many < 1 ? 1 : many;
}

// What a list's box is counted in. The one box holds the games on the main
// menu and, on a game's own screen, its add-ons under Install or Play, so
// "room for 2 buttons" read on one screen was wrong on the other: seen on a
// game's screen on 7 December 2026, over a box holding Install and room
// for one more.
function whatAListCounts(many, onAGamesScreen) {
    return (onAGamesScreen ? "add-on" : "game") + (many === 1 ? "" : "s");
}

// A list's box made to end on a whole button, the nearest to where it was
// stretched: the page cuts a list to whole buttons whatever it is given, see
// aListOfWholeButtons, so a box left anywhere else would have a strip at its
// foot that holds nothing. One button at least, and no more than the menu is
// tall. Pulled by its top, it is the top that gives and the foot that stays.
function aListsBoxOfWholeButtons(box, handle, above, button, gap) {
    var many = Math.round((box.height - above + gap) / (button + gap)), high, top;

    while (many > 1 && above + many * (button + gap) - gap > STAGE_HIGH) {
        many--;
    }

    if (many < 1) {
        many = 1;
    }

    high = above + many * (button + gap) - gap;
    top = handle.indexOf("n") >= 0 ? box.top + box.height - high : box.top;

    if (top > STAGE_HIGH - high) {
        top = STAGE_HIGH - high;
    }

    if (top < 0) {
        top = 0;
    }

    return { left: box.left, top: top, width: box.width, height: high };
}

// A list's box kept clear of the room its scrollbar stands in, to its right:
// see whereAListsBarStands. Stretched by its right edge it is made narrower,
// and otherwise it is moved back, so a list dragged to the edge of the menu
// stops where its bar would still be on it.
function aListsBoxClearOfItsBar(box, handle) {
    var most = STAGE_WIDE - BESIDE_THE_BUTTONS, left = box.left, wide = box.width;

    if (wide > most) {
        wide = most;
    }

    if (left + wide > most) {
        if (handle && handle.indexOf("e") >= 0) {
            wide = most - left;
        } else {
            left = most - wide;
        }
    }

    return { left: left, top: box.top, width: wide, height: box.height };
}

// A picture's own size brought down to fit the stage with room about it,
// keeping its shape, and never brought up.
function aPictureBroughtToFit(wide, high) {
    var most = Math.min(1, (STAGE_WIDE - 40) / wide, (STAGE_HIGH - 40) / high);

    return { width: Math.max(8, Math.round(wide * most)), height: Math.max(8, Math.round(high * most)) };
}

// Text as a design's file holds it: in quotes, with whatever would end them
// or break the line written as its code. Anything past plain ASCII is
// written as a code too, so the file reads the same whatever reads it.
function aQuoted(text) {
    var said = String(text), out = "\"", at, code, hex;

    for (at = 0; at < said.length; at++) {
        code = said.charCodeAt(at);

        if (code === 34 || code === 92) {
            out += String.fromCharCode(92) + said.charAt(at);
        } else if (code < 32 || code > 126) {
            hex = code.toString(16);

            while (hex.length < 4) {
                hex = "0" + hex;
            }

            out += String.fromCharCode(92) + "u" + hex;
        } else {
            out += said.charAt(at);
        }
    }

    return out + "\"";
}

// Anything of a design written down: numbers, yes and no, text, lists and
// the things with names, each key in the order it was given.
function written(value, indent) {
    var inner = indent + "  ", parts = [], key, at;

    if (value === null || value === undefined) {
        return "null";
    }

    if (typeof value === "number") {
        return isFinite(value) ? String(value) : "null";
    }

    if (typeof value === "boolean") {
        return value ? "true" : "false";
    }

    if (typeof value === "string") {
        return aQuoted(value);
    }

    if (Object.prototype.toString.call(value) === "[object Array]") {
        for (at = 0; at < value.length; at++) {
            parts.push(inner + written(value[at], inner));
        }

        return parts.length === 0 ? "[]" : "[\n" + parts.join(",\n") + "\n" + indent + "]";
    }

    for (key in value) {
        if (Object.prototype.hasOwnProperty.call(value, key)) {
            parts.push(inner + aQuoted(key) + ": " + written(value[key], inner));
        }
    }

    return parts.length === 0 ? "{}" : "{\n" + parts.join(",\n") + "\n" + indent + "}";
}

// Which way of writing a design needs: 1 when everything in it was known to
// 2.1.0, and 2 when something came after. A reader takes what it knows and
// leaves the rest, so 2.1.0 opened a template made here without a word and
// drew it without its moved bar, with its turned picture upright. It refuses
// a format above its own by name, so the file only has to say 2, and says it
// only when it must. MenuDesign.TheFormatItNeeds is the same rule.
//
// What came after 2.1.0: the disc's message with a place of its own, the
// list's own place on a game's screen, the list's bar as a part, and a
// picture turned, flipped, see-through or hanging off the menu's edge.
var THE_NEWEST_FORMAT = 2;

function theFormatADesignNeeds(says) {
    var at, picture, pictures = says && says.pictures ? says.pictures : [];

    if (says && (says.line || says.listOfAGame || says.bar)) {
        return THE_NEWEST_FORMAT;
    }

    for (at = 0; at < pictures.length; at++) {
        picture = pictures[at] || {};

        if ((picture.opacity !== undefined && Number(picture.opacity) !== 100) || Number(picture.turned) > 0 || Number(picture.turned) < 0
            || picture.flipAcross === true || picture.flipDown === true
            || picture.left < 0 || picture.top < 0
            || picture.left + picture.width > STAGE_WIDE || picture.top + picture.height > STAGE_HIGH) {
            return THE_NEWEST_FORMAT;
        }
    }

    return 1;
}

// A design as its file holds it. Only what somebody arranged: a part left as
// the menu comes is not written, so a menu nobody touched is a file that
// says nothing and a disc drawn as it always was.
function theDesignWritten(design) {
    var kept = { format: 1 }, tidy = design || {};

    if (tidy.border) { kept.border = tidy.border; }
    if (tidy.shaped === true) { kept.shaped = true; }
    if (tidy.panel) { kept.panel = tidy.panel; }
    if (tidy.headingAlign && tidy.headingAlign !== "left") { kept.headingAlign = tidy.headingAlign; }
    if (tidy.headingSize > 0) { kept.headingSize = tidy.headingSize; }
    if (tidy.buttons) { kept.buttons = tidy.buttons; }
    if (tidy.words) { kept.words = tidy.words; }
    if (typeof tidy.menuHeading === "string") { kept.menuHeading = tidy.menuHeading; }
    if (tidy.corner) { kept.corner = tidy.corner; }
    if (tidy.windowButtons) { kept.windowButtons = tidy.windowButtons; }
    if (tidy.pictures && tidy.pictures.length > 0) { kept.pictures = tidy.pictures; }
    if (theIconsAsAFileHoldsThem(tidy.icons, true, true)) { kept.icons = theIconsAsAFileHoldsThem(tidy.icons, true, true); }
    if (tidy.heading) { kept.heading = tidy.heading; }
    if (tidy.actions) { kept.actions = tidy.actions; }
    if (tidy.exit) { kept.exit = tidy.exit; }
    if (tidy.line) { kept.line = tidy.line; }
    else if (tidy.lineIn === "corner" || tidy.lineIn === "panel") { kept.lineIn = tidy.lineIn; }
    if (tidy.list) { kept.list = tidy.list; }
    if (tidy.listOfAGame) { kept.listOfAGame = tidy.listOfAGame; }
    if (tidy.bar) { kept.bar = tidy.bar; }

    // Beside the design rather than part of it: the app hands it to the
    // background's own framing, the one setting Artwork, music and extras
    // shows as well. See TheBackgroundWhole.FramedIn.
    if (tidy.backgroundKept) { kept.backgroundKept = theBackgroundKeptOf(tidy.backgroundKept); }

    kept.format = theFormatADesignNeeds(kept);

    return written(kept, "");
}

// The small buttons as a file holds them: only the ones that say something,
// and of each only what was asked for, what it wears or where it sits.
// A set of icons somebody shares is what they wear and nothing of where
// they sit, so using one does not move a button. name, when given, is what
// each picture is called in the file. Null when nothing is left to say.
function theIconsAsAFileHoldsThem(icons, whatTheyWear, whereTheySit, name) {
    var kept = null, at, icon, says, some, called = name || function (file) { return file; };

    for (at = 0; icons && at < ICONS_OF_A_MENU.length; at++) {
        icon = icons[ICONS_OF_A_MENU[at].name];
        says = {};
        some = false;

        if (icon && whatTheyWear && icon.picture) {
            says.picture = called(icon.picture);
            says.pictureLit = icon.pictureLit ? called(icon.pictureLit) : "";
            says.pictureOff = icon.pictureOff ? called(icon.pictureOff) : "";
            says.size = icon.size || 0;
            some = true;
        }

        if (icon && whereTheySit && sitsApart(icon)) {
            says.left = icon.left;
            says.top = icon.top;
            some = true;
        }

        if (some) {
            kept = kept || {};
            kept[ICONS_OF_A_MENU[at].name] = says;
        }
    }

    return kept;
}

// ------------------------------------------------- how big it is drawn
//
// xniwo, discwright#98, 8 December 2026: "being able to slightly enlarge or
// even maximise the editor window (whatever looks best) for the accurate
// positioning of objects". The menu is drawn bigger while it is arranged and
// is the same menu: everything is put where it goes in the menu's own
// pixels, so a disc made from it is the size it always was. Only the drawing
// is bigger, and a pixel of the menu is more than one of the screen.

// The sizes it can be drawn at. Four, so their buttons sit on one line.
var ED_SIZES = [1, 1.25, 1.5, 2];

// The room about the menu, the tools beside it and the words under it, in
// the window's own pixels, whatever size the menu is drawn at. At the size
// it always was this is the window it always had, 1080 by 600.
var ED_AROUND = 20;
var ED_TOOLS_WIDE = 280;
var ED_SAYS_HIGH = 88;

// What a window's frame and title bar add to the inside asked for, at most.
// A window that would not fit with them is a window too big for the screen.
// Measured on the test machine, 9 December 2026: 16 by 39 at 100% scaling,
// 18 by 47 at 125% and 22 by 56 at 150%, where a window allowed only 40 for
// them went 8 pixels into the taskbar.
var ED_FRAME_WIDE = 24;
var ED_FRAME_HIGH = 60;

// Where everything goes with the menu drawn at this size.
function theDeskAt(size) {
    var stageWide = Math.round(STAGE_WIDE * size), stageHigh = Math.round(STAGE_HIGH * size);

    return {
        size: size,
        stageWide: stageWide,
        stageHigh: stageHigh,
        toolsLeft: ED_AROUND + stageWide + ED_AROUND,
        saysTop: ED_AROUND + stageHigh + 12,
        wide: ED_AROUND + stageWide + ED_AROUND + ED_TOOLS_WIDE,
        high: ED_AROUND + stageHigh + 12 + ED_SAYS_HIGH
    };
}

// The sizes whose window the screen has room for, smallest first. The menu
// as it is is always one of them, even on a screen too small for it, since
// there is nothing smaller to offer.
function theSizesThatFit(roomWide, roomHigh) {
    var fit = [ED_SIZES[0]], at, desk;

    for (at = 1; at < ED_SIZES.length; at++) {
        desk = theDeskAt(ED_SIZES[at]);

        if (desk.wide + ED_FRAME_WIDE <= roomWide && desk.high + ED_FRAME_HIGH <= roomHigh) {
            fit.push(ED_SIZES[at]);
        }
    }

    return fit;
}

// The size the menu is arranged at until somebody chooses another: the
// biggest there is room for, which is what was asked for.
function theSizeToArrangeAt(roomWide, roomHigh) {
    var fit = theSizesThatFit(roomWide, roomHigh);

    return fit[fit.length - 1];
}

// A size in words, for its button.
function aSizeInWords(size) {
    return Math.round(size * 100) + "%";
}

// So far on the screen, as so far on the menu drawn at that size.
function onTheMenu(onTheScreen, size) {
    return Math.round(size > 0 ? onTheScreen / size : onTheScreen);
}

// ------------------------------------------------- a part kept as a file
//
// Any part of a menu can be kept as a file of its own and used in another
// menu: a border, the panel, the buttons, the small buttons, one picture, or
// the whole arrangement as a template. The owner, 6 December 2026: "people
// should be able to search / upload all parts of the menu not just the full
// templates".
//
// A part is a folder: one small file that says what kind of part it is and
// where things go, and its pictures beside it, named by their names alone.
// The file is the same file a whole design is kept in, with only that part's
// lines in it. Nothing in a part can name a file anywhere but beside itself.

// The kinds there are, as a file says them. The first is what a file that
// says no kind is taken to be, which is what every design file was before.
var KINDS_OF_PART = ["template", "border", "panel", "buttons", "small-buttons", "picture", "icons"];

// Twenty megabytes: far more than any picture a menu this size needs.
var MOST_A_PARTS_PICTURE_WEIGHS = 20 * 1024 * 1024;

// The last part of a path: the file's own name.
function theNameAlone(path) {
    var said = String(path === null || path === undefined ? "" : path);
    var cut = Math.max(said.lastIndexOf("\\"), said.lastIndexOf("/"));

    return cut < 0 ? said : said.substring(cut + 1);
}

// The folder a file is in, with no slash after it.
function theFolderOf(path) {
    var said = String(path === null || path === undefined ? "" : path);
    var cut = Math.max(said.lastIndexOf("\\"), said.lastIndexOf("/"));

    return cut < 0 ? "" : said.substring(0, cut);
}

// A picture a part names: a picture's name and nothing else. No folder, no
// drive, no two dots, so the only place it can be is beside the part's file.
function aPictureBesideAPart(name) {
    var said = String(name === null || name === undefined ? "" : name);

    return /^[^\\\/:*?"<>|'\r\n]{1,120}\.(png|jpe?g|gif|bmp)$/i.test(said) && said.indexOf("..") < 0 ? said : "";
}

// One part of a design as its own file holds it, with the pictures that
// have to go beside it. Null when that part is as the menu comes: there is
// nothing to keep. at is which picture, for a picture.
function aPartToKeep(design, kind, at) {
    var tidy = theDesignOf({ design: design || {} }, true);
    var says = { format: 1, kind: oneWordOf(kind, KINDS_OF_PART) };
    var whole = says.kind === "template";
    var files = [], named = {}, some = false, each, picture;

    // A file under its own name, or with a number after it when another
    // picture of this part already has that name.
    function beside(file) {
        var name = theNameAlone(file), dot = name.lastIndexOf(".");
        var stem = dot < 0 ? name : name.substring(0, dot), end = dot < 0 ? "" : name.substring(dot);
        var as = name, count = 1;

        while (named["as " + as.toLowerCase()] !== undefined && named["as " + as.toLowerCase()] !== file) {
            count++;
            as = stem + "-" + count + end;
        }

        if (named["as " + as.toLowerCase()] === undefined) {
            named["as " + as.toLowerCase()] = file;
            files.push({ from: file, as: as });
        }

        return as;
    }

    if ((whole || says.kind === "border") && tidy.border) {
        says.border = beside(tidy.border);
        some = true;

        if (tidy.shaped) {
            says.shaped = true;
        }
    }

    if ((whole || says.kind === "panel") && tidy.panel) {
        says.panel = tidy.panel;
        some = true;
    }

    // How the heading sits goes with the panel it sits in, and so do the
    // heading and what sits under the list when they were put outside it:
    // together they are where the words of the menu are.
    if ((whole || says.kind === "panel") && tidy.headingAlign !== "left") {
        says.headingAlign = tidy.headingAlign;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.headingSize > 0) {
        says.headingSize = tidy.headingSize;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.heading) {
        says.heading = tidy.heading;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.actions) {
        says.actions = tidy.actions;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.exit) {
        says.exit = tidy.exit;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.line) {
        says.line = tidy.line;
        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.list) {
        says.list = tidy.list;

        if (tidy.listOfAGame) {
            says.listOfAGame = tidy.listOfAGame;
        }

        some = true;
    }

    if ((whole || says.kind === "panel") && tidy.bar) {
        says.bar = tidy.bar;
        some = true;
    }

    if ((whole || says.kind === "buttons") && tidy.buttons) {
        says.buttons = {
            height: tidy.buttons.height,
            gap: tidy.buttons.gap,
            align: tidy.buttons.align,
            picture: tidy.buttons.picture ? beside(tidy.buttons.picture) : "",
            pictureLit: tidy.buttons.pictureLit ? beside(tidy.buttons.pictureLit) : "",
            colour: tidy.buttons.colour,
            opacity: tidy.buttons.opacity,
            edge: tidy.buttons.edge
        };
        some = true;
    }

    // What the buttons say goes with how they look.
    if ((whole || says.kind === "buttons") && tidy.words) {
        says.words = tidy.words;
        some = true;
    }

    if ((whole || says.kind === "small-buttons") && tidy.corner) {
        says.corner = tidy.corner;
        some = true;
    }

    if (whole && tidy.windowButtons) {
        says.windowButtons = tidy.windowButtons;
        some = true;
    }

    // What the small buttons wear is a part of its own, "icons", and where
    // each sits goes with where the row is. A template has both.
    each = theIconsAsAFileHoldsThem(tidy.icons, whole || says.kind === "icons", whole || says.kind === "small-buttons", beside);

    if (each) {
        says.icons = each;
        some = true;
    }

    if (whole || says.kind === "picture") {
        for (each = 0; each < tidy.pictures.length; each++) {
            if (whole || each === at) {
                picture = tidy.pictures[each];
                says.pictures = says.pictures || [];
                says.pictures.push(wearingWhatAPictureWore({ file: beside(picture.file), left: picture.left, top: picture.top, width: picture.width, height: picture.height }, picture));
                some = true;
            }
        }
    }

    says.format = theFormatADesignNeeds(says);

    return some ? { kind: says.kind, text: written(says, ""), files: files } : null;
}

// A design with a part from a file put into it. said is what the file says,
// already read by whatAFileSays, and folder is where the file is.
//
// Only what the file's kind is about is taken from it, whatever else it
// holds: a border's file cannot move the buttons. Every picture is looked
// for beside the file and nowhere else. And all of it goes through
// theDesignOf, like every design, so no number is off the stage and no
// colour is anything but a colour.
//
// The answer is the new design and the pictures it now names, or the reason
// in refused. The design handed in is not changed.
function aDesignWithAPart(design, said, folder) {
    var given = {}, kind, whole, clean, now, at, took = false, files = [], buttons, picture;

    function beside(name) {
        var bare = aPictureBesideAPart(name);

        return bare ? folder + "\\" + bare : "";
    }

    if (!said || typeof said !== "object" || said instanceof Array) {
        return { refused: "That file is not a part of a menu or a template." };
    }

    if (said.format !== undefined && !(Number(said.format) <= THE_NEWEST_FORMAT)) {
        return { refused: "That was made by a newer DiscWright than this one." };
    }

    kind = oneWordOf(said.kind, KINDS_OF_PART);
    whole = kind === "template";

    if (whole || kind === "border") {
        given.border = beside(said.border);
        given.shaped = said.shaped === true;
    }

    if (whole || kind === "panel") {
        given.panel = said.panel;
        given.headingAlign = said.headingAlign;
        given.headingSize = said.headingSize;
        given.heading = said.heading;
        given.actions = said.actions;
        given.exit = said.exit;
        given.line = said.line;
        given.lineIn = said.lineIn;
        given.list = said.list;
        given.listOfAGame = said.listOfAGame;
        given.bar = said.bar;
    }

    if ((whole || kind === "buttons") && said.buttons && typeof said.buttons === "object") {
        buttons = said.buttons;
        given.buttons = {
            height: buttons.height,
            gap: buttons.gap,
            align: buttons.align,
            picture: beside(buttons.picture),
            pictureLit: beside(buttons.pictureLit),
            colour: buttons.colour,
            opacity: buttons.opacity,
            edge: buttons.edge
        };
    }

    if (whole || kind === "buttons") {
        given.words = said.words;
    }

    if (whole || kind === "small-buttons") {
        given.corner = said.corner;
    }

    if (whole) {
        given.windowButtons = said.windowButtons;
    }

    // The small buttons, each picture looked for beside the file. Which of
    // what is said here is taken, what they wear or where they sit, is
    // decided once, below, where it is put into the menu.
    if ((whole || kind === "icons" || kind === "small-buttons") && said.icons && typeof said.icons === "object") {
        given.icons = {};

        for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
            picture = said.icons[ICONS_OF_A_MENU[at].name];

            if (picture && typeof picture === "object") {
                given.icons[ICONS_OF_A_MENU[at].name] = {
                    picture: beside(picture.picture),
                    pictureLit: beside(picture.pictureLit),
                    pictureOff: beside(picture.pictureOff),
                    size: picture.size,
                    left: picture.left,
                    top: picture.top
                };
            }
        }
    }

    if ((whole || kind === "picture") && said.pictures instanceof Array) {
        given.pictures = [];

        for (at = 0; at < said.pictures.length && at < 20; at++) {
            picture = said.pictures[at];

            if (picture && typeof picture === "object") {
                given.pictures.push(wearingWhatAPictureWore({ file: beside(picture.file), left: picture.left, top: picture.top, width: picture.width, height: picture.height }, picture));
            }
        }
    }

    clean = theDesignOf({ design: given }, true);
    now = theDesignOf({ design: design || {} }, true);

    // What is in clean is only what the file's kind is about: given was
    // filled by kind above, and that is the one place a kind is held to.
    if (whole) {
        took = !!(clean.border || clean.panel || clean.buttons || clean.corner || clean.windowButtons
            || clean.pictures.length > 0 || clean.headingAlign !== "left" || clean.headingSize > 0 || clean.words || clean.icons || clean.heading || clean.actions || clean.exit || clean.line || clean.list);
        now = clean;
    }

    if (clean.border) {
        now.border = clean.border;
        now.shaped = clean.shaped;
        took = true;
    }

    if (clean.panel) {
        now.panel = clean.panel;
        now.headingAlign = clean.headingAlign;
        now.headingSize = clean.headingSize;
        now.heading = clean.heading;
        now.actions = clean.actions;
        now.exit = clean.exit;
        now.line = clean.line;
        now.lineIn = clean.lineIn;
        now.list = clean.list;
        now.listOfAGame = clean.listOfAGame;
        now.bar = clean.bar;
        took = true;
    }

    if (clean.buttons) {
        now.buttons = clean.buttons;
        took = true;
    }

    if (clean.words) {
        now.words = clean.words;
        took = true;
    }

    if (clean.corner) {
        now.corner = clean.corner;
        took = true;
    }

    // A set of icons dresses the buttons it has pictures for and leaves
    // each where it sits. The small buttons' own file puts each where it
    // says, or back in the row, and leaves what each wears.
    for (at = 0; !whole && (kind === "icons" || kind === "small-buttons") && at < ICONS_OF_A_MENU.length; at++) {
        picture = clean.icons ? clean.icons[ICONS_OF_A_MENU[at].name] : null;
        buttons = now.icons ? now.icons[ICONS_OF_A_MENU[at].name] : null;

        if (kind === "icons" && picture && picture.picture) {
            now.icons = now.icons || {};
            now.icons[ICONS_OF_A_MENU[at].name] = {
                picture: picture.picture, pictureLit: picture.pictureLit, pictureOff: picture.pictureOff, size: picture.size,
                left: buttons ? buttons.left : undefined, top: buttons ? buttons.top : undefined
            };
            took = true;
        }

        if (kind === "small-buttons" && (picture || clean.corner) && !ICONS_OF_A_MENU[at].ofTheWindow) {
            if (picture || buttons) {
                now.icons = now.icons || {};
                now.icons[ICONS_OF_A_MENU[at].name] = {
                    picture: buttons ? buttons.picture : "", pictureLit: buttons ? buttons.pictureLit : "",
                    pictureOff: buttons ? buttons.pictureOff : "", size: buttons ? buttons.size : 0,
                    left: picture ? picture.left : undefined, top: picture ? picture.top : undefined
                };
            }

            took = took || sitsApart(picture);
        }
    }

    // Tidied once more, so a button left saying nothing is dropped.
    now.icons = theIconsOfTheDesign(now.icons, true);

    // A picture is added to the ones there are, never in place of them.
    if (kind === "picture") {
        if (clean.pictures.length > 0 && now.pictures.length >= 20) {
            return { refused: "This menu has twenty pictures already, which is as many as one holds." };
        }

        for (at = 0; at < clean.pictures.length && now.pictures.length < 20; at++) {
            now.pictures.push(clean.pictures[at]);
            took = true;
        }
    }

    if (!took) {
        return { refused: whole ? "That template arranges nothing." : "That file says it is a part of a menu, but the part is not in it." };
    }

    // Every picture the taken part names, for whoever asked to see it is there.
    if ((whole || kind === "border") && clean.border) { files.push(clean.border); }

    if ((whole || kind === "buttons") && clean.buttons) {
        if (clean.buttons.picture) { files.push(clean.buttons.picture); }
        if (clean.buttons.pictureLit) { files.push(clean.buttons.pictureLit); }
    }

    if (whole || kind === "picture") {
        for (at = 0; at < clean.pictures.length; at++) {
            files.push(clean.pictures[at].file);
        }
    }

    // Only of a kind that dresses them: the small buttons' own file takes no picture.
    for (at = 0; (whole || kind === "icons") && clean.icons && at < ICONS_OF_A_MENU.length; at++) {
        picture = clean.icons[ICONS_OF_A_MENU[at].name];

        if (picture && picture.picture) {
            files.push(picture.picture);
            if (picture.pictureLit) { files.push(picture.pictureLit); }
            if (picture.pictureOff) { files.push(picture.pictureOff); }
        }
    }

    return { design: now, kind: kind, files: files };
}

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

// ------------------------------------------------------------ the checks
//
// xniwo, discwright#98, 8 December 2026: "a potential checklist to ensure
// the menu works". What it checks is what the owner chose: that Install and
// Play can be reached, that Exit can, that nothing runs off the menu, and
// that nothing sits on anything else. Said while the menu is arranged,
// rather than found on a burned disc.

// How far two boxes must cover each other, both ways, before one is said to
// be on the other, and how far a box must run past an edge before it is
// said to run off. Parts put edge to edge touch and are not on each other,
// and a pixel of a rounded drag is nobody's mistake.
var A_PIXEL_OR_TWO = 2;

// Every pair of parts whose boxes cover each other by more than that, each
// pair once, in the order the parts are given. parts are { name, box }; a
// part with no box is not on the screen, and is left out.
function whatSitsOnWhat(parts) {
    var found = [], a, b, one, other, wide, high;

    for (a = 0; parts && a < parts.length; a++) {
        for (b = a + 1; b < parts.length; b++) {
            one = parts[a].box;
            other = parts[b].box;

            if (!one || !other) {
                continue;
            }

            wide = Math.min(one.left + one.width, other.left + other.width) - Math.max(one.left, other.left);
            high = Math.min(one.top + one.height, other.top + other.height) - Math.max(one.top, other.top);

            if (wide > A_PIXEL_OR_TWO && high > A_PIXEL_OR_TWO) {
                found.push({ one: parts[a].name, other: parts[b].name });
            }
        }
    }

    return found;
}

// Every part whose box runs past an edge of the menu by more than a pixel
// or two, with the first edge it runs past of left, top, right and bottom.
// Then, for a window that takes its border's shape, every part with any of
// itself in what is cut away, a pixel or two in from its edges: outside is
// what whatIsOutside found, one to a pixel, 1 for cut away, or null for a
// window of the menu's own shape. A part with no box is left out.
function whatRunsOffTheMenu(parts, outside) {
    var found = [], at, box, edge;

    for (at = 0; parts && at < parts.length; at++) {
        box = parts[at].box;

        if (!box) {
            continue;
        }

        edge = box.left < -A_PIXEL_OR_TWO ? "left"
            : box.top < -A_PIXEL_OR_TWO ? "top"
            : box.left + box.width > STAGE_WIDE + A_PIXEL_OR_TWO ? "right"
            : box.top + box.height > STAGE_HIGH + A_PIXEL_OR_TWO ? "bottom"
            : outside && howMuchIsCutAway(box, outside) > 0 ? "shape"
            : "";

        if (edge) {
            found.push({ name: parts[at].name, edge: edge });
        }
    }

    return found;
}

// Of what was found while the disc's line was said, only what the line is
// in: a part off the menu that is the line, a pair one of which is.
//
// The checks measured the line with the screen fitted round it, the list
// cut short to make it room, and everything else as the screen stands at
// rest, the list at its full height and Exit that much lower. So a line
// that fits was said to lie over an Exit that is not there while the line
// is: three crosses on a full disc nobody had arranged. Seen on the test
// machine, 14 December 2026, on fourteen games with a manual and extras.
// Now each is measured as it stands with the other, and what the screen
// fitted round the line finds about anything else is not news: the same
// parts were measured at rest, which is how they are seen.
function onlyWhatTheLineIsIn(found) {
    var kept = [], at;

    for (at = 0; found && at < found.length; at++) {
        if (found[at].name === "line" || found[at].one === "line" || found[at].other === "line") {
            kept.push(found[at]);
        }
    }

    return kept;
}

// The room the line has in the panel, of where its words are and what holds
// them: what shows of it, and no more. The screen was fitted round words as
// long as a disc says while it installs, so this is what the menu gives
// such a line, cut to whole lines and scrolling past that. A line with a
// place of its own is measured by theRoomALineIsGiven instead.
function theRoomALineHasInThePanel(words, holds) {
    if (!words) {
        return null;
    }

    return { left: words.left, top: words.top, width: words.width,
        height: holds ? Math.min(words.height, holds.top + holds.height - words.top) : words.height };
}

// Whether the part in hand is in the way where it stands: on another part,
// or off the menu, by what edCheckThisScreen found on the screen showing.
// Exit is held against the others by itself, see edCheckThisScreen, and a
// part the checks do not hold against anything, the panel or a picture, is
// never in the way.
//
// xniwo, 12 December 2026: the checks said afterwards, in a list, that a
// part had been put on another, and nothing said so on the part while it
// was being put there. The owner agreed that the box round it should.
function isAPartInTheWay(part, found) {
    var on, off, at;

    if (!part || !found) {
        return false;
    }

    on = (found.on || []).concat(found.exitOn || []);
    off = (found.off || []).concat(found.exitOff || []);

    for (at = 0; at < on.length; at++) {
        if (on[at].one === part || on[at].other === part) {
            return true;
        }
    }

    for (at = 0; at < off.length; at++) {
        if (off[at].name === part) {
            return true;
        }
    }

    return false;
}

// How many pixels of a box are cut away, leaving out a pixel or two all
// round it, as the edges are left out.
function howMuchIsCutAway(box, outside) {
    var left = Math.max(0, Math.ceil(box.left) + A_PIXEL_OR_TWO), right = Math.min(STAGE_WIDE, Math.floor(box.left + box.width) - A_PIXEL_OR_TWO);
    var top = Math.max(0, Math.ceil(box.top) + A_PIXEL_OR_TWO), bottom = Math.min(STAGE_HIGH, Math.floor(box.top + box.height) - A_PIXEL_OR_TWO);
    var cut = 0, x, y;

    for (y = top; y < bottom; y++) {
        for (x = left; x < right; x++) {
            if (outside[y * STAGE_WIDE + x] === 1) {
                cut++;
            }
        }
    }

    return cut;
}

// The lines the checks give, from what they found on every screen the
// disc has: found.chooser, the main menu's, or null on a disc of one game,
// and found.games, one for each game's screen. Each has on and off for the
// parts and exitOn and exitOff for Exit, as edCheckThisScreen finds them.
// showing is the screen showing, "chooser" or the number of a game. It is
// looked at first, then the main menu and the games in order, and a line
// about any but the screen showing says which screen it is about.
//
// say holds the words that are the disc's own: say.part(name), a part as
// it goes in the middle of a sentence; say.game(index), a game's name; and
// what a game's own buttons are called, say.list of one game's and
// say.lists of all of them, which on a disc of installers are both
// "Install and Play".
//
// Each line is { ok, words } and, when it is not ok, part and screen, to go
// and see it. The first is a game's own buttons, and on the main menu the
// list of games they are reached through; the second is Exit; then one line
// for each part off the menu, or one saying there is none; then one for
// each two parts on each other, or one saying there are none. The same
// thing found on several screens is said once, about the first of them.
function whatTheChecksSay(found, showing, say) {
    var order = [showing, "chooser"], screens = [], lines = [], list = [], exit = [], off = [], on = [], s, f, at, each, screen;

    for (at = 0; found.games && at < found.games.length; at++) {
        order.push(at);
    }

    for (at = 0; at < order.length; at++) {
        if ((order[at] === "chooser" ? found.chooser : found.games && found.games[order[at]]) && !aScreenIn(screens, order[at])) {
            screens.push(order[at]);
        }
    }

    for (s = 0; s < screens.length; s++) {
        screen = screens[s];
        f = screen === "chooser" ? found.chooser : found.games[screen];

        for (at = 0; at < f.off.length; at++) {
            addAProblemOnce(off, { name: f.off[at].name, edge: f.off[at].edge, screen: screen }, ["name", "edge"]);

            if (f.off[at].name === "list") {
                addAProblemOnce(list, { onTheMainMenu: screen === "chooser", edge: f.off[at].edge, screen: screen }, ["onTheMainMenu", "edge"]);
            }
        }

        for (at = 0; at < f.on.length; at++) {
            each = f.on[at];
            addAProblemOnce(on, { one: each.one, other: each.other, screen: screen }, ["one", "other"]);

            if (each.one === "list" || each.other === "list") {
                addAProblemOnce(list, { onTheMainMenu: screen === "chooser", other: each.one === "list" ? each.other : each.one, screen: screen },
                    ["onTheMainMenu", "other"]);
            }
        }

        for (at = 0; at < f.exitOff.length; at++) {
            addAProblemOnce(exit, { edge: f.exitOff[at].edge, screen: screen }, ["edge"]);
        }

        for (at = 0; at < f.exitOn.length; at++) {
            if (f.exitOn[at].one === "exit") {
                addAProblemOnce(exit, { other: f.exitOn[at].other, screen: screen }, ["other"]);
            }
        }
    }

    // The install page of each game a set gathers, after the screens: it is
    // only reached from its game's, and is about the panel that holds it.
    for (s = 0; found.installs && s < found.installs.length; s++) {
        f = found.installs[s];

        for (at = 0; at < f.off.length; at++) {
            addAProblemOnce(off, { name: "installPage", edge: f.off[at].edge, screen: f.game }, ["name", "edge"]);
        }

        for (at = 0; at < f.on.length; at++) {
            addAProblemOnce(on, { one: "installPage", other: f.on[at].other, screen: f.game }, ["one", "other"]);
        }
    }

    // The install page by the game it is for, and not by the screen it is
    // on, since nobody can be on it while arranging.
    function named(name, screen) {
        return name === "installPage" ? "the install page of " + say.game(screen) : say.part(name);
    }

    function whereFor(name, screen) {
        return name === "installPage" ? "" : where(screen);
    }

    // Show goes to the game's screen and chooses the panel, which is what
    // has to be bigger or put elsewhere for its install page to fit.
    function toShow(name) {
        return name === "installPage" ? "panel" : name;
    }

    function where(screen) {
        return screen === showing ? "" : screen === "chooser" ? " On the main menu." : " On the screen for " + say.game(screen) + ".";
    }

    function runsOff(edge, plural) {
        return edge === "shape" ? (plural ? "are" : "is") + " cut away by the border's shape"
            : (plural ? "run" : "runs") + " off the " + edge + " edge";
    }

    if (list.length === 0) {
        lines.push({ ok: true, words: say.lists + " can be reached." });
    } else if (list[0].onTheMainMenu) {
        lines.push({
            ok: false, part: "list", screen: list[0].screen,
            words: "The list of games " + (list[0].edge ? runsOff(list[0].edge, false) : "overlaps " + say.part(list[0].other)) + "." + where(list[0].screen)
        });
    } else {
        lines.push({
            ok: false, part: "list", screen: list[0].screen,
            words: say.list + " " + (list[0].edge ? runsOff(list[0].edge, true) : "overlap " + say.part(list[0].other)) + "." + where(list[0].screen)
        });
    }

    lines.push(exit.length === 0
        ? { ok: true, words: "Exit can be reached." }
        : {
            ok: false, part: "exit", screen: exit[0].screen,
            words: "Exit " + (exit[0].edge ? runsOff(exit[0].edge, false) : "overlaps " + say.part(exit[0].other)) + "." + where(exit[0].screen)
        });

    if (off.length === 0) {
        lines.push({ ok: true, words: "Nothing runs off the menu." });
    }

    for (at = 0; at < off.length; at++) {
        lines.push({
            ok: false, part: toShow(off[at].name), screen: off[at].screen,
            words: (off[at].edge === "shape" ? "Cut away by the border's shape: " : "Off the " + off[at].edge + " edge: ")
                + named(off[at].name, off[at].screen) + "." + whereFor(off[at].name, off[at].screen)
        });
    }

    if (on.length === 0) {
        lines.push({ ok: true, words: "No part is on another." });
    }

    for (at = 0; at < on.length; at++) {
        lines.push({
            ok: false, part: toShow(on[at].one), screen: on[at].screen,
            words: "On each other: " + named(on[at].one, on[at].screen) + " and " + say.part(on[at].other) + "." + whereFor(on[at].one, on[at].screen)
        });
    }

    return lines;
}

// Whether a screen is among these already: "chooser", or a game's number.
function aScreenIn(screens, screen) {
    var at;

    for (at = 0; at < screens.length; at++) {
        if (screens[at] === screen) {
            return true;
        }
    }

    return false;
}

// Adds a problem unless one the same in what matters is already there: the
// same thing found on both screens is said once, about the first.
function addAProblemOnce(problems, problem, matters) {
    var at, k, same;

    for (at = 0; at < problems.length; at++) {
        same = true;

        for (k = 0; k < matters.length; k++) {
            if (problems[at][matters[k]] !== problem[matters[k]]) {
                same = false;
            }
        }

        if (same) {
            return;
        }
    }

    problems.push(problem);
}

// -------------------------------------------------------------- the page
//
// From here on everything touches the page, and nothing here can be run
// under cscript. It was driven in the real mshta instead: see the prototype's
// write-up.

var arranging = {
    part: "",          // which part is chosen: "panel", "buttons", "list", "heading", "corner", "windowButtons", "border", "picture0"...
    held: null,        // a drag in hand
    linedUp: false,    // the part in hand shares a line with another: see edDrawLines
    inTheWay: false,   // the part in hand is on another or off the menu: see isAPartInTheWay
    fading: 0,         // the timer that takes away what the keys showed lining up
    undo: [],          // designs as text, oldest first
    redo: [],
    outsideOf: "",     // which border the cut-away drawing was made from
    outside: null,     // what that border cuts away, one to a pixel as whatIsOutside gives it, or null
    checked: null,     // what the checks last found, see edChecks
    checkedFor: "",    // what they went by when they found it, see edWhatTheChecksGoBy
    checking: null,    // the timer that has them look again, see edCheckSoon
    game: 0,           // which game's screen is shown when a game's is, see edTheGameShown
    cutFor: "",        // how wide a button was when a game's screen last cut its add-ons' names to fit one
    size: 1,           // how big the menu is drawn: see theDeskAt
    grid: 0,           // how far apart the grid's lines are while it is on, and 0 while it is off
    movedOn: false,    // the disc has changed in DiscWright's window since this page was written: see edLookWhetherTheDiscMovedOn
    sizes: [1]         // the sizes the screen has room for, read once when arranging starts
};

var ED_COLOURS = ["#060E11", "#000000", "#FFFFFF", "#1B2A30", "#2A1A0E", "#3A2B12", "#0C2B2E", "#2B0F14", "#101C3A", "#E8D9B0"];

function el(id) {
    return document.getElementById(id);
}

// The design as it stands, never null while arranging.
function theDesign() {
    if (!DISC.design || typeof DISC.design !== "object") {
        DISC.design = {};
    }

    // Where the line rests is said in a word from the first, as the design
    // came: unsaid, it would go by whether anything else is arranged, and
    // the first picture dropped on a menu as it comes would send the line
    // from its corner back under the buttons. See theDesignOf.
    if (!DISC.design.line && DISC.design.lineIn !== "corner" && DISC.design.lineIn !== "panel") {
        DISC.design.lineIn = theDesignOf(DISC, true).lineIn;
    }

    if (!DISC.design.pictures) {
        DISC.design.pictures = [];
    }

    return DISC.design;
}

function startArranging() {
    var sheet = document.createStyleSheet();
    var stage = el("stage");
    var glass, tools, says, pick, grid, at, kept, handles = ["nw", "n", "ne", "e", "se", "s", "sw", "w"], html = "";

    sheet.cssText =
        "body { background: #23272E; }"
        + "#edGlass { position: absolute; left: 0; top: 0; width: 760px; height: 480px; z-index: 50; background: url(about:blank); cursor: default; }"
        + ".edRenaming { background: #0B1418; color: #FFFFFF; border: 1px solid #FFD24A; padding: 0 6px; box-sizing: border-box; margin: 0; } .edRenaming::-ms-clear { display: none; }"
        + "#edOutside { position: absolute; left: 0; top: 0; z-index: 40; display: none; }"
        + "#edGrid { position: absolute; left: 0; top: 0; z-index: 45; display: none; }"
        + "#edChosen { position: absolute; border: 1px dashed #FFD24A; display: none; box-sizing: border-box; }"
        + ".edHandle { position: absolute; width: 9px; height: 9px; background: #FFD24A; border: 1px solid #23272E; font-size: 1px; }"
        + "#edChosen.edLinedUp { border-color: #FF4AD2; }"
        // In the way wins over lined up: a part can be both, and being on
        // another part is the one that stops a disc being right.
        // Two pixels and a wash of the same red over the part: one red pixel
        // was lost among the lines of what it was lined up with, seen on the
        // test machine.
        + "#edChosen.edInTheWay { border: 2px solid #FF5A4A; background: rgba(255, 90, 74, 0.25); }"
        + "#edChosen.edInTheWay .edHandle { background: #FF5A4A; }"
        + "#edChosen #edHturn, #edChosen.edInTheWay #edHturn { width: 11px; height: 11px; border-radius: 7px; background: #7FD4FF; cursor: crosshair; }"
        + "#edGuides { position: absolute; left: 0; top: 0; width: 0; height: 0; }"
        // A dark edge either side of each line and round each box: one
        // pixel of the lines' colour alone was lost on a bright picture,
        // and on one with that colour in it could not be seen at all.
        + ".edLine { position: absolute; background: #FF4AD2; outline: 1px solid rgba(0, 0, 0, 0.5); font-size: 1px; z-index: 60; }"
        + ".edWith { position: absolute; border: 1px solid #FF4AD2; outline: 1px solid rgba(0, 0, 0, 0.5); background: rgba(255, 74, 210, 0.1);"
        + " box-sizing: border-box; font-size: 1px; z-index: 59; }"
        + "#edTools { position: absolute; left: 800px; top: 0; width: 280px; height: 600px; background: #2E333B; color: #D7DCE2;"
        + " font-family: 'Segoe UI', Tahoma, sans-serif; font-size: 12px; text-transform: none; letter-spacing: 0; overflow-x: hidden; overflow-y: auto; }"
        + "#edTools h2 { margin: 0; padding: 12px 14px 8px 14px; font-size: 13px; font-weight: bold; color: #FFFFFF; letter-spacing: 0; text-transform: none; }"
        // A group is a box with its heading on its top edge, the way a
        // window's own groups are drawn. It is drawn in the margin the rows
        // already had: 6 outside it, its edge, and 7 inside are the 14 a
        // row came in by from each side, so everything in a group sits
        // exactly where it sat before.
        + "#edTools .edGroup { margin: 18px 6px 6px 6px; padding: 0 0 4px 0; border: 1px solid #4F5763; border-radius: 4px; }"
        + "#edTools .edGroup .edRow, #edTools .edGroup .edNote { margin-left: 7px; margin-right: 7px; }"
        + "#edTools .edGroup .edPart { padding-left: 7px; padding-right: 7px; }"
        + "#edTools .edGroup .edFileOf { margin-left: 67px; }"
        // A table, not an inline block, so the heading is as wide as its
        // words and still a block: on a line of its own its line's height
        // would not let the negative margin pull the first row up to it.
        + "#edTools h3 { display: table; position: relative; top: -9px; margin: 0 0 -6px 8px; padding: 0 6px; background: #2E333B;"
        + " font-size: 12px; line-height: 16px; font-weight: bold; color: #FFFFFF; }"
        + ".edPart { display: block; padding: 5px 14px; color: #D7DCE2; text-decoration: none; cursor: default; }"
        + ".edPart:hover { background: #3A404A; }"
        + ".edPart.on { background: #FFD24A; color: #1B1D21; }"
        + ".edPart span { float: right; color: #8C95A1; }"
        + ".edPart.on span { color: #5A4A10; }"
        + ".edRow { margin: 5px 14px; line-height: 22px; }"
        + ".edRow { white-space: nowrap; } .edRow label { display: inline-block; width: 56px; color: #AEB6C1; }"
        + ".edRow input.n { width: 44px; height: 18px; border: 1px solid #555C68; background: #1F2329; color: #FFFFFF; font-family: inherit; font-size: 12px; padding: 1px 3px; }"
        + ".edRow input.c { width: 64px; height: 18px; border: 1px solid #555C68; background: #1F2329; color: #FFFFFF; font-family: Consolas, monospace; font-size: 12px; padding: 1px 3px; }"
        + ".edB { display: inline-block; padding: 2px 9px; margin: 0 4px 4px 0; border: 1px solid #5B6370; background: #3A404A; color: #FFFFFF; text-decoration: none; cursor: default; line-height: 18px; }"
        + ".edB:hover { background: #4A515D; }"
        + ".edB.on { background: #FFD24A; border-color: #FFD24A; color: #1B1D21; }"
        + ".edB.off { color: #7A828E; border-color: #454B55; background: #2E333B; }"
        + ".edSizes label { width: 52px; } .edSizes .edB { padding: 2px 6px; margin-right: 3px; }"
        + ".edSw { display: inline-block; width: 16px; height: 16px; margin: 0 3px -3px 0; border: 1px solid #8C95A1; font-size: 1px; }"
        + ".edNote { margin: 6px 14px; color: #8C95A1; line-height: 16px; }"
        + ".edFile { color: #FFD24A; word-wrap: break-word; }"
        // A check: a tick or a cross, and what it found. The cross is the
        // red the tools already say a problem in.
        + ".edCheck { color: #D7DCE2; } .edCheck b { display: inline-block; width: 14px; font-weight: bold; }"
        + ".edCheck b.ok { color: #7FD18B; } .edCheck b.no { color: #FF8A7A; } .edCheck .edB { margin: 0 0 0 4px; padding: 0 6px; }"
        // The name of a file chosen in the row above it: up against that row, in under its buttons, with a rule down its side,
        // and well clear of the row after. xniwo, discwright#98, 8 December 2026: the names "are closer to the next option to add a
        // file, so perhaps moving them closer to what they relate to may help, or using a small divider".
        + ".edFileOf { margin: -3px 14px 12px 74px; padding-left: 6px; border-left: 2px solid #8A7226; }"
        + "#edSays { position: absolute; left: 20px; top: 512px; width: 760px; color: #AEB6C1; font-family: 'Segoe UI', Tahoma, sans-serif;"
        + " font-size: 12px; line-height: 17px; text-transform: none; letter-spacing: 0; }"
        + "#edSays b { color: #FFFFFF; }"
        + "#edSays .edLinedUpWith { color: #FF8AE2; }";

    // The stage on a desk, with room about it, so its own edge can be seen.
    stage.style.left = "20px";
    stage.style.top = "20px";

    // What is cut away from a window that takes its border's shape.
    pick = document.createElement("canvas");
    pick.id = "edOutside";
    pick.width = STAGE_WIDE;
    pick.height = STAGE_HIGH;
    stage.appendChild(pick);

    // The grid, over the menu and under the sheet that takes the presses.
    grid = document.createElement("canvas");
    grid.id = "edGrid";
    grid.width = STAGE_WIDE;
    grid.height = STAGE_HIGH;
    stage.appendChild(grid);

    // A sheet over the whole menu that takes every press, so a button being
    // arranged is not a button being pressed. It needs something behind it:
    // in this engine a box of nothing lets a press fall through.
    glass = document.createElement("div");
    glass.id = "edGlass";

    html = "<div id=\"edChosen\">";

    for (at = 0; at < handles.length; at++) {
        html += "<div class=\"edHandle\" id=\"edH" + handles[at] + "\"></div>";
    }

    // The one a picture is turned by. A handle like the rest, so a press on
    // it is taken as theirs is, and round and blue so it is not one of them.
    html += "<div class=\"edHandle\" id=\"edHturn\" title=\"Drag to turn the picture. Alt turns it freely.\"></div>";
    html += "</div><div id=\"edGuides\"></div>";
    glass.innerHTML = html;
    stage.appendChild(glass);

    glass.onmousedown = edPressed;
    glass.onmousemove = edMoved;
    glass.onmouseup = edLetGo;
    glass.onlosecapture = edLetGo;
    glass.ondblclick = edPressedTwice;

    tools = document.createElement("div");
    tools.id = "edTools";
    document.body.appendChild(tools);

    says = document.createElement("div");
    says.id = "edSays";
    document.body.appendChild(says);

    document.onkeydown = edKey;
    document.onmousewheel = edWheel;
    document.onmousemove = null;
    document.title = "Arranging the menu of " + DISC.game;

    // Only the small buttons this disc will show, as Try it shows them. See
    // edShowTheSmallButtons, and theSmallButtonsShownWhileArranging for why.
    arranging.showTheOthers = false;
    edShowTheSmallButtons();

    // The heading as the window has it, so that a heading typed here and
    // then undone goes back to it, in the window as well. See edRename.
    theDesign().menuHeading = DISC.look && DISC.look.heading ? String(DISC.look.heading) : "";

    arranging.sizes = theSizesThatFit(screen.availWidth, screen.availHeight);
    kept = theDeskKeptIn(edReadTheDeskKept(), arranging.sizes);
    edPlaceTheDesk(kept.size || theSizeToArrangeAt(screen.availWidth, screen.availHeight));

    theDesign();
    wearTheDesign();
    edChoose("");
    edDrawTheOutside();

    if (kept.grid > 0) {
        edGrid(kept.grid);
    }

    edGoWhereThePageWas();
}

// The menu drawn at this size, the tools and the words moved to make room,
// and the window made the size of it all.
//
// Drawn bigger by a transform and not by zoom, so that nothing inside the
// menu is laid out again: every part keeps its own pixels, and only what is
// read off the screen is turned back into them, in edBoxOf and edPoint.
function edPlaceTheDesk(size) {
    var desk = theDeskAt(size), stage = el("stage"), tools = el("edTools"), says = el("edSays");

    arranging.size = size;
    stage.style.msTransformOrigin = "0 0";
    stage.style.msTransform = size === 1 ? "" : "scale(" + size + ")";
    tools.style.left = desk.toolsLeft + "px";
    tools.style.height = desk.high + "px";
    says.style.top = desk.saysTop + "px";
    says.style.width = desk.stageWide + "px";

    // The page's own fitting, told what to fit. It adds the frame to the
    // window the page has now, so the window is first asked for the inside
    // alone, as the head of the page does.
    WINDOW_WIDE = desk.wide;
    WINDOW_HIGH = desk.high;

    try {
        window.resizeTo(desk.wide, desk.high);
    } catch (cannotResize) {
    }

    fitTheWindow();
    edLookWhetherTheDiscMovedOn();
}

// ------------------------------------------- what the page asks of DiscWright
//
// xniwo, 12 December 2026: with this page open he chose another background
// in Artwork, music and extras, and the page went on showing the old one
// until it was closed and opened again; and there was no way from here to
// there. The page is written once, from the disc as it stood, and is another
// program's window. So it leaves DiscWright a note in a folder of its own,
// the way it asks for a picture to be checked, and DiscWright leaves it one
// when the disc is no longer what this page was written from.

// Puts DiscWright's own window in front. Only the window in front may hand
// that on, and when somebody presses a button here this page is that window,
// so it is done here and not by DiscWright, which Windows would only let
// flash on the taskbar.
function edBringDiscWrightForward() {
    var files, reading, which;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        reading = files.OpenTextFile(onTheDisc(theDisc(), "AUTORUN/app.txt"), 1, false, 0);
        which = parseInt(reading.ReadLine(), 10);
        reading.Close();

        if (which > 0) {
            (new ActiveXObject("WScript.Shell")).AppActivate(which);
        }
    } catch (cannotBring) {
    }
}

// Asks DiscWright for something: "artwork" to open Artwork, music and
// extras, "again" to write this page again from the disc as it is now.
function edAskDiscWright(what) {
    var files, folder, writing;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        folder = edCheckingFolder("wanted");

        if (!files.FolderExists(folder)) {
            files.CreateFolder(folder);
        }

        // Under another name and then given its own, so it is never read half written.
        writing = files.CreateTextFile(folder + BACKSLASH + what + ".tmp", true, true);
        writing.Write(what);
        writing.Close();

        if (files.FileExists(folder + BACKSLASH + what + ".txt")) {
            files.DeleteFile(folder + BACKSLASH + what + ".txt");
        }

        files.MoveFile(folder + BACKSLASH + what + ".tmp", folder + BACKSLASH + what + ".txt");
    } catch (cannotAsk) {
        edTell("DiscWright could not be asked from here. It is in DiscWright's own window.", true);
        return false;
    }

    edKeepWhereThePageIs();
    edBringDiscWrightForward();

    return true;
}

function edOpenTheArtwork() {
    if (edAskDiscWright("artwork")) {
        edTell("Artwork, music and extras is opening in DiscWright's window. Close it there to come back here, with whatever you changed.");
    }
}

function edShowItAsItIsNow() {
    if (edAskDiscWright("again")) {
        edTell("Opening again, as the disc is now.");
    }
}

// Whether DiscWright has left its note: the disc is not what this page was written from.
function edTheDiscHasMovedOn() {
    try {
        return (new ActiveXObject("Scripting.FileSystemObject")).FileExists(onTheDisc(theDisc(), "AUTORUN/moved-on.txt"));
    } catch (cannotLook) {
        return false;
    }
}

// Looked for now and then for as long as the page is open. The tools are
// drawn again only when the answer changes, so nothing being typed is lost.
function edLookWhetherTheDiscMovedOn() {
    var moved = edTheDiscHasMovedOn();

    if (moved !== arranging.movedOn) {
        arranging.movedOn = moved;
        edDrawTools();
    }

    window.setTimeout(edLookWhetherTheDiscMovedOn, 1500);
}

// What the tools say while the disc has moved on, or nothing.
function edTheDiscMovedOnSays() {
    if (!arranging.movedOn) {
        return "";
    }

    return "<div class=\"edNote\" style=\"color: #FFD24A\">The disc has changed in DiscWright's window since this page was opened,"
        + " so this is not how it looks now. What you arranged is kept.</div>"
        + "<div class=\"edRow\">" + edB("Show it as it is now", "edShowItAsItIsNow()") + "</div>";
}

// The grid turned on, every so many pixels, or off with 0. It is how the
// menu is arranged and not how it looks, so it is kept while arranging and
// nothing of it goes into the design.
function edGrid(every) {
    arranging.grid = every;
    edDrawTheGrid();
    edDrawTools();
    edSay();
    edKeepTheDesk();
}

// The grid drawn as a point wherever two of its lines cross. Lines across
// the whole menu every ten pixels hid the menu under them, and a point is
// enough to see where a part will land. Each is a light pixel in a ring of
// dark, which shows on a bright picture and a dark one alike. Drawn on the
// menu's own pixels, so it is drawn bigger with the menu.
function edDrawTheGrid() {
    var grid = el("edGrid"), pen = grid.getContext("2d"), every = arranging.grid, x, y;

    pen.clearRect(0, 0, STAGE_WIDE, STAGE_HIGH);
    grid.style.display = every > 0 ? "block" : "none";

    if (!(every > 0)) {
        return;
    }

    pen.fillStyle = "rgba(0, 0, 0, 0.5)";

    for (x = 0; x <= STAGE_WIDE; x += every) {
        for (y = 0; y <= STAGE_HIGH; y += every) {
            pen.fillRect(x - 1, y - 1, 3, 3);
        }
    }

    pen.fillStyle = "rgba(255, 255, 255, 0.9)";

    for (x = 0; x <= STAGE_WIDE; x += every) {
        for (y = 0; y <= STAGE_HIGH; y += every) {
            pen.fillRect(x, y, 1, 1);
        }
    }
}

// Another size chosen: the part chosen is drawn round again where it now is.
function edResize(size) {
    edPlaceTheDesk(size);
    edChoose(arranging.part);
    edDrawTheOutside();
    edKeepTheDesk();
}

// ------------------------------------------- the size and the grid, kept
//
// The size the menu is drawn at and the grid are how somebody arranges, not
// how the menu looks, so neither goes into the design. They were kept for as
// long as the page was open and no longer: closed and opened again, it was
// the biggest size that fits and no grid, every time (xniwo, 12 December
// 2026, "the zoom level is not remembered"). Now they are kept for this
// person, in one small file beside DiscWright's other notes, and come back
// with the next page, on any disc.

// What the file says, as the size to draw the menu at and the grid: a size
// only if it is one of those that fit now, since a screen can change, and a
// grid only as a whole number of pixels the tools could have set. Anything
// else, or nothing, is nothing kept.
function theDeskKeptIn(text, sizes) {
    var said = String(text === null || text === undefined ? "" : text).replace(/^\s+|\s+$/g, "").split(/\s+/);
    var size = Number(said[0]), grid = Number(said[1]), at, kept = { size: 0, grid: 0 };

    for (at = 0; at < (sizes || []).length; at++) {
        if (sizes[at] === size) {
            kept.size = size;
        }
    }

    if (grid > 0 && grid <= 100 && Math.floor(grid) === grid) {
        kept.grid = grid;
    }

    return kept;
}

// What the file says, as written by edKeepTheDesk.
function theDeskAsWritten(size, grid) {
    return String(size) + " " + String(grid > 0 ? grid : 0);
}

// Where it is kept: DiscWright's own folder for this person.
function edWhereTheDeskIsKept() {
    try {
        return new ActiveXObject("WScript.Shell").ExpandEnvironmentStrings("%LOCALAPPDATA%") + "\\DiscWright\\Arranging.txt";
    } catch (noShell) {
        return "";
    }
}

function edReadTheDeskKept() {
    var where = edWhereTheDeskIsKept(), files, file, text = "";

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        if (where && files.FileExists(where)) {
            file = files.OpenTextFile(where, 1);
            text = file.AtEndOfStream ? "" : file.ReadAll();
            file.Close();
        }
    } catch (cannotRead) {
        text = "";
    }

    return text;
}

// Written whenever either changes. Not being able to write it costs only
// the next page opening as it comes.
function edKeepTheDesk() {
    var where = edWhereTheDeskIsKept(), files, folder, file;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        folder = files.GetParentFolderName(where);

        if (!where || !files.FolderExists(files.GetParentFolderName(folder))) {
            return;
        }

        if (!files.FolderExists(folder)) {
            files.CreateFolder(folder);
        }

        file = files.CreateTextFile(where, true);
        file.Write(theDeskAsWritten(arranging.size, arranging.grid));
        file.Close();
    } catch (cannotWrite) {
    }
}

// ------------------------------------------------- where the page was
//
// What the page asks of DiscWright can end in DiscWright writing the page
// again: another window, which opened in the middle of the screen whatever
// corner the one that asked had been dragged to. Seen on 13 December 2026,
// the day the asking was built. So a page that asks leaves a note of where
// it is, beside the note of its size, and the next page to open goes there.
// The note is used once and is good for an hour: a page opened tomorrow by
// hand opens in the middle, as a page always has.

var A_PAGES_PLACE_IS_GOOD_FOR = 60 * 60 * 1000;

// What the note says: where the inside of the window is, and when.
function whereThePageIsAsWritten(left, top, now) {
    return String(Math.round(left)) + " " + String(Math.round(top)) + " " + String(now);
}

// Where the note sends a page, or null for the middle: a note that is not
// three whole numbers, one older than an hour or from a clock ahead of this
// one, and a place that would leave the window off this screen or with its
// top out of reach are all no place at all.
function whereThePageGoes(text, now, screenWide, screenHigh) {
    var said = String(text === null || text === undefined ? "" : text).replace(/^\s+|\s+$/g, "").split(/\s+/);
    var left = Number(said[0]), top = Number(said[1]), when = Number(said[2]);

    if (said.length !== 3 || !/^-?\d+$/.test(said[0]) || !/^-?\d+$/.test(said[1]) || !/^\d+$/.test(said[2])) {
        return null;
    }

    if (when > now || now - when > A_PAGES_PLACE_IS_GOOD_FOR) {
        return null;
    }

    if (left < 0 || top < 0 || left > screenWide - 200 || top > screenHigh - 100) {
        return null;
    }

    return { left: left, top: top };
}

// Where a window is asked to go so that its inside ends up where it was
// wanted: moveTo places the frame, and what is read back is the inside, so
// the first move is out by the frame, and by exactly how much is known only
// once it has been made.
function whereToMoveAWindowWithAFrame(wanted, cameOut) {
    return { left: wanted.left - (cameOut.left - wanted.left), top: wanted.top - (cameOut.top - wanted.top) };
}

function edWhereThePlaceIsKept() {
    var desk = edWhereTheDeskIsKept();

    return desk ? desk.replace(/Arranging\.txt$/, "ArrangingAt.txt") : "";
}

// Written as the page asks. Not being able to write it costs only the next
// page opening in the middle.
function edKeepWhereThePageIs() {
    var where = edWhereThePlaceIsKept(), files, folder, file;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        folder = files.GetParentFolderName(where);

        if (!where || !files.FolderExists(files.GetParentFolderName(folder))) {
            return;
        }

        if (!files.FolderExists(folder)) {
            files.CreateFolder(folder);
        }

        file = files.CreateTextFile(where, true);
        file.Write(whereThePageIsAsWritten(window.screenLeft, window.screenTop, new Date().getTime()));
        file.Close();
    } catch (cannotWrite) {
    }
}

// Read as the page opens, and thrown away whatever it says, so it places
// one page and no more.
function edGoWhereThePageWas() {
    var where = edWhereThePlaceIsKept(), files, file, text = "", to, again;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        if (!where || !files.FileExists(where)) {
            return;
        }

        file = files.OpenTextFile(where, 1);
        text = file.AtEndOfStream ? "" : file.ReadAll();
        file.Close();
        files.DeleteFile(where);

        to = whereThePageGoes(text, new Date().getTime(), screen.availWidth, screen.availHeight);

        if (!to) {
            return;
        }

        window.moveTo(to.left, to.top);
        again = whereToMoveAWindowWithAFrame(to, { left: window.screenLeft, top: window.screenTop });

        if (again.left !== to.left || again.top !== to.top) {
            window.moveTo(again.left, again.top);
        }
    } catch (cannotPlace) {
    }
}

// ------------------------------------------------------- where things are

// An element's box on the stage, or null when it is not showing.
function edBoxOf(element) {
    var stage, its;

    if (!element || element.offsetWidth === 0) {
        return null;
    }

    stage = el("stage").getBoundingClientRect();
    its = element.getBoundingClientRect();

    // On the screen, and the menu may be drawn bigger than it is.
    return {
        left: onTheMenu(its.left - stage.left, arranging.size),
        top: onTheMenu(its.top - stage.top, arranging.size),
        width: onTheMenu(its.right - its.left, arranging.size),
        height: onTheMenu(its.bottom - its.top, arranging.size)
    };
}

// How solid a small button is drawn while arranging when this disc will not
// show it: there to be placed, and plainly not the others.
var A_SAMPLE_IS_DRAWN_AT = 0.35;

// Why this disc will not show one of its small buttons, in a sentence, or
// nothing when it will. By the same rules the page itself goes by, so the
// faded ones are those Try it leaves out.
//
// Without it the arranging page drew every small button alike, and nothing
// on it said that the real menu would show only some of them. Asked about on
// 11 December 2026, from the recordings for 2.1.0: The Witcher's page had
// three where its menu had the check alone.
function whyThisDiscHasNoUseFor(disc, name) {
    var look = disc ? disc.look : null, own;

    if (!disc) {
        return "";
    }

    if (name === "sound") {
        return disc.music || disc.moveSound || disc.pressSound ? "" : "No music or sounds are chosen for this disc.";
    }

    if (name === "check") {
        return aPreviewShowsTheCheck(disc) ? "" : "\"A list of what every file should be\" is not ticked, so the disc has nothing to check against.";
    }

    if (name === "manual" || name === "extras") {
        own = name === "manual" ? disc.manual : disc.extras;

        if (!own || String(own).length === 0) {
            return name === "manual" ? "No manual is chosen for the disc." : "No extras folder is chosen for the disc.";
        }

        return theDiscsOwnIsASmallButton(look, name) ? "" : "It is a row in the list. Tick \"Disc " + name + " as a small button\" to have it here.";
    }

    if (name === "open") {
        return thereIsAButtonThatOpensTheDisc(look) ? "" : "\"A small button that opens the disc\" is not ticked.";
    }

    return "";
}

// The small button's name, from the id it has on the page: "mute" is "sound".
function theIconOfAButton(id) {
    var at;

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if (ICONS_OF_A_MENU[at].id === id) {
            return ICONS_OF_A_MENU[at].name;
        }
    }

    return "";
}

// Whether a small button is one this disc will not show.
function edIsFaded(name) {
    return whyThisDiscHasNoUseFor(DISC, name) !== "";
}

// Which small buttons the arranging page draws, and which of them faded:
// { id: "shown" | "faded" | "hidden" } for every button of the row.
//
// The ones this disc will show, and nothing else unless somebody asks. Until
// 11 December 2026 every one the disc could have was drawn, the missing ones
// faded, and they still counted: in the lines a part is lined up with, in the
// size of the row's box, and in where each of the others went. The owner
// arranged The Witcher's with three where the disc had one and only Try it
// said what it would really look like. Asked for: hidden, and shown faded
// only when "Show the ones this disc has not" is on, for placing a row a kept
// look will carry to a disc that has more.
function theSmallButtonsShownWhileArranging(disc, showTheOthers) {
    var shown = {}, at, icon;

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        icon = ICONS_OF_A_MENU[at];

        if (!icon.ofTheWindow) {
            shown[icon.id] = whyThisDiscHasNoUseFor(disc, icon.name) === "" ? "shown" : showTheOthers ? "faded" : "hidden";
        }
    }

    return shown;
}

// The small buttons drawn as theSmallButtonsShownWhileArranging says, and the
// row laid out again from those alone. Again after anything that draws a
// screen, which shows and hides the disc's own manual and extras by the
// page's rules and knows nothing of what is being arranged.
function edShowTheSmallButtons() {
    var shown = theSmallButtonsShownWhileArranging(DISC, arranging.showTheOthers === true), id, button;

    for (id in shown) {
        button = el(id);

        if (button) {
            button.style.display = shown[id] === "hidden" ? "none" : "block";
            button.style.opacity = shown[id] === "faded" ? String(A_SAMPLE_IS_DRAWN_AT) : "";
        }
    }

    // The page's own, which a test standing in for part of it may not have.
    if (typeof placeTheCornerButtons === "function") {
        placeTheCornerButtons();
    }
}

// "Show the ones this disc has not", on or off. Not part of the design and
// not kept: it is how the page is looked at, not how the menu looks.
function edShowTheOthers(on) {
    arranging.showTheOthers = on;
    edShowTheSmallButtons();
    edDrawLines(null);

    // Drawn again as after any change, the size said under the menu too, but
    // nothing kept: the design is as it was.
    edChanged();
}

// Whether a small button is drawn at all just now. A hidden one has no box
// (see edBoxOf), so is never lined up with, held against or pressed.
function edIsDrawn(id) {
    var button = el(id);

    return !!button && button.offsetWidth > 0;
}

// The small buttons still in the row: one put somewhere of its own is not
// part of what is moved when the row is. A hidden one has no box and adds
// nothing. onlyTheDiscs leaves out the faded ones too, for the checks, which
// are about this disc and not the next a kept look goes on.
function edCornerButtons(onlyTheDiscs) {
    var boxes = [], at, id;

    for (at = 0; at < CORNER_BUTTONS.length; at++) {
        id = CORNER_BUTTONS[at];

        if (!(onlyTheDiscs && edIsFaded(theIconOfAButton(id)))
            && !anIconSitsApart(theDesignOf(DISC, true), id)) {
            boxes.push(edBoxOf(el(id)));
        }
    }

    return boxes;
}

// The cross and the dash, likewise.
function edWindowButtons() {
    var boxes = [], tidy = theDesignOf(DISC, true);

    if (!anIconSitsApart(tidy, "tuck")) { boxes.push(edBoxOf(el("tuck"))); }
    if (!anIconSitsApart(tidy, "shut")) { boxes.push(edBoxOf(el("shut"))); }

    return boxes;
}

// A small button, from the name of the part it is: "icon.sound".
function edIconNamed(part) {
    var at;

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if (part === "icon." + ICONS_OF_A_MENU[at].name) {
            return ICONS_OF_A_MENU[at];
        }
    }

    return null;
}

// What sits under the list on the screen that is showing: the box around
// its buttons, since along a row the thing that holds them is far wider
// than they are.
function edActions() {
    var holds = edBoxOf(el("chooserBelow")) ? el("chooserBelow") : el("gameBelow");
    var all = holds.getElementsByTagName("a"), boxes = [], at;

    // Not Exit once it has a place of its own: it is still held by the same
    // thing in the page, and counted here it stretched the box of the other
    // three right across the menu to wherever Exit had been put.
    for (at = 0; at < all.length; at++) {
        if (!(theDesign().exit && (all[at].id === "chooserExit" || all[at].id === "gameExit"))) {
            boxes.push(edBoxOf(all[at]));
        }
    }

    return theBoxAround(boxes) || (theDesign().exit ? null : edBoxOf(holds));
}

// Exit, on the screen that is showing.
function edExit() {
    return edBoxOf(el("chooserExit")) || edBoxOf(el("gameExit"));
}

// What the disc says in its line while a menu is arranged, when it is saying
// nothing of its own: what a check that found nothing wrong ends on, which
// is the line most discs will ever show and about as long as any.
function edTheLinesExample() {
    return checkVerdict(128, []);
}

// The line the disc talks on: where its words are, or would be. A disc at
// rest says nothing, so there is nothing to measure, and that is how the
// line came to lie over a button nobody knew it would reach (xniwo,
// 12 December 2026). Said for a moment when it is not, the screen fitted
// round it as a disc fits it, measured, and put away before anything is
// painted.
function edTheLine() {
    var line = el("stillWanted");

    if (line.style.display !== "none" && line.innerText !== "") {
        return theRoomALineIsGiven(edBoxOf(line), edBoxOf(el("underAll")));
    }

    return edWhileTheLineSays(edTheLinesExample(), function () {
        return theRoomALineIsGiven(edBoxOf(line), edBoxOf(el("underAll")));
    });
}

// Something measured while the line says these words, the screen fitted
// round them as a disc fits it, and the line put back as it was before
// anything is painted.
function edWhileTheLineSays(example, measure) {
    var line = el("stillWanted"), shown = line.style.display, words = line.innerText, got;

    line.innerText = example;
    line.style.display = "block";
    fitThePanel();
    got = measure();
    line.innerText = words;
    line.style.display = shown;
    fitThePanel();
    return got;
}

// What the checks say in the line to measure a screen round it: what a disc
// says while a game installs, which every disc with an installer says, and
// which is a line longer than the example in a panel as it comes.
function edTheWordsTheChecksMeasureBy() {
    var game = typeof DISC !== "undefined" && DISC && DISC.games ? DISC.games[edTheGameShown()] : null;

    return whatInstallingSays(game && game.name ? game.name : "the game");
}

// The line as the checks hold it against the rest, measured while it is
// said. With a place of its own, the room of three lines from there. In the
// panel, what the menu gives it: the list gives way to it, so it is the
// screen with no list to give that runs it off the panel's foot.
function edTheLineForTheChecks() {
    var line = el("stillWanted"), holds = el("underAll");

    return theLineSitsApart(DESIGN)
        ? theRoomALineIsGiven(edBoxOf(line), edBoxOf(holds))
        : theRoomALineHasInThePanel(edBoxOf(line), edBoxOf(holds));
}

// The room the line is given by the checks and by the box drawn round it,
// of where its words are and what holds them: no more than shows, since a
// long one scrolls inside what holds it, and never less than three lines.
// The example is two lines in a panel as it comes, and the first thing
// said to anybody trying a menu, that a preview has nothing to check, is
// three: measured by its example alone, the checks passed a button the
// real words then lay over by seven pixels. Seen on the test machine.
function theRoomALineIsGiven(words, holds) {
    var high;

    if (!words) {
        return null;
    }

    high = holds ? Math.min(words.height, holds.top + holds.height - words.top) : words.height;
    return { left: words.left, top: words.top, width: words.width, height: Math.max(high, 48) };
}

// The example left showing while the line is the part chosen, so there is
// something to see and take hold of, and taken away when another is.
function edShowTheLineWhileItIsChosen() {
    var line = el("stillWanted");

    if (arranging.part === "line" && (line.style.display === "none" || line.innerText === "")) {
        line.innerText = edTheLinesExample();
        line.style.display = "block";
        arranging.lineIsAnExample = true;
        fitThePanel();
    } else if (arranging.part !== "line" && arranging.lineIsAnExample) {
        arranging.lineIsAnExample = false;

        if (line.innerText === edTheLinesExample()) {
            line.innerText = "";
            line.style.display = "none";
            fitThePanel();
        }
    }
}

// What the other three are called: with Exit while it is among them.
function edActionsWords() {
    return theDesign().exit ? "Manual, Extras, Back" : "Manual, Extras, Back, Exit";
}

// Which small button is under a point, or null.
function edIconAt(x, y) {
    var at;

    for (at = ICONS_OF_A_MENU.length - 1; at >= 0; at--) {
        if (isIn(edBoxOf(el(ICONS_OF_A_MENU[at].id)), x, y)) {
            return ICONS_OF_A_MENU[at];
        }
    }

    return null;
}

function edButtons() {
    var all = el("panel").getElementsByTagName("a"), boxes = [], at;

    for (at = 0; at < all.length; at++) {
        if ((" " + all[at].className + " ").indexOf(" btn ") >= 0) {
            boxes.push(edBoxOf(all[at]));
        }
    }

    return boxes;
}

function edHeadings() {
    var all = el("panel").getElementsByTagName("h1"), boxes = [], at;

    for (at = 0; at < all.length; at++) {
        boxes.push(edBoxOf(all[at]));
    }

    return boxes;
}

// Whether something in the page is inside the thing with this name.
function edIsIn(node, id) {
    var steps = 0;

    while (node && steps < 8) {
        if (node.id === id) {
            return true;
        }

        node = node.parentNode;
        steps++;
    }

    return false;
}

// What holds the list on the screen that is showing: the games under "Pick
// a game", or Install and Play with a game's add-ons under them.
function edWhatHoldsTheList() {
    return edBoxOf(el("chooserOwn")) ? el("chooserOwn") : el("gameOwn");
}

// The list's box. In a box of its own it is the box it was given, which may
// be taller than the few games this disc has. In the panel it is as wide as
// the panel's buttons, and ends at the foot of the last button that shows:
// what holds it in the page runs on by the gap under that button, and the
// buttons of a list cut short run on under its foot where nobody sees them.
function edTheList() {
    var holds = edWhatHoldsTheList(), box = edBoxOf(holds), its, foot;

    if (!box) {
        return null;
    }

    if (DESIGN && DESIGN.list) {
        its = theListsBoxOn(DESIGN, holds.id === "gameOwn");
        box.width = its.width;
        box.height = its.height;
        return box;
    }

    foot = edHowTallWhatAListHoldsIs(holds, box);

    if (foot > 0) {
        box.height = foot;
    }

    return box;
}

// How tall what a list holds is, from the top of its box to the foot of the
// last button that shows and the line under a game's add-ons: what holds it
// in the page runs on by the gap under that button, and the buttons of a
// list cut short run on under its foot where nobody sees them. Nought when
// it holds nothing that shows.
function edHowTallWhatAListHoldsIs(holds, box) {
    var all = holds.getElementsByTagName("a"), at, its, list, ends, foot = 0;

    for (at = 0; at < all.length; at++) {
        its = edBoxOf(all[at]);
        list = edIsIn(all[at], "gameList") ? edBoxOf(el("gameList")) : edIsIn(all[at], "addOns") ? edBoxOf(el("addOns")) : null;

        if (its) {
            ends = its.top + its.height;

            if (list && ends > list.top + list.height) {
                ends = list.top + list.height;
            }

            if (ends > foot) {
                foot = ends;
            }
        }
    }

    return foot > box.top ? foot - box.top + edUnderTheList() : 0;
}

// The list as the checks hold it against the other parts. On the main menu
// it is its box, which may be drawn for more games than this disc has. On a
// game's screen it is what the box holds, Install and whatever adds to that
// game, and no more than the box: held to the whole of a box sized for the
// main menu's games, it was said to be on parts that nothing of it came
// near, and they could be put no nearer Install than the foot of an empty
// box. That was the gap between Install and Back (xniwo, 13 December 2026).
function edTheListAsItShows() {
    var box = edTheList(), high;

    if (!box || !theDesign().list || !edTheListIsAGames()) {
        return box;
    }

    high = edHowTallWhatAListHoldsIs(edWhatHoldsTheList(), box);

    if (high > 0 && high < box.height) {
        box.height = high;
    }

    return box;
}

// Which of the list's two boxes is the one in sight, as a design names it:
// a game's own while a game's screen shows and has one, and otherwise the
// one both screens share.
function edWhichListIsInSight(design) {
    return design.list && design.listOfAGame && edTheListIsAGames() ? "listOfAGame" : "list";
}

// A game's screen given a box for the list that is its own, where the list
// is now, or put back to the one the main menu has. As tall as what this
// screen's holds and no taller: a box is kept whole on the menu, so one the
// height of the main menu's games could not be put low enough to stand
// Install over Back, which is what it is wanted for.
function edListOfAGameOnItsOwn(own) {
    var shows = own ? edTheListAsItShows() : null;

    edDo(function (design) {
        var it = design.list;

        design.listOfAGame = own && it ? { left: it.left, top: it.top, width: it.width, height: shows ? shows.height : it.height } : null;
    });
}

// The room the line about a game's add-ons takes under them. It has a
// height only on a game's own screen, and there only when it says something:
// on the main menu it is not shown, and takes nothing. It is right under the
// add-ons wherever they are, so it is the list's to hold: in the panel its
// box takes the line in, and taken out of the panel the size it was, it
// shows as many add-ons as it did.
function edUnderTheList() {
    var note = el("addOnNote");

    return note ? theRoomALineUnderAListTakes(note.offsetHeight, theGapUnderAButton(DESIGN)) : 0;
}

// How much of its box is not the list's own buttons: what stands over
// them, "Pick a game" or Install and Play, and the line under a game's
// add-ons.
function edAboveTheList() {
    var holds = edWhatHoldsTheList(), list = holds.id === "chooserOwn" ? el("gameList") : el("addOns");

    return onTheMenu(list.getBoundingClientRect().top - holds.getBoundingClientRect().top, arranging.size) + edUnderTheList();
}

// How tall a button of the list is on this menu, measured: a design gives
// them a height, and so may whatever else dresses the page.
function edHowTallAButtonIs() {
    var all = edWhatHoldsTheList().getElementsByTagName("a"), at;

    for (at = 0; at < all.length; at++) {
        if (all[at].offsetHeight > 0) {
            return all[at].offsetHeight;
        }
    }

    return DESIGN && DESIGN.buttons ? DESIGN.buttons.height : 38;
}

// How many buttons the list has room for, as it is now.
function edHowManyTheListShows() {
    var box = edTheList();

    return box ? howManyAListShows(box.height, edAboveTheList(), edHowTallAButtonIs(), theGapUnderAButton(DESIGN)) : 0;
}

// The list given a box of its own where it stands, the size it is: what the
// first drag or stretch does, for somebody who would rather press a button.
function edListOnItsOwn() {
    var box = edTheList();

    if (box) {
        edDo(function (design) { edPut("list", box); });
    }
}

// One game more or one fewer in the list's box, counted from how many it
// shows on this screen. The one box holds the games on the main menu and a
// game's add-ons on its own screen, under different things, so a box that
// ends on a whole game ends part of the way down an add-on. Made 47 taller
// and ended on the nearest whole button, a box showing three add-ons and
// most of a fourth went to five, and made 47 shorter it still showed three:
// worked out on 7 December 2026, writing the test that presses these.
function edListShows(by) {
    var box = edTheList(), above = edAboveTheList(), button = edHowTallAButtonIs(), gap = theGapUnderAButton(DESIGN);
    var many = edHowManyTheListShows() + by;

    if (box && theDesign().list) {
        edDo(function (design) {
            design[edWhichListIsInSight(design)].height = aListsBoxOfWholeButtons(
                { left: box.left, top: box.top, width: box.width, height: above + many * (button + gap) - gap }, "s",
                above, button, gap).height;
            DISC.design = theDesignOf(DISC, true);
        });
    }
}

// Everything else on the stage that a part could be lined up with, each with
// its name and its box as it is drawn now. Not the part itself. And not what
// is carried along when it moves: the heading, the list and the buttons
// under it ride in the panel until they are given places of their own, so a
// panel being dragged would find them exactly where it left them, every
// time, and be told it was lined up with its own insides.
function edWhatElseIsThere(part) {
    var design = theDesign(), tidy = theDesignOf(DISC, true), all = [], carried = part === "panel", at;

    function there(name, box) {
        if (box && name !== part) {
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
    if (arranging.part.indexOf("picture") === 0 && isIn(edBoxOfPart(arranging.part), x, y)) {
        return arranging.part;
    }

    // A small button on its own answers for itself, and so does the one
    // already chosen. Any other answers for the row or the pair it is in,
    // so a row is taken hold of and moved whole: see edLetGo for how one
    // of a row is chosen alone.
    boxes = edIconAt(x, y);

    if (boxes) {
        return anIconSitsApart(theDesignOf(DISC, true), boxes.id) || arranging.part === "icon." + boxes.name
            ? "icon." + boxes.name
            : boxes.ofTheWindow ? "windowButtons" : "corner";
    }

    // Exit answers for itself when it has a place of its own, and when it is
    // the part already chosen. Otherwise it answers for the box it is in, as
    // a small button does for its row.
    if ((theDesign().exit || arranging.part === "exit") && isIn(edExit(), x, y)) { return "exit"; }

    // The bar a list scrolls by: the menu's own wherever it was put, and the
    // list's own while it shows or is the part chosen, which is how it is
    // taken hold of the first time.
    if ((theDesign().bar || arranging.part === "bar" || theListTheBarMoves()) && isIn(edTheBar(), x, y)) { return "bar"; }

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
    if ((theDesign().list || arranging.part === "list") && isIn(edTheList(), x, y)) { return "list"; }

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
    return part === "panel" || part === "corner" || part === "windowButtons" || part.indexOf("picture") === 0
        || part === "heading" || part === "actions" || part === "exit" || part === "line" || part === "list" || part === "bar" || !!edIconNamed(part);
}

function edStretches(part) {
    return part === "panel" || part === "list" || part === "bar" || part.indexOf("picture") === 0;
}

// ------------------------------------------------- the bar a list scrolls by
//
// The owner, 13 December 2026: the bar should "be able to be moved anywhere
// but when you move it close to the games list it suggests (lines shown) to
// default position". So it is a part like the others. Taken hold of beside
// the list, where Windows draws it, and dragged, it becomes a bar of the
// menu's own (see design.js). Let go back beside the list, it is the list's
// own again and the design says nothing of it.

// The list on the screen showing, scrolling or not.
function edTheListThatScrolls() {
    var list = theListTheBarMoves();

    if (list) {
        return list;
    }

    return el("gameList") && el("gameList").offsetHeight > 0 ? el("gameList") : el("addOns") && el("addOns").offsetHeight > 0 ? el("addOns") : null;
}

// Where the list's own bar stands, or would if the list had more to show.
function edWhereTheListsBarComes() {
    var list = edTheListThatScrolls(), box = list ? edBoxOf(list) : null, button = list ? theNextShownButton(list.firstChild) : null;
    var its = button ? edBoxOf(button) : null;

    if (!box || !its) {
        return null;
    }

    return whereAListsOwnBarStands(its.left + its.width, box.top, Math.round(list.clientHeight || box.height), BESIDE_THE_BUTTONS, A_LISTS_BAR_IS);
}

// The bar's box: where the design put it, or where the list's own stands.
function edTheBar() {
    var bar = theDesign().bar;

    return bar ? { left: bar.left, top: bar.top, width: bar.width, height: bar.height } : edWhereTheListsBarComes();
}

// The bar a design has, made the first time it is wanted from where the
// list's own stands and in the colours that one wore.
function edBarOf(design) {
    var comes, wears;

    if (!design.bar) {
        comes = edWhereTheListsBarComes() || { left: STAGE_WIDE - 40, top: 60, width: A_LISTS_BAR_IS, height: 200 };
        wears = theColoursABarComesIn(design);
        design.bar = { left: comes.left, top: comes.top, height: comes.height, width: comes.width, track: wears.track, face: wears.face, round: false };
    }

    return design.bar;
}

// --------------------------------------------------------------- choosing

function edChoose(part) {
    arranging.part = part;
    edDrawLines(null);
    edDrawChosen();
    edDrawTools();
    edSay();
}

function edBoxOfAPicture(at) {
    var picture = DESIGN && DESIGN.pictures[at];

    return picture && el("picture" + at) ? { left: picture.left, top: picture.top, width: picture.width, height: picture.height } : null;
}

function edDrawChosen() {
    var chosen = el("edChosen"), box;
    var handles = ["nw", "n", "ne", "e", "se", "s", "sw", "w"], at, h, show;

    edShowTheLineWhileItIsChosen();
    box = arranging.part ? edBoxOfPart(arranging.part) : null;

    if (!box) {
        chosen.style.display = "none";
        return;
    }

    // Red, and a whole line rather than dashes, while it is on another part
    // or off the menu: see isAPartInTheWay. Only the screen showing is
    // measured, which is a few boxes and nothing drawn again, so it keeps up
    // with a drag.
    arranging.inTheWay = isAPartInTheWay(arranging.part, edCheckThisScreen());
    edDressChosen();

    chosen.style.left = box.left + "px";
    chosen.style.top = box.top + "px";
    chosen.style.width = box.width + "px";
    chosen.style.height = box.height + "px";
    chosen.style.display = "block";

    for (at = 0; at < handles.length; at++) {
        h = el("edH" + handles[at]);
        show = edStretches(arranging.part);
        h.style.display = show ? "block" : "none";
        h.style.left = (handles[at].indexOf("w") >= 0 ? -5 : handles[at].indexOf("e") >= 0 ? box.width - 6 : Math.round(box.width / 2) - 5) + "px";
        h.style.top = (handles[at].indexOf("n") >= 0 ? -5 : handles[at].indexOf("s") >= 0 ? box.height - 6 : Math.round(box.height / 2) - 5) + "px";
        h.style.cursor = handles[at] + "-resize";
    }

    edPlaceTheTurningHandle(box);
}

// The turning handle put where the picture's turn leaves it, and shown for
// a picture only: nothing else on a menu is turned.
function edPlaceTheTurningHandle(box) {
    var h = el("edHturn"), picture, to;

    if (arranging.part.indexOf("picture") !== 0) {
        h.style.display = "none";
        return;
    }

    picture = theDesign().pictures[Number(arranging.part.substring(7))];
    to = whereTheTurningHandleIs(box, picture ? picture.turned : 0, STAGE_WIDE, STAGE_HIGH);
    h.style.left = (to.x - box.left - 6) + "px";
    h.style.top = (to.y - box.top - 6) + "px";
    h.style.display = "block";
}

// The picture in hand turned to where the pointer is. Alt turns it freely.
function edTurnThePictureInHand(held, at) {
    var picture = theDesign().pictures[Number(held.part.substring(7))];
    var turned = picture ? howFarAPictureIsTurnedTo(held.box, at.x, at.y, window.event.altKey) : null;

    if (turned === null) {
        return;
    }

    if (turned === 0) {
        delete picture.turned;
    } else {
        picture.turned = turned;
    }

    arranging.note = "<b>Turned " + turned + "</b> &nbsp; Degrees clockwise. It is pulled to every fifteenth. Hold Alt to turn it freely.";
    wearTheDesign();
    edDrawChosen();
    edDrawTools();
    edSay();
}

// What the part in hand is lined up with, drawn: every line it shares, from
// one box to the other, a box round each part it shares one with, and its
// own dashed box turned the lines' colour. lines are whatLinesUp's and
// others the parts they were asked about; nothing takes it all away.
//
// The pull alone was not enough to go by: it is six pixels, it is felt and
// not seen, and it said nothing of which of a dozen things had done the
// pulling.
function edDrawLines(lines, others) {
    var html = "", boxed = {}, at, p, line, box;

    for (at = 0; lines && at < lines.length; at++) {
        line = lines[at];

        if (line.across !== undefined) {
            html += edALine(Math.min(Math.floor(line.across), STAGE_WIDE - 1), line.from, 1, line.to - line.from);
        } else {
            html += edALine(line.from, Math.min(Math.floor(line.down), STAGE_HIGH - 1), line.to - line.from, 1);
        }

        for (p = 0; p < line.parts.length; p++) {
            if (!boxed[line.parts[p]]) {
                boxed[line.parts[p]] = true;
                box = others[line.parts[p]].box;
                html += "<div class=\"edWith\" style=\"left: " + box.left + "px; top: " + box.top + "px; width: " + box.width
                    + "px; height: " + box.height + "px;\"></div>";
            }
        }
    }

    el("edGuides").innerHTML = html;
    arranging.linedUp = !!html;
    edDressChosen();
}

// What the box round the part in hand wears: the lines' colour when it is
// lined up with something, and red when it is in the way.
function edDressChosen() {
    el("edChosen").className = (arranging.linedUp ? "edLinedUp" : "") + (arranging.inTheWay ? (arranging.linedUp ? " " : "") + "edInTheWay" : "");
}

function edALine(left, top, wide, high) {
    return "<div class=\"edLine\" style=\"left: " + left + "px; top: " + top + "px; width: " + wide + "px; height: " + high + "px;\"></div>";
}

// The same in words, for the line under the stage: "the heading, the middle
// of the window". Nothing when there is nothing.
function edWhatItIsLinedUpWith(lines, others) {
    var names = [], said = {}, at, p, name;

    function say(name) {
        if (!said[name]) {
            said[name] = true;
            names.push(name);
        }
    }

    for (at = 0; lines && at < lines.length; at++) {
        for (p = 0; p < lines[at].parts.length; p++) {
            say(edInASentence(others[lines[at].parts[p]].name));
        }
    }

    for (at = 0; lines && at < lines.length; at++) {
        if (lines[at].stage) {
            name = lines[at].across !== undefined ? lines[at].across : lines[at].down;
            say(name === 0 || name === (lines[at].across !== undefined ? STAGE_WIDE : STAGE_HIGH) ? "the edge of the window" : "the middle of the window");
        }
    }

    return names.join(", ");
}

// Whether the list in sight is a game's own: Install or Play, with its
// add-ons under them.
function edTheListIsAGames() {
    return edWhatHoldsTheList().id === "gameOwn";
}

// How many a list's box has room for, in words: the box as it is being
// dragged, which the page has not drawn yet.
function edHowManyItWouldShow(box) {
    var many = howManyAListShows(box.height, edAboveTheList(), edHowTallAButtonIs(), theGapUnderAButton(DESIGN));

    return many + " " + whatAListCounts(many, edTheListIsAGames());
}

// A part's name as it reads in the middle of a sentence. Not edNameOf's with
// a small letter: that one names the buttons under the list by what they
// say, "Manual, Extras, Back", which among other names parted by commas
// read as three more things lined up with.
function edInASentence(part) {
    return part === "panel" ? "the panel" : part === "heading" ? "the heading" : part === "list" ? "the list"
        : part === "actions" ? "the buttons under the list" : part === "exit" ? "Exit" : part === "line" ? "the disc's message" : part === "corner" ? "the small buttons"
        : part === "windowButtons" ? "Close and Minimise" : edIconNamed(part) ? "the small button " + edIconWords(edIconNamed(part).name) : "a picture";
}

// After a part is moved by the keys: what it lines up with now, shown for a
// moment. The keys pull nothing, a pixel is a pixel, so this is how somebody
// counting them over sees that they have arrived.
function edShowWhatLinesUp(part) {
    var others = edWhatElseIsThere(part), box = edBoxOfPart(part);
    var lines = box ? whatLinesUp(box, edBoxesOf(others)) : [];

    edDrawLines(lines, others);
    edSay(box, lines, others);

    window.clearTimeout(arranging.fading);
    arranging.fading = window.setTimeout(function () {
        if (!arranging.held) {
            edDrawLines(null);
            edSay();
        }
    }, 1500);
}

// ------------------------------------------------------------ the pointer

function edPoint() {
    var stage = el("stage").getBoundingClientRect();

    return {
        x: onTheMenu(window.event.clientX - stage.left, arranging.size),
        y: onTheMenu(window.event.clientY - stage.top, arranging.size)
    };
}

function edPressed() {
    var at = edPoint(), from = window.event.srcElement, part, handle = "";

    // A press anywhere on the menu while words are being typed keeps them,
    // as Enter would. The menu cannot take the focus from the box, so the
    // box would otherwise stay open under everything that is done next.
    if (arranging.renaming) {
        edStopRenaming(true);
    }

    arranging.note = "";

    if (window.event.button !== 1 && window.event.button !== 0) {
        return false;
    }

    if (from && from.className === "edHandle") {
        handle = from.id.substring(3);
        part = arranging.part;
    } else {
        part = edPartAt(at.x, at.y);

        // The background chosen, and pressed where no other part is: it is
        // the background that is taken hold of and moved.
        if (arranging.part === "background" && (part === "" || part === "border") && DISC.backgroundWhole) {
            part = "background";
        }
    }

    handle = handle || "";
    from = part === arranging.part;

    if (!from) {
        edChoose(part);
    }

    if (!part) {
        return false;
    }

    arranging.held = {
        already: from,
        part: part,
        handle: handle,
        x: at.x,
        y: at.y,
        box: edBoxOfPart(edMoves(part) ? part : "panel"),
        before: theDesignWritten(theDesign()),
        kept: part === "background" ? edBackgroundKept() : null,
        home: handle ? null : edWhereItGoesBack(part),
        goesBack: false,
        moved: false
    };

    el("edGlass").setCapture();
    return false;
}

// Two presses quickly, one on the other. This engine gives no word of the
// second press going down, only that there were two, so a row pressed twice
// in a hurry chose nothing and the drag that followed moved nothing: seen
// on the VM, on the cross. Two quick presses on a small button choose it
// alone, which is what the second slow press does.
function edPressedTwice() {
    var at = edPoint(), icon = edIconAt(at.x, at.y);

    if (icon) {
        edChoose("icon." + icon.name);
    } else if (isIn(edExit(), at.x, at.y)) {
        edChoose("exit");
    } else if (isIn(edTheList(), at.x, at.y)) {
        edChoose("list");
    }

    return false;
}

// ------------------------------------------------- renaming where it is
//
// The owner, 11 December 2026: "and what about renaming buttons and title on
// double click? It just tried it naturally". Double clicked, the menu's own
// buttons and its heading become a box of words in place: Enter keeps what
// was typed, Esc leaves it, and an empty box is the menu's own words again.

// What words are under a point of the menu, or null: a button of the
// menu's own, the heading, or a game's name, which is not changed here.
function edWordsAt(x, y) {
    var id, button, heading, rows, at, words = theDesign().words || null;

    function under(element) {
        return element && element.offsetWidth > 0 && isIn(edBoxOf(element), x, y);
    }

    for (id in THE_BUTTONS_OWN_WORDS) {
        button = el(id);

        if (under(button)) {
            return { what: "a button", id: id, element: button, own: THE_BUTTONS_OWN_WORDS[id], says: inTheWordsChosen(THE_BUTTONS_OWN_WORDS[id], words) };
        }
    }

    button = el("doIt");

    if (button && under(button.parentNode) && theOwnWordOf(button.getAttribute("data-own"), null)) {
        id = theOwnWordOf(button.getAttribute("data-own"), null);
        return { what: "a button", id: "doIt", element: button.parentNode, own: id, says: inTheWordsChosen(id, words) };
    }

    heading = el("discName");

    if (under(heading)) {
        return { what: "the heading", id: "discName", element: heading, says: heading.innerText };
    }

    heading = el("gameName");

    if (under(heading)) {
        return DISC.games.length > 1
            ? { what: "a game", says: heading.innerText }
            : { what: "the heading", id: "gameName", element: heading, says: heading.innerText };
    }

    rows = el("gameList") ? el("gameList").getElementsByTagName("a") : [];

    for (at = 0; at < rows.length; at++) {
        if (under(rows[at])) {
            return { what: "a game", says: rows[at].innerText };
        }
    }

    return null;
}

// A box of words over what was double clicked, in its own letters, holding
// the words it says now.
function edRename(words) {
    var stage = el("stage"), box = edBoxOf(words.element), style = words.element.currentStyle, input;

    edStopRenaming(false);

    input = document.createElement("input");
    input.id = "edRenaming";
    input.className = "edRenaming";
    input.value = words.says;
    input.maxLength = words.what === "the heading" ? LONGEST_HEADING : LONGEST_WORDS;
    input.style.position = "absolute";
    input.style.left = box.left + "px";
    input.style.top = box.top + "px";
    input.style.width = Math.max(box.width, 120) + "px";
    input.style.height = box.height + "px";
    input.style.fontFamily = style.fontFamily;
    input.style.fontSize = style.fontSize;
    input.style.fontWeight = style.fontWeight;
    input.style.letterSpacing = style.letterSpacing;
    input.style.zIndex = 70;

    arranging.renaming = { words: words, input: input };
    stage.appendChild(input);

    input.onkeydown = function () {
        var key = window.event.keyCode;

        window.event.cancelBubble = true;

        if (key === 13) { edStopRenaming(true); return false; }
        if (key === 27) { edStopRenaming(false); return false; }

        return true;
    };

    arranging.renaming.says = "<b>" + (words.what === "the heading" ? "The heading" : edHtml(words.own)) + "</b> &nbsp; Type its words. Enter keeps them, Esc leaves them as they were,"
        + " and an empty box is " + (words.what === "the heading" ? "the disc's own name." : "\"" + edHtml(words.own) + "\" again.");
    edSay();

    // A moment later: the second press of the double click is still being
    // handled, and the glass under it would take the focus straight back,
    // which would shut the box before anything was typed in it.
    window.setTimeout(function () {
        if (!arranging.renaming || arranging.renaming.input !== input) {
            return;
        }

        input.focus();
        input.select();
        input.onblur = function () { edStopRenaming(true); };
    }, 120);
}

// The box taken away, and what was typed kept when it is to be.
function edStopRenaming(keep) {
    var renaming = arranging.renaming, typed;

    if (!renaming) {
        return;
    }

    arranging.renaming = null;
    typed = renaming.input.value;
    renaming.input.onblur = null;

    if (renaming.input.parentNode) {
        renaming.input.parentNode.removeChild(renaming.input);
    }

    if (keep && typed !== renaming.words.says) {
        edDo(function (design) {
            theWordsRenamed(design, renaming.words, typed);
        });
    }

    edSay();
}

// What a rename does to a design: the heading's words, or one button's,
// where an empty box or the button's own words are no words chosen at all.
function theWordsRenamed(design, words, typed) {
    var chosen = {}, own;

    if (words.what === "the heading") {
        design.menuHeading = aHeadingAsTyped(typed);
        return design;
    }

    for (own in design.words || {}) {
        chosen[own] = design.words[own];
    }

    // Tidied as every design's words are, which is what drops an empty box
    // and the button's own words: see theWordsOfTheButtons.
    chosen[words.own] = String(typed === null || typed === undefined ? "" : typed);
    design.words = theWordsOfTheButtons(chosen);
    return design;
}

// The line under the menu, saying only this until the next press.
function edSayOnly(words) {
    arranging.note = words;
    edSay();
}

function edHtml(text) {
    return String(text === null || text === undefined ? "" : text).replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
}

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
        box = aBoxMoved(held.box, dx, dy, !!others, edBoxesOf(others), arranging.grid, part.indexOf("picture") === 0);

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
    edPut(part, box);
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

    if (held.moved) {
        if (held.goesBack) {
            theDesign()[held.part] = null;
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

function edWhereItGoesBack(part) {
    var design = theDesign(), was, home;

    if (!THE_PARTS_THAT_GO_BACK[part]) {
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
function edPut(part, box) {
    var design = theDesign(), was, at, first;

    if (part === "panel") {
        was = design.panel || {};
        design.panel = {
            left: box.left, top: box.top, width: box.width, height: box.height,
            colour: was.colour || "#060E11",
            opacity: was.opacity === undefined ? 58 : was.opacity
        };
    } else if (part === "corner") {
        // The row is placed by its first button, and the box moved is the
        // box around all of them.
        design.corner = { left: box.left, top: box.top, column: !!(design.corner && design.corner.column) };
    } else if (part === "windowButtons") {
        design.windowButtons = { left: box.left, top: box.top };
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
        design.line = { left: box.left, top: box.top, width: design.line ? design.line.width : box.width };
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

// ----------------------------------------------------- changing and undoing

// After every change: what it was is kept to go back to, and what it is now
// is saved beside the page.
function edChanged(before) {
    if (before !== undefined && before !== theDesignWritten(theDesign())) {
        // What was said about the last part used was about the menu before this.
        arranging.told = "";
        edDrawLines(null);
        arranging.undo.push(before);
        arranging.redo = [];

        if (arranging.undo.length > 200) {
            arranging.undo.shift();
        }
    }

    wearTheDesign();

    // A button another width than the names on a game's screen were cut
    // for: that screen is drawn again, as it is when it is come to. A drag
    // has worn the design all the way, so it is what was last drawn that is
    // asked and not what the width was a moment ago.
    if (edHowWideAButtonIs() !== arranging.cutFor && theScreenShowing() !== "chooserScreen") {
        edDrawAGamesScreen();
        wearTheDesign();
    }

    edDrawChosen();
    edDrawTools();
    edDrawTheOutside();
    edSave();
    edSay();
}

// How wide a button is as the page has it, which is what a name is cut by.
function edHowWideAButtonIs() {
    return DISC.look && DISC.look.buttonWidth !== undefined ? String(DISC.look.buttonWidth) : "";
}

// A game's screen drawn, and how wide a button was when it was. The screen
// cuts the names of its add-ons to that width as it is drawn and not again,
// so a list made wider went on showing names cut for the narrow one until
// the screen was left and come back to. See edChanged.
//
// It is the game shown that is drawn, which is the first until a check's
// Show goes to another's, and then that one while it is looked at.
function edDrawAGamesScreen() {
    showGame(edTheGameShown());
    edShowTheSmallButtons();
    arranging.cutFor = edHowWideAButtonIs();
}

// One change made by a function handed the design.
function edDo(change) {
    var before = theDesignWritten(theDesign());

    change(theDesign());
    edChanged(before);
}

function edUndo() {
    if (arranging.undo.length === 0) {
        return;
    }

    arranging.redo.push(theDesignWritten(theDesign()));
    DISC.design = whatAFileSays(arranging.undo.pop());
    edAfterGoingBack();
}

function edRedo() {
    if (arranging.redo.length === 0) {
        return;
    }

    arranging.undo.push(theDesignWritten(theDesign()));
    DISC.design = whatAFileSays(arranging.redo.pop());
    edAfterGoingBack();
}

function edAfterGoingBack() {
    theDesign();

    // A picture chosen that is no longer there is nothing chosen.
    if (arranging.part.indexOf("picture") === 0 && !theDesign().pictures[Number(arranging.part.substring(7))]) {
        arranging.part = "";
    }

    edChanged();
}

function edSave() {
    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");
        var writing = files.CreateTextFile(onTheDisc(theDisc(), "AUTORUN/design.json"), true, true);

        writing.Write(theDesignWritten(theDesign()));
        writing.Close();
        arranging.unsaved = "";
    } catch (cannotSave) {
        arranging.unsaved = "This could not be saved: " + cannotSave.message;
    }
}

// --------------------------------------------------------------- the keys

function edKey() {
    var e = window.event, key = e.keyCode, step = e.shiftKey ? 10 : 1, from = e.srcElement, box, part = arranging.part;

    // Typing in a box is typing.
    if (from && from.tagName === "INPUT") {
        if (key === 13) { from.blur(); return false; }
        return true;
    }

    if (e.ctrlKey && key === 90) { edUndo(); return false; }
    if (e.ctrlKey && key === 89) { edRedo(); return false; }
    if (key === 27) { edChoose(""); return false; }

    if (key === 46 && part.indexOf("picture") === 0) {
        edTakeOffPicture(Number(part.substring(7)));
        return false;
    }

    if (key >= 37 && key <= 40 && edMoves(part)) {
        box = edBoxOfPart(part);

        if (box) {
            box = aBoxMoved(box, key === 37 ? -step : key === 39 ? step : 0, key === 38 ? -step : key === 40 ? step : 0, false, null, 0, part.indexOf("picture") === 0);
            edDo(function () { edPut(part, box); });
            edShowWhatLinesUp(part);
        }

        return false;
    }

    // Nothing else reaches the menu's own keys: Enter must not press Install.
    return key === 116 ? true : false;
}

// ------------------------------------------------------------ pictures, checked first
//
// A picture from anywhere on the machine, a part's or one chosen here, is
// never shown as it was given. This page is drawn by the old Internet
// Explorer engine, and a picture made to attack its decoder is the one way
// left for a part somebody else made to do harm. So the page writes the
// picture's name into a folder beside itself and waits: DiscWright, which
// follows this page while it is open, reads the picture with Windows' current
// decoder and writes it again from its pixels alone, and only that copy is
// shown. The design goes on naming the picture where it is, because that is
// what the project keeps; only what is drawn here changes.
//
// The folders and the file names are the app's, in PicturesThePageAsksFor.

var PICTURE_CHECK_WAITS = 15000;

var pictureChecks = {
    pictures: {},      // each picture asked about, by its path in lower case: { number, kind, path, state, copy, since }
    asked: 0,          // how many have been asked, which numbers the next
    timer: null        // the timer that looks for answers while any are awaited
};

// The copy of a picture to show in its place, or "" while there is none yet.
// The first time a picture is wanted, the check is asked for.
function theCheckedCopyOf(path) {
    var seen = pictureChecks.pictures[String(path).toLowerCase()];

    if (!seen) {
        seen = edAskForTheCheck(String(path));
    }

    return seen.state === "ready" ? seen.copy : "";
}

// What design.js shows a picture from a drive as, from the moment this page loads.
showAPictureFromADrive = theCheckedCopyOf;

// Whether a picture's check has come back, either way.
function edTheCheckIsDone(path) {
    var seen = pictureChecks.pictures[String(path).toLowerCase()];

    return !!seen && seen.state !== "asked";
}

// The folder of this page's that the app reads, or writes into.
function edCheckingFolder(which) {
    return onTheDisc(theDisc(), "AUTORUN/" + which);
}

function edAskForTheCheck(path) {
    var seen, files, folder, number, kind, writing;

    pictureChecks.asked++;
    number = pictureChecks.asked;
    kind = (/\.[A-Za-z]+$/.exec(path) || [""])[0].toLowerCase();
    seen = { number: number, kind: kind, path: path, state: "asked", copy: "", since: (new Date()).getTime() };
    pictureChecks.pictures[path.toLowerCase()] = seen;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
        folder = edCheckingFolder("asked");

        if (!files.FolderExists(folder)) {
            files.CreateFolder(folder);
        }

        // Written under another name and then given its own, so the app never
        // reads one half written. In Unicode, so an accented folder survives.
        writing = files.CreateTextFile(folder + BACKSLASH + number + ".tmp", true, true);
        writing.Write(path);
        writing.Close();
        files.MoveFile(folder + BACKSLASH + number + ".tmp", folder + BACKSLASH + number + ".txt");
    } catch (cannotAsk) {
        seen.state = "no";
        edTell("That picture could not be checked, so it is not shown: " + theNameAlone(path), true);
        return seen;
    }

    edLookForTheChecksSoon();

    return seen;
}

function edLookForTheChecksSoon() {
    if (!pictureChecks.timer) {
        pictureChecks.timer = window.setTimeout(edLookForTheChecks, 250);
    }
}

// What has come back. The menu is drawn again when anything has, so a
// picture appears as soon as its copy is there.
function edLookForTheChecks() {
    var files, folder, key, seen, waiting = false, arrived = false, now = (new Date()).getTime();

    pictureChecks.timer = null;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
    } catch (cannotLook) {
        return;
    }

    folder = edCheckingFolder("checked");

    for (key in pictureChecks.pictures) {
        if (!pictureChecks.pictures.hasOwnProperty(key) || pictureChecks.pictures[key].state !== "asked") {
            continue;
        }

        seen = pictureChecks.pictures[key];

        if (files.FileExists(folder + BACKSLASH + seen.number + seen.kind)) {
            seen.state = "ready";
            seen.copy = folder + BACKSLASH + seen.number + seen.kind;
            arrived = true;
        } else if (files.FileExists(folder + BACKSLASH + seen.number + ".no")) {
            seen.state = "no";
            arrived = true;
            edTell("That picture would not open as a picture, so it is not shown: " + theNameAlone(seen.path), true);
        } else if (now - seen.since > PICTURE_CHECK_WAITS) {
            seen.state = "no";
            arrived = true;
            edTell("DiscWright did not check that picture, so it is not shown. Arrange the menu from DiscWright's window: "
                + theNameAlone(seen.path), true);
        } else {
            waiting = true;
        }
    }

    if (arrived) {
        edChanged();
    }

    if (waiting) {
        edLookForTheChecksSoon();
    }
}

// Calls then with the copy of a picture once its check has come back, or
// with "" when it was refused. At once when it already has.
function edWhenChecked(path, then) {
    var copy = theCheckedCopyOf(path);

    if (edTheCheckIsDone(path)) {
        then(copy);
        return;
    }

    window.setTimeout(function () { edWhenChecked(path, then); }, 250);
}

// ------------------------------------------------------------ choosing files

// A picture asked for with Windows' own box, or nothing when it was closed.
// The box is made anew each time, because a page may not empty one.
function edAskForAPicture() {
    var holder = el("edAsk"), input, chosen;

    if (!holder) {
        holder = document.createElement("div");
        holder.id = "edAsk";
        holder.style.position = "absolute";
        holder.style.left = "-2000px";
        document.body.appendChild(holder);
    }

    holder.innerHTML = "<input type=\"file\" id=\"edAskBox\" accept=\"image/png,image/jpeg,image/gif,image/bmp\" />";
    input = el("edAskBox");
    input.click();
    chosen = String(input.value || "");

    if (chosen === "") {
        return "";
    }

    if (!/\.(png|jpe?g|gif|bmp)$/i.test(chosen)) {
        alert("That is not a picture this menu can show. A PNG, a JPEG, a GIF or a BMP.");
        return "";
    }

    if (aFileOfTheDesign(chosen, true) === "") {
        alert("That file's name has a character in it a menu cannot carry. Rename it and choose it again.");
        return "";
    }

    return chosen;
}

function edChooseBorder() {
    var file = edAskForAPicture();

    if (file) {
        edDo(function (design) { design.border = file; });
        edChoose("border");
    }
}

function edAddPicture() {
    var file = edAskForAPicture(), probe;

    if (!file) {
        return;
    }

    // Its own size, which only loading it says. Placed in the middle.
    probe = new Image();

    probe.onload = function () {
        var fit = aPictureBroughtToFit(probe.width || 100, probe.height || 100);

        edDo(function (design) {
            design.pictures.push({
                file: file,
                left: Math.round((STAGE_WIDE - fit.width) / 2),
                top: Math.round((STAGE_HIGH - fit.height) / 2),
                width: fit.width,
                height: fit.height
            });
        });

        edChoose("picture" + (theDesign().pictures.length - 1));
    };

    probe.onerror = function () {
        alert("That picture would not open.");
    };

    // Measured on the copy DiscWright wrote, once it has, like everything
    // else this page shows. A picture it refused is never placed: the page
    // has said why.
    edWhenChecked(file, function (copy) {
        if (copy) {
            probe.src = asThePageAsksForAFile(file);
        }
    });
}

function edTakeOffPicture(at) {
    edDo(function (design) { design.pictures.splice(at, 1); });
    edChoose("");
}

function edReorderPicture(at, by) {
    var to = at + by;

    if (to < 0 || to >= theDesign().pictures.length) {
        return;
    }

    edDo(function (design) {
        var moved = design.pictures.splice(at, 1)[0];
        design.pictures.splice(to, 0, moved);
    });

    edChoose("picture" + to);
}

function edChooseButtonPicture(which) {
    var file = edAskForAPicture();

    if (file) {
        edDo(function (design) { edButtonsOf(design)[which] = file; });
    }
}

// One small button's part of a design, made saying nothing when it has none.
function edIconOf(design, name) {
    if (!design.icons || typeof design.icons !== "object") {
        design.icons = {};
    }

    if (!design.icons[name]) {
        design.icons[name] = { picture: "", pictureLit: "", pictureOff: "", size: 0 };
    }

    return design.icons[name];
}

function edChooseIconPicture(name, which) {
    var file = edAskForAPicture();

    if (file) {
        edDo(function (design) { edIconOf(design, name)[which] = file; });
    }
}

// A small button back in its row, wearing what it wore.
function edIconBackInItsRow(name) {
    edDo(function (design) {
        var icon = edIconOf(design, name);

        design.icons[name] = { picture: icon.picture, pictureLit: icon.pictureLit, pictureOff: icon.pictureOff, size: icon.size };
    });
}

// And as it comes: no picture, no place of its own.
function edIconAsItComes(name) {
    edDo(function (design) {
        if (design.icons) {
            design.icons[name] = null;
        }
    });
}

// The buttons' part of a design, made as the menu comes when it has none.
function edButtonsOf(design) {
    if (!design.buttons) {
        design.buttons = { height: 38, gap: 9, align: "left", picture: "", pictureLit: "", colour: "#122026", opacity: 22, edge: "#27353B" };
    }

    return design.buttons;
}

function edPanelOf(design) {
    var box;

    if (!design.panel) {
        box = edBoxOf(el("panel"));
        design.panel = { left: box.left, top: box.top, width: box.width, height: box.height, colour: "#060E11", opacity: 58 };
    }

    return design.panel;
}

// --------------------------------------------- what is cut away, drawn

// Over a menu that takes its border's shape, everything outside the shape is
// drawn as the desk, so the menu is seen the shape it will be. Read off the
// border with the same rule the real window is cut by.
function edDrawTheOutside() {
    var canvas = el("edOutside"), design = theDesign(), wants, picture;

    wants = design.shaped === true && design.border ? design.border : "";

    if (wants === arranging.outsideOf) {
        return;
    }

    // Read off the checked copy, so not until there is one. Not remembered
    // as drawn, so the drawing that follows the copy's arrival reads it.
    if (wants && asThePageAsksForAFile(wants) === "") {
        return;
    }

    arranging.outsideOf = wants;

    // What the last border cut away is not what this one does: the checks
    // are drawn again without it now, and with this one's once it is read.
    if (arranging.outside) {
        arranging.outside = null;
        edDrawTools();
    }

    if (!wants || !canvas.getContext) {
        canvas.style.display = "none";
        return;
    }

    picture = new Image();

    picture.onload = function () {
        var pen = canvas.getContext("2d"), data, outside, at, x, y;

        // Another border chosen before this one was read: that one is drawn.
        if (arranging.outsideOf !== wants) {
            return;
        }

        try {
            pen.clearRect(0, 0, STAGE_WIDE, STAGE_HIGH);
            pen.drawImage(picture, 0, 0, STAGE_WIDE, STAGE_HIGH);
            data = pen.getImageData(0, 0, STAGE_WIDE, STAGE_HIGH);
            outside = whatIsOutside(STAGE_WIDE, STAGE_HIGH, function (i) { return data.data[i * 4 + 3]; });

            for (at = 0; at < outside.length; at++) {
                x = at % STAGE_WIDE;
                y = (at - x) / STAGE_WIDE;

                if (outside[at] === 1) {
                    // The desk, with a faint hatch so it reads as "not there".
                    data.data[at * 4] = (x + y) % 12 < 2 ? 58 : 35;
                    data.data[at * 4 + 1] = (x + y) % 12 < 2 ? 64 : 39;
                    data.data[at * 4 + 2] = (x + y) % 12 < 2 ? 74 : 46;
                    data.data[at * 4 + 3] = 255;
                } else {
                    data.data[at * 4 + 3] = 0;
                }
            }

            pen.putImageData(data, 0, 0);
            canvas.style.display = "block";
            arranging.outside = outside;
            edDrawTools();
        } catch (cannotRead) {
            canvas.style.display = "none";
        }
    };

    picture.src = asThePageAsksForAFile(wants);
}

// ------------------------------------------------------------ the checks
//
// The rules are at the top of this file (whatSitsOnWhat, whatRunsOffTheMenu,
// whatTheChecksSay). Here is measuring the parts on the page.

// The parts the checks hold against each other: those that can be pressed
// or read. Not the panel, the border or a picture, which the others are
// meant to sit on, and not the buttons, which are the list's and the
// others' looks rather than a place. Exit only with a place of its own:
// with the others it is in their box, see edCheckThisScreen.
function edPartsToCheck(whileTheLineIsSaid) {
    var parts = [], tidy = theDesignOf(DISC, true), at;

    parts.push({ name: "heading", box: theBoxAround(edHeadings()) });
    parts.push({ name: "list", box: edTheListAsItShows() });
    parts.push({ name: "actions", box: edActions() });

    if (theDesign().exit) {
        parts.push({ name: "exit", box: edExit() });
    }

    // The line the disc talks on, where it is while it speaks: a disc at
    // rest shows none, and the first anybody saw of it was over a button.
    // Only among parts measured while it speaks: see onlyWhatTheLineIsIn.
    if (whileTheLineIsSaid) {
        parts.push({ name: "line", box: edTheLineForTheChecks() });
    }

    // A bar of the menu's own, where it was put. The list's own is part of
    // the list.
    if (theDesign().bar) {
        parts.push({ name: "bar", box: edTheBar() });
    }

    // Only what this disc shows, faded ones or not: the checks are about the
    // disc in hand.
    parts.push({ name: "corner", box: theBoxAround(edCornerButtons(true)) });
    parts.push({ name: "windowButtons", box: theBoxAround(edWindowButtons()) });

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if (anIconSitsApart(tidy, ICONS_OF_A_MENU[at].id)
            && (ICONS_OF_A_MENU[at].ofTheWindow || !edIsFaded(ICONS_OF_A_MENU[at].name))) {
            parts.push({ name: "icon." + ICONS_OF_A_MENU[at].name, box: edBoxOf(el(ICONS_OF_A_MENU[at].id)) });
        }
    }

    return parts;
}

// What the checks find on the screen showing. Exit is held against every
// other part, and when it is with Manual, Extras and Back, not against
// their box, which it is in.
function edCheckThisScreen() {
    var parts = edPartsToCheck(false), exit = [{ name: "exit", box: edExit() }], at, said;

    for (at = 0; at < parts.length; at++) {
        if (parts[at].name !== "exit" && !(parts[at].name === "actions" && !theDesign().exit)) {
            exit.push(parts[at]);
        }
    }

    // And once more while the disc is saying something, for the line alone:
    // every part where it stands then, Exit among them.
    said = edWhileTheLineSays(edTheWordsTheChecksMeasureBy(), function () {
        var all = edPartsToCheck(true), line = null, each;

        for (each = 0; each < all.length; each++) {
            line = all[each].name === "line" ? all[each] : line;
        }

        return { parts: all, exit: [{ name: "exit", box: edExit() }, line] };
    });

    return {
        on: whatSitsOnWhat(parts).concat(onlyWhatTheLineIsIn(whatSitsOnWhat(said.parts))),
        off: whatRunsOffTheMenu(parts, arranging.outside).concat(onlyWhatTheLineIsIn(whatRunsOffTheMenu(said.parts, arranging.outside))),
        exitOn: whatSitsOnWhat(exit).concat(whatSitsOnWhat(said.exit)),
        exitOff: whatRunsOffTheMenu([exit[0]], arranging.outside)
    };
}

// What the checks find on the install page of the game showing, a game a
// set gathers off its discs: whether it runs off the menu, and what of the
// small buttons and the window's own sits on it. Or nothing when the page
// could not be drawn here.
//
// The page is drawn in the panel in place of the game's buttons, its own
// words in it, and the panel does not cut off what runs past its foot. So
// a panel arranged short enough for Install and Play ran the install page's
// words and buttons off the menu, and the checks, which drew only the main
// menu and the games' screens, said it was fine. Seen on the test machine
// before 2.1.0; asked whether the checks measured it, the code said no.
//
// Drawn as this machine would draw it, with this machine's folder and room
// on that drive, which is what words of that length look like. Put away
// again before anything is painted, as the other screens are.
function edCheckTheInstallPage() {
    var parts = edPartsToCheck(false), still = el("stillWanted").style.display, around = [], page, kids, at, on = [], each;

    try {
        showWhere();
    } catch (cannotDraw) {
        el("whereScreen").style.display = "none";
        el("gameScreen").style.display = "block";
        el("stillWanted").style.display = still;
        return null;
    }

    // Each of what is in it, since a heading put somewhere of its own takes
    // the page's heading with it.
    kids = el("whereScreen").children;

    for (at = 0; at < kids.length; at++) {
        around.push(edBoxOf(kids[at]));
    }

    page = { name: "installPage", box: theBoxAround(around) };

    el("whereScreen").style.display = "none";
    el("gameScreen").style.display = "block";
    el("stillWanted").style.display = still;

    // Only what stays where it is on every screen: the game's own parts are
    // not on this page.
    for (at = 0; at < parts.length; at++) {
        if (parts[at].name === "corner" || parts[at].name === "windowButtons" || parts[at].name.indexOf("icon.") === 0) {
            each = whatSitsOnWhat([page, parts[at]]);

            if (each.length > 0) {
                on.push({ one: "installPage", other: parts[at].name });
            }
        }
    }

    return { off: whatRunsOffTheMenu([page], arranging.outside), on: on };
}

// What the checks find on every screen the disc has: the main menu, when
// it has one, and every game's. Each game has its own name over its own
// buttons, and not as many of them: a part clear of the first game's
// Install and Play may sit on those of a game whose name runs to two lines,
// or that has add-ons. Each screen is drawn, measured, and the one showing
// put back before anything is painted, so nobody sees the others go by.
function edWhatTheChecksFind() {
    var chooser = theScreenShowing() === "chooserScreen", found = { chooser: null, games: [], installs: [] }, at, install;

    if (DISC.games.length > 1) {
        showChooser();
        wearTheDesign();
        found.chooser = edCheckThisScreen();
    }

    for (at = 0; at < DISC.games.length; at++) {
        showGame(at);
        wearTheDesign();
        found.games.push(edCheckThisScreen());

        // And the install page of a game a set gathers off its discs.
        if (SET && whereItIs() === "gathered") {
            install = edCheckTheInstallPage();

            if (install) {
                install.game = at;
                found.installs.push(install);
            }
        }
    }

    if (chooser) {
        showChooser();
    } else {
        showGame(edTheGameShown());
    }

    wearTheDesign();

    // Drawing each screen put the line's example away with whatever a
    // screen had said, and the message chosen was a dashed box round
    // nothing once the checks had run: seen on the test machine.
    edShowTheLineWhileItIsChosen();
    return found;
}

// Which game's screen is shown when a game's is: the first game's, until
// a check's Show goes to another's.
function edTheGameShown() {
    return arranging.game > 0 && arranging.game < DISC.games.length ? arranging.game : 0;
}

// The words that are this disc's own, for the checks: see whatTheChecksSay.
// A game's first button says Install until it is installed and Play after,
// unless it is a folder copied off the disc, or a game of a set, when it
// says something else, and the checks call its buttons what they are.
function edTheChecksWords() {
    var installers = !SET, at;

    for (at = 0; at < DISC.games.length; at++) {
        if (whatToDoWith(DISC.games[at], false) !== "Install") {
            installers = false;
        }
    }

    return {
        part: edNameInASentence,
        game: function (index) { return DISC.games[index].name; },
        list: installers ? "Install and Play" : "The game's own buttons",
        lists: installers ? "Install and Play" : DISC.games.length > 1 ? "Every game's own buttons" : "The game's own buttons"
    };
}

// A part's name in the middle of a sentence.
function edNameInASentence(part) {
    var icon = edIconNamed(part);

    if (icon) {
        return icon.name === "sound" ? "the sound button" : icon.name === "check" ? "the disc check button"
            : icon.name === "manual" ? "the disc's manual button" : icon.name === "extras" ? "the disc's extras button"
            : icon.name === "open" ? "the button that opens the disc" : icon.name === "minimise" ? "the minimise button" : "the close button";
    }

    return part === "heading" ? "the heading" : part === "list" ? "the list" : part === "corner" ? "the small buttons"
        : part === "windowButtons" ? "Close and minimise" : part === "exit" ? "Exit" : part === "line" ? "the disc's message"
        : part === "actions" ? edActionsWords().replace(/, ([^,]*)$/, " and $1") : part;
}

// How long after the last change the checks look again, in milliseconds.
// Measured in the real mshta on the test machine, 9 December 2026: every
// screen drawn and measured took 49 ms on a disc of one game, 78 on three
// and 116 on four with long names. Done on every change, an arrow key held
// down to nudge a part stuttered, and a disc of ten games would have been
// a quarter of a second each time.
var CHECK_AFTER = 400;

// The checks, in the tools: a line each, a tick or a cross and what it
// found, and on a cross a button that goes to the screen it is on and
// chooses the part. What they say is what they found last. They look
// again when what they go by has changed since: at once the first time,
// and afterwards once the changes have stopped coming, see edCheckSoon.
function edChecks() {
    var html = "";

    if (!arranging.checked) {
        edCheckNow();

        // And once more in a moment, for a font the page had not finished
        // reading when the menu was first measured.
        edCheckSoon();
    } else if (edWhatTheChecksGoBy() !== arranging.checkedFor) {
        edCheckSoon();
    }

    html += "<h3>Before it goes on a disc</h3>";
    html += "<div id=\"edChecksSay\">" + edWhatTheChecksSay() + "</div>";
    return html;
}

// What the checks found depends on: the design, and what the border cuts
// away. The look, and the games and their names, are the app's, and stay
// as they are while the menu is arranged.
function edWhatTheChecksGoBy() {
    return theDesignWritten(theDesign()) + "\n" + (arranging.outside ? arranging.outsideOf : "");
}

function edCheckNow() {
    arranging.checked = edWhatTheChecksFind();
    arranging.checkedFor = edWhatTheChecksGoBy();
}

// The checks looked at again once the changes have stopped coming: each
// one put off till CHECK_AFTER after the last.
function edCheckSoon() {
    if (arranging.checking) {
        window.clearTimeout(arranging.checking);
    }

    arranging.checking = window.setTimeout(edCheckAgain, CHECK_AFTER);
}

// And never while a drag is in hand, when the screens drawn and put back
// would be redrawn under the pointer that holds a part: put off again
// until it is let go. What they say is written into the tools where it
// was, and nothing else of them drawn again, so a box being typed in keeps
// what is being typed.
function edCheckAgain() {
    var says = el("edChecksSay");

    arranging.checking = null;

    if (arranging.held) {
        edCheckSoon();
        return;
    }

    edCheckNow();

    if (says) {
        says.innerHTML = edWhatTheChecksSay();
    }
}

// The lines, from what the checks found last, about the screen showing.
function edWhatTheChecksSay() {
    var lines = whatTheChecksSay(arranging.checked, theScreenShowing() === "chooserScreen" ? "chooser" : edTheGameShown(), edTheChecksWords());
    var html = "", at;

    for (at = 0; at < lines.length; at++) {
        html += "<div class=\"edNote edCheck\"><b class=\"" + (lines[at].ok ? "ok\">&#10003;" : "no\">&#10007;") + "</b> " + edPlain(lines[at].words)
            + (lines[at].ok ? "" : " " + edB("Show", "edShowTheCheck('" + lines[at].screen + "', '" + lines[at].part + "')")) + "</div>";
    }

    return html;
}

// What a check's Show does: the screen it is about, and the part chosen.
// screen is "chooser" or a game's number, written into the button.
function edShowTheCheck(screen, part) {
    var chooser = theScreenShowing() === "chooserScreen";

    if (screen === "chooser") {
        if (!chooser) {
            edShow("chooser");
        }
    } else if (chooser || Number(screen) !== edTheGameShown()) {
        arranging.game = Number(screen);
        edShow("game");
    }

    edChoose(part);
}

// ------------------------------------------------- parts kept as files
//
// The rules are at the top of this file (aPartToKeep, aDesignWithAPart).
// Here is asking which file, reading it and writing it.

// Something said in the tool column about the last part used or kept.
function edTell(words, bad) {
    arranging.told = words;
    arranging.toldBad = bad === true;
    edDrawTools();
}

// Text as the page can show it, whatever is in it.
function edPlain(text) {
    return String(text).replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
}

// Which part of the menu a kind of file is, to choose it once it is used.
function edPartOfKind(kind) {
    return kind === "small-buttons" ? "corner"
        : kind === "picture" ? "picture" + (theDesign().pictures.length - 1)
        : kind === "template" ? ""
        : kind === "icons" ? "corner"
        : kind;
}

// A part's file asked for with Windows' own box, or nothing when it was closed.
function edAskForAPartsFile() {
    var holder = el("edAsk"), input;

    if (!holder) {
        holder = document.createElement("div");
        holder.id = "edAsk";
        holder.style.position = "absolute";
        holder.style.left = "-2000px";
        document.body.appendChild(holder);
    }

    holder.innerHTML = "<input type=\"file\" id=\"edAskBox\" accept=\".json\" />";
    input = el("edAskBox");
    input.click();

    return String(input.value || "");
}

// What a file holds, as text. Read as UTF-8, which is what a part is kept
// in, and again as UTF-16 when that is plainly what it was: the design
// saved beside a preview is.
function edRead(path) {
    var stream = new ActiveXObject("ADODB.Stream"), text;

    stream.Type = 2;
    stream.Charset = "utf-8";
    stream.Open();
    stream.LoadFromFile(path);

    if (stream.Size > MOST_A_DESIGNS_FILE_HOLDS * 2) {
        stream.Close();
        return "";
    }

    text = stream.ReadText();

    if (text.indexOf(String.fromCharCode(0)) >= 0) {
        stream.Position = 0;
        stream.Charset = "unicode";
        text = stream.ReadText();
    }

    stream.Close();

    return text;
}

// A part or a whole template taken from a file into this menu. One change,
// which Undo takes back like any other.
function edUseAFile() {
    var file = edAskForAPartsFile(), got, files, at;

    if (!file) {
        return;
    }

    if (!/\.json$/i.test(file)) {
        edTell("That is not a part of a menu. A part's file ends in .json.", true);
        return;
    }

    try {
        got = aDesignWithAPart(theDesign(), whatAFileSays(edRead(file)), theFolderOf(file));
    } catch (cannotRead) {
        edTell("That file would not open: " + cannotRead.message, true);
        return;
    }

    if (got.refused) {
        edTell(got.refused, true);
        return;
    }

    // Every picture it names has to be beside it, or the menu would be
    // arranged around a picture that is not there.
    try {
        files = new ActiveXObject("Scripting.FileSystemObject");

        for (at = 0; at < got.files.length; at++) {
            if (!files.FileExists(got.files[at])) {
                edTell("That part names a picture that is not beside it: " + theNameAlone(got.files[at]), true);
                return;
            }

            // A picture this size is not a part of a 760 by 480 menu, and
            // every one of them is read off a disc before the menu shows.
            if (files.GetFile(got.files[at]).Size > MOST_A_PARTS_PICTURE_WEIGHS) {
                edTell("A picture of that part is too big for a menu: " + theNameAlone(got.files[at]), true);
                return;
            }
        }
    } catch (cannotLook) {
        edTell("The part's pictures could not be looked for: " + cannotLook.message, true);
        return;
    }

    edDo(function () { DISC.design = got.design; });
    arranging.told = (got.kind === "template" ? "The whole menu is from " : "Took the " + got.kind.replace("-", " ") + " from ") + theNameAlone(theFolderOf(file)) + ". Undo puts it back as it was.";
    arranging.toldBad = false;
    edChoose(edPartOfKind(got.kind));
}

// One part, or the whole arrangement, kept as a folder of its own: the
// file that says what it is and its pictures beside it. In a new folder
// each time, so nothing that is already there is ever written over.
function edKeepAsAFile(kind, at) {
    var part = aPartToKeep(theDesign(), kind, at), chosen, base, into, files, count = 1, each, writing;

    if (!part) {
        edTell("There is nothing of that arranged yet to keep.", true);
        return;
    }

    try {
        chosen = new ActiveXObject("Shell.Application").BrowseForFolder(0, "Where to keep it. A new folder is made there for it.", 81);

        if (!chosen) {
            return;
        }

        base = String(chosen.Self.Path);

        if (base.charAt(base.length - 1) === "\\") {
            base = base.substring(0, base.length - 1);
        }

        files = new ActiveXObject("Scripting.FileSystemObject");

        if (!files.FolderExists(base)) {
            edTell("That is not a folder something can be kept in.", true);
            return;
        }

        do {
            into = base + "\\DiscWright " + part.kind + " " + count;
            count++;
        } while (files.FolderExists(into) || files.FileExists(into));

        files.CreateFolder(into);

        for (each = 0; each < part.files.length; each++) {
            files.CopyFile(part.files[each].from, into + "\\" + part.files[each].as, false);
        }

        // Plain ASCII, which what is written always is: read the same by
        // anything, whatever codepage it has.
        writing = files.CreateTextFile(into + "\\" + part.kind + ".json", false, false);
        writing.Write(part.text);
        writing.Close();

        edTell("Kept in " + into);
    } catch (cannotKeep) {
        edTell("It could not be kept: " + cannotKeep.message, true);
    }
}

// The button that keeps a part, under that part's own choices.
function edKeepRow(kind, nothingYet, at) {
    return "<div class=\"edRow\">" + edB("Keep this as a file...", "edKeepAsAFile('" + kind + "'" + (at === undefined ? "" : ", " + at) + ")", false, nothingYet) + "</div>";
}

// --------------------------------------------------------------- the tools

function edB(words, does, on, off) {
    return "<a class=\"edB" + (on ? " on" : "") + (off ? " off" : "") + "\" href=\"#\" onclick=\"" + (off ? "" : does) + "; return false;\">" + words + "</a>";
}

function edNumber(label, id, value) {
    return "<label>" + label + "</label><input class=\"n\" id=\"" + id + "\" value=\"" + value + "\" onchange=\"edTyped('" + id + "')\" /> ";
}

function edFileName(path) {
    var name = String(path || "").split(BACKSLASH).join("/").split("/").pop();

    return name.replace(/&/g, "&amp;").replace(/</g, "&lt;");
}

function edColourRow(label, id, colour) {
    var html = "<div class=\"edRow\"><label>" + label + "</label><input class=\"c\" id=\"" + id + "\" value=\"" + colour + "\" onchange=\"edTyped('" + id + "')\" /></div><div class=\"edRow\">", at;

    for (at = 0; at < ED_COLOURS.length; at++) {
        html += "<a class=\"edSw\" href=\"#\" style=\"background: " + ED_COLOURS[at] + "\" title=\"" + ED_COLOURS[at]
            + "\" onclick=\"edColour('" + id + "', '" + ED_COLOURS[at] + "'); return false;\"></a>";
    }

    return html + "</div>";
}

function edStepRow(label, id, value, by, unit) {
    return "<div class=\"edRow\"><label>" + label + "</label>"
        + edB("&#8211;", "edStep('" + id + "', -" + by + ")") + "<b>" + value + (unit || "") + "</b> &nbsp;" + edB("+", "edStep('" + id + "', " + by + ")") + "</div>";
}

function edDrawTools() {
    var design = theDesign(), part = arranging.part, html = "", at, box, buttons, picture, sizes, which;
    var noFrame = theWindowHasNoFrame(DISC.look);

    html += "<h2>Arrange the menu</h2>";
    html += "<div class=\"edNote\">Take hold of a part of the menu and put it where you want it. Every change is kept as you make it.</div>";
    html += edTheDiscMovedOnSays();
    html += "<h3>While arranging</h3>";

    if (DISC.games.length > 1) {
        html += "<div class=\"edRow\">" + edB("The main menu", "edShow('chooser')", theScreenShowing() === "chooserScreen")
            + edB("A game's screen", "edShow('game')", theScreenShowing() !== "chooserScreen") + "</div>";
    }

    sizes = arranging.sizes;

    if (sizes.length > 1) {
        html += "<div class=\"edRow edSizes\"><label>Drawn at</label>";

        for (at = 0; at < sizes.length; at++) {
            html += edB(aSizeInWords(sizes[at]), "edResize(" + sizes[at] + ")", sizes[at] === arranging.size);
        }

        html += "</div>";
    }

    html += "<div class=\"edRow edSizes\"><label>Grid</label>" + edB("Off", "edGrid(0)", !(arranging.grid > 0))
        + edB("On", "edGrid(" + GRID_EVERY + ")", arranging.grid > 0) + "</div>";

    if (arranging.grid > 0) {
        html += "<div class=\"edNote\">Every " + arranging.grid + " pixels. A part dragged or stretched lands on it, unless an edge"
            + " or another part pulls it first. The arrow keys still go a pixel at a time, and with Shift one step of the grid.</div>";
    }

    html += edChecks();

    html += "<h3>Its parts</h3>";
    if (edHasABackground()) {
        html += edPartRow("background", "The background", edBackgroundNote());
    }

    // "as shown", where until 2.1.0 these said a part was as it comes: xniwo,
    // 12 December 2026, read that as something still to arrive. A part nobody
    // has touched is simply as the menu shows it.
    html += edPartRow("border", "The border", design.border ? "" : "none");
    html += edPartRow("panel", "The menu's panel", design.panel ? "" : "as shown");
    html += edPartRow("buttons", "The buttons", design.buttons ? "" : "as shown");
    html += edPartRow("list", "The list", design.list ? "on its own" : "in the panel");
    html += edPartRow("heading", "The heading", design.heading ? "on its own" : "in the panel");
    html += edPartRow("actions", edActionsWords(), design.actions ? "on their own" : "in the panel");
    html += edPartRow("exit", "Exit", design.exit ? "on its own" : "with the others");
    html += edPartRow("line", "The disc's message", design.line ? "on its own" : design.lineIn === "corner" ? "in its corner" : "in the panel");
    html += edPartRow("bar", "The list's bar", design.bar ? "on its own" : "beside the list");
    html += edPartRow("corner", "The small buttons", design.corner ? "" : "as shown");

    if (noFrame) {
        html += edPartRow("windowButtons", "Close and minimise", design.windowButtons ? "" : "as shown");
    }

    for (at = 0; at < design.pictures.length; at++) {
        html += edPartRow("picture" + at, "Picture: " + edFileName(design.pictures[at].file), "");
    }

    html += "<div class=\"edRow\">" + edB("Add a picture...", "edAddPicture()") + "</div>";
    html += "<div class=\"edRow\">" + edB("Use a part or a template...", "edUseAFile()") + "</div>";

    if (arranging.told) {
        html += "<div class=\"edNote\" style=\"color: " + (arranging.toldBad ? "#FF8A7A" : "#9BD49B") + "\">" + edPlain(arranging.told) + "</div>";
    }

    // ---- what is chosen
    if (part === "border") {
        html += "<h3>The border</h3>";
        html += "<div class=\"edNote\">A picture the size of the menu, 760 by 480, see-through where the background should show. It goes over the background and under the buttons.</div>";

        if (design.border) {
            html += "<div class=\"edNote edFile\">" + edFileName(design.border) + "</div>";
        }

        html += "<div class=\"edRow\">" + edB(design.border ? "Choose another..." : "Choose a picture...", "edChooseBorder()")
            + (design.border ? edB("Take it off", "edDo(function (d) { d.border = ''; d.shaped = false; })") : "") + "</div>";

        if (design.border) {
            html += "<div class=\"edRow\">" + edB("The window takes its shape", "edDo(function (d) { d.shaped = !d.shaped; })", design.shaped === true) + "</div>";
            html += "<div class=\"edNote\">" + (design.shaped !== true
                ? "Whatever is see-through from the border's edge inwards is cut out of the window, as an old installer's menu was."
                : noFrame
                    ? "The hatched part is cut away. Press Try it to see the real window."
                    : "Only a menu with no window frame can take a shape. Choose \"No window frame\" for the menu and it will.") + "</div>";
        }

        html += edKeepRow("border", !design.border);
    } else if (part === "bar") {
        html += "<h3>The list's bar</h3>";

        if (design.bar) {
            html += "<div class=\"edRow\">" + edNumber("Left", "bar.left", design.bar.left) + edNumber("Top", "bar.top", design.bar.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "bar.width", design.bar.width) + edNumber("Height", "bar.height", design.bar.height) + "</div>";
            html += edColourRow("The slider", "bar.face", design.bar.face);
            html += edColourRow("Behind it", "bar.track", design.bar.track);
            html += "<div class=\"edRow\"><label>Ends</label>" + edB("Square", "edDo(function (d) { edBarOf(d).round = false; })", design.bar.round !== true)
                + edB("Round", "edDo(function (d) { edBarOf(d).round = true; })", design.bar.round === true) + "</div>";
            html += "<div class=\"edRow\">" + edB("Back beside the list", "edDo(function (d) { d.bar = null; })") + "</div>";
            html += "<div class=\"edNote\">The menu's own bar. It moves whichever list is showing, and is only there when a list holds more than it shows."
                + (theListTheBarMoves() ? "" : " This disc's list shows everything, so it is drawn here only for you to place.")
                + " Drag it back beside the list and it is the list's own again.</div>";
        } else {
            html += "<div class=\"edNote\">The bar beside the list is the one Windows gives it"
                + (theListTheBarMoves() ? ". Take hold of it and drag it anywhere, or give it a place of its own here."
                    : ", and this disc's list shows everything, so there is none now. Give it a place of its own to put it where you like.") + "</div>";
            html += "<div class=\"edRow\">" + edB("A place and colours of its own", "edDo(function (d) { edBarOf(d); })") + "</div>";
        }
    } else if (part === "panel") {
        box = edBoxOf(el("panel"));
        html += "<h3>The menu's panel</h3>";
        html += "<div class=\"edRow\">" + edNumber("Left", "panel.left", box.left) + edNumber("Top", "panel.top", box.top) + "</div>";
        html += "<div class=\"edRow\">" + edNumber("Width", "panel.width", box.width) + edNumber("Height", "panel.height", box.height) + "</div>";
        html += edColourRow("Colour", "panel.colour", design.panel ? design.panel.colour : "#060E11");
        html += edStepRow("How solid", "panel.opacity", design.panel ? design.panel.opacity : 58, 10, "%");
        html += "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.panel = null; })", false, !design.panel) + "</div>";
        html += edKeepRow("panel", !design.panel);
    } else if (part === "buttons") {
        buttons = design.buttons || { height: 38, gap: 9, align: "left", picture: "", pictureLit: "", colour: "#122026", opacity: 22, edge: "#27353B" };
        html += "<h3>The buttons</h3>";
        html += edStepRow("Height", "buttons.height", buttons.height, 2, "");
        html += edStepRow("Gap", "buttons.gap", buttons.gap, 1, "");
        html += "<div class=\"edRow\"><label>Words</label>" + edB("Left", "edAlign('buttons', 'left')", buttons.align === "left")
            + edB("Middle", "edAlign('buttons', 'center')", buttons.align === "center") + edB("Right", "edAlign('buttons', 'right')", buttons.align === "right") + "</div>";
        html += "<div class=\"edRow\"><label>Picture</label>" + edB(buttons.picture ? "Another..." : "Choose...", "edChooseButtonPicture('picture')")
            + (buttons.picture ? edB("Take it off", "edDo(function (d) { edButtonsOf(d).picture = ''; edButtonsOf(d).pictureLit = ''; })") : "") + "</div>";

        if (buttons.picture) {
            html += "<div class=\"edNote edFile edFileOf\">" + edFileName(buttons.picture) + "</div>";
            html += "<div class=\"edRow\"><label>When lit</label>" + edB(buttons.pictureLit ? "Another..." : "Choose...", "edChooseButtonPicture('pictureLit')")
                + (buttons.pictureLit ? edB("Take it off", "edDo(function (d) { edButtonsOf(d).pictureLit = ''; })") : "") + "</div>";

            if (buttons.pictureLit) {
                html += "<div class=\"edNote edFile edFileOf\">" + edFileName(buttons.pictureLit) + "</div>";
            }

            html += "<div class=\"edNote\">The picture is stretched to each button. The lit one shows under the pointer and the arrow keys.</div>";
        } else {
            html += edColourRow("Colour", "buttons.colour", buttons.colour);
            html += edStepRow("How solid", "buttons.opacity", buttons.opacity, 10, "%");
            html += "<div class=\"edRow\"><label>Edge</label>" + edB("A line", "edDo(function (d) { edButtonsOf(d).edge = '#27353B'; })", buttons.edge !== "")
                + edB("None", "edDo(function (d) { edButtonsOf(d).edge = ''; })", buttons.edge === "") + "</div>";
        }

        html += "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.buttons = null; })", false, !design.buttons) + "</div>";
        html += edKeepRow("buttons", !design.buttons);
    } else if (part === "heading") {
        html += "<h3>The heading</h3>";
        html += "<div class=\"edRow\"><label>Words</label>" + edB("Left", "edAlign('heading', 'left')", (design.headingAlign || "left") === "left")
            + edB("Middle", "edAlign('heading', 'center')", design.headingAlign === "center") + edB("Right", "edAlign('heading', 'right')", design.headingAlign === "right") + "</div>";
        html += "<div class=\"edRow\">" + edNumber("Size", "headingSize", edHeadingSize())
            + edB("&#8211;", "edSizeTheHeading(-1)", false, edHeadingSize() <= HEADING_SMALLEST)
            + edB("+", "edSizeTheHeading(1)", false, edHeadingSize() >= HEADING_LARGEST) + "</div>";
        html += "<div class=\"edRow\">" + edB("As the look says", "edDo(function (d) { d.headingSize = 0; })", false, !(design.headingSize > 0)) + "</div>";
        html += "<div class=\"edNote\">" + (design.headingSize > 0
            ? "Its own size, in pixels. As the look says, it would be " + edTheLooksHeadingSize() + "."
            : "The size the menu's text size gives it, in pixels.") + " Ctrl and the wheel over it make it bigger or smaller.</div>";

        if (design.heading) {
            html += "<div class=\"edRow\">" + edNumber("Left", "heading.left", design.heading.left) + edNumber("Top", "heading.top", design.heading.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "heading.width", design.heading.width) + "</div>";
            html += "<div class=\"edRow\">" + edB("Back in the panel", "edDo(function (d) { d.heading = null; })") + "</div>";
            html += "<div class=\"edNote\">The heading is on its own: it stays where it is put when the panel moves.</div>";
        } else {
            html += "<div class=\"edNote\">The heading sits in the panel, above the buttons. Drag it out of the panel to give it a place of its own.</div>";
        }

        html += "<div class=\"edNote\">What it says and its colour are chosen where the menu's other choices are.</div>";
    } else if (part === "line") {
        html += "<h3>The disc's message</h3>";

        if (design.line) {
            html += "<div class=\"edRow\">" + edNumber("Left", "line.left", design.line.left) + edNumber("Top", "line.top", design.line.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "line.width", design.line.width) + "</div>";
            html += "<div class=\"edRow\">" + edB("In its corner", "edDo(function (d) { d.line = null; d.lineIn = 'corner'; })")
                + edB("Under the buttons", "edDo(function (d) { d.line = null; d.lineIn = 'panel'; })") + "</div>";
            html += "<div class=\"edNote\">The message is on its own, in the same place on every screen, and the list no longer gives way when the disc speaks."
                + " What it says runs down from there to the foot of the menu. What shows here is an example.</div>";
        } else if (design.lineIn === "corner") {
            html += "<div class=\"edRow\">" + edB("Under the buttons", "edDo(function (d) { d.line = null; d.lineIn = 'panel'; })") + "</div>";
            html += "<div class=\"edNote\">Where the disc says what it is doing: how far its check has got and what it found, and on a set which disc it wants."
                + " It sits in the bottom corner away from the panel, so the buttons never move when the disc speaks, and is empty until then: what shows here is an example."
                + " Drag it to put it anywhere else.</div>";
        } else {
            html += "<div class=\"edRow\">" + edB("In its corner", "edDo(function (d) { d.line = null; d.lineIn = 'corner'; })") + "</div>";
            html += "<div class=\"edNote\">Where the disc says what it is doing: how far its check has got and what it found, and on a set which disc it wants."
                + " It sits under the buttons, where the list gives way to it each time the disc speaks, and is empty until then: what shows here is an example."
                + " Drag it to give it a place of its own.</div>";
        }
    } else if (part === "exit") {
        html += "<h3>Exit</h3>";

        if (design.exit) {
            html += "<div class=\"edRow\">" + edNumber("Left", "exit.left", design.exit.left) + edNumber("Top", "exit.top", design.exit.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "exit.width", design.exit.width) + "</div>";
            html += "<div class=\"edRow\">" + edB("Back with the others", "edDo(function (d) { d.exit = null; })") + "</div>";
            html += "<div class=\"edNote\">Exit is on its own, in the same place on every screen. It stays where it is put when the panel or the others move.</div>";
        } else {
            html += "<div class=\"edNote\">Exit sits with Manual, Extras and Back. Drag it to give it a place of its own: it is on every screen, so one place serves them all.</div>";
        }
    } else if (part === "actions") {
        html += "<h3>" + edActionsWords() + "</h3>";

        if (design.actions) {
            html += "<div class=\"edRow\">" + edNumber("Left", "actions.left", design.actions.left) + edNumber("Top", "actions.top", design.actions.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "actions.width", design.actions.width) + "</div>";
            html += "<div class=\"edRow\">" + edB("Down", "edDo(function (d) { d.actions.row = false; })", !design.actions.row)
                + edB("Along", "edDo(function (d) { d.actions.row = true; })", design.actions.row === true) + "</div>";
            html += "<div class=\"edRow\">" + edB("Back in the panel", "edDo(function (d) { d.actions = null; })") + "</div>";
            html += "<div class=\"edNote\">" + (design.actions.row ? "Along: the width is each button's." : "Down: the width is the box's.")
                + " A disc shows only the ones it has a use for, so leave room for " + (design.exit ? "three" : "four") + ".</div>";
        } else {
            html += "<div class=\"edNote\">These sit under the list on every screen. Drag them to give them a box of their own, anywhere on the menu, and the list gets the room they leave.</div>";
        }

        html += "<div class=\"edNote\">The games themselves, and Install and Play, are the list, which has a place of its own to give: choose The list.</div>";
    } else if (part === "list") {
        html += "<h3>The list</h3>";
        html += "<div class=\"edNote\">The games on the main menu, and on a game's own screen Install or Play with its add-ons under them. It scrolls when a disc has more than it shows.</div>";

        if (design.list) {
            which = edWhichListIsInSight(design);
            html += "<div class=\"edRow\">" + edNumber("Left", which + ".left", design[which].left) + edNumber("Top", which + ".top", design[which].top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", which + ".width", design[which].width) + edNumber("Height", which + ".height", design[which].height) + "</div>";
            html += "<div class=\"edRow\"><label>Shows</label>" + edB("&#8211;", "edListShows(-1)", false, edHowManyTheListShows() <= 1)
                + "<b>" + edHowManyTheListShows() + "</b> &nbsp;" + edB("+", "edListShows(1)")
                + " &nbsp;" + whatAListCounts(edHowManyTheListShows(), edTheListIsAGames()) + "</div>";

            // A game's screen may have the list somewhere else, and another
            // size: offered there, where it is seen.
            if (edTheListIsAGames()) {
                html += "<div class=\"edRow\">" + (design.listOfAGame
                    ? edB("The same place as on the main menu", "edListOfAGameOnItsOwn(false)")
                    : edB("A place of its own on a game's screen", "edListOfAGameOnItsOwn(true)")) + "</div>";
            }

            html += "<div class=\"edRow\">" + edB("Back in the panel", "edDo(function (d) { d.list = null; d.listOfAGame = null; })") + "</div>";
            html += "<div class=\"edNote\">The list is on its own: it stays where it is put when the panel moves, "
                + (design.listOfAGame
                    ? (edTheListIsAGames()
                        ? "and on a game's screen it has a place of its own. What is changed here leaves the main menu's list where it is."
                        : "and a game's screen has a place of its own for it: look at A game's screen to change that one.")
                    : "in the one box on the main menu and on a game's screen.")
                + " Its buttons are as wide as its box, and its scrollbar stands just to the right of them when it needs one.</div>";
        } else {
            html += "<div class=\"edRow\">" + edB("Give it a box of its own", "edListOnItsOwn()") + "</div>";
            html += "<div class=\"edNote\">The list sits in the panel, as wide as the panel's buttons and as tall as the room the panel has left. Drag it, or stretch it by a yellow square, to give it a place and a size of its own.</div>";
        }

        html += "<div class=\"edNote\">How its buttons look is chosen under The buttons.</div>";
    } else if (edIconNamed(part)) {
        html += edIconTools(design, edIconNamed(part));
    } else if (part === "background") {
        html += edBackgroundTools();
    } else if (part === "corner") {
        html += "<h3>The small buttons</h3>";
        html += "<div class=\"edRow\">" + edB("In a row", "edCornerRuns(false)", !(design.corner && design.corner.column))
            + edB("In a column", "edCornerRuns(true)", !!(design.corner && design.corner.column)) + "</div>";
        html += "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.corner = null; })", false, !design.corner) + "</div>";
        html += edKeepRow("small-buttons", !design.corner && !theIconsAsAFileHoldsThem(theDesignOf(DISC, true).icons, false, true));
        html += "<div class=\"edNote\">Those the disc shows sit in this order from where the first is put, with no gap where one is missing.</div>";
        html += edTheFadedSaid();
        html += edEachIcon(false);
    } else if (part === "windowButtons") {
        html += "<h3>Close and minimise</h3>";
        html += "<div class=\"edRow\">" + edB("As shown", "edDo(function (d) { d.windowButtons = null; })", false, !design.windowButtons) + "</div>";
        html += edEachIcon(true);
    } else if (part.indexOf("picture") === 0) {
        at = Number(part.substring(7));
        picture = design.pictures[at];

        if (picture) {
            html += "<h3>A picture</h3>";
            html += "<div class=\"edNote edFile\">" + edFileName(picture.file) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Left", "picture.left", picture.left) + edNumber("Top", "picture.top", picture.top) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Width", "picture.width", picture.width) + edNumber("Height", "picture.height", picture.height) + "</div>";
            html += "<div class=\"edRow\">" + edNumber("Solid", "picture.opacity", picture.opacity || 100) + edNumber("Turned", "picture.turned", picture.turned || 0) + "</div>";
            html += "<div class=\"edRow\">" + edB("Turn left", "edTurnPicture(" + at + ", -90)") + edB("Turn right", "edTurnPicture(" + at + ", 90)")
                + edB("Flip across", "edFlipPicture(" + at + ", 'flipAcross')", picture.flipAcross === true) + edB("Flip down", "edFlipPicture(" + at + ", 'flipDown')", picture.flipDown === true) + "</div>";
            html += "<div class=\"edNote\">Solid is out of 100: less lets what is under it show through. Turned is in degrees, clockwise.</div>";
            html += "<div class=\"edRow\">" + edB("Forward", "edReorderPicture(" + at + ", 1)", false, at === design.pictures.length - 1)
                + edB("Back", "edReorderPicture(" + at + ", -1)", false, at === 0) + edB("Take it off", "edTakeOffPicture(" + at + ")") + "</div>";
            html += edKeepRow("picture", false, at);
            html += "<div class=\"edNote\">A corner keeps its shape; hold Shift to stretch it freely. Pictures sit over the background and under the border.</div>";
        }
    }

    html += "<h3>The whole menu</h3>";
    html += "<div class=\"edRow\">" + edB("Undo", "edUndo()", false, arranging.undo.length === 0) + edB("Redo", "edRedo()", false, arranging.redo.length === 0)
        + edB("Try it", "edTryIt()") + "</div>";
    html += "<div class=\"edRow\">" + edB("Start again", "edStartAgain()") + "</div>";
    html += "<div class=\"edRow\">" + edB("Keep it all as a template...", "edKeepAsAFile('template')") + "</div>";
    html += "<div class=\"edRow\">" + edB("Artwork, music and extras...", "edOpenTheArtwork()") + "</div>";
    html += "<div class=\"edNote\">The background picture, the font, the music and the sounds are chosen there, in DiscWright's own window.</div>";

    if (arranging.unsaved) {
        html += "<div class=\"edNote\" style=\"color: #FF8A7A\">" + arranging.unsaved + "</div>";
    }

    el("edTools").innerHTML = inGroups(html);
}

// What each small button is called in the tools.
function edIconWords(name) {
    return name === "sound" ? "Sound" : name === "check" ? "Check the disc" : name === "manual" ? "The disc's manual"
        : name === "extras" ? "The disc's extras" : name === "open" ? "Open the disc" : name === "minimise" ? "Minimise" : "Close";
}

// The small buttons this disc will not show, each with why, and the switch
// that brings them back faded, under the row's own choices. Hidden unless it
// is on, so the page and Try it show the same row.
function edTheFadedSaid() {
    var said = [], at, name, on = arranging.showTheOthers === true, shown = 0;

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        name = ICONS_OF_A_MENU[at].name;

        if (!ICONS_OF_A_MENU[at].ofTheWindow) {
            if (edIsFaded(name)) {
                said.push("<b>" + edIconWords(name) + "</b>: " + whyThisDiscHasNoUseFor(DISC, name));
            } else {
                shown++;
            }
        }
    }

    if (said.length === 0) {
        return "";
    }

    return (shown === 0 ? "<div class=\"edNote\">This disc has no small buttons, so its menu shows none.</div>" : "")
        + "<div class=\"edRow\">" + edB("Show the ones this disc has not", "edShowTheOthers(" + !on + ")", on) + "</div>"
        + "<div class=\"edNote\">Not on this disc, so " + (on ? "they are drawn faded, and Try it leaves them out. They are here only for placing the row for a disc that has them" : "they are not drawn here either, and the row is laid out without them, as Try it shows it") + ":<br>" + said.join("<br>") + "</div>";
}

// What a small button's row in the list says beside its name.
function theWayAnIconIsSaid(hasAPicture, onItsOwn, faded) {
    var said = [];

    if (hasAPicture) { said.push("a picture"); }
    if (onItsOwn) { said.push("on its own"); }
    if (faded) { said.push("not on this disc"); }

    return said.join(", ");
}

// Under a row's own choices: each button of it, to choose alone, and the
// pictures of all of them kept as a set.
function edEachIcon(ofTheWindow) {
    var html = "<h3>Each one</h3>", at, icon, tidy = theDesignOf(DISC, true);

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if ((ICONS_OF_A_MENU[at].ofTheWindow === true) === ofTheWindow) {
            icon = tidy.icons ? tidy.icons[ICONS_OF_A_MENU[at].name] : null;
            html += edPartRow("icon." + ICONS_OF_A_MENU[at].name, edIconWords(ICONS_OF_A_MENU[at].name),
                theWayAnIconIsSaid(!!(icon && icon.picture), sitsApart(icon), !ofTheWindow && edIsFaded(ICONS_OF_A_MENU[at].name)));
        }
    }

    html += "<div class=\"edNote\">Press one on the menu again to choose it alone. Drag it and it leaves the others for a place of its own.</div>";
    html += "<div class=\"edRow\">" + edB("Keep the icons as a file...", "edKeepAsAFile('icons')", false, !theIconsAsAFileHoldsThem(tidy.icons, true, false)) + "</div>";

    return html;
}

// One small button's own choices.
function edIconTools(design, which) {
    var tidy = theDesignOf(DISC, true), icon = (tidy.icons ? tidy.icons[which.name] : null) || { picture: "", pictureLit: "", pictureOff: "", size: 0 };
    var name = which.name, html = "<h3>" + edIconWords(name) + "</h3>";

    if (!which.ofTheWindow && edIsFaded(name)) {
        html += "<div class=\"edNote\">Not on this disc. " + whyThisDiscHasNoUseFor(DISC, name) + " It can still be placed and dressed, for a disc that has it"
            + (edIsDrawn(which.id) ? "." : ": tick Show the ones this disc has not, under The small buttons, to see it while you do.") + "</div>";
    }

    html += "<div class=\"edRow\"><label>Picture</label>" + edB(icon.picture ? "Another..." : "Choose...", "edChooseIconPicture('" + name + "', 'picture')")
        + (icon.picture ? edB("Take it off", "edDo(function (d) { var i = edIconOf(d, '" + name + "'); i.picture = ''; i.pictureLit = ''; i.pictureOff = ''; i.size = 0; })") : "") + "</div>";

    if (icon.picture) {
        html += "<div class=\"edNote edFile edFileOf\">" + edFileName(icon.picture) + "</div>";
        html += "<div class=\"edRow\"><label>When lit</label>" + edB(icon.pictureLit ? "Another..." : "Choose...", "edChooseIconPicture('" + name + "', 'pictureLit')")
            + (icon.pictureLit ? edB("Take it off", "edDo(function (d) { edIconOf(d, '" + name + "').pictureLit = ''; })") : "") + "</div>";

        if (icon.pictureLit) {
            html += "<div class=\"edNote edFile edFileOf\">" + edFileName(icon.pictureLit) + "</div>";
        }

        if (name === "sound") {
            html += "<div class=\"edRow\"><label>When off</label>" + edB(icon.pictureOff ? "Another..." : "Choose...", "edChooseIconPicture('sound', 'pictureOff')")
                + (icon.pictureOff ? edB("Take it off", "edDo(function (d) { edIconOf(d, 'sound').pictureOff = ''; })") : "") + "</div>";

            if (icon.pictureOff) {
                html += "<div class=\"edNote edFile edFileOf\">" + edFileName(icon.pictureOff) + "</div>";
            }
        }

        html += edStepRow("Size", "icon.size", icon.size || howBigAnIconComes(which.ofTheWindow === true), 2, "");
        html += "<div class=\"edNote\">The picture is the whole button: square, and see-through wherever the menu should show."
            + (name === "sound" && !icon.pictureOff ? " With no picture for off, the same one is shown fainter." : "") + "</div>";
    } else {
        html += "<div class=\"edNote\">With no picture it is drawn as it always was.</div>";
    }

    if (sitsApart(icon)) {
        html += "<div class=\"edRow\">" + edNumber("Left", "icon.left", icon.left) + edNumber("Top", "icon.top", icon.top) + "</div>";
        html += "<div class=\"edRow\">" + edB("Back with the others", "edIconBackInItsRow('" + name + "')") + "</div>";
    } else {
        html += "<div class=\"edNote\">It sits with the others. Drag it and it gets a place of its own.</div>";
    }

    html += "<div class=\"edRow\">" + edB("As shown", "edIconAsItComes('" + name + "')", false, !(tidy.icons && tidy.icons[which.name])) + "</div>";

    return html;
}

function edPartRow(part, words, note) {
    return "<a class=\"edPart" + (arranging.part === part ? " on" : "") + "\" href=\"#\" onclick=\"edChoose('" + part + "'); return false;\">"
        + (note ? "<span>" + note + "</span>" : "") + words + "</a>";
}

// The line under the menu: what is chosen and where it is.
function edSay(box, lines, others) {
    var part = arranging.part, at, words, sharing;

    // While words are being typed, how to type them, whatever was chosen
    // around them.
    if (arranging.renaming) {
        el("edSays").innerHTML = arranging.renaming.says;
        return;
    }

    if (arranging.note) {
        el("edSays").innerHTML = arranging.note;
        return;
    }

    at = box || (part ? edBoxOfPart(part) : null);
    sharing = edWhatItIsLinedUpWith(lines, others);

    if (part === "heading" && at) {
        words = "<b>The heading</b> &nbsp; " + at.left + ", " + at.top + " &nbsp; " + at.width + " by " + at.height
            + " &nbsp; " + edHeadingSize() + " pixels" + ((DISC.design || {}).headingSize > 0 ? "" : ", as the look says")
            + (sharing ? " &nbsp; &nbsp; <span class=\"edLinedUpWith\">Lined up with " + sharing + ".</span>" : " &nbsp; &nbsp; Ctrl and the wheel: bigger or smaller.");
    } else if (part === "background") {
        words = "<b>The background</b> &nbsp; " + edBackgroundSaid()
            + (DISC.backgroundWhole ? " &nbsp; &nbsp; Ctrl and the wheel zoom it where the pointer is. Drag where no other part is to move it." : "");
    } else if (!part) {
        words = "Click a part of the menu to choose it. Drag to move it, drag a yellow square to stretch it, and the arrow keys move it a pixel at a time.";
    } else if (!at) {
        words = "<b>" + edNameOf(part) + "</b>";
    } else {
        words = "<b>" + edNameOf(part) + "</b> &nbsp; " + at.left + ", " + at.top + " &nbsp; " + at.width + " by " + at.height
            + (part === "list" ? ", room for " + edHowManyItWouldShow(at) : "")
            + (sharing ? " &nbsp; &nbsp; <span class=\"edLinedUpWith\">Lined up with " + sharing + ".</span>"
                : edMoves(part) ? " &nbsp; &nbsp; Alt: no pull to " + (arranging.grid > 0 ? "the grid, to " : "") + "edges or to other parts."
                    + " Shift with an arrow: ten at a time." : "");
    }

    el("edSays").innerHTML = words;
}

function edNameOf(part) {
    return part === "panel" ? "The menu's panel" : part === "buttons" ? "The buttons" : part === "heading" ? "The heading"
        : part === "list" ? "The list" : part === "bar" ? "The list's bar"
        : part === "corner" ? "The small buttons" : part === "windowButtons" ? "Close and minimise" : part === "border" ? "The border"
        : part === "actions" ? edActionsWords() : part === "exit" ? "Exit" : part === "line" ? "The disc's message" : part === "background" ? "The background" : edIconNamed(part) ? edIconWords(edIconNamed(part).name) : "A picture";
}

// ----------------------------------------------------- what the tools do

// A number or a colour typed into one of the boxes.
/*
 * What a box for a number was left holding, as a number, or what the part
 * had before when it is no number at all. Letters typed into "top" used to
 * come to nothing, which the tidying then read as 0, so a slip of the hand
 * threw the panel to the top of the menu.
 */
function aNumberTyped(text, asItWas) {
    return /^ *-?[0-9]{1,6}(\.[0-9]{1,3})? *$/.test(String(text)) ? Number(text) : asItWas;
}

function edTyped(id) {
    var value = el(id).value, parts = id.split("."), at;

    edDo(function (design) {
        var box;

        if (parts[0] === "panel") {
            box = edPanelOf(design);

            if (parts[1] === "colour") {
                box.colour = aColourOrNothing(value) || box.colour;
            } else {
                box[parts[1]] = aNumberTyped(value, box[parts[1]]);
            }
        } else if (parts[0] === "picture") {
            at = Number(arranging.part.substring(7));
            design.pictures[at][parts[1]] = aNumberTyped(value, design.pictures[at][parts[1]]);
        } else if (parts[0] === "buttons") {
            edButtonsOf(design).colour = aColourOrNothing(value) || edButtonsOf(design).colour;
        } else if ((parts[0] === "heading" || parts[0] === "actions" || parts[0] === "exit" || parts[0] === "line" || parts[0] === "list" || parts[0] === "listOfAGame") && design[parts[0]]) {
            design[parts[0]][parts[1]] = aNumberTyped(value, design[parts[0]][parts[1]]);
        } else if (parts[0] === "bar" && design.bar) {
            if (parts[1] === "face" || parts[1] === "track") {
                design.bar[parts[1]] = aColourOrNothing(value) || design.bar[parts[1]];
            } else {
                design.bar[parts[1]] = aNumberTyped(value, design.bar[parts[1]]);
            }
        } else if (parts[0] === "headingSize") {
            design.headingSize = theHeadingSizeOf(aNumberTyped(value, edHeadingSize()));
        } else if (parts[0] === "background") {
            // In hundreds, as the boxes show them.
            box = edBackgroundKept();
            box[parts[1]] = aNumberTyped(value, Math.round(box[parts[1]] * 100)) / 100;
            design.backgroundKept = theBackgroundKeptOf(box);
        } else if (parts[0] === "icon" && edIconNamed(arranging.part)) {
            box = edIconOf(design, edIconNamed(arranging.part).name);
            box[parts[1]] = aNumberTyped(value, box[parts[1]]);
        }

        // Tidied at once, so a number off the stage is put back on it.
        DISC.design = theDesignOf(DISC, true);
    });
}

// A picture turned a quarter one way or the other, from wherever it is.
function edTurnPicture(at, by) {
    edDo(function (design) {
        if (design.pictures[at]) {
            design.pictures[at].turned = (((Number(design.pictures[at].turned) || 0) + by) % 360 + 360) % 360;
        }
    });
}

// A picture flipped across or down, or put back: as it is seen, turned or
// not. A design flips a picture before it turns it, so that Turn right is
// always clockwise, and flipping one already turned is then the same flip
// with the turn the other way round. Without that, a picture turned a
// quarter and flipped across came out upside down instead, seen on the test
// machine.
function edFlipPicture(at, which) {
    edDo(function (design) {
        if (design.pictures[at]) {
            design.pictures[at][which] = design.pictures[at][which] !== true;
            design.pictures[at].turned = aFlipTurnsItBack(design.pictures[at].turned);
        }
    });
}

function edColour(id, colour) {
    edDo(function (design) {
        if (id === "panel.colour") {
            edPanelOf(design).colour = colour;
        } else if (id === "bar.face" || id === "bar.track") {
            edBarOf(design)[id.substring(4)] = colour;
        } else {
            edButtonsOf(design).colour = colour;
        }
    });
}

function edStep(id, by) {
    var parts = id.split(".");

    edDo(function (design) {
        var of = parts[0] === "panel" ? edPanelOf(design)
            : parts[0] === "icon" ? edIconOf(design, edIconNamed(arranging.part).name)
            : edButtonsOf(design);

        // A small button nobody sized starts from the size it comes in.
        if (parts[0] === "icon" && !of.size) {
            of.size = howBigAnIconComes(edIconNamed(arranging.part).ofTheWindow === true);
        }

        of[parts[1]] = Number(of[parts[1]]) + by;
        DISC.design = theDesignOf(DISC, true);
    });
}

function edAlign(what, how) {
    edDo(function (design) {
        if (what === "heading") {
            design.headingAlign = how;
        } else {
            edButtonsOf(design).align = how;
        }
    });
}

function edCornerRuns(column) {
    edDo(function (design) {
        var box = theBoxAround(edCornerButtons()) || { left: 16, top: 16 };

        design.corner = { left: box.left, top: box.top, column: column };
    });
}

function edShow(which) {
    if (which === "chooser") {
        showChooser();
    } else {
        edDrawAGamesScreen();
    }

    wearTheDesign();
    edDrawChosen();
    edDrawTools();

    // And what is said of the part chosen, which may be another size on this
    // screen and is called by what it holds here.
    edSay();
}

// Not asked first: Undo brings the arrangement back, and a box to press
// through is one more thing between somebody and what they asked for.
function edStartAgain() {
    edDo(function () { DISC.design = { pictures: [] }; });
    edChoose("");
}

// The menu itself, opened beside this window, as a disc would open it:
// its real size, its real frame or none, and the shape of its border.
function edTryIt() {
    edSave();

    try {
        new ActiveXObject("WScript.Shell").Run("mshta.exe \"" + onTheDisc(theDisc(), "AUTORUN/menu.hta") + "\"", 1, false);
    } catch (cannotOpen) {
        alert("The menu would not open: " + cannotOpen.message);
    }
}

// ------------------------------------------- the background, zoomed and moved

// The page frames the background live, from the whole picture the app wrote
// beside it, and saves the framing beside the design for the app to keep: the
// one setting Artwork, music and extras shows too. Asked for by the owner on
// 11 December 2026, Ctrl and the wheel first: see TheBackgroundWhole.

// How many times bigger one notch of the wheel zooms.
var A_NOTCH_ZOOMS = 1.1;

// Whether this menu has a background picture at all: one given whole to be
// framed, or one that is fitted some other way and cannot be.
function edHasABackground() {
    var stage = el("stage");

    return !!DISC.backgroundWhole || !!(stage && stage.currentStyle && String(stage.currentStyle.backgroundImage).indexOf("url(") >= 0);
}

// How it is framed now, tidied: as arranged, or as it was framed when the
// page was opened.
function edBackgroundKept() {
    var whole = DISC.backgroundWhole;

    return theBackgroundKeptOf(theDesign().backgroundKept)
        || (whole ? aFraming(whole.across, whole.down, whole.zoom) : null)
        || aFraming(0.5, 0.5, 1);
}

// A whole number of hundreds, as the boxes and the words show it.
function inHundreds(fraction) {
    return Math.round(fraction * 100);
}

// What the row in Its parts says beside it.
function edBackgroundNote() {
    var kept;

    if (!DISC.backgroundWhole) {
        return "not filled";
    }

    kept = edBackgroundKept();

    return Math.abs(kept.zoom - 1) < 0.005 && Math.abs(kept.across - 0.5) < 0.005 && Math.abs(kept.down - 0.5) < 0.005
        ? "as shown" : inHundreds(kept.zoom) + "%";
}

// The framing in words, under the menu.
function edBackgroundSaid() {
    var kept = edBackgroundKept();

    return DISC.backgroundWhole
        ? "zoomed " + inHundreds(kept.zoom) + "%, " + inHundreds(kept.across) + "% across, " + inHundreds(kept.down) + "% down"
        : "fitted some other way than filling the menu";
}

// The background zoomed by so much, keeping the point of it under (x, y)
// where it is, as a photograph zooms under the pointer. Stops at the zoom
// that just covers the menu and at THE_MOST_ZOOM, and never shows past an
// edge of the picture.
function theBackgroundZoomedAt(whole, kept, by, x, y) {
    var now = whereTheBackgroundSits(whole, kept), tidy = theBackgroundKeptOf(kept) || aFraming(0.5, 0.5, 1);
    var u = (x - now.left) / now.width, v = (y - now.top) / now.height;
    var zoom = aFractionWithin(tidy.zoom * by, 1, THE_MOST_ZOOM, tidy.zoom);
    var width = whole.width * zoom, height = whole.height * zoom;

    return aFraming(
        width - STAGE_WIDE > 0.5 ? -(x - u * width) / (width - STAGE_WIDE) : 0.5,
        height - STAGE_HIGH > 0.5 ? -(y - v * height) / (height - STAGE_HIGH) : 0.5,
        zoom);
}

// The background moved by (dx, dy) on the menu, from how it was framed when
// it was taken hold of. A picture no bigger than the menu that way has
// nowhere to go and stays in the middle.
function theBackgroundDragged(whole, kept, dx, dy) {
    var was = whereTheBackgroundSits(whole, kept), tidy = theBackgroundKeptOf(kept) || aFraming(0.5, 0.5, 1);

    return aFraming(
        was.width - STAGE_WIDE > 0.5 ? -(was.left + dx) / (was.width - STAGE_WIDE) : 0.5,
        was.height - STAGE_HIGH > 0.5 ? -(was.top + dy) / (was.height - STAGE_HIGH) : 0.5,
        tidy.zoom);
}

// Ctrl and the wheel: the background zoomed where the pointer is, and chosen.
// Anything else the wheel does is the page's own, the tools scrolling. The
// page's own size is Drawn at, in the tools, so Ctrl and the wheel are not
// that.
function edWheel() {
    var e = window.event, at, notches;

    if (!e.ctrlKey) {
        return true;
    }

    e.returnValue = false;
    notches = (e.wheelDelta || 0) / 120;

    // Over the heading, or with the heading chosen, the heading: bigger or
    // smaller a pixel a notch. Chosen counts because a heading made smaller
    // slips out from under the pointer, and the next notch would otherwise
    // zoom the background behind it. Anywhere else, the background.
    if (arranging.part === "heading" || edIsOverTheHeading(edPoint())) {
        if (arranging.part !== "heading") {
            edChoose("heading");
        }

        edSizeTheHeading(notches);
        return false;
    }

    if (!DISC.backgroundWhole) {
        if (edHasABackground()) {
            edChoose("background");
        }

        return false;
    }

    at = edPoint();

    if (notches === 0) {
        return false;
    }

    if (arranging.part !== "background") {
        edChoose("background");
    }

    edDo(function (design) {
        design.backgroundKept = theBackgroundZoomedAt(DISC.backgroundWhole, edBackgroundKept(), Math.pow(A_NOTCH_ZOOMS, notches), at.x, at.y);
    });

    return false;
}

// The tools when the background is chosen.
function edBackgroundTools() {
    var whole = DISC.backgroundWhole, kept, html = "<h3>The background</h3>";

    if (!whole) {
        return html + "<div class=\"edNote\">It can be zoomed and moved here when it fills the menu: choose Fill for the background in Artwork, music and extras.</div>";
    }

    kept = edBackgroundKept();

    html += "<div class=\"edRow\">" + edNumber("Zoom %", "background.zoom", inHundreds(kept.zoom))
        + edB("&#8211;", "edZoomTheBackground(-1)", false, kept.zoom <= 1.0001) + edB("+", "edZoomTheBackground(1)", false, kept.zoom >= THE_MOST_ZOOM - 0.0001) + "</div>";
    html += "<div class=\"edRow\">" + edNumber("Across %", "background.across", inHundreds(kept.across))
        + edNumber("Down %", "background.down", inHundreds(kept.down)) + "</div>";
    html += "<div class=\"edRow\">" + edB("Centre", "edDo(function (d) { d.backgroundKept = aFraming(0.5, 0.5, edBackgroundKept().zoom); })")
        + edB("Not zoomed", "edDo(function (d) { d.backgroundKept = aFraming(0.5, 0.5, 1); })") + "</div>";
    html += "<div class=\"edNote\">Ctrl and the wheel zoom it where the pointer is, and dragging where no other part is moves it. 100% just covers the menu."
        + " The same as the background's zoom in Artwork, music and extras: changed here, changed there.</div>";
    html += "<div class=\"edNote\">" + (kept.zoom > whole.softPast + 0.0001
        ? "Past " + inHundreds(whole.softPast) + "% the menu is bigger than the picture has pixels for, so it softens."
        : "Sharp up to " + inHundreds(Math.min(whole.softPast, THE_MOST_ZOOM)) + "%: past that the picture has no more pixels to give.") + "</div>";

    if (DISC.backgroundWhole.moves) {
        html += "<div class=\"edNote\">It moves, so while arranging it is drawn from smaller pictures, and may look softer here than it will on the disc.</div>";
    }

    return html;
}

// The size the heading is drawn at now: its own, or the look's.
function edHeadingSize() {
    var design = DISC.design || {};

    return design.headingSize > 0 ? design.headingSize : edTheLooksHeadingSize();
}

function edTheLooksHeadingSize() {
    return Number(DISC.theLooksHeadingSize) > 0 ? Number(DISC.theLooksHeadingSize) : 15;
}

// The heading a pixel bigger or smaller for each notch, from the size it is
// drawn at, so the first notch from the look's size starts from that.
function edSizeTheHeading(notches) {
    if (!notches) {
        return;
    }

    edDo(function (design) {
        design.headingSize = theHeadingSizeOf(Math.round(edHeadingSize() + notches));
    });
}

// Whether a point of the menu is on the heading's words.
function edIsOverTheHeading(at) {
    var box = edBoxOfPart("heading");

    return !!box && at.x >= box.left && at.x <= box.left + box.width && at.y >= box.top && at.y <= box.top + box.height;
}

// The zoom a notch in or out from the tools, about the middle of the menu.
function edZoomTheBackground(notches) {
    edDo(function (design) {
        design.backgroundKept = theBackgroundZoomedAt(DISC.backgroundWhole, edBackgroundKept(), Math.pow(A_NOTCH_ZOOMS, notches), STAGE_WIDE / 2, STAGE_HIGH / 2);
    });
}
