// How far a list has to scroll to bring a button into sight: negative up,
// positive down, nothing when it is already wholly in sight. The edges are
// where each is on the screen. A button taller than the list is brought to
// the list's top.
//
// Only the list moves. Asked to show the button itself, the page scrolled
// whatever would scroll, the whole page among them, which shifts the menu out
// of its own window although the page says it has no scrollbar.
function howFarToScroll(buttonTop, buttonBottom, listTop, listBottom) {
    if (buttonTop < listTop || buttonBottom - buttonTop > listBottom - listTop) {
        return buttonTop - listTop;
    }

    if (buttonBottom > listBottom) {
        return buttonBottom - listBottom;
    }

    return 0;
}

// Which of the page's ways back is pressed by Esc or Backspace: the first of
// them that is on screen and can be pressed, or -1. On the list of games
// there is none, and going back from there is nothing: Exit is a button of
// its own, and a key that closed the menu by accident would be a worse thing
// than one that did nothing.
function theWayBack(showing, pressable) {
    var at;

    for (at = 0; at < showing.length; at++) {
        if (showing[at] && pressable[at]) {
            return at;
        }
    }

    return -1;
}

// Opens a manual: one file is started with whatever reads it, and a folder,
// which is what a game with several manuals has, is shown in Explorer.
function openAManual(where) {
    if (where && String(where).length > 0 && isAFolder(where)) {
        return openTheFolder(where);
    }

    return startIt(where, "");
}

// Opens a folder in Explorer. Same shape, same reason.
function openTheFolder(where) {
    var preview = whyNothingRuns();

    if (preview) {
        return preview;
    }

    if (!where || String(where).length === 0) {
        return "There is no folder on this disc for that button to open.";
    }

    // Explorer handed a folder that does not exist opens the person's
    // Documents instead, without a word. The owner pressed Extras on disc 2
    // on 2026-11-10 and got his own Documents, "opening something random,
    // which makes no sense". Looked for first, and said plainly.
    if (thereIsNo(where, true)) {
        return "That folder is not where the menu expected it: " + where;
    }

    try {
        new ActiveXObject("WScript.Shell").Run('explorer.exe "' + where + '"', 1, false);
        return null;
    } catch (wrong) {
        return "That folder would not open: " + where + " (" + wrong.message + ")";
    }
}

// Where to offer to copy a game to.
//
// Under the person's own profile, because a game copied somewhere they cannot
// write to is a game that half copies and then stops, and because a game run
// from a folder it cannot write to cannot save, which is the whole reason it
// is being copied off the disc in the first place.
function whereToCopyTo(home, name) {
    return onTheDisc(onTheDisc(String(home || ""), "Games"), folderNameFor(name));
}

// A game's name as a folder Windows will make.
//
// On its own because two places need it and only one of them had it: the
// suggestion above tidied the name, and the folder actually made from the
// one somebody picked did not, so a game with a colon in its name, which is
// most of the ones with a subtitle, could not be copied off the disc at all.
function folderNameFor(name) {
    var tidy = String(name || "Game").replace(/[\/:*?"<>|]/g, " ");

    // Trailing dots and spaces are legal in a string and not in a folder name.
    while (tidy.length > 0 && (tidy.charAt(tidy.length - 1) === "." || tidy.charAt(tidy.length - 1) === " ")) {
        tidy = tidy.substring(0, tidy.length - 1);
    }

    if (tidy.length === 0) {
        tidy = "Game";
    }

    return tidy;
}

// How big to make the window so that all of the stage shows.
//
// resizeTo sets the OUTER size, frame and title bar included, so a window
// asked to be 480 tall has a client area 480 less the title bar, and the
// bottom of a 480 tall stage is under the frame. Measured on a real disc at
// about 38 pixels, which was enough to hide anything at the bottom of the
// panel. Handed what the page is and what it wants, this says what to ask
// for: the difference added on, and never less than was asked for, because
// a client area already bigger than the stage is nothing to shrink.
function sizeToShowAllOf(wantedWidth, wantedHeight, clientWidth, clientHeight) {
    var dw = wantedWidth - clientWidth;
    var dh = wantedHeight - clientHeight;

    if (dw < 0) {
        dw = 0;
    }

    if (dh < 0) {
        dh = 0;
    }

    return { width: wantedWidth + dw, height: wantedHeight + dh };
}

