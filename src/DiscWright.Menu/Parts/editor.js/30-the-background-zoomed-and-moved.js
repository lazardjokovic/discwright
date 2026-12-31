// ------------------------------------------- the background, zoomed and moved

// The page frames the background live, from the whole picture the app wrote
// beside it, and saves the framing beside the design for the app to keep: the
// one setting Artwork, music and extras shows too. Asked for by the owner on
// 11 December 2026, Ctrl and the wheel first: see TheBackgroundWhole.

// How many times bigger one notch of the wheel zooms.
var A_NOTCH_ZOOMS = 1.1;

// Whether this menu has a background picture at all: one given whole to be
// framed, or one that is fitted some other way and cannot be.
function edHasABackground() {
    var stage = el("stage");

    return !!DISC.backgroundWhole || !!(stage && stage.currentStyle && String(stage.currentStyle.backgroundImage).indexOf("url(") >= 0);
}

// How it is framed now, tidied: as arranged, or as it was framed when the
// page was opened.
function edBackgroundKept() {
    var whole = DISC.backgroundWhole;

    return theBackgroundKeptOf(theDesign().backgroundKept)
        || (whole ? aFraming(whole.across, whole.down, whole.zoom, whole.turned) : null)
        || aFraming(0.5, 0.5, 1);
}

// A whole number of hundreds, as the boxes and the words show it.
function inHundreds(fraction) {
    return Math.round(fraction * 100);
}

// What the row in Its parts says beside it.
function edBackgroundNote() {
    var kept;

    if (!DISC.backgroundWhole) {
        return "not filled";
    }

    kept = edBackgroundKept();

    return Math.abs(kept.zoom - 1) < 0.005 && Math.abs(kept.across - 0.5) < 0.005 && Math.abs(kept.down - 0.5) < 0.005
        ? (kept.turned ? "turned" : "as shown") : inHundreds(kept.zoom) + "%";
}

// The framing in words, under the menu.
function edBackgroundSaid() {
    var kept = edBackgroundKept();

    return DISC.backgroundWhole
        ? "zoomed " + inHundreds(kept.zoom) + "%, " + inHundreds(kept.across) + "% across, " + inHundreds(kept.down) + "% down" + (kept.turned ? ", turned " + kept.turned : "")
        : "fitted some other way than filling the menu";
}

// The background zoomed by so much, keeping the point of it under (x, y)
// where it is, as a photograph zooms under the pointer. Stops at the zoom
// that just covers the menu and at THE_MOST_ZOOM, and never shows past an
// edge of the picture.
function theBackgroundZoomedAt(whole, kept, by, x, y) {
    var now = whereTheBackgroundSits(whole, kept), tidy = theBackgroundKeptOf(kept) || aFraming(0.5, 0.5, 1);
    var room = theRoomATurnTakes(tidy.turned), at = aPointUnderTheTurn(tidy.turned, x, y);
    var u = (at.x - now.left) / now.width, v = (at.y - now.top) / now.height;
    var zoom = aFractionWithin(tidy.zoom * by, 1, THE_MOST_ZOOM, tidy.zoom);
    var width = now.width / tidy.zoom * zoom, height = now.height / tidy.zoom * zoom;

    return aFraming(
        width - room.wide > 0.5 ? -(at.x - u * width) / (width - room.wide) : 0.5,
        height - room.high > 0.5 ? -(at.y - v * height) / (height - room.high) : 0.5,
        zoom, tidy.turned);
}

// The background moved by (dx, dy) on the menu, from how it was framed when
// it was taken hold of. A picture no bigger than the menu that way has
// nowhere to go and stays in the middle.
function theBackgroundDragged(whole, kept, dx, dy) {
    var was = whereTheBackgroundSits(whole, kept), tidy = theBackgroundKeptOf(kept) || aFraming(0.5, 0.5, 1);

    var room = theRoomATurnTakes(tidy.turned), step = aStepUnderTheTurn(tidy.turned, dx, dy);

    return aFraming(
        was.width - room.wide > 0.5 ? -(was.left + step.x) / (was.width - room.wide) : 0.5,
        was.height - room.high > 0.5 ? -(was.top + step.y) / (was.height - room.high) : 0.5,
        tidy.zoom, tidy.turned);
}

// The background turned a quarter one way or the other, from wherever it is.
function edTurnTheBackground(by) {
    edDo(function (design) {
        var kept = edBackgroundKept();

        design.backgroundKept = aFraming(kept.across, kept.down, kept.zoom, (kept.turned || 0) + by);
    });
}

// Ctrl and the wheel: the background zoomed where the pointer is, and chosen.
// Anything else the wheel does is the page's own, the tools scrolling. The
// page's own size is Zoom, in the corner, so Ctrl and the wheel are not
// that.
function edWheel() {
    var e = window.event, at, notches;

    if (!e.ctrlKey) {
        return true;
    }

    e.returnValue = false;

    if (arranging.preview) {
        edOpensAtByHand(e.wheelDelta < 0 ? "smaller" : "bigger");
        return false;
    }

    notches = (e.wheelDelta || 0) / 120;

    // Over the heading, or with the heading chosen, the heading: bigger or
    // smaller a pixel a notch. Chosen counts because a heading made smaller
    // slips out from under the pointer, and the next notch would otherwise
    // zoom the background behind it. Anywhere else, the background.
    if (arranging.part === "heading" || edIsOverTheHeading(edPoint())) {
        if (arranging.part !== "heading") {
            edChoose("heading");
        }

        edSizeTheHeading(notches);
        return false;
    }

    if (!DISC.backgroundWhole) {
        if (edHasABackground()) {
            edChoose("background");
        }

        return false;
    }

    at = edPoint();

    if (notches === 0) {
        return false;
    }

    if (arranging.part !== "background") {
        edChoose("background");
    }

    edDo(function (design) {
        design.backgroundKept = theBackgroundZoomedAt(DISC.backgroundWhole, edBackgroundKept(), Math.pow(A_NOTCH_ZOOMS, notches), at.x, at.y);
    });

    return false;
}

// The tools when the background is chosen.
function edBackgroundTools() {
    var whole = DISC.backgroundWhole, kept, soft, html = "";

    if (!whole) {
        return edTheBackgroundsRow() + edTheFitsRow() + edTheBackgroundsChange() + edTheLinesTools() + "<div class=\"edNote\">The background can be zoomed and moved here when it fills the menu.</div>";
    }

    kept = edBackgroundKept();

    html += edTheBackgroundsRow() + edTheFitsRow();
    html += "<div class=\"edRow\">" + edNumber("Zoom %", "background.zoom", inHundreds(kept.zoom))
        + edB("&#8211;", "edZoomTheBackground(-1)", false, kept.zoom <= 1.0001) + edB("+", "edZoomTheBackground(1)", false, kept.zoom >= THE_MOST_ZOOM - 0.0001)
        + edResetB("edDo(function (d) { d.backgroundKept = aFraming(edBackgroundKept().across, edBackgroundKept().down, 1, edBackgroundKept().turned); })", kept.zoom === 1, "100%") + "</div>";
    html += "<div class=\"edRow\">" + edNumber("Across %", "background.across", inHundreds(kept.across))
        + edNumber("Down %", "background.down", inHundreds(kept.down)) + "</div>";
    html += "<div class=\"edRow\">" + edNumber("Turned", "background.turned", kept.turned || 0)
        + edB("Left", "edTurnTheBackground(-90)") + edB("Right", "edTurnTheBackground(90)") + "</div>";
    html += "<div class=\"edRow\">" + edB("Centre", "edDo(function (d) { d.backgroundKept = aFraming(0.5, 0.5, edBackgroundKept().zoom, edBackgroundKept().turned); })",
        false, kept.across === 0.5 && kept.down === 0.5) + "</div>";
    html += "<div class=\"edNote\">Ctrl and the wheel zoom it where the pointer is, and dragging where no other part is moves it. 100% just covers the menu."
        + " The same as the background's zoom in Artwork, music and extras: changed here, changed there.</div>";

    // Turned it is drawn bigger to reach the corners, so it softens sooner.
    soft = Math.max(1, whole.softPast * whole.width * kept.zoom / whereTheBackgroundSits(whole, kept).width);
    html += "<div class=\"edNote" + (kept.zoom > soft + 0.0001 ? " edNow" : "") + "\">" + (kept.zoom > soft + 0.0001
        ? "Past " + inHundreds(soft) + "% the menu is bigger than the picture has pixels for, so it softens."
        : "Sharp up to " + inHundreds(Math.min(soft, THE_MOST_ZOOM)) + "%: past that the picture has no more pixels to give.") + "</div>";

    html += edTheBackgroundsChange() + edTheLinesTools();

    if (DISC.backgroundWhole.moves) {
        html += "<div class=\"edNote\">It moves, so while arranging it is drawn from smaller pictures, and may look softer here than it will on the disc.</div>";
    }

    return html;
}

// Where a heading that was hidden is not drawn: "main" when it is only the
// main menu that has none and that is the screen shown, "all" when the
// disc's one screen is its main menu, and nothing when it is drawn.
//
// xniwo, 20 December 2026, with No heading on the main menu ticked: "The
// custom title image/text is hidden, but font size can be changed." It
// could, and nothing on the screen moved. The size is not taken away,
// because on a disc of several it is the size every game's screen is
// headed at; what was missing was being told so.
function edWhereTheHeadingIsNotDrawn(look, games, screen) {
    if (!look || look.headingHidden !== true) {
        return "";
    }

    if (games < 2) {
        return "all";
    }

    return screen === "chooserScreen" ? "main" : "";
}

function edTheHeadingIsNotDrawn() {
    return edWhereTheHeadingIsNotDrawn(DISC.look, DISC.games.length, theScreenShowing());
}

// What the heading's tools say first when it is not drawn, with the way to
// the screen it is drawn on when there is one.
function edWhatAHiddenHeadingSays(where) {
    if (where === "main") {
        return "<div class=\"edNote edNow\" style=\"color: #E8C36A\">The heading is not shown on the main menu, so nothing changed here shows on this screen."
            + " It is on each game's screen, at this size and in this place.</div>"
            + "<div class=\"edRow\">" + edB("Show a game's screen", "edShow('game')") + "</div>";
    }

    if (where === "all") {
        return "<div class=\"edNote edNow\" style=\"color: #E8C36A\">The heading is not shown on the main menu, which is this disc's one screen:"
            + " nothing changed here shows until Shown is pressed above.</div>";
    }

    return "";
}

function edTheHiddenHeadingSays() {
    return edWhatAHiddenHeadingSays(edTheHeadingIsNotDrawn());
}

// The size the heading is drawn at now: its own, or the look's.
function edHeadingSize() {
    var design = DISC.design || {};

    return design.headingSize > 0 ? design.headingSize : edTheLooksHeadingSize();
}

function edTheLooksHeadingSize() {
    var font = theFontOf(theDesign().menuFont);

    // As the font chosen on this page has it, once one is.
    if (font && font.heading > 0) {
        return font.heading;
    }

    return Number(DISC.theLooksHeadingSize) > 0 ? Number(DISC.theLooksHeadingSize) : 15;
}

// The heading a pixel bigger or smaller for each notch, from the size it is
// drawn at, so the first notch from the look's size starts from that.
function edSizeTheHeading(notches) {
    if (!notches) {
        return;
    }

    edDo(function (design) {
        design.headingSize = theHeadingSizeOf(Math.round(edHeadingSize() + notches));
    });
}

// Whether a point of the menu is on the heading's words.
function edIsOverTheHeading(at) {
    return isInTurned(edBoxOfPart("heading"), theDesign().headingTurned, at.x, at.y);
}

// The zoom a notch in or out from the tools, about the middle of the menu.
function edZoomTheBackground(notches) {
    edDo(function (design) {
        design.backgroundKept = theBackgroundZoomedAt(DISC.backgroundWhole, edBackgroundKept(), Math.pow(A_NOTCH_ZOOMS, notches), STAGE_WIDE / 2, STAGE_HIGH / 2);
    });
}
