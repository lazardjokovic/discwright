// ------------------------------- the menu on another screen, on the page

// The preview opened or changed: the stage itself moved on to a drawn screen
// and drawn as big as it would be there, so what is seen is the menu being
// arranged and not a picture of it. Only to look at: the tools are away and
// a press on it does nothing, see edPressed.
function edPreviewOn(screenAt, scaling) {
    if (!arranging.preview) {
        arranging.preview = { size: arranging.size, part: arranging.part, real: false };
        arranging.part = "";
        el("edGrid").style.display = "none";
        edPaintTheOutsideAgain();
    }

    arranging.preview.screen = screenAt;
    arranging.preview.scaling = scaling;
    edDrawThePreview();
}

// On the screen this one is most like, to begin with, at the scaling this one
// has: that is what decides how big the menu opens.
function edPreviewOnAScreen() {
    var at, nearest = 0;

    for (at = 0; at < ED_SCREENS.length; at++) {
        if (ED_SCREENS[at].wide <= screen.width) {
            nearest = at;
        }
    }

    edPreviewOn(nearest, theScalingNearest(howMuchWindowsScales(screen.deviceXDPI)));
}

// The screen drawn as big as it is, or small enough to be seen whole. Stays
// as it was chosen when another screen is looked at.
function edPreviewAtItsRealSize(real) {
    arranging.preview.real = real;
    edDrawThePreview();
}

function edDrawThePreview() {
    var desk = arranging.desk, shown = arranging.preview, which = ED_SCREENS[shown.screen], stage = el("stage"), parts = el("edScreen");
    var top = desk.toolsTop + ED_AROUND, framed = !theWindowHasNoFrame(DISC.look);
    var roomWide = desk.wide - 2 * ED_AROUND, roomHigh = desk.high - top - ED_SAYS_HIGH * desk.tools;
    var told = theDesign().opensAt || 0, at = theMenuOnAScreen(which.wide, which.high, shown.scaling, framed, roomWide, roomHigh, shown.real === true, told);
    var sight = whatIsInSight(at, roomWide, roomHigh), left = Math.floor((desk.wide - sight.wide) / 2);
    var menuLeft = at.menuLeft - sight.left, menuTop = at.menuTop - sight.top;

    shown.drawn = at.drawn;
    arranging.size = at.size;
    stage.style.left = (left + menuLeft) + "px";
    stage.style.top = (top + menuTop) + "px";
    stage.style.msTransform = "scale(" + at.size + ")";
    theLinesFollow(at.size);
    stage.style.clip = at.fits && sight.wholeMenu ? "auto" : "rect(" + sight.cut.top + "px, " + sight.cut.right + "px, " + sight.cut.bottom + "px, " + sight.cut.left + "px)";
    edPutATool(el("edBehind"), left + menuLeft + Math.round(sight.cut.left * at.size), top + menuTop + Math.round(sight.cut.top * at.size),
        Math.round((sight.cut.right - sight.cut.left) * at.size), Math.round((sight.cut.bottom - sight.cut.top) * at.size), 1);
    edPlaceTheColumns();
    edPutATool(el("edSays"), left, top + sight.high + 12, sight.wide, 0, desk.tools);

    // Only what is in sight of it: the rest would be drawn over the words and
    // the strip, and make the page longer than its window.
    parts.style.width = sight.wide + "px";
    parts.style.height = sight.high + "px";
    parts.innerHTML = aBoxOfTheScreen(-sight.left, -sight.top, at.wide, at.high, "rgb(" + ED_THE_DESKTOP.join(", ") + ")") + aBoxOfTheScreen(-sight.left, at.high - at.taskbar - sight.top, at.wide, at.taskbar, "#12161B")
        + (framed ? aBoxOfTheScreen(menuLeft, menuTop - at.bar, Math.round(at.showsWide * at.size), at.bar, "#F3F3F3; color: #1B1D21; overflow: hidden; white-space: nowrap;"
            + " font-family: 'Segoe UI', Tahoma, sans-serif; text-indent: " + Math.round(12 * shown.scaling * at.small) + "px; font-size: " + Math.round(12 * shown.scaling * at.small) + "px; line-height: " + at.bar + "px", edPlain(DISC.game)) : "");
    parts.style.left = left + "px";
    parts.style.top = top + "px";
    parts.style.display = "block";

    arranging.note = edHowBigItOpens(told) + whatIsSaidOfAScreen(which, shown.scaling, at, sight, told);
    edDrawChosen();
    edDrawTools();
    edSay();
}

// A box of the drawn screen, in this colour and whatever else is said after
// it, with these words in it.
function aBoxOfTheScreen(left, top, wide, high, colour, words) {
    return "<div style=\"position: absolute; left: " + left + "px; top: " + top + "px; width: " + wide + "px; height: " + high + "px; background: " + colour + "\">" + (words || "") + "</div>";
}

// Back to arranging, at the size it was and with what was chosen.
function edStopThePreview() {
    var was = arranging.preview;

    if (!was) {
        return;
    }

    arranging.preview = null;
    arranging.note = "";
    edPaintTheOutsideAgain();
    el("edScreen").style.display = "none";
    el("stage").style.clip = "auto";
    edPlaceTheDesk(was.size);
    edDrawTheGrid();
    edChoose(was.part);
}

// How big the menu opens, on every screen, chosen where it is seen. Under the
// screen and not in the strip, which has the scalings of the screen drawn and
// would have two rows of the same numbers. xniwo, discwright#98, 25 December
// 2026: "allow someone creating a menu in this same Preview On window to be
// able to zoom in or out to set their preferred default resolution".
function edHowBigItOpens(told) {
    var html = "<div class=\"edOpens\"><label>This menu opens</label>" + edB("to suit the screen", "edOpensAt(0)", told === 0), at;

    for (at = 0; at < SIZES_A_MENU_IS_GIVEN.length; at++) {
        html += edB("at " + SIZES_A_MENU_IS_GIVEN[at] + "%", "edOpensAt(" + SIZES_A_MENU_IS_GIVEN[at] + ")", told === SIZES_A_MENU_IS_GIVEN[at]);
    }

    return html + "</div>";
}

function edOpensAt(told) {
    edDo(function (design) { design.opensAt = told; });
    edDrawThePreview();
}

// The same keys the menu on a disc has, a size more or less from the one it
// opens at on the screen looked at: see whatAKeyDoesToTheSize. No room for
// more leaves it as it was.
function edOpensAtByHand(what) {
    var shown = arranging.preview, which = ED_SCREENS[shown.screen], next = what === "back" ? 0
        : theNextSizeOfTheMenu(shown.drawn, what === "bigger", which.wide, which.high - ED_TASKBAR_HIGH * shown.scaling, shown.scaling, STAGE_WIDE, STAGE_HIGH);

    if (next !== shown.drawn) {
        edOpensAt(Math.round(next * 100));
    }
}

// The strip while a screen is looked at: the way back, which of the menu's
// screens, which screen it is on and what Windows' scaling is there. The
// screens say what they are, so on a short strip their label goes first.
function edThePreviewsStrip() {
    var shown = arranging.preview, screens = theStripHoldsAll(edTheStripsWidth(), DISC.games.length) ? "<label>On a screen of</label>" : "", scalings = "<label>Windows' scaling</label>", at;

    for (at = 0; at < ED_SCREENS.length; at++) {
        screens += edB(aScreenInWords(ED_SCREENS[at]), "edPreviewOn(" + at + ", " + shown.scaling + ")", at === shown.screen);
    }

    for (at = 0; at < ED_SCALINGS.length; at++) {
        scalings += edB(aSizeInWords(ED_SCALINGS[at]), "edPreviewOn(" + shown.screen + ", " + ED_SCALINGS[at] + ")", ED_SCALINGS[at] === shown.scaling);
    }

    return edBitsInARow("<a class=\"edB go\" href=\"#\" onclick=\"edStopThePreview(); return false;\">Back to arranging</a>", [edTheScreens(), screens, scalings,
        edB("Real size", "edPreviewAtItsRealSize(" + (shown.real !== true) + ")", shown.real === true)]);
}
