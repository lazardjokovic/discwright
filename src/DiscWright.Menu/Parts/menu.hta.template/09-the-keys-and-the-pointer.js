// ---------------------------------------------------------------- the keys
//
// What a key does is decided in menu.js (whatAKeyDoes, theNextButton,
// theWayBack), where cscript checks it. Here is only finding the buttons on
// screen and drawing which one the keys are on.

// Where the keys are, and whether that has been drawn yet. Not until a key is
// used, or the pointer is on a button: see thePointerIsOn.
var keys = { at: null, shown: false };

// The buttons on the screen showing, in the order the keys visit them: the
// list's, top to bottom as the page draws them, and then the small buttons in
// the corner, minimise and close last. Without the small buttons a disc whose
// manual was only a small button had no way to it from the keyboard: found
// checking 2.0.7 against xniwo's comments, discwright#98, 2 December 2026.
function theButtonsShowing() {
    var all = document.getElementsByTagName("a"), onScreen = [], at, corner;

    for (at = 0; at < all.length; at++) {
        if (theKeysReach(all[at].tagName, all[at].className, all[at].id) && all[at].offsetWidth > 0) {
            onScreen.push(all[at]);
        }
    }

    for (at = 0; at < SMALL_BUTTONS_THE_KEYS_REACH.length; at++) {
        corner = document.getElementById(SMALL_BUTTONS_THE_KEYS_REACH[at]);

        if (corner && corner.offsetWidth > 0) {
            onScreen.push(corner);
        }
    }

    return onScreen;
}

// A dead button cannot be pressed, and nor can the check while it is running.
function canBePressed(button) {
    var classes = " " + button.className + " ";

    return classes.indexOf(" dead ") < 0 && classes.indexOf(" busy ") < 0;
}

// The keys go to a button, and it shows when they have been used. Heard when
// somebody moved them there, by a key or by the pointer, and only onto a
// button that presses: not when a new screen puts them on its first button,
// which the press before it already made a sound for.
//
// MARKED BY AN ATTRIBUTE, NOT A CLASS. The page sets a button's whole class
// again in seventeen places, the music's button on every press and the
// check's while it works among them, and each of those wiped a class of
// "here" while the keys stayed on that button with nothing to show it.
function theKeysGoTo(button, heard) {
    if (keys.at && keys.at !== button) {
        keys.at.removeAttribute("data-keys");
    }

    // The name that was running goes back where it was. A name runs only on
    // a button somebody went to, with the pointer or the arrows: not on the
    // one the keys are put on after a press.
    if (button !== keys.at || !heard) {
        aNameRuns.stop();
    }

    if (heard && button && button !== keys.at && canBePressed(button)) {
        sound(sounds.move);
    }

    keys.at = button;

    if (button && keys.shown) {
        button.setAttribute("data-keys", "here");
    }

    if (heard && button) {
        aNameRuns.start(button);
    }
}

// What runs a name too long for its button: see aNameRunner.
var aNameRuns = aNameRunner(
    function (does, ms) { return window.setInterval(does, ms); },
    function (timer) { window.clearInterval(timer); },
    function () { return new Date().getTime(); },
    function (words) { return { wide: howWideThePageSays(words), room: words.clientWidth }; });

// Where the pointer last was, to tell a pointer that moved from a page that
// changed under a pointer standing still.
var lastPointer = { x: -1, y: -1 };

// The pointer moved. Only a real move counts: a screen drawn under a pointer
// left resting on the list told the page the pointer was over whichever
// button appeared there, and the keys, just sent back to the game they had
// left, jumped to that one instead.
function theMouseMoved(x, y, element) {
    if (x === lastPointer.x && y === lastPointer.y) {
        return;
    }

    lastPointer.x = x;
    lastPointer.y = y;
    theMouseIsOver(element);
}

// The ring goes to the button the pointer is on, and off the one it left
// unless a key has been used, when it stays where the keys are. Which one
// is menu.js's to say (whichButtonIsRinged). Told only when the pointer
// really moved, so a button drawn under a pointer standing still is not
// ringed for it.
function thePointerIsOn(button) {
    var ringed = whichButtonIsRinged(keys.shown, keys.at, button);

    if (keys.at && keys.at !== ringed) {
        keys.at.removeAttribute("data-keys");
    }

    if (ringed) {
        ringed.setAttribute("data-keys", "here");
    }
}

// The mouse on a button moves the keys there too, so the arrows carry on
// from wherever the pointer left them.
function theMouseIsOver(element) {
    while (element && element.tagName && !theKeysReach(element.tagName, element.className, element.id)) {
        element = element.parentNode;
    }

    thePointerIsOn(element && element.tagName ? element : null);

    // Off every button, a name that was running goes back where it was. The
    // keys stay where they were, for the arrows to carry on from.
    if (!element || !element.tagName) {
        aNameRuns.stop();
        return;
    }

    // Back on the button the keys never left, its name runs again.
    if (element !== keys.at) {
        theKeysGoTo(element, true);
    } else {
        aNameRuns.start(element);
    }
}

// A key, from the page. True when the menu dealt with it, so the page does
// nothing more with it: Backspace would otherwise be a step back through the
// page's own history, and Enter a second press of a button Tab had reached.
function aKeyWasPressed(keyCode, repeated) {
    var does = whatAKeyDoes(keyCode);
    var buttons, pressable = [], ofTheList = [], from = -1, at, next, ways, screen, name;

    if (does === "") {
        return false;
    }

    // Held down, the arrows go on moving, and Home and End are where they
    // were going already. Enter and Esc press once: held a
    // moment too long, Enter opened a game and then started its installer.
    if (repeated && (does === "press" || does === "back")) {
        return true;
    }

    screen = theScreenShowing();

    buttons = theButtonsShowing();

    for (at = 0; at < buttons.length; at++) {
        pressable.push(canBePressed(buttons[at]));
        ofTheList.push(isAButtonOfTheList(buttons[at].tagName, buttons[at].className));

        if (buttons[at] === keys.at) {
            from = at;
        }
    }

    if (does === "back") {
        ways = [document.getElementById("whereCancel"), document.getElementById("back"), document.getElementById("chooserBack")];
        next = theWayBack(
            [!!ways[0] && ways[0].offsetWidth > 0, !!ways[1] && ways[1].offsetWidth > 0, !!ways[2] && ways[2].offsetWidth > 0],
            [!!ways[0] && canBePressed(ways[0]), !!ways[1] && canBePressed(ways[1]), !!ways[2] && canBePressed(ways[2])]);

        if (next >= 0) {
            ways[next].click();
            afterAPress(theRowOfTheGameLeft(), screen, "");
        }

        return true;
    }

    if (does === "press") {
        // A button reached with Tab, and still on screen, the page presses
        // itself, as it always did.
        if (aButtonHasTheFocus()) {
            return false;
        }

        // Back pressed with Enter lands where Esc does, on the game left;
        // anything else that changes the screen finds the row hidden and
        // goes to the new screen's first button.
        if (from >= 0 && pressable[from]) {
            name = theNameOfAButton(keys.at);
            keys.at.click();
            afterAPress(theRowOfTheGameLeft(), screen, name);
        }

        return true;
    }

    keys.shown = true;
    next = does === "first" || does === "last"
        ? theButtonAtAnEnd(pressable, ofTheList, does === "last")
        : theNextButton(pressable, from, does === "up" ? -1 : 1);

    if (next >= 0) {
        // A button clicked keeps the focus, and Enter would press that one
        // rather than the one the arrows went to.
        if (aButtonHasTheFocus()) {
            document.activeElement.blur();
        }

        theKeysGoTo(buttons[next], true);
        bringIntoSight(buttons[next]);
    }

    return true;
}

// The list's row of the game whose screen was showing, for going back to it:
// back on the list, the keys are where they were before the game was opened,
// as in a game's own menu. On the main menu that is the button of its
// versions, when it is behind one.
function theRowOfTheGameLeft() {
    var under = versionsShown ? "" : whichListAGameIsOn(DISC.games, showing);
    var row = document.getElementById("gameRow" + (under ? theVersionsUnder(DISC.games, under)[0] : showing));

    return row ? row.parentNode : null;
}

function aButtonHasTheFocus() {
    var focused = document.activeElement;

    return !!focused && focused.tagName === "A" && focused.offsetWidth > 0;
}

// Scrolls the list a button is in, and only that, until the button is in
// sight: see howFarToScroll.
function bringIntoSight(button) {
    var list = button.parentNode, edges, its;

    while (list && list.id !== "gameList" && list.id !== "addOns" && list.id !== "underAll") {
        list = list.parentNode;
    }

    if (!list || list.scrollHeight <= list.clientHeight) {
        return;
    }

    edges = list.getBoundingClientRect();
    its = button.getBoundingClientRect();
    list.scrollTop += Math.round(inTheMenusOwnPixels(howFarToScroll(its.top, its.bottom, edges.top, edges.bottom), DRAWN_AT));
}

