// Whether the menu's window has a frame, chosen on this page. It is a tick in
// DiscWright's window as well, and there only until 28 December 2026: this
// page said "Choose No window frame for the menu and it will" of a border's
// shape and of round corners, and had nowhere to choose it. Agreed by the
// owner on 11 December 2026, one of the menu's settings put on this page.
//
// Said beside the design as menuFrame, as the heading is, so one Undo takes
// it back and the window's tick follows: see WhatThePageSays in the app.

// The menu Try it opens with the frame the other way from how the page was
// written: the tag that takes a frame off is read before any script runs, so
// DiscWright writes that menu too. MenuWriter.TheMenuFramedTheOtherWay.
var THE_MENU_FRAMED_THE_OTHER_WAY = "menu-other-frame.hta";

// The page as the design says it: Close and Minimise there or not, the first
// line of the list clear of them, and nothing chosen that is gone. The page
// itself always has a frame, being a tool's window.
function edTheFrameFollows() {
    var says = theDesign().menuFrame, none = says === "none", shown = none ? "block" : "none";

    if (!says || !DISC.look || theWindowHasNoFrame(DISC.look) === none) {
        return;
    }

    if (arranging.framedAsWritten === undefined) {
        arranging.framedAsWritten = none ? "window" : "none";
    }

    DISC.look.frame = says;
    el("shut").style.display = shown;
    el("tuck").style.display = shown;

    if (PANEL_AS_IT_COMES !== null) {
        PANEL_AS_IT_COMES.paddingTop = none ? howFarDownTheListStarts(DISC.look) + "px" : "";
    }

    if (!none && (arranging.part === "windowButtons" || arranging.part === "several" || (edIconNamed(arranging.part) && edIconNamed(arranging.part).ofTheWindow === true))) {
        edChoose("");
    }
}

// Which menu Try it opens: the one written with the frame as it is now.
function edTheMenuToTry() {
    return arranging.framedAsWritten !== undefined && theDesign().menuFrame !== arranging.framedAsWritten
        ? THE_MENU_FRAMED_THE_OTHER_WAY : "menu.hta";
}

function edFrameTheMenu(says) {
    edDo(function (design) { design.menuFrame = says; });
}

// Its row, among what is done with the whole menu and beside what only a
// menu with no frame can have.
function edTheFramesRow() {
    var none = theWindowHasNoFrame(DISC.look);

    return "<div class=\"edRow\"><label>Window</label>" + edB("With a frame", "edFrameTheMenu('window')", !none)
        + edB("No frame", "edFrameTheMenu('none')", none) + "</div>";
}
