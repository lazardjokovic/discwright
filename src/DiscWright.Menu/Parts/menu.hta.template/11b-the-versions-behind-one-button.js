// Which button's versions the list on screen holds, or "" on the main menu.
// The same screen draws both, so a list of versions scrolls, squeezes its
// names and wears a design exactly as the main menu does.
var versionsShown = "";

function showTheVersionsOf(index) {
    versionsShown = theButtonAGameIsUnder(gameAt(DISC.games, index));

    // Where Back lands the keys, when no version was opened.
    showing = index;
    drawTheChooser();
}

// Back from a game's screen: to the list it was picked from.
function showTheListAGameIsOn() {
    versionsShown = whichListAGameIsOn(DISC.games, showing);
    drawTheChooser();
}

function theRowsOnScreen() {
    return versionsShown ? theRowsOfTheVersions(DISC.games, versionsShown) : theRowsOfTheMainMenu(DISC.games);
}

// The heading of the list on screen: the main menu's, or the words of the
// button pressed, written as a game's name is.
function headTheChooser() {
    var heading = document.getElementById("discName");

    if (!versionsShown) {
        headTheMainMenu("discName", DISC.game);
        return;
    }

    heading.style.textTransform = howAGamesNameIsWritten(DISC.look);
    heading.style.display = "block";
    keepAHeadingShort(heading, aGamesNameAsWritten(DISC.look, versionsShown), howTallItIsDrawn);
}

// What the list of versions has and the main menu has not, or the other way
// round. Exit goes as it goes from a game's screen, when a design asked.
function showTheWayBackFromTheVersions() {
    document.getElementById("pickOne").innerText = versionsShown ? "Pick a version" : "Pick a game";
    document.getElementById("chooserBack").style.display = versionsShown ? "block" : "none";
    document.getElementById("chooserExit").style.display =
        versionsShown && DESIGNED && DESIGN && DESIGN.exitOnMainOnly === true ? "none" : "";
}
