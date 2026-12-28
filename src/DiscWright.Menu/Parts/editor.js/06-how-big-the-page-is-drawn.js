// ------------------------------------------------- how big it is drawn
//
// xniwo, discwright#98, 8 December 2026: "being able to slightly enlarge or
// even maximise the editor window (whatever looks best) for the accurate
// positioning of objects". The menu is drawn bigger while it is arranged and
// is the same menu: everything is put where it goes in the menu's own
// pixels, so a disc made from it is the size it always was. Only the drawing
// is bigger, and a pixel of the menu is more than one of the screen.

// The sizes it can be drawn at. A screen of 3840 by 2160 at 100% scaling has
// room for the biggest, and most screens for the first four.
var ED_SIZES = [1, 1.25, 1.5, 2, 2.5, 3, 4];

// The size on a screen with no room for the menu as it is, such as one of
// 1024 by 768: 95 pixels narrower, where 80 were wanted. The page went that
// far off the right of the screen, tools and all. The menu gives way and not
// the tools, whose words would be too small to read at the size that fits.
var ED_ON_A_SMALL_SCREEN = 0.875;

// And in a window made as narrow as half a screen of 1920, whose inside is
// 944: at the size above it wanted 985, so Windows' own half of a screen was
// taken away again.
var ED_IN_HALF_A_SCREEN = 0.8;

// The room about the menu, the columns of tools beside it, the strip along
// the top, the zoom under the tools and the words under the menu, in the window's own pixels, whatever
// size the menu is drawn at. Above the menu there is less at the least than
// beside it: with 20 there, a screen of 1920 by 1200 had 200% taken away for
// 12 pixels.
var ED_AROUND = 20;
var ED_ABOVE = 8;
var ED_TOOLS_WIDE = 280;
var ED_STRIP_HIGH = 44;
var ED_ZOOM_HIGH = 38;
var ED_SAYS_HIGH = 80;

// What a window's frame and title bar add to the inside asked for, at most.
// A window that would not fit with them is a window too big for the screen.
// Measured on the test machine, 9 December 2026: 16 by 39 at 100% scaling,
// 18 by 47 at 125% and 22 by 56 at 150%, where a window allowed only 40 for
// them went 8 pixels into the taskbar.
var ED_FRAME_WIDE = 24;
var ED_FRAME_HIGH = 60;

// Where everything goes with the menu drawn at this size on a screen with
// this much room.
//
// The window fills the screen, so that a column never moves when another
// size is chosen. xniwo, discwright#98, 20 December 2026: "Consider a
// two-column or expanded editor layout, to avoid cut offs. That way you can
// lock the positions of most editor options." With room for a column either
// side of the menu there are two, the menu's parts on the left and what is
// chosen on the right; without it there is one, on the right, and the two
// take turns in it. A screen too small even for that is given a window
// bigger than it is, since nothing smaller would hold the menu.
//
// The tools are drawn bigger on a big screen by the rule a menu is, see
// howBigTheMenuIsDrawn: on 3840 by 2160 at 100% scaling the menu filled the
// screen between two columns of words too small to read. In a window made
// smaller than the screen they stay the size the screen gives them, which is
// then said: see theRoomThereIs.
function theDeskAt(size, roomWide, roomHigh, toolsAt) {
    var stageWide = Math.round(STAGE_WIDE * size), stageHigh = Math.round(STAGE_HIGH * size);
    var tools = toolsAt || howBigTheMenuIsDrawn(roomWide || 0, roomHigh || 0, STAGE_WIDE, STAGE_HIGH);
    var column = ED_TOOLS_WIDE * tools, strip = ED_STRIP_HIGH * tools, says = ED_SAYS_HIGH * tools;
    var withOne = ED_AROUND + stageWide + ED_AROUND + column;
    var wide = Math.max(withOne, (roomWide || 0) - ED_FRAME_WIDE);
    var high = Math.max(strip + ED_ABOVE + stageHigh + says, (roomHigh || 0) - ED_FRAME_HIGH);
    var columns = wide >= withOne + column ? 2 : 1;
    var from = columns === 2 ? column : 0;
    var top = strip + Math.max(ED_ABOVE, Math.floor((high - strip - stageHigh - says) / 2));

    return {
        size: size,
        tools: tools,
        columns: columns,
        stageWide: stageWide,
        stageHigh: stageHigh,
        stageLeft: from + Math.floor((wide - column - from - stageWide) / 2),
        stageTop: top,
        toolsLeft: wide - column,
        toolsTop: strip,
        saysTop: top + stageHigh + 12,
        wide: wide,
        high: high
    };
}

// Whether the screen has room for the window with the menu at this size.
function itFitsAt(size, roomWide, roomHigh, toolsAt) {
    var desk = theDeskAt(size, roomWide, roomHigh, toolsAt);

    return desk.wide + ED_FRAME_WIDE <= roomWide && desk.high + ED_FRAME_HIGH <= roomHigh;
}

// The sizes whose window the screen has room for, smallest first. On a
// screen without room for the menu as it is, the one a little smaller when
// that fits, and otherwise the menu as it is, on however small a screen.
function theSizesThatFit(roomWide, roomHigh, toolsAt) {
    var fit = [], at;

    for (at = 0; at < ED_SIZES.length; at++) {
        if (itFitsAt(ED_SIZES[at], roomWide, roomHigh, toolsAt)) {
            fit.push(ED_SIZES[at]);
        }
    }

    return fit.length ? fit : [itFitsAt(ED_ON_A_SMALL_SCREEN, roomWide, roomHigh, toolsAt) ? ED_ON_A_SMALL_SCREEN
        : itFitsAt(ED_IN_HALF_A_SCREEN, roomWide, roomHigh, toolsAt) ? ED_IN_HALF_A_SCREEN : ED_SIZES[0]];
}

// The size the menu is arranged at until somebody chooses another: the
// biggest that leaves room for both columns, and on a screen with room for
// one column at any size, the biggest there is room for.
function theSizeToArrangeAt(roomWide, roomHigh, toolsAt) {
    var fit = theSizesThatFit(roomWide, roomHigh, toolsAt), at;

    for (at = fit.length - 1; at >= 0; at--) {
        if (theDeskAt(fit[at], roomWide, roomHigh, toolsAt).columns === 2) {
            return fit[at];
        }
    }

    return fit[fit.length - 1];
}

// Whether the strip along the top is long enough for all of it, in its own
// pixels, however big it is drawn: 1,270 with a grid that can be made
// fainter. When it is not, how the screens are placed, the grid and the
// message are with the menu's parts instead.
//
// With several games there is the button that says which is shown as well,
// 57 pixels at "1 of 3" and 14 more for every other figure: "10 of 12".
var ED_ALL_ON_THE_STRIP = 1310;
var ED_ALL_WITH_THE_GAMES = 1328;

function theStripHoldsAll(wide, games) {
    return wide >= (games > 1 ? ED_ALL_WITH_THE_GAMES + 14 * (String(games).length - 1) : ED_ALL_ON_THE_STRIP);
}

// How big the yellow squares are drawn beside the size of the menu: with it
// up to twice, and no bigger than that after. At four times a square was
// wider than a small button.
function howBigAHandleIsDrawn(size) {
    return size > 2 ? 2 / size : 1;
}

// A size in words, for its button.
function aSizeInWords(size) {
    return Math.round(size * 100) + "%";
}

// So far on the screen, as so far on the menu drawn at that size.
function onTheMenu(onTheScreen, size) {
    return Math.round(size > 0 ? onTheScreen / size : onTheScreen);
}

