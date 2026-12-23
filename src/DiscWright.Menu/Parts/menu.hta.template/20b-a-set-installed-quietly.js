// A set installed quietly: the page's part.
//
// A game on a set that the disc says can be installed quietly is asked
// about once, before anything is copied: where the game goes. The discs are
// copied the way a set always was, and when every file is there the game is
// installed with the bar and no window of GOG's. Everything that decides and
// every word is in menu.js under "A set installed quietly". What is here
// asks, and hands the installer over to the quiet install.
var settling = {
    asking: false       // the install page on screen is this one's
};

// Whether the game on screen is one of a set that is installed this way.
function aSetIsInstalledQuietly() {
    return !!SET && aSetsGameInstallsQuietly(gameAt(DISC.games, showing), !!restoring.what);
}

// The page: where the game goes, and whether that drive has the room for
// it and for its installer put back together beside it.
function showWhereASetsGameGoes() {
    var files = new ActiveXObject("Scripting.FileSystemObject");
    var game = gameAt(DISC.games, showing);
    var share = theShare();
    var before = theRestoreFolder();
    var beside, scan, is;

    function copiedIn(folder) {
        return setScan(share.rows, share.joins, SET.discIn, sizeOfUnder(files, folder)).ok;
    }

    settling.asking = true;

    // Worked out afresh each time it is asked, so that a game follows the
    // folder picked for the one before it.
    share.goes = whereAGameGoes(whereGamesGo(quietly.picked, theFoldersGogKeeps(), aGameCanGoOnTheDriveOf), game.name);
    beside = whereASetsCopyGoesBeside(share.goes, theNameOnTheSet());
    share.dir = aFolderCanBeMadeAt(files, beside)
        ? whereASetsCopyStays(beside, before, copiedIn(beside), copiedIn(before)) : before;

    scan = scanTheSet();
    is = whatTheDriveOfAFolderIs(share.goes);

    drawWhereAGameGoes(game, aQuietSetsPageSays(
        game.name, share.goes,
        onOneDrive(share.dir, share.goes) ? whatASetStillCopies(share.rows, share.joins, scan) : 0,
        Number(game.needs) || Number(game.bytes) || 0, Number(game.needs) > 0, is.free,
        whyAGameCannotGoThere(is.drive, is.exists, is.kind, is.ready), scan, SET.of,
        DISC.games.length > 1 ? share.discs : null));
}

// Whether this menu may make that folder. GOG's installer goes anywhere,
// because Windows asks and is told Yes; the menu copies the discs as the
// person who opened it. With GOG's games kept under Program Files the copy
// was to go beside the game, where only the installer may write, and the set
// could not be installed at all. Found by reading, 23 December 2026. Tried
// and not worked out, since who may write where is Windows' to say.
function aFolderCanBeMadeAt(files, path) {
    var at = path, tried;

    try {
        while (at && !files.FolderExists(at)) {
            at = files.GetParentFolderName(at);
        }

        if (!at) {
            return false;
        }

        tried = files.BuildPath(at, "dw" + files.GetTempName());
        files.CreateFolder(tried);
        files.DeleteFolder(tried, true);

        return true;
    } catch (mayNot) {
        return false;
    }
}

// Install, on the page: the folder shown is the answer, and the set goes to
// work as it does from its own page.
function setQuietGo() {
    if (document.getElementById("whereGo").className.indexOf("dead") >= 0) {
        return;
    }

    settling.asking = false;
    theShare().asked = true;
    aSetGoesAsOne(gameAt(DISC.games, showing), true);
    hideWhere();
    restoreGo();
}

// Change folder: Windows' own picker, saying what the game's does.
function setQuietChange() {
    var game = gameAt(DISC.games, showing);
    var picked = pickAFolder("Where should " + game.name + " go? A folder named "
        + folderNameFor(game.name) + " is made inside the one you pick.");

    if (!picked) {
        return;
    }

    quietly.picked = theFolderOfGamesPicked(picked, game.name);
    showWhereASetsGameGoes();
}

// Cancel: nothing is copied, and the next press asks again.
function setQuietCancel() {
    settling.asking = false;
    theSetStops();
    hideWhere();
}

// Every file is in the folder: the installer there is run saying nothing,
// into the folder that was asked about. False when this game is not
// installed that way, or was never asked about in this window, and then the
// installer's own window opens as it always did.
function installASetsGameQuietly(game, run) {
    var goes = theShare().goes;

    if (!aSetIsInstalledQuietly() || !goes) {
        return false;
    }

    // The set is done with: what follows is the quiet install's, which
    // holds the page itself.
    theSetStops();
    aSetGoesAsOne(game, true);
    showTheSet(game);

    // Held at once, and drawn as the one install it still is. What was just
    // drawn is a set at rest, and starting an installer gives Windows time to
    // paint it: filmed on 23 December 2026, the button said Install again for
    // a tenth of a second, and Pause went for good, which put Exit under a
    // pointer on its way to it.
    aQuietInstallHoldsThePage();
    sayTheSet();

    quietly.game = game;
    quietly.run = String(run).split("/").join(BACKSLASH);
    quietly.folder = goes;
    installItQuietly();

    // Refused, and said why: the button is there to be pressed again.
    if (!quietly.running) {
        restoring.installing = false;
        theSetStops();
        showTheSet(game);
    }

    return true;
}
