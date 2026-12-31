
// ------------------------- the buttons of every screen starting at one height
//
// A heading takes the lines its words need, and the buttons stood right under
// it: a game with a long name had its Install lower than the next game's, and
// the list of games stood somewhere else again. ShaMana999, discussion 352,
// 30 December 2026: "If the game title or menu header is multiple rows they
// push the buttons down, or up respectively, when the headers are just one
// row." So every screen leaves the room the tallest of them needs.

// How much lower a screen's buttons go to stand where the lowest of them all
// do. own is where this screen's would start, all where each screen's would.
function howMuchLowerTheButtonsGo(own, all) {
    var most = own, at;

    for (at = 0; at < all.length; at++) {
        if (all[at] > most) {
            most = all[at];
        }
    }

    return most - own;
}

// The fewest buttons a list that scrolls still shows once it is lowered.
var BUTTONS_A_LOWERED_LIST_SHOWS = 3;

// Whether they may go that much lower. The buttons that can be seen come
// first: a list that shows whole stays whole, and one that scrolls anyway
// keeps showing a few. Where there is no room for that, the screen is as it
// was before. room is what the list has, holds what its buttons take, step
// how far one button is from the next, and kept the room for a button that may
// come later.
function theButtonsMayGoLower(lower, room, holds, step, kept) {
    if (!(lower > 0)) {
        return false;
    }

    return holds <= room - kept - lower || (holds > room && room - kept - lower >= BUTTONS_A_LOWERED_LIST_SHOWS * step);
}
