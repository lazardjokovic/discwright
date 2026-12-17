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

