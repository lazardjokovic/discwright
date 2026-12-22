// ===========================================================================
// The menu drawn bigger on a big screen.
//
// A menu is 760 by 480 of its own pixels, which on a 1080 line screen is
// about half its height. xniwo, discwright#98, 20 December 2026: "I suspect
// the final menu and previews may be very small on a 4K and to an extent
// even on 2K", and "A larger menu eg equivalent of 125% on 2K and 150% on
// 4K". So a screen with room for it gets the menu drawn bigger, by itself:
// the same menu, everything where it always was in its own pixels, and
// only the drawing scaled, as the arranging page draws it bigger.
//
// The screen is measured as the page sees it, after Windows' own scaling,
// so a 4K screen set to 150% is the screen of 2560 by 1440 it looks like
// and is drawn at 125%, not 150% on top of 150%.

// The sizes a menu can be drawn at, the same four the arranging page has.
var A_MENU_IS_DRAWN_AT = [1, 1.25, 1.5, 2];

// How much of the screen a menu may take, at most, before it is drawn any
// bigger: under half its height, so a 1080 line screen keeps the menu as it
// always was, 1440 lines draw it at 125% and 2160 at 150%, which is what
// was asked for; and most of its width, which only a screen far wider than
// it is high runs out of first.
var A_MENU_TAKES_OF_THE_SCREEN_HIGH = 0.45;
var A_MENU_TAKES_OF_THE_SCREEN_WIDE = 0.6;

// The biggest size the screen has room for, and never smaller than the menu
// as it is: on a screen too small even for that there is nothing smaller.
// roomWide and roomHigh are what the screen has, the menu's own are 760 by
// 480, given so that nothing here names the page.
function howBigTheMenuIsDrawn(roomWide, roomHigh, menuWide, menuHigh) {
    var size = A_MENU_IS_DRAWN_AT[0], at, each;

    for (at = 1; at < A_MENU_IS_DRAWN_AT.length; at++) {
        each = A_MENU_IS_DRAWN_AT[at];

        if (menuWide * each <= roomWide * A_MENU_TAKES_OF_THE_SCREEN_WIDE && menuHigh * each <= roomHigh * A_MENU_TAKES_OF_THE_SCREEN_HIGH) {
            size = each;
        }
    }

    return size;
}

// So far on the menu drawn at a size, as so far in the menu's own pixels:
// what the page reads off the screen, turned back into what it is in.
function inTheMenusOwnPixels(onTheScreen, size) {
    return size > 0 ? onTheScreen / size : onTheScreen;
}
