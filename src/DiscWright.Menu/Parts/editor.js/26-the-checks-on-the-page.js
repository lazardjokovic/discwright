// ------------------------------------------------------------ the checks
//
// The rules are at the top of this file (whatSitsOnWhat, whatRunsOffTheMenu,
// whatTheChecksSay). Here is measuring the parts on the page.

// The parts the checks hold against each other: those that can be pressed
// or read. Not the panel, the border or a picture, which the others are
// meant to sit on, and not the buttons, which are the list's and the
// others' looks rather than a place. Exit only with a place of its own:
// with the others it is in their box, see edCheckThisScreen.
function edPartsToCheck(whileTheLineIsSaid) {
    var parts = [], tidy = theDesignOf(DISC, true), at;

    parts.push({ name: "heading", box: theBoxAround(edHeadings()) });
    parts.push({ name: "list", box: edTheListAsItShows() });
    parts.push({ name: "actions", box: edActions() });

    if (theDesign().exit) {
        parts.push({ name: "exit", box: edExit() });
    }

    // The line the disc talks on, where it is while it speaks: a disc at
    // rest shows none, and the first anybody saw of it was over a button.
    // Only among parts measured while it speaks: see onlyWhatTheLineIsIn.
    if (whileTheLineIsSaid) {
        parts.push({ name: "line", box: edTheLineForTheChecks() });
    }

    // A bar of the menu's own, where it was put. The list's own is part of
    // the list.
    if (theDesign().bar) {
        parts.push({ name: "bar", box: edTheBar() });
    }

    // Only what this disc shows, faded ones or not: the checks are about the
    // disc in hand.
    parts.push({ name: "corner", box: theBoxAround(edCornerButtons(true)) });
    parts.push({ name: "windowButtons", box: theBoxAround(edWindowButtons()) });

    for (at = 0; at < ICONS_OF_A_MENU.length; at++) {
        if (anIconSitsApart(tidy, ICONS_OF_A_MENU[at].id)
            && (ICONS_OF_A_MENU[at].ofTheWindow || !edIsFaded(ICONS_OF_A_MENU[at].name))) {
            parts.push({ name: "icon." + ICONS_OF_A_MENU[at].name, box: edBoxOf(el(ICONS_OF_A_MENU[at].id)) });
        }
    }

    return parts;
}

// What the checks find on the screen showing. Exit is held against every
// other part, and when it is with Manual, Extras and Back, not against
// their box, which it is in.
function edCheckThisScreen() {
    var parts = edPartsToCheck(false), exit = [{ name: "exit", box: edExit() }], at, said;

    for (at = 0; at < parts.length; at++) {
        if (parts[at].name !== "exit" && !(parts[at].name === "actions" && !theDesign().exit)) {
            exit.push(parts[at]);
        }
    }

    // And once more while the disc is saying something, for the line alone:
    // every part where it stands then, Exit among them.
    said = edWhileTheLineSays(edTheWordsTheChecksMeasureBy(), function () {
        var all = edPartsToCheck(true), line = null, each;

        for (each = 0; each < all.length; each++) {
            line = all[each].name === "line" ? all[each] : line;
        }

        return { parts: all, exit: [{ name: "exit", box: edExit() }, line] };
    });

    return {
        on: whatSitsOnWhat(parts).concat(onlyWhatTheLineIsIn(whatSitsOnWhat(said.parts))),
        off: whatRunsOffTheMenu(parts, arranging.outside).concat(onlyWhatTheLineIsIn(whatRunsOffTheMenu(said.parts, arranging.outside))),
        exitOn: whatSitsOnWhat(exit).concat(whatSitsOnWhat(said.exit)),
        exitOff: whatRunsOffTheMenu([exit[0]], arranging.outside)
    };
}

// What the checks find on the install page of the game showing, a game a
// set gathers off its discs: whether it runs off the menu, and what of the
// small buttons and the window's own sits on it. Or nothing when the page
// could not be drawn here.
//
// The page is drawn in the panel in place of the game's buttons, its own
// words in it, and the panel does not cut off what runs past its foot. So
// a panel arranged short enough for Install and Play ran the install page's
// words and buttons off the menu, and the checks, which drew only the main
// menu and the games' screens, said it was fine. Seen on the test machine
// before 2.1.0; asked whether the checks measured it, the code said no.
// The panel makes room for the page since 23 December 2026, see
// thePanelWhileItAsks, so what is found now is a page taller than the menu,
// or one that sits on something.
//
// Drawn as this machine would draw it, with this machine's folder and room
// on that drive, which is what words of that length look like. Put away
// again before anything is painted, as the other screens are.
function edCheckTheInstallPage() {
    var parts = edPartsToCheck(false), still = el("stillWanted").style.display, around = [], page, kids, at, on = [], each;

    try {
        showWhere();
    } catch (cannotDraw) {
        putAwayWhatWasAsked();
        el("gameScreen").style.display = "block";
        el("stillWanted").style.display = still;
        return null;
    }

    // Each of what is in it, since a heading put somewhere of its own takes
    // the page's heading with it.
    kids = el("whereScreen").children;

    for (at = 0; at < kids.length; at++) {
        around.push(edBoxOf(kids[at]));
    }

    page = { name: "installPage", box: theBoxAround(around) };

    putAwayWhatWasAsked();
    el("gameScreen").style.display = "block";
    el("stillWanted").style.display = still;

    // Only what stays where it is on every screen: the game's own parts are
    // not on this page.
    for (at = 0; at < parts.length; at++) {
        if (parts[at].name === "corner" || parts[at].name === "windowButtons" || parts[at].name.indexOf("icon.") === 0) {
            each = whatSitsOnWhat([page, parts[at]]);

            if (each.length > 0) {
                on.push({ one: "installPage", other: parts[at].name });
            }
        }
    }

    return { off: whatRunsOffTheMenu([page], arranging.outside), on: on };
}

// What the checks find on every screen the disc has: the main menu, when
// it has one, and every game's. Each game has its own name over its own
// buttons, and not as many of them: a part clear of the first game's
// Install and Play may sit on those of a game whose name runs to two lines,
// or that has add-ons. Each screen is drawn, measured, and the one showing
// put back before anything is painted, so nobody sees the others go by.
function edWhatTheChecksFind() {
    var chooser = theScreenShowing() === "chooserScreen", found = { chooser: null, games: [], installs: [] }, at, install;

    if (DISC.games.length > 1) {
        showChooser();
        wearTheDesign();
        found.chooser = edCheckThisScreen();
    }

    for (at = 0; at < DISC.games.length; at++) {
        showGame(at);
        wearTheDesign();
        found.games.push(edCheckThisScreen());

        // And the install page of a game a set gathers off its discs.
        if (SET && whereItIs() === "gathered") {
            install = edCheckTheInstallPage();

            if (install) {
                install.game = at;
                found.installs.push(install);
            }
        }
    }

    if (chooser) {
        showChooser();
    } else {
        showGame(edTheGameShown());
    }

    wearTheDesign();

    // Drawing each screen put the line's example away with whatever a
    // screen had said, and the message chosen was a dashed box round
    // nothing once the checks had run: seen on the test machine.
    edShowTheLineWhileItIsChosen();
    return found;
}

// Which game's screen is shown when a game's is: the first game's, until
// a check's Show goes to another's.
function edTheGameShown() {
    return arranging.game > 0 && arranging.game < DISC.games.length ? arranging.game : 0;
}

// The words that are this disc's own, for the checks: see whatTheChecksSay.
// A game's first button says Install until it is installed and Play after,
// unless it is a folder of files nobody picked a program out of, which says
// Open once it is installed, or a game of a set, which says how many discs,
// and the checks call its buttons what they are.
function edTheChecksWords() {
    var installers = !SET, at, game;

    for (at = 0; at < DISC.games.length; at++) {
        game = DISC.games[at];

        if (whatToDoWith(game, false) !== "Install"
                || (isAFolderOfFiles(game) && !(game.plays && String(game.plays).length > 0))) {
            installers = false;
        }
    }

    return {
        part: edNameInASentence,
        game: function (index) { return DISC.games[index].name; },
        list: installers ? "Install and Play" : "The game's own buttons",
        lists: installers ? "Install and Play" : DISC.games.length > 1 ? "Every game's own buttons" : "The game's own buttons"
    };
}

// A part's name in the middle of a sentence.
function edNameInASentence(part) {
    var icon = edIconNamed(part);

    if (icon) {
        return icon.name === "sound" ? "the sound button" : icon.name === "check" ? "the disc check button"
            : icon.name === "manual" ? "the disc's manual button" : icon.name === "extras" ? "the disc's extras button"
            : icon.name === "open" ? "the button that opens the disc" : icon.name === "minimise" ? "the minimise button" : "the close button";
    }

    return part === "heading" ? "the heading" : part === "list" ? "the list" : part === "corner" ? "the small buttons"
        : part === "windowButtons" ? "Close and minimise" : part === "exit" ? "Exit" : part === "line" ? "the disc's message"
        : part === "actions" ? edActionsWords().replace(/, ([^,]*)$/, " and $1") : part;
}

// How long after the last change the checks look again, in milliseconds.
// Measured in the real mshta on the test machine, 9 December 2026: every
// screen drawn and measured took 49 ms on a disc of one game, 78 on three
// and 116 on four with long names. Done on every change, an arrow key held
// down to nudge a part stuttered, and a disc of ten games would have been
// a quarter of a second each time.
var CHECK_AFTER = 400;

// The checks, in the tools: a line each, a tick or a cross and what it
// found, and on a cross a button that goes to the screen it is on and
// chooses the part. What they say is what they found last. They look
// again when what they go by has changed since: at once the first time,
// and afterwards once the changes have stopped coming, see edCheckSoon.
function edChecks() {
    var html = "";

    if (!arranging.checked) {
        edCheckNow();

        // And once more in a moment, for a font the page had not finished
        // reading when the menu was first measured.
        edCheckSoon();
    } else if (edWhatTheChecksGoBy() !== arranging.checkedFor) {
        edCheckSoon();
    }

    html += "<h3>Before it goes on a disc</h3>";
    html += "<div id=\"edChecksSay\">" + edWhatTheChecksSay() + "</div>";
    return html;
}

// What the checks found depends on: the design, and what the border cuts
// away. The look, and the games and their names, are the app's, and stay
// as they are while the menu is arranged.
function edWhatTheChecksGoBy() {
    return theDesignWritten(theDesign()) + "\n" + (arranging.outside ? arranging.outsideOf : "");
}

function edCheckNow() {
    arranging.checked = edWhatTheChecksFind();
    arranging.checkedFor = edWhatTheChecksGoBy();
}

// The checks looked at again once the changes have stopped coming: each
// one put off till CHECK_AFTER after the last.
function edCheckSoon() {
    if (arranging.checking) {
        window.clearTimeout(arranging.checking);
    }

    arranging.checking = window.setTimeout(edCheckAgain, CHECK_AFTER);
}

// And never while a drag is in hand, when the screens drawn and put back
// would be redrawn under the pointer that holds a part: put off again
// until it is let go. What they say is written into the tools where it
// was, and nothing else of them drawn again, so a box being typed in keeps
// what is being typed.
function edCheckAgain() {
    var says = el("edChecksSay");

    arranging.checking = null;

    if (arranging.held) {
        edCheckSoon();
        return;
    }

    edCheckNow();

    if (says) {
        says.innerHTML = edWhatTheChecksSay();
    }
}

// The lines, from what the checks found last, about the screen showing.
function edWhatTheChecksSay() {
    var lines = whatTheChecksSay(arranging.checked, theScreenShowing() === "chooserScreen" ? "chooser" : edTheGameShown(), edTheChecksWords());
    var html = "", at;

    for (at = 0; at < lines.length; at++) {
        html += "<div class=\"edNote edCheck\"><b class=\"" + (lines[at].ok ? "ok\">&#10003;" : "no\">&#10007;") + "</b> " + edPlain(lines[at].words)
            + (lines[at].ok ? "" : " " + edB("Show", "edShowTheCheck('" + lines[at].screen + "', '" + lines[at].part + "')")) + "</div>";
    }

    return html;
}

// What a check's Show does: the screen it is about, and the part chosen.
// screen is "chooser" or a game's number, written into the button.
function edShowTheCheck(screen, part) {
    var chooser = theScreenShowing() === "chooserScreen";

    if (screen === "chooser") {
        if (!chooser) {
            edShow("chooser");
        }
    } else if (chooser || Number(screen) !== edTheGameShown()) {
        arranging.game = Number(screen);
        edShow("game");
    }

    edChoose(part);
}

