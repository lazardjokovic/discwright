// A folder of game files on a set, installed like a game: the page's part.
//
// It is asked about once, where the game goes. The discs are copied the way
// a set always was, straight into that folder, and when every file is there
// the game is written down, so the button says Play. Everything that decides
// and every word is in menu.js under "A folder of game files on a set,
// installed like a game". What is here asks, and writes down.
var gatheringAFolder = {
    asking: false       // the install page on screen is this one's
};

// Whether the game on screen is a folder of files on a set.
function aSetsFolderIsInstalled() {
    return !!SET && aSetsGameIsAFolderOfFiles(gameAt(DISC.games, showing), !!restoring.what);
}

// The page: where the game goes, and whether that drive has the room.
function showWhereASetsFolderGoes() {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var game = gameAt(DISC.games, showing);
    var share = theShare();
    var before = theRestoreFolder();
    var goes, scan, is;

    function copiedIn(folder) {
        return setScan(share.rows, share.joins, SET.discIn, sizeOfUnder(files, folder)).ok;
    }

    gatheringAFolder.asking = true;

    // Where a folder of files on one disc would go, and the discs are
    // copied straight into it. Unless some of it is already copied where an
    // older menu put it: then it stays there, and is not copied twice.
    goes = whereAGameGoes(
        whereFolderGamesGo(quietly.picked, whereTheLastFolderGameWent(), aGameCanGoOnTheDriveOf, thePersonsOwnFolder()),
        game.name);
    share.dir = whereASetsCopyStays(goes, before, copiedIn(goes), copiedIn(before));
    share.goes = share.dir;

    scan = scanTheSet();
    is = whatTheDriveOfAFolderIs(share.goes);

    drawWhereAGameGoes(game, aSetsFolderPageSays(
        game.name, share.goes, whatASetStillCopies(share.rows, share.joins, scan), is.free,
        whyAGameCannotGoThere(is.drive, is.exists, is.kind, is.ready), scan, SET.of,
        DISC.games.length > 1 ? share.discs : null));
}

// Install, on the page: the folder shown is the answer, and the set goes to
// work as it does from its own page.
function setFolderGo() {
    if (document.getElementById("whereGo").className.indexOf("dead") >= 0) {
        return;
    }

    gatheringAFolder.asking = false;
    theShare().asked = true;
    aSetGoesAsOne(gameAt(DISC.games, showing), false);
    hideWhere();
    restoreGo();
}

// Change folder: Windows' own picker, saying what a game's does.
function setFolderChange() {
    var game = gameAt(DISC.games, showing);
    var picked = pickAFolder("Where should " + game.name + " go? A folder named "
        + folderNameFor(game.name) + " is made inside the one you pick.");

    if (!picked) {
        return;
    }

    quietly.picked = theFolderOfGamesPicked(picked, game.name);
    showWhereASetsFolderGoes();
}

// Cancel: nothing is copied, and the next press asks again.
function setFolderCancel() {
    gatheringAFolder.asking = false;
    theSetStops();
    hideWhere();
}

// Every file is in the folder: the game is written down where it is, the
// button says what it does now, and the line says where it went. False when
// this game was never asked about in this window, and then the folder is
// started or opened as it always was.
function aSetsFolderIsInstalledNow(game, dir) {
    var folder, written, could;

    if (!aSetsFolderIsInstalled() || !theShare().goes) {
        return false;
    }

    folder = theGamesFolder(dir, game ? game.folder : "").split("/").join(BACKSLASH);
    written = whatIsWrittenOfAFolderGame(game, folder, String(dir).split("/").join(BACKSLASH));
    could = writeAFolderGameDown(written);

    theSetStops();
    aSetIsDoneAsOne();
    showTheSet(game);

    // Its add-ons and patches can be pressed now. They stayed dead until the
    // screen was left and come back to.
    showAddOnsOf(game);
    sayUnderneath(whatAFolderInstallLeft(game.name, folder, 0, "", false, written.exe, "", could).says);
    fitTheAddOns();

    return true;
}
