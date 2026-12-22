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

// The two gaps of a box halfway between the nearest thing either side of it,
// each a line from that thing to the box, through the box's middle the
// other way. Each says it is a gap and which two it is between, by where
// they are in others, -1 for the stage's edge. A rounded pixel either way
// counts as halfway, since a box pulled there lands on a whole one.
function theGapsMatched(found, across, start, size, from, runs, stageSize, others) {
    var near = theNearestEitherSide(start, size, from, runs, stageSize, others, across);
    var first = start - near.before.edge, second = near.after.edge - (start + size), middle = from + runs / 2;
    var between = [near.before.part, near.after.part];

    if ((near.before.part < 0 && near.after.part < 0) || first <= 0 || second <= 0 || Math.abs(first - second) > 1) {
        return;
    }

    found.push(aGap(across, middle, near.before.edge, start, near.before.part, between));
    found.push(aGap(across, middle, start + size, near.after.edge, near.after.part, between));
}

function aGap(across, middle, from, to, part, between) {
    var gap = across ? { down: middle } : { across: middle };

    gap.from = from;
    gap.to = to;
    gap.stage = false;
    gap.parts = part < 0 ? [] : [part];
    gap.gap = true;
    gap.between = between;
    return gap;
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
//
// A box that was moved is also shown halfway between two things, when it
// is: see theGapsMatched. Those come last, and have gap set.
function whatLinesUp(box, others, sides) {
    var found = [];

    theLinesShared(found, true, box.left, box.width, box.top, box.height, STAGE_WIDE, STAGE_HIGH, others,
        sides ? [!!sides.left, false, !!sides.right] : [true, true, true]);
    theLinesShared(found, false, box.top, box.height, box.left, box.width, STAGE_HIGH, STAGE_WIDE, others,
        sides ? [!!sides.top, false, !!sides.bottom] : [true, true, true]);

    if (!sides) {
        theGapsMatched(found, true, box.left, box.width, box.top, box.height, STAGE_WIDE, others);
        theGapsMatched(found, false, box.top, box.height, box.left, box.width, STAGE_HIGH, others);
    }

    return found;
}

