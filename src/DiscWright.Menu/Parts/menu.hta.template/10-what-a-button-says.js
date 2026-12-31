// Which screen is showing, and of which game.
function theScreenShowing() {
    var screens = ["chooserScreen", "whereScreen"], at;

    // The versions behind a button are a screen of their own to the keys.
    if (versionsShown && document.getElementById("chooserScreen").style.display !== "none") {
        return "versions of " + versionsShown;
    }

    for (at = 0; at < screens.length; at++) {
        if (document.getElementById(screens[at]).style.display !== "none") {
            return screens[at];
        }
    }

    return "game " + showing;
}

// A button's id, or that of the words inside it, to find it by again when the
// list it is in has been drawn anew. Empty when it has neither.
function theNameOfAButton(button) {
    return button.id || (button.firstChild && button.firstChild.id) || "";
}

function theButtonNamed(name) {
    var found = name ? document.getElementById(name) : null;

    while (found && found.tagName && !theKeysReach(found.tagName, found.className, found.id)) {
        found = found.parentNode;
    }

    return found && found.tagName && found.offsetWidth > 0 ? found : null;
}

// After a press the screen may be another one: the keys go to the button
// asked for when it is on screen, or else the first of the new screen, so the
// next arrow is not a step from somewhere no longer there.
//
// NEVER ONTO EXIT, and never onto another button of the same screen. Copying
// a set's discs leaves Exit the only live button for a moment, so a second
// Enter on "Copy and install" closed the menu and took the copy with it; and
// an add-on's list is drawn anew when one starts, so a second Enter on an
// add-on pressed Play. With nowhere to go the keys are nowhere, and the next
// arrow starts from the top.
function afterAPress(rather, screen, name) {
    window.setTimeout(function () {
        var buttons, at, again;

        if (keys.at && keys.at.offsetWidth > 0) {
            return;
        }

        if (rather && rather.offsetWidth > 0 && canBePressed(rather)) {
            theKeysGoTo(rather, false);
            bringIntoSight(rather);
            return;
        }

        again = theButtonNamed(name);

        if (again) {
            theKeysGoTo(again, false);
            return;
        }

        buttons = screen === theScreenShowing() ? [] : theButtonsShowing();

        for (at = 0; at < buttons.length; at++) {
            if (canBePressed(buttons[at]) && mayBeLandedOn(buttons[at].tagName, buttons[at].id)) {
                theKeysGoTo(buttons[at], false);
                return;
            }
        }

        theKeysGoTo(null, false);
    }, 0);
}

// What the one big button says, kept as the menu's own words so that words
// chosen for it can be put on again whenever the design changes, and shown
// in those words. See inTheWordsChosen.
function sayOnTheBigButton(says) {
    var button = document.getElementById("doIt");

    button.setAttribute("data-own", says);
    button.innerText = inTheWordsChosen(says, DESIGN ? DESIGN.words : null);
    button.style.textTransform = asItWasTyped(theWordsWereChosen(says, DESIGN ? DESIGN.words : null));

    // Uninstall is offered when this button says the game is on the machine.
    theUninstallButtonFollows(says);
}

// Every button of the menu's own in the words chosen for it, or its own
// again when none are: at the start, and each time the design is worn.
function putTheWordsOn() {
    var words = DESIGN ? DESIGN.words : null, id, button, own;

    for (id in THE_BUTTONS_OWN_WORDS) {
        button = document.getElementById(id);

        // Words somebody chose are written as they typed them, and the
        // menu's own in its capitals: see theWordsWereChosen.
        if (button) {
            button.innerText = inTheWordsChosen(THE_BUTTONS_OWN_WORDS[id], words);
            button.style.textTransform = asItWasTyped(theWordsWereChosen(THE_BUTTONS_OWN_WORDS[id], words));
        }
    }

    button = document.getElementById("doIt");
    own = button ? button.getAttribute("data-own") : null;

    if (own) {
        button.innerText = inTheWordsChosen(own, words);
        button.style.textTransform = asItWasTyped(theWordsWereChosen(own, words));
    }

    // The heading typed on the page that arranges, and the screen showing it
    // headed again. Only there: a disc's design never carries one.
    if (DESIGN && typeof DESIGN.menuHeading === "string" && DISC.look) {
        DISC.look.heading = DESIGN.menuHeading.length > 0 ? DESIGN.menuHeading : null;

        if (document.getElementById("chooserScreen").style.display !== "none") {
            headTheChooser();
        } else if (DISC.games.length < 2 && DISC.games.length > 0) {
            headTheMainMenu("gameName", DISC.games[0].name, true);
        }
    }
}

