// ------------------------------------------------- how big it is drawn
//
// xniwo, discwright#98, 8 December 2026: "being able to slightly enlarge or
// even maximise the editor window (whatever looks best) for the accurate
// positioning of objects". The menu is drawn bigger while it is arranged and
// is the same menu: everything is put where it goes in the menu's own
// pixels, so a disc made from it is the size it always was. Only the drawing
// is bigger, and a pixel of the menu is more than one of the screen.

// The sizes it can be drawn at. Four, so their buttons sit on one line.
var ED_SIZES = [1, 1.25, 1.5, 2];

// The room about the menu, the tools beside it and the words under it, in
// the window's own pixels, whatever size the menu is drawn at. At the size
// it always was this is the window it always had, 1080 by 600.
var ED_AROUND = 20;
var ED_TOOLS_WIDE = 280;
var ED_SAYS_HIGH = 88;

// What a window's frame and title bar add to the inside asked for, at most.
// A window that would not fit with them is a window too big for the screen.
// Measured on the test machine, 9 December 2026: 16 by 39 at 100% scaling,
// 18 by 47 at 125% and 22 by 56 at 150%, where a window allowed only 40 for
// them went 8 pixels into the taskbar.
var ED_FRAME_WIDE = 24;
var ED_FRAME_HIGH = 60;

// Where everything goes with the menu drawn at this size.
function theDeskAt(size) {
    var stageWide = Math.round(STAGE_WIDE * size), stageHigh = Math.round(STAGE_HIGH * size);

    return {
        size: size,
        stageWide: stageWide,
        stageHigh: stageHigh,
        toolsLeft: ED_AROUND + stageWide + ED_AROUND,
        saysTop: ED_AROUND + stageHigh + 12,
        wide: ED_AROUND + stageWide + ED_AROUND + ED_TOOLS_WIDE,
        high: ED_AROUND + stageHigh + 12 + ED_SAYS_HIGH
    };
}

// The sizes whose window the screen has room for, smallest first. The menu
// as it is is always one of them, even on a screen too small for it, since
// there is nothing smaller to offer.
function theSizesThatFit(roomWide, roomHigh) {
    var fit = [ED_SIZES[0]], at, desk;

    for (at = 1; at < ED_SIZES.length; at++) {
        desk = theDeskAt(ED_SIZES[at]);

        if (desk.wide + ED_FRAME_WIDE <= roomWide && desk.high + ED_FRAME_HIGH <= roomHigh) {
            fit.push(ED_SIZES[at]);
        }
    }

    return fit;
}

// The size the menu is arranged at until somebody chooses another: the
// biggest there is room for, which is what was asked for.
function theSizeToArrangeAt(roomWide, roomHigh) {
    var fit = theSizesThatFit(roomWide, roomHigh);

    return fit[fit.length - 1];
}

// A size in words, for its button.
function aSizeInWords(size) {
    return Math.round(size * 100) + "%";
}

// So far on the screen, as so far on the menu drawn at that size.
function onTheMenu(onTheScreen, size) {
    return Math.round(size > 0 ? onTheScreen / size : onTheScreen);
}

