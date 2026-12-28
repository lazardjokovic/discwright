// A folder of game files installed: the page's part.
//
// Pressing Install on a game that is a folder of files asks where it goes on
// the page a quiet install uses, copies it there with the same bar, and
// writes down where it went, so the button says Play after. Everything that
// decides, every word and every sum, is in menu.js under "A folder of game
// files, installed". What is here asks and draws.
var putting = {
    asking: false,      // the install page on screen is this one's
    running: false,
    game: null,
    from: "",           // its folder on the disc
    items: null,        // what there is to copy, with sizes
    all: 0,             // what that comes to
    folder: "",         // where this game goes
    wasThere: false,    // whether that folder was there before anything was copied
    progress: null,     // what the copying last said of itself
    percent: 0,
    samples: []
};

// The page before the install: where it goes, and whether it fits.
function askWhereAFolderGoes(game, fromFolder) {
    var files, items;

    try {
        files = new ActiveXObject("Scripting.FileSystemObject");
    } catch (noFiles) {
        sayWhatIsWrong("This machine will not let the menu copy anything.");
        return;
    }

    items = whatThereIsToCopy(files, fromFolder, DISC.oursNotTheGame);

    // Said before anybody is asked where it goes, and nothing is begun.
    if (items.length === 0) {
        sayWhatIsWrong(game.name + " cannot be installed from this disc. None of its files are on it.");
        return;
    }

    putting.game = game;
    putting.from = fromFolder;
    putting.items = items;
    putting.all = howMuchInAll(items);
    putting.asking = true;

    // The folder picked for one game on this page is followed by the next,
    // whichever kind either of them is.
    putting.folder = whereAGameGoes(
        whereFolderGamesGo(quietly.picked, whereTheLastFolderGameWent(), aGameCanGoOnTheDriveOf, thePersonsOwnFolder()),
        game.name);
    showWhereAFolderGoes();
}

function showWhereAFolderGoes() {
    var is = whatTheDriveOfAFolderIs(putting.folder);

    drawWhereAGameGoes(putting.game, aFolderInstallPageSays(
        putting.game.name, putting.folder, putting.all, is.free,
        whyAGameCannotGoThere(is.drive, is.exists, is.kind, is.ready)));
}

// Install, on the page: the folder shown is the answer.
function folderGo() {
    if (document.getElementById("whereGo").className.indexOf("dead") >= 0) {
        return;
    }

    putting.asking = false;
    hideWhereAGameGoes();
    installTheFolder();
}

// Change folder: Windows' own picker. A folder named after the game is made
// inside whatever is picked, and the picker says so.
function folderChange() {
    var picked = pickAFolder("Where should " + putting.game.name + " go? A folder named "
        + folderNameFor(putting.game.name) + " is made inside the one you pick.");

    if (!picked) {
        return;
    }

    quietly.picked = theFolderOfGamesPicked(picked, putting.game.name);
    putting.folder = whereAGameGoes(quietly.picked, putting.game.name);
    showWhereAFolderGoes();
}

// Cancel: nothing was copied, and the next press asks again.
function folderCancel() {
    putting.asking = false;
    hideWhereAGameGoes();
}

// The copying is copyAGameOff in menu.js, one file at a time as a hidden
// job, so the menu can still draw. This starts it, holds the page the way an
// installer that is watched holds it, and looks once a second at how far
// it has got. Once a second and not twice, because the time left is worked
// out over the last 45 looks: at twice a second that was 22 seconds, and on
// a real machine one large file slowing took "About 3 minutes left" to 18
// and back.
function installTheFolder() {
    var files = new ActiveXObject("Scripting.FileSystemObject");

    // Seen before anything is copied, so that an install that breaks can be
    // told what in the folder is its own.
    putting.wasThere = files.FolderExists(putting.folder);

    try {
        if (!putting.wasThere) {
            makeTheWholePath(files, putting.folder);
        }
    } catch (cannotMake) {
        sayWhatIsWrong("That folder could not be made: " + putting.folder);
        return;
    }

    putting.running = true;
    putting.percent = 0;
    putting.samples = [];
    putting.progress = { done: 0, all: putting.all, copying: "", startedAt: 0, rate: 0 };

    restoring.busy = true;
    restoring.installing = true;
    holdBack();
    sayOnTheBigButton("Installing" + String.fromCharCode(8230));
    document.getElementById("doIt").parentNode.className = "btn next dead";
    drawAQuietInstall(whatAFolderInstallSays(putting.game.name, 0, 0, ""));

    copyAGameOff({
        files: files,
        items: putting.items,
        from: putting.from,
        destination: putting.folder,
        say: function (progress) {
            putting.progress = progress;
        },
        after: function (bad, stuck) {
            theFolderInstallIsOver(files, bad, stuck);
        }
    });

    window.setTimeout(lookAtTheFolderInstall, 1000);
}

function lookAtTheFolderInstall() {
    var now, said;

    if (!putting.running) {
        return;
    }

    now = (new Date()).getTime();
    said = whatAFolderInstallSays(
        putting.game.name, restoreBarPercent(putting.progress, now), putting.percent,
        howLongAQuietInstallHasLeft(putting.samples, putting.all, 100));

    putting.percent = said.bar;
    putting.samples.push({ at: now, read: said.bar / 100 * putting.all });
    drawAQuietInstall(said);
    window.setTimeout(lookAtTheFolderInstall, 1000);
}

function theFolderInstallIsOver(files, bad, stuck) {
    var game = putting.game;
    var missing = everythingArrived(files, putting.items, putting.folder);
    var broke = bad > 0 || !!missing;
    var plays = !!game.plays && String(game.plays).length > 0;
    var written = !broke && writeAFolderGameDown(whatIsWrittenOfAFolderGame(game, putting.folder));
    var left = whatAFolderInstallLeft(
        game.name, putting.folder, bad, missing, stuck, plays,
        broke ? removeWhatABrokenInstallLeft(putting.folder, putting.wasThere) : "", written);
    var now = gameAt(DISC.games, showing);

    putting.running = false;
    restoring.busy = false;
    restoring.installing = false;

    document.getElementById("restoreBar").style.display = "none";
    document.getElementById("restoreBarIn").style.filter = "";

    if (SET) {
        showTheSet(now);
    } else {
        sayOnTheBigButton(whatTheBigButtonSays(now));
        document.getElementById("doIt").parentNode.className = "btn next";
    }

    // Somebody may have gone to another game while this one installed: the
    // buttons on screen are that game's, and only the line is about this one.
    showAddOnsOf(now);
    sayUnderneath(left.says);
    fitTheAddOns();

    // Whole, and nothing to find it by: its folder is shown, so that it is
    // not lost.
    if (!broke && !written) {
        openTheFolder(putting.folder);
    }
}
