// ------------------------------- a window somebody made another size, as rules
//
// The window fills the screen until somebody drags its edge. xniwo,
// discwright#98, 28 December 2026: the page always took the whole screen and
// could not be made smaller, to have something else beside it. A size is the
// inside of the window, and is kept with the grid for the next page.

// The smallest it may be made: the menu a little smaller than it is with one
// column beside it, which is what half a screen has room for.
function theSmallestWindow(toolsAt) {
    var desk = theDeskAt(ED_IN_HALF_A_SCREEN, 0, 0, toolsAt);

    return { wide: desk.wide, high: desk.high };
}

// The room there is to lay the desk out in: the screen's, or that of the
// window as somebody made it. How big the tools are drawn is always the
// screen's to say.
function theRoomThereIs(made, screenWide, screenHigh) {
    var tools = howBigTheMenuIsDrawn(screenWide || 0, screenHigh || 0, STAGE_WIDE, STAGE_HIGH), least = theSmallestWindow(tools);

    return made ? { wide: Math.max(least.wide, made.wide) + ED_FRAME_WIDE, high: Math.max(least.high, made.high) + ED_FRAME_HIGH, tools: tools }
        : { wide: screenWide, high: screenHigh, tools: tools };
}

// How big the menu is drawn in a window that was made another size: as big
// as it was if there is room, and one that was as big as fitted still is.
function theSizeInThisWindow(size, itFitted, sizes, fits) {
    var at, best = sizes[0];

    for (at = 0; at < sizes.length; at++) {
        best = sizes[at] <= size ? sizes[at] : best;
    }

    return itFitted ? fits : best;
}

// Kept as "window=1200x700", which an older DiscWright passes over. One that
// this screen has no room for, as a window that filled a bigger one has not,
// is the whole screen.
function theWindowMadeInWords(made) {
    return made ? " window=" + made.wide + "x" + made.high : "";
}

function theWindowMadeIn(word) {
    var said = /^window=(\d{3,5})x(\d{3,5})$/.exec(word);

    return said ? { wide: Number(said[1]), high: Number(said[2]) } : null;
}

function theWindowForThisScreen(made, screenWide, screenHigh) {
    return made && made.wide + ED_FRAME_WIDE <= screenWide && made.high + ED_FRAME_HIGH <= screenHigh ? made : null;
}

