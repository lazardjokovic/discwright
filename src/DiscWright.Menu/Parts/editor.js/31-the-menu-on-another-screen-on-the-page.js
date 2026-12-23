// ------------------------------- the menu on another screen, on the page

// The preview opened or changed: the stage itself moved on to a drawn screen
// and drawn as big as it would be there, so what is seen is the menu being
// arranged and not a picture of it. Only to look at: the tools are away and
// a press on it does nothing, see edPressed.
function edPreviewOn(screenAt, scaling) {
    if (!arranging.preview) {
        arranging.preview = { size: arranging.size, part: arranging.part };
        arranging.part = "";
        el("edGrid").style.display = "none";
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

function edDrawThePreview() {
    var desk = arranging.desk, shown = arranging.preview, which = ED_SCREENS[shown.screen], stage = el("stage"), parts = el("edScreen");
    var top = desk.toolsTop + ED_AROUND, framed = !theWindowHasNoFrame(DISC.look);
    var at = theMenuOnAScreen(which.wide, which.high, shown.scaling, framed, desk.wide - 2 * ED_AROUND, desk.high - top - ED_SAYS_HIGH * desk.tools);
    var left = Math.floor((desk.wide - at.wide) / 2);

    arranging.size = at.size;
    stage.style.left = (left + at.menuLeft) + "px";
    stage.style.top = (top + at.menuTop) + "px";
    stage.style.msTransform = "scale(" + at.size + ")";
    stage.style.clip = at.fits ? "auto" : "rect(0px, " + at.showsWide + "px, " + at.showsHigh + "px, 0px)";
    edPutATool(el("edBehind"), left + at.menuLeft, top + at.menuTop, Math.round(at.showsWide * at.size), Math.round(at.showsHigh * at.size), 1);
    el("edParts").style.display = "none";
    el("edTools").style.display = "none";
    edPutATool(el("edSays"), left, top + at.high + 12, at.wide, 0, desk.tools);

    parts.innerHTML = aBoxOfTheScreen(0, 0, at.wide, at.high, "#3B5568; outline: 1px solid #8C95A1") + aBoxOfTheScreen(0, at.high - at.taskbar, at.wide, at.taskbar, "#12161B")
        + (framed ? aBoxOfTheScreen(at.menuLeft, at.menuTop - at.bar, Math.round(at.showsWide * at.size), at.bar, "#F3F3F3; color: #1B1D21; overflow: hidden; white-space: nowrap;"
            + " font-family: 'Segoe UI', Tahoma, sans-serif; text-indent: " + Math.round(12 * shown.scaling * at.small) + "px; font-size: " + Math.round(12 * shown.scaling * at.small) + "px; line-height: " + at.bar + "px", edPlain(DISC.game)) : "");
    parts.style.left = left + "px";
    parts.style.top = top + "px";
    parts.style.display = "block";

    arranging.note = whatIsSaidOfAScreen(which, shown.scaling, at);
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
    el("edScreen").style.display = "none";
    el("stage").style.clip = "auto";
    el("edTools").style.display = "block";
    edPlaceTheDesk(was.size);
    edDrawTheGrid();
    edChoose(was.part);
}

// The strip while a screen is looked at: the way back, which of the menu's
// screens, which screen it is on and what Windows' scaling is there.
function edThePreviewsStrip() {
    var shown = arranging.preview, screens = "<label>On a screen of</label>", scalings = "<label>Windows' scaling</label>", at;

    for (at = 0; at < ED_SCREENS.length; at++) {
        screens += edB(aScreenInWords(ED_SCREENS[at]), "edPreviewOn(" + at + ", " + shown.scaling + ")", at === shown.screen);
    }

    for (at = 0; at < ED_SCALINGS.length; at++) {
        scalings += edB(aSizeInWords(ED_SCALINGS[at]), "edPreviewOn(" + shown.screen + ", " + ED_SCALINGS[at] + ")", ED_SCALINGS[at] === shown.scaling);
    }

    return edBitsInARow("<a class=\"edB go\" href=\"#\" onclick=\"edStopThePreview(); return false;\">Back to arranging</a>", [edTheScreens(), screens, scalings]);
}
