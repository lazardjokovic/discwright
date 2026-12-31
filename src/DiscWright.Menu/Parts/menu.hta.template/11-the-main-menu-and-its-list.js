// The heading of the main menu: what was typed for it, what it has always
// said, or gone altogether so nothing is left holding its place.
function headTheMainMenu(id, otherwise, otherwiseIsAGamesName) {
    var heading = document.getElementById(id);
    var says = theMainMenusHeading(
        DISC.look, otherwiseIsAGamesName === true ? aGamesNameAsWritten(DISC.look, otherwise) : otherwise);

    // A heading somebody typed as they typed it, and the name of a game as
    // a game's name is written when that is what heads the screen.
    heading.style.textTransform = howAHeadingIsWritten(DISC.look, otherwiseIsAGamesName);
    heading.style.display = says === "" ? "none" : "block";
    keepAHeadingShort(heading, says, howTallItIsDrawn);
}

// How tall something is drawn, for keepAHeadingShort to measure a heading by.
function howTallItIsDrawn(thing) {
    return thing.offsetHeight;
}

// The headings on show fitted again, from the whole of what each says, for
// a window or a screen that has changed since they were drawn.
function keepTheHeadingsShort() {
    var ids = ["discName", "gameName", "whereName"];

    for (var i = 0; i < ids.length; i++) {
        var heading = document.getElementById(ids[i]);
        var whole = heading ? heading.getAttribute("data-whole") : null;

        if (whole !== null) {
            keepAHeadingShort(heading, whole, howTallItIsDrawn);
        }
    }
}

// The list of games, when there is more than one on the disc.
function showChooser() {
    versionsShown = "";
    drawTheChooser();
}

// The list on screen, drawn: the games, or the versions behind one button.
function drawTheChooser() {
    forgetWhatAGameSaid();

    var cameFromAGame = document.getElementById("gameScreen").style.display === "block";

    document.getElementById("gameScreen").style.display = "none";
    document.getElementById("chooserScreen").style.display = "block";
    headTheChooser();

    // Faded in from a game's screen, when the design asked, and with the
    // pictures kept to the main menu.
    if (DESIGNED) {
        thePicturesAreOn("list");
    }

    if (cameFromAGame && DESIGNED) {
        fadeTheScreenIn("chooserScreen");
    }

    var rows = "", listed = theRowsOnScreen();

    for (var i = 0; i < listed.length; i++) {
        // The index is written into the attribute rather than the name,
        // because a name is the one thing on this screen somebody else wrote.
        rows += '<a class="btn" href="#" onclick="' + (listed[i].under ? "showTheVersionsOf" : "showGame") + '(' + listed[i].game
            + '); return false;"><span id="gameRow' + listed[i].game + '"></span></a>';
    }

    // And one that installs them all, while more than one is not installed.
    var all = versionsShown ? "" : theRowThatInstallsAll();

    document.getElementById("gameList").innerHTML = rows + all;

    if (all) {
        writeTheRowThatInstallsAll();
    }

    // The disc's own, on the screen that belongs to the whole disc: rows
    // under the list, or small buttons in the corner, never both.
    document.getElementById("chooserManual").style.display =
        DISC.manual && !versionsShown && !theDiscsOwnIsASmallButton(DISC.look, "manual") ? "block" : "none";
    document.getElementById("chooserExtras").style.display =
        DISC.extras && !versionsShown && !theDiscsOwnIsASmallButton(DISC.look, "extras") ? "block" : "none";
    showTheDiscsOwn(!versionsShown);
    showTheWayBackFromTheVersions();

    // Set as TEXT afterwards, never built into the markup above. A game called
    // "Command & Conquer" would otherwise arrive as "Command  Conquer", and one
    // with a bracket in it would arrive as something worse.
    for (var j = 0; j < listed.length; j++) {
        var row = document.getElementById("gameRow" + listed[j].game);

        row.innerText = aGamesNameAsWritten(DISC.look, whatARowSays(listed[j], DISC.games));
        row.style.textTransform = howAGamesNameIsWritten(DISC.look);

        // Drawn closer when it is too long for its button, as the big
        // button's words are, before the button's dots cut it. Since 2.0.7,
        // where the column can be narrower and the text larger: a name of
        // thirteen letters in Courier New at the largest size, in the
        // narrowest column, was three pixels over and lost its last three.
        // Once the list has its height, below. A scrollbar took 17 pixels
        // of each button then; it stands beside them now, see
        // whereAListsBarStands, and the order is kept for a list whose bar
        // has to stay inside it.

        // On a set, which discs it is on, for whoever hovers over it.
        if (SET && !listed[j].under) {
            row.parentNode.title = whereAGameIsSays(theShare(listed[j].game));
        }
    }

    fitTheGameList();

    for (var k = 0; k < listed.length; k++) {
        fitTheWordsOf(document.getElementById("gameRow" + listed[k].game).parentNode);
    }

    if (all) {
        fitTheWordsOf(document.getElementById("installAll").parentNode);
    }
}

// The list gets the room above Exit and scrolls past it: see chooserListRoom.
// Measured after the rows are in, because the heading above can wrap.
function fitTheGameList() {
    fitAboveWhatIsBelow("gameList", "chooserBelow");
}

// A list given the room the panel has left above what sits under it, and
// scrolling past that. Its full height first, so a screen drawn after one with
// a longer list is not left with that list's height.
function fitAboveWhatIsBelow(listId, belowId) {
    var list = document.getElementById(listId);
    var below = document.getElementById(belowId);
    var room, real, button, holds, whole, lent = 0, line, said, over;
    var apart = DESIGNED && theListSitsApart(DESIGN);

    var under = document.getElementById("underAll");
    var panel = document.getElementById("panel").clientHeight;
    var kept = document.getElementById(listId === "gameList" ? "chooserRoom" : "gameRoom");

    kept.style.height = "";
    list.style.height = "auto";
    list.style.marginBottom = "";
    list.style.overflowY = "";
    standTheBarOf(list, false);
    under.style.height = "auto";

    // What sits under the screen counts too: the bar and the line, which
    // can run to many lines. Left out, a full list pushed them off the
    // bottom of the panel with the result of the disc check in them
    // (discwright#98, 15 November).
    line = theRoomALineWithAListTakes(list);
    //
    // Unless the line has a place of its own, as it has in its corner on
    // any menu nobody moved it on, when it takes none of the panel's room.
    said = whereTheLineIs() ? 0 : (under.offsetHeight || 0);

    // Where every other screen's buttons start, when there is room for it.
    standTheButtonsLevel(list, panel, theRoomTakenUnderAList(below) + line + said);
    real = panel - 28 - list.offsetTop - theRoomTakenUnderAList(below) - line - said;
    room = chooserListRoom(panel, 28, list.offsetTop, theRoomTakenUnderAList(below) + line + said);

    // In a box of its own the list has the room the box gives it, whatever
    // the panel holds: see theRoomOfAListApart. Its place in the page is
    // then counted from the top of that box, which is what stands over it,
    // and the line about a game's add-ons stands under it in the same box.
    //
    // And the room it left in the panel is kept, where it stood, so the
    // buttons under it stay where they were.
    if (apart) {
        if (DESIGNED && !theActionsSitApart(DESIGN)) {
            kept.style.height = theRoomAListLeft(list, below, line, said, panel) + "px";
        }

        // The box this screen has: a game's may have one of its own.
        room = theRoomOfAListApart(DESIGNED ? theListsBoxOn(DESIGN, listId !== "gameList").height : 0, list.offsetTop + line);
        real = room;
    }

    // Cut short, a list ends on a whole button, never in the middle of one:
    // see aListOfWholeButtons. Its last button's own gap underneath is
    // scrolled away with the rest, so the gap the room was worked out with
    // goes under the list instead, and what follows sits as far below it as
    // it would below any button. And up to sixteen of the twenty-eight empty
    // pixels at the foot of the panel go to the list when they buy it one
    // more whole button: see whatTheFootLends. Less of them when the list
    // already stands in the foot, having been given one game's worth with
    // no room for it.
    if (list.scrollHeight > room) {
        button = (list.firstChild && list.firstChild.offsetHeight) || 38;
        lent = whatTheFootLends(room, button, theGapUnderAButtonHere(), theFootHasToLend(room, real, 16));

        // The foot of the panel has nothing to lend a list that is not in it.
        if (apart) {
            lent = 0;
        }

        holds = list.scrollHeight;
        whole = aListOfWholeButtons(room + lent, button, theGapUnderAButtonHere());
        list.style.height = whole + "px";
        list.style.marginBottom = theGapUnderAButtonHere() + "px";

        // Every button showing whole, with only the gap under the last one
        // cut off: nothing to scroll to, so no bar. See aListHasMoreToShow.
        if (aListHasMoreToShow(holds, whole, theGapUnderAButtonHere())) {
            standTheBarOf(list, true);
        } else {
            list.style.overflowY = "hidden";
            list.scrollTop = 0;
        }
    }

    // And whatever the screen leaves goes to them, scrolling past it, so a
    // long line never runs off the panel either. Two lines at least. What
    // the list was lent is not theirs to lose.
    room = panel - 28 + lent - under.offsetTop;

    // With a place of its own it has from there to the foot of the menu,
    // and no gap over its first line.
    if (whereTheLineIs()) {
        room = WINDOW_HIGH_OF_A_MENU - whereTheLineIs().top;
    }

    // In whole lines, so the last one showing is never cut through the
    // middle: what stands above the first, and 16 a line.
    if (under.scrollHeight > room) {
        over = whatStandsOverTheLine(!!whereTheLineIs(), document.getElementById("restoreBar").offsetHeight || 0);
        under.style.height = aBoxOfWholeLines(room, over, 16) + "px";
    }
}

// A list's scrollbar stood beside its buttons, or the list put back as it
// comes: see whereAListsBarStands. The list is let out to the right by its
// margin, the bar stands at the end of that, and the padding keeps what is
// left of it between the bar and the buttons, so the buttons are exactly as
// wide as every other button of the panel. Its width is its own to work out,
// which the add-ons' list is otherwise told not to. The bar is measured
// while it still stands inside the list: what the list is across, less what
// of that it shows.
function standTheBarOf(list, scrolls) {
    var stands = whereAListsBarStands(scrolls, BESIDE_THE_BUTTONS, scrolls ? list.offsetWidth - list.clientWidth : 0);

    list.style.width = stands.reach ? "auto" : "";
    list.style.marginRight = stands.reach ? "-" + stands.reach + "px" : "";
    list.style.paddingRight = stands.reach ? stands.gap + "px" : "";
}

// The line under the screen, said, or taken away with null, and the screen
// fitted again around it. Every sentence that lands there comes through here,
// so none of them can change its height without the list making room.
function sayUnderneath(words) {
    var line = document.getElementById("stillWanted");

    theLineIsTheChecks = false;

    if (words === null) {
        line.style.display = "none";
    } else {
        line.innerText = saidOfAllOfThem(words);
        line.style.display = "block";
    }

    fitThePanel();
}

// The screen showing fitted again, after the line under it changed.
// Whether the line under the screen is the disc check's. That one is about
// the whole disc and stays wherever somebody goes. Any other was said on
// one game's screen, about that game.
var theLineIsTheChecks = false;

// The line one game's screen left, taken away when that screen is left.
//
// It stayed. "The installer closed, and Emberfall is not on this machine"
// sat under the list of games after Back, and under the next game's screen
// after that, where it was about nothing on it (seen recording a real menu,
// 22 November 2026). Not the check's line, which is the disc's, and not
// while an installer runs or a set is at work: that line is still true, and
// what follows it is said in the same place.
function forgetWhatAGameSaid() {
    if (theLineIsTheChecks || checking || restoring.busy || restoring.installing) {
        return;
    }

    document.getElementById("restoreBar").style.display = "none";
    sayUnderneath(null);
}

function fitThePanel() {
    keepTheHeadingsShort();

    if (document.getElementById("gameScreen").style.display === "block") {
        fitTheAddOns();
    } else if (document.getElementById("chooserScreen").style.display === "block") {
        fitTheGameList();
    }

    // Here, so a screen comes on with its shadows and not a blink before them.
    if (DESIGNED && typeof theWordsCastTheirShadows === "function") {
        theWordsCastTheirShadows();
    }
}

