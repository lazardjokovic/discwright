// ------------------------------------------------- which game is shown

// Which of a disc's games is in sight, and a list of them all to go to
// another. A game's screen was the first game's, and the only way to
// another's was the Show of a check that had found something wrong there: a
// tester, 26 December 2026, "I can't figure out how to swap to different
// games when arranging the menu". A name of three lines pushes a list down
// that a short one leaves, so each is worth a look.
//
// The list is drawn here and is not the engine's own box of choices, which
// opens somewhere else when what it is in is drawn bigger.

var ED_GAMES_WIDE = 300;

// The button beside A game's screen: which one it is, or how many there are.
function edTheGamesButton() {
    var many = DISC.games.length, one = theScreenShowing() !== "chooserScreen";

    return "<span id=\"edWhichGame\" title=\"Choose which game's screen is shown.\">"
        + edB((one ? (edTheGameShown() + 1) + " of " + many : many + " games") + " &#9662;", "edOpenTheGames()", arranging.picking !== null) + "</span>";
}

// The list itself: that they are arranged alike first, where it is read,
// and then every game by its name, in the order the menu has them.
function edTheGamesToPick() {
    var html = "<div class=\"edNote\">They all share one arrangement: a part moved on one game's screen moves on the others.</div>", at, kind;

    for (at = 0; at < DISC.games.length; at++) {
        kind = (at === arranging.picking ? " at" : "") + (theScreenShowing() !== "chooserScreen" && at === edTheGameShown() ? " on" : "");
        html += "<a class=\"edGame" + kind + "\" id=\"edGame" + at + "\" href=\"#\" onclick=\"edPickTheGame(" + at + "); return false;\">" + edPlain(DISC.games[at].name) + "</a>";
    }

    return html;
}

function edMakeTheGames() {
    var list = document.createElement("div");

    list.id = "edGames";
    list.style.display = "none";
    document.body.appendChild(list);

    // A press anywhere else shuts it, and is still the press it was.
    document.onmousedown = function () {
        if (!edIsOnTheGames(window.event.srcElement)) {
            edShutTheGames();
        }
    };
}

function edIsOnTheGames(on) {
    while (on) {
        if (on.id === "edGames" || on.id === "edWhichGame") {
            return true;
        }

        on = on.parentNode;
    }

    return false;
}

// Opened under its button, no lower than the window goes, and shut by the
// same button.
function edOpenTheGames() {
    var list = el("edGames"), desk = arranging.desk, left, top;

    if (arranging.picking !== null) {
        edShutTheGames();
        return;
    }

    arranging.picking = edTheGameShown();
    edLightTheGamesButton();
    left = Math.min(el("edWhichGame").getBoundingClientRect().left, desk.wide - (ED_GAMES_WIDE + 8) * desk.tools);
    top = (ED_STRIP_HIGH - 6) * desk.tools;
    list.innerHTML = edTheGamesToPick();
    list.style.maxHeight = Math.floor((desk.high - top) / desk.tools - 12) + "px";
    list.style.display = "block";
    edPutATool(list, left, top, ED_GAMES_WIDE * desk.tools, 0, desk.tools);
    list.scrollTop = 0;
    edBringTheGameIntoSight();
}

function edShutTheGames() {
    if (arranging.picking === null) {
        return;
    }

    arranging.picking = null;
    el("edGames").style.display = "none";
    edLightTheGamesButton();
}

// Lit while the list is open, and nothing else drawn again: a press on
// another button shuts the list first, and with the tools written afresh
// under it that button would be gone before the press was let go.
function edLightTheGamesButton() {
    el("edWhichGame").getElementsByTagName("a")[0].className = "edB" + (arranging.picking !== null ? " on" : "");
}

function edPickTheGame(at) {
    edShutTheGames();
    arranging.game = at;
    edShow("game");
}

// While it is open the keys are the list's: up and down, Enter for the one
// they are on, and Esc to leave it.
function edKeyOnTheGames(key) {
    if (key === 27) {
        edShutTheGames();
    } else if (key === 13) {
        edPickTheGame(arranging.picking);
    } else {
        arranging.picking = theGameAKeyGoesTo(arranging.picking, key, DISC.games.length);
        el("edGames").innerHTML = edTheGamesToPick();
        edBringTheGameIntoSight();
    }
}

// One up or down, or to the first or the last, and never past either.
function theGameAKeyGoesTo(at, key, many) {
    var to = key === 38 ? at - 1 : key === 40 ? at + 1 : key === 36 ? 0 : key === 35 ? many - 1 : at;

    return Math.max(0, Math.min(many - 1, to));
}

function edBringTheGameIntoSight() {
    var list = el("edGames"), row = el("edGame" + arranging.picking);

    if (row.offsetTop < list.scrollTop) {
        list.scrollTop = row.offsetTop;
    } else if (row.offsetTop + row.offsetHeight > list.scrollTop + list.clientHeight) {
        list.scrollTop = row.offsetTop + row.offsetHeight - list.clientHeight;
    }
}
