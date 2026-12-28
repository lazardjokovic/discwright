// ===========================================================================
// The keyboard.
//
// Arrow keys move between the buttons, Enter presses one, and Esc or
// Backspace goes back: xniwo, discwright#98, 30 November 2026, "control the
// menu with arrow keys and enter", a retro way to work a disc's menu. On
// every disc, with no option, and the mouse works as it always did. Here the
// deciding, which cscript can check; the page does the drawing.
// ===========================================================================

// What a key does: "up", "down", "first", "last", "press", "back", or "" for
// a key the menu leaves alone, Tab among them, which still walks the page as
// Windows does. Home and End did nothing until a disc of fourteen games was
// burned on 16 December 2026: with a long list, the top and the bottom were
// thirteen presses of an arrow away.
function whatAKeyDoes(keyCode) {
    switch (keyCode) {
        case 38:
            return "up";
        case 40:
            return "down";
        case 36:
            return "first";
        case 35:
            return "last";
        case 13:
            return "press";
        case 27:
        case 8:
            return "back";
        default:
            return "";
    }
}

// Whether a key would have the engine load the page again: F5, by itself or
// with Ctrl. A menu that did forgot what it was in the middle of, an install
// among them, and the arranging page everything that could be undone. xniwo,
// discwright#98, 28 December 2026.
function aKeyWouldLoadThePageAgain(keyCode) {
    return keyCode === 116;
}

// The small buttons the keys can go to, in the order they visit them, after
// the list's: the music, the check, the disc's manual and extras, opening
// the disc, and the window's own minimise and close.
var SMALL_BUTTONS_THE_KEYS_REACH = ["mute", "sums", "discManual", "discExtras", "openDisc", "tuck", "shut"];

// Which button wears the ring: the one the pointer is on, and otherwise the
// one the keys are on, once a key has been used. Neither, on a menu nobody
// has touched, which looks as it always did.
//
// The pointer on a button moved the keys there and made their sound, and
// drew nothing until a key had been used: a menu with sounds, worked by the
// mouse alone, clicked from button to button with nothing to show which.
// xniwo, discwright#98, 20 December 2026: "perhaps the border of any button
// could appear when you hover over a menu option with the mouse".
function whichButtonIsRinged(keysWereUsed, whereTheKeysAre, whatThePointerIsOn) {
    if (whatThePointerIsOn) {
        return whatThePointerIsOn;
    }

    return keysWereUsed && whereTheKeysAre ? whereTheKeysAre : null;
}

// Whether the keys can go to something on the page: a button of the list, or
// one of the small buttons. Not the words inside a button, nor a link that
// is only text.
function theKeysReach(tagName, className, id) {
    var at;

    if (tagName === "A" && (" " + String(className || "") + " ").indexOf(" btn ") >= 0) {
        return true;
    }

    for (at = 0; at < SMALL_BUTTONS_THE_KEYS_REACH.length; at++) {
        if (id === SMALL_BUTTONS_THE_KEYS_REACH[at]) {
            return true;
        }
    }

    return false;
}

// Whether the keys may land on a button by themselves, when a screen has just
// changed under them: a button of the list, and never Exit. A second press
// of Enter must not close the menu, nor work the small buttons.
function mayBeLandedOn(tagName, id) {
    return tagName === "A" && id !== "chooserExit" && id !== "gameExit";
}

// Which button the keys go to next, as a place in the list of the buttons on
// screen, or -1 when none can be pressed.
//
// pressable says, button by button, whether it can be pressed. A dead button
// is passed over, because landing on one is a key press that does nothing.
// From nowhere, down starts at the top and up at the bottom; past either end
// it comes round to the other, the way a game's own menu does.
function theNextButton(pressable, from, step) {
    var count = pressable.length;
    var at, tried;

    if (count === 0) {
        return -1;
    }

    at = from >= 0 && from < count ? from : (step > 0 ? -1 : count);

    for (tried = 0; tried < count; tried++) {
        at = (at + step + count) % count;

        if (pressable[at]) {
            return at;
        }
    }

    return -1;
}

// Which button Home or End goes to, as a place in the list of the buttons on
// screen, or -1 when there is none: the first or the last button of the list
// that can be pressed. Never a small button of the corner, which come after
// the list's in that order, or End on every menu would land on the cross that
// closes it.
function theButtonAtAnEnd(pressable, ofTheList, last) {
    var at;

    if (last) {
        for (at = pressable.length - 1; at >= 0; at--) {
            if (pressable[at] && ofTheList[at]) {
                return at;
            }
        }

        return -1;
    }

    for (at = 0; at < pressable.length; at++) {
        if (pressable[at] && ofTheList[at]) {
            return at;
        }
    }

    return -1;
}

// Whether a button on screen is one of the list's, not a small one of the
// corner: the list's are the links that wear the button's own class.
function isAButtonOfTheList(tagName, className) {
    return tagName === "A" && (" " + String(className || "") + " ").indexOf(" btn ") >= 0;
}

