// ------------------------------------------- the menu on another screen
//
// A menu is drawn bigger on a big screen by itself, see howBigTheMenuOpens,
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

// The biggest of those that is no more than this one: 175% is shown at 150,
// never bigger than it is.
function theScalingNearest(scaling) {
    var at, nearest = ED_SCALINGS[0];

    for (at = 0; at < ED_SCALINGS.length; at++) {
        if (ED_SCALINGS[at] <= scaling + 0.01) {
            nearest = ED_SCALINGS[at];
        }
    }

    return nearest;
}

// What stands on such a screen beside the menu, at 100% scaling: the taskbar,
// and the title bar of a menu with a window frame. Windows draws both bigger
// by its scaling.
var ED_TASKBAR_HIGH = 48;
var ED_TITLE_BAR_HIGH = 31;

// Where everything is on a screen drawn in this much room, in the page's own
// pixels: the screen, its taskbar and the menu. The screen is
// never divided by the scaling: the page a menu is in is told the screen's
// own pixels at any, measured on the test machine at 100, 125 and 150%, and
// howBigTheMenuOpens is what makes a menu bigger there. It opens in the middle of what the taskbar
// leaves, as putTheWindowInTheMiddle has it. fits is whether the whole menu
// is on the screen, title bar and all, and showsWide and showsHigh are how
// much of it is, in the menu's own pixels. With real the screen is drawn as
// big as it is, a pixel for a pixel, whatever room there is. told is the size
// the design says it opens at, or nothing for by the screen.
function theMenuOnAScreen(wide, high, scaling, framed, roomWide, roomHigh, real, told) {
    var taskbar = ED_TASKBAR_HIGH * scaling, free = high - taskbar;
    var drawn = howBigItOpensWhenTold(told, wide, free, scaling, STAGE_WIDE, STAGE_HIGH);
    var menuWide = STAGE_WIDE * drawn, menuHigh = STAGE_HIGH * drawn, bar = framed ? ED_TITLE_BAR_HIGH * scaling : 0;
    var small = real ? 1 : Math.min(roomWide / wide, roomHigh / high);
    var left = Math.max(0, (wide - menuWide) / 2), top = Math.max(0, (free - menuHigh - bar) / 2) + bar;

    return {
        drawn: drawn,
        size: drawn * small,
        small: small,
        wide: Math.round(wide * small),
        high: Math.round(high * small),
        taskbar: Math.round(taskbar * small),
        bar: Math.round(bar * small),
        menuLeft: Math.round(left * small),
        menuTop: Math.round(top * small),
        pixelsWide: Math.round(menuWide),
        pixelsHigh: Math.round(menuHigh),
        showsWide: Math.round(Math.min(menuWide, wide) / drawn),
        showsHigh: Math.round(Math.min(menuHigh, free - bar) / drawn),
        fits: menuWide <= wide && menuHigh + bar <= free
    };
}

// How much of a screen drawn at its real size is in sight, when it is bigger
// than the room there is for it: the part about the menu's middle, as far as
// the screen goes. The menu's own share of it is in the menu's pixels, for
// what is cut off it, and wholeMenu says whether nothing of it is.
function whatIsInSight(at, roomWide, roomHigh) {
    var wide = Math.min(at.wide, Math.floor(roomWide)), high = Math.min(at.high, Math.floor(roomHigh));
    var left = middleOf(at.menuLeft, at.showsWide * at.size, wide, at.wide), top = middleOf(at.menuTop - at.bar, at.showsHigh * at.size + at.bar, high, at.high);
    var cut = {
        left: Math.max(0, Math.round((left - at.menuLeft) / at.size)),
        top: Math.max(0, Math.round((top - at.menuTop) / at.size)),
        right: Math.min(at.showsWide, Math.round((left + wide - at.menuLeft) / at.size)),
        bottom: Math.min(at.showsHigh, Math.round((top + high - at.menuTop) / at.size))
    };

    function middleOf(from, long, room, all) {
        return Math.round(Math.max(0, Math.min(all - room, from + long / 2 - room / 2)));
    }

    return {
        left: left,
        top: top,
        wide: wide,
        high: high,
        cut: cut,
        wholeScreen: wide === at.wide && high === at.high,
        wholeMenu: cut.left === 0 && cut.top === 0 && cut.right === at.showsWide && cut.bottom === at.showsHigh
    };
}

function howItIsDrawnHere(at, sight) {
    return at.small !== 1
        ? " Shown here at " + aSizeInWords(at.small) + " of its real size" + (at.small < 1 ? ", so that the whole screen is in sight." : ".")
        : sight.wholeScreen ? " This is its real size."
        : " This is its real size, with " + (sight.wholeMenu ? "only the middle of the screen in sight." : "as much of the menu in sight as there is room for.");
}

function aScreenInWords(which) {
    return which.wide + " by " + which.high;
}

// What is said under it: the screen, how big the menu is drawn there and how
// many of the screen's own pixels it is, when everything else there is drawn
// bigger than it is, and when it is too big for the screen. And how much
// smaller than that it is drawn here. xniwo, discwright#98, 25 December 2026,
// measured the menu on the drawn screen and got other numbers than the ones
// said, which are the real ones.
function whatIsSaidOfAScreen(which, scaling, at, sight, told) {
    return "<b>" + aScreenInWords(which) + " at " + aSizeInWords(scaling) + "</b> &nbsp; The menu is drawn at " + aSizeInWords(at.drawn) + " and is "
        + at.pixelsWide + " by " + at.pixelsHigh + " of the screen's pixels."
        + (told / 100 > at.drawn ? " There is no room for " + told + "% on it." : "")
        + (scaling > at.drawn ? " Other programs are drawn at " + aSizeInWords(scaling) + " there, so it looks small beside them." : "")
        + (at.fits ? "" : " <span style=\"color: #FF8A7A\">This screen is too small for the whole menu.</span>")
        + howItIsDrawnHere(at, sight);
}
