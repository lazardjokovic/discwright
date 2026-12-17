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

