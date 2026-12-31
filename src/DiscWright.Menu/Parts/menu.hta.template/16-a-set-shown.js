// ===========================================================================
// A set, on this disc's menu.
//
// Everything that decides is in menu.js, where cscript runs it against real
// folders. What is here is the page's part: read the set file off the disc,
// draw the one big button and the line under it, and hand the engine the
// callbacks that redraw them.
// ===========================================================================

// The set this disc belongs to, read once off the disc, or null on a disc
// that stands alone. Read once because one menu drives the whole set: the
// page stays open while the disc under it is swapped, and everything read
// off the disc afterwards would come off whichever disc is in by then.
var SET = null;

// What is happening right now, for the sentence and the bar. busy is true
// from the press until the installer starts or something fails, and while
// it is the big button is dead: on the first real set it stayed live under
// the copy, and a second press would have started a second copy.
var restoring = { copying: "", joining: "", wanting: 0, done: 0, all: 0, startedAt: 0, rate: 0, busy: false, ticking: false, installing: false };

// The disc of a set being copied now, as copyTheSetDisc was handed it, or
// null. Stop ends it, and so does closing the menu: see theCopyEnds.
var theSetsCopy = null;

function readTheSetFile() {
    try {
        var files = new ActiveXObject("Scripting.FileSystemObject");
        var path = onTheDisc(theDisc(), "Disc set.txt");

        if (!files.FileExists(path)) {
            return "";
        }

        return readUtf8(path);
    } catch (cannotRead) {
        return "";
    }
}

function loadTheSet() {
    if (DISC.discsInSet <= 1) {
        return null;
    }

    var text = readTheSetFile();
    var all = setRowsFrom(text);

    // all is every file the set lists, the disc's own among them: a game's
    // add-ons are looked for there when its own share does not have them.
    var set = whatIsHereOfTheSet({
        all: all,
        rows: theGamesPartOf(all, DISC.oursNotTheGame),
        joins: setJoinsFrom(text),
        id: whichSetTheFileSays(text),
        discIn: whichDiscTheSetFileSays(text) || DISC.discNumber,
        of: DISC.discsInSet,
        shares: []
    });

    // Every disc copied onto one stick, with nothing cut between them, is a
    // disc that stands alone, and installs like one.
    return aSetIsOneBigDisc(
        set.rows, set.joins, set.alsoHere, set.discIn,
        sizeOfManyUnder(new ActiveXObject("Scripting.FileSystemObject"), theSetsHome(), set.rows)) ? null : set;
}

// One game's share of the set, the one on screen unless another is asked
// for: its rows, the discs they are on, where it is being put back together
// (dir) and whether that has been asked on this window (asked). Worked out
// once a game and kept. One game on a set has all of it, as it always did.
function theShare(index) {
    var at = index === undefined ? showing : index;

    if (!SET.shares[at]) {
        SET.shares[at] = aGamesShare(SET.rows, SET.joins, gameAt(DISC.games, at), DISC.games.length);
        SET.shares[at].dir = "";
        SET.shares[at].asked = false;
    }

    return SET.shares[at];
}

// Where the share of the game on screen is: here, elsewhere or gathered,
// which are whereAShareIs's words in menu.js.
function whereItIs() {
    var sits = whereAShareIs(theShare(), SET.discIn, DISC.games.length);

    // On another disc of the set, whose files are here beside this one's.
    return sits === "elsewhere" && theyAreAllAtHome(theShare().discs) ? "here" : sits;
}

// What is being copied off the discs: the game on screen, or one of its
// add-ons when that had to be fetched by itself (see whereTheyRunFrom).
function theGathering() {
    return restoring.what || theShare();
}

// The name the folder and the install page go by: the game's, which on a
// disc of one game is also the disc's.
function theNameOnTheSet() {
    var game = gameAt(DISC.games, showing);

    return DISC.games.length > 1 && game ? game.name : DISC.game;
}

// Where the game is being put back together. Worked out once and kept, so
// every disc of the set lands in the same place. An add-on fetched by
// itself goes into its game's folder, where the rest of the game would be.
function theRestoreFolder() {
    var share = theShare();

    if (share.dir) {
        return share.dir;
    }

    var home = "";

    try {
        home = new ActiveXObject("WScript.Shell").ExpandEnvironmentStrings("%USERPROFILE%");
    } catch (noShell) {
    }

    var files = new ActiveXObject("Scripting.FileSystemObject");

    share.dir = restoreFolderFor(home, theNameOnTheSet(), hardDrivesWithRoom(files), setBytesNeeded(share.rows, share.joins));

    return share.dir;
}

function scanTheSet() {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var mine = theGathering();

    return setScan(mine.rows, mine.joins, SET.discIn, sizeOfUnder(files, theRestoreFolder()));
}

// The line under the buttons, and the bar above it while something copies.
function sayTheSet(scan) {
    var line = document.getElementById("stillWanted");
    var bar = document.getElementById("restoreBar");
    var filled = document.getElementById("restoreBarIn");

    // The same number the bar is drawn from, said in words beside it.
    restoring.percent = restoring.copying && restoring.all > 0
        ? restoreBarPercent(restoring, (new Date()).getTime())
        : undefined;

    // The disc check's result is the disc's, and a game's screen being
    // drawn does not wipe it. Once the set goes to work the line is the
    // set's again.
    if (theLineIsTheChecks && !restoring.busy && !restoring.what) {
        fitThePanel();
        return;
    }

    var sits = whereItIs();
    var words;

    if (!restoring.busy && !restoring.what && isInstalled(gameAt(DISC.games, showing))) {
        // Installed, it is a game with a Play button, and where its files
        // are on the discs is nothing that button needs. The line used to
        // go on about them: "the button above asks for it", under Play,
        // which asks for nothing (seen on a real set, 21 November 2026).
        // Asked only when nothing is at work, so not twice a second under
        // a copy.
        words = "";
    } else if (sits === "gathered" || restoring.what) {
        scan = scan || scanTheSet();
        words = restoreSentence(scan, SET.discIn, restoring, theShare().dir);

        // A game that installs as one thing says nothing of copying before
        // it is pressed: see "A game on several discs, installed as one
        // thing".
        if (!restoring.busy && sits === "gathered" && aSetsGameGoesAsOne()) {
            words = whatASetSaysBeforeAsOne(scan, SET.of, DISC.games.length > 1 ? theShare().discs : null);
        }

        if (!restoring.busy && noDiscWillBeAskedFor(scan.need)) {
            words = everyDiscIsHereSays(scan);
        }
    } else if (restoring.wanting) {
        // Its disc is being waited for, which is the one thing to say.
        words = restoreSentence(null, SET.discIn, restoring, "");
    } else {
        words = aSharedSetsLineSays(sits, theShare(), gameAt(DISC.games, showing).name);
    }

    // Stopped by hand: said first, until the set goes to work again, and only
    // of the game that was.
    if (restoring.stopped && restoring.stoppedOn === showing && !restoring.busy && words) {
        words = "Stopped. " + words;
    }

    // At work as one thing: one line and one bar, from the first disc to the
    // end of the install.
    if (aSetIsBusyAsOne()) {
        words = theSetsLineAsOne();
    }

    // Paused, the bar is left standing and the line says where.
    var paused = aSetIsPaused();

    if (paused) {
        words = whatAPausedSetSays(asOne.percent);
    }

    theLineIsTheChecks = false;
    line.innerText = saidOfAllOfThem(words);
    line.style.display = words ? "block" : "none";

    // Stop, under the big button, while a disc of the set is copying: see
    // stopTheCopy. A set installed as one thing keeps it in its place,
    // greyed, for as long as it is at work, and while it is paused.
    var small = howTheSmallButtonStands(!!(restoring.copying && theSetsCopy), aSetIsBusyAsOne(), restoring.stopping, paused);

    document.getElementById("stopTheCopy").style.display = small.shown ? "block" : "none";
    document.getElementById("stopTheCopy").className = small.live ? "btn" : "btn dead";
    theStopButtonFollows(paused);

    if (aSetIsBusyAsOne() || paused) {
        // The one bar stays where it is between discs.
        bar.style.display = "block";
        filled.style.width = asOne.percent + "%";
    } else if (restoring.copying && restoring.all > 0) {
        bar.style.display = "block";
        filled.style.width = restoring.percent + "%";
    } else if (restoring.copied) {
        // Full, for the moment the finished disc is said, so a disc that
        // copied in seconds is still seen to have finished.
        bar.style.display = "block";
        filled.style.width = "100%";
    } else {
        bar.style.display = "none";
    }

    fitThePanel();
}

// Redraws the bar twice a second while a file copies, because nothing else
// happens between the start of a file and its end, and a bar that only
// moves when a file finishes is a bar that never moves on a disc with one
// file on it.
function keepTheBarMoving() {
    if (!restoring.copying) {
        restoring.ticking = false;
        return;
    }

    restoring.ticking = true;
    sayTheSet();
    window.setTimeout(keepTheBarMoving, 500);
}

// The big button and the line, for a disc of a set.
function showTheSet(game) {
    var share = theShare();
    var sits = whereItIs();
    var scan = null;

    // Asked of the folder only for a game that is copied into one. A game
    // whole on one disc has no folder, and none is looked for.
    if (sits === "gathered") {
        scan = setScan(
            share.rows, share.joins, SET.discIn,
            sizeOfUnder(new ActiveXObject("Scripting.FileSystemObject"), theRestoreFolder()));
    }

    // One game with the set to itself says what it always said. On a set
    // several games share, the button says where this one is.
    //
    // A folder of files on the machine that nobody picked a program for
    // says Open, as it does on any disc: Play would promise a game that is
    // never going to be started.
    sayOnTheBigButton(restoring.installing || aSetIsBusyAsOne()
        ? "Installing\u2026"
        : aSetIsPaused() ? A_PAUSED_SET_SAYS_ON_ITS_BUTTON : (aGameOnTheMachineOnlyOpens(game)
            ? "Open"
            : (DISC.games.length > 1
                ? aSharedSetsButtonSays(sits, share, scan, isInstalled(game), whatToDoWith(game, false))
                : restoreButtonSays(scan, SET.discIn, SET.of, isInstalled(game), whatToDoWith(game, false)))));
    document.getElementById("doIt").parentNode.className = "btn next" + (restoring.busy || checking ? " dead" : "");

    // The check is dead while the set is being worked on, the owner's catch
    // on 2026-11-10: it stayed live under a copy reading the same disc.
    document.getElementById("sums").className =
        whatASmallButtonWears(restoring.busy ? "dead" : (checking ? "busy" : ""));

    // And Manual and Extras, while the disc is being copied: pressing Extras
    // under the copy froze the menu for a minute the same afternoon, the
    // page waiting on a drive the copy was reading as hard as it could. Live
    // again while the installer runs, when nothing is reading the disc.
    document.getElementById("manual").className = "btn" + (aCopyIsReadingTheDisc() ? " dead" : "");
    document.getElementById("discManual").className = whatASmallButtonWears(aCopyIsReadingTheDisc() ? "wing dead" : "wing");
    document.getElementById("discExtras").className = whatASmallButtonWears(aCopyIsReadingTheDisc() ? "wing dead" : "wing");
    document.getElementById("openDisc").className = whatASmallButtonWears(aCopyIsReadingTheDisc() ? "wing dead" : "wing");
    document.getElementById("extras").className = "btn" + (aCopyIsReadingTheDisc() ? " dead" : "");

    // And Back, while the set is at work for this game: every button on
    // this page is about the game on screen, and the work would go on under
    // another game's. Live while it only waits for a disc, where Back is
    // the way out of having asked for the wrong one.
    document.getElementById("back").className = "btn" + (restoring.busy && !theSetOnlyWaits() ? " dead" : "");

    if (!restoring.installing) {
        // An add-on being fetched has a scan of its own, which is not the
        // game's: the line is about what is being copied.
        sayTheSet(restoring.what ? undefined : scan);
    }
}

// Whether all the set is doing is waiting for a disc to be put in: nothing
// copying, nothing being put back together, no installer running.
function theSetOnlyWaits() {
    return !!(restoring.busy && restoring.wanting
        && !restoring.copying && !restoring.joining && !restoring.copied && !restoring.installing);
}

// Back drawn dead, where the set goes to work without the whole screen being
// drawn again: an installer being started, and one running.
function holdBack() {
    if (SET || allOfThem.on) {
        document.getElementById("back").className = "btn dead";
    }
}

// Back to the list of games. Dead while the set works, and out of a wait
// for a disc: what is copied so far stays where it is, and Install on that
// game carries on from it.
function goBack() {
    if (SET && restoring.busy) {
        if (!theSetOnlyWaits()) {
            return;
        }

        theSetStops();
    }

    // Out of a wait for a disc, while all the games are installed: that ends it.
    if (allOfThem.on) {
        if (SET) {
            allOfThemAreDone(true);
        }

        return;
    }

    showTheListAGameIsOn();
}

// The set stops what it was doing, with nothing started: a refusal, a disc
// that would not copy, or somebody going back. Whatever was copied stays.
function theSetStops() {
    restoring.busy = false;
    restoring.wanting = 0;
    restoring.whole = false;
    restoring.openTheTray = false;
    restoring.anotherSets = false;
    restoring.what = null;
}

// Whether what installs a game, or the game's own folder when nothing
// does, is on the disc in the drive right now. A preview has no disc, and
// says so when its button is pressed, so there it is not asked.
function itIsOnTheDiscInTheDrive(game) {
    if (whyNothingRuns()) {
        return true;
    }

    return game.runs && String(game.runs).length > 0
        ? !thereIsNo(onTheDisc(theDisc(), game.runs), false)
        : !thereIsNo(theGamesFolder(theDisc(), game.folder), true);
}

// What this page believes is in the drive, put right when the drive says
// otherwise. True when it changed.
function theDiscInIs(number) {
    if (number <= 0 || number === SET.discIn) {
        return false;
    }

    SET.discIn = number;
    document.title = discTitle(DISC.game, SET.discIn, SET.of);

    return true;
}

// Which disc of this set a look at the drive found, or 0. A disc of another
// set is none of it, and that is kept for the line to say.
function whichDiscCameIn(found) {
    restoring.anotherSets = isAnotherSets(found, SET.id);

    return whichDiscOfThisSet(found, SET.id);
}

// Asks the drive which disc of the set is in it and hands then() its
// number, or 0 when there is no disc of a set in it. A look like the
// wait's, which is a job and never a read from the page: see lookAtTheDisc.
//
// wanted is the discs it is hoped to be. When none of them is there the
// other places are given a moment, and the page is turned to one found.
function seeWhichDiscIsIn(then, wanted) {
    var look = lookAtTheDisc(theSetsHome());
    var own = -1;

    lookElsewhereToo();

    function ask() {
        if (own < 0 && !jobIsDone(look.job)) {
            window.setTimeout(ask, 300);
            return;
        }

        own = own < 0 ? whichDiscCameIn(whatTheLookFound(look)) : own;

        if (!isOneOf(wanted, turnToTheDisc(own, wanted)) && !theOtherPlacesHaveHadTheirTime()) {
            window.setTimeout(ask, 300);
            return;
        }

        then(turnToTheDisc(own, wanted));
    }

    window.setTimeout(ask, 50);
}

// A game whole on another disc of the set: ask for that disc, watch the
// drive for it, and when it is in, do what the button does on a disc with
// the game on it. Nothing is copied anywhere for a game like this.
function askForItsDisc() {
    var preview = whyNothingRuns();

    if (preview) {
        alert(preview);
        return;
    }

    restoring.busy = true;
    restoring.whole = true;
    restoring.wanting = theShare().discs[0];

    // What this page believes is in the drive may be a disc ago, swapped
    // by hand with the menu open. So it looks first, and opens the tray
    // only once it has seen that the disc in it is not the one.
    restoring.openTheTray = true;

    showTheSet(gameAt(DISC.games, showing));
    lookForTheDiscIn(100);
}

// One look at the drive, a little later, and never two at once: a wait
// stopped and another begun before the first look came round would
// otherwise be two loops, each starting the copy when the disc arrived.
function lookForTheDiscIn(ms) {
    if (restoring.aLookIsDue) {
        return;
    }

    restoring.aLookIsDue = true;
    window.setTimeout(checkForTheNextDisc, ms);
}

