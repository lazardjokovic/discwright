// ------------------------------------- where the two columns are, as rules
//
// The columns stand at the two edges of the window, and on a big screen that
// is far from the menu between them. xniwo, discwright#98, 25 December 2026:
// "being able to float the columns completely and move them wherever you want
// within the editor, as being able to have them closer to the image would
// help to avoid having to look so far left and right". So each has a title
// to drag it by. Where one was put is kept with the grid, and one that was
// never moved is where it always was.
//
// A place is null for a column at its own edge, or how far down it is and
// either how far across, or which side of the menu it is up against: "left"
// or "right". One put up against the menu stays there at every zoom, since
// the menu's edge is what moved.

// The title over a column, and how near an edge is near enough to go to it,
// in the tools' own pixels. At least this much of a column is left in sight.
// Up against the menu it is this far from it, in the window's pixels, so that
// the yellow squares on the menu's edge are not under it.
var ED_HEAD_HIGH = 26;
var ED_NEAR_AN_EDGE = 14;
var ED_LEAST_OF_A_COLUMN = 150;
var ED_OFF_THE_MENU = 14;
var ED_THE_FAR_EDGE = 99999;

// What a place is kept as, and read back from: "parts=right,60". One word,
// so a DiscWright that never heard of it reads the rest and leaves it.
function aPlaceInWords(which, place) {
    return place ? " " + which + "=" + (place.beside || String(place.left)) + "," + String(place.top) : "";
}

function thePlaceIn(word, which) {
    var said = new RegExp("^" + which + "=(left|right|\\d{1,5}),(\\d{1,5})$").exec(word);

    if (!said) {
        return null;
    }

    return said[1] === "left" || said[1] === "right" ? { beside: said[1], left: 0, top: Number(said[2]) } : { beside: "", left: Number(said[1]), top: Number(said[2]) };
}

// How far across a column is when it is up against that side of the menu, or
// null for one that is up against neither.
function whereBesideTheMenu(side, desk) {
    return side === "left" ? desk.stageLeft - ED_OFF_THE_MENU - ED_TOOLS_WIDE * desk.tools
        : side === "right" ? desk.stageLeft + desk.stageWide + ED_OFF_THE_MENU
        : null;
}

// Where a column is drawn: at its own edge and as tall as there is room for,
// or where it was put, no taller than what is in it and never out of the
// window, whatever size that has become since. Whichever of the two stands at
// the right edge leaves the zoom at its foot in sight. One folded is as tall
// as its title, and may stand as low as that has room.
function whereAColumnIs(which, place, desk, foot, folded) {
    var wide = ED_TOOLS_WIDE * desk.tools, title = ED_HEAD_HIGH * desk.tools, left, top, under;

    if (!place) {
        return { left: which === "parts" ? 0 : desk.toolsLeft, top: desk.toolsTop, high: folded ? title : desk.high - desk.toolsTop - (which === "parts" ? 0 : foot), moved: false };
    }

    left = whereBesideTheMenu(place.beside, desk);
    left = Math.max(0, Math.min(left === null ? place.left : left, desk.wide - wide));
    under = left + wide > desk.toolsLeft ? foot : 0;
    top = Math.max(desk.toolsTop, Math.min(place.top, desk.high - under - (folded ? title : ED_LEAST_OF_A_COLUMN * desk.tools)));

    return { left: left, top: top, high: folded ? title : desk.high - under - top, moved: true };
}

// The place a column dragged to here is given. Near its own edge it is back
// where it comes, near a side of the menu it is up against it, and near the
// menu's top or the strip it is level with that. The other column pulls it
// too, given where that is drawn: against either side of it, over or under
// it in one line, and level with its top. And so does the far edge of the
// window. xniwo, discwright#98, 28 December 2026.
function whereAColumnGoes(which, left, top, desk, other, folded) {
    var least = (folded ? ED_HEAD_HIGH : ED_LEAST_OF_A_COLUMN) * desk.tools, wide = ED_TOOLS_WIDE * desk.tools, near = ED_NEAR_AN_EDGE * desk.tools, home = which === "parts" ? 0 : desk.toolsLeft, beside = "", places;

    function isNear(one, other) {
        return Math.abs(one - other) <= near;
    }

    // The nearest of these places that is near enough, or where it is.
    function pulledTo(from, places) {
        var at, to = from, off = near;

        for (at = 0; at < places.length; at++) {
            if (Math.abs(places[at] - from) <= off) {
                to = places[at];
                off = Math.abs(places[at] - from);
            }
        }

        return to;
    }

    left = Math.max(0, Math.min(left, desk.wide - wide));
    top = Math.max(desk.toolsTop, Math.min(top, desk.high - least));
    places = [0, desk.toolsLeft, whereBesideTheMenu("left", desk), whereBesideTheMenu("right", desk)];
    left = pulledTo(left, other ? [other.left, other.left - wide, other.left + wide].concat(places) : places);
    left = Math.max(0, Math.min(left, desk.wide - wide));
    top = isNear(top, desk.toolsTop) ? desk.toolsTop
        : pulledTo(top, !other ? [desk.stageTop]
            : Math.abs(left - other.left) < wide ? [desk.stageTop, other.top, other.top + other.high] : [desk.stageTop, other.top]);
    top = Math.max(desk.toolsTop, Math.min(top, desk.high - least));

    if (left === home && top === desk.toolsTop) {
        return null;
    }

    if (left === places[2]) {
        beside = "left";
    } else if (left === places[3]) {
        beside = "right";
    }

    // The far edge is kept as further than any window goes, so that it is
    // still the edge in a window of another size: see whereAColumnIs.
    return { beside: beside, left: beside ? 0 : left === desk.toolsLeft ? ED_THE_FAR_EDGE : Math.round(left), top: Math.round(top) };
}
