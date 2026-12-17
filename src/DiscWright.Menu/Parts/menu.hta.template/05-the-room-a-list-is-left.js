function putTheWindowInTheMiddle() {
    try {
        window.moveTo(
            Math.max(0, Math.floor((screen.availWidth - WINDOW_WIDE) / 2)),
            Math.max(0, Math.floor((screen.availHeight - WINDOW_HIGH) / 2)));
    } catch (cannotMove) {
    }
}

// The room what sits under a list takes from it: its height and the gap
// above it, or none when a design put it in a box of its own somewhere else.
// None either when Exit was put somewhere else and nothing is left under
// the list: the gap alone would be kept for a button that is not there.
//
// As much when they were given a place of their own as when they stand in
// the panel: they took their room with them, and the list grew into it, over
// the place they had (xniwo, 12 December 2026). Nothing in the panel moves
// when a part leaves it: see theRulesOfWhatSitsApart.
function theRoomTakenUnderAList(below) {
    var gap = theGapUnderAButtonHere();

    if (DESIGNED && theActionsSitApart(DESIGN)) {
        return theRoomOfTheButtonsIn(below, gap);
    }

    if (DESIGNED && theExitSitsApart(DESIGN)) {
        return (below.offsetHeight > 0 ? below.offsetHeight + gap : 0) + theRoomOfTheButtonsIn(theExitIn(below), gap);
    }

    return below.offsetHeight + gap;
}

// The room the buttons in this take standing one under another, as in the
// panel, each with the gap under it: however they stand now, in a row or
// apart. One button is the room of itself. Only those that show.
function theRoomOfTheButtonsIn(holds, gap) {
    var room = 0, at, each, buttons = !holds ? [] : holds.className === "btn" ? [holds] : holds.children || [];

    for (at = 0; at < buttons.length; at++) {
        each = buttons[at];

        if (each.className && (" " + each.className + " ").indexOf(" btn ") >= 0 && each.offsetHeight > 0) {
            room += each.offsetHeight + gap;
        }
    }

    return room;
}

// The Exit among the buttons under a list.
function theExitIn(below) {
    return document.getElementById(below.id === "gameBelow" ? "gameExit" : "chooserExit");
}

// The room a list in a box of its own left in the panel: what it would have
// taken there, worked out as for a list in the panel, and kept by the empty
// box where it stood, so the buttons under it stand where they stood. top is
// where the list's box would start in the panel, which is where that empty
// box starts while it has no height.
function theRoomAListLeft(list, below, line, under, panel) {
    var above = list.offsetTop, top = document.getElementById(list.id === "gameList" ? "chooserRoom" : "gameRoom").offsetTop;
    var gap = theGapUnderAButtonHere();
    var room = chooserListRoom(panel, 28, top + above, theRoomTakenUnderAList(below) + line + under);
    var real = panel - 28 - top - above - theRoomTakenUnderAList(below) - line - under;
    var button, lent, holds = list.scrollHeight;

    if (holds <= room) {
        return above + holds + (list.id === "gameList" ? 9 : 0) + line;
    }

    button = (list.firstChild && list.firstChild.offsetHeight) || 38;
    lent = whatTheFootLends(room, button, gap, theFootHasToLend(room, real, 16));

    return above + aListOfWholeButtons(room + lent, button, gap) + gap + line;
}

// The room the line about a game's add-ons takes from their list. None while
// it stands at the head of the buttons under the list, where the page has it
// and where it is counted with them. A design that takes the list or those
// buttons somewhere else puts the line in with the list, see
// whatHoldsTheAddOnNote, and there it is the list that makes room for it.
function theRoomALineWithAListTakes(list) {
    var note = document.getElementById("addOnNote");

    return note && note.parentNode === list.parentNode
        ? theRoomALineUnderAListTakes(note.offsetHeight || 0, theGapUnderAButtonHere()) : 0;
}

// The 9 pixels under a button, unless a design said another gap.
function theGapUnderAButtonHere() {
    return DESIGNED ? theGapUnderAButton(DESIGN) : 9;
}

