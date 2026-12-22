// ------------------------------------------- the menu on another screen
//
// A menu is drawn bigger on a big screen by itself, see howBigTheMenuIsDrawn,
// and somebody arranging it has one screen to see it on. The owner, 22
// December 2026: "users should be able to preview how would menu look on
// different resolutions". So a whole screen is drawn small, with the menu on
// it as big as it would be there. The size is asked of the rule the disc's
// own menu asks, so the two cannot differ.

// The screens it can be shown on, in their own pixels, and how much bigger
// Windows can be told to draw everything on them.
var ED_SCREENS = [
    { wide: 1366, high: 768 },
    { wide: 1920, high: 1080 },
    { wide: 2560, high: 1440 },
    { wide: 3840, high: 2160 }
];
var ED_SCALINGS = [1, 1.25, 1.5, 2];

// What stands on such a screen beside the menu, in Windows' own pixels: the
// taskbar, and the title bar of a menu with a window frame.
var ED_TASKBAR_HIGH = 48;
var ED_TITLE_BAR_HIGH = 31;

// Where everything is on a screen drawn in this much room, in the page's own
// pixels: the screen, its taskbar and the menu. Windows gives a program the
// screen divided by its scaling, less the taskbar, and the menu opens in the
// middle of that, as putTheWindowInTheMiddle has it. fits is whether the
// whole menu is on the screen, title bar and all, and showsWide and
// showsHigh are how much of it is, in the menu's own pixels.
function theMenuOnAScreen(wide, high, scaling, framed, roomWide, roomHigh) {
    var asSeenWide = wide / scaling, asSeenHigh = high / scaling, free = asSeenHigh - ED_TASKBAR_HIGH;
    var drawn = howBigTheMenuIsDrawn(asSeenWide, free, STAGE_WIDE, STAGE_HIGH);
    var menuWide = STAGE_WIDE * drawn, menuHigh = STAGE_HIGH * drawn, bar = framed ? ED_TITLE_BAR_HIGH : 0;
    var small = Math.min(roomWide / asSeenWide, roomHigh / asSeenHigh);
    var left = Math.max(0, (asSeenWide - menuWide) / 2), top = Math.max(0, (free - menuHigh - bar) / 2) + bar;

    return {
        drawn: drawn,
        size: drawn * small,
        small: small,
        wide: Math.round(asSeenWide * small),
        high: Math.round(asSeenHigh * small),
        taskbar: Math.round(ED_TASKBAR_HIGH * small),
        bar: Math.round(bar * small),
        menuLeft: Math.round(left * small),
        menuTop: Math.round(top * small),
        pixelsWide: Math.round(menuWide * scaling),
        pixelsHigh: Math.round(menuHigh * scaling),
        showsWide: Math.round(Math.min(menuWide, asSeenWide) / drawn),
        showsHigh: Math.round(Math.min(menuHigh, free - bar) / drawn),
        fits: menuWide <= asSeenWide && menuHigh + bar <= free
    };
}

function aScreenInWords(which) {
    return which.wide + " by " + which.high;
}

// What is said under it: the screen, how big the menu is drawn there and how
// many of the screen's own pixels it is, and when it is too big for it.
function whatIsSaidOfAScreen(which, scaling, at) {
    return "<b>" + aScreenInWords(which) + " at " + aSizeInWords(scaling) + "</b> &nbsp; The menu is drawn at " + aSizeInWords(at.drawn) + " and is "
        + at.pixelsWide + " by " + at.pixelsHigh + " of the screen's pixels."
        + (at.fits ? "" : " <span style=\"color: #FF8A7A\">This screen is too small for the whole menu.</span>");
}
