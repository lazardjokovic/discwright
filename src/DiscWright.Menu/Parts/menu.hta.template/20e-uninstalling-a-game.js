// Uninstalling a game from the disc's menu: the page's part.
//
// One small button on the screen of a game that is on the machine, the page
// that says what goes, and then a hidden job that is watched to its end.
// Everything that decides and every word is in menu.js under "Uninstalling
// a game from the disc's menu". What is here asks, starts and watches.
var uninstalling = {
    asking: false,      // the page on screen is this one's
    running: false,     // something is being uninstalled
    game: null,         // which game
    how: null,          // whichCopyIsUninstalled's answer for it
    job: null,          // the hidden job
    left: null,         // what was in the folder at the last look after it
    looks: 0            // how many such looks there have been
};

// The small button comes and goes with what the big one says.
function theUninstallButtonFollows(says) {
    var button = document.getElementById("uninstallIt");
    var busy = restoring.busy || quietly.running || uninstalling.running || addOnRunning !== null;
    var held = uninstallIsHeld(says, busy);

    if (button) {
        button.style.display = held || uninstallIsOffered(says, busy) ? "block" : "none";
        button.className = held ? "btn dead" : "btn";

        // Its word is the longest of those under the list, and a row of them
        // arranged as wide as Exit cut it to "UNINSTA...". Only while it
        // shows: hidden, it has no width to be measured in.
        if (button.style.display === "block") {
            fitTheWordsOf(button);
        }
    }
}

// The same again where work begins or ends without the big button being
// said anew: an add-on or an update on a game that is on the machine.
function theUninstallButtonIsLookedAtAgain() {
    theUninstallButtonFollows(document.getElementById("doIt").getAttribute("data-own"));
}

// Uninstall, pressed: the page that says what goes.
function uninstallIt() {
    var game = gameAt(DISC.games, showing);
    var why = whyNothingRuns();

    if (why) {
        alert(why);
        return;
    }

    if (!game || uninstalling.running || restoring.busy || quietly.running || addOnRunning !== null) {
        return;
    }

    uninstalling.game = game;
    uninstalling.how = whatThereIsToUninstall(game.match || game.name);
    uninstalling.asking = true;

    // Nothing to choose on this page but yes or no.
    document.getElementById("whereChange").style.display = "none";
    drawTheUninstallPage();
}

function drawTheUninstallPage() {
    var game = uninstalling.game;

    drawWhereAGameGoes(game, anUninstallPageSays(
        game.name, uninstalling.how,
        uninstalling.how && uninstalling.how.kind === "folder" ? whyThisFolderGameStays(uninstalling.how.folder) : "",
        !!uninstalling.how && aGameIsRunningFrom(uninstalling.how.folder)));
}

// Whether this game is running now, said in a box when it is: asked before
// an add-on or an update is started saying nothing. press is what the
// button pressed says.
function aRunningGameIsLeftAlone(game, press) {
    var where = whereTheGameIs(game.match || game.name);
    var why = whyARunningGameIsLeftAlone(game.name, press, !!where && aGameIsRunningFrom(where.dir));

    if (why) {
        alert(why);
    }

    return !!why;
}

function hideTheUninstallPage() {
    uninstalling.asking = false;
    document.getElementById("whereChange").style.display = "";
    putAwayWhatWasAsked();
    document.getElementById("gameScreen").style.display = "block";
    document.getElementById("stillWanted").style.display = "block";
    fitThePanel();
}

// Cancel: nothing is touched.
function uninstallCancel() {
    hideTheUninstallPage();
}

// Uninstall, on the page.
function uninstallGo() {
    if (document.getElementById("whereGo").className.indexOf("dead") >= 0) {
        return;
    }

    hideTheUninstallPage();

    // A folder marked hidden is one Windows will not rename, which is how a
    // folder of files goes: see letTheFolderBeSeen. A menu made before that
    // was known left every game off a stick in one.
    if (uninstalling.how.kind === "folder") {
        letTheFolderBeSeen(new ActiveXObject("Scripting.FileSystemObject"), uninstalling.how.folder);
    }

    uninstalling.job = startAJob(theUninstallCommand(uninstalling.how));
    uninstalling.running = true;

    // Held the way an install holds the page.
    restoring.busy = true;
    holdBack();
    sayOnTheBigButton("Uninstalling\u2026");
    document.getElementById("doIt").parentNode.className = "btn next dead";
    showAddOnsOf(uninstalling.game);
    fitTheAddOns();
    sayUnderneath(whatAnUninstallSays(uninstalling.game.name, uninstalling.how));
    window.setTimeout(lookAtTheUninstall, 1000);
}

function lookAtTheUninstall() {
    if (uninstalling.job && !jobIsDone(uninstalling.job)) {
        window.setTimeout(lookAtTheUninstall, 1000);
        return;
    }

    if (uninstalling.job) {
        jobCode(uninstalling.job);
        uninstalling.job = null;
        uninstalling.looks = 0;
    }

    if (anotherShopsUninstallerIsStillAtIt(uninstalling.how, ++uninstalling.looks)) {
        window.setTimeout(lookAtTheUninstall, 1000);
        return;
    }

    uninstalling.left = null;
    uninstalling.looks = 0;
    lookAtWhatIsLeft();
}

// What GOG's uninstaller left is counted once the folder has stopped
// changing, and the uninstall is over then.
function lookAtWhatIsLeft() {
    var how = uninstalling.how;
    // Nothing to count while the game is still there: nothing was removed.
    var now = aCopyIsStillThere(how) ? null : whatIsStillIn(how.folder);

    uninstalling.looks++;

    if (!whatWasLeftBehindHasSettled(uninstalling.left, now, uninstalling.looks)) {
        uninstalling.left = now;
        window.setTimeout(lookAtWhatIsLeft, 1000);
        return;
    }

    theUninstallIsOver(now);
}

// What is still in a folder, as {files, bytes, own}, with the uninstaller's
// own files at the top of it counted apart: they go by themselves a moment
// later, and until they have, it is not done.
// Nothing when the folder is gone or cannot be read.
function whatIsStillIn(folder) {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var left = { files: 0, bytes: 0, own: 0 };

    function look(at, top) {
        var each = new Enumerator(files.GetFolder(at).Files);
        var under = new Enumerator(files.GetFolder(at).SubFolders);

        for (; !each.atEnd(); each.moveNext()) {
            if (top && isAnUninstallersOwn(each.item().Name)) {
                left.own++;
            } else {
                left.files++;
                left.bytes += Number(each.item().Size);
            }
        }

        for (; !under.atEnd(); under.moveNext()) {
            look(String(under.item().Path), false);
        }
    }

    try {
        if (folder && files.FolderExists(folder)) {
            look(folder, true);
        }
    } catch (cannotRead) {
        return null;
    }

    return left;
}

function aFolderIsThere(folder) {
    try {
        return new ActiveXObject("Scripting.FileSystemObject").FolderExists(folder);
    } catch (cannotLook) {
        return false;
    }
}

// leftBehind is what GOG's uninstaller left in the folder, or nothing.
function theUninstallIsOver(leftBehind) {
    var game = uninstalling.game;
    var how = uninstalling.how;
    var stillThere = aCopyIsStillThere(how);
    var left = whatAnUninstallLeft(
        game.name, how, stillThere, leftBehind,
        how.kind === "folder" && aFolderIsThere(how.folder + A_FOLDER_BEING_REMOVED_ENDS));
    var now = gameAt(DISC.games, showing);

    // A folder of files that is gone is forgotten, so the button says
    // Install again and not Play of a game that is not there.
    if (left.uninstalled && how.kind !== "gog") {
        forgetAFolderGame(how.key);
    }

    // Installed again from the same set, it is asked again where it goes.
    if (left.uninstalled && SET) {
        theShare().asked = false;
    }

    uninstalling.running = false;
    restoring.busy = false;

    if (SET) {
        showTheSet(now);
    } else {
        sayOnTheBigButton(whatTheBigButtonSays(now));
    }

    document.getElementById("doIt").parentNode.className = "btn next";
    showAddOnsOf(now);
    sayUnderneath(left.says);
    fitTheAddOns();
}
