// The whole arrangement on the other side of the menu, in one press: "Put the
// list on the left". The window has a tick for it, which does nothing once a
// panel has been arranged, and moving eight parts by hand to match was the
// only other way.
//
// Everything goes, not the list alone. A list is on the right because the
// picture has its logo on the left, and a list put on the left by itself
// would land on whatever stands there.

// The box the list is seen in: the panel, whether it was given a box of its
// own on it or not, and its own anywhere else.
function theBoxTheListIsIn(places, look, wide) {
    var panel = whereThePanelSits(places, look, wide);

    return places.list && !ridesOnThePanel(panel, places.list) ? places.list : panel;
}

// Which side the list is on, "left" or "right", or nothing for one in the
// middle, which has no other side to go to.
function theSideOf(box) {
    var off = box.left + box.width / 2 - STAGE_WIDE / 2;

    return Math.abs(off) <= STAGE_WIDE / 20 ? "" : off < 0 ? "left" : "right";
}

function theOtherSideOf(box) {
    return STAGE_WIDE - box.left - box.width;
}

// Whether a part is carried by the panel when the panel changes sides. What
// is drawn on a panel stays where it is on it, so nothing inside one is
// turned about: a list's bar stays to the right of its list. A picture wider
// than the panel is round it or behind it and goes by itself.
function ridesOnThePanel(panel, box) {
    var middle = box.left + box.width / 2, from = box.top + (box.height || 0) / 2;

    return box.width <= panel.width && middle >= panel.left && middle <= panel.left + panel.width
        && from >= panel.top && from <= panel.top + panel.height;
}

// Every part of one screen that has a place, as { name, box, its }: where it
// is, and the thing its left is kept in. as says what only the page knows:
// see edAsItIsDrawn. Close and Minimise are left out. They stay in the
// corner everybody looks for them in.
function thePartsWithAPlace(places, pictures, design, as) {
    var parts = [], at, icon, wears, wide;

    function there(name, its, width, height) {
        if (its) {
            parts.push({ name: name, its: its, box: { left: its.left, top: its.top, width: width, height: height } });
        }
    }

    there("panel", places.panel, places.panel.width, places.panel.height);
    there("heading", places.heading, places.heading && places.heading.width, 0);
    there("list", places.list, places.list && places.list.width, places.list && places.list.height);
    there("list", places.listOfAGame, places.listOfAGame && places.listOfAGame.width, places.listOfAGame && places.listOfAGame.height);
    there("bar", places.bar, places.bar && places.bar.width, places.bar && places.bar.height);
    there("exit", places.exit, places.exit && places.exit.width, 0);
    there("line", places.line, places.line && places.line.width, 0);

    if (places.actions) {
        wide = places.actions.width;
        there("actions", places.actions, places.actions.row ? as.inARow * (wide + theGapUnderAButton(design)) - theGapUnderAButton(design) : wide, 0);
    }

    if (places.corner) {
        there("corner", places.corner, places.corner.column ? 30 : 36 * as.small - 6, places.corner.column ? 36 * as.small - 6 : 30);
    }

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        icon = places.icons ? places.icons[ICONS_OF_A_MENU[at].name] : null;

        if (sitsApart(icon) && !ICONS_OF_A_MENU[at].ofTheWindow) {
            wears = design.icons ? design.icons[ICONS_OF_A_MENU[at].name] : null;
            wide = (wears && wears.size) || howBigAnIconComes(false);
            there("icon." + ICONS_OF_A_MENU[at].name, icon, wide, wide);
        }
    }

    for (at = 0; at < pictures.length; at++) {
        there("picture" + at, pictures[at], pictures[at].width, pictures[at].height);
    }

    return parts;
}

// The numbers of the parts that go together with this one, itself among them:
// its group, or a list with the bar beside it, or itself alone.
function whatGoesWith(parts, at, groups, thereIsABar) {
    var names = theGroupOf(groups, parts[at].name), all = [], each;

    if (names.length === 0 && thereIsABar && (parts[at].name === "bar" || parts[at].name === "list")) {
        names = ["bar", "list"];
    }

    if (names.length === 0) {
        return [at];
    }

    for (each = 0; each < parts.length; each++) {
        if (isAmong(names, parts[each].name)) {
            all.push(each);
        }
    }

    return all;
}

// One screen's parts put on the other side. Parts grouped stay as they are to
// one another, and go with the panel when any of them does. One that would be
// carried off the menu that way goes by itself instead: a logo on the left
// grouped with a panel on the right has nowhere to be left of it.
function thisScreenOnTheOtherSide(places, pictures, design, as) {
    var parts = thePartsWithAPlace(places, pictures, design, as), at, each, those, boxes, box, together, by, panel, carried;

    panel = parts[0].box;
    carried = theOtherSideOf(panel) - panel.left;

    for (at = 0; at < parts.length; at++) {
        those = whatGoesWith(parts, at, design.groups, !!places.bar);
        boxes = [];
        together = false;

        for (each = 0; each < those.length; each++) {
            boxes.push(parts[those[each]].box);

            // A bar follows its list, and never takes the list along with it.
            together = together || ((parts[those[each]].name !== "bar" || !places.list) && ridesOnThePanel(panel, parts[those[each]].box));
        }

        box = parts[at].box;
        by = theBoxAround(boxes);
        by = together ? carried : theOtherSideOf(by) - by.left;

        if (box.left >= 0 && box.left + box.width <= STAGE_WIDE && (box.left + by < 0 || box.left + by + box.width > STAGE_WIDE)) {
            by = theOtherSideOf(box) - box.left;
        }

        parts[at].its.left += by;
    }
}

// Where the row of small buttons is when nobody has put it anywhere, on a
// menu with its list on that side.
function whereTheRowComes(look, side, small) {
    return whereACornerButtonGoes({ listOn: side, corner: look ? look.corner : "", frame: look ? look.frame : undefined }, 0, small, null);
}

// The row of small buttons beside a list now on that side: where it comes,
// when nobody had moved it, and out of the way of Close and Minimise.
function theRowOnTheOtherSide(places, as, side) {
    var comes = whereTheRowComes(as.look, side, as.small), row = places.corner, wide;

    if (!row) {
        row = { left: comes.left, top: comes.top, column: false };
    } else if (as.close) {
        wide = row.column ? 30 : 36 * as.small - 6;

        if (row.left < as.close.left + as.close.width && row.left + wide > as.close.left
            && row.top < as.close.top + as.close.height && row.top + 30 > as.close.top) {
            row.left = Math.max(0, as.close.left - 16 - wide);
        }
    }

    // As the window has it already, so there is nothing to say of it.
    comes = whereTheRowComes(as.look, listIsOnTheLeft(as.look) ? "left" : "right", as.small);
    places.corner = !row.column && row.left === comes.left && row.top === comes.top ? null : row;
}

// A panel that fades to the right fades to the left on the other side.
function theSideAFadeGoesTo(side) {
    return side === "left" ? "right" : side === "right" ? "left" : side;
}

// The design with everything on the other side, every screen that has
// places of its own. The pictures are the whole menu's and go by the screen
// in sight. With one game's own layout in front it is that screen alone, and
// the pictures stay, being every screen's.
function theMenuOnTheOtherSide(design, as) {
    var screens = [design], alone = !!design.oneGameInFront, at, places, panel, side, row, was;

    if (!alone && theScreensArePlacedApart(design)) {
        screens.push(design.onAGame);
    }

    // And every game's laid out on its own.
    if (!alone) {
        screens = screens.concat(design.ofGames || []);
    }

    for (at = 0; at < screens.length; at++) {
        places = screens[at];
        side = theSideOf(theBoxTheListIsIn(places, as.look, as.panelWide));

        if (side === "") {
            continue;
        }

        if (!places.panel) {
            panel = whereThePanelSits(places, as.look, as.panelWide);
            panel.colour = "#060E11";
            panel.opacity = 58;
            places.panel = panel;
        }

        places.panel.fadeTo = theSideAFadeGoesTo(places.panel.fadeTo);

        // A row standing where it comes beside a list on this side was put
        // there by this button, and is one nobody has touched.
        was = whereTheRowComes(as.look, side, as.small);
        row = places.corner;
        as.inARow = at === 0 ? as.inFront : as.below ? as.below(places) : as.behind;
        side = side === "left" ? "right" : "left";

        if (row && !row.column && row.left === was.left && row.top === was.top) {
            places.corner = null;
        }

        thisScreenOnTheOtherSide(places, at === 0 && !alone ? design.pictures : [], design, as);
        theRowOnTheOtherSide(places, as, side);
    }

    return design;
}
