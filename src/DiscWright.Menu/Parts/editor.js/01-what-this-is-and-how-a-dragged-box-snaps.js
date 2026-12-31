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
    var parts = withTheirSigns(html).split("<h3>"), out = parts[0], at;

    for (at = 1; at < parts.length; at++) {
        out += "<div class=\"edGroup" + (parts[at].indexOf("Its parts</h3>") === 0 ? " edOfParts" : "") + "\"><h3>" + parts[at] + "</div>";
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

// The nearest thing on either side of a box, along one side of the stage:
// the end of whatever is before it and the start of whatever is after it,
// each { edge, part }, part being where it is among others, or -1 for the
// stage's own edge when nothing is nearer. Only parts beside it count, those
// it overlaps the other way, so that the gap between is one anybody sees.
// start and size are the box along that side, from and runs the other way.
function theNearestEitherSide(start, size, from, runs, stageSize, others, across) {
    var before = { edge: 0, part: -1 }, after = { edge: stageSize, part: -1 }, t, its;

    for (t = 0; others && t < others.length; t++) {
        its = across
            ? { start: others[t].left, size: others[t].width, from: others[t].top, runs: others[t].height }
            : { start: others[t].top, size: others[t].height, from: others[t].left, runs: others[t].width };

        if (its.from >= from + runs || its.from + its.runs <= from) {
            continue;
        }

        if (its.start + its.size <= start && its.start + its.size > before.edge) {
            before = { edge: its.start + its.size, part: t };
        }

        if (its.start >= start + size && its.start < after.edge) {
            after = { edge: its.start, part: t };
        }
    }

    return { before: before, after: after };
}

// One side of a box pulled to halfway between the nearest thing either side
// of it, when it is near enough, so that the gaps both ways are the same.
// Between two of the stage's own edges is its middle, which aSidePulled
// has already tried.
//
// xniwo, discwright#98, 20 December 2026: "More alignment lines eg vertical
// to show when centering between any two horizontal objects ... This could
// also apply for an object and the edge of the screen."
function aSideCentredBetween(start, size, from, runs, stageSize, others, across) {
    var near = theNearestEitherSide(start, size, from, runs, stageSize, others, across);
    var halfway = (near.before.edge + near.after.edge - size) / 2;

    if ((near.before.part < 0 && near.after.part < 0) || halfway <= near.before.edge || Math.abs(halfway - start) > SNAP_WITHIN) {
        return { start: start, line: null };
    }

    return { start: halfway, line: halfway };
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

        if (across.line === null) {
            across = aSideCentredBetween(left, box.width, down.line === null ? top : down.start, box.height, STAGE_WIDE, others, true);
        }

        if (down.line === null) {
            down = aSideCentredBetween(top, box.height, across.line === null ? left : across.start, box.width, STAGE_HIGH, others, false);
        }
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

