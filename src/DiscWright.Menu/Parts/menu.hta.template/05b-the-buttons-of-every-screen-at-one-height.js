
// Which screen was last asked whether its buttons may go lower, and what was
// answered. Kept until another screen is shown: Uninstall comes under a game
// once it is installed, and Install must not jump up under the pointer then.
var LEVEL = { on: "", may: false };

// How tall each heading is, kept for as long as nothing that decides it changes.
var HEADINGS_MEASURED = { by: "", are: null };

// The list's buttons lowered to where every other screen's start, when there
// is room for it: see "the buttons of every screen starting at one height" in
// menu.js. By the gap under the heading and not by its height, so the heading
// is still as tall as its words to whoever arranges the menu. taken is the
// room of everything under the list.
function standTheButtonsLevel(list, panel, taken) {
    var main = list.id === "gameList", heading = document.getElementById(main ? "discName" : "gameName");
    var step = ((list.firstChild && list.firstChild.offsetHeight) || 38) + theGapUnderAButtonHere();
    var usual, lower, room, holds, on = main ? "main" + versionsShown : "game " + showing;

    heading.style.marginBottom = "";

    // A list in a box of its own never moved, and a disc of one game has one
    // screen. A main menu with no heading was asked to have nothing there.
    if (DISC.games.length < 2 || (DESIGNED && theListSitsApart(DESIGN)) || heading.style.display === "none") {
        return;
    }

    lower = howMuchLowerTheButtonsGo(
        howTallItIsDrawn(heading) + (main ? theRoomPickAGameTakes(heading) : 0), whereEachScreensButtonsStart(heading, main));
    room = panel - 28 - list.offsetTop - taken;
    holds = list.scrollHeight;

    if (LEVEL.on !== on || ARRANGING) {
        // Room kept for Uninstall, which is not there until the game is.
        LEVEL.on = on;
        LEVEL.may = theButtonsMayGoLower(
            lower, room, holds, step, main || document.getElementById("uninstallIt").offsetHeight > 0 ? 0 : step);
    }

    // And never off the panel, whatever has come under it since.
    if (LEVEL.may && room - lower >= (holds > 0 ? step : 0)) {
        usual = heading.currentStyle ? parseInt(heading.currentStyle.marginBottom, 10) : NaN;
        heading.style.marginBottom = ((isNaN(usual) ? 22 : usual) + lower) + "px";
    }
}

// How far under the top of the heading each screen's buttons start, the gap
// under the heading left out, which is the same on them all. The main menu's
// only when it has a heading and is not arranged apart from the games'.
function whereEachScreensButtonsStart(heading, main) {
    var look = heading.currentStyle || {}, says = theMainMenusHeading(DISC.look, DISC.game), all = [], by, at;
    var withTheMain = says !== "" && !(DESIGNED && theScreensArePlacedApart(DESIGN)), whole = heading.getAttribute("data-whole");
    var written = heading.style.textTransform, rows = theRowsOfTheMainMenu(DISC.games);

    if (main && !withTheMain) {
        return all;
    }

    // A game laid out on its own stands level with nobody.
    if (DESIGNED && DESIGN && DESIGN.oneGameInFront) {
        return all;
    }

    if (withTheMain) {
        all.push({ says: says, as: howAHeadingIsWritten(DISC.look, false), under: theRoomPickAGameTakes(heading) });
    }

    for (at = 0; at < DISC.games.length; at++) {
        if (DESIGNED && DESIGN && DESIGN.ofGames && theOwnPlacesAt(DESIGN, theNameAGameIsKnownBy(DISC.games[at])) >= 0) {
            continue;
        }

        all.push({ says: aGamesNameAsWritten(DISC.look, DISC.games[at].name), as: howAGamesNameIsWritten(DISC.look), under: 0 });
    }

    // And the lists of versions, headed with the button they are behind.
    for (at = 0; withTheMain && at < rows.length; at++) {
        if (rows[at].under) {
            all.push({ says: aGamesNameAsWritten(DISC.look, rows[at].under), as: howAGamesNameIsWritten(DISC.look), under: theRoomPickAGameTakes(heading) });
        }
    }

    by = [heading.clientWidth, look.fontSize, look.lineHeight, look.letterSpacing, look.fontFamily, look.fontWeight].join("|");

    for (at = 0; at < all.length; at++) {
        by += "\n" + all[at].as + "|" + all[at].under + "|" + all[at].says;
    }

    if (HEADINGS_MEASURED.by !== by) {
        HEADINGS_MEASURED = { by: by, are: [] };

        for (at = 0; at < all.length; at++) {
            heading.style.textTransform = all[at].as;
            keepAHeadingShort(heading, all[at].says, howTallItIsDrawn);
            HEADINGS_MEASURED.are.push(howTallItIsDrawn(heading) + all[at].under);
        }

        heading.style.textTransform = written;
        keepAHeadingShort(heading, whole, howTallItIsDrawn);
    }

    return HEADINGS_MEASURED.are;
}

// The room "Pick a game" takes over the list of games, its gap included. On a
// game's screen, which has none, one is put there for as long as it is measured.
function theRoomPickAGameTakes(heading) {
    var words = document.createElement("p"), room;

    words.className = "hint";
    words.innerText = "Pick a game";
    heading.parentNode.appendChild(words);
    room = words.offsetHeight + (words.currentStyle ? parseInt(words.currentStyle.marginBottom, 10) || 0 : 0);
    heading.parentNode.removeChild(words);

    return room;
}
