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

// Where a picture fills the whole stage in its own shape, from its middle.
// What is over hangs off two sides.
function aPictureCovering(wide, high) {
    var by = Math.max(STAGE_WIDE / wide, STAGE_HIGH / high);
    var width = Math.min(A_PICTURE_AT_MOST * STAGE_WIDE, Math.max(STAGE_WIDE, Math.round(wide * by)));
    var height = Math.min(A_PICTURE_AT_MOST * STAGE_HIGH, Math.max(STAGE_HIGH, Math.round(high * by)));

    return { left: Math.round((STAGE_WIDE - width) / 2), top: Math.round((STAGE_HIGH - height) / 2), width: width, height: height };
}

// A picture's own size brought down to fit the stage with room about it,
// keeping its shape, and never brought up.
function aPictureBroughtToFit(wide, high) {
    var most = Math.min(1, (STAGE_WIDE - 40) / wide, (STAGE_HIGH - 40) / high);

    return { width: Math.max(8, Math.round(wide * most)), height: Math.max(8, Math.round(high * most)) };
}

