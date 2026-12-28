// The install page: where the installer is put back together, asked before
// a set copies anything, the way an installer always asked. Its words are
// installPageSays in menu.js; this draws them and takes the answer.
function showWhere() {
    // A game installed quietly is asked where the game goes, and nothing
    // about its installer: see "A set installed quietly".
    if (aSetIsInstalledQuietly()) {
        showWhereASetsGameGoes();
        return;
    }

    // And a folder of game files, which has no installer at all: see "A
    // folder of game files on a set, installed like a game".
    if (aSetsFolderIsInstalled()) {
        showWhereASetsFolderGoes();
        return;
    }

    var files = new ActiveXObject("Scripting.FileSystemObject");
    var dir = theRestoreFolder();
    var free = -1;
    var page;

    try {
        free = files.GetDrive(files.GetDriveName(dir)).FreeSpace;
    } catch (cannotTell) {
        free = -1;
    }

    var mine = theGathering();

    page = restoring.what
        ? anAddOnsPageSays(mine.name, dir, setBytesNeeded(mine.rows, mine.joins), free, scanTheSet(), mine.discs)
        : installPageSays(
            theNameOnTheSet(), dir, setBytesNeeded(mine.rows, mine.joins), free, scanTheSet(), SET.of,
            DISC.games.length > 1 ? mine.discs : null);

    var name = DISC.games.length > 1 ? aGamesNameAsWritten(DISC.look, theNameOnTheSet()) : theNameOnTheSet();

    document.getElementById("whereName").setAttribute("data-whole", name);
    document.getElementById("whereName").innerText = name;
    document.getElementById("whereName").style.textTransform =
        DISC.games.length > 1 ? howAGamesNameIsWritten(DISC.look) : "";
    document.getElementById("whereHeadline").innerText = page.headline;
    document.getElementById("whereSays").innerText = page.says;
    document.getElementById("whereGo").innerText = page.go;
    document.getElementById("whereNote").innerText = page.note;
    document.getElementById("whereGo").className = "btn next" + (page.short || checking ? " dead" : "");

    document.getElementById("gameScreen").style.display = "none";
    document.getElementById("stillWanted").style.display = "none";
    document.getElementById("whereScreen").style.display = "block";
    keepTheHeadingsShort();

    // "Copy and install" was cut in the narrowest column at the largest size.
    fitTheWordsOf(document.getElementById("whereGo"));
    fitTheWordsOf(document.getElementById("whereChange"));
    fitTheWordsOf(document.getElementById("whereCancel"));
    makeRoomForWhatIsAsked();
}

// Whatever this page is asking, asked again with what is so now: a check of
// the disc has just ended, and the button it held may be live again. Each
// asker draws its own. Drawn as a set's own page, whatever was up, an
// Uninstall page turned into one that said Install and uninstalled when it
// was pressed, and on a disc of no set it was a script error that left the
// button dead. Found by reading, 23 December 2026.
function whatIsAskedIsDrawnAgain() {
    if (allOfThem.asking) {
        showWhereAllOfThemGo();
    } else if (choosing.asking) {
        drawWhichProgram();
    } else if (uninstalling.asking) {
        drawTheUninstallPage();
    } else if (quietly.asking) {
        showWhereAGameGoes();
    } else if (putting.asking) {
        showWhereAFolderGoes();
    } else if (SET) {
        showWhere();
    }
}

// Back to the game, without having copied anything.
function hideWhere() {
    putAwayWhatWasAsked();
    document.getElementById("gameScreen").style.display = "block";
    showTheSet(gameAt(DISC.games, showing));
}

// Copy and install, or Install when a whole copy is already there: the
// folder shown is the answer, and the press carries on where it stopped.
function whereGo() {
    // And where all the games of the disc go.
    if (allOfThem.asking) {
        allGo();
        return;
    }

    // The same page asks whether a game is to be uninstalled.
    if (uninstalling.asking) {
        uninstallGo();
        return;
    }

    // And where a game installed quietly goes.
    if (quietly.asking) {
        quietGo();
        return;
    }

    // And where a folder of game files goes.
    if (putting.asking) {
        folderGo();
        return;
    }

    // And where a game on a set goes, when it is installed quietly.
    if (settling.asking) {
        setQuietGo();
        return;
    }

    // And where a folder of files on a set goes.
    if (gatheringAFolder.asking) {
        setFolderGo();
        return;
    }

    if (document.getElementById("whereGo").className.indexOf("dead") >= 0) {
        return;
    }

    theGathering().asked = true;
    hideWhere();
    restoreGo();
}

// Change folder: Windows' own picker, and the installer gets a folder of
// its own inside whatever was picked, so it never spills into somebody's
// Downloads. Closing the picker changes nothing.
function whereChange() {
    var picked;

    if (allOfThem.asking) {
        allChange();
        return;
    }

    if (quietly.asking) {
        quietChange();
        return;
    }

    if (putting.asking) {
        folderChange();
        return;
    }

    if (settling.asking) {
        setQuietChange();
        return;
    }

    if (gatheringAFolder.asking) {
        setFolderChange();
        return;
    }

    picked = pickAFolder("Where should the " + theNameOnTheSet() + " installer go?");

    if (!picked) {
        return;
    }

    theShare().dir = onTheDisc(picked, installerFolderName(theNameOnTheSet()));
    showWhere();
}

// Cancel: nothing is copied, and the next press asks again.
function whereCancel() {
    if (allOfThem.asking) {
        allCancel();
        return;
    }

    if (choosing.asking) {
        hideWhichProgram();
        return;
    }

    if (uninstalling.asking) {
        uninstallCancel();
        return;
    }

    if (quietly.asking) {
        quietCancel();
        return;
    }

    if (putting.asking) {
        folderCancel();
        return;
    }

    if (settling.asking) {
        setQuietCancel();
        return;
    }

    if (gatheringAFolder.asking) {
        setFolderCancel();
        return;
    }

    theSetStops();
    hideWhere();
}

// Windows' own folder picker, and the path picked or nothing. On its own so
// that a test can stand in for it: a real one would put a dialog up in the
// middle of the suite.
function pickAFolder(title) {
    try {
        var picked = new ActiveXObject("Shell.Application").BrowseForFolder(0, title, 0);

        return picked ? String(picked.Self.Path) : null;
    } catch (noPicker) {
        // No picker on this machine. Cancel was a request for somewhere
        // else, and there is no way to ask where, so nothing is copied.
        return null;
    }
}

