// The lists that scroll when there are more buttons than room.
var THE_LISTS_THAT_SCROLL = ["gameList", "addOns", "underAll"];

// Turns whichever list the pointer is over, a whole button a notch, and says
// whether it did so the page does not scroll the list a second time.
//
// The space between two buttons has no background of its own, and this engine
// lets a press or a wheel through anything without one to what is under it:
// on a design with a border, that is the border, which is not in the list.
// Measured on 11 December 2026 with nine games under Iron City's border: the
// wheel over a button scrolled the list and the wheel between two scrolled
// nothing, so a list could look stuck under a pointer that was on it.
function theWheelTurnedAList(e) {
    var i, list, box, notches;

    // Ctrl and the wheel stay what they were.
    if (!e || e.ctrlKey) {
        return false;
    }

    for (i = 0; i < THE_LISTS_THAT_SCROLL.length; i++) {
        list = document.getElementById(THE_LISTS_THAT_SCROLL[i]);

        if (!list || list.offsetHeight === 0 || list.scrollHeight <= list.clientHeight) {
            continue;
        }

        box = list.getBoundingClientRect();

        if (e.clientX < box.left || e.clientX >= box.right || e.clientY < box.top || e.clientY >= box.bottom) {
            continue;
        }

        notches = e.wheelDelta < 0 ? Math.max(1, Math.round(-e.wheelDelta / 120)) : -Math.max(1, Math.round(e.wheelDelta / 120));

        list.scrollTop = whereTheWheelLeavesAList(list.scrollTop, theStepOfAList(list), list.scrollHeight - list.clientHeight, notches);
        return true;
    }

    return false;
}

// How far apart a list's buttons are: from the top of one to the top of the
// next, or one button's height when it has only one.
function theStepOfAList(list) {
    var first = theNextShownButton(list.firstChild);
    var second = first ? theNextShownButton(first.nextSibling) : null;

    return second ? second.offsetTop - first.offsetTop : (first ? first.offsetHeight : 0);
}

// The arrows of a list's scrollbar a whole button a press, as the wheel is.
//
// Windows moves a list by a step of its own for each press of an arrow and
// each repeat while it is held, and the page cannot stop it: on the test
// machine on 13 December 2026 a press the list refused still scrolled it,
// 40 pixels on a list whose buttons are 47 apart, so two presses left two
// halves of buttons where one whole stood. So the step is let happen and
// then finished: from where the last one left the list, a whole button on.
var anArrowHeld = null;

function anArrowOfAListWasPressed(list) {
    var e = window.event, way;

    if (!e || list.scrollHeight <= list.clientHeight) {
        anArrowHeld = null;
        return;
    }

    way = whichArrowIsPressed(e.clientX, e.clientY, list.getBoundingClientRect(), (list.offsetWidth - list.clientWidth) * DRAWN_AT);
    anArrowHeld = way === 0 ? null : { list: list, way: way, at: list.scrollTop, until: new Date().getTime() + AN_ARROW_IS_HELD_FOR };
}

function aListScrolled(list) {
    var held = anArrowHeld, now = new Date().getTime(), to;

    if (!held || held.list !== list || now > held.until) {
        anArrowHeld = null;
        return;
    }

    // Where this left it: the scroll that setting it causes.
    if (list.scrollTop === held.at) {
        return;
    }

    to = whereTheWheelLeavesAList(held.at, theStepOfAList(list), list.scrollHeight - list.clientHeight, held.way);
    held.at = to;
    held.until = now + AN_ARROW_IS_HELD_FOR;
    list.scrollTop = to;
}

// Each list told of a press on it and of its scrolling, once, as the page opens.
function theArrowsTurnTheListsAButtonAPress() {
    var i, list;

    for (i = 0; i < THE_LISTS_THAT_SCROLL.length; i++) {
        list = document.getElementById(THE_LISTS_THAT_SCROLL[i]);

        if (list) {
            list.onmousedown = (function (it) { return function () { anArrowOfAListWasPressed(it); }; }(list));
            list.onscroll = (function (it) { return function () { aListScrolled(it); }; }(list));
        }
    }
}

// The first element from this one on that takes room on the page.
function theNextShownButton(node) {
    while (node && (node.nodeType !== 1 || node.offsetHeight === 0)) {
        node = node.nextSibling;
    }

    return node;
}

