// Whether what sits under the list was put in a box of its own.
function theActionsSitApart(design) {
    return !!design && !!design.actions;
}

// Whether Exit was put somewhere of its own, away from the other three.
function theExitSitsApart(design) {
    return !!design && !!design.exit;
}

// Whether the line the disc talks on was put somewhere of its own.
function theLineSitsApart(design) {
    return !!design && !!design.line;
}

// A list's box kept on the stage, with the room its scrollbar stands in
// kept clear to its right.
function aListsBoxTidied(given) {
    var wide = aNumberWithin(given.width, 80, STAGE_WIDE - BESIDE_THE_BUTTONS, 196);
    var high = aNumberWithin(given.height, 38, STAGE_HIGH, 200);

    return {
        left: aNumberWithin(given.left, 0, STAGE_WIDE - BESIDE_THE_BUTTONS - wide, 0),
        top: aNumberWithin(given.top, 0, STAGE_HIGH - high, 0),
        width: wide,
        height: high
    };
}

// The list's box on one of the two screens that have a list, or nothing
// when it is in the panel: the one it was given, unless a game's screen was
// given another.
function theListsBoxOn(design, onAGame) {
    if (!design || !design.list) {
        return null;
    }

    return onAGame && design.listOfAGame ? design.listOfAGame : design.list;
}

// Whether the list was put in a box of its own.
function theListSitsApart(design) {
    return !!design && !!design.list;
}

// Which of the two holds the line about a game's add-ons, "These add to the
// game, so install the game first." In the page it stands at the head of
// the buttons under the list, which is right under the add-ons for as long
// as both are in the panel. A design that took either somewhere else took
// the line away from what it speaks of: off to a corner of the menu with
// Back, as the stone design has had it since the prototype, or left behind
// on the panel when the list went. Both seen on 7 December 2026. So then it
// goes in with the list, under the add-ons, and the list makes room for it:
// see theRoomALineWithAListTakes.
function whatHoldsTheAddOnNote(design) {
    return theListSitsApart(design) || theActionsSitApart(design) ? "gameOwn" : "gameBelow";
}

// The line put where it goes, when it is not there already: last in what
// holds the list, or first among the buttons under it.
function putTheAddOnNoteIn(id) {
    var note = document.getElementById("addOnNote"), holds = document.getElementById(id);

    if (!note || !holds || note.parentNode === holds) {
        return;
    }

    if (id === "gameOwn") {
        holds.appendChild(note);
    } else {
        holds.insertBefore(note, holds.firstChild);
    }
}

// How far inside the panel's top edge its first part starts, as the page's
// padding has it. Where a heading taken out of the panel is drawn from.
var ABOVE_THE_HEADING = 28;

// The rules that take the heading, the list and what sits under the list
// out of the panel, when a design put them somewhere of their own. sits is
// where the panel is: each is placed from its corner, because they stay
// inside it in the page, so a screen that hides takes its own heading and
// its own list with it.
//
// Nothing still in the panel moves when a part leaves it. Taken out, a part
// was lifted out of the panel's flow, and everything under it closed up the
// gap: the list rose into the heading's place, Manual and Extras into the
// list's, and the list grew down over the buttons that left. xniwo, 12
// December 2026: a heading moved down left the list under it, and moved back
// it did not push the list down again. So the heading is drawn where it was
// put but keeps its room in the panel, on every screen as tall as its words
// there are; and the list and the buttons under it keep theirs, which the
// page works out as it fits the screen: see theRoomAListLeft and
// theRoomTakenUnderAList.
function theRulesOfWhatSitsApart(design, sits) {
    var rules = "", it, from;

    // Relative, from where the heading starts in the panel, which is the
    // same on every screen because it comes first.
    if (design && design.heading) {
        it = design.heading;
        rules += "h1 { position: relative; left: " + (it.left - sits.left - BESIDE_THE_BUTTONS) + "px; top: "
            + (it.top - sits.top - ABOVE_THE_HEADING) + "px; width: " + it.width + "px; }\n";
    }

    if (design && design.actions) {
        it = design.actions;
        rules += "#chooserBelow, #gameBelow { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; "
            + (it.row ? "width: " + STAGE_WIDE + "px;" : "width: " + it.width + "px;") + " }\n";

        if (it.row) {
            rules += "#chooserBelow .btn, #gameBelow .btn { float: left; width: " + it.width + "px; margin-right: "
                + theGapUnderAButton(design) + "px; box-sizing: border-box; }\n";
        }
    }

    // The list, on both screens that have one. What holds it is as wide as
    // its buttons: a scrollbar stands outside it, to its right, as it stands
    // outside the buttons of a list in the panel.
    if (design && design.list && !design.listOfAGame) {
        it = design.list;
        rules += "#chooserOwn, #gameOwn { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; width: "
            + it.width + "px; }\n";
    }

    // Each screen's list where that screen has it.
    if (design && design.list && design.listOfAGame) {
        it = design.list;
        rules += "#chooserOwn { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; width: "
            + it.width + "px; }\n";
        it = design.listOfAGame;
        rules += "#gameOwn { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; width: "
            + it.width + "px; }\n";
    }

    // The line the disc talks on, from the panel's corner, which holds it.
    // The gap that kept it off the buttons over it goes: it is where it was
    // put. The bar of a set copying keeps a gap of its own over the words.
    if (design && design.line) {
        it = design.line;
        rules += "#underAll { position: absolute; left: " + (it.left - sits.left) + "px; top: " + (it.top - sits.top) + "px; width: "
            + it.width + "px; }\n#stillWanted { margin-top: 0; }\n#restoreBar { margin: 0 0 12px 0; }\n";
    }

    // Exit is placed from the corner of whatever holds it in the page: the
    // box of the other three when that was taken out of the panel, since a
    // placed box is what its own buttons are measured from, and the panel
    // otherwise. Placed from the panel's corner inside a box that had moved,
    // Exit landed as far from where it was put as the box was from the panel.
    // Two names, so this wins over the rule a row gives every button in it.
    if (design && design.exit) {
        it = design.exit;
        from = design.actions || sits;
        rules += "#chooserBelow #chooserExit, #gameBelow #gameExit { position: absolute; float: none; left: " + (it.left - from.left)
            + "px; top: " + (it.top - from.top) + "px; width: " + it.width + "px; margin: 0; box-sizing: border-box; }\n";
    }

    return rules;
}

// Exit taken off the games' screens, where Back is, when a design asked. Never
// off a disc of one game: its one screen has no Back. ShaMana999, discussion
// 352, 30 December 2026.
function theRulesOfExitOnMainOnly(design, games) {
    return design && design.exitOnMainOnly === true && games > 1 ? "#gameBelow #gameExit { display: none; }\n" : "";
}

// The list of games without Install all at its end, when a design asked.
// xniwo, discwright#98, 30 December 2026.
function theRulesOfNoInstallAll(design) {
    return design && design.noInstallAll === true ? "#installAllRow { display: none; }\n" : "";
}

// One colour laid over another, each let through by so many parts in a
// hundred, as the one colour that looks the same: what a button shows when
// it stands on the panel, the panel's colour coming through its own. Both
// ways the page writes a colour, as theSameColourThrough has them.
function oneColourOverAnother(over, overShare, under, underShare) {
    var top = aColourOrNothing(over) || "#000000", below = aColourOrNothing(under) || "#000000";
    var a = aNumberWithin(overShare, 0, 100, 100) / 100, b = aNumberWithin(underShare, 0, 100, 100) / 100;
    var both = a + b * (1 - a), at, part, hex = "#", parts = [], share;

    if (both <= 0) {
        return { solid: "transparent", clear: "transparent" };
    }

    for (at = 1; at < 7; at += 2) {
        part = Math.round((parseInt(top.substring(at, at + 2), 16) * a + parseInt(below.substring(at, at + 2), 16) * b * (1 - a)) / both);
        parts.push(part);
        hex += (part < 16 ? "0" : "") + part.toString(16).toUpperCase();
    }

    share = Math.round(both * 100);

    if (share >= 100) {
        return { solid: hex, clear: hex };
    }

    return { solid: hex, clear: "rgba(" + parts.join(", ") + ", 0." + (share < 10 ? "0" : "") + share + ")" };
}

// The room a plate keeps around a list: what the panel keeps either side
// of its buttons, so a list's scrollbar, which stands in that room, ends
// where the plate does, as it ends where the panel does.
var AROUND_A_LIST = 22;

// The room a plate keeps around a heading's words.
var AROUND_A_HEADING = 12;

