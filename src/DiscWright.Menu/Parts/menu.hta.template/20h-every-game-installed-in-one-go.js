// Every game on a disc installed in one go: the page's part.
//
// Nothing is installed here. For each game its own screen is shown and its
// own buttons are pressed, Install and then Install on the page that asks, so
// a game goes on the machine exactly as it does when somebody presses them:
// quietly, as a folder of files, off a set's discs or with an installer's own
// window. What is here waits for each to be over and keeps what it said.
// Everything that decides and every word is in menu.js under the same name.
var allOfThem = {
    asking: false,      // the install page on screen is this one's
    on: false,
    pressing: false,    // this is what presses the big button now, and not a person
    order: [],          // the games to install, by their places in the list
    at: 0,              // which of them it is at
    went: [],           // what became of each: {name, installed, says}
    wrong: "",          // what would have been a box in front of the menu
    stopping: false     // whether the one at work is the last
};

// What is wrong, in a box, which waits for somebody to press OK. While all
// the games are installed nobody may be there, and one game's box would hold
// up every game after it: then it is kept, and said at the end.
function sayWhatIsWrong(words) {
    if (allOfThem.on) {
        allOfThem.wrong = String(words).replace(/\s+/g, " ");
        return;
    }

    alert(words);
}

// The row at the end of the list of games, or nothing.
function theRowThatInstallsAll() {
    return installingAllIsOffered(theGamesNotInstalled(DISC.games, isInstalled, 2))
        ? '<a class="btn" id="installAllRow" href="#" onclick="installAll(); return false;"><span id="installAll"></span></a>'
        : "";
}

// Its words, once it is in the list: those chosen for Install go with it.
function writeTheRowThatInstallsAll() {
    var words = DESIGN ? DESIGN.words : null, row = document.getElementById("installAll");

    row.innerText = inTheWordsChosen("Install all", words);
    row.style.textTransform = asItWasTyped(theWordsWereChosen("Install all", words));
}

function installAll() {
    var preview = whyNothingRuns();

    // Nor while one is at work already, as with a game's own button.
    if (restoring.busy || checking || uninstalling.running || addOnRunning !== null) {
        return;
    }

    if (preview) {
        alert(preview);
        return;
    }

    allOfThem.asking = true;
    allOfThem.order = theOrderTheyAreInstalledIn(
        theGamesNotInstalled(DISC.games, isInstalled, 0),
        SET ? function (index) { return theShare(index).discs; } : null, SET ? SET.discIn : 0);
    showWhereAllOfThemGo();
}

function showWhereAllOfThemGo() {
    var places = [], names = [], windows = 0, asks = false, discs = false, at, game, folder, is;

    function goesIn(where, needs) {
        var n;

        for (n = 0; n < places.length && places[n].folder !== where; n++) {
        }

        if (n === places.length) {
            is = whatTheDriveOfAFolderIs(where);
            places.push({ folder: where, wants: 0, known: true, free: is.free, whyNot: whyAGameCannotGoThere(is.drive, is.exists, is.kind, is.ready) });
        }

        places[n].wants += needs;
        places[n].known = places[n].known && needs > 0;
    }

    for (at = 0; at < allOfThem.order.length; at++) {
        game = DISC.games[allOfThem.order[at]];
        names.push(aGamesNameAsWritten(DISC.look, game.name));
        discs = discs || (!!SET && (theShare(allOfThem.order[at]).discs.length > 1 || theShare(allOfThem.order[at]).discs[0] !== SET.discIn));

        if (isAFolderOfFiles(game)) {
            goesIn(whereFolderGamesGo(quietly.picked, whereTheLastFolderGameWent(), aGameCanGoOnTheDriveOf, thePersonsOwnFolder()),
                SET ? setBytesNeeded(theShare(allOfThem.order[at]).rows, theShare(allOfThem.order[at]).joins) : 0);
        // One that is whole on a disc of a set goes in as from any disc.
        } else if (SET && theShare(allOfThem.order[at]).discs.length > 1 ? aSetsGameInstallsQuietly(game, false) : installsQuietly(game)) {
            asks = true;
            goesIn(whereGamesGo(quietly.picked, theFoldersGogKeeps(), aGameCanGoOnTheDriveOf), Number(game.needs) || 0);
        } else {
            windows++;
        }
    }

    document.getElementById("chooserScreen").style.display = "none";
    drawWhereAGameGoes({ name: DISC.game }, installingAllSays(names, theRowsOfTheMainMenu(DISC.games).length - names.length, places, windows, asks, discs));
}

// Install all, on the page.
function allGo() {
    if (document.getElementById("whereGo").className.indexOf("dead") >= 0) {
        return;
    }

    var at;

    allOfThem.asking = false;
    putAwayWhatWasAsked();
    document.getElementById("stillWanted").style.display = "block";

    // A game begun earlier and paused was answered then, and went on to the
    // folder of that day whatever this page had just said. Asked again, and
    // what is copied already stays where it is.
    for (at = 0; SET && at < allOfThem.order.length; at++) {
        theShare(allOfThem.order[at]).asked = false;
    }

    allOfThem.on = true;
    allOfThem.at = 0;
    allOfThem.went = [];
    allOfThem.stopping = false;
    theNextOfThem();
}

// Change folder: Windows' own picker, for all of them at once.
function allChange() {
    var picked = pickAFolder("Where should the games go? Each gets a folder of its own inside the one you pick.");

    if (picked) {
        quietly.picked = withoutTheLastSlash(picked);
        showWhereAllOfThemGo();
    }
}

function allCancel() {
    allOfThem.asking = false;
    putAwayWhatWasAsked();
    document.getElementById("stillWanted").style.display = "block";
    showChooser();
}

// One game begun: its screen, and its button.
function theNextOfThem() {
    allOfThem.wrong = "";
    showGame(allOfThem.order[allOfThem.at]);
    sayUnderneath(null);
    offerToStopAfterThisOne();

    // On the machine by now, brought by the one before it: its button says
    // Play, and pressing that would close the menu.
    if (!isInstalled(DISC.games[allOfThem.order[allOfThem.at]])) {
        pressForThem(doTheThing);
    }

    window.setTimeout(lookAtAllOfThem, 500);
}

function pressForThem(press) {
    allOfThem.pressing = true;

    try {
        press();
    } finally {
        allOfThem.pressing = false;
    }
}

// Whether a press on the big button came from a person while the games are
// being installed. For half a second between two games it says Play, and Play
// closes the menu, with the rest of them never installed.
function aPersonPressedMeanwhile() {
    return allOfThem.on && !allOfThem.pressing && !restoring.itsDiscCameIn;
}

function lookAtAllOfThem() {
    var game, page, short;

    if (!allOfThem.on) {
        return;
    }

    game = DISC.games[allOfThem.order[allOfThem.at]];

    // The page that asks where this one goes: answered with what it says,
    // unless it will not fit there.
    if (document.getElementById("whereScreen").style.display === "block") {
        page = document.getElementById("whereSays").innerText;
        short = document.getElementById("whereGo").className.indexOf("dead") >= 0;

        if (short) {
            whereCancel();
            allOfThem.wrong = game.name + " was not installed. " + page;
        } else {
            whereGo();
        }
    }

    offerToStopAfterThisOne();

    if (restoring.busy) {
        window.setTimeout(lookAtAllOfThem, 500);
        return;
    }

    // Paused by hand, on a set: it is that game's own screen again, with its
    // button to carry on. The rest are the list's to offer another time.
    if (restoring.stopped && restoring.stoppedOn === showing) {
        itIsOverForAllOfThem();
        return;
    }

    allOfThem.went.push({
        name: game.name,
        installed: isInstalled(game),
        says: allOfThem.wrong || (document.getElementById("stillWanted").style.display === "none" ? "" : withoutWhichOfThemItIs(document.getElementById("stillWanted").innerText))
    });

    allOfThem.at++;

    if (allOfThem.stopping || allOfThem.at >= allOfThem.order.length) {
        allOfThemAreDone(allOfThem.stopping);
        return;
    }

    theNextOfThem();
}

// Over: the list again, and under it what became of them.
function allOfThemAreDone(stopped) {
    var says = whatInstallingAllLeft(allOfThem.went, allOfThem.order.length, stopped);

    itIsOverForAllOfThem();
    showChooser();
    sayUnderneath(says);
}

function itIsOverForAllOfThem() {
    allOfThem.on = false;
    document.getElementById("stopTheRest").style.display = "none";

    if (!SET) {
        document.getElementById("back").className = "btn";
    }

    fitThePanel();
}

// The button that ends it after the game at work: only while there is
// another to come, and dead once it was pressed.
function offerToStopAfterThisOne() {
    var button = document.getElementById("stopTheRest");
    var more = allOfThem.on && allOfThem.at + 1 < allOfThem.order.length;
    var was = button.style.display;

    button.style.display = more ? "block" : "none";
    button.className = allOfThem.stopping ? "btn dead" : "btn";

    if (was !== button.style.display) {
        fitTheAddOns();
        fitTheWordsOf(button);
    }
}

function stopAfterThisOne() {
    allOfThem.stopping = true;
    offerToStopAfterThisOne();
}

// What is said while they are installed says which of them it is about.
function saidOfAllOfThem(words) {
    return allOfThem.on && restoring.busy ? whichOfThemItIs(words, allOfThem.at, allOfThem.order.length) : words;
}

function withoutWhichOfThemItIs(words) {
    return String(words || "").replace(/^\d+ of \d+[.] /, "");
}
