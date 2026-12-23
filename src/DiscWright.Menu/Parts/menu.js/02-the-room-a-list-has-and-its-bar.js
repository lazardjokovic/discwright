// How tall the list of games may be on the screen that picks one, in pixels.
//
// The panel is 480 high and never scrolls, and each game takes 47 of it, so
// a disc of more than seven games used to lose the rest off the bottom with
// no way to reach them. xniwo found it on 2.0.1, discwright#98, together
// with the screen having no Exit at all. The list now gets whatever is left
// above the Exit button, and scrolls when the games need more than that.
// Never less than one game's worth, so a heading that wraps over three lines
// still leaves something to pick.
function chooserListRoom(panelHeight, bottomPadding, listTop, belowTheList) {
    var room = panelHeight - bottomPadding - listTop - belowTheList;

    return room < 47 ? 47 : room;
}

// The room a list has when a design gave it a box of its own: the box's
// height, less what stands over the list inside it, which is "Pick a game"
// on the main menu and Install or Play on a game's screen. Never less than
// one button and the gap under it, as chooserListRoom never is: a box too
// short for what stands over the list still shows one thing to press.
//
// The owner, 7 December 2026: "can pick a game menu be resized?" Until then
// the only room a list had was what the panel left it.
function theRoomOfAListApart(high, above) {
    var room = high - above;

    return room < 47 ? 47 : room;
}

// The room a line of words under a list takes from it: its own height and
// the gap under the last button, less the four pixels the line is drawn up
// into that gap. None when it says nothing, and so has no height.
function theRoomALineUnderAListTakes(high, gap) {
    return high > 0 ? high + gap - 4 : 0;
}

// How tall a list cut short is: as many whole buttons as the room holds, and
// one at least, without the gap under the last of them. button is the height
// of one, gap the space under each.
//
// The room left is any number of pixels, and a list of that height ended in
// the middle of a button: on a design with a short panel, a manual and
// extras, the second game showed the top half of its name straight above
// Manual, which reads as a fault (the owner, 7 December 2026). The list's
// scrollbar says there is more.
function aListOfWholeButtons(room, button, gap) {
    var whole = Math.floor((room + gap) / (button + gap));

    return (whole < 1 ? 1 : whole) * (button + gap) - gap;
}

// How many pixels of the empty space under the panel's last button a list
// cut short takes, of the most it may: what one more whole button is short
// by, or nothing when that space cannot buy one.
//
// The same design showed one game of three, sixteen pixels short of a
// second, above twenty-eight pixels of nothing. A list of one button hides
// that there is a list at all.
function whatTheFootLends(room, button, gap, most) {
    var has = Math.floor((room + gap) / (button + gap));
    var could = Math.floor((room + most + gap) / (button + gap));

    if (most <= 0 || could <= has || could < 1) {
        return 0;
    }

    return could * (button + gap) - gap - room;
}

// What the foot of the panel still has to lend a list: the most it may, less
// whatever the list already took of it by being given one game's worth where
// there was room for less. room is what the list was given, real what there
// was. Lent twice, the last button under the list left the panel.
function theFootHasToLend(room, real, most) {
    var left = most - (room > real ? room - real : 0);

    return left < 0 ? 0 : left;
}

// Whether a list cut to whole buttons still holds a button it does not show.
// holds is what the browser says the list's buttons take, which counts the
// gap under the last of them; shows is the height the list was given.
//
// Seen on 7 December 2026 in the scroll design with three games: the room
// was eight short of the three, the foot of the panel lent the eight, and
// all three showed whole, yet the list had a scrollbar, because the gap
// under the third was still there to be scrolled to. A bar that moves eight
// pixels and uncovers nothing says there is more when there is not.
function aListHasMoreToShow(holds, shows, gap) {
    return holds - gap > shows;
}

// Where a turn of the wheel leaves a list: one whole button further on for
// each notch, notches being positive towards the end. at is how far the list
// is scrolled, step how far one button is from the next, gap included, and
// most how far it can be scrolled. The last stop is the end, which is a gap
// past a whole button, so it is gone to from the button before it rather
// than reached by a step of a few pixels that uncovers nothing.
//
// The wheel moved a list by what Windows gives a notch, about two thirds of a
// button, and left two halves of buttons where one whole stood: measured on
// 11 December 2026 on The Witcher's menu with nine games, 12 and then 24
// pixels a notch over a list that shows one button of 40.
function whereTheWheelLeavesAList(at, step, most, notches) {
    var row, to, i;

    if (step <= 0 || most <= 0) {
        return 0;
    }

    to = at;

    for (i = 0; i < Math.abs(notches); i++) {
        row = Math.round(to / step);
        to = (notches > 0 ? row + 1 : row - 1) * step;

        if (notches > 0 && to > most - step / 2) {
            to = most;
        }

        if (to < 0) {
            to = 0;
        }

        if (to > most) {
            to = most;
        }
    }

    return to;
}

// Which arrow of a list's scrollbar a press at x, y is on: 1 for the one at
// its foot, -1 for the one at its head, 0 for anywhere else, the thumb and
// the track included. box is the list's on the page and barWide how wide
// its bar is, which is also how tall each arrow is.
//
// Asked because nothing else says. On the test machine on 13 December 2026
// the list's componentFromPoint answered "outside" for every point of its
// bar, so a press there is placed by where it is. A list with no bar has
// no arrows.
function whichArrowIsPressed(x, y, box, barWide) {
    if (!box || barWide <= 0 || x < box.right - barWide || x >= box.right || y < box.top || y >= box.bottom) {
        return 0;
    }

    return y < box.top + barWide ? -1 : y >= box.bottom - barWide ? 1 : 0;
}

// How long after a step of an arrow the next is still taken as the same
// press held. Windows repeats a held arrow sooner than this, and the list
// never hears the press let go: on the test machine no mouseup came from a
// press on its bar. So a press is over once its steps stop coming.
var AN_ARROW_IS_HELD_FOR = 800;

// How wide a list's scrollbar is in an HTA, when it cannot be measured.
var A_LISTS_BAR_IS = 17;

// The room a panel keeps either side of its buttons.
var BESIDE_THE_BUTTONS = 22;

// Where a list's scrollbar stands when the list is cut short: beside its
// buttons, in the room the panel keeps to their right, and not inside the
// list. reach is how far the list is let out to the right to hold it, and
// gap what is left between the buttons and the bar.
//
// Inside the list the bar took its 17 pixels off every button in it, so on a
// disc of nine games the games were 17 narrower than Manual, Extras and Exit
// straight under them, and the right edges of one column did not line up.
// The owner, 7 December 2026: "maybe users will want all button to be the
// same size and scroolbar near it".
//
// bar is what the bar takes, measured on the page, because the gap is what
// is left of the room once it has stood there: a bar taken for 17 that is
// really 18, as one can be on a screen that enlarges everything, would
// leave the games a pixel narrower than Exit again. Not measured, it is 17.
//
// A list that shows all it holds has no bar and reaches nowhere. And with
// less room beside the buttons than a bar is wide, which no panel has today,
// the bar stays where it always was rather than run off the panel.
function whereAListsBarStands(scrolls, beside, bar) {
    var wide = bar > 0 ? bar : A_LISTS_BAR_IS;

    if (!scrolls || !(beside >= wide)) {
        return { reach: 0, gap: 0 };
    }

    return { reach: beside, gap: beside - wide };
}

// The height of the box the line under the screen scrolls in, for the room
// left: as much of it as holds whole lines, and two lines at least. above is
// the space before the first line, line the height of one.
//
// The room left is any number of pixels, and a box of that height cut its
// last line through the middle: found measuring every look of the menu in
// the real mshta on 24 November 2026, a long heading at Largest in Courier
// New leaving the disc check's sentence half a line short.
function aBoxOfWholeLines(room, above, line) {
    var lines = Math.floor((room - above) / line);

    return above + (lines < 2 ? 2 : lines) * line;
}

// What stands over the first of those lines: the line's own gap, and the bar
// while it shows, as high as it was made, with 18 over it under the buttons
// and 12 under it in the line's own place. Counted without the bar, a panel made for
// two buttons cut "Installing Hollow Knight. 60%." through the middle for as
// long as a set installed: filmed on 23 December 2026.
function whatStandsOverTheLine(inItsPlace, barHigh) {
    if (inItsPlace) {
        return barHigh ? barHigh + 12 : 0;
    }

    return barHigh ? 18 + barHigh + 18 : 18;
}

