// ------------------------------------------------- a bar of the menu's own
//
// A list that scrolls had the bar Windows gives it: down the list's right
// side, the width Windows makes it, with arrows, and no other. #399 gave it
// the panel's colour. The owner, 13 December 2026: it "should be fully
// customizable and be able to be moved anywhere". Nothing of a list's own bar
// can be moved or sized in this engine, only coloured. So a design may say
// it has a bar of its own, and then:
//
//   no list has Windows' bar. Each still scrolls, by the wheel, by the keys
//   and by this.
//
//   one bar is drawn where the design put it: what the slider runs in, and
//   the slider. It moves whichever list is showing and has more than it
//   shows, and is not there at all while none has.
//
//   the slider is as much of the bar as the list shows of itself, and never
//   too small to take hold of. Dragged, it leaves the list on a whole
//   button, as the wheel does. A press on the bar above or below it turns
//   a page of whole buttons.
//
// A design with no bar is a menu exactly as it was.

var BAR_COMES = 12;
var BAR_NARROWEST = 6;
var BAR_WIDEST = 30;
var BAR_SHORTEST = 40;
var A_SLIDER_IS_AT_LEAST = 18;

// A bar as a design may have it, or nothing: on the stage, no narrower or
// shorter than can be used, in two colours.
function theBarOf(given) {
    var wide, high;

    if (!given || typeof given !== "object") {
        return null;
    }

    wide = aNumberWithin(given.width, BAR_NARROWEST, BAR_WIDEST, BAR_COMES);
    high = aNumberWithin(given.height, BAR_SHORTEST, STAGE_HIGH, 200);

    return withEveryRow(theRowsOfTheBar(), {
        left: aNumberWithin(given.left, 0, STAGE_WIDE - wide, 0),
        top: aNumberWithin(given.top, 0, STAGE_HIGH - high, 0),
        height: high,
        width: wide,
        track: aColourOrNothing(given.track) || "#060E11",
        face: aColourOrNothing(given.face) || "#1B2A30",
        round: given.round === true
    }, given);
}

// The two colours a bar starts in when it is first given a place of its own:
// the ones the list's own bar wore, so taking hold of it changes nothing
// but where it is. See theRulesTheScrollbarsWear.
function theColoursABarComesIn(design) {
    var colour = design && design.panel ? aColourOrNothing(design.panel.colour) : "";

    if (!colour || colour === "#060E11" || design.panel.opacity === 0) {
        return { track: "#060E11", face: "#1B2A30" };
    }

    return { track: colour, face: aColourTowards(colour, howLightAColourIs(colour) >= 128 ? "#000000" : "#FFFFFF", 22) };
}

// Where a list's own bar stands: against the room kept beside its buttons,
// as wide as Windows makes it, and as tall as the list.
function whereAListsOwnBarStands(buttonsRight, listTop, listHigh, beside, wide) {
    return { left: buttonsRight + beside - wide, top: listTop, width: wide, height: listHigh };
}

// Where the slider is in a bar this long, and how long it is, for a list
// that shows so much of all it holds and has been moved this far. null when
// the list shows all it holds: there is nothing to slide.
function whereTheSliderIs(barHigh, shows, all, at) {
    var high, most = all - shows;

    if (!(barHigh > 0) || !(shows > 0) || !(most > 0)) {
        return null;
    }

    high = Math.min(barHigh, Math.max(A_SLIDER_IS_AT_LEAST, Math.round(barHigh * shows / all)));

    return { top: Math.round((barHigh - high) * Math.max(0, Math.min(most, at)) / most), height: high };
}

// How far a list is moved when the slider's top is put here: as far down
// what it holds as the slider is down the bar, and then on a whole button,
// or at the very end when that is nearer than half a button.
function whereASliderLeavesAList(barHigh, sliderHigh, sliderTop, shows, all, step) {
    var most = all - shows, room = barHigh - sliderHigh, to;

    if (!(most > 0) || !(room > 0)) {
        return 0;
    }

    to = most * Math.max(0, Math.min(room, sliderTop)) / room;

    if (!(step > 0)) {
        return Math.round(to);
    }

    return to > most - step / 2 ? most : Math.min(most, Math.round(to / step) * step);
}

// How many buttons a press on the bar turns: as many whole ones as the list
// shows, up for a press above the slider and down for one below it, and
// none for a press on the slider itself.
function howManyButtonsAPressOnTheBarTurns(pressedAt, sliderTop, sliderHigh, shows, step) {
    var page = step > 0 ? Math.max(1, Math.floor(shows / step)) : 1;

    return pressedAt < sliderTop ? -page : pressedAt >= sliderTop + sliderHigh ? page : 0;
}

// The bar or its slider filled with its colour, or with only a line of it
// round the edge. The line is drawn inside, so nothing changes size, and what
// is left is not quite clear: this engine lets a press fall through a box
// with nothing in it, and the slider could not be taken hold of.
function howABarIsFilled(colour, hollow) {
    return hollow ? "background: rgba(255, 255, 255, 0.01); box-shadow: inset 0 0 0 1px " + colour : "background: " + colour;
}

// The rules a bar of the menu's own is drawn by, and the one that takes
// Windows' bar off every list, as the text of a style sheet, or nothing.
function theRulesTheBarWears(design) {
    var bar = design ? design.bar : null, round;

    if (!bar) {
        return "";
    }

    round = bar.round ? " border-radius: " + Math.ceil(bar.width / 2) + "px;" : "";

    // Over what the page itself says of each list as it fits the screen.
    return "#gameList, #addOns, #underAll { overflow-y: hidden !important; }\n"
        + "#bar { position: absolute; left: " + bar.left + "px; top: " + bar.top + "px; width: " + bar.width + "px; height: " + bar.height
        + "px; " + howABarIsFilled(bar.track, bar.hollow) + "; z-index: 6; display: none; font-size: 1px; overflow: hidden;" + round + " }\n"
        + "#barSlider { position: absolute; left: 0; top: 0; width: " + bar.width + "px; height: " + A_SLIDER_IS_AT_LEAST
        + "px; " + howABarIsFilled(bar.face, bar.hollow) + "; font-size: 1px; cursor: default;" + round + " }\n"
        + "#barSlider:hover, #barSlider.held { "
        + howABarIsFilled(aColourTowards(bar.face, howLightAColourIs(bar.face) >= 128 ? "#000000" : "#FFFFFF", 18), bar.hollow) + "; }\n";
}

// The list the bar moves: the first that is showing and holds more than it
// shows, or nothing.
function theListTheBarMoves() {
    var names = typeof THE_LISTS_THAT_SCROLL === "undefined" ? ["gameList", "addOns", "underAll"] : THE_LISTS_THAT_SCROLL;
    var at, list;

    for (at = 0; at < names.length; at++) {
        list = document.getElementById(names[at]);

        if (list && list.offsetHeight > 0 && list.scrollHeight > list.clientHeight) {
            return list;
        }
    }

    return null;
}

var theSliderHeld = null;
var theBarIsWatched = false;

// The bar put on the stage the first time a design has one, and looked at
// a few times a second from then on: a list is filled, another screen is
// shown, and a set's disc is changed, with nothing told to the design.
function theBarIsThere() {
    var stage = document.getElementById("stage"), bar = document.getElementById("bar"), names, at, list;

    if (!DESIGN || !DESIGN.bar) {
        if (bar) {
            bar.style.display = "none";
        }

        return;
    }

    if (!bar && stage) {
        bar = document.createElement("div");
        bar.id = "bar";
        bar.innerHTML = "<div id=\"barSlider\"></div>";
        stage.appendChild(bar);
        bar.onmousedown = function () { return theBarWasPressed(window.event); };
        bar.onmousemove = function () { return theSliderWasMoved(window.event); };
        bar.onmouseup = function () { return theSliderWasLetGo(); };
        bar.onlosecapture = function () { theSliderHeld = null; };
    }

    if (!theBarIsWatched) {
        theBarIsWatched = true;
        names = typeof THE_LISTS_THAT_SCROLL === "undefined" ? [] : THE_LISTS_THAT_SCROLL;

        for (at = 0; at < names.length; at++) {
            list = document.getElementById(names[at]);

            if (list && list.attachEvent) {
                list.attachEvent("onscroll", theBarKeepsUp);
            }
        }

        window.setInterval(theBarKeepsUp, 300);
    }

    theBarKeepsUp();
}

// The bar shown or not, and its slider put where the list is.
function theBarKeepsUp() {
    var bar = document.getElementById("bar"), slider = document.getElementById("barSlider"), list, to;

    if (!bar || !slider) {
        return;
    }

    list = DESIGN && DESIGN.bar ? theListTheBarMoves() : null;
    to = list ? whereTheSliderIs(DESIGN.bar.height, list.clientHeight, list.scrollHeight, list.scrollTop) : null;

    // While somebody arranges, a bar the design has is there to be moved
    // whether or not this disc has enough games to need it.
    if (!to && DESIGN && DESIGN.bar && typeof ARRANGING !== "undefined" && ARRANGING) {
        to = { top: 0, height: Math.round(DESIGN.bar.height * 0.4) };
    }

    if (!to) {
        bar.style.display = "none";
        return;
    }

    slider.style.top = to.top + "px";
    slider.style.height = to.height + "px";
    bar.style.display = "block";
}

// How far down the bar a press was, in the menu's own pixels however big
// the menu is drawn.
function howFarDownTheBar(e) {
    var bar = document.getElementById("bar"), box = bar.getBoundingClientRect();
    var drawn = box.bottom - box.top;

    return drawn > 0 ? (e.clientY - box.top) * DESIGN.bar.height / drawn : 0;
}

// A press on the slider takes hold of it. One above or below turns a page.
function theBarWasPressed(e) {
    var bar = document.getElementById("bar"), slider = document.getElementById("barSlider"), list = theListTheBarMoves();
    var at, top, turns;

    if (!e || !list || !DESIGN || !DESIGN.bar || typeof ARRANGING !== "undefined" && ARRANGING) {
        return false;
    }

    at = howFarDownTheBar(e);
    top = parseInt(slider.style.top, 10) || 0;
    turns = howManyButtonsAPressOnTheBarTurns(at, top, slider.offsetHeight, list.clientHeight, theStepOfAList(list));

    if (turns === 0) {
        theSliderHeld = { by: at - top, list: list };
        slider.className = "held";
        bar.setCapture();
    } else {
        list.scrollTop = whereTheWheelLeavesAList(list.scrollTop, theStepOfAList(list), list.scrollHeight - list.clientHeight, turns);
        theBarKeepsUp();
    }

    e.cancelBubble = true;
    return false;
}

function theSliderWasMoved(e) {
    var held = theSliderHeld, slider = document.getElementById("barSlider"), list;

    if (!held || !e) {
        return true;
    }

    list = held.list;
    list.scrollTop = whereASliderLeavesAList(
        DESIGN.bar.height, slider.offsetHeight, howFarDownTheBar(e) - held.by, list.clientHeight, list.scrollHeight, theStepOfAList(list));
    theBarKeepsUp();

    return false;
}

function theSliderWasLetGo() {
    var bar = document.getElementById("bar"), slider = document.getElementById("barSlider");

    if (theSliderHeld) {
        theSliderHeld = null;
        slider.className = "";

        try {
            bar.releaseCapture();
        } catch (notHeld) {
        }
    }

    return false;
}

