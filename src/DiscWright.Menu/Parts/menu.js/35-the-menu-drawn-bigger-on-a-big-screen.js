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
// The screen is measured as the page sees it, which is in the screen's own
// pixels whatever Windows' scaling is: Windows leaves a menu's window alone,
// so nothing is made bigger twice. Measured on the test machine, 23 December
// 2026: 1920 by 1200 at 100, 125 and 150%. So the menu follows the scaling
// by itself, see howBigTheMenuOpens: at 150% it was two thirds the size of
// everything else on the screen.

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

// How much bigger Windows is told to draw everything, from the dots an inch
// the page is told of: 96 of them at 100%. 1 when it is told nothing.
function howMuchWindowsScales(dotsAnInch) {
    var scaling = Number(dotsAnInch) / 96;

    return scaling >= 1 && scaling <= 5 ? scaling : 1;
}

// What a window's frame takes at 100% scaling, across and down, a little
// over the 16 by 39 measured. Windows draws it bigger by its scaling.
var A_FRAME_TAKES_WIDE = 16;
var A_FRAME_TAKES_HIGH = 40;

// How big a disc's menu opens: as big as Windows draws everything else, by
// the sizes a menu has and only where the whole of it is on the screen, or
// as big as a big screen has room for, whichever is more. Never one on top
// of the other: a 4K screen at 200% has a menu at 200%. The owner, 23
// December 2026: "make the menu grow with Windows' scaling".
function howBigTheMenuOpens(roomWide, roomHigh, scaling, menuWide, menuHigh) {
    var size = howBigTheMenuIsDrawn(roomWide, roomHigh, menuWide, menuHigh), at, each;

    for (at = 0; at < A_MENU_IS_DRAWN_AT.length; at++) {
        each = A_MENU_IS_DRAWN_AT[at];

        // A hundredth, since a scaling may come out a hair under its step.
        if (each > size && each <= scaling + 0.01 && theWholeMenuFits(each, roomWide, roomHigh, scaling, menuWide, menuHigh)) {
            size = each;
        }
    }

    return size;
}

// Whether a menu drawn that big is on the screen whole, its frame and all.
function theWholeMenuFits(size, roomWide, roomHigh, scaling, menuWide, menuHigh) {
    return menuWide * size + A_FRAME_TAKES_WIDE * scaling <= roomWide && menuHigh * size + A_FRAME_TAKES_HIGH * scaling <= roomHigh;
}

// ------------------------------------------- a size somebody chose
//
// xniwo, discwright#98, 25 December 2026: "to be able to zoom in or out to
// set their preferred default resolution for their menu", and "Perhaps even
// a hotkey on a finished menu could be used to scale in or out on any
// monitor from the default background size of 760x480 up to the maximum
// suitable for the system running".

// Every size a menu can be given by somebody, in hundreds: more of them than
// a screen chooses from by itself, up to what a 4K one has room for.
var SIZES_A_MENU_IS_GIVEN = [100, 125, 150, 200, 250, 300, 400];

// The size a design says its menu opens at, in hundreds, or 0, which is by
// the screen. Anything but one of the sizes is by the screen too.
function theSizeADesignOpensAt(given) {
    var at;

    for (at = 0; at < SIZES_A_MENU_IS_GIVEN.length; at++) {
        if (SIZES_A_MENU_IS_GIVEN[at] === given) {
            return given;
        }
    }

    return 0;
}

// How big a menu opens that was told how big: that, or the biggest under it
// that is on this screen whole, and on a screen too small for any of them the
// menu as it is. Told nothing, by the screen as ever.
function howBigItOpensWhenTold(told, roomWide, roomHigh, scaling, menuWide, menuHigh) {
    var size = SIZES_A_MENU_IS_GIVEN[0] / 100, at, each;

    if (!theSizeADesignOpensAt(told)) {
        return howBigTheMenuOpens(roomWide, roomHigh, scaling, menuWide, menuHigh);
    }

    for (at = 0; at < SIZES_A_MENU_IS_GIVEN.length; at++) {
        each = SIZES_A_MENU_IS_GIVEN[at] / 100;

        if (each * 100 <= told && theWholeMenuFits(each, roomWide, roomHigh, scaling, menuWide, menuHigh)) {
            size = each;
        }
    }

    return size;
}

// The next size up or down from the one it is, whatever that is: Windows may
// have made it one between two. Up, only what is on the screen whole. Down,
// never under the menu as it is. The size it is when there is no other.
function theNextSizeOfTheMenu(size, up, roomWide, roomHigh, scaling, menuWide, menuHigh) {
    var at, each, found = size;

    for (at = 0; at < SIZES_A_MENU_IS_GIVEN.length; at++) {
        each = SIZES_A_MENU_IS_GIVEN[at] / 100;

        if (up && each > size + 0.01 && theWholeMenuFits(each, roomWide, roomHigh, scaling, menuWide, menuHigh)) {
            return each;
        }

        if (!up && each < size - 0.01) {
            found = each;
        }
    }

    return found;
}

// What a key with Ctrl held does to the size: bigger, smaller, or back to
// the one it opened at, as in every browser. Nothing for any other, nor with
// Alt held as well, which is how some keyboards write their other letters.
function whatAKeyDoesToTheSize(key, ctrl, alt) {
    if (!ctrl || alt) {
        return "";
    }

    return key === 187 || key === 107 ? "bigger" : key === 189 || key === 109 ? "smaller" : key === 48 || key === 96 ? "back" : "";
}

// Where a window that grows or shrinks goes, across or down: about its own
// middle, and not past the edge of the screen it is on. One on another
// screen than the first is only kept about its middle, since the page is
// told of no screen but the first.
function whereAGrownWindowGoes(from, long, nowLong, room) {
    var middle = from + long / 2, to = Math.round(middle - nowLong / 2);

    return middle < 0 || middle > room ? to : Math.max(0, Math.min(room - nowLong, to));
}

// Whether something else made the window another size from the one the
// page asked for: inside, it is more than a rounded pixel or two from it.
// Nobody can, since a menu's window has a thin border and no maximise
// button, so it is Windows: the screen's scaling or its size changed with
// the menu open. A window with nothing inside, minimised, is left alone.
//
// xniwo, discwright#98, 20 December 2026: "If I deliberately change display
// scaling or resolution whilst DW is open I noticed it can breaks it
// visually with partial content of black areas within a DW window." Seen on
// the test machine the same day: changed to 150% with a menu open, its
// window stayed as it was on the screen, but the page measured its inside
// as 1148 by 740 and drew the menu, still 760 by 480, in one corner of it.
function theWindowWasMadeAnotherSize(insideWide, insideHigh, askedWide, askedHigh) {
    return insideWide > 0 && insideHigh > 0 && (Math.abs(insideWide - askedWide) > 2 || Math.abs(insideHigh - askedHigh) > 2);
}

// The size that fills such a window: the menu, its own 760 by 480, as big
// as the inside has room for by whichever way it has less, so that the
// whole menu is in it. Kept between half and four times, whatever was
// measured.
function theSizeThatFillsIt(insideWide, insideHigh, menuWide, menuHigh) {
    var filling = Math.min(insideWide / menuWide, insideHigh / menuHigh);

    return Math.max(0.5, Math.min(4, filling));
}

// So far on the menu drawn at a size, as so far in the menu's own pixels:
// what the page reads off the screen, turned back into what it is in.
function inTheMenusOwnPixels(onTheScreen, size) {
    return size > 0 ? onTheScreen / size : onTheScreen;
}
